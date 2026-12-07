using System.Collections.Generic;
using RimWorld;
using UnityEngine;
using Verse;
using Verse.AI;

namespace KaansClinicalMedicine
{
    public class CompProperties_ClinicalPatient : CompProperties
    {
        public CompProperties_ClinicalPatient()
        {
            compClass = typeof(CompClinicalPatient);
        }
    }

    public class CompClinicalPatient : ThingComp
    {
        private bool initialized;
        private BloodType bloodType = BloodType.O_Pos;
        private int timesRevived;
        private int bloodDonationsGiven;
        private int lastScanDay = -99;
        private int lastSeizureTick = -999999;

        private Pawn Pawn => parent as Pawn;

        public BloodType BloodType { get { EnsureInit(); return bloodType; } }
        public int TimesRevived => timesRevived;
        public int BloodDonationsGiven => bloodDonationsGiven;
        public int LastScanDay => lastScanDay;

        public void RegisterRevived() => timesRevived++;
        public void RegisterDonation() => bloodDonationsGiven++;
        public void RegisterScan() => lastScanDay = GenDate.DaysPassed;

        public void EnsureInit()
        {
            if (initialized || Pawn == null) return;
            initialized = true;
            bloodType = BloodTypeUtility.RollRealisticBloodType(Pawn.thingIDNumber);
        }

        public override void PostSpawnSetup(bool respawningAfterLoad)
        {
            base.PostSpawnSetup(respawningAfterLoad);
            EnsureInit();
        }

        public override void PostExposeData()
        {
            base.PostExposeData();
            Scribe_Values.Look(ref initialized, "cm_initialized", false);
            Scribe_Values.Look(ref bloodType, "cm_bloodType", BloodType.O_Pos);
            Scribe_Values.Look(ref timesRevived, "cm_timesRevived", 0);
            Scribe_Values.Look(ref bloodDonationsGiven, "cm_bloodDonationsGiven", 0);
            Scribe_Values.Look(ref lastScanDay, "cm_lastScanDay", -99);
            Scribe_Values.Look(ref lastSeizureTick, "cm_lastSeizureTick", -999999);
        }

        public bool IsInCodeBlue => Pawn?.health?.hediffSet?.HasHediff(ClinicalDefOf.CM_CardiacArrest) == true;

        public bool HasLinkedHospitalFacility(ThingDef facilityDef)
        {
            Pawn p = Pawn;
            if (p == null || facilityDef == null) return false;
            Building_Bed bed = p.CurrentBed();
            if (bed == null) return false;
            CompAffectedByFacilities fac = bed.TryGetComp<CompAffectedByFacilities>();
            if (fac == null) return false;
            List<Thing> linked = fac.LinkedFacilitiesListForReading;
            for (int i = 0; i < linked.Count; i++)
            {
                if (linked[i]?.def == facilityDef)
                {
                    CompPowerTrader pwr = linked[i].TryGetComp<CompPowerTrader>();
                    if (pwr == null || pwr.PowerOn) return true;
                }
            }
            return false;
        }

