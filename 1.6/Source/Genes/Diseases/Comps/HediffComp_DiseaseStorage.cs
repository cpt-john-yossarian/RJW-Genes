using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using Verse;

namespace RJW_Genes
{
    public class HediffComp_DiseaseStorage : HediffComp
    {
        public HediffCompProperties_DiseaseStorage Props => (HediffCompProperties_DiseaseStorage)this.props;

        List<int> remainingTicks = new List<int>();
        List<GeneDef> storedDiseases = new List<GeneDef>();

        public void StoreDisease(GeneDef disease)
        {
            if (storedDiseases.Contains(disease)) {
                remainingTicks[storedDiseases.IndexOf(disease)] = Props.ticksThatDiseasesAreStored;
            } else
            {
                storedDiseases.Add(disease);
                remainingTicks.Add(Props.ticksThatDiseasesAreStored);
            }
        }
        public List<GeneDef> GetStoredDiseases() { return storedDiseases.ToList(); }

        public override void CompPostTickInterval(ref float severityAdjustment, int delta)
        {
            for (int i = remainingTicks.Count - 1; i >= 0; i--)
            {
                remainingTicks[i] -= delta;
                if (remainingTicks[i] <= 0) RemoveAt(i);
            }
        }

        private void RemoveAt(int index)
        {
            remainingTicks.RemoveAt(index);
            storedDiseases.RemoveAt(index);
        }

        public override void CompExposeData()
        {
            base.CompExposeData();

            Scribe_Collections.Look<int>(ref remainingTicks, "remainingTicks");
            Scribe_Collections.Look<GeneDef>(ref storedDiseases, "storedDiseases");

            if (Scribe.mode == LoadSaveMode.PostLoadInit)
            {
                // A removed mod leaves a null gene behind, and both lists must stay the same length
                if (remainingTicks == null || storedDiseases == null || remainingTicks.Count != storedDiseases.Count)
                {
                    remainingTicks = new List<int>();
                    storedDiseases = new List<GeneDef>();
                }
                for (int i = storedDiseases.Count - 1; i >= 0; i--)
                    if (storedDiseases[i] == null) RemoveAt(i);
            }
        }

    }

}
