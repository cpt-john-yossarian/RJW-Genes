using HarmonyLib;
using RJW_Genes;
using RJWQuirks;
using Verse;

namespace RJW_Genes_Quirks
{
    /// <summary>
    /// Loaded only when RJW Quirks (rjw.quirks) is active, see LoadFolders.xml.
    /// Genes give quirks (QuirkGrantExtension), genes satisfy partners' quirks (QirkExtension),
    /// and pawn duplication (Orgasmic Mytosis too) copies quirks.
    /// </summary>
    [StaticConstructorOnStartup]
    public static class QuirksLoader
    {
        static QuirksLoader()
        {
            Log.Message("[RJW Genes] RJW Quirks detected, installing quirk patches...");
            new Harmony("rjw_genes_QuirksPatcher").PatchAll(typeof(QuirksLoader).Assembly);
            GeneQuirkLinks.Build();
            QuirkDef cumslut = DefDatabase<QuirkDef>.GetNamedSilentFail("Cumslut");
            if (cumslut != null)
                Patch_CharacterDevelopment_WantFilter.HasCumQuirk = p => p.GetQuirks()?.HasQuirk(cumslut) == true;
        }
    }
}