        public override void CompTickRare()
        {
            base.CompTickRare();
            Pawn p = Pawn;
            if (p == null || !p.Spawned || p.Dead || !p.RaceProps.Humanlike) return;
            EnsureInit();

            HediffSet hs = p.health?.hediffSet;
            if (hs == null) return;

            bool hasIVStand = HasLinkedHospitalFacility(ClinicalDefOf.CM_IVDripStand);
            bool hasSaline = hs.HasHediff(ClinicalDefOf.CM_SalineHydrated);
            bool hasAntibiotics = hs.HasHediff(ClinicalDefOf.CM_AntibioticsActive);
            bool hasCast = hs.HasHediff(ClinicalDefOf.CM_OrthopedicCastBuff);
            bool hasMorphine = hs.HasHediff(ClinicalDefOf.CM_MorphineActive);

            // 1. IV Drip Stand / Saline Fluid Support: passively accelerates recovery from blood loss, cholera, anemia, kidney stones
            if (hasIVStand || hasSaline)
            {
                float rate = (hasIVStand ? 0.0022f : 0f) + (hasSaline ? 0.0032f : 0f);
                Hediff bl = hs.GetFirstHediffOfDef(HediffDefOf.BloodLoss);
                if (bl != null && hs.BleedRateTotal < 0.05f) bl.Severity = Mathf.Max(0f, bl.Severity - rate);

                Hediff cholera = hs.GetFirstHediffOfDef(ClinicalDefOf.CM_Cholera);
                if (cholera != null) cholera.Severity = Mathf.Max(0.01f, cholera.Severity - rate * 1.4f);

                Hediff stones = hs.GetFirstHediffOfDef(ClinicalDefOf.CM_KidneyStones);
                if (stones != null) stones.Severity = Mathf.Max(0f, stones.Severity - rate * 1.6f);

                Hediff anemia = hs.GetFirstHediffOfDef(ClinicalDefOf.CM_Anemia);
                if (anemia != null) anemia.Severity = Mathf.Max(0f, anemia.Severity - rate * 1.4f);
            }

            // 2. Broad-Spectrum Antibiotics actively suppress bacterial diseases
            if (hasAntibiotics)
            {
                ReduceIfPresent(hs, ClinicalDefOf.CM_Pneumonia, 0.0022f);
                ReduceIfPresent(hs, ClinicalDefOf.CM_Tuberculosis, 0.0014f);
                ReduceIfPresent(hs, ClinicalDefOf.CM_Meningitis, 0.0028f);
                ReduceIfPresent(hs, ClinicalDefOf.CM_Sepsis, 0.0034f);
                ReduceIfPresent(hs, ClinicalDefOf.CM_Cholera, 0.0024f);
            }

            // 3. Orthopedic Cast speeds Bone Fracture healing by ~2.5x
            if (hasCast)
            {
                ReduceIfPresent(hs, ClinicalDefOf.CM_BoneFracture, 0.0022f);
            }

            // 4. Morphine speeds Migraine relief
            if (hasMorphine)
            {
                ReduceIfPresent(hs, ClinicalDefOf.CM_Migraine, 0.0045f);
            }

            // 5. Auto-remove Field Tourniquet once safely in a bed with zero active bleeding
            if (p.InBed() && hs.BleedRateTotal < 0.01f)
            {
                Hediff tq = hs.GetFirstHediffOfDef(ClinicalDefOf.CM_TourniquetApplied);
                if (tq != null) p.health.RemoveHediff(tq);
            }

            // 6. Appendicitis Rupture -> Sepsis emergency!
            Hediff app = hs.GetFirstHediffOfDef(ClinicalDefOf.CM_Appendicitis);
            if (app != null && app.Severity >= 0.96f)
            {
                p.health.RemoveHediff(app);
                if (!hs.HasHediff(ClinicalDefOf.CM_Sepsis))
                {
                    Hediff sep = HediffMaker.MakeHediff(ClinicalDefOf.CM_Sepsis, p);
                    sep.Severity = 0.35f;
                    p.health.AddHediff(sep);
                    if (p.IsColonistPlayerControlled)
                        Messages.Message("CM_Msg_AppendicitisRupture".Translate(p.LabelShortCap), p, MessageTypeDefOf.ThreatBig);
                }
            }

            // 7. Epilepsy rare untended seizure episode (gentle, brief, never lethal)
            Hediff epi = hs.GetFirstHediffOfDef(ClinicalDefOf.CM_Epilepsy);
            if (epi != null)
            {
                if (epi.Severity >= 0.55f)
                {
                    epi.Severity = Mathf.Max(0.15f, epi.Severity - 0.14f); // Seizure passes within ~12s
                }
                else if (!epi.IsTended() && (Find.TickManager.TicksGame - lastSeizureTick > 180000) && Rand.Value < 0.0012f)
                {
                    lastSeizureTick = Find.TickManager.TicksGame;
                    epi.Severity = 0.72f;
                    if (p.Map != null)
                        MoteMaker.ThrowText(p.DrawPos, p.Map, "SEIZURE!", new Color(0.95f, 0.45f, 0.45f), 4f);
                }
            }

            // 8. Organic Clinical Conditions (controlled by Settings, player colonists only, realistic rare MTB!)
            if ((ClinicalMedicineMod.Settings?.enableOrganicDiseases ?? true) && p.IsColonistPlayerControlled)
            {
                TickOrganicConditions(p, hs);
            }
        }

