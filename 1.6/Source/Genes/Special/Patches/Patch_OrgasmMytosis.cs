using HarmonyLib;
using RimWorld;
using RimWorld.BaseGen;
using RimWorld.QuestGen;
using rjw;
using rjw.Modules.Shared.Extensions;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using Verse;


namespace RJW_Genes
{

    /// <summary>
    /// There was a big change with RJW 5.3.6 and I got a new Issue #52 documenting it. 
    /// Basically, the reroll and orgasm logic was changed. 
    /// </summary>
	
	[HarmonyPatch(typeof(JobDriver_Sex), "SetupOrgasmTicks")]
	public static class Patch_OrgasmMytosis
	{

		private const float SEVERITY_INCREASE_PER_ORGASM = 0.075f;

        public static void Postfix(JobDriver_Sex __instance)
		{
			Pawn orgasmingPawn = __instance.pawn;

            if (orgasmingPawn == null || orgasmingPawn.genes == null) { return; }

            if (GeneUtility.HasGeneNullCheck(orgasmingPawn, GeneDefOf.rjw_genes_sexual_mytosis) && ! orgasmingPawn.health.hediffSet.HasHediff(HediffDefOf.rjw_genes_mytosis_shock_hediff))
			{
				var mytosisHediff = GetOrgasmMytosisHediff(orgasmingPawn);
				mytosisHediff.Severity += SEVERITY_INCREASE_PER_ORGASM;

				if (mytosisHediff.Severity >= 1.0)
                {
                    orgasmingPawn.health.RemoveHediff(mytosisHediff);

                    var copy = Multiply(orgasmingPawn);

                    ApplyMytosisShock(copy);
                    ApplyMytosisShock(orgasmingPawn);

                    orgasmingPawn.Strip();
                    
                }
                else
				{
                    float orgasm_time_reduction = Math.Max(1.0f - mytosisHediff.Severity, 0.1f);
                    __instance.sex_ticks = (int) (__instance.sex_ticks * orgasm_time_reduction);
                }

			}

		}

        private static void ApplyMytosisShock(Pawn copy)
        {
            var stunA = HediffMaker.MakeHediff(HediffDefOf.rjw_genes_mytosis_shock_hediff, copy);
            stunA.Severity = 1;
            copy.health.AddHediff(stunA);
        }

        /// <summary>
        /// Helps to get the Orgasm Mytosis Hediff of a Pawn. If it does not exist, one is added. 
        /// </summary>
        /// <param name="orgasmed">The pawn that had the orgasm, for which a hediff is looked up or created.</param>
        /// <returns></returns>
        public static Hediff GetOrgasmMytosisHediff(Pawn orgasmed)
		{
			Hediff orgasmicMytosisHediff = orgasmed.health.hediffSet.GetFirstHediffOfDef(HediffDefOf.rjw_genes_orgasmic_mytosis_hediff);
			if (orgasmicMytosisHediff == null)
			{
				orgasmicMytosisHediff = HediffMaker.MakeHediff(HediffDefOf.rjw_genes_orgasmic_mytosis_hediff, orgasmed);
				orgasmicMytosisHediff.Severity = 0;
				orgasmed.health.AddHediff(orgasmicMytosisHediff);
			}
			return orgasmicMytosisHediff;
		}

