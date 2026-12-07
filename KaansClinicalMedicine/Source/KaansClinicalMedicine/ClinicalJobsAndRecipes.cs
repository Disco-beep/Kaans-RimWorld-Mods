using System.Collections.Generic;
using RimWorld;
using UnityEngine;
using Verse;
using Verse.AI;

namespace KaansClinicalMedicine
{
    public class JobDriver_PerformCPR : JobDriver
    {
        private Pawn Patient => TargetThingA as Pawn;

        public override bool TryMakePreToilReservations(bool errorOnFailed)
        {
            return pawn.Reserve(job.targetA, job, 1, -1, null, errorOnFailed);
        }

        protected override IEnumerable<Toil> MakeNewToils()
        {
            this.FailOnDespawnedNullOrForbidden(TargetIndex.A);
            yield return Toils_Goto.GotoThing(TargetIndex.A, PathEndMode.Touch);

            CompClinicalPatient cp = Patient?.GetComp<CompClinicalPatient>();
            bool hasDefib = cp != null && cp.HasLinkedHospitalFacility(ClinicalDefOf.CM_DefibCrashCart);

            Toil cpr = ToilMaker.MakeToil("PerformCPR");
            cpr.defaultCompleteMode = ToilCompleteMode.Delay;
            cpr.defaultDuration = hasDefib ? 130 : 210;
            cpr.WithProgressBarToilDelay(TargetIndex.A);
            cpr.tickIntervalAction = delegate(int delta)
            {
                Pawn pat = Patient;
                if (pat == null || pat.Dead) { EndJobWith(JobCondition.Incompletable); return; }
                pawn.rotationTracker.FaceTarget(pat);
                // Active chest compressions pause cardiac arrest progression while CPR is underway!
                Hediff arrest = pat.health?.hediffSet?.GetFirstHediffOfDef(ClinicalDefOf.CM_CardiacArrest);
                if (arrest != null)
                {
                    arrest.Severity = Mathf.Max(0.05f, arrest.Severity - 0.00024f * delta);
                }
            };
            cpr.AddFinishAction(() =>
            {
                Pawn pat = Patient;
                if (pat == null || pat.Dead) return;
                Hediff arrest = pat.health?.hediffSet?.GetFirstHediffOfDef(ClinicalDefOf.CM_CardiacArrest);
                if (arrest == null) return;

                float med = pawn.skills?.GetSkill(SkillDefOf.Medicine)?.Level ?? 3f;
                float chance = hasDefib ? Mathf.Clamp(0.68f + med * 0.018f, 0.65f, 0.97f)
                                        : Mathf.Clamp(0.32f + med * 0.028f, 0.30f, 0.82f);
                if (pat.health.hediffSet.HasHediff(ClinicalDefOf.CM_EpinephrineActive))
                    chance = Mathf.Min(0.99f, chance + 0.25f);

                if (hasDefib && pat.Map != null)
                {
                    FleckMaker.ThrowMicroSparks(pat.DrawPos, pat.Map);
                    MoteMaker.ThrowText(pat.DrawPos, pat.Map, "CLEAR!", new Color(0.45f, 0.92f, 1f), 3.6f);
                }

                if (Rand.Value <= chance)
                {
                    pat.health.RemoveHediff(arrest);
                    // Stabilize extreme blood loss just enough to survive transfer/transfusion
                    Hediff bl = pat.health.hediffSet.GetFirstHediffOfDef(HediffDefOf.BloodLoss);
                    if (bl != null && bl.Severity > 0.82f) bl.Severity = 0.80f;

                    Hediff post = HediffMaker.MakeHediff(ClinicalDefOf.CM_PostResuscitation, pat);
                    pat.health.AddHediff(post);

                    pat.GetComp<CompClinicalPatient>()?.RegisterRevived();
                    pawn.skills?.Learn(SkillDefOf.Medicine, 220f);

                    if (ClinicalDefOf.CM_SurvivedCodeBlue != null)
                        pat.needs?.mood?.thoughts?.memories?.TryGainMemory(ClinicalDefOf.CM_SurvivedCodeBlue);
                    if (ClinicalDefOf.CM_SavedMyLife != null)
                        pat.needs?.mood?.thoughts?.memories?.TryGainMemory(ClinicalDefOf.CM_SavedMyLife, pawn);

                    if (pat.Map != null)
                        MoteMaker.ThrowText(pat.DrawPos, pat.Map, "PULSE RESTORED!", new Color(0.35f, 0.96f, 0.55f), 4.5f);
                    Messages.Message("CM_Msg_Revived".Translate(pawn.LabelShortCap, pat.LabelShortCap), pat, MessageTypeDefOf.PositiveEvent);
                }
                else
                {
                    if (pat.Map != null)
                        MoteMaker.ThrowText(pat.DrawPos, pat.Map, "NO PULSE — TRY AGAIN!", new Color(1f, 0.42f, 0.36f), 3.5f);
                    Messages.Message("CM_Msg_CPRFailed".Translate(pawn.LabelShortCap, pat.LabelShortCap), pat, MessageTypeDefOf.NegativeHealthEvent, historical: false);
                }
            });
            yield return cpr;
        }
    }

