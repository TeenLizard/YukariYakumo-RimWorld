using System;
using System.Collections.Generic;
using RimWorld;
using Verse;
using Verse.AI;

namespace YukariYakumo
{
    public class IncidentWorker_GapIncident : IncidentWorker
    {
        protected override bool CanFireNowSub(IncidentParms parms)
        {
            Map map = parms.target as Map;
            if (!base.CanFireNowSub(parms) || map == null ||
                DefDatabase<ThingDef>.GetNamedSilentFail("Yukari_GapPortal") == null)
                return false;

            IntVec3 testCell = CellFinder.RandomCell(map);
            IntVec3 spawnCell = CellFinder.RandomClosewalkCellNear(testCell, map, 12);
            return spawnCell.IsValid && spawnCell.InBounds(map) && spawnCell.Walkable(map);
        }

        protected override bool TryExecuteWorker(IncidentParms parms)
        {
            Map map = parms.target as Map;
            if (map == null)
                return false;

            ThingDef portalDef = DefDatabase<ThingDef>.GetNamedSilentFail("Yukari_GapPortal");
            if (portalDef == null)
                return false;

            IntVec3 cell = CellFinder.RandomCell(map);
            IntVec3 spawnCell = CellFinder.RandomClosewalkCellNear(cell, map, 12);
            if (!spawnCell.IsValid || !spawnCell.InBounds(map) || !spawnCell.Walkable(map))
                return false;

            GenSpawn.Spawn(portalDef, spawnCell, map);
            Find.LetterStack.ReceiveLetter(
                "Разлом Юкари",
                "В воздухе раскрылся нестабильный фиолетовый проход. Он останется здесь ненадолго. Лучше посмотреть, что из него появится.",
                LetterDefOf.PositiveEvent, new TargetInfo(spawnCell, map));
            return true;
        }
    }

    // Yukari folds the local boundary and exchanges the positions of two
    // standing player colonists. Both pawns are despawned before either is
    // respawned, so the exchange does not require overwriting an occupied cell.
    public class IncidentWorker_BoundarySwap : IncidentWorker
    {
        protected override bool CanFireNowSub(IncidentParms parms)
        {
            Map map = parms.target as Map;
            if (!base.CanFireNowSub(parms) || map == null)
                return false;

            List<Pawn> candidates = GetEligibleColonists(map);
            for (int i = 0; i < candidates.Count; i++)
            {
                for (int j = i + 1; j < candidates.Count; j++)
                {
                    if (candidates[i].Position.DistanceToSquared(candidates[j].Position) >= 100)
                        return true;
                }
            }
            return false;
        }

        protected override bool TryExecuteWorker(IncidentParms parms)
        {
            Map map = parms.target as Map;
            if (map == null)
                return false;

            List<Pawn> candidates = GetEligibleColonists(map);
            List<int> validFirst = new List<int>();
            for (int i = 0; i < candidates.Count; i++)
            {
                for (int j = i + 1; j < candidates.Count; j++)
                {
                    if (candidates[i].Position.DistanceToSquared(candidates[j].Position) >= 100)
                        validFirst.Add(i);
                }
            }
            if (validFirst.Count == 0)
                return false;

            int firstIndex = validFirst[Rand.Range(0, validFirst.Count)];
            List<Pawn> partners = new List<Pawn>();
            Pawn first = candidates[firstIndex];
            for (int i = firstIndex + 1; i < candidates.Count; i++)
            {
                if (first.Position.DistanceToSquared(candidates[i].Position) >= 100)
                    partners.Add(candidates[i]);
            }
            if (partners.Count == 0)
                return false;

            Pawn second = partners[Rand.Range(0, partners.Count)];
            IntVec3 firstCell = first.Position;
            IntVec3 secondCell = second.Position;

            first.DeSpawn();
            second.DeSpawn();
            GenSpawn.Spawn(first, secondCell, map);
            GenSpawn.Spawn(second, firstCell, map);

            // Defensive rollback: if either spawn unexpectedly fails, restore
            // both colonists to their original cells rather than leave one off-map.
            if (!first.Spawned || !second.Spawned)
            {
                if (first.Spawned) first.DeSpawn();
                if (second.Spawned) second.DeSpawn();
                if (!first.Destroyed && !first.Spawned)
                    GenSpawn.Spawn(first, firstCell, map);
                if (!second.Destroyed && !second.Spawned)
                    GenSpawn.Spawn(second, secondCell, map);
                return false;
            }

            Find.LetterStack.ReceiveLetter(
                "Перестановка границ",
                "На мгновение пространство сложилось пополам — и двое колонистов обнаружили, что поменялись местами. «Всего лишь небольшая перестановка. Разве так не веселее?» — доносится насмешливый голос Юкари.",
                LetterDefOf.NeutralEvent, new TargetInfo(firstCell, map));
            return true;
        }