        private void TickOrganicConditions(Pawn p, HediffSet hs)
        {
            float mult = ClinicalMedicineMod.Settings?.organicDiseaseMultiplier ?? 1f;
            if (mult <= 0.01f) return;

            // Severe blood loss can leave mild Anemia
            float bl = hs.GetFirstHediffOfDef(HediffDefOf.BloodLoss)?.Severity ?? 0f;
            if (bl > 0.55f && !hs.HasHediff(ClinicalDefOf.CM_Anemia) && Rand.Value < 0.015f * mult)
            {
                Hediff an = HediffMaker.MakeHediff(ClinicalDefOf.CM_Anemia, p);
                an.Severity = 0.45f;
                p.health.AddHediff(an);
            }

            // Severe untended wound infection (>75% severity) risks triggering Sepsis
            if (!hs.HasHediff(ClinicalDefOf.CM_Sepsis) && !hs.HasHediff(ClinicalDefOf.CM_AntibioticsActive))
            {
                for (int i = 0; i < hs.hediffs.Count; i++)
                {
                    if (hs.hediffs[i].def == HediffDefOf.WoundInfection && hs.hediffs[i].Severity > 0.76f && !hs.hediffs[i].IsTended())
                    {
                        if (Rand.Value < 0.008f * mult)
                        {
                            Hediff sep = HediffMaker.MakeHediff(ClinicalDefOf.CM_Sepsis, p);
                            sep.Severity = 0.22f;
                            p.health.AddHediff(sep);
                            break;
                        }
                    }
                }
            }

            // Rare organic sporadic conditions (~1 event per colonist every ~35-55 RimWorld days across all types)
            if (Rand.Value > 0.00018f * mult) return;

            float age = p.ageTracker?.AgeBiologicalYearsFloat ?? 25f;
            float roll = Rand.Value;

            if (roll < 0.26f && !hs.HasHediff(ClinicalDefOf.CM_Migraine))
            {
                AddMild(p, ClinicalDefOf.CM_Migraine, 0.55f);
            }
            else if (roll < 0.46f && !hs.HasHediff(ClinicalDefOf.CM_KidneyStones))
            {
                AddMild(p, ClinicalDefOf.CM_KidneyStones, 0.50f);
            }
            else if (roll < 0.62f && !hs.HasHediff(ClinicalDefOf.CM_Appendicitis))
            {
                AddMild(p, ClinicalDefOf.CM_Appendicitis, 0.16f);
                Messages.Message($"{p.LabelShortCap} developed Appendicitis — schedule an Appendectomy before it ruptures!", p, MessageTypeDefOf.NegativeHealthEvent);
            }
            else if (roll < 0.78f && age > 38f && !hs.HasHediff(ClinicalDefOf.CM_Hypertension))
            {
                AddMild(p, ClinicalDefOf.CM_Hypertension, 0.25f);
            }
            else if (roll < 0.92f && (p.needs?.mood?.CurLevelPercentage ?? 0.5f) < 0.30f && !hs.HasHediff(ClinicalDefOf.CM_ClinicalDepression))
            {
                AddMild(p, ClinicalDefOf.CM_ClinicalDepression, 0.45f);
            }
            else if (roll >= 0.92f && p.AmbientTemperature < 2f && !hs.HasHediff(ClinicalDefOf.CM_Pneumonia))
            {
                AddMild(p, ClinicalDefOf.CM_Pneumonia, 0.15f);
            }
        }

        private static void AddMild(Pawn p, HediffDef def, float sev)
        {
            if (def == null) return;
            Hediff h = HediffMaker.MakeHediff(def, p);
            h.Severity = sev;
            p.health.AddHediff(h);
        }

        private static void ReduceIfPresent(HediffSet hs, HediffDef def, float delta)
        {
            if (def == null) return;
            Hediff h = hs.GetFirstHediffOfDef(def);
            if (h != null) h.Severity = Mathf.Max(0f, h.Severity - delta);
        }

