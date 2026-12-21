using HarmonyLib;
using RJW_Genes;
using Verse;

namespace RJW_Genes_Quirks
{
    /// <summary>
    /// Loaded only when RJW Quirks (rjw.quirks) is active, see LoadFolders.xml.
    /// Genes give quirks (QuirkGrantExtension), genes satisfy partners' quirks (QirkExtension),
    /// and Orgasmic Mytosis copies quirks.
    /// </summary>
    [StaticConstructorOnStartup]
    public static class QuirksLoader
    {
        static QuirksLoader()
        {
            Log.Message("[RJW Genes] RJW Quirks detected, installing quirk patches...");
            new Harmony("rjw_genes_QuirksPatcher").PatchAll(typeof(QuirksLoader).Assembly);
            GeneQuirkLinks.Build();
        }
    }
}