    public class JobDriver_ApplyTourniquet : JobDriver
    {
        private Pawn Patient => TargetThingA as Pawn;

        public override bool TryMakePreToilReservations(bool errorOnFailed)
        {
            return pawn.Reserve(job.targetA, job, 1, -1, null, errorOnFailed);
        }

        protected override IEnumerable<Toil> MakeNewToils()
        {
            this.FailOnDespawnedNullOrForbidden(TargetIndex.A);
            yield return Toils_Goto.GotoThing(TargetIndex.A, PathEndMode.Touch);

            Toil apply = ToilMaker.MakeToil("ApplyTourniquet");
            apply.defaultCompleteMode = ToilCompleteMode.Delay;
            apply.defaultDuration = 75;
            apply.WithProgressBarToilDelay(TargetIndex.A);
            apply.AddFinishAction(() =>
            {
                Pawn pat = Patient;
                if (pat == null || pat.Dead || pat.health == null) return;
                if (!pat.health.hediffSet.HasHediff(ClinicalDefOf.CM_TourniquetApplied))
                {
                    pat.health.AddHediff(HediffMaker.MakeHediff(ClinicalDefOf.CM_TourniquetApplied, pat));
                    pat.GetComp<CompClinicalPatient>()?.MarkTourniquetApplied();
                    pawn.skills?.Learn(SkillDefOf.Medicine, 65f);
                    if (pat.Map != null)
                        MoteMaker.ThrowText(pat.DrawPos, pat.Map, "TOURNIQUET APPLIED!", new Color(1f, 0.72f, 0.28f), 3.5f);
                    Messages.Message("CM_Msg_TourniquetApplied".Translate(pawn.LabelShortCap, pat.LabelShortCap), pat, MessageTypeDefOf.PositiveEvent, historical: false);
                }
            });
            yield return apply;
        }
    }

    public class JobDriver_DrawBlood : JobDriver
    {
        public override bool TryMakePreToilReservations(bool errorOnFailed)
        {
            return pawn.Reserve(job.targetB, job, 1, -1, null, errorOnFailed);
        }

        protected override IEnumerable<Toil> MakeNewToils()
        {
            this.FailOnDespawnedNullOrForbidden(TargetIndex.B);
            yield return Toils_Goto.GotoThing(TargetIndex.B, PathEndMode.Touch);

            Toil draw = ToilMaker.MakeToil("DrawBlood");
            draw.defaultCompleteMode = ToilCompleteMode.Delay;
            draw.defaultDuration = 220;
            draw.WithProgressBarToilDelay(TargetIndex.B);
            draw.AddFinishAction(() =>
            {
                CompClinicalPatient cp = pawn.GetComp<CompClinicalPatient>();
                if (cp == null || pawn.Map == null || ClinicalDefOf.CM_BloodPack == null) return;

                Thing pack = ThingMaker.MakeThing(ClinicalDefOf.CM_BloodPack);
                CompBloodPack bp = pack.TryGetComp<CompBloodPack>();
                if (bp != null)
                {
                    bp.bloodType = cp.BloodType;
                    bp.donorName = pawn.LabelShortCap;
                }
                GenPlace.TryPlaceThing(pack, TargetThingB.Position, pawn.Map, ThingPlaceMode.Near);

                HealthUtility.AdjustSeverity(pawn, HediffDefOf.BloodLoss, 0.14f);
                pawn.health.AddHediff(HediffMaker.MakeHediff(ClinicalDefOf.CM_BloodDonorFatigue, pawn));
                cp.RegisterDonation();
                if (ClinicalDefOf.CM_BloodDonorPride != null)
                    pawn.needs?.mood?.thoughts?.memories?.TryGainMemory(ClinicalDefOf.CM_BloodDonorPride);

                Messages.Message("CM_Msg_BloodDrawn".Translate(pawn.LabelShortCap, BloodTypeUtility.GetLabel(cp.BloodType)), pawn, MessageTypeDefOf.PositiveEvent, historical: false);
            });
            yield return draw;
        }
    }