        private static List<Pawn> GetEligibleColonists(Map map)
        {
            List<Pawn> result = new List<Pawn>();
            foreach (Pawn pawn in map.mapPawns.FreeColonistsSpawned)
            {
                if (pawn != null && pawn.Spawned && !pawn.Dead && !pawn.Downed &&
                    pawn.Faction == Faction.OfPlayer && pawn.RaceProps != null &&
                    pawn.RaceProps.Humanlike)
                    result.Add(pawn);
            }
            return result;
        }
    }

    public class IncidentWorker_YukariPresent : IncidentWorker
    {
        protected override bool CanFireNowSub(IncidentParms parms)
        {
            return base.CanFireNowSub(parms) && parms.target is Map;
        }

        protected override bool TryExecuteWorker(IncidentParms parms)
        {
            Map map = (Map)parms.target;
            int count = Rand.RangeInclusive(20, 45);
            ThingDef reward = ThingDefOf.Silver;
            IntVec3 cell = DropCellFinder.RandomDropSpot(map);
            Thing thing = ThingMaker.MakeThing(reward);
            thing.stackCount = count;
            GenPlace.TryPlaceThing(thing, cell, map, ThingPlaceMode.Near);
            Find.LetterStack.ReceiveLetter(
                "Подарок из-за границы",
                "Юкари оставила немного серебра. «Не трать всё сразу. Хотя, признаюсь, наблюдать за вашими покупками тоже забавно».",
                LetterDefOf.PositiveEvent, new TargetInfo(cell, map));
            return true;
        }
    }

    // Invokes vanilla visitor/manhunter incidents, keeping pawn generation and faction logic
    // in the game's own incident workers.
    public class IncidentWorker_GapVisitors : IncidentWorker
    {
        protected override bool CanFireNowSub(IncidentParms parms)
        {
            Map map = parms.target as Map;
            if (!base.CanFireNowSub(parms) || map == null)
                return false;

            return CanRunVanillaIncident("VisitorGroup", IncidentCategoryDefOf.Misc, map, 0f) ||
                (map.mapPawns.FreeColonistsCount >= 4 &&
                 CanRunVanillaIncident("ManhunterPack", IncidentCategoryDefOf.ThreatBig, map, 350f));
        }

        protected override bool TryExecuteWorker(IncidentParms parms)
        {
            Map map = parms.target as Map;
            if (map == null)
                return false;

            bool canVisit = CanRunVanillaIncident(
                "VisitorGroup", IncidentCategoryDefOf.Misc, map, 0f);
            bool canBeHostile = map.mapPawns.FreeColonistsCount >= 4 &&
                CanRunVanillaIncident(
                    "ManhunterPack", IncidentCategoryDefOf.ThreatBig, map, 350f);

            if (!canVisit && !canBeHostile)
                return false;

            bool hostile = canBeHostile && (!canVisit || Rand.Chance(0.30f));
            string vanillaDefName = hostile ? "ManhunterPack" : "VisitorGroup";
            IncidentCategoryDef category = hostile
                ? IncidentCategoryDefOf.ThreatBig
                : IncidentCategoryDefOf.Misc;
            float points = hostile ? 350f : 0f;

            IncidentDef vanillaIncident = DefDatabase<IncidentDef>.GetNamedSilentFail(vanillaDefName);
            if (vanillaIncident == null || vanillaIncident.Worker == null)
                return false;

            IncidentParms vanillaParms = StorytellerUtility.DefaultParmsNow(category, map);
            vanillaParms.target = map;
            vanillaParms.points = points;

            bool executed = vanillaIncident.Worker.TryExecute(vanillaParms);
            if (executed)
            {
                Find.LetterStack.ReceiveLetter(
                    "Гости из разлома",
                    hostile
                        ? "Из разлома вывалилась стая разъярённых зверей. «Ой, кажется, я перепутала дверь», — невозмутимо замечает Юкари."
                        : "Из разлома вышли незнакомцы. Юкари явно знала, кто окажется по ту сторону, но решила не предупреждать.",
                    hostile ? LetterDefOf.ThreatBig : LetterDefOf.NeutralEvent,
                    new TargetInfo(map.Center, map));
            }
            return executed;
        }