        public override IEnumerable<FloatMenuOption> CompFloatMenuOptions(Pawn selPawn)
        {
            Pawn patient = Pawn;
            if (selPawn == null || patient == null || selPawn == patient || !selPawn.RaceProps.Humanlike || selPawn.Dead || selPawn.Downed || patient.Dead)
                yield break;

            // 1. CODE BLUE RESUSCITATION (CPR or Defibrillator!)
            if (IsInCodeBlue && selPawn.CanReserveAndReach(patient, PathEndMode.Touch, Danger.Deadly))
            {
                bool hasDefib = HasLinkedHospitalFacility(ClinicalDefOf.CM_DefibCrashCart);
                string label = hasDefib
                    ? "CM_OrderDefib".Translate(patient.LabelShortCap)
                    : "CM_OrderCPR".Translate(patient.LabelShortCap);
                yield return new FloatMenuOption(label, () =>
                {
                    Job j = JobMaker.MakeJob(ClinicalDefOf.CM_PerformCPR, patient);
                    j.playerForced = true;
                    selPawn.jobs.TryTakeOrderedJob(j, JobTag.Misc);
                }, MenuOptionPriority.RescueOrCapture);
            }

            // 2. FIELD TOURNIQUET (for heavy bleeding!)
            if ((ClinicalMedicineMod.Settings?.enableTourniquet ?? true) &&
                patient.health?.hediffSet != null &&
                patient.health.hediffSet.BleedRateTotal >= 0.25f &&
                !patient.health.hediffSet.HasHediff(ClinicalDefOf.CM_TourniquetApplied) &&
                selPawn.CanReserveAndReach(patient, PathEndMode.Touch, Danger.Deadly))
            {
                yield return new FloatMenuOption("CM_OrderTourniquet".Translate(patient.LabelShortCap), () =>
                {
                    Job j = JobMaker.MakeJob(ClinicalDefOf.CM_ApplyTourniquet, patient);
                    j.playerForced = true;
                    selPawn.jobs.TryTakeOrderedJob(j, JobTag.Misc);
                }, MenuOptionPriority.High);
            }

            // 3. BLOOD TRANSFUSION (if patient has Blood Loss > 20% or Anemia, and a Blood Pack exists on map!)
            float bl = patient.health?.hediffSet?.GetFirstHediffOfDef(HediffDefOf.BloodLoss)?.Severity ?? 0f;
            bool needsBlood = bl > 0.20f || patient.health?.hediffSet?.HasHediff(ClinicalDefOf.CM_Anemia) == true;
            if (needsBlood && patient.Map != null && ClinicalDefOf.CM_BloodPack != null &&
                selPawn.CanReach(patient, PathEndMode.Touch, Danger.Some))
            {
                List<Thing> packs = patient.Map.listerThings.ThingsOfDef(ClinicalDefOf.CM_BloodPack);
                Thing bestCompat = null;
                Thing fallbackIncompat = null;
                for (int i = 0; i < packs.Count; i++)
                {
                    Thing pack = packs[i];
                    if (pack.IsForbidden(selPawn) || !selPawn.CanReserveAndReach(pack, PathEndMode.ClosestTouch, Danger.Some)) continue;
                    CompBloodPack bp = pack.TryGetComp<CompBloodPack>();
                    if (bp == null) continue;
                    if (BloodTypeUtility.IsCompatible(bp.bloodType, BloodType))
                    {
                        if (bestCompat == null || bp.bloodType == BloodType) bestCompat = pack;
                    }
                    else if (fallbackIncompat == null) fallbackIncompat = pack;
                }

                if (bestCompat != null)
                {
                    CompBloodPack bp = bestCompat.TryGetComp<CompBloodPack>();
                    yield return new FloatMenuOption(
                        "CM_OrderTransfuse".Translate(BloodTypeUtility.GetLabel(bp.bloodType), patient.LabelShortCap),
                        () =>
                        {
                            Job j = JobMaker.MakeJob(ClinicalDefOf.CM_TransfuseBlood, patient, bestCompat);
                            j.count = 1;
                            j.playerForced = true;
                            selPawn.jobs.TryTakeOrderedJob(j, JobTag.Misc);
                        }, MenuOptionPriority.High);
                }
                else if (fallbackIncompat != null)
                {
                    CompBloodPack bp = fallbackIncompat.TryGetComp<CompBloodPack>();
                    yield return new FloatMenuOption(
                        "CM_OrderTransfuseWarn".Translate(BloodTypeUtility.GetLabel(bp.bloodType), patient.LabelShortCap),
                        () =>
                        {
                            Job j = JobMaker.MakeJob(ClinicalDefOf.CM_TransfuseBlood, patient, fallbackIncompat);
                            j.count = 1;
                            j.playerForced = true;
                            selPawn.jobs.TryTakeOrderedJob(j, JobTag.Misc);
                        }, MenuOptionPriority.Low);
                }
            }
        }
    }
}