    public class JobDriver_TransfuseBlood : JobDriver
    {
        private Pawn Patient => TargetThingA as Pawn;
        private Thing Pack => TargetThingB;

        public override bool TryMakePreToilReservations(bool errorOnFailed)
        {
            return pawn.Reserve(job.targetA, job, 1, -1, null, errorOnFailed)
                && pawn.Reserve(job.targetB, job, 1, 1, null, errorOnFailed);
        }

        protected override IEnumerable<Toil> MakeNewToils()
        {
            this.FailOnDespawnedNullOrForbidden(TargetIndex.A);
            this.FailOnDestroyedNullOrForbidden(TargetIndex.B);

            yield return Toils_Goto.GotoThing(TargetIndex.B, PathEndMode.ClosestTouch);
            yield return Toils_Haul.StartCarryThing(TargetIndex.B);
            yield return Toils_Goto.GotoThing(TargetIndex.A, PathEndMode.Touch);

            Toil transfuse = ToilMaker.MakeToil("TransfuseBlood");
            transfuse.defaultCompleteMode = ToilCompleteMode.Delay;
            transfuse.defaultDuration = 160;
            transfuse.WithProgressBarToilDelay(TargetIndex.A);
            transfuse.AddFinishAction(() =>
            {
                Pawn pat = Patient;
                Thing pack = pawn.carryTracker?.CarriedThing ?? Pack;
                if (pat == null || pat.Dead || pack == null) return;

                CompClinicalPatient cp = pat.GetComp<CompClinicalPatient>();
                CompBloodPack bp = pack.TryGetComp<CompBloodPack>();
                BloodType donorBt = bp?.bloodType ?? BloodType.O_Neg;
                BloodType recipBt = cp?.BloodType ?? BloodType.O_Pos;
                bool compatible = !(ClinicalMedicineMod.Settings?.enableBloodTypes ?? true) || BloodTypeUtility.IsCompatible(donorBt, recipBt);

                if (compatible)
                {
                    Hediff bl = pat.health.hediffSet.GetFirstHediffOfDef(HediffDefOf.BloodLoss);
                    if (bl != null) bl.Severity = Mathf.Max(0f, bl.Severity - 0.45f);
                    Hediff anemia = pat.health.hediffSet.GetFirstHediffOfDef(ClinicalDefOf.CM_Anemia);
                    if (anemia != null) pat.health.RemoveHediff(anemia);
                    pawn.skills?.Learn(SkillDefOf.Medicine, 140f);
                    if (pat.Map != null)
                        MoteMaker.ThrowText(pat.DrawPos, pat.Map, $"+{BloodTypeUtility.GetLabel(donorBt)} BLOOD TRANSFUSED!", new Color(0.95f, 0.36f, 0.42f), 4f);
                    Messages.Message("CM_Msg_Transfused".Translate(pawn.LabelShortCap, BloodTypeUtility.GetLabel(donorBt), pat.LabelShortCap), pat, MessageTypeDefOf.PositiveEvent, historical: false);
                }
                else
                {
                    Hediff react = HediffMaker.MakeHediff(ClinicalDefOf.CM_HemolyticReaction, pat);
                    react.Severity = 0.65f;
                    pat.health.AddHediff(react);
                    if (pat.Map != null)
                        MoteMaker.ThrowText(pat.DrawPos, pat.Map, "BLOOD MISMATCH!", new Color(1f, 0.2f, 0.2f), 4.5f);
                    Messages.Message("CM_Msg_TransfuseMismatch".Translate(pawn.LabelShortCap, BloodTypeUtility.GetLabel(donorBt), pat.LabelShortCap, BloodTypeUtility.GetLabel(recipBt)), pat, MessageTypeDefOf.ThreatBig);
                }

                pack.Destroy(DestroyMode.Vanish);
            });
            yield return transfuse;
        }
    }