        private static bool CanRunVanillaIncident(string defName,
            IncidentCategoryDef category, Map map, float points)
        {
            IncidentDef incident = DefDatabase<IncidentDef>.GetNamedSilentFail(defName);
            if (incident == null || incident.Worker == null)
                return false;

            IncidentParms vanillaParms = StorytellerUtility.DefaultParmsNow(category, map);
            vanillaParms.target = map;
            vanillaParms.points = points;
            return incident.Worker.CanFireNow(vanillaParms);
        }
    }


    // A small, useful cache appears in an inconvenient place: a classic Yukari prank.
    public class IncidentWorker_UnexpectedCache : IncidentWorker
    {
        protected override bool CanFireNowSub(IncidentParms parms)
        {
            return base.CanFireNowSub(parms) && parms.target is Map;
        }

        protected override bool TryExecuteWorker(IncidentParms parms)
        {
            Map map = (Map)parms.target;
            IntVec3 cell = DropCellFinder.RandomDropSpot(map);
            ThingDef reward;
            int count;
            float roll = Rand.Value;

            if (roll < 0.45f)
            {
                reward = ThingDefOf.ComponentIndustrial;
                count = Rand.RangeInclusive(2, 4);
            }
            else if (roll < 0.80f)
            {
                reward = ThingDefOf.Silver;
                count = Rand.RangeInclusive(35, 80);
            }
            else
            {
                reward = DefDatabase<ThingDef>.GetNamedSilentFail("MedicineIndustrial");
                count = Rand.RangeInclusive(2, 5);
                if (reward == null)
                {
                    reward = ThingDefOf.ComponentIndustrial;
                    count = 3;
                }
            }

            Thing thing = ThingMaker.MakeThing(reward);
            thing.stackCount = count;
            GenPlace.TryPlaceThing(thing, cell, map, ThingPlaceMode.Near);
            Find.LetterStack.ReceiveLetter(
                "Не там, где искали",
                "Небольшой тайник обнаружился в совершенно неподходящем месте. На записке красуется фиолетовая улыбка: «Вы ведь не думали, что я оставлю подарок прямо у порога?»",
                LetterDefOf.PositiveEvent, new TargetInfo(cell, map));
            return true;
        }
    }

    // A controlled challenge whose strength scales with colony size and wealth.
    public class IncidentWorker_BoundaryTrial : IncidentWorker
    {
        protected override bool CanFireNowSub(IncidentParms parms)
        {
            Map map = parms.target as Map;
            if (!base.CanFireNowSub(parms) || map == null ||
                map.mapPawns.FreeColonistsCount < 3)
                return false;

            IncidentDef manhunters = DefDatabase<IncidentDef>.GetNamedSilentFail("ManhunterPack");
            if (manhunters == null || manhunters.Worker == null)
                return false;

            IncidentParms trialParms = StorytellerUtility.DefaultParmsNow(
                IncidentCategoryDefOf.ThreatBig, map);
            trialParms.target = map;
            trialParms.points = CalculateTrialPoints(map);
            return manhunters.Worker.CanFireNow(trialParms);
        }

        protected override bool TryExecuteWorker(IncidentParms parms)
        {
            Map map = (Map)parms.target;
            IncidentDef manhunters = DefDatabase<IncidentDef>.GetNamedSilentFail("ManhunterPack");
            if (manhunters == null)
            {
                Find.LetterStack.ReceiveLetter(
                    "Испытание отменяется",
                    "Юкари приоткрыла границу, но передумала выпускать то, что ждало по ту сторону. «Сегодня вам повезло». ",
                    LetterDefOf.NeutralEvent, new TargetInfo(map.Center, map));
                return true;
            }

            float points = CalculateTrialPoints(map);

            IncidentParms trialParms = StorytellerUtility.DefaultParmsNow(IncidentCategoryDefOf.ThreatBig, map);
            trialParms.target = map;
            trialParms.points = points;
            bool executed = manhunters.Worker.TryExecute(trialParms);
            if (executed)
            {
                Find.LetterStack.ReceiveLetter(
                    "Испытание на прочность",
                    "Из разлома вырвались разъярённые звери. Юкари оценивает вашу реакцию с нескрываемым интересом: «Ну же, покажите, чему научились».",
                    LetterDefOf.ThreatBig, new TargetInfo(map.Center, map));
            }
            return executed;
        }

