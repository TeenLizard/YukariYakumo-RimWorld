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

            YukariEventScheduleComponent schedule = Current.Game.GetComponent<YukariEventScheduleComponent>();
            if (schedule == null)
            {
                Log.Error("[Yukari] Event schedule GameComponent was not initialized.");
                yield break;
            }

            if (schedule.NextEventTick < 0)
                schedule.NextEventTick = Find.TickManager.TicksGame + minDays * GenDate.TicksPerDay;

            if (Find.TickManager.TicksGame < schedule.NextEventTick)
                yield break;

            IncidentDef chosen = ChooseEvent(map);
            // Schedule the next event even if the selected incident is unavailable.
            // This prevents a broken/missing optional event Def from being retried every tick.
            schedule.NextEventTick = Find.TickManager.TicksGame +
                Rand.RangeInclusive(minDays, maxDays) * GenDate.TicksPerDay;

            if (chosen != null)
            {
                IncidentParms parms = GenerateParms(chosen.category, map);
                yield return new FiringIncident(chosen, this, parms);
            }
        }

        private IncidentDef ChooseEvent(Map map)
        {
            // Build a weighted pool from only the event Defs that actually exist.
            // A missing optional event must not cancel an otherwise valid event roll.
            float wealth = map.wealthWatcher != null ? map.wealthWatcher.WealthTotal : 0f;
            float colonists = map.mapPawns.FreeColonistsCount;
            float helpChance = (colonists < 4 ? 0.65f : 0.35f) + (wealth < 50000f ? 0.15f : 0f);
            helpChance = System.Math.Max(0.10f, System.Math.Min(0.90f, helpChance));

            // Helpful events dominate when the colony is struggling. As wealth and
            // population rise, more of the event budget shifts toward mischief.
            float giftWeight = helpChance * 0.40f;
            float presentWeight = helpChance * 0.35f;
            float cacheWeight = helpChance * 0.25f;
            float mischiefBudget = 1f - helpChance;
            // Mischief shares add up to exactly one, keeping the intended
            // help/mischief balance independent of the number of event Defs.
            float boundaryWeight = mischiefBudget * 0.28f;
            float misplacementWeight = mischiefBudget * 0.22f;
            float visitorsWeight = mischiefBudget * 0.27f;
            float trialWeight = mischiefBudget * 0.10f;
            float animalDisplacementWeight = mischiefBudget * 0.08f;
            float spatialLagWeight = mischiefBudget * 0.05f;

            List<IncidentDef> available = new List<IncidentDef>();
            List<float> weights = new List<float>();
            AddIfAvailable("Yukari_GapIncident", giftWeight, available, weights);
            AddIfAvailable("Yukari_Present", presentWeight, available, weights);
            AddIfAvailable("Yukari_UnexpectedCache", cacheWeight, available, weights);
            AddIfAvailable("Yukari_BoundarySwap", boundaryWeight, available, weights);
            AddIfAvailable("Yukari_GapMisplacement", misplacementWeight, available, weights);
            AddIfAvailable("Yukari_GapVisitors", visitorsWeight, available, weights);
            AddIfAvailable("Yukari_BoundaryTrial", trialWeight, available, weights);
            AddIfAvailable("Yukari_AnimalDisplacement", animalDisplacementWeight, available, weights);
            AddIfAvailable("Yukari_SpatialLag", spatialLagWeight, available, weights);

            if (available.Count == 0)
                return null;

            float totalWeight = 0f;
            for (int i = 0; i < weights.Count; i++) totalWeight += weights[i];
            if (totalWeight <= 0f)
                return available[Rand.Range(0, available.Count)];

            float roll = Rand.Value * totalWeight;
            for (int i = 0; i < available.Count; i++)
            {
                roll -= weights[i];
                if (roll <= 0f)
                    return available[i];
            }
            return available[available.Count - 1];
        }

        private static void AddIfAvailable(string defName, float weight,
            List<IncidentDef> defs, List<float> weights)
        {
            if (weight <= 0f) return;
            IncidentDef def = DefDatabase<IncidentDef>.GetNamedSilentFail(defName);
            if (def == null) return;
            defs.Add(def);
            weights.Add(weight);
        }
    }
}
