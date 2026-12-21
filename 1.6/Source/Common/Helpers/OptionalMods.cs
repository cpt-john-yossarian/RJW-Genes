using HarmonyLib;
using System;
using System.Linq;
using System.Reflection;
using RimWorld;
using rjw;
using Verse;

namespace RJW_Genes
{
    /// <summary>
    /// Looks up another mod's types and methods by name, only when that mod is active: a missed name scans every loaded type.
    /// </summary>
    internal static class OptionalMod
    {
        public static bool Active(string packageId) => ModsConfig.IsActive(packageId) || ModsConfig.IsActive(packageId + "_steam");

        public static Type FindType(string packageId, string fullName) => Active(packageId) ? GenTypes.GetTypeInAnyAssembly(fullName) : null;

        public static MethodInfo FindMethod(string packageId, string typeColonMethod, params Type[] args)
            => Active(packageId) ? AccessTools.Method(typeColonMethod, args) : null;
    }

    /// <summary>Karma and Reputation (user, 2026-12-21).</summary>
    public static class KarmaCompat
    {
        private static MethodInfo add = OptionalMod.FindMethod("astryl.karmareputation",
            "AstrylMods.KarmaReputation.KarmaAPI:AddKarma", typeof(Pawn), typeof(float), typeof(string), typeof(Pawn));

        /// <summary>
        /// The same loss as that mod's forced organ harvest: 40, or 75 if the victim died of it. People only.
        /// The reason starts like its organ harvest reasons, so beliefs that soften those soften this too.
        /// </summary>
        public static void CockEaten(Pawn biter, Pawn victim)
        {
            if (add == null || biter == victim || !victim.RaceProps.Humanlike)
                return;
            try
            {
                add.Invoke(null, new object[] { biter, victim.Dead ? -75f : -40f, "organ_harvest_rjw_genes_cock_eaten", victim });
            }
            catch (Exception e)
            {
                Log.Warning("[RJW Genes] Karma and Reputation compatibility turned off: " + e.Message);
                add = null;
            }
        }
    }

    /// <summary>Rimpsyche personality (user, 2026-12-21).</summary>
    public static class RimpsycheCompat
    {
        private const string Id = "maux36.rimpsyche";
        private static readonly MethodInfo comp = OptionalMod.FindMethod(Id, "Maux36.RimPsyche.PawnExtensions:compPsyche", typeof(Pawn));
        private static readonly PropertyInfo enabled = comp == null ? null : AccessTools.Property(comp.ReturnType, "Enabled");
        private static readonly PropertyInfo personality = comp == null ? null : AccessTools.Property(comp.ReturnType, "Personality");
        private static MethodInfo get = personality == null || enabled == null ? null
            : AccessTools.Method(personality.PropertyType, "GetPersonality", new[] { typeof(string) });

        /// <summary>
        /// How the target's personality changes the chance to be seduced: x0.8 to x1.25, or 1 without Rimpsyche.
        /// Spontaneous, playful and open pawns say yes more often; modest and disciplined ones less, and loyal ones
        /// too when they have another partner.
        /// </summary>
        public static float SeductionFactor(Pawn target, bool wouldCheat)
        {
            if (get == null)
                return 1f;
            try
            {
                object psyche = comp.Invoke(null, new object[] { target });
                if (psyche == null || !(bool)enabled.GetValue(psyche) || !(personality.GetValue(psyche) is object values))
                    return 1f;
                float Value(string name) => (float)get.Invoke(values, new object[] { "Rimpsyche_" + name });

                float sum = Value("Spontaneity") + Value("Playfulness") + Value("Openness") - Value("Propriety") - Value("Discipline");
                return wouldCheat ? GeneRules.PersonalityFactor(sum - Value("Loyalty"), 6) : GeneRules.PersonalityFactor(sum, 5);
            }
            catch (Exception e)
            {
                Log.Warning("[RJW Genes] Rimpsyche compatibility turned off: " + e.Message);
                get = null;
                return 1f;
            }
        }
    }

    /// <summary>
    /// Character Development's want to swallow cum (1.6/Mods/CharacterDevelopment; user, 2026-12-21). That mod also gives wants
    /// to children, so this want is for pawns of 18 or older only, and only for those who like cum.
    /// </summary>
    [HarmonyPatch]
    public static class Patch_CharacterDevelopment_WantFilter
    {
        private const string Id = "ferny.characterdevelopment", Want = "rjw_genes_want_cum";
        private const float Commonality = 0.4f;
        private static MethodBase target;

        /// <summary>Set by RJW_Genes_Quirks.dll with RJW Quirks: does this pawn have the Cumslut quirk?</summary>
        public static Func<Pawn, bool> HasCumQuirk = p => false;

        public static bool Prepare() => (target ??= OptionalMod.FindMethod(Id, "WantsAndQuirks.WQ_BaseDef:PassesRecipientFilter", typeof(Pawn))) != null;

        public static MethodBase TargetMethod() => target;

        public static void Postfix(Def __instance, Pawn pawn, ref bool __result)
        {
            if (__result && __instance.defName == Want)
                __result = pawn?.ageTracker?.AgeBiologicalYears >= 18 && LikesCum(pawn);
        }

        private static bool LikesCum(Pawn p) => HasCumQuirk(p) || xxx.is_nympho(p)
            || p.genes?.GenesListForReading.Any(g => g.Active && g.def.defName == "rjw_genes_cum_eater") == true
            || p.story?.traits?.allTraits.Any(t => t.def.defName == "Cumpilation_LikesCumflation") == true;

        /// <summary>The XML has commonality 0, so nobody gets the want unless the filter above is really in place.</summary>
        public static void TurnOn()
        {
            if (target == null || Harmony.GetPatchInfo(target)?.Postfixes.Any(x => x.PatchMethod.DeclaringType == typeof(Patch_CharacterDevelopment_WantFilter)) != true)
                return;
            Type type = OptionalMod.FindType(Id, "WantsAndQuirks.WantDef");
            if (type != null && GenDefDatabase.GetDefSilentFail(type, Want, false) is Def def)
                AccessTools.Field(type, "commonality")?.SetValue(def, Commonality);
        }
    }
}