        private static float CalculateTrialPoints(Map map)
        {
            float wealth = map.wealthWatcher != null ? map.wealthWatcher.WealthTotal : 0f;
            float colonists = map.mapPawns.FreeColonistsCount;
            float points = 220f + colonists * 65f + wealth * 0.0025f;
            return System.Math.Max(250f, System.Math.Min(900f, points));
        }
    }


    // Yukari relocates loose goods through a tiny gap. Pawns, buildings, corpses,
    // quest items and non-item map objects are deliberately excluded.
    public class IncidentWorker_GapMisplacement : IncidentWorker
    {
        protected override bool CanFireNowSub(IncidentParms parms)
        {
            Map map = parms.target as Map;
            if (!base.CanFireNowSub(parms) || map == null)
                return false;

            foreach (Thing thing in map.listerThings.AllThings)
            {
                if (IsEligibleItem(thing))
                    return true;
            }
            return false;
        }

        protected override bool TryExecuteWorker(IncidentParms parms)
        {
            Map map = parms.target as Map;
            if (map == null)
                return false;

            System.Collections.Generic.List<Thing> candidates =
                new System.Collections.Generic.List<Thing>();
            foreach (Thing thing in map.listerThings.AllThings)
            {
                if (IsEligibleItem(thing))
                    candidates.Add(thing);
            }

            if (candidates.Count == 0)
                return false;

            int moved = 0;
            int attempts = System.Math.Min(3, candidates.Count);
            for (int i = 0; i < attempts; i++)
            {
                int index = Rand.Range(0, candidates.Count);
                Thing item = candidates[index];
                candidates.RemoveAt(index);
                if (item == null || item.Destroyed || !item.Spawned)
                    continue;

                IntVec3 oldCell = item.Position;
                IntVec3 newCell = CellFinder.RandomCell(map);
                if (!newCell.IsValid || !newCell.InBounds(map) || newCell == oldCell)
                    continue;

                item.DeSpawn();
                if (GenPlace.TryPlaceThing(item, newCell, map, ThingPlaceMode.Near))
                    moved++;
                else if (!item.Destroyed && !item.Spawned && oldCell.IsValid && oldCell.InBounds(map))
                    GenSpawn.Spawn(item, oldCell, map);
            }

            if (moved == 0)
                return false;

            Find.LetterStack.ReceiveLetter(
                "Вещи не на своих местах",
                "Несколько предметов внезапно оказались в других частях поселения. На ближайшей стене появилась записка: «Я лишь немного переставила ваши границы. Разве так не интереснее?» — Юкари.",
                LetterDefOf.NeutralEvent, new TargetInfo(map.Center, map));
            return true;
        }

        private static bool IsEligibleItem(Thing thing)
        {
            return thing != null && !thing.Destroyed && thing.Spawned &&
                thing.def != null && thing.def.category == ThingCategory.Item &&
                thing.def.stackLimit > 1 && !thing.IsForbidden(Faction.OfPlayer);
        }
    }


    // Yukari briefly folds the boundary and relocates one or two wild animals
    // to another safe, walkable part of the same map. Tamed and faction-owned
    // animals are deliberately excluded.
    public class IncidentWorker_AnimalDisplacement : IncidentWorker
    {
        protected override bool CanFireNowSub(IncidentParms parms)
        {
            Map map = parms.target as Map;
            if (!base.CanFireNowSub(parms) || map == null)
                return false;

            foreach (Pawn pawn in map.mapPawns.AllPawnsSpawned)
            {
                if (IsEligibleWildAnimal(pawn))
                    return true;
            }
            return false;
        }

