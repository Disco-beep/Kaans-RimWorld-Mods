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

        // Deep ICU / Pharmacology state
        private float antibioticResistance;        // 0..0.55 (reduces antibiotic effectiveness if spammed unnecessarily)
        private int tourniquetAppliedTick = -1;
        private bool tourniquetWarned;
        private string hiddenDiseaseDefName;       // Differential diagnosis: hidden disease behind CM_UndiagnosedSymptoms
        private float hiddenDiseaseSeverity;
        private int lastContagionTick = -999999;

        // Live physiological vitals (recomputed smoothly every RareTick & on UI query)
        private float heartRateBpm = 72f;
        private float systolicBp = 118f;
        private float diastolicBp = 76f;
        private float oxygenSpO2 = 99f;
        private float coreTempC = 36.8f;

        private Pawn Pawn => parent as Pawn;

        public BloodType BloodType { get { EnsureInit(); return bloodType; } }
        public int TimesRevived => timesRevived;
        public int BloodDonationsGiven => bloodDonationsGiven;
        public int LastScanDay => lastScanDay;

        public float HeartRateBpm => heartRateBpm;
        public float SystolicBp => systolicBp;
        public float DiastolicBp => diastolicBp;
        public float OxygenSpO2 => oxygenSpO2;
        public float CoreTempC => coreTempC;
        public float AntibioticResistance => antibioticResistance;
        public float AntibioticEfficacy => Mathf.Clamp(1f - antibioticResistance, 0.45f, 1f);
        public bool HasUndiagnosedCondition => !string.IsNullOrEmpty(hiddenDiseaseDefName) && Pawn?.health?.hediffSet?.HasHediff(ClinicalDefOf.CM_UndiagnosedSymptoms) == true;
        public bool IsContagious => GetContagiousHediff(Pawn) != null;

        public void RegisterRevived() => timesRevived++;
        public void RegisterDonation() => bloodDonationsGiven++;
        public void RegisterScan() => lastScanDay = GenDate.DaysPassed;

        public void MarkTourniquetApplied()
        {
            tourniquetAppliedTick = Find.TickManager.TicksGame;
            tourniquetWarned = false;
        }

        public void EnsureInit()
        {
            if (initialized || Pawn == null) return;
            initialized = true;
            bloodType = BloodTypeUtility.RollRealisticBloodType(Pawn.thingIDNumber);
            RecalculateVitals();
        }

        public override void PostSpawnSetup(bool respawningAfterLoad)
        {
            base.PostSpawnSetup(respawningAfterLoad);
            EnsureInit();
            RecalculateVitals();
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
            Scribe_Values.Look(ref antibioticResistance, "cm_abxResistance", 0f);
            Scribe_Values.Look(ref tourniquetAppliedTick, "cm_tqTick", -1);
            Scribe_Values.Look(ref tourniquetWarned, "cm_tqWarned", false);
            Scribe_Values.Look(ref hiddenDiseaseDefName, "cm_hiddenDisease", null);
            Scribe_Values.Look(ref hiddenDiseaseSeverity, "cm_hiddenSev", 0f);
            Scribe_Values.Look(ref lastContagionTick, "cm_lastContagionTick", -999999);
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

        public void SeedUndiagnosedDisease(HediffDef trueDef, float initialSeverity)
        {
            Pawn p = Pawn;
            if (p?.health == null || trueDef == null) return;

            if (!(ClinicalMedicineMod.Settings?.enableDifferentialDiagnosis ?? true) ||
                p.health.hediffSet.HasHediff(ClinicalDefOf.CM_DiagnosticScanBuff))
            {
                // MRI Diagnostic Profile active -> instant early diagnosis!
                AddMild(p, trueDef, initialSeverity);
                return;
            }

            hiddenDiseaseDefName = trueDef.defName;
            hiddenDiseaseSeverity = initialSeverity;
            Hediff und = p.health.hediffSet.GetFirstHediffOfDef(ClinicalDefOf.CM_UndiagnosedSymptoms);
            if (und == null)
            {
                und = HediffMaker.MakeHediff(ClinicalDefOf.CM_UndiagnosedSymptoms, p);
                und.Severity = Mathf.Clamp(initialSeverity, 0.12f, 0.45f);
                p.health.AddHediff(und);
            }
        }

        public string RevealDiagnosis()
        {
            Pawn p = Pawn;
            if (p?.health == null || string.IsNullOrEmpty(hiddenDiseaseDefName)) return null;

            HediffDef def = DefDatabase<HediffDef>.GetNamedSilentFail(hiddenDiseaseDefName);
            float sev = Mathf.Clamp(hiddenDiseaseSeverity, 0.14f, 0.65f);
            hiddenDiseaseDefName = null;
            hiddenDiseaseSeverity = 0f;

            Hediff und = p.health.hediffSet.GetFirstHediffOfDef(ClinicalDefOf.CM_UndiagnosedSymptoms);
            if (und != null) p.health.RemoveHediff(und);

            if (def != null && !p.health.hediffSet.HasHediff(def))
            {
                AddMild(p, def, sev);
                return def.LabelCap;
            }
            return def?.LabelCap;
        }

        public void RecalculateVitals()
        {
            Pawn p = Pawn;
            if (p == null || p.Dead || p.health?.hediffSet == null) return;
            HediffSet hs = p.health.hediffSet;

            if (IsInCodeBlue)
            {
                heartRateBpm = 0f;
                systolicBp = 0f;
                diastolicBp = 0f;
                oxygenSpO2 = Mathf.Clamp(72f - (hs.GetFirstHediffOfDef(ClinicalDefOf.CM_CardiacArrest)?.Severity ?? 0.2f) * 35f, 35f, 75f);
                coreTempC = 36.1f;
                return;
            }

            float bl = hs.GetFirstHediffOfDef(HediffDefOf.BloodLoss)?.Severity ?? 0f;
            float pain = hs.PainTotal;
            float breathing = p.health.capacities?.GetLevel(PawnCapacityDefOf.Breathing) ?? 1f;
            float pumping = p.health.capacities?.GetLevel(PawnCapacityDefOf.BloodPumping) ?? 1f;

            bool hasEpi = hs.HasHediff(ClinicalDefOf.CM_EpinephrineActive);
            bool hasMorphine = hs.HasHediff(ClinicalDefOf.CM_MorphineActive);
            bool hasIV = HasLinkedHospitalFacility(ClinicalDefOf.CM_IVDripStand) || hs.HasHediff(ClinicalDefOf.CM_SalineHydrated);
            bool hasVent = HasLinkedHospitalFacility(ClinicalDefOf.CM_VentilatorUnit);
            bool hasO2Rack = HasLinkedHospitalFacility(ClinicalDefOf.CM_OxygenCylinderRack);

            PathologyCatalog.EnsureInit();
            float fever = 0f;
            float hrAdd = 0f;
            float bpDropTotal = 0f;
            float oxDropTotal = 0f;
            bool lungSevere = false;

            var hediffs = hs.hediffs;
            for (int i = 0; i < hediffs.Count; i++)
            {
                Hediff h = hediffs[i];
                if (h?.def == null) continue;
                if (PathologyCatalog.ByDefName.TryGetValue(h.def.defName, out PathologyEntry pe))
                {
                    float s = Mathf.Clamp(h.Severity, 0.15f, 1.0f);
                    fever += pe.FeverImpact * s;
                    hrAdd += pe.HRSpike * s;
                    bpDropTotal += pe.BPDrop * s;
                    oxDropTotal += pe.SpO2Drop * s;
                    if (pe.SpO2Drop >= 12f && s >= 0.30f) lungSevere = true;
                }
            }

            // Core Body Temperature (°C)
            coreTempC = Mathf.Clamp(36.8f + Mathf.Clamp(fever, -2.0f, 4.5f), 34.5f, 41.4f);

            // Heart Rate (BPM)
            float hr = 70f + (bl * 62f) + (pain * 34f) + (Mathf.Max(0f, fever) * 7.5f) + hrAdd;
            if (hasEpi) hr += 32f;
            if (hasMorphine) hr -= 16f;
            if (p.InBed() && !p.Awake()) hr -= 10f;
            heartRateBpm = Mathf.Clamp(hr, 38f, 185f);

            // Blood Pressure (mmHg)
            float sys = 118f - bpDropTotal - (bl * 56f) - ((1f - pumping) * 24f);
            if (hasIV) sys += 14f;
            if (hasEpi) sys += 26f;
            systolicBp = Mathf.Clamp(sys, 48f, 198f);
            diastolicBp = Mathf.Clamp(systolicBp * 0.64f, 30f, 126f);

            // Blood Oxygen Saturation (SpO2 %)
            float spo2 = 99f - ((1f - Mathf.Clamp01(breathing)) * 24f) - oxDropTotal - (bl * 5f);
            if (hasMorphine && lungSevere) spo2 -= 5f;
            if (hasEpi) spo2 += 5f;
            if (hasIV) spo2 += 3f;
            if (hasVent) spo2 += 15f;
            else if (hasO2Rack) spo2 += 10f;
            oxygenSpO2 = Mathf.Clamp(spo2, 62f, 100f);
        }

        public override void CompTickRare()
        {
            base.CompTickRare();
            Pawn p = Pawn;
            if (p == null || !p.Spawned || p.Dead || !p.RaceProps.Humanlike) return;
            EnsureInit();

            HediffSet hs = p.health?.hediffSet;
            if (hs == null) return;

            RecalculateVitals();

            bool hasIVStand = HasLinkedHospitalFacility(ClinicalDefOf.CM_IVDripStand);
            bool hasSaline = hs.HasHediff(ClinicalDefOf.CM_SalineHydrated);
            bool hasAntibiotics = hs.HasHediff(ClinicalDefOf.CM_AntibioticsActive);
            bool hasCast = hs.HasHediff(ClinicalDefOf.CM_OrthopedicCastBuff);
            bool hasMorphine = hs.HasHediff(ClinicalDefOf.CM_MorphineActive);
            bool hasEpi = hs.HasHediff(ClinicalDefOf.CM_EpinephrineActive);

            // A. Live Vitals Consequences: Circulatory Shock (BP < 75) & Severe Hypoxia (SpO2 < 82%)
            if (ClinicalMedicineMod.Settings?.enableLiveVitals ?? true)
            {
                Hediff shock = hs.GetFirstHediffOfDef(ClinicalDefOf.CM_HypovolemicShock);
                if (systolicBp < 75f && !IsInCodeBlue)
                {
                    float gain = (75f - systolicBp) * 0.00055f;
                    if (shock == null) AddMild(p, ClinicalDefOf.CM_HypovolemicShock, 0.14f);
                    else shock.Severity = Mathf.Min(1f, shock.Severity + gain);
                }
                else if (shock != null)
                {
                    float recover = hasEpi ? 0.06f : (hasIVStand || hasSaline ? 0.035f : 0.015f);
                    shock.Severity -= recover;
                    if (shock.Severity <= 0.01f) p.health.RemoveHediff(shock);
                }

                Hediff hypoxia = hs.GetFirstHediffOfDef(ClinicalDefOf.CM_Hypoxia);
                if (oxygenSpO2 < 82f && !IsInCodeBlue)
                {
                    float gain = (82f - oxygenSpO2) * 0.0009f;
                    if (hypoxia == null) AddMild(p, ClinicalDefOf.CM_Hypoxia, 0.15f);
                    else hypoxia.Severity = Mathf.Min(1f, hypoxia.Severity + gain);
                }
                else if (hypoxia != null)
                {
                    float recover = hasEpi ? 0.05f : 0.025f;
                    hypoxia.Severity -= recover;
                    if (hypoxia.Severity <= 0.01f) p.health.RemoveHediff(hypoxia);
                }
            }

            // B. Differential Diagnosis progression (auto-reveals at 50% severity so player is never unfairly blind)
            if (HasUndiagnosedCondition)
            {
                hiddenDiseaseSeverity += 0.0012f;
                Hediff und = hs.GetFirstHediffOfDef(ClinicalDefOf.CM_UndiagnosedSymptoms);
                if (und != null) und.Severity = Mathf.Clamp(hiddenDiseaseSeverity, 0.12f, 0.55f);
                if (hiddenDiseaseSeverity >= 0.50f)
                {
                    string rev = RevealDiagnosis();
                    if (!string.IsNullOrEmpty(rev) && p.IsColonistPlayerControlled)
                        Messages.Message($"{p.LabelShortCap}'s undiagnosed symptoms progressed and revealed: {rev}!", p, MessageTypeDefOf.NegativeHealthEvent);
                }
            }

            // C. Catalog-Driven Pharmacology across ALL 120 Clinical Conditions!
            PathologyCatalog.EnsureInit();
            bool hasBacterial = hs.HasHediff(HediffDefOf.WoundInfection);
            float abxEff = AntibioticEfficacy;
            float ivRate = (hasIVStand ? 0.0024f : 0f) + (hasSaline ? 0.0034f : 0f);
            bool hasVent = HasLinkedHospitalFacility(ClinicalDefOf.CM_VentilatorUnit);
            bool hasO2Rack = HasLinkedHospitalFacility(ClinicalDefOf.CM_OxygenCylinderRack);

            var curHediffs = hs.hediffs;
            for (int i = 0; i < curHediffs.Count; i++)
            {
                Hediff h = curHediffs[i];
                if (h?.def == null) continue;
                if (!PathologyCatalog.ByDefName.TryGetValue(h.def.defName, out PathologyEntry pe)) continue;
                if (pe.IsBacterial)
                {
                    hasBacterial = true;
                    if (hasAntibiotics) h.Severity = Mathf.Max(0.01f, h.Severity - 0.0025f * abxEff);
                }
                if (pe.NeedsSaline && ivRate > 0f)
                    h.Severity = Mathf.Max(0.01f, h.Severity - ivRate * 1.45f);
                if (pe.NeedsCast && hasCast)
                    h.Severity = Mathf.Max(0f, h.Severity - 0.0022f);
                if (pe.NeedsMorphine && hasMorphine)
                    h.Severity = Mathf.Max(0f, h.Severity - 0.0018f);
            }

            if (hasAntibiotics)
                antibioticResistance = Mathf.Clamp(antibioticResistance + (hasBacterial ? 0.0003f : 0.0022f), 0f, 0.55f);
            else if (antibioticResistance > 0f)
                antibioticResistance = Mathf.Max(0f, antibioticResistance - 0.0008f);

            if (ivRate > 0f)
            {
                Hediff bl = hs.GetFirstHediffOfDef(HediffDefOf.BloodLoss);
                if (bl != null && hs.BleedRateTotal < 0.05f) bl.Severity = Mathf.Max(0f, bl.Severity - ivRate);
            }
            if (hasVent || hasO2Rack)
            {
                ReduceIfPresent(hs, ClinicalDefOf.CM_Hypoxia, hasVent ? 0.048f : 0.028f);
                ReduceIfPresent(hs, ClinicalDefOf.CM_Pneumonia, 0.0014f);
                if (hasVent && p.Map != null && p.IsHashIntervalTick(250))
                    FleckMaker.ThrowAirPuffUp(p.DrawPos + new Vector3(0f, 0f, 0.15f), p.Map);
            }

            // F. Field Tourniquet auto-removal in bed OR Ischemia Timer (> 6 hours / 15000 ticks!)
            Hediff tq = hs.GetFirstHediffOfDef(ClinicalDefOf.CM_TourniquetApplied);
            if (tq != null)
            {
                if (p.InBed() && hs.BleedRateTotal < 0.01f)
                {
                    p.health.RemoveHediff(tq);
                    tourniquetAppliedTick = -1;
                }
                else if (tourniquetAppliedTick > 0 && (Find.TickManager.TicksGame - tourniquetAppliedTick) > 15000)
                {
                    Hediff isch = hs.GetFirstHediffOfDef(ClinicalDefOf.CM_TourniquetIschemia);
                    if (isch == null) AddMild(p, ClinicalDefOf.CM_TourniquetIschemia, 0.16f);
                    else isch.Severity = Mathf.Min(0.90f, isch.Severity + 0.006f);

                    if (!tourniquetWarned && p.IsColonistPlayerControlled)
                    {
                        tourniquetWarned = true;
                        Messages.Message("CM_Msg_TourniquetWarning".Translate(p.LabelShortCap), p, MessageTypeDefOf.NegativeHealthEvent);
                    }
                }
            }
            else
            {
                tourniquetAppliedTick = -1;
            }

            // G. Appendicitis Rupture -> Sepsis
            Hediff app = hs.GetFirstHediffOfDef(ClinicalDefOf.CM_Appendicitis);
            if (app != null && app.Severity >= 0.96f)
            {
                p.health.RemoveHediff(app);
                if (!hs.HasHediff(ClinicalDefOf.CM_Sepsis))
                {
                    AddMild(p, ClinicalDefOf.CM_Sepsis, 0.35f);
                    if (p.IsColonistPlayerControlled)
                        Messages.Message("CM_Msg_AppendicitisRupture".Translate(p.LabelShortCap), p, MessageTypeDefOf.ThreatBig);
                }
            }

            // H. Epilepsy brief episode
            Hediff epi = hs.GetFirstHediffOfDef(ClinicalDefOf.CM_Epilepsy);
            if (epi != null)
            {
                if (epi.Severity >= 0.55f) epi.Severity = Mathf.Max(0.15f, epi.Severity - 0.14f);
                else if (!epi.IsTended() && (Find.TickManager.TicksGame - lastSeizureTick > 180000) && Rand.Value < 0.0012f)
                {
                    lastSeizureTick = Find.TickManager.TicksGame;
                    epi.Severity = 0.72f;
                    if (p.Map != null)
                        MoteMaker.ThrowText(p.DrawPos, p.Map, "SEIZURE!", new Color(0.95f, 0.45f, 0.45f), 4f);
                }
            }

            // I. Contagion & Quarantine Spread (TB, Pneumonia, Cholera in shared rooms!)
            if ((ClinicalMedicineMod.Settings?.enableContagion ?? true) && p.Map != null)
            {
                TickContagion(p, hs, hasAntibiotics);
            }

            // J. Organic Clinical Conditions + Gym Expansion Steroid Bridge + Auto-Queue Urgent Surgeries!
            if ((ClinicalMedicineMod.Settings?.enableOrganicDiseases ?? true) && p.IsColonistPlayerControlled)
            {
                TickOrganicConditions(p, hs);
                GymExpansionSteroidBridge.TickGymAndSteroidEffects(p, this);
            }
            if (p.IsColonistPlayerControlled)
            {
                GymExpansionSteroidBridge.AutoQueueUrgentSurgeries(p);
            }
        }

        private static Hediff GetContagiousHediff(Pawn p)
        {
            HediffSet hs = p?.health?.hediffSet;
            if (hs == null) return null;
            PathologyCatalog.EnsureInit();
            var list = hs.hediffs;
            for (int i = 0; i < list.Count; i++)
            {
                Hediff h = list[i];
                if (h?.def != null && h.Severity > 0.30f &&
                    PathologyCatalog.ByDefName.TryGetValue(h.def.defName, out PathologyEntry pe) &&
                    pe.IsContagious)
                    return h;
            }
            return null;
        }

        private void TickContagion(Pawn carrier, HediffSet hs, bool hasAntibiotics)
        {
            Hediff contagious = GetContagiousHediff(carrier);
            if (contagious == null) return;
            if (Find.TickManager.TicksGame - lastContagionTick < 12000) return;

            Room room = carrier.GetRoom();
            if (room == null || room.PsychologicallyOutdoors) return;

            float mult = ClinicalMedicineMod.Settings?.contagionMultiplier ?? 1f;
            float cleanliness = room.GetStat(RoomStatDefOf.Cleanliness);
            float chance = 0.0045f * mult;
            if (cleanliness >= 0.4f) chance *= 0.25f;   // Sterile hospital slashes spread by 75%!
            else if (cleanliness < -0.5f) chance *= 1.8f; // Filthy room accelerates outbreaks!
            if (hasAntibiotics) chance *= 0.15f;        // Antibiotics slash contagiousness by 85%!
            if (contagious.IsTended()) chance *= 0.50f;

            if (Rand.Value > chance) return;

            var colonists = carrier.Map.mapPawns.FreeColonistsSpawned;
            for (int i = 0; i < colonists.Count; i++)
            {
                Pawn target = colonists[i];
                if (target == null || target == carrier || target.Dead) continue;
                if (target.GetRoom() != room) continue;
                if (target.Position.DistanceToSquared(carrier.Position) > 25) continue; // within 5 tiles
                if (target.health?.hediffSet == null || target.health.hediffSet.HasHediff(contagious.def)) continue;
                if (target.health.hediffSet.HasHediff(ClinicalDefOf.CM_AntibioticsActive)) continue;

                lastContagionTick = Find.TickManager.TicksGame;
                AddMild(target, contagious.def, 0.10f);
                Messages.Message("CM_Msg_Contagion".Translate(target.LabelShortCap, contagious.def.LabelCap, carrier.LabelShortCap), target, MessageTypeDefOf.NegativeHealthEvent);
                break;
            }
        }

        private void TickOrganicConditions(Pawn p, HediffSet hs)
        {
            float mult = ClinicalMedicineMod.Settings?.organicDiseaseMultiplier ?? 1f;
            if (mult <= 0.01f) return;

            float bl = hs.GetFirstHediffOfDef(HediffDefOf.BloodLoss)?.Severity ?? 0f;
            if (bl > 0.55f && !hs.HasHediff(ClinicalDefOf.CM_Anemia) && Rand.Value < 0.015f * mult)
                AddMild(p, ClinicalDefOf.CM_Anemia, 0.45f);

            if (!hs.HasHediff(ClinicalDefOf.CM_Sepsis) && !hs.HasHediff(ClinicalDefOf.CM_AntibioticsActive))
            {
                for (int i = 0; i < hs.hediffs.Count; i++)
                {
                    if (hs.hediffs[i].def == HediffDefOf.WoundInfection && hs.hediffs[i].Severity > 0.76f && !hs.hediffs[i].IsTended())
                    {
                        if (Rand.Value < 0.008f * mult) { AddMild(p, ClinicalDefOf.CM_Sepsis, 0.22f); break; }
                    }
                }
            }

            if (Rand.Value > 0.00024f * mult) return;

            // Context-aware roll across the ENTIRE 120-case PathologyCatalog!
            PathologyCatalog.EnsureInit();
            float age = p.ageTracker?.AgeBiologicalYearsFloat ?? 25f;
            float temp = p.AmbientTemperature;
            Room room = p.GetRoom();
            float clean = room != null && !room.PsychologicallyOutdoors ? room.GetStat(RoomStatDefOf.Cleanliness) : 0f;

            string desiredTrigger = "Sporadic";
            float r = Rand.Value;
            if (temp < 4f && r < 0.45f) desiredTrigger = "Cold";
            else if (temp > 32f && r < 0.45f) desiredTrigger = "Heat";
            else if (clean < -0.5f && r < 0.45f) desiredTrigger = "Dirty";
            else if (age > 42f && r < 0.35f) desiredTrigger = "Age";
            else if ((p.needs?.food?.CurLevelPercentage ?? 0.6f) < 0.30f && r < 0.35f) desiredTrigger = "Food";

            var candidates = new List<PathologyEntry>();
            for (int i = 0; i < PathologyCatalog.All.Count; i++)
            {
                PathologyEntry pe = PathologyCatalog.All[i];
                if (pe.Trigger != desiredTrigger && pe.Trigger != "Sporadic") continue;
                if (pe.DefName == "CM_UndiagnosedSymptoms" || pe.DefName == "CM_HypovolemicShock" || pe.DefName == "CM_Hypoxia" || pe.DefName == "CM_TourniquetIschemia") continue;
                HediffDef hd = DefDatabase<HediffDef>.GetNamedSilentFail(pe.DefName);
                if (hd != null && !hs.HasHediff(hd)) candidates.Add(pe);
            }
            if (candidates.Count == 0) return;

            PathologyEntry chosen = candidates.RandomElement();
            HediffDef chosenDef = DefDatabase<HediffDef>.GetNamedSilentFail(chosen.DefName);
            if (chosenDef == null) return;

            if (chosen.CanBeUndiagnosed && !HasUndiagnosedCondition)
                SeedUndiagnosedDisease(chosenDef, 0.18f);
            else
                AddMild(p, chosenDef, 0.24f);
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

            // 1. CODE BLUE RESUSCITATION
            if (IsInCodeBlue && selPawn.CanReserveAndReach(patient, PathEndMode.Touch, Danger.Deadly))
            {
                bool hasDefib = HasLinkedHospitalFacility(ClinicalDefOf.CM_DefibCrashCart);
                string label = hasDefib ? "CM_OrderDefib".Translate(patient.LabelShortCap) : "CM_OrderCPR".Translate(patient.LabelShortCap);
                yield return new FloatMenuOption(label, () =>
                {
                    Job j = JobMaker.MakeJob(ClinicalDefOf.CM_PerformCPR, patient);
                    j.playerForced = true;
                    selPawn.jobs.TryTakeOrderedJob(j, JobTag.Misc);
                }, MenuOptionPriority.RescueOrCapture);
            }

            // 2. CLINICAL EXAMINATION (for Undiagnosed Symptoms!)
            if (HasUndiagnosedCondition && selPawn.CanReserveAndReach(patient, PathEndMode.Touch, Danger.Some))
            {
                yield return new FloatMenuOption("CM_OrderExamine".Translate(patient.LabelShortCap), () =>
                {
                    Job j = JobMaker.MakeJob(ClinicalDefOf.CM_ClinicalExamine, patient);
                    j.playerForced = true;
                    selPawn.jobs.TryTakeOrderedJob(j, JobTag.Misc);
                }, MenuOptionPriority.High);
            }

            // 3. FIELD TOURNIQUET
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

            // 4. BLOOD TRANSFUSION
            float bl = patient.health?.hediffSet?.GetFirstHediffOfDef(HediffDefOf.BloodLoss)?.Severity ?? 0f;
            bool needsBlood = bl > 0.20f ||
                              patient.health?.hediffSet?.HasHediff(ClinicalDefOf.CM_Anemia) == true ||
                              patient.health?.hediffSet?.HasHediff(ClinicalDefOf.CM_HypovolemicShock) == true;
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
