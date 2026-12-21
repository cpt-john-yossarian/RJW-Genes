using System.Collections.Generic;
using System.Runtime.CompilerServices;
using HarmonyLib;
using RimWorld;
using RJW_Genes;
using RJWQuirks;
using Verse;

namespace RJW_Genes
{
    /// <summary>
    /// Gives the listed quirks while the gene is active. Quirk defNames; unknown names are skipped,
    /// so a quirk from a mod that is not loaded does nothing.
    /// </summary>
    public class QuirkGrantExtension : DefModExtension
    {
        public List<string> quirks;
    }
}

namespace RJW_Genes_Quirks
{
    /// <summary>
    /// Keeps the quirks given by active genes in step with the genes.
    /// A quirk the pawn already had is not recorded as gene-given, so it stays when the gene goes.
    /// </summary>
    public static class GeneQuirks
    {
        // Gene-given quirks per tracker; saved with the tracker (Patch_QuirkTracker_ExposeData).
        private static readonly ConditionalWeakTable<ThingComp_QuirkTracker, List<QuirkDef>> granted = new ConditionalWeakTable<ThingComp_QuirkTracker, List<QuirkDef>>();

        public static readonly AccessTools.FieldRef<ThingComp_QuirkTracker, List<Quirk>> QuirkList =
            AccessTools.FieldRefAccess<ThingComp_QuirkTracker, List<Quirk>>("quirks");

        public static List<QuirkDef> Granted(ThingComp_QuirkTracker tracker) =>
            granted.GetValue(tracker, _ => new List<QuirkDef>());

        public static void SetGranted(ThingComp_QuirkTracker tracker, List<QuirkDef> list)
        {
            granted.Remove(tracker);
            granted.Add(tracker, list ?? new List<QuirkDef>());
        }

        /// <param name="genes">The tracker that changed; mytosis builds a new one before it is the pawn's.</param>
        public static void Sync(Pawn pawn, Pawn_GeneTracker genes)
        {
            if (Scribe.mode != LoadSaveMode.Inactive || pawn == null || genes == null) return;
            ThingComp_QuirkTracker tracker = pawn.GetQuirks();
            if (tracker == null) return;

            var wanted = new HashSet<QuirkDef>();
            foreach (Gene gene in genes.GenesListForReading)
            {
                if (!gene.Active) continue;
                List<string> names = gene.def.GetModExtension<QuirkGrantExtension>()?.quirks;
                if (names == null) continue;
                foreach (string name in names)
                {
                    QuirkDef def = DefDatabase<QuirkDef>.GetNamedSilentFail(name);
                    if (def != null) wanted.Add(def);
                }
            }

            List<QuirkDef> given = Granted(tracker);
            for (int i = given.Count - 1; i >= 0; i--)
            {
                if (wanted.Contains(given[i])) continue;
                Quirk quirk = tracker.GetQuirk(given[i]);
                if (quirk != null) tracker.Remove(quirk);
                given.RemoveAt(i);
            }

            foreach (QuirkDef def in wanted)
            {
                // Already there (own quirk or given before): nothing to do. A conflicting quirk blocks it.
                if (tracker.HasQuirk(def)) continue;
                if (tracker.TryAdd(def, warnOnFail: RJW_Genes_Settings.rjw_genes_detailed_debug))
                    given.Add(def);
            }
        }
    }

    [HarmonyPatch(typeof(Pawn_GeneTracker), "Notify_GenesChanged")]
    public static class Patch_GeneTracker_GiveQuirks
    {
        public static void Postfix(Pawn_GeneTracker __instance) => GeneQuirks.Sync(__instance.pawn, __instance);
    }

    [HarmonyPatch(typeof(ThingComp_QuirkTracker), nameof(ThingComp_QuirkTracker.PostExposeData))]
    public static class Patch_QuirkTracker_ExposeData
    {
        public static void Postfix(ThingComp_QuirkTracker __instance)
        {
            List<QuirkDef> list = Scribe.mode == LoadSaveMode.Saving ? GeneQuirks.Granted(__instance) : null;
            Scribe_Collections.Look(ref list, "RJW_Genes_GeneQuirks", LookMode.Def);
            if (Scribe.mode == LoadSaveMode.LoadingVars)
            {
                list?.RemoveAll(def => def == null);
                GeneQuirks.SetGranted(__instance, list);
            }
        }
    }

    /// <summary>Orgasmic Mytosis: the clone has exactly the original's quirks.</summary>
    [HarmonyPatch(typeof(Patch_OrgasmMytosis), nameof(Patch_OrgasmMytosis.Multiply))]
    public static class Patch_Mytosis_CopyQuirks
    {
        public static void Postfix(Pawn toMultiply, Pawn __result)
        {
            ThingComp_QuirkTracker from = toMultiply?.GetQuirks();
            ThingComp_QuirkTracker to = __result?.GetQuirks();
            if (from == null || to == null) return;

            // Set the list directly: the quirks' hediffs were already copied with the health.
            List<Quirk> list = GeneQuirks.QuirkList(to);
            list.Clear();
            foreach (Quirk quirk in from.List)
                list.Add(new Quirk(quirk.def, __result));
            GeneQuirks.SetGranted(to, new List<QuirkDef>(GeneQuirks.Granted(from)));
        }
    }
}
