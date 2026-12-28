using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using Verse;

namespace RJW_Genes
{
    public class Gene_NoSexNeed : Gene
    {

        public override void TickInterval(int delta)
        {
            base.TickInterval(delta);
            if (!pawn.IsHashIntervalTick(3000,delta))
                return;

            if (Active) // also the android gene, rjw_genes_SexDisabled
            {
                var sex_need = pawn?.needs?.TryGetNeed<rjw.Need_Sex>();
                if (sex_need != null)
                    sex_need.CurLevelPercentage = 0.6f;
            }
        }

    }
}
