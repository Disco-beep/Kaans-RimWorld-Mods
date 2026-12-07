using System.Collections.Generic;
using RimWorld;
using UnityEngine;
using Verse;
using Verse.AI;

namespace KaansClinicalMedicine
{
    /// <summary>
    /// Zero-micromanagement autonomous hospital AI:
    /// Doctors automatically transfuse compatible blood, examine undiagnosed patients,
    /// administer targeted clinical supplies (Epinephrine, Antibiotics, Saline, Casts, Morphine),
    /// and auto-queue urgent life-saving surgeries (Appendectomy, Chest Tube, Internal Hemorrhage).
    /// </summary>
    public class JobDriver_AdministerClinicalSupply : JobDriver
    {
        private Pawn Patient => TargetThingA as Pawn;
        private Thing Supply => TargetThingB;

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

            Toil admin = ToilMaker.MakeToil("AdministerClinicalSupply");
            admin.defaultCompleteMode = ToilCompleteMode.Delay;
            admin.defaultDuration = 120;
            admin.WithProgressBarToilDelay(TargetIndex.A);
            admin.AddFinishAction(() =>
            {
                Pawn pat = Patient;
                Thing item = pawn.carryTracker?.CarriedThing ?? Supply;
                if (pat == null || pat.Dead || item == null || pat.health == null) return;

                HediffDef toAdd = null;
                string mote = null;
                Color col = new Color(0.45f, 0.92f, 0.98f);

                if (item.def == ClinicalDefOf.CM_Epinephrine)
                {
                    toAdd = ClinicalDefOf.CM_EpinephrineActive;
                    mote = "EPINEPHRINE!";
                    col = new Color(1f, 0.86f, 0.32f);
                }
                else if (item.def == ClinicalDefOf.CM_Antibiotics)
                {
                    toAdd = ClinicalDefOf.CM_AntibioticsActive;
                    mote = "ANTIBIOTICS";
                }
                else if (item.def == ClinicalDefOf.CM_SalineIVBag)
                {
                    toAdd = ClinicalDefOf.CM_SalineHydrated;
                    mote = "IV SALINE";
                    col = new Color(0.36f, 0.94f, 0.88f);
                }
                else if (item.def == ClinicalDefOf.CM_OrthopedicCast)
                {
                    toAdd = ClinicalDefOf.CM_OrthopedicCastBuff;
                    mote = "CAST APPLIED";
                    col = new Color(0.76f, 0.90f, 0.98f);
                }
                else if (item.def == ClinicalDefOf.CM_Morphine)
                {
                    toAdd = ClinicalDefOf.CM_MorphineActive;
                    mote = "MORPHINE";
                    col = new Color(0.80f, 0.64f, 0.98f);
                }

                if (toAdd != null)
                {
                    Hediff existing = pat.health.hediffSet.GetFirstHediffOfDef(toAdd);
                    if (existing != null) pat.health.RemoveHediff(existing);
                    pat.health.AddHediff(HediffMaker.MakeHediff(toAdd, pat));
                    pawn.skills?.Learn(SkillDefOf.Medicine, 85f);
                    if (pat.Map != null && !string.IsNullOrEmpty(mote))
                        MoteMaker.ThrowText(pat.DrawPos, pat.Map, mote, col, 3.4f);
                }

                if (item.stackCount > 1) item.SplitOff(1).Destroy(DestroyMode.Vanish);
                else item.Destroy(DestroyMode.Vanish);
            });
            yield return admin;
        }
    }

    public class WorkGiver_AutoTransfuse : WorkGiver_Scanner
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
            if (!pat.InBed() && !pat.Downed) return false;

            HediffSet hs = pat.health?.hediffSet;
            if (hs == null) return false;
            float bl = hs.GetFirstHediffOfDef(HediffDefOf.BloodLoss)?.Severity ?? 0f;
            bool needsBlood = bl >= 0.38f || hs.HasHediff(ClinicalDefOf.CM_Anemia) || hs.HasHediff(ClinicalDefOf.CM_HypovolemicShock);
            if (!needsBlood) return false;

            if (!pawn.CanReserveAndReach(pat, PathEndMode.Touch, Danger.Some, 1, -1, null, forced)) return false;
            return FindCompatibleBloodPack(pawn, pat) != null;
        }

        public override Job JobOnThing(Pawn pawn, Thing t, bool forced = false)
        {
            Pawn pat = t as Pawn;
            Thing pack = FindCompatibleBloodPack(pawn, pat);
            if (pack == null) return null;
            Job j = JobMaker.MakeJob(ClinicalDefOf.CM_TransfuseBlood, pat, pack);
            j.count = 1;
            return j;
        }

        private static Thing FindCompatibleBloodPack(Pawn doctor, Pawn patient)
        {
            if (doctor?.Map == null || patient == null || ClinicalDefOf.CM_BloodPack == null) return null;
            CompClinicalPatient cp = patient.GetComp<CompClinicalPatient>();
            if (cp == null) return null;

            List<Thing> packs = doctor.Map.listerThings.ThingsOfDef(ClinicalDefOf.CM_BloodPack);
            Thing best = null;
            for (int i = 0; i < packs.Count; i++)
            {
                Thing pack = packs[i];
                if (pack.IsForbidden(doctor) || !doctor.CanReserveAndReach(pack, PathEndMode.ClosestTouch, Danger.Some)) continue;
                CompBloodPack bp = pack.TryGetComp<CompBloodPack>();
                if (bp == null) continue;
                if (!(ClinicalMedicineMod.Settings?.enableBloodTypes ?? true) || BloodTypeUtility.IsCompatible(bp.bloodType, cp.BloodType))
                {
                    if (best == null || bp.bloodType == cp.BloodType) best = pack;
                }
            }
            return best;
        }
    }

    public class WorkGiver_AutoClinicalExam : WorkGiver_Scanner
    {
        public override ThingRequest PotentialWorkThingRequest => ThingRequest.ForGroup(ThingRequestGroup.Pawn);
        public override PathEndMode PathEndMode => PathEndMode.Touch;

        public override bool ShouldSkip(Pawn pawn, bool forced = false)
        {
            return !(ClinicalMedicineMod.Settings?.enableAutoDoctorRescue ?? true)
                || !(ClinicalMedicineMod.Settings?.enableDifferentialDiagnosis ?? true);
        }

        public override bool HasJobOnThing(Pawn pawn, Thing t, bool forced = false)
        {
            if (!(t is Pawn pat) || pat == pawn || pat.Dead || !pat.IsColonistPlayerControlled) return false;
            CompClinicalPatient cp = pat.GetComp<CompClinicalPatient>();
            if (cp == null || !cp.HasUndiagnosedCondition) return false;
            return pawn.CanReserveAndReach(pat, PathEndMode.Touch, Danger.Some, 1, -1, null, forced);
        }

        public override Job JobOnThing(Pawn pawn, Thing t, bool forced = false)
        {
            return JobMaker.MakeJob(ClinicalDefOf.CM_ClinicalExamine, t);
        }
    }

    public class WorkGiver_AutoAdministerMeds : WorkGiver_Scanner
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
            if (!pat.InBed() && !pat.Downed) return false;
            ThingDef needed = PickNeededSupply(pat);
            if (needed == null) return false;
            if (!pawn.CanReserveAndReach(pat, PathEndMode.Touch, Danger.Some, 1, -1, null, forced)) return false;
            return FindSupply(pawn, needed) != null;
        }

        public override Job JobOnThing(Pawn pawn, Thing t, bool forced = false)
        {
            Pawn pat = t as Pawn;
            ThingDef needed = PickNeededSupply(pat);
            Thing item = FindSupply(pawn, needed);
            if (item == null) return null;
            Job j = JobMaker.MakeJob(ClinicalDefOf.CM_AdministerClinicalSupply, pat, item);
            j.count = 1;
            return j;
        }

        private static ThingDef PickNeededSupply(Pawn pat)
        {
            HediffSet hs = pat?.health?.hediffSet;
            if (hs == null) return null;

            // 1. Epinephrine for Circulatory Shock or Severe Hypoxia
            if ((hs.HasHediff(ClinicalDefOf.CM_HypovolemicShock) || hs.HasHediff(ClinicalDefOf.CM_Hypoxia))
                && !hs.HasHediff(ClinicalDefOf.CM_EpinephrineActive))
                return ClinicalDefOf.CM_Epinephrine;

            // 2. Broad-Spectrum Antibiotics for bacterial infections
            if ((hs.HasHediff(ClinicalDefOf.CM_Pneumonia) || hs.HasHediff(ClinicalDefOf.CM_Tuberculosis) ||
                 hs.HasHediff(ClinicalDefOf.CM_Meningitis) || hs.HasHediff(ClinicalDefOf.CM_Sepsis) ||
                 hs.HasHediff(ClinicalDefOf.CM_Cholera) || hs.HasHediff(HediffDefOf.WoundInfection))
                && !hs.HasHediff(ClinicalDefOf.CM_AntibioticsActive))
                return ClinicalDefOf.CM_Antibiotics;

            // 3. IV Saline for Cholera, Rhabdomyolysis, Kidney Stones, Hepatotoxicity, or moderate Blood Loss
            float bl = hs.GetFirstHediffOfDef(HediffDefOf.BloodLoss)?.Severity ?? 0f;
            if ((hs.HasHediff(ClinicalDefOf.CM_Cholera) || hs.HasHediff(ClinicalDefOf.CM_Rhabdomyolysis) ||
                 hs.HasHediff(ClinicalDefOf.CM_KidneyStones) || hs.HasHediff(ClinicalDefOf.CM_Hepatotoxicity) || bl >= 0.30f)
                && !hs.HasHediff(ClinicalDefOf.CM_SalineHydrated))
                return ClinicalDefOf.CM_SalineIVBag;

            // 4. Orthopedic Cast for Bone Fractures, Torn ACL, or Rotator Cuff Tear
            if ((hs.HasHediff(ClinicalDefOf.CM_BoneFracture) || hs.HasHediff(ClinicalDefOf.CM_TornACL) || hs.HasHediff(ClinicalDefOf.CM_RotatorCuffTear))
                && !hs.HasHediff(ClinicalDefOf.CM_OrthopedicCastBuff))
                return ClinicalDefOf.CM_OrthopedicCast;

            // 5. Clinical Morphine for severe pain (>= 36%) when lungs aren't dangerously hypoxic
            if (hs.PainTotal >= 0.36f && !hs.HasHediff(ClinicalDefOf.CM_MorphineActive) && !hs.HasHediff(ClinicalDefOf.CM_Hypoxia))
                return ClinicalDefOf.CM_Morphine;

            return null;
        }

        private static Thing FindSupply(Pawn doctor, ThingDef def)
        {
            if (doctor?.Map == null || def == null) return null;
            return GenClosest.ClosestThingReachable(
                doctor.Position, doctor.Map, ThingRequest.ForDef(def),
                PathEndMode.ClosestTouch, TraverseParms.For(doctor), 9999f,
                t => !t.IsForbidden(doctor) && doctor.CanReserve(t));
        }
    }

    /// <summary>
    /// Zero-dependency bridge with Kaan's Gym Expansion:
    /// Monitors Gym Expansion steroid cycles, Hormonal Strain, and lifting strain to trigger
    /// realistic clinical side-effects (Cardiomyopathy, Hepatotoxicity, Endocrine Crash, Rhabdomyolysis,
    /// Herniated Disc, Torn ACL, Rotator Cuff Tear, Tendinitis) that your autonomous hospital treats!
    /// </summary>
    public static class GymExpansionSteroidBridge
    {
        public static void TickGymAndSteroidEffects(Pawn p, CompClinicalPatient cp)
        {
            if (p == null || cp == null || p.health?.hediffSet == null) return;
            if (!(ClinicalMedicineMod.Settings?.enableOrganicDiseases ?? true)) return;

            HediffSet hs = p.health.hediffSet;
            float strain = 0f;
            int activeCycles = 0;
            bool hasOral = false;
            bool hasMuscleStrain = false;
            bool hasIceOrSauna = false;

            var hediffs = hs.hediffs;
            for (int i = 0; i < hediffs.Count; i++)
            {
                string dn = hediffs[i]?.def?.defName;
                if (string.IsNullOrEmpty(dn) || !dn.StartsWith("GymExp_")) continue;

                if (dn == "GymExp_SteroidStrain") strain = hediffs[i].Severity;
                else if (dn == "GymExp_DianabolCycle" || dn == "GymExp_WinstrolCycle" || dn == "GymExp_AnavarCycle")
                {
                    activeCycles++;
                    hasOral = true;
                }
                else if (dn == "GymExp_TestosteroneCycle" || dn == "GymExp_TrenboloneCycle" || dn == "GymExp_DecaCycle")
                {
                    activeCycles++;
                }
                else if (dn == "GymExp_MuscleStrain") hasMuscleStrain = true;
                else if (dn == "GymExp_IceBathRecovery" || dn == "GymExp_SaunaRelaxed" || dn == "GymExp_CryoRegen") hasIceOrSauna = true;
            }

            // Ice Bath / Cryo / Sauna speeds up Tendinitis recovery!
            if (hasIceOrSauna)
            {
                Hediff tend = hs.GetFirstHediffOfDef(ClinicalDefOf.CM_Tendinitis);
                if (tend != null) tend.Severity = Mathf.Max(0f, tend.Severity - 0.012f);
            }

            // If PCT cleared strain (< 0.15), rapidly clear Endocrine Crash!
            if (strain < 0.15f && activeCycles == 0)
            {
                Hediff crash = hs.GetFirstHediffOfDef(ClinicalDefOf.CM_EndocrineCrash);
                if (crash != null) crash.Severity = Mathf.Max(0f, crash.Severity - 0.015f);
            }

            float mult = ClinicalMedicineMod.Settings?.organicDiseaseMultiplier ?? 1f;
            if (mult <= 0.01f) return;

            // 1. Oral steroid Hepatotoxicity (Dianabol / Winstrol / Anavar + high strain)
            if (hasOral && strain >= 0.48f && !hs.HasHediff(ClinicalDefOf.CM_Hepatotoxicity))
            {
                if (Rand.Value < 0.0028f * mult)
                {
                    Hediff h = HediffMaker.MakeHediff(ClinicalDefOf.CM_Hepatotoxicity, p);
                    h.Severity = 0.24f;
                    p.health.AddHediff(h);
                    Messages.Message($"{p.LabelShortCap} developed Steroid Hepatotoxicity from oral anabolic strain — stop cycles & provide IV Saline!", p, MessageTypeDefOf.NegativeHealthEvent);
                }
            }

            // 2. Heavy stacked steroid Cardiomyopathy (LVH -> elevates BP & heart risk, starts undiagnosed!)
            if (activeCycles >= 2 && strain >= 0.65f && !hs.HasHediff(ClinicalDefOf.CM_SteroidCardiomyopathy) && !cp.HasUndiagnosedCondition)
            {
                if (Rand.Value < 0.0018f * mult)
                {
                    cp.SeedUndiagnosedDisease(ClinicalDefOf.CM_SteroidCardiomyopathy, 0.25f);
                }
            }

            // 3. Coming off heavy steroids without PCT -> Endocrine / HPTA Crash!
            if (activeCycles == 0 && strain >= 0.42f && !hs.HasHediff(ClinicalDefOf.CM_EndocrineCrash))
            {
                if (Rand.Value < 0.0045f * mult)
                {
                    Hediff c = HediffMaker.MakeHediff(ClinicalDefOf.CM_EndocrineCrash, p);
                    c.Severity = 0.50f;
                    p.health.AddHediff(c);
                    Messages.Message($"{p.LabelShortCap} suffered an Endocrine (HPTA) Crash after coming off steroids without PCT!", p, MessageTypeDefOf.NegativeHealthEvent);
                }
            }

            // 4. Extreme overtraining (Muscle Strain + Steroid Strain) -> Rhabdomyolysis or Lifting Injury!
            if (hasMuscleStrain && Rand.Value < 0.0032f * mult)
            {
                if (strain >= 0.40f && !hs.HasHediff(ClinicalDefOf.CM_Rhabdomyolysis))
                {
                    Hediff rh = HediffMaker.MakeHediff(ClinicalDefOf.CM_Rhabdomyolysis, p);
                    rh.Severity = 0.22f;
                    p.health.AddHediff(rh);
                    Messages.Message($"EMERGENCY: {p.LabelShortCap} developed Rhabdomyolysis from extreme enhanced overtraining — IV Saline needed!", p, MessageTypeDefOf.ThreatBig);
                }
                else
                {
                    float r = Rand.Value;
                    if (r < 0.30f && !hs.HasHediff(ClinicalDefOf.CM_HerniatedDisc))
                    {
                        Hediff d = HediffMaker.MakeHediff(ClinicalDefOf.CM_HerniatedDisc, p); d.Severity = 0.38f; p.health.AddHediff(d);
                    }
                    else if (r < 0.60f && !hs.HasHediff(ClinicalDefOf.CM_RotatorCuffTear))
                    {
                        Hediff rc = HediffMaker.MakeHediff(ClinicalDefOf.CM_RotatorCuffTear, p); rc.Severity = 0.40f; p.health.AddHediff(rc);
                    }
                    else if (r < 0.82f && !hs.HasHediff(ClinicalDefOf.CM_TornACL))
                    {
                        Hediff acl = HediffMaker.MakeHediff(ClinicalDefOf.CM_TornACL, p); acl.Severity = 0.38f; p.health.AddHediff(acl);
                    }
                    else if (!hs.HasHediff(ClinicalDefOf.CM_Tendinitis))
                    {
                        Hediff td = HediffMaker.MakeHediff(ClinicalDefOf.CM_Tendinitis, p); td.Severity = 0.45f; p.health.AddHediff(td);
                    }
                }
            }
        }

        /// <summary>
        /// Automatically queues urgent life-saving surgeries on the patient's BillStack when Auto-Hospital AI is enabled
        /// so colony surgeons operate automatically with zero manual clicking!
        /// </summary>
        public static void AutoQueueUrgentSurgeries(Pawn p)
        {
            if (p == null || !p.IsColonistPlayerControlled || p.BillStack == null || p.health?.hediffSet == null) return;
            if (!(ClinicalMedicineMod.Settings?.enableAutoDoctorRescue ?? true)) return;

            HediffSet hs = p.health.hediffSet;
            TryQueueSurgeryIfPresent(p, hs, ClinicalDefOf.CM_Appendicitis, ClinicalDefOf.CM_Surgery_Appendectomy, 0.20f);
            TryQueueSurgeryIfPresent(p, hs, ClinicalDefOf.CM_Pneumothorax, ClinicalDefOf.CM_Surgery_ChestTube, 0.15f);
            TryQueueSurgeryIfPresent(p, hs, ClinicalDefOf.CM_InternalHemorrhage, ClinicalDefOf.CM_Surgery_InternalHemorrhage, 0.25f);
        }

        private static void TryQueueSurgeryIfPresent(Pawn p, HediffSet hs, HediffDef hediffDef, RecipeDef recipe, float minSev)
        {
            if (hediffDef == null || recipe == null) return;
            Hediff h = hs.GetFirstHediffOfDef(hediffDef);
            if (h == null || h.Severity < minSev) return;

            for (int i = 0; i < p.BillStack.Count; i++)
            {
                if (p.BillStack[i].recipe == recipe) return;
            }
            Bill_Medical bill = new Bill_Medical(recipe, null);
            p.BillStack.AddBill(bill);
        }
    }
}
