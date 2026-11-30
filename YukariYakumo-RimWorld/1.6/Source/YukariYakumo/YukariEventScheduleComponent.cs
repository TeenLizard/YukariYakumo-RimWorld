using Verse;

namespace YukariYakumo
{
    // Stores the storyteller's global event schedule in the game save.
    // GameComponents are created automatically by RimWorld for each game.
    public class YukariEventScheduleComponent : GameComponent
    {
        public int NextEventTick = -1;

        public YukariEventScheduleComponent(Game game)
        {
        }

        public override void ExposeData()
        {
            base.ExposeData();
            Scribe_Values.Look(ref NextEventTick, "yukariNextEventTick", -1);
        }
    }
}
