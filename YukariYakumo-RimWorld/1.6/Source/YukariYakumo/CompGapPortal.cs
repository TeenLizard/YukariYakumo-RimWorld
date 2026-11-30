using System.Collections.Generic;
using RimWorld;
using Verse;

namespace YukariYakumo
{
    public class CompProperties_GapPortal : CompProperties
    {
        public int ticksToResolve = 1800;

        public CompProperties_GapPortal()
        {
            compClass = typeof(CompGapPortal);
        }
    }

    public class CompGapPortal : ThingComp
    {
        private int ticksLeft;
        private bool resolved;

        private CompProperties_GapPortal Props =>
            (CompProperties_GapPortal)props;

        public override void PostSpawnSetup(bool respawningAfterLoad)
        {
            base.PostSpawnSetup(respawningAfterLoad);
            if (!respawningAfterLoad || ticksLeft <= 0)
                ticksLeft = Props.ticksToResolve;
        }

        public override void CompTick()
        {
            base.CompTick();
            if (resolved || parent.Map == null)
                return;

            ticksLeft--;
            if (ticksLeft <= 0)
                ResolvePortal();
        }

        private void ResolvePortal()
        {
            resolved = true;
            Map map = parent.Map;
            IntVec3 cell = parent.Position;

            // The portal is playful, not blindly random: struggling colonies get
            // safer outcomes, while wealthy and well-staffed colonies face more risk.
            float wealth = map.wealthWatcher != null ? map.wealthWatcher.WealthTotal : 0f;
            float colonists = map.mapPawns.FreeColonistsCount;
            float dangerChance = 0.08f + colonists * 0.008f + wealth * 0.0000015f;
            dangerChance = System.Math.Max(0.05f, System.Math.Min(0.25f, dangerChance));
            float roll = Rand.Value;
            float safeShare = 1f - dangerChance;
            float componentsLimit = safeShare * 0.40f;
            float silverLimit = safeShare * 0.70f;
            float wildlifeLimit = safeShare * 0.85f;

            if (roll < componentsLimit)
            {
                DropThing(map, cell, ThingDefOf.ComponentIndustrial, Rand.RangeInclusive(2, 5));
                SendLetter(map, cell, "Разлом закрылся",
                    "Из разлома выпали промышленные компоненты. «Неплохая находка, не так ли?» — спрашивает Юкари.");
            }
            else if (roll < silverLimit)
            {
                DropThing(map, cell, ThingDefOf.Silver, Rand.RangeInclusive(35, 90));
                SendLetter(map, cell, "Подарок из разлома",
                    "На землю упало серебро. Юкари явно решила немного порадовать колонию.");
            }
            else if (roll < wildlifeLimit)
            {
                SpawnWildlife(map, cell);
            }
            else if (roll < safeShare)
            {
                DropThing(map, cell, ThingDefOf.ComponentIndustrial, Rand.RangeInclusive(6, 10));
                DropThing(map, cell, ThingDefOf.Silver, Rand.RangeInclusive(20, 50));
                SendLetter(map, cell, "Щедрость по ту сторону",
                    "Разлом выбросил сразу несколько полезных вещей. Слишком щедро? Возможно, Юкари что-то задумала.");
            }
            else
            {
                SpawnAnimals(map, cell);
            }

            parent.Destroy(DestroyMode.Vanish);
        }

        private void DropThing(Map map, IntVec3 cell, ThingDef def, int count)
        {
            if (def == null) return;
            Thing thing = ThingMaker.MakeThing(def);
            thing.stackCount = count;
            GenPlace.TryPlaceThing(thing, cell, map, ThingPlaceMode.Near);
        }

        // Neutral wildlife occasionally wanders through the gap. Pawns are generated
        // as wild animals (no faction), then placed on a nearby walkable cell.
        private void SpawnWildlife(Map map, IntVec3 portalCell)
        {
            List<PawnKindDef> animalKinds = new List<PawnKindDef>();
            foreach (PawnKindDef kind in DefDatabase<PawnKindDef>.AllDefsListForReading)
            {
                if (kind != null && kind.race != null && kind.race.race != null &&
                    kind.race.race.Animal && !kind.race.race.Humanlike)
                {
                    animalKinds.Add(kind);
                }
            }

            if (animalKinds.Count == 0)
            {
                DropThing(map, portalCell, ThingDefOf.ComponentIndustrial, 2);
                SendLetter(map, portalCell, "Тихий разлом",
                    "Кто-то шевельнулся по ту сторону, но вместо гостя из разлома выпали два компонента.");
                return;
            }

            int requested = Rand.RangeInclusive(1, 2);
            int spawned = 0;
            for (int i = 0; i < requested; i++)
            {
                PawnKindDef kind = animalKinds[Rand.Range(0, animalKinds.Count)];
                Pawn animal = PawnGenerator.GeneratePawn(kind);
                if (animal == null)
                    continue;

                IntVec3 spawnCell = CellFinder.RandomClosewalkCellNear(portalCell, map, 8);
                if (!spawnCell.IsValid || !spawnCell.InBounds(map) || !spawnCell.Walkable(map))
                {
                    if (!animal.Destroyed)
                        animal.Destroy(DestroyMode.Vanish);
                    continue;
                }

                GenSpawn.Spawn(animal, spawnCell, map);
                spawned++;
            }

            if (spawned > 0)
            {
                SendLetter(map, portalCell, "Гости из дикой природы",
                    "Из разлома выбрались незнакомые животные. Они не проявляют враждебности — по крайней мере, пока. «Не забудьте поздороваться», — улыбается Юкари.",
                    LetterDefOf.NeutralEvent);
            }
            else
            {
                DropThing(map, portalCell, ThingDefOf.Silver, 30);
                SendLetter(map, portalCell, "Неудачный переход",
                    "Животные не смогли пройти через разлом. Юкари оставила небольшую компенсацию.");
            }
        }

        private void SpawnAnimals(Map map, IntVec3 cell)
        {
            IncidentDef manhunters = DefDatabase<IncidentDef>.GetNamedSilentFail("ManhunterPack");
            if (manhunters != null && manhunters.Worker != null)
            {
                IncidentParms parms = StorytellerUtility.DefaultParmsNow(IncidentCategoryDefOf.ThreatBig, map);
                parms.target = map;
                parms.points = 250f;
                if (manhunters.Worker.CanFireNow(parms) && manhunters.Worker.TryExecute(parms))
                {
                    SendLetter(map, cell, "Нежеланные гости",
                        "Из разлома вырвались разъярённые животные! «Ой. Кажется, это была не та сторона», — смеётся Юкари.",
                        LetterDefOf.ThreatBig);
                    return;
                }
            }

            // Safe fallback if the vanilla manhunter incident cannot run.
            DropThing(map, cell, ThingDefOf.ComponentIndustrial, 3);
            SendLetter(map, cell, "Разлом схлопнулся",
                "По ту сторону что-то зашевелилось, но проход закрылся прежде, чем гость успел выбраться.");
        }

        private void SendLetter(Map map, IntVec3 cell, string title, string text,
            LetterDef letterDef = null)
        {
            Find.LetterStack.ReceiveLetter(title, text,
                letterDef ?? LetterDefOf.PositiveEvent,
                new TargetInfo(cell, map));
        }

        public override void PostExposeData()
        {
            base.PostExposeData();
            Scribe_Values.Look(ref ticksLeft, "ticksLeft", 0);
            Scribe_Values.Look(ref resolved, "resolved", false);
        }

        public override string CompInspectStringExtra()
        {
            return "До схлопывания: " + (ticksLeft / 60).ToString() + " сек.";
        }
    }
}