		public static Pawn Multiply(Pawn toMultiply)
		{
			if (RJW_Genes_Settings.rjw_genes_detailed_debug) ModLog.Message("Hitting Multiply of Mytosis Pawn!");

            PawnGenerationRequest request = new PawnGenerationRequest(
                kind: toMultiply.kindDef,
                faction: toMultiply.Faction,
                forceGenerateNewPawn: true,
                developmentalStages: DevelopmentalStage.Adult,
                allowDowned: true,
                canGeneratePawnRelations: false,
                colonistRelationChanceFactor: 0,
                allowFood: false,
                allowAddictions: false,
                relationWithExtraPawnChanceFactor: 0,
                forbidAnyTitle: true,
                forceNoBackstory: true,
                fixedGender: toMultiply.gender,
                fixedIdeo: toMultiply.Ideo
                );

            /*
             * Devnote: Adding these will lead to deadly issues! 
				fixedBiologicalAge: toMultiply.ageTracker.AgeBiologicalTicks,
				fixedChronologicalAge: toMultiply.ageTracker.AgeChronologicalTicks,
            */

            Pawn copy = PawnGenerator.GeneratePawn(request);
            

            copy.gender = toMultiply.gender;
            // Every tracker stays the clone's own, only the values are copied. Sharing one links both pawns.
            copy.ageTracker.AgeBiologicalTicks = toMultiply.ageTracker.AgeBiologicalTicks;
            copy.ageTracker.AgeChronologicalTicks = toMultiply.ageTracker.AgeChronologicalTicks;
            copy.Name = CreateCloneName(toMultiply,2);

            // Before the genes, as they add their own traits
            CopyBackstoryAndTraits(copy, toMultiply.story);
            copy.genes = CopyGeneTracker(copy,toMultiply.genes);
            // After the genes, as they change parts and add hediffs. The game's Duplicate uses the same order.
            copy.health = CopyRelevantHediffs(copy, toMultiply);
            Patch_CopyPartSizes.CopyResizingState(toMultiply, copy);
            // Ghouls and other mutants stay what they are, as in the game's Duplicate.
            if (toMultiply.mutant != null)
                MutantUtility.SetPawnAsMutantInstantly(copy, toMultiply.mutant.Def, toMultiply.GetRotStage());
            // RJW orientation can be set on its own (RimJobWorld sexuality setting), so copy it with the traits.
            CompRJW originalRjw = toMultiply.TryGetComp<CompRJW>();
            CompRJW copyRjw = copy.TryGetComp<CompRJW>();
            if (originalRjw != null && copyRjw != null)
                copyRjw.orientation = originalRjw.orientation;

            copy.records = new Pawn_RecordsTracker(copy);

            // Same parents, so original and clone are siblings. Lovers and friends stay with the original.
            foreach (DirectPawnRelation relation in toMultiply.relations.DirectRelations)
                if (relation.def == PawnRelationDefOf.Parent)
                    copy.relations.AddDirectRelation(relation.def, relation.otherPawn);
            CopySkills(copy, toMultiply.skills);

            copy.equipment.DestroyAllEquipment();
            copy.apparel.DestroyAll();


            PawnUtility.TrySpawnHatchedOrBornPawn(copy, toMultiply);
            // Move the copy in front of the origin, rather than on top
            if (toMultiply.Spawned)
                if (toMultiply.CurrentBed() != null)
                {
                    copy.Position = copy.Position + new IntVec3(0, 0, 1).RotatedBy(toMultiply.CurrentBed().Rotation);
                }


            // Birthmother doesn't show as relation (See log below)
            // copy.relations.AddDirectRelation(PawnRelationDefOf.ParentBirth, toMultiply);


            copy.style = CopyStyleTracker(copy, toMultiply.style);
            CopyAppearance(copy.story, toMultiply.story);

            // SetXenotypeDirect clears the name, so it goes first.
            if (ModsConfig.BiotechActive)
                copy.genes.SetXenotypeDirect(toMultiply.genes.Xenotype);
            copy.genes.xenotypeName = toMultiply.genes.xenotypeName;
            copy.genes.iconDef = toMultiply.genes.iconDef;
            copy.story.favoriteColor = toMultiply.story.favoriteColor;
            copy.Notify_DisabledWorkTypesChanged();
            copy.Drawer.renderer.SetAllGraphicsDirty();

            Find.LetterStack.ReceiveLetter("Orgasmic Mytosis", $"{toMultiply.NameShortColored} performed mytosis on orgasm! The pawn and its clone entered a regenerative state.",
                RimWorld.LetterDefOf.NeutralEvent, copy);

            return copy;
		}

