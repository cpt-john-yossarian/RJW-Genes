using System.Collections.Generic;
using Verse;

namespace RJW_Genes
{
    /// <summary>
    /// Extra babies a mother still has to deliver (birthTotal) and how many of those are done (birthCount).
    /// </summary>
    public class LaborState : IExposable
    {
        public int birthTotal;
        public int birthCount;

        public LaborState() { }

        public LaborState(int birthTotal)
        {
            this.birthTotal = birthTotal;
        }

        public void ExposeData()
        {
            Scribe_Values.Look(ref birthTotal, "birthTotal");
            Scribe_Values.Look(ref birthCount, "birthCount");
        }
    }

    /// <summary>
    /// Keeps the running multi-births in the save, by the ThingID of the mother.
    /// </summary>
    public class GameComponent_LaborStates : GameComponent
    {
        public Dictionary<string, LaborState> states = new Dictionary<string, LaborState>();

        public GameComponent_LaborStates(Game game) { }

        public override void ExposeData()
        {
            Scribe_Collections.Look(ref states, "states", LookMode.Value, LookMode.Deep);
            if (states == null) states = new Dictionary<string, LaborState>();
        }
    }
}