    public class JobDriver_MRIScan : JobDriver
    {
        public override bool TryMakePreToilReservations(bool errorOnFailed)
        {
            return pawn.Reserve(job.targetA, job, 1, -1, null, errorOnFailed);
        }

        protected override IEnumerable<Toil> MakeNewToils()
        {
            this.FailOnDespawnedNullOrForbidden(TargetIndex.A);
            yield return Toils_Goto.GotoThing(TargetIndex.A, PathEndMode.InteractionCell);

            Toil scan = ToilMaker.MakeToil("MRIScan");
            scan.defaultCompleteMode = ToilCompleteMode.Delay;
            scan.defaultDuration = 280;
            scan.WithProgressBarToilDelay(TargetIndex.A);
            scan.AddFinishAction(() =>
            {
                if (pawn.health == null) return;
                Hediff h = pawn.health.hediffSet.GetFirstHediffOfDef(ClinicalDefOf.CM_DiagnosticScanBuff);
                if (h == null) pawn.health.AddHediff(HediffMaker.MakeHediff(ClinicalDefOf.CM_DiagnosticScanBuff, pawn));
                else h.TryGetComp<HediffComp_Disappears>().ticksToDisappear = 300000;

                CompClinicalPatient cp = pawn.GetComp<CompClinicalPatient>();
                cp?.RegisterScan();
                string diagnosed = cp != null && cp.HasUndiagnosedCondition ? cp.RevealDiagnosis() : null;

                string summary = "Clean vitals";
                var found = new List<string>();
                if (!string.IsNullOrEmpty(diagnosed)) found.Add($"NEW DIAGNOSIS: {diagnosed}");
                foreach (Hediff hd in pawn.health.hediffSet.hediffs)
                {
                    if (hd.def.defName.StartsWith("CM_") && hd.def.isBad)
                        found.Add(hd.LabelCap);
                }
                if (found.Count > 0) summary = "Detected: " + string.Join(", ", found);
                Messages.Message("CM_Msg_MRIComplete".Translate(pawn.LabelShortCap, summary), pawn, MessageTypeDefOf.PositiveEvent, historical: false);
            });
            yield return scan;
        }
    }

    public class JobDriver_ClinicalExamine : JobDriver
    {
        private Pawn Patient => TargetThingA as Pawn;

        public override bool TryMakePreToilReservations(bool errorOnFailed)
        {
            return pawn.Reserve(job.targetA, job, 1, -1, null, errorOnFailed);
        }

        protected override IEnumerable<Toil> MakeNewToils()
        {
            this.FailOnDespawnedNullOrForbidden(TargetIndex.A);
            yield return Toils_Goto.GotoThing(TargetIndex.A, PathEndMode.Touch);

            Toil exam = ToilMaker.MakeToil("ClinicalExamine");
            exam.defaultCompleteMode = ToilCompleteMode.Delay;
            exam.defaultDuration = 170;
            exam.WithProgressBarToilDelay(TargetIndex.A);
            exam.AddFinishAction(() =>
            {
                Pawn pat = Patient;
                CompClinicalPatient cp = pat?.GetComp<CompClinicalPatient>();
                if (pat == null || pat.Dead || cp == null || !cp.HasUndiagnosedCondition) return;

                float med = pawn.skills?.GetSkill(SkillDefOf.Medicine)?.Level ?? 3f;
                float chance = Mathf.Clamp(0.42f + med * 0.045f, 0.42f, 0.98f);
                pawn.skills?.Learn(SkillDefOf.Medicine, 120f);

                if (Rand.Value <= chance)
                {
                    string diag = cp.RevealDiagnosis();
                    if (!string.IsNullOrEmpty(diag))
                    {
                        if (pat.Map != null)
                            MoteMaker.ThrowText(pat.DrawPos, pat.Map, $"DIAGNOSED: {diag}!", new Color(0.42f, 0.92f, 0.98f), 4.2f);
                        Messages.Message("CM_Msg_Diagnosed".Translate(pawn.LabelShortCap, pat.LabelShortCap, diag), pat, MessageTypeDefOf.PositiveEvent);
                    }
                }
                else
                {
                    Messages.Message("CM_Msg_ExamInconclusive".Translate(pawn.LabelShortCap, pat.LabelShortCap), pat, MessageTypeDefOf.NeutralEvent, historical: false);
                }
            });
            yield return exam;
        }
    }