        private static Name CreateCloneName(Pawn toCopyFrom, int additions=1)
        {
            if (toCopyFrom.Name is NameTriple)
            {
                NameTriple casted = (NameTriple)toCopyFrom.Name;
                String Postfix = " " + RandomNamePostFix(additions);
                Name newName = new NameTriple(first:casted.First + Postfix, nick: casted.Nick + Postfix, last: casted.Last);
                if (newName.UsedThisGame)
                    return CreateCloneName(toCopyFrom, additions);
                return newName;
            }
            return toCopyFrom.Name;
        }

        private static Pawn_GeneTracker CopyGeneTracker(Pawn toCopyTo, Pawn_GeneTracker toCopyFrom)
        {
            var tracker = new Pawn_GeneTracker(toCopyTo);
            // Due to Overwrite logics, we first add Endogenes and then a second pass on xenogenes

            // Pass 1: Endogenes
            foreach (Gene gene in toCopyFrom.GenesListForReading) {
                GeneDef def = gene.def;
                if (!toCopyFrom.Xenogenes.Contains(gene))
                    tracker.AddGene(def, false);
            }

            // Pass 2: Xenogenes
            foreach (Gene gene in toCopyFrom.GenesListForReading)
            {
                GeneDef def = gene.def;
                if (toCopyFrom.Xenogenes.Contains(gene))
                    tracker.AddGene(def, true);
            }

            tracker.Reset();
            return tracker;
        }

        private static void CopyBackstoryAndTraits(Pawn copy, Pawn_StoryTracker original)
        {
            copy.story.Childhood = original.Childhood;
            copy.story.Adulthood = original.Adulthood;

            copy.story.traits.allTraits.Clear();
            foreach (Trait trait in original.traits.allTraits)
                if (trait.sourceGene == null)
                    copy.story.traits.GainTrait(new Trait(trait.def, trait.Degree, trait.ScenForced));
        }

        private static void CopyAppearance(Pawn_StoryTracker copy, Pawn_StoryTracker original)
        {
            copy.headType = original.headType;
            copy.bodyType = original.bodyType;
            copy.hairDef = original.hairDef;
            copy.furDef = original.furDef;
            copy.SkinColorBase = original.SkinColorBase;
            copy.skinColorOverride = original.skinColorOverride;
            copy.HairColor = original.HairColor;
        }

        private static void CopySkills(Pawn copy, Pawn_SkillTracker original)
        {
            copy.skills.skills.Clear();
            foreach (SkillRecord skill in original.skills)
                copy.skills.skills.Add(new SkillRecord(copy, skill.def)
                {
                    levelInt = skill.levelInt,
                    passion = skill.passion,
                    xpSinceLastLevel = skill.xpSinceLastLevel,
                    xpSinceMidnight = skill.xpSinceMidnight
                });
        }

        private static Pawn_HealthTracker CopyRelevantHediffs(Pawn toCopyTo, Pawn copiedFrom)
        {
            var toCopyFrom = copiedFrom.health;
            var tracker = toCopyTo.health;
            // Step 0: Remove everything, Reset 
            tracker.RemoveAllHediffs();
            tracker.Reset();
            // Step 1: Copy the hediffs, following the game's GameComponent_PawnDuplicator.CopyHediffs
            bool sameBody = toCopyTo.RaceProps.body == copiedFrom.RaceProps.body;
            foreach (Hediff hed in toCopyFrom.hediffSet.hediffs)
            {
                // Issue #130: LoveThrall is a strange Hediff that has a lot of background logic, we skip it 
                if (hed.def.defName == "Hediff_LoveThrall" || !hed.def.duplicationAllowed)
                    continue;

                // Issue #184: Copying Pregnancies is super bad, so we do not touch pregnancies (RJW's, the game's) or labor
                if (hed is Hediff_BasePregnancy || hed is HediffWithParents)
                    continue;

                // The clone grows a natural part instead of a bionic one. Injuries and missing sub-parts
                // of the bionic are skipped too, they could destroy the natural part (e.g. a heart).
                if (IsBionicPart(hed) || (!hed.def.keepOnBodyPartRestoration && IsOnBionicPart(hed.Part, toCopyFrom.hediffSet)))
                    continue;

                BodyPartRecord part = hed.Part;
                if (part != null)
                {
                    if (!sameBody)
                        part = toCopyTo.RaceProps.body.AllParts.Find(bpr => bpr.def == hed.Part.def);
                    if (part == null || !tracker.hediffSet.HasBodyPart(part))
                        continue;
                }

                Hediff copiedHediff = HediffMaker.MakeHediff(hed.def, toCopyTo, part);
                copiedHediff.CopyFrom(hed);
                tracker.hediffSet.AddDirect(copiedHediff);
            }

            // Step 2: Tend bleeding wounds
            foreach (Hediff copiedHediff in tracker.hediffSet.hediffs)
            {
                if (copiedHediff.Bleeding)
                    copiedHediff.Tended(1.0f,1.0f);
            }
            
            return tracker;
        }

