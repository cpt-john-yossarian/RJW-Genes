using HarmonyLib;
using RimWorld;
using rjw;
using System.Linq;
using Verse;

namespace RJW_Genes
{
    /// <summary>
    /// RJW rolls a new size when a copied part is added, because HediffComp_SexPart has no CopyFrom.
    /// This carries the size over for every Hediff.CopyFrom: the game's Duplicate and Orgasmic Mytosis.
    /// Adults only: original and copy must both be 18 or older, otherwise RJW's own roll stays.
    /// Patched on the hediff, as HediffComp.CopyFrom is empty and could be inlined away.
    /// </summary>
    [HarmonyPatch(typeof(HediffWithComps), nameof(HediffWithComps.CopyFrom))]
    public static class Patch_CopyPartSizes
    {
        public static void Postfix(HediffWithComps __instance, Hediff other)
        {
            if (!(__instance is ISexPartHediff copy) || !(other is ISexPartHediff original) || !AreAdults(other.pawn, __instance.pawn))
                return;
            HediffComp_SexPart to = copy.GetPartComp();
            HediffComp_SexPart from = original.GetPartComp();
            if (to == null || from == null)
                return;

            to.baseSize = from.baseSize;
            to.originalOwnerSize = from.originalOwnerSize;
            to.originalOwnerRace = from.originalOwnerRace;
            to.partFluidMultiplier = from.partFluidMultiplier;
            to.Fluid = from.Fluid;
            to.isTransplant = from.isTransplant; // RJW rescales parts that aren't transplants to their owner
            // Marks the part as initialised, so adding it doesn't roll again. It also sets previousOwner to the copy.
            to.Init(reroll: false);
            to.previousOwner = from.previousOwner;
        }

        private static bool AreAdults(Pawn original, Pawn copy) =>
            original?.ageTracker?.AgeBiologicalYears >= 18 && copy?.ageTracker?.AgeBiologicalYears >= 18;

        /// <summary>
        /// The copied sizes already include the resizing genes, so the copy's genes get the same "was applied" state.
        /// Otherwise they could resize the parts again on a birthday.
        /// </summary>
        public static void CopyResizingState(Pawn original, Pawn copy)
        {
            if (original?.genes == null || copy?.genes == null || !AreAdults(original, copy))
                return;
            foreach (Gene_GenitaliaResizingGene gene in copy.genes.GenesListForReading.OfType<Gene_GenitaliaResizingGene>())
                if (original.genes.GenesListForReading.Find(x => x.def == gene.def) is Gene_GenitaliaResizingGene source)
                    gene.ResizingWasApplied = source.ResizingWasApplied;
        }

        /// <summary>
        /// RJW orientation can be set on its own (RimJobWorld sexuality setting), so a copy keeps it with the traits.
        /// Designations (comfort, breeding) are not copied.
        /// </summary>
        public static void CopyOrientation(Pawn original, Pawn copy)
        {
            CompRJW from = original?.TryGetComp<CompRJW>();
            CompRJW to = copy?.TryGetComp<CompRJW>();
            if (from != null && to != null)
                to.orientation = from.orientation;
        }
    }

    [HarmonyPatch(typeof(GameComponent_PawnDuplicator), nameof(GameComponent_PawnDuplicator.Duplicate))]
    public static class Patch_Duplicate_ResizingState
    {
        public static void Postfix(Pawn pawn, Pawn __result)
        {
            Patch_CopyPartSizes.CopyResizingState(pawn, __result);
            Patch_CopyPartSizes.CopyOrientation(pawn, __result);
        }
    }
}