    public class WorkGiver_CodeBlueRescue : WorkGiver_Scanner
    {
        public override ThingRequest PotentialWorkThingRequest => ThingRequest.ForGroup(ThingRequestGroup.Pawn);
        public override PathEndMode PathEndMode => PathEndMode.Touch;

        public override bool ShouldSkip(Pawn pawn, bool forced = false)
        {
            return !(ClinicalMedicineMod.Settings?.enableAutoDoctorRescue ?? true);
        }

        public override bool HasJobOnThing(Pawn pawn, Thing t, bool forced = false)
        {
            if (!(t is Pawn pat) || pat == pawn || pat.Dead || !pat.IsColonistPlayerControlled) return false;
            CompClinicalPatient cp = pat.GetComp<CompClinicalPatient>();
            if (cp == null || !cp.IsInCodeBlue) return false;
            return pawn.CanReserveAndReach(pat, PathEndMode.Touch, Danger.Deadly, 1, -1, null, forced);
        }

        public override Job JobOnThing(Pawn pawn, Thing t, bool forced = false)
        {
            return JobMaker.MakeJob(ClinicalDefOf.CM_PerformCPR, t);
        }
    }

    public class WorkGiver_AutoTourniquet : WorkGiver_Scanner
    {
        public override ThingRequest PotentialWorkThingRequest => ThingRequest.ForGroup(ThingRequestGroup.Pawn);
        public override PathEndMode PathEndMode => PathEndMode.Touch;

        public override bool ShouldSkip(Pawn pawn, bool forced = false)
        {
            return !(ClinicalMedicineMod.Settings?.enableAutoDoctorRescue ?? true)
                || !(ClinicalMedicineMod.Settings?.enableTourniquet ?? true);
        }

        public override bool HasJobOnThing(Pawn pawn, Thing t, bool forced = false)
        {
            if (!(t is Pawn pat) || pat == pawn || pat.Dead || !pat.Downed || !pat.IsColonistPlayerControlled) return false;
            if (pat.InBed()) return false;
            HediffSet hs = pat.health?.hediffSet;
            if (hs == null || hs.BleedRateTotal < 0.75f || hs.HasHediff(ClinicalDefOf.CM_TourniquetApplied)) return false;
            return pawn.CanReserveAndReach(pat, PathEndMode.Touch, Danger.Deadly, 1, -1, null, forced);
        }

        public override Job JobOnThing(Pawn pawn, Thing t, bool forced = false)
        {
            return JobMaker.MakeJob(ClinicalDefOf.CM_ApplyTourniquet, t);
        }
    }

    public class Recipe_CureClinicalCondition : Recipe_Surgery
    {
        public override bool AvailableOnNow(Thing thing, BodyPartRecord part = null)
        {
            if (!(thing is Pawn p) || recipe.removesHediff == null) return false;
            return p.health?.hediffSet?.HasHediff(recipe.removesHediff) == true;
        }

        public override void ApplyOnPawn(Pawn pawn, BodyPartRecord part, Pawn billDoer, List<Thing> ingredients, Bill bill)
        {
            if (billDoer != null && CheckSurgeryFail(billDoer, pawn, ingredients, part, bill))
                return;

            Hediff h = pawn.health?.hediffSet?.GetFirstHediffOfDef(recipe.removesHediff);
            if (h != null) pawn.health.RemoveHediff(h);
            TaleRecorder.RecordTale(TaleDefOf.DidSurgery, billDoer, pawn);
        }
    }

    public class Alert_CodeBlue : Alert_Critical
    {
        private readonly List<Pawn> victims = new List<Pawn>();

        public Alert_CodeBlue()
        {
            defaultLabel = "CM_AlertCodeBlue".Translate();
            defaultExplanation = "CM_AlertCodeBlueDesc".Translate();
        }

        public override AlertReport GetReport()
        {
            victims.Clear();
            List<Map> maps = Find.Maps;
            for (int m = 0; m < maps.Count; m++)
            {
                var pawns = maps[m].mapPawns.FreeColonistsSpawned;
                for (int i = 0; i < pawns.Count; i++)
                {
                    if (pawns[i].GetComp<CompClinicalPatient>()?.IsInCodeBlue == true)
                        victims.Add(pawns[i]);
                }
            }
            return AlertReport.CulpritsAre(victims);
        }
    }
}
