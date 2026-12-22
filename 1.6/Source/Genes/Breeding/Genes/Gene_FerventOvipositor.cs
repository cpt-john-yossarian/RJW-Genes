using HarmonyLib;
using rjw;
using Verse;

namespace RJW_Genes
{
    /// <summary>
    /// rjw_genes_fervent_ovipositor: a female ovipositor lays eggs 3 times as fast while the gene is active.
    /// The work is in Patch_FerventOvipositor; the class stays because the GeneDef and old saves name it.
    /// </summary>
    public class Gene_FerventOvipositor : Gene
    {
    }

    /// <summary>
    /// Shortens the wait RJW sets for the next egg, only while the pawn has the active gene. Nothing is stored,
    /// so removing or overriding the gene, or transplanting the part, brings back the normal speed.
    /// </summary>
    [HarmonyPatch(typeof(HediffComp_Ovipositor), nameof(HediffComp_Ovipositor.CompPostTick))]
    public static class Patch_FerventOvipositor
    {
        public const int MULTIPLIER = 3;
        private static readonly AccessTools.FieldRef<HediffComp_Ovipositor, int> NextEggTick =
            AccessTools.FieldRefAccess<HediffComp_Ovipositor, int>("nextEggTick");

        public static void Prefix(HediffComp_Ovipositor __instance, out int __state)
        {
            __state = NextEggTick(__instance);
            // Before this fix the gene changed the saved interval for good (max 3333); put the part's own back.
            if (__instance.eggInterval.max < __instance.eggInterval.min && __instance.Props != null)
                __instance.eggInterval = __instance.Props.eggIntervalTicks;
        }

        public static void Postfix(HediffComp_Ovipositor __instance, int __state)
        {
            int next = NextEggTick(__instance);
            if (next == __state || !(__instance.Pawn?.genes?.HasActiveGene(GeneDefOf.rjw_genes_fervent_ovipositor) ?? false))
                return;
            int now = Find.TickManager.TicksGame;
            NextEggTick(__instance) = now + (next - now) / MULTIPLIER;
        }
    }
}