        protected override bool TryExecuteWorker(IncidentParms parms)
        {
            Map map = parms.target as Map;
            if (map == null)
                return false;

            List<Pawn> candidates = new List<Pawn>();
            foreach (Pawn pawn in map.mapPawns.AllPawnsSpawned)
            {
                if (IsEligibleWildAnimal(pawn))
                    candidates.Add(pawn);
            }
            if (candidates.Count == 0)
                return false;

            int requested = System.Math.Min(Rand.RangeInclusive(1, 2), candidates.Count);
            int moved = 0;
            for (int i = 0; i < requested; i++)
            {
                int index = Rand.Range(0, candidates.Count);
                Pawn animal = candidates[index];
                candidates.RemoveAt(index);
                if (animal == null || animal.Destroyed || !animal.Spawned)
                    continue;

                IntVec3 oldCell = animal.Position;
                IntVec3 destination = CellFinder.RandomCell(map);
                int attempts = 0;
                while (attempts++ < 20 &&
                    (!destination.IsValid || !destination.InBounds(map) ||
                     !destination.Walkable(map) || destination.DistanceToSquared(oldCell) < 400))
                {
                    destination = CellFinder.RandomCell(map);
                }

                if (!destination.IsValid || !destination.InBounds(map) ||
                    !destination.Walkable(map) || destination.DistanceToSquared(oldCell) < 400)
                    continue;

                animal.DeSpawn();
                if (GenSpawn.Spawn(animal, destination, map) != null)
                    moved++;
                else if (!animal.Destroyed && !animal.Spawned && oldCell.InBounds(map))
                    GenSpawn.Spawn(animal, oldCell, map);
            }

            if (moved == 0)
                return false;

            Find.LetterStack.ReceiveLetter(
                "Животные пересекли границу",
                "Юкари на мгновение сложила пространство пополам. Несколько диких животных оказались в другой части карты — целыми и невредимыми. «Не волнуйтесь, я просто сократила им дорогу», — смеётся она.",
                LetterDefOf.NeutralEvent, new TargetInfo(map.Center, map));
            return true;
        }

        private static bool IsEligibleWildAnimal(Pawn pawn)
        {
            return pawn != null && !pawn.Destroyed && pawn.Spawned && !pawn.Dead &&
                !pawn.Downed && pawn.Faction == null && pawn.RaceProps != null &&
                pawn.RaceProps.Animal && !pawn.RaceProps.Humanlike;
        }
    }


    // A brief spatial distortion makes the colony's movement feel out of sync.
    // The effect is a normal timed hediff and expires automatically.
    public class IncidentWorker_SpatialLag : IncidentWorker
    {
        protected override bool CanFireNowSub(IncidentParms parms)
        {
            Map map = parms.target as Map;
            if (!base.CanFireNowSub(parms) || map == null)
                return false;

            foreach (Pawn pawn in map.mapPawns.AllPawnsSpawned)
            {
                if (IsEligibleColonist(pawn))
                    return true;
            }
            return false;
        }

        protected override bool TryExecuteWorker(IncidentParms parms)
        {
            Map map = parms.target as Map;
            if (map == null)
                return false;

            HediffDef lagDef = DefDatabase<HediffDef>.GetNamedSilentFail("Yukari_SpatialLag");
            if (lagDef == null)
                return false;

            int affected = 0;
            foreach (Pawn pawn in map.mapPawns.AllPawnsSpawned)
            {
                if (!IsEligibleColonist(pawn) || pawn.health == null ||
                    pawn.health.hediffSet.HasHediff(lagDef))
                    continue;

                pawn.health.AddHediff(lagDef);
                affected++;
            }

            if (affected == 0)
                return false;

            Find.LetterStack.ReceiveLetter(
                "Пространство запаздывает",
                "На несколько десятков секунд движения колонистов стали странно несинхронными: каждый шаг будто повторяется с задержкой. Юкари довольно смеётся: «Не переживайте, скоро пространство вспомнит, как ему положено работать».",
                LetterDefOf.NegativeEvent, new TargetInfo(map.Center, map));
            return true;
        }

        private static bool IsEligibleColonist(Pawn pawn)
        {
            return pawn != null && !pawn.Dead && pawn.Spawned &&
                pawn.Faction == Faction.OfPlayer && pawn.RaceProps != null &&
                pawn.RaceProps.Humanlike;
        }
    }

}
