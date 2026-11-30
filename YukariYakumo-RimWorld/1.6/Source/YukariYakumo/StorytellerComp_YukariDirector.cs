using System.Collections.Generic;
using RimWorld;
using Verse;

namespace YukariYakumo
{
    public class StorytellerCompProperties_YukariDirector : StorytellerCompProperties
    {
        public int minDaysBetweenSpecialEvents = 3;
        public int maxDaysBetweenSpecialEvents = 7;

        public StorytellerCompProperties_YukariDirector()
        {
            compClass = typeof(StorytellerComp_YukariDirector);
        }
    }

    public class StorytellerComp_YukariDirector : StorytellerComp
    {
        private StorytellerCompProperties_YukariDirector Props =>
            (StorytellerCompProperties_YukariDirector)props;

        public override IEnumerable<FiringIncident> MakeIntervalIncidents(IIncidentTarget target)
        {
            if (!(target is Map map) || !map.IsPlayerHome)
                yield break;

            int minDays = System.Math.Max(1, Props.minDaysBetweenSpecialEvents);
            int maxDays = System.Math.Max(minDays, Props.maxDaysBetweenSpecialEvents);

            YukariEventScheduleComponent schedule =
                Current.Game.GetComponent<YukariEventScheduleComponent>();
            if (schedule == null)
            {
                Log.ErrorOnce("[Yukari] Event schedule GameComponent was not initialized.",
                    173904821);
                yield break;
            }

            int now = Find.TickManager.TicksGame;
            if (schedule.NextEventTick < 0)
            {
                schedule.NextEventTick = now +
                    Rand.RangeInclusive(minDays, maxDays) * GenDate.TicksPerDay;
                yield break;
            }

            if (now < schedule.NextEventTick)
                yield break;

            // Only choose incidents whose workers confirm that they can run now.
            // This prevents the director from scheduling an event that immediately
            // fails because, for example, there are no eligible colonists or items.
            IncidentDef chosen = ChooseEvent(map, out IncidentParms chosenParms);
            if (chosen == null)
            {
                // Retry tomorrow rather than consuming the full event interval.
                schedule.NextEventTick = now + GenDate.TicksPerDay;
                yield break;
            }

            schedule.NextEventTick = now +
                Rand.RangeInclusive(minDays, maxDays) * GenDate.TicksPerDay;

            yield return new FiringIncident(chosen, this, chosenParms);
        }

        private IncidentDef ChooseEvent(Map map, out IncidentParms chosenParms)
        {
            chosenParms = null;

            float wealth = map.wealthWatcher != null ? map.wealthWatcher.WealthTotal : 0f;
            float colonists = map.mapPawns.FreeColonistsCount;
            float helpChance = (colonists < 4 ? 0.65f : 0.35f) +
                (wealth < 50000f ? 0.15f : 0f);
            helpChance = System.Math.Max(0.10f, System.Math.Min(0.90f, helpChance));

            float giftWeight = helpChance * 0.40f;
            float presentWeight = helpChance * 0.35f;
            float cacheWeight = helpChance * 0.25f;
            float mischiefBudget = 1f - helpChance;
            float boundaryWeight = mischiefBudget * 0.28f;
            float misplacementWeight = mischiefBudget * 0.22f;
            float visitorsWeight = mischiefBudget * 0.27f;
            float trialWeight = mischiefBudget * 0.10f;
            float animalDisplacementWeight = mischiefBudget * 0.08f;
            float spatialLagWeight = mischiefBudget * 0.05f;

            List<IncidentDef> available = new List<IncidentDef>();
            List<IncidentParms> parmsList = new List<IncidentParms>();
            List<float> weights = new List<float>();

            AddIfFireable("Yukari_GapIncident", giftWeight, map, available, parmsList, weights);
            AddIfFireable("Yukari_Present", presentWeight, map, available, parmsList, weights);
            AddIfFireable("Yukari_UnexpectedCache", cacheWeight, map, available, parmsList, weights);
            AddIfFireable("Yukari_BoundarySwap", boundaryWeight, map, available, parmsList, weights);
            AddIfFireable("Yukari_GapMisplacement", misplacementWeight, map, available, parmsList, weights);
            AddIfFireable("Yukari_GapVisitors", visitorsWeight, map, available, parmsList, weights);
            AddIfFireable("Yukari_BoundaryTrial", trialWeight, map, available, parmsList, weights);
            AddIfFireable("Yukari_AnimalDisplacement", animalDisplacementWeight, map, available, parmsList, weights);
            AddIfFireable("Yukari_SpatialLag", spatialLagWeight, map, available, parmsList, weights);

            if (available.Count == 0)
                return null;

            float totalWeight = 0f;
            for (int i = 0; i < weights.Count; i++)
                totalWeight += weights[i];

            float roll = Rand.Value * totalWeight;
            for (int i = 0; i < available.Count; i++)
            {
                roll -= weights[i];
                if (roll <= 0f)
                {
                    chosenParms = parmsList[i];
                    return available[i];
                }
            }

            chosenParms = parmsList[parmsList.Count - 1];
            return available[available.Count - 1];
        }

        private void AddIfFireable(string defName, float weight, Map map,
            List<IncidentDef> defs, List<IncidentParms> parmsList, List<float> weights)
        {
            if (weight <= 0f)
                return;

            IncidentDef def = DefDatabase<IncidentDef>.GetNamedSilentFail(defName);
            if (def == null || def.Worker == null)
                return;

            IncidentParms parms = GenerateParms(def.category, map);
            if (parms == null || !def.Worker.CanFireNow(parms))
                return;

            defs.Add(def);
            parmsList.Add(parms);
            weights.Add(weight);
        }
    }
}