        private static bool IsBionicPart(Hediff hed) => hed is Hediff_AddedPart && !hed.def.organicAddedBodypart;

        private static bool IsOnBionicPart(BodyPartRecord part, HediffSet hediffSet)
        {
            for (; part != null; part = part.parent)
                if (hediffSet.hediffs.Any(hed => hed.Part == part && IsBionicPart(hed)))
                    return true;
            return false;
        }

        private static Pawn_StyleTracker CopyStyleTracker(Pawn toCopyTo, Pawn_StyleTracker toCopyFrom)
        {
            var tracker = new Pawn_StyleTracker(toCopyTo);

            tracker.beardDef = toCopyFrom.beardDef;
            tracker.BodyTattoo = toCopyFrom.BodyTattoo;
            tracker.FaceTattoo = toCopyFrom.FaceTattoo;

            return tracker; 
        }

        private static String RandomNamePostFix(int numberOfParts)
        {
            List<String> additions = new List<String>()
            {
                "A","B","C","D","E","F","X","Y","Z",
                "Two",
                "Alpha","Beta","Gamma","Delta","Epsilon","Zeta","Eta","Theta","Iota","Kappa","Lambda","Mu","Nu","Xi","Omicron","Pi","Rho","Sigma","Tau","Upsilon","Phi","Chi","Psi","Omega"
            };

            additions.Shuffle();
            return String.Join(" ",additions.Take(numberOfParts));
        }
    }

}

/*
*
*Warning:
*Tried to add pawn relation ParentBirth with self, pawn=Henri
UnityEngine.StackTraceUtility:ExtractStackTrace ()
Verse.Log:Warning (string)
RimWorld.Pawn_RelationsTracker:AddDirectRelation (RimWorld.PawnRelationDef,Verse.Pawn)
RJW_Genes.Patch_OrgasmMytosis:Multiply (Verse.Pawn)
RJW_Genes.Patch_OrgasmMytosis:Postfix (rjw.JobDriver_Sex,int&)
(wrapper dynamic-method) rjw.JobDriver_Sex:rjw.JobDriver_Sex.Roll_Orgasm_Duration_Reset_Patch1 (rjw.JobDriver_Sex)
(wrapper dynamic-method) rjw.JobDriver_Sex:rjw.JobDriver_Sex.Orgasm_Patch2 (rjw.JobDriver_Sex)
(wrapper dynamic-method) rjw.JobDriver_Sex:rjw.JobDriver_Sex.SexTick_Patch1 (rjw.JobDriver_Sex,Verse.Pawn,Verse.Thing,bool,bool)
rjw.JobDriver_Rape/<>c__DisplayClass1_0:<MakeNewToils>b__6 ()
(wrapper dynamic-method) Verse.AI.JobDriver:Verse.AI.JobDriver.DriverTick_Patch0 (Verse.AI.JobDriver)
Verse.AI.Pawn_JobTracker:JobTrackerTick ()
Verse.Pawn:Tick ()
Verse.TickList:Tick ()
(wrapper dynamic-method) Verse.TickManager:Verse.TickManager.DoSingleTick_Patch2 (Verse.TickManager)
Verse.TickManager:TickManagerUpdate ()
Verse.Game:UpdatePlay ()
Verse.Root_Play:Update ()
 */