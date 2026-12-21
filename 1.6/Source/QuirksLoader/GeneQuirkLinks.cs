using System.Collections.Generic;
using HarmonyLib;
using rjw;
using RJW_Genes;
using RJWQuirks;
using Verse;

namespace RJW_Genes_Quirks
{
    /// <summary>
    /// QirkExtension (Satisfiedquirk): a partner with the gene satisfies that quirk.
    /// Restores the link that RJW's old quirk system had, on RJW Quirks' QuirkDef.IsSatisfiedBy.
    /// </summary>
    public static class GeneQuirkLinks
    {
        private static readonly Dictionary<GeneDef, List<QuirkDef>> links = new Dictionary<GeneDef, List<QuirkDef>>();

        public static void Build()
        {
            links.Clear();
            foreach (GeneDef gene in DefDatabase<GeneDef>.AllDefsListForReading)
            {
                string name = gene.GetModExtension<QirkExtension>()?.Satisfiedquirk;
                if (string.IsNullOrEmpty(name)) continue;
                // Old RJW names end in "Quirk" (FurLoverQuirk); RJW Quirks uses FurLover.
                QuirkDef quirk = DefDatabase<QuirkDef>.GetNamedSilentFail(name)
                    ?? (name.EndsWith("Quirk") ? DefDatabase<QuirkDef>.GetNamedSilentFail(name.Substring(0, name.Length - 5)) : null);
                if (quirk == null)
                {
                    Log.Warning($"[RJW Genes] Gene {gene.defName}: no RJW Quirks quirk named {name}, link skipped.");
                    continue;
                }
                if (!links.TryGetValue(gene, out List<QuirkDef> list))
                    links[gene] = list = new List<QuirkDef>();
                list.Add(quirk);
            }
        }

        public static bool PartnerHasGeneFor(QuirkDef quirk, Pawn partner)
        {
            if (links.Count == 0 || partner?.genes == null) return false;
            foreach (Gene gene in partner.genes.GenesListForReading)
                if (gene.Active && links.TryGetValue(gene.def, out List<QuirkDef> quirks) && quirks.Contains(quirk))
                    return true;
            return false;
        }
    }

    [HarmonyPatch(typeof(QuirkDef), nameof(QuirkDef.IsSatisfiedBy), new[] { typeof(Pawn), typeof(Pawn) })]
    public static class Patch_QuirkDef_IsSatisfiedBy_Partner
    {
        public static void Postfix(QuirkDef __instance, Pawn partner, ref bool __result)
        {
            if (!__result && GeneQuirkLinks.PartnerHasGeneFor(__instance, partner)) __result = true;
        }
    }

    [HarmonyPatch(typeof(QuirkDef), nameof(QuirkDef.IsSatisfiedBy), new[] { typeof(SexProps) })]
    public static class Patch_QuirkDef_IsSatisfiedBy_Sex
    {
        public static void Postfix(QuirkDef __instance, SexProps sexProps, ref bool __result)
        {
            if (!__result && sexProps != null && sexProps.hasPartner() && GeneQuirkLinks.PartnerHasGeneFor(__instance, sexProps.partner))
                __result = true;
        }
    }
}
