using System;
using System.Collections.Generic;
using RimWorld;
using UnityEngine;
using Verse;

namespace GymExpansion
{
    public enum PhysiqueCategory
    {
        Underweight,
        Lean,
        ShreddedAthlete,
        Average,
        Athletic,
        Muscular,
        Powerhouse,
        EnhancedTitan,
        Powerlifter,
        Overweight,
        Obese
    }

    public enum GymWorkoutType
    {
        Compound,
        Isolation,
        Cardio,
        Hybrid,
        Scale,
        Recovery
    }

    public enum TrainingGoal
    {
        Balanced,
        LeanCut,
        MassBulk
    }

    public class CompProperties_Physique : CompProperties
    {
        public CompProperties_Physique()
        {
            compClass = typeof(CompPhysique);
        }
    }

    public class CompPhysique : ThingComp
    {
        private bool initialized;
        private float geneticAdultHeightCm = 172f;
        private float muscleMassKg = 28f;
        private float fatMassKg = 14f;
        private float waterRetentionOffset; // -0.055 (sweat-cut/dry) to +0.045 (intracellular/extracellular retention)
        private int ticksSinceLastWorkout;
        private int totalWorkoutsCompleted;
        private TrainingGoal trainingGoal = TrainingGoal.Balanced;

        // Personal Records (per-machine for all 15 workout stations!) & Daily Workout Schedule
        private float bestBenchKg;
        private float bestSquatKg;
        private float bestDeadliftKg;
        private Dictionary<string, float> machinePRs = new Dictionary<string, float>();
        private bool dailyWorkoutEnabled;
        private int lastWorkoutDay = -1;

        public static readonly GymAnimKind[] AllPRMachines = new[]
        {
            GymAnimKind.BenchPress,
            GymAnimKind.InclinePress,
            GymAnimKind.SquatRack,
            GymAnimKind.Deadlift,
            GymAnimKind.LegPress,
            GymAnimKind.TBarRow,
            GymAnimKind.PullUpTower,
            GymAnimKind.DumbbellRack,
            GymAnimKind.PreacherCurl,
            GymAnimKind.CableCrossover,
            GymAnimKind.LatPulldown,
            GymAnimKind.LegExtension,
            GymAnimKind.AbBench,
            GymAnimKind.Treadmill,
            GymAnimKind.PunchingBag,
            GymAnimKind.CalisthenicsSpot,
            GymAnimKind.AtlasStone,
            GymAnimKind.LogPress,
            GymAnimKind.GravityChamber
        };

        public static GymAnimKind NormalizePRKind(GymAnimKind kind)
        {
            if (kind == GymAnimKind.TimberPullUp) return GymAnimKind.PullUpTower;
            if (kind == GymAnimKind.BurlapSandbag) return GymAnimKind.PunchingBag;
            return kind;
        }

        public static string GetMachinePRLabel(GymAnimKind kind)
        {
            kind = NormalizePRKind(kind);
            switch (kind)
            {
                case GymAnimKind.BenchPress:       return "Bench Press";
                case GymAnimKind.InclinePress:     return "Incline Press";
                case GymAnimKind.SquatRack:        return "Barbell Squat";
                case GymAnimKind.Deadlift:         return "Deadlift";
                case GymAnimKind.LegPress:         return "45° Leg Press";
                case GymAnimKind.TBarRow:          return "T-Bar Row";
                case GymAnimKind.PullUpTower:      return "Pull-Ups";
                case GymAnimKind.DumbbellRack:     return "Dumbbell Curl";
                case GymAnimKind.PreacherCurl:     return "Preacher Curl";
                case GymAnimKind.CableCrossover:   return "Cable Fly";
                case GymAnimKind.LatPulldown:      return "Lat Pulldown";
                case GymAnimKind.LegExtension:     return "Leg Extension";
                case GymAnimKind.AbBench:          return "Ab Crunches";
                case GymAnimKind.Treadmill:        return "Top Sprint";
                case GymAnimKind.PunchingBag:      return "Punch Force";
                case GymAnimKind.CalisthenicsSpot: return "Calisthenics";
                case GymAnimKind.AtlasStone:       return "Atlas Stone";
                case GymAnimKind.LogPress:         return "Log Press";
                case GymAnimKind.GravityChamber:   return "Gravity G-Force";
                default:                           return kind.ToString();
            }
        }

        public static string GetMachinePRUnit(GymAnimKind kind)
        {
            kind = NormalizePRKind(kind);
            switch (kind)
            {
                case GymAnimKind.PullUpTower:
                case GymAnimKind.AbBench:
                case GymAnimKind.CalisthenicsSpot: return "reps";
                case GymAnimKind.Treadmill:        return "km/h";
                case GymAnimKind.PunchingBag:      return "kgf";
                case GymAnimKind.GravityChamber:   return "G";
                default:                           return "kg";
            }
        }

        public static string FormatMachinePR(GymAnimKind kind, float value)
        {
            kind = NormalizePRKind(kind);
            if (value <= 0.01f) return "—";
            switch (kind)
            {
                case GymAnimKind.PullUpTower:
                case GymAnimKind.AbBench:
                case GymAnimKind.CalisthenicsSpot: return $"{Mathf.RoundToInt(value)} reps";
                case GymAnimKind.Treadmill:        return $"{value:F1} km/h";
                case GymAnimKind.PunchingBag:      return $"{Mathf.RoundToInt(value)} kgf";
                case GymAnimKind.GravityChamber:   return $"{value:F1} G";
                default:                           return $"{value:F1} kg";
            }
        }

        public float GetMachinePR(GymAnimKind kind)
        {
            EnsureInitialized();
            if (machinePRs == null) machinePRs = new Dictionary<string, float>();
            string key = kind.ToString();
            if (machinePRs.TryGetValue(key, out float val) && val > 0.01f) return val;
            if (kind == GymAnimKind.BenchPress) return bestBenchKg;
            if (kind == GymAnimKind.SquatRack) return bestSquatKg;
            if (kind == GymAnimKind.Deadlift) return bestDeadliftKg;
            return 0f;
        }

        public void SetMachinePR(GymAnimKind kind, float value)
        {
            if (machinePRs == null) machinePRs = new Dictionary<string, float>();
            machinePRs[kind.ToString()] = value;
            if (kind == GymAnimKind.BenchPress) bestBenchKg = value;
            else if (kind == GymAnimKind.SquatRack) bestSquatKg = value;
            else if (kind == GymAnimKind.Deadlift) bestDeadliftKg = value;
        }

        public int RecordedPRCount
        {
            get
            {
                EnsureInitialized();
                int count = 0;
                for (int i = 0; i < AllPRMachines.Length; i++)
                {
                    if (GetMachinePR(AllPRMachines[i]) > 0.01f) count++;
                }
                return count;
            }
        }

        private const float AverageAdultHeightCm = 172f;
        private const int RareTickInterval = 250;
        private const float TicksPerDay = 60000f;

        public Pawn Pawn => parent as Pawn;
        public bool IsInitialized => initialized;
        public int TotalWorkoutsCompleted => totalWorkoutsCompleted;
        public int TicksSinceLastWorkout => ticksSinceLastWorkout;

        public float BestBenchKg { get { EnsureInitialized(); return GetMachinePR(GymAnimKind.BenchPress); } }
        public float BestSquatKg { get { EnsureInitialized(); return GetMachinePR(GymAnimKind.SquatRack); } }
        public float BestDeadliftKg { get { EnsureInitialized(); return GetMachinePR(GymAnimKind.Deadlift); } }
        public float PowerliftingTotalKg => BestBenchKg + BestSquatKg + BestDeadliftKg;

        public bool DailyWorkoutEnabled
        {
            get => dailyWorkoutEnabled;
            set => dailyWorkoutEnabled = value;
        }

        public bool TrainedToday => lastWorkoutDay == GenDate.DaysPassed;

        public TrainingGoal Goal
        {
            get => trainingGoal;
            set => trainingGoal = value;
        }

        public string GoalLabel => ("GymExp_Goal_" + trainingGoal).Translate();

        public float GeneticAdultHeightCm
        {
            get { EnsureInitialized(); return geneticAdultHeightCm; }
            set => geneticAdultHeightCm = Mathf.Clamp(value, 125f, 245f);
        }

        public float AdultBodySizeScale
        {
            get
            {
                if (Pawn == null) return 1f;
                float age = Pawn.ageTracker?.AgeBiologicalYearsFloat ?? 25f;
                float bodySize = Pawn.BodySize;
                if (bodySize <= 0.01f) bodySize = Pawn.RaceProps?.baseBodySize ?? 1f;

                // Only normalize out vanilla child life-stage shrinkage (<18 yrs & factor < 1).
                // Never divide adults by CurLifeStage.bodySizeFactor, because custom giant/gnome races
                // and Big & Small frames may apply their racial scale via lifeStage or BodySize directly!
                float raw = bodySize;
                if (age < 18f)
                {
                    float lifeStageFactor = Pawn.ageTracker?.CurLifeStage?.bodySizeFactor ?? 1f;
                    if (lifeStageFactor > 0.10f && lifeStageFactor < 0.99f)
                    {
                        raw = bodySize / lifeStageFactor;
                    }
                }
                return Mathf.Clamp(raw, 0.20f, 6.0f);
            }
        }

        public float RaceHeightMultiplier => Mathf.Pow(AdultBodySizeScale, 0.42f);

        private float BaseHumanHeightCm
        {
            get
            {
                EnsureInitialized();
                float age = Pawn?.ageTracker?.AgeBiologicalYearsFloat ?? 25f;
                if (age >= 18f) return geneticAdultHeightCm;
                if (age <= 0f) return 50f;
                float t = Mathf.Clamp01(age / 18f);
                return Mathf.Lerp(50f, geneticAdultHeightCm, Mathf.Pow(t, 0.62f));
            }
        }

        public float CurrentHeightCm => BaseHumanHeightCm * RaceHeightMultiplier;
        public float CurrentHeightMeters => CurrentHeightCm / 100f;
        public bool IsFemale => Pawn?.gender == Gender.Female;

        private float HumanIdealWeightKg
        {
            get
            {
                float h = BaseHumanHeightCm / 100f;
                float targetBmi = IsFemale ? 21.3f : 22.4f;
                return targetBmi * h * h;
            }
        }

        private float HumanLeanBaseMassKg => HumanIdealWeightKg * 0.42f;
        private float HumanIdealMuscleKg => HumanIdealWeightKg * (IsFemale ? 0.35f : 0.42f);
        private float HumanIdealFatKg => HumanIdealWeightKg * (IsFemale ? 0.23f : 0.16f);

        private float EffectiveWaterOffset
        {
            get
            {
                float offset = waterRetentionOffset;
                // Optional zero-dependency Dubs Bad Hygiene Thirst sync
                if (Pawn?.needs?.AllNeeds != null)
                {
                    var needs = Pawn.needs.AllNeeds;
                    for (int i = 0; i < needs.Count; i++)
                    {
                        Need n = needs[i];
                        if (n?.def != null && n.def.defName == "DBHThirst")
                        {
                            if (n.CurLevelPercentage < 0.55f)
                                offset -= (0.55f - n.CurLevelPercentage) * 0.075f;
                            break;
                        }
                    }
                }
                return Mathf.Clamp(offset, -0.075f, 0.050f);
            }
        }

        private float HumanWaterShiftKg => HumanIdealWeightKg * EffectiveWaterOffset;
        private float HumanDryTotalWeightKg { get { EnsureInitialized(); return HumanLeanBaseMassKg + muscleMassKg + fatMassKg; } }
        private float HumanTotalWeightKg { get { EnsureInitialized(); return Mathf.Max(20f, HumanDryTotalWeightKg + HumanWaterShiftKg); } }

        // Real human tissue water composition: Muscle ~75%, Lean organs/bones ~62%, Adipose fat ~10%
        private float HumanBaselineWaterKg => (HumanLeanBaseMassKg * 0.62f) + (muscleMassKg * 0.75f) + (fatMassKg * 0.10f);
        private float HumanBodyWaterKg
        {
            get
            {
                EnsureInitialized();
                float total = HumanTotalWeightKg;
                return Mathf.Clamp(HumanBaselineWaterKg + HumanWaterShiftKg, total * 0.40f, total * 0.72f);
            }
        }

        public float IdealWeightKg => HumanIdealWeightKg * AdultBodySizeScale;
        public float LeanBaseMassKg => HumanLeanBaseMassKg * AdultBodySizeScale;
        public float IdealMuscleKg => HumanIdealMuscleKg * AdultBodySizeScale;
        public float IdealFatKg => HumanIdealFatKg * AdultBodySizeScale;

        public float MuscleMassKg { get { EnsureInitialized(); return muscleMassKg * AdultBodySizeScale; } }
        public float FatMassKg { get { EnsureInitialized(); return fatMassKg * AdultBodySizeScale; } }
        public float BodyWaterKg => HumanBodyWaterKg * AdultBodySizeScale;
        public float TotalWeightKg => HumanTotalWeightKg * AdultBodySizeScale;

        public float BMI
        {
            get
            {
                float h = BaseHumanHeightCm / 100f;
                if (h <= 0.1f) return 22f;
                return HumanTotalWeightKg / (h * h);
            }
        }

        public float MusclePercent => HumanTotalWeightKg > 0.1f ? (muscleMassKg / HumanTotalWeightKg) * 100f : 35f;
        public float BodyFatPercent => HumanTotalWeightKg > 0.1f ? (fatMassKg / HumanTotalWeightKg) * 100f : 18f;
        public float BodyWaterPercent => HumanTotalWeightKg > 0.1f ? (HumanBodyWaterKg / HumanTotalWeightKg) * 100f : 58f;
        public float WaterRetentionOffset => EffectiveWaterOffset;

        public string HydrationStatusLabel
        {
            get
            {
                float off = EffectiveWaterOffset;
                if (off >= 0.020f) return "GymExp_Hydration_Retaining".Translate();
                if (off >= 0.008f) return "GymExp_Hydration_Full".Translate();
                if (off <= -0.026f) return "GymExp_Hydration_DryCut".Translate();
                if (off <= -0.011f) return "GymExp_Hydration_Low".Translate();
                return "GymExp_Hydration_Optimal".Translate();
            }
        }
        public float MuscleRatio => HumanIdealMuscleKg > 0.1f ? muscleMassKg / HumanIdealMuscleKg : 1f;
        public float FatRatio => HumanIdealFatKg > 0.1f ? fatMassKg / HumanIdealFatKg : 1f;
        public float HeightRatio => BaseHumanHeightCm / AverageAdultHeightCm;

        // === Traits, Genes & Apparel Bonuses ===

        public bool IsGymRat => GymDefOf.GymExp_GymRat != null && Pawn?.story?.traits?.HasTrait(GymDefOf.GymExp_GymRat) == true;

        public int MetabolismDegree
        {
            get
            {
                if (GymDefOf.GymExp_MetabolismType == null || Pawn?.story?.traits == null) return 0;
                Trait t = Pawn.story.traits.GetTrait(GymDefOf.GymExp_MetabolismType);
                return t?.Degree ?? 0;
            }
        }

        public bool HasGeneNamed(string defName)
        {
            if (Pawn?.genes == null) return false;
            var genes = Pawn.genes.GenesListForReading;
            for (int i = 0; i < genes.Count; i++)
            {
                Gene g = genes[i];
                if (g != null && g.Active && g.def != null && g.def.defName == defName) return true;
            }
            return false;
        }

        public bool HasLiftingBelt => HasApparel(GymDefOf.GymExp_LiftingBelt);
        public bool HasGymApparel => HasApparel(GymDefOf.GymExp_GymTankTop) || HasApparel(GymDefOf.GymExp_AthleticTracksuit);

        private bool HasApparel(ThingDef def)
        {
            if (def == null || Pawn?.apparel == null) return false;
            var worn = Pawn.apparel.WornApparel;
            for (int i = 0; i < worn.Count; i++)
            {
                if (worn[i].def == def) return true;
            }
            return false;
        }

        // === Steroid / PED Status ===

        public bool IsEnhanced => GetActiveSteroids().Count > 0;

        public bool HasSteroid(HediffDef def) => def != null && Pawn?.health?.hediffSet?.HasHediff(def) == true;

        public List<Hediff> GetActiveSteroids()
        {
            var result = new List<Hediff>();
            HediffSet hs = Pawn?.health?.hediffSet;
            if (hs == null) return result;
            AddIfPresent(hs, GymDefOf.GymExp_TestosteroneCycle, result);
            AddIfPresent(hs, GymDefOf.GymExp_DianabolCycle, result);
            AddIfPresent(hs, GymDefOf.GymExp_TrenboloneCycle, result);
            AddIfPresent(hs, GymDefOf.GymExp_AnavarCycle, result);
            AddIfPresent(hs, GymDefOf.GymExp_DecaCycle, result);
            AddIfPresent(hs, GymDefOf.GymExp_WinstrolCycle, result);
            return result;
        }

        private static void AddIfPresent(HediffSet hs, HediffDef def, List<Hediff> list)
        {
            if (def == null) return;
            Hediff h = hs.GetFirstHediffOfDef(def);
            if (h != null) list.Add(h);
        }

        public float GetSteroidStrainSeverity()
        {
            Hediff strain = Pawn?.health?.hediffSet?.GetFirstHediffOfDef(GymDefOf.GymExp_SteroidStrain);
            return strain?.Severity ?? 0f;
        }

        public float GetSteroidMuscleBonus()
        {
            float bonus = 0f;
            if (HasSteroid(GymDefOf.GymExp_TestosteroneCycle)) bonus += 0.55f;
            if (HasSteroid(GymDefOf.GymExp_DianabolCycle))     bonus += 0.75f;
            if (HasSteroid(GymDefOf.GymExp_TrenboloneCycle))   bonus += 1.00f;
            if (HasSteroid(GymDefOf.GymExp_AnavarCycle))       bonus += 0.45f;
            if (HasSteroid(GymDefOf.GymExp_DecaCycle))         bonus += 0.65f;
            if (HasSteroid(GymDefOf.GymExp_WinstrolCycle))     bonus += 0.40f;
            return Mathf.Min(bonus, 1.35f);
        }

        public float GetSteroidMuscleMultiplier() => 1f + GetSteroidMuscleBonus();

        public float GetSteroidFatBurnBonus()
        {
            float bonus = 0f;
            if (HasSteroid(GymDefOf.GymExp_TrenboloneCycle))   bonus += 0.55f;
            if (HasSteroid(GymDefOf.GymExp_AnavarCycle))       bonus += 0.42f;
            if (HasSteroid(GymDefOf.GymExp_WinstrolCycle))     bonus += 0.35f;
            if (HasSteroid(GymDefOf.GymExp_TestosteroneCycle)) bonus += 0.12f;
            return Mathf.Min(bonus, 0.85f);
        }

        public float GetSteroidFatBurnMultiplier() => 1f + GetSteroidFatBurnBonus();

        public bool IsLeanBuild => Category == PhysiqueCategory.Lean || Category == PhysiqueCategory.ShreddedAthlete;
        public bool IsHeavyPowerBuild => Category == PhysiqueCategory.Powerhouse || Category == PhysiqueCategory.EnhancedTitan || Category == PhysiqueCategory.Powerlifter;

        public PhysiqueCategory Category
        {
            get
            {
                float bmi = BMI;
                float bf = BodyFatPercent;
                float mr = MuscleRatio;

                float shreddedFatMax = IsFemale ? 20.5f : 13.5f;
                float highFatThreshold = IsFemale ? 31.5f : 25.5f;
                float obeseFatThreshold = IsFemale ? 38.5f : 32.5f;

                if (bmi < 18.0f && mr < 1.02f) return PhysiqueCategory.Underweight;
                if (mr >= 1.58f) return PhysiqueCategory.EnhancedTitan;
                if (mr >= 1.32f && bf >= highFatThreshold) return PhysiqueCategory.Powerlifter;
                if (mr >= 1.38f) return PhysiqueCategory.Powerhouse;
                if (bf >= obeseFatThreshold || (bmi >= 33.5f && mr < 1.25f)) return PhysiqueCategory.Obese;
                if (bf >= highFatThreshold) return PhysiqueCategory.Overweight;
                if (mr >= 1.24f) return PhysiqueCategory.Muscular;
                if (mr >= 1.05f && bf <= shreddedFatMax) return PhysiqueCategory.ShreddedAthlete;
                if (mr >= 1.08f && bf <= highFatThreshold - 3f) return PhysiqueCategory.Athletic;
                if (bf <= shreddedFatMax + 1.0f) return PhysiqueCategory.Lean;
                return PhysiqueCategory.Average;
            }
        }

        public string CategoryLabel => ("GymExp_Cat_" + Category).Translate();

        public Color CategoryColor
        {
            get
            {
                switch (Category)
                {
                    case PhysiqueCategory.ShreddedAthlete: return new Color(0.30f, 0.90f, 0.78f);
                    case PhysiqueCategory.Lean: return new Color(0.45f, 0.82f, 0.95f);
                    case PhysiqueCategory.Athletic: return new Color(0.42f, 0.85f, 0.45f);
                    case PhysiqueCategory.Muscular: return new Color(0.95f, 0.72f, 0.25f);
                    case PhysiqueCategory.Powerhouse: return new Color(0.95f, 0.46f, 0.22f);
                    case PhysiqueCategory.EnhancedTitan: return new Color(0.95f, 0.24f, 0.36f);
                    case PhysiqueCategory.Powerlifter: return new Color(0.88f, 0.52f, 0.30f);
                    case PhysiqueCategory.Overweight: return new Color(0.85f, 0.65f, 0.35f);
                    case PhysiqueCategory.Obese: return new Color(0.82f, 0.38f, 0.32f);
                    case PhysiqueCategory.Underweight: return new Color(0.60f, 0.72f, 0.88f);
                    default: return Color.white;
                }
            }
        }

        public override void PostSpawnSetup(bool respawningAfterLoad)
        {
            base.PostSpawnSetup(respawningAfterLoad);
            EnsureInitialized();
            if (respawningAfterLoad) ClampMasses();
        }

        public override void PostExposeData()
        {
            base.PostExposeData();
            Scribe_Values.Look(ref initialized, "gym_initialized", false);
            Scribe_Values.Look(ref geneticAdultHeightCm, "gym_geneticAdultHeightCm", 172f);
            Scribe_Values.Look(ref muscleMassKg, "gym_muscleMassKg", 28f);
            Scribe_Values.Look(ref fatMassKg, "gym_fatMassKg", 14f);
            Scribe_Values.Look(ref waterRetentionOffset, "gym_waterRetentionOffset", 0f);
            Scribe_Values.Look(ref ticksSinceLastWorkout, "gym_ticksSinceLastWorkout", 0);
            Scribe_Values.Look(ref totalWorkoutsCompleted, "gym_totalWorkoutsCompleted", 0);
            Scribe_Values.Look(ref trainingGoal, "gym_trainingGoal", TrainingGoal.Balanced);
            Scribe_Values.Look(ref bestBenchKg, "gym_bestBenchKg", 0f);
            Scribe_Values.Look(ref bestSquatKg, "gym_bestSquatKg", 0f);
            Scribe_Values.Look(ref bestDeadliftKg, "gym_bestDeadliftKg", 0f);
            Scribe_Collections.Look(ref machinePRs, "gym_machinePRs", LookMode.Value, LookMode.Value);
            Scribe_Values.Look(ref dailyWorkoutEnabled, "gym_dailyWorkoutEnabled", false);
            Scribe_Values.Look(ref lastWorkoutDay, "gym_lastWorkoutDay", -1);

            if (Scribe.mode == LoadSaveMode.PostLoadInit)
            {
                if (machinePRs == null) machinePRs = new Dictionary<string, float>();
                if (bestBenchKg > 0f && !machinePRs.ContainsKey(GymAnimKind.BenchPress.ToString()))
                    machinePRs[GymAnimKind.BenchPress.ToString()] = bestBenchKg;
                if (bestSquatKg > 0f && !machinePRs.ContainsKey(GymAnimKind.SquatRack.ToString()))
                    machinePRs[GymAnimKind.SquatRack.ToString()] = bestSquatKg;
                if (bestDeadliftKg > 0f && !machinePRs.ContainsKey(GymAnimKind.Deadlift.ToString()))
                    machinePRs[GymAnimKind.Deadlift.ToString()] = bestDeadliftKg;
            }
        }

        public void EnsureInitialized()
        {
            if (initialized || Pawn == null) return;
            initialized = true;

            int seed = Pawn.thingIDNumber * 397 ^ (Pawn.Name?.ToStringShort?.GetHashCode() ?? 17);
            Rand.PushState(seed);
            try
            {
                bool female = Pawn.gender == Gender.Female;
                float meanHeight = female ? 164.5f : 177.5f;
                float stdDev = female ? 6.8f : 7.6f;

                float height = Rand.Gaussian(meanHeight, stdDev);
                float muscleMult = Rand.Range(0.90f, 1.12f);
                float fatMult = Rand.Range(0.82f, 1.20f);

                BodyTypeDef body = Pawn.story?.bodyType;
                if (body == BodyTypeDefOf.Hulk)
                {
                    height += Rand.Range(4f, 11f);
                    muscleMult *= Rand.Range(1.26f, 1.44f);
                    fatMult *= Rand.Range(0.85f, 1.15f);
                }
                else if (body == BodyTypeDefOf.Fat)
                {
                    fatMult *= Rand.Range(1.60f, 2.15f);
                    muscleMult *= Rand.Range(0.92f, 1.08f);
                }
                else if (body == BodyTypeDefOf.Thin)
                {
                    height += Rand.Range(-3f, 4f);
                    muscleMult *= Rand.Range(0.76f, 0.92f);
                    fatMult *= Rand.Range(0.55f, 0.78f);
                }

                // Biotech genes (both vanilla Biotech & Gym Expansion custom genes!)
                if (Pawn.genes != null)
                {
                    foreach (Gene gene in Pawn.genes.GenesListForReading)
                    {
                        if (gene == null || !gene.Active || gene.def == null) continue;
                        string dn = gene.def.defName;
                        if (dn == "Body_Hulk") { height += 7f; muscleMult *= 1.15f; }
                        else if (dn == "Body_Fat") { fatMult *= 1.25f; }
                        else if (dn == "Body_Thin") { height -= 3f; muscleMult *= 0.90f; fatMult *= 0.85f; }
                        else if (dn == "Robust" || dn == "StrongMeleeDamage") { height += 3.5f; muscleMult *= 1.10f; }
                        else if (dn == "Delicate" || dn == "WeakMeleeDamage") { height -= 3.5f; muscleMult *= 0.90f; }
                        else if (dn == "GymExp_Gene_GiantStature") { height += 24f; muscleMult *= 1.14f; }
                        else if (dn == "GymExp_Gene_CompactStature") { height -= 20f; }
                        else if (dn == "GymExp_Gene_MyostatinDeficiency") { muscleMult *= 1.28f; fatMult *= 0.75f; }
                        else if (dn == "GymExp_Gene_HyperMetabolism") { fatMult *= 0.65f; }
                    }
                }

                if (Pawn.story?.traits != null)
                {
                    foreach (Trait trait in Pawn.story.traits.allTraits)
                    {
                        if (trait?.def == null) continue;
                        string tdn = trait.def.defName;
                        if (tdn == "Brawler" || tdn == "Tough") muscleMult *= 1.12f;
                        else if (tdn == "SpeedOffset" && trait.Degree > 0) { fatMult *= 0.76f; muscleMult *= 1.06f; }
                        else if (tdn == "Nimble") { fatMult *= 0.80f; muscleMult *= 1.05f; }
                        else if (tdn == "Gourmand") fatMult *= 1.22f;
                        else if (tdn == "GymExp_GymRat") { muscleMult *= 1.12f; fatMult *= 0.85f; }
                        else if (tdn == "GymExp_MetabolismType")
                        {
                            if (trait.Degree == -1) { fatMult *= 0.72f; muscleMult *= 0.92f; } // Hardgainer
                            else if (trait.Degree == 1) { fatMult *= 1.28f; muscleMult *= 1.08f; } // Easy Gainer
                            else if (trait.Degree == 2) { muscleMult *= 1.20f; fatMult *= 0.85f; } // Genetic Freak
                        }
                    }
                }

                geneticAdultHeightCm = Mathf.Clamp(height, 130f, 238f);
                fatMult = Mathf.Max(fatMult, 0.58f); // Prevent stacked lean traits/genes from spawning sub-physiological body fat
                muscleMassKg = HumanIdealMuscleKg * muscleMult;
                fatMassKg = HumanIdealFatKg * fatMult;
                ClampMasses();

                // Realistic starting baseline PRs for the classic Big 3 (other 12 machines unlock their first PR when trained!)
                SetMachinePR(GymAnimKind.BenchPress, RoundTo2Point5(EstimateMachinePerformance(GymAnimKind.BenchPress) * 0.78f));
                SetMachinePR(GymAnimKind.SquatRack,  RoundTo2Point5(EstimateMachinePerformance(GymAnimKind.SquatRack)  * 0.78f));
                SetMachinePR(GymAnimKind.Deadlift,   RoundTo2Point5(EstimateMachinePerformance(GymAnimKind.Deadlift)   * 0.78f));
            }
            finally
            {
                Rand.PopState();
            }
        }

        private float CurrentNaturalCap
        {
            get
            {
                float cap = 1.56f;
                if (MetabolismDegree == 2) cap += 0.12f; // Genetic Freak
                if (HasGeneNamed("GymExp_Gene_MyostatinDeficiency")) cap += 0.26f;
                return cap;
            }
        }

        private float CurrentMaxMuscleRatio => IsEnhanced ? Mathf.Max(2.05f, CurrentNaturalCap + 0.35f) : CurrentNaturalCap;

        private float EssentialBodyFatFloorFraction
        {
            get
            {
                bool extremeCut = GetSteroidFatBurnBonus() > 0.05f ||
                                  (Pawn?.needs?.food != null && Pawn.needs.food.CurLevelPercentage < 0.10f);
                if (IsFemale) return extremeCut ? 0.100f : 0.115f; // Biological essential fat floor for women (10.0% - 11.5%)
                return extremeCut ? 0.055f : 0.065f;               // Biological essential fat floor for men (5.5% - 6.5%)
            }
        }

        private float HealthyLeanBodyFatPercent => IsFemale ? 17.5f : 11.5f;

        private void ClampMasses()
        {
            float minMuscle = HumanIdealMuscleKg * 0.58f;
            float maxMuscle = HumanIdealMuscleKg * Mathf.Max(CurrentMaxMuscleRatio, MuscleRatio > CurrentNaturalCap ? 2.25f : CurrentNaturalCap);
            muscleMassKg = Mathf.Clamp(muscleMassKg, minMuscle, maxMuscle);

            // Derive minFat from actual lean mass so even heavy Hulks stay above biological essential body fat %
            float leanMass = HumanLeanBaseMassKg + muscleMassKg;
            float minPct = EssentialBodyFatFloorFraction;
            float minFat = leanMass * (minPct / (1f - minPct));
            float maxFat = HumanIdealWeightKg * 0.95f;
            fatMassKg = Mathf.Clamp(fatMassKg, minFat, maxFat);
        }

        public void ModifyMuscle(float deltaKg, bool respectCap = true)
        {
            EnsureInitialized();
            if (Mathf.Approximately(deltaKg, 0f)) return;

            if (deltaKg > 0f)
            {
                // Trait & Gene muscle modifiers
                if (MetabolismDegree == -1) deltaKg *= 0.82f;
                else if (MetabolismDegree == 1) deltaKg *= 1.12f;
                else if (MetabolismDegree == 2) deltaKg *= 1.28f;
                if (HasGeneNamed("GymExp_Gene_MyostatinDeficiency")) deltaKg *= 1.35f;

                if (respectCap)
                {
                    float cap = CurrentMaxMuscleRatio;
                    if (MuscleRatio >= cap) return;

                    if (trainingGoal == TrainingGoal.LeanCut && MuscleRatio >= 1.24f)
                    {
                        deltaKg *= 0.12f;
                    }
                    else if (MuscleRatio > cap - 0.30f)
                    {
                        float slowdown = Mathf.Clamp01((cap - MuscleRatio) / 0.30f);
                        deltaKg *= Mathf.Max(0.15f, slowdown);
                    }
                }
            }

            muscleMassKg += deltaKg;
            ClampMasses();
        }

        public void ModifyFat(float deltaKg)
        {
            EnsureInitialized();
            if (Mathf.Approximately(deltaKg, 0f)) return;

            bool hyperMeta = HasGeneNamed("GymExp_Gene_HyperMetabolism");
            if (deltaKg > 0f)
            {
                if (MetabolismDegree == -1) deltaKg *= 0.65f;
                else if (MetabolismDegree == 1) deltaKg *= 1.32f;
                if (hyperMeta) deltaKg *= 0.40f;
            }
            else
            {
                if (MetabolismDegree == -1) deltaKg *= 1.35f;
                else if (MetabolismDegree == 1) deltaKg *= 0.80f;
                if (hyperMeta) deltaKg *= 1.55f;

                // Physiological diminishing returns (leptin resistance) as body fat approaches essential floor
                bool starving = Pawn?.needs?.food != null && Pawn.needs.food.CurLevelPercentage < 0.12f;
                if (!starving)
                {
                    float hardFloorPct = EssentialBodyFatFloorFraction * 100f;
                    float softFloorPct = HealthyLeanBodyFatPercent;
                    if (trainingGoal == TrainingGoal.LeanCut) softFloorPct -= 2.5f;
                    if (GetSteroidFatBurnBonus() > 0.05f) softFloorPct -= 2.0f;
                    if (BodyFatPercent < softFloorPct)
                    {
                        float t = Mathf.Clamp01((BodyFatPercent - hardFloorPct) / Mathf.Max(1.5f, softFloorPct - hardFloorPct));
                        deltaKg *= Mathf.Lerp(0.10f, 1.0f, t);
                    }
                }
            }

            fatMassKg += deltaKg;
            ClampMasses();
        }

        public void ModifyWaterRetention(float deltaFraction)
        {
            EnsureInitialized();
            if (Mathf.Approximately(deltaFraction, 0f)) return;
            waterRetentionOffset = Mathf.Clamp(waterRetentionOffset + deltaFraction, -0.055f, 0.045f);
        }

        // === EXACT DEV-MODE PRECISION SETTERS (Bypass metabolism/leptin scaling so +1/-1 and sliders hit exact values!) ===

        public float DevMinHeightCm => 125f * RaceHeightMultiplier;
        public float DevMaxHeightCm => 245f * RaceHeightMultiplier;
        public float DevMinMuscleKg => HumanIdealMuscleKg * 0.58f * AdultBodySizeScale;
        public float DevMaxMuscleKg => HumanIdealMuscleKg * 2.35f * AdultBodySizeScale;
        public float DevMinFatKg
        {
            get
            {
                float leanMass = HumanLeanBaseMassKg + muscleMassKg;
                float minPct = EssentialBodyFatFloorFraction;
                return leanMass * (minPct / (1f - minPct)) * AdultBodySizeScale;
            }
        }
        public float DevMaxFatKg => HumanIdealWeightKg * 0.95f * AdultBodySizeScale;
        public float DevMinTotalWeightKg
        {
            get
            {
                float minM = HumanIdealMuscleKg * 0.58f;
                float lean = HumanLeanBaseMassKg + minM;
                float minPct = EssentialBodyFatFloorFraction;
                float minF = lean * (minPct / (1f - minPct));
                return Mathf.Max(20f, lean + minF + HumanWaterShiftKg) * AdultBodySizeScale;
            }
        }
        public float DevMaxTotalWeightKg => (HumanLeanBaseMassKg + HumanIdealMuscleKg * 2.35f + HumanIdealWeightKg * 0.95f + HumanWaterShiftKg) * AdultBodySizeScale;

        public void DevSetExactHeightCm(float targetDisplayedCm)
        {
            EnsureInitialized();
            float raceMult = Mathf.Max(0.1f, RaceHeightMultiplier);
            float baseTarget = targetDisplayedCm / raceMult;
            float age = Pawn?.ageTracker?.AgeBiologicalYearsFloat ?? 25f;
            if (age < 18f && age > 0.1f)
            {
                float f = Mathf.Pow(Mathf.Clamp01(age / 18f), 0.62f);
                if (f > 0.05f) baseTarget = 50f + (baseTarget - 50f) / f;
            }
            geneticAdultHeightCm = Mathf.Clamp(baseTarget, 125f, 245f);
            DevClampMassesPrecise();
            RefreshDevVisuals();
        }

        public void DevSetExactMuscleKg(float targetDisplayedMuscleKg)
        {
            EnsureInitialized();
            float scale = Mathf.Max(0.1f, AdultBodySizeScale);
            float minM = HumanIdealMuscleKg * 0.58f;
            float maxM = HumanIdealMuscleKg * 2.35f;
            muscleMassKg = Mathf.Clamp(targetDisplayedMuscleKg / scale, minM, maxM);
            DevClampMassesPrecise();
            RefreshDevVisuals();
        }

        public void DevSetExactFatKg(float targetDisplayedFatKg)
        {
            EnsureInitialized();
            float scale = Mathf.Max(0.1f, AdultBodySizeScale);
            float leanMass = HumanLeanBaseMassKg + muscleMassKg;
            float minPct = EssentialBodyFatFloorFraction;
            float minF = leanMass * (minPct / (1f - minPct));
            float maxF = HumanIdealWeightKg * 0.95f;
            fatMassKg = Mathf.Clamp(targetDisplayedFatKg / scale, minF, maxF);
            RefreshDevVisuals();
        }

        public void DevSetExactTotalWeightKg(float targetDisplayedWeightKg)
        {
            EnsureInitialized();
            float scale = Mathf.Max(0.1f, AdultBodySizeScale);
            float targetHumanTotal = targetDisplayedWeightKg / scale;
            float desiredSoft = targetHumanTotal - HumanLeanBaseMassKg - HumanWaterShiftKg;

            float minM = HumanIdealMuscleKg * 0.58f;
            float maxM = HumanIdealMuscleKg * 2.35f;
            float maxF = HumanIdealWeightKg * 0.95f;

            float curSoft = Mathf.Max(1f, muscleMassKg + fatMassKg);
            float mShare = Mathf.Clamp(muscleMassKg / curSoft, 0.20f, 0.85f);

            float newM = Mathf.Clamp(desiredSoft * mShare, minM, maxM);
            float lean = HumanLeanBaseMassKg + newM;
            float minPct = EssentialBodyFatFloorFraction;
            float minF = lean * (minPct / (1f - minPct));
            float newF = Mathf.Clamp(desiredSoft - newM, minF, maxF);

            // Second pass: if fat hit a clamp bound, absorb remaining delta into muscle cleanly
            float diff = desiredSoft - (newM + newF);
            if (Mathf.Abs(diff) > 0.02f)
            {
                newM = Mathf.Clamp(newM + diff, minM, maxM);
                lean = HumanLeanBaseMassKg + newM;
                minF = lean * (minPct / (1f - minPct));
                newF = Mathf.Clamp(desiredSoft - newM, minF, maxF);
            }

            muscleMassKg = newM;
            fatMassKg = newF;
            RefreshDevVisuals();
        }

        public void DevSetWaterOffsetPercent(float offsetPercent)
        {
            EnsureInitialized();
            waterRetentionOffset = Mathf.Clamp(offsetPercent / 100f, -0.055f, 0.045f);
            RefreshDevVisuals();
        }

        public void DevApplyPreset(string presetKey)
        {
            EnsureInitialized();
            switch (presetKey)
            {
                case "Natural":
                    muscleMassKg = HumanIdealMuscleKg;
                    fatMassKg = HumanIdealFatKg;
                    waterRetentionOffset = 0f;
                    break;
                case "LeanAthlete":
                    muscleMassKg = HumanIdealMuscleKg * 1.18f;
                    fatMassKg = (HumanLeanBaseMassKg + muscleMassKg) * (IsFemale ? 0.19f / 0.81f : 0.115f / 0.885f);
                    waterRetentionOffset = -0.015f;
                    break;
                case "Bodybuilder":
                    muscleMassKg = HumanIdealMuscleKg * 1.62f;
                    fatMassKg = (HumanLeanBaseMassKg + muscleMassKg) * (IsFemale ? 0.165f / 0.835f : 0.095f / 0.905f);
                    waterRetentionOffset = 0.015f;
                    break;
                case "Powerlifter":
                    muscleMassKg = HumanIdealMuscleKg * 1.48f;
                    fatMassKg = (HumanLeanBaseMassKg + muscleMassKg) * (IsFemale ? 0.32f / 0.68f : 0.26f / 0.74f);
                    waterRetentionOffset = 0.025f;
                    break;
            }
            DevClampMassesPrecise();
            RefreshDevVisuals();
        }

        private void DevClampMassesPrecise()
        {
            float minM = HumanIdealMuscleKg * 0.58f;
            float maxM = HumanIdealMuscleKg * 2.35f;
            muscleMassKg = Mathf.Clamp(muscleMassKg, minM, maxM);
            float leanMass = HumanLeanBaseMassKg + muscleMassKg;
            float minPct = EssentialBodyFatFloorFraction;
            float minF = leanMass * (minPct / (1f - minPct));
            float maxF = HumanIdealWeightKg * 0.95f;
            fatMassKg = Mathf.Clamp(fatMassKg, minF, maxF);
        }

        private void RefreshDevVisuals()
        {
            TryUpdateDynamicBodyType();
            Pawn?.Drawer?.renderer?.SetAllGraphicsDirty();
        }

        public float EstimateMachinePerformance(GymAnimKind kind)
        {
            float basePower = MuscleMassKg * 2.05f + (TotalWeightKg * 0.25f);
            if (IsEnhanced) basePower *= 1.12f;
            if (HasLiftingBelt && (kind == GymAnimKind.BenchPress || kind == GymAnimKind.InclinePress ||
                kind == GymAnimKind.SquatRack || kind == GymAnimKind.Deadlift || kind == GymAnimKind.LegPress || kind == GymAnimKind.TBarRow))
                basePower *= 1.05f;
            if (Pawn?.health?.hediffSet?.HasHediff(GymDefOf.GymExp_PreWorkoutHigh) == true) basePower *= 1.05f;

            float meleeLvl = Pawn?.skills?.GetSkill(SkillDefOf.Melee)?.Level ?? 4f;
            float cardioBonus = Pawn?.health?.hediffSet?.GetFirstHediffOfDef(GymDefOf.GymExp_CardioEndurance)?.Severity ?? 0f;
            float strengthToWeight = TotalWeightKg > 1f ? (MuscleMassKg / TotalWeightKg) : 0.40f;

            float sizeCap = Mathf.Max(1f, AdultBodySizeScale);
            switch (kind)
            {
                case GymAnimKind.BenchPress:     return Mathf.Clamp(basePower * 0.94f, 10f, 300f * sizeCap);
                case GymAnimKind.InclinePress:   return Mathf.Clamp(basePower * 0.78f, 10f, 250f * sizeCap);
                case GymAnimKind.SquatRack:      return Mathf.Clamp(basePower * 1.32f, 15f, 410f * sizeCap);
                case GymAnimKind.Deadlift:       return Mathf.Clamp(basePower * 1.56f, 20f, 465f * sizeCap);
                case GymAnimKind.LegPress:       return Mathf.Clamp(basePower * 2.15f, 25f, 680f * sizeCap);
                case GymAnimKind.TBarRow:        return Mathf.Clamp(basePower * 0.90f, 10f, 275f * sizeCap);
                case GymAnimKind.LatPulldown:    return Mathf.Clamp(basePower * 0.84f, 10f, 220f * sizeCap);
                case GymAnimKind.LegExtension:   return Mathf.Clamp(basePower * 0.82f, 10f, 230f * sizeCap);
                case GymAnimKind.PreacherCurl:   return Mathf.Clamp(basePower * 0.46f, 5f,  130f * sizeCap);
                case GymAnimKind.DumbbellRack:   return Mathf.Clamp(basePower * 0.28f, 2.5f, 80f * sizeCap);
                case GymAnimKind.CableCrossover: return Mathf.Clamp(basePower * 0.34f, 5f,   95f * sizeCap);

                // Bodyweight / Endurance / Athletic PRs (Lean & Shredded Athletes shine here!)
                case GymAnimKind.PullUpTower:
                {
                    float reps = (strengthToWeight * 54f) + (MuscleRatio * 8f) - Mathf.Max(0f, BodyFatPercent - 14f) * 0.75f + cardioBonus * 4f;
                    return Mathf.Clamp(Mathf.Round(reps), 2f, 65f);
                }
                case GymAnimKind.AbBench:
                {
                    float reps = 22f + (strengthToWeight * 68f) + cardioBonus * 14f - Mathf.Max(0f, BodyFatPercent - 15f) * 1.1f;
                    return Mathf.Clamp(Mathf.Round(reps), 8f, 140f);
                }
                case GymAnimKind.Treadmill:
                {
                    // Top sprint speed in km/h (rewards Lean/Shredded MoveSpeed + Cardio Conditioning)
                    float speedKmh = 13.5f + (MoveSpeedFactor - 1f) * 28f + cardioBonus * 3.2f + (MuscleRatio - 1f) * 2.2f - Mathf.Max(0f, BodyFatPercent - 18f) * 0.14f;
                    return Mathf.Clamp(Mathf.Round(speedKmh * 5f) / 5f, 8.0f, 34.0f);
                }
                case GymAnimKind.PunchingBag:
                case GymAnimKind.BurlapSandbag:
                {
                    // Strike force in kgf (rewards Muscle + Weight + Melee Skill)
                    float kgf = (MuscleMassKg * 4.4f) + (TotalWeightKg * 1.25f) + (meleeLvl * 9.5f) + (IsEnhanced ? 45f : 0f);
                    return Mathf.Clamp(Mathf.Round(kgf / 5f) * 5f, 80f, 650f);
                }
                case GymAnimKind.TimberPullUp:
                {
                    float reps = (strengthToWeight * 54f) + (MuscleRatio * 8f) - Mathf.Max(0f, BodyFatPercent - 14f) * 0.75f + cardioBonus * 4f;
                    return Mathf.Clamp(Mathf.Round(reps), 2f, 65f);
                }
                case GymAnimKind.CalisthenicsSpot:
                {
                    // Consecutive bodyweight reps (push-ups / sit-ups / burpees)
                    float reps = 26f + (strengthToWeight * 78f) + (MuscleRatio * 14f) + cardioBonus * 18f - Mathf.Max(0f, BodyFatPercent - 16f) * 1.15f;
                    return Mathf.Clamp(Mathf.Round(reps), 10f, 180f);
                }
                case GymAnimKind.AtlasStone:
                    return Mathf.Clamp(basePower * 1.18f, 15f, 260f * sizeCap);
                case GymAnimKind.LogPress:
                    return Mathf.Clamp(basePower * 0.88f, 15f, 225f * sizeCap);
                case GymAnimKind.GravityChamber:
                {
                    // Sustained high-gravity training tolerance in G-Force (1.5 G to 12.0 G!)
                    float gForce = 1.4f + (MuscleRatio * 2.35f) + cardioBonus * 1.35f + (IsEnhanced ? 1.45f : 0f) + (meleeLvl * 0.08f) - Mathf.Max(0f, BodyFatPercent - 24f) * 0.05f;
                    return Mathf.Clamp(Mathf.Round(gForce * 10f) / 10f, 1.5f, 12.0f);
                }
                default:
                    return 0f;
            }
        }

        private static float RoundTo2Point5(float val) => Mathf.Round(val / 2.5f) * 2.5f;

        private static float RoundMachinePR(GymAnimKind kind, float raw)
        {
            kind = NormalizePRKind(kind);
            switch (kind)
            {
                case GymAnimKind.PullUpTower:
                case GymAnimKind.AbBench:
                case GymAnimKind.CalisthenicsSpot: return Mathf.Round(raw);
                case GymAnimKind.Treadmill:        return Mathf.Round(raw * 5f) / 5f;
                case GymAnimKind.GravityChamber:   return Mathf.Round(raw * 10f) / 10f;
                case GymAnimKind.PunchingBag:      return Mathf.Round(raw / 5f) * 5f;
                default:                           return RoundTo2Point5(raw);
            }
        }

        private static float GetMinPRIncrement(GymAnimKind kind)
        {
            kind = NormalizePRKind(kind);
            switch (kind)
            {
                case GymAnimKind.PullUpTower:
                case GymAnimKind.AbBench:
                case GymAnimKind.CalisthenicsSpot: return 1f;
                case GymAnimKind.Treadmill:        return 0.2f;
                case GymAnimKind.GravityChamber:   return 0.1f;
                case GymAnimKind.PunchingBag:      return 5f;
                default:                           return 2.5f;
            }
        }

        private void TryRecordPR(GymAnimKind animKind, bool isSpotted = false)
        {
            animKind = NormalizePRKind(animKind);
            if (animKind == GymAnimKind.None || animKind == GymAnimKind.IceBath || animKind == GymAnimKind.Sauna || animKind == GymAnimKind.CryoRecoveryPod) return;

            float spotMult = isSpotted ? 1.06f : 1.0f;
            float est = RoundMachinePR(animKind, EstimateMachinePerformance(animKind) * spotMult * Rand.Range(0.95f, 1.05f));
            if (est <= 0.01f) return;

            float prev = GetMachinePR(animKind);
            float minInc = GetMinPRIncrement(animKind);
            bool brokePR = (prev <= 0.01f) || (est >= prev + minInc - 0.001f);

            if (brokePR)
            {
                SetMachinePR(animKind, est);
                if (Pawn != null)
                {
                    if (Pawn.Map != null)
                    {
                        string prLabel = GetMachinePRLabel(animKind);
                        string formatted = FormatMachinePR(animKind, est);
                        MoteMaker.ThrowText(Pawn.DrawPos, Pawn.Map,
                            "GymExp_NewMachinePRMote".Translate(prLabel, formatted),
                            new Color(1f, 0.85f, 0.25f), 4.5f);
                    }
                    if (GymDefOf.GymExp_NewPR != null)
                    {
                        Pawn.needs?.mood?.thoughts?.memories?.TryGainMemory(GymDefOf.GymExp_NewPR);
                    }
                }
            }
        }

        public void ApplyWorkoutTick(GymWorkoutType workoutType, float musclePerDay, float fatBurnPerDay, int deltaTicks, Room room, bool isSpotted = false)
        {
            EnsureInitialized();
            ticksSinceLastWorkout = 0;

            float speed = GymExpansionMod.Settings?.changeSpeedMultiplier ?? 1.0f;
            float dayFraction = (deltaTicks / TicksPerDay) * speed;

            // Additive bonus stacking (balanced progression without multiplicative runaway!)
            float muscleBonus = 0f;
            if (Pawn.health?.hediffSet?.HasHediff(GymDefOf.GymExp_ProteinBoost) == true) muscleBonus += 0.35f;
            if (Pawn.health?.hediffSet?.HasHediff(GymDefOf.GymExp_PreWorkoutHigh) == true) muscleBonus += 0.20f;
            muscleBonus += GetSteroidMuscleBonus();
            muscleBonus += Mathf.Max(0f, RoomRoleWorker_Gym.GetGymRoomEfficiencyFactor(room) - 1f);
            if (IsGymRat) muscleBonus += 0.18f;
            if (HasLiftingBelt && workoutType == GymWorkoutType.Compound) muscleBonus += 0.12f;
            if (HasGymApparel) muscleBonus += 0.08f;
            if (isSpotted) muscleBonus += 0.18f;

            float fatBonus = 0f;
            if (Pawn.health?.hediffSet?.HasHediff(GymDefOf.GymExp_PreWorkoutHigh) == true) fatBonus += 0.15f;
            fatBonus += GetSteroidFatBurnBonus();
            fatBonus += Mathf.Max(0f, RoomRoleWorker_Gym.GetGymRoomEfficiencyFactor(room) - 1f) * 0.75f;

            float foodPct = Pawn.needs?.food?.CurLevelPercentage ?? 0.5f;
            float nutritionFactor = foodPct < 0.15f ? 0.25f : (foodPct < 0.35f ? 0.65f : 1.0f);

            float goalMuscleMult = trainingGoal == TrainingGoal.MassBulk ? 1.15f : (trainingGoal == TrainingGoal.LeanCut ? 0.70f : 1.0f);
            float goalFatMult = trainingGoal == TrainingGoal.LeanCut ? 1.25f : (trainingGoal == TrainingGoal.MassBulk ? 0.75f : 1.0f);

            float muscleDelta = musclePerDay * dayFraction * (1f + muscleBonus) * nutritionFactor * goalMuscleMult;
            float fatDelta = -fatBurnPerDay * dayFraction * (1f + fatBonus) * goalFatMult;

            ModifyMuscle(muscleDelta);
            ModifyFat(fatDelta);

            // Sweat loss during intense workouts (stronger during Cardio or warm rooms)
            float sweatRate = workoutType == GymWorkoutType.Cardio ? 0.042f : (workoutType == GymWorkoutType.Hybrid ? 0.032f : 0.020f);
            float tempC = Pawn?.AmbientTemperature ?? 21f;
            if (tempC > 28f) sweatRate *= 1f + Mathf.Min(0.8f, (tempC - 28f) * 0.04f);
            ModifyWaterRetention(-sweatRate * dayFraction);
        }

        public void RegisterWorkoutCompleted(GymWorkoutType workoutType, GymAnimKind animKind, Room room, bool isSpotted = false)
        {
            totalWorkoutsCompleted++;
            ticksSinceLastWorkout = 0;
            lastWorkoutDay = GenDate.DaysPassed;

            if (Pawn?.health == null) return;

            if (workoutType == GymWorkoutType.Compound || workoutType == GymWorkoutType.Isolation || workoutType == GymWorkoutType.Hybrid)
            {
                Hediff pump = Pawn.health.hediffSet.GetFirstHediffOfDef(GymDefOf.GymExp_WorkoutPump);
                float gain = workoutType == GymWorkoutType.Compound ? 0.75f : 0.50f;
                if (pump == null)
                {
                    pump = HediffMaker.MakeHediff(GymDefOf.GymExp_WorkoutPump, Pawn);
                    pump.Severity = gain;
                    Pawn.health.AddHediff(pump);
                }
                else
                {
                    pump.Severity = Mathf.Min(1f, pump.Severity + gain * 0.7f);
                }

                // Heavy compound sessions can leave mild DOMS soreness; overtraining while exhausted risks Muscle Strain
                // Spacer Gravity Chamber uses inertial dampeners (0 soreness / 0 strain!)
                if (workoutType == GymWorkoutType.Compound && animKind != GymAnimKind.GravityChamber && Rand.Value < 0.30f)
                {
                    if (!Pawn.health.hediffSet.HasHediff(GymDefOf.GymExp_IceBathRecovery) &&
                        !Pawn.health.hediffSet.HasHediff(GymDefOf.GymExp_SaunaRelaxed) &&
                        !Pawn.health.hediffSet.HasHediff(GymDefOf.GymExp_CryoRegen))
                    {
                        Hediff doms = Pawn.health.hediffSet.GetFirstHediffOfDef(GymDefOf.GymExp_MuscleSoreness);
                        if (doms == null)
                        {
                            doms = HediffMaker.MakeHediff(GymDefOf.GymExp_MuscleSoreness, Pawn);
                            doms.Severity = 0.55f;
                            Pawn.health.AddHediff(doms);
                        }
                    }

                    float restPct = Pawn.needs?.rest?.CurLevelPercentage ?? 0.5f;
                    float strainRisk = isSpotted ? 0f : ((restPct < 0.25f ? 0.16f : 0f) + (GetSteroidStrainSeverity() > 0.65f ? 0.12f : 0f));
                    if (HasLiftingBelt) strainRisk *= 0.45f;
                    if (strainRisk > 0f && Rand.Value < strainRisk && GymDefOf.GymExp_MuscleStrain != null)
                    {
                        Hediff injury = HediffMaker.MakeHediff(GymDefOf.GymExp_MuscleStrain, Pawn);
                        injury.Severity = 0.75f;
                        Pawn.health.AddHediff(injury);
                        Messages.Message("GymExp_InjuryMsg".Translate(Pawn.LabelShortCap), Pawn, MessageTypeDefOf.NegativeEvent);
                    }
                }
            }

            if (workoutType == GymWorkoutType.Cardio || workoutType == GymWorkoutType.Hybrid || workoutType == GymWorkoutType.Isolation)
            {
                float cardioGain = workoutType == GymWorkoutType.Cardio ? 0.40f : (workoutType == GymWorkoutType.Hybrid ? 0.30f : 0.16f);
                Hediff cardio = Pawn.health.hediffSet.GetFirstHediffOfDef(GymDefOf.GymExp_CardioEndurance);
                if (cardio == null)
                {
                    cardio = HediffMaker.MakeHediff(GymDefOf.GymExp_CardioEndurance, Pawn);
                    cardio.Severity = cardioGain;
                    Pawn.health.AddHediff(cardio);
                }
                else
                {
                    cardio.Severity = Mathf.Min(1f, cardio.Severity + cardioGain * 0.85f);
                }
            }

            Pawn.needs?.mood?.thoughts?.memories?.TryGainMemory(GymDefOf.GymExp_PostWorkoutGlow);
            if (IsGymRat && GymDefOf.GymExp_GymRatJoy != null)
            {
                Pawn.needs?.mood?.thoughts?.memories?.TryGainMemory(GymDefOf.GymExp_GymRatJoy);
            }

            RoomRoleWorker_Gym.TryGiveImpressiveGymThought(Pawn, room);
            TryRecordPR(animKind, isSpotted);
            TryUpdateDynamicBodyType();
        }

        public void RegisterRecoveryCompleted(GymAnimKind animKind)
        {
            if (Pawn?.health == null) return;

            // Rapidly clear Muscle Soreness & dramatically soothe Muscle Strain!
            Hediff doms = Pawn.health.hediffSet.GetFirstHediffOfDef(GymDefOf.GymExp_MuscleSoreness);
            if (doms != null) Pawn.health.RemoveHediff(doms);

            Hediff strain = Pawn.health.hediffSet.GetFirstHediffOfDef(GymDefOf.GymExp_MuscleStrain);
            if (strain != null)
            {
                if (animKind == GymAnimKind.CryoRecoveryPod)
                {
                    Pawn.health.RemoveHediff(strain);
                }
                else
                {
                    strain.Severity -= 0.55f;
                    if (strain.Severity <= 0.02f) Pawn.health.RemoveHediff(strain);
                }
            }

            HediffDef buffDef = animKind == GymAnimKind.CryoRecoveryPod
                ? GymDefOf.GymExp_CryoRegen
                : (animKind == GymAnimKind.IceBath ? GymDefOf.GymExp_IceBathRecovery : GymDefOf.GymExp_SaunaRelaxed);
            if (buffDef != null)
            {
                Hediff h = Pawn.health.hediffSet.GetFirstHediffOfDef(buffDef);
                if (h == null)
                {
                    h = HediffMaker.MakeHediff(buffDef, Pawn);
                    h.Severity = 1f;
                    Pawn.health.AddHediff(h);
                }
                else h.Severity = 1f;
            }

            if (Pawn.needs?.rest != null)
            {
                float restGain = animKind == GymAnimKind.CryoRecoveryPod ? 0.28f : 0.16f;
                Pawn.needs.rest.CurLevel = Mathf.Min(1f, Pawn.needs.rest.CurLevel + restGain);
            }

            if (GymDefOf.GymExp_RecoveryBliss != null)
            {
                Pawn.needs?.mood?.thoughts?.memories?.TryGainMemory(GymDefOf.GymExp_RecoveryBliss);
            }

            // Sauna sweats out excess water (authentic weight-cut/dry look); Ice Bath & Cryo restore hydration
            if (animKind == GymAnimKind.Sauna)
                ModifyWaterRetention(-0.024f);
            else if (animKind == GymAnimKind.CryoRecoveryPod)
                ModifyWaterRetention(0.022f);
            else if (animKind == GymAnimKind.IceBath)
                ModifyWaterRetention(0.014f);
        }

        public void ApplyFoodIngestion(Thing food, float nutritionGained)
        {
            EnsureInitialized();
            if (Pawn == null || food == null || nutritionGained <= 0f) return;

            float speed = GymExpansionMod.Settings?.changeSpeedMultiplier ?? 1.5f;
            float foodLevelAfter = Pawn.needs?.food?.CurLevelPercentage ?? 0.6f;

            string defName = food.def.defName;
            // Clean Bodybuilder Meal Prep (Chicken & Rice) & Tribal Bone Broth: lean muscle fuel with near-zero unwanted fat!
            if (defName == "GymExp_ChickenRiceMeal")
            {
                ModifyMuscle(nutritionGained * speed * 0.24f);
                return;
            }
            if (defName == "GymExp_TribalBoneBroth")
            {
                ModifyMuscle(nutritionGained * speed * 0.16f);
                if (waterRetentionOffset < 0.008f) ModifyWaterRetention(0.016f);
                return;
            }

            // Eating regular meals naturally rehydrates sweat loss back toward optimal balance
            if (waterRetentionOffset < 0f)
            {
                ModifyWaterRetention(Mathf.Min(-waterRetentionOffset, nutritionGained * 0.018f));
            }

            float calorieRichness = 1.0f;
            if (defName.Contains("Lavish")) calorieRichness = 1.55f;
            else if (defName.Contains("Fine")) calorieRichness = 1.20f;
            else if (defName.Contains("NutrientPaste")) calorieRichness = 0.72f;
            else if (defName.Contains("Pemmican") || defName.Contains("SurvivalPack")) calorieRichness = 1.15f;
            else if (food.def.ingestible?.joyKind == JoyKindDefOf.Gluttonous) calorieRichness = 1.75f;

            bool anabolicWindow = IsEnhanced || ticksSinceLastWorkout < 45000 ||
                                  Pawn.health?.hediffSet?.HasHediff(GymDefOf.GymExp_WorkoutPump) == true;

            float surplusBase = nutritionGained * calorieRichness * speed * 0.14f;

            if (anabolicWindow)
            {
                float proteinBonus = Pawn.health?.hediffSet?.HasHediff(GymDefOf.GymExp_ProteinBoost) == true ? 1.4f : 1.0f;
                float steroidBonus = Mathf.Min(1.8f, GetSteroidMuscleMultiplier());
                ModifyMuscle(surplusBase * 0.65f * proteinBonus * steroidBonus);
                if (foodLevelAfter > 0.90f && !HasSteroid(GymDefOf.GymExp_TrenboloneCycle))
                {
                    ModifyFat(surplusBase * (trainingGoal == TrainingGoal.LeanCut ? 0.15f : 0.35f));
                }
                else if (BodyFatPercent < HealthyLeanBodyFatPercent && trainingGoal != TrainingGoal.LeanCut && !HasSteroid(GymDefOf.GymExp_TrenboloneCycle))
                {
                    // Well-fed colonists naturally recover from ultra-low body fat toward healthy athletic levels
                    ModifyFat(surplusBase * 0.35f);
                }
            }
            else if (foodLevelAfter > 0.85f)
            {
                ModifyFat(surplusBase * (trainingGoal == TrainingGoal.LeanCut ? 0.45f : 0.75f));
            }
            else
            {
                float maintMult = BodyFatPercent < HealthyLeanBodyFatPercent && trainingGoal != TrainingGoal.LeanCut ? 0.45f : 0.22f;
                ModifyFat(surplusBase * maintMult);
            }
        }

        public void ApplySupplementEffect(string supplementKind)
        {
            EnsureInitialized();
            float speed = GymExpansionMod.Settings?.changeSpeedMultiplier ?? 1.0f;

            // Balanced: supplements & steroids fuel training gains instead of injecting massive free muscle on swallow!
            switch (supplementKind)
            {
                case "Protein": ModifyMuscle(0.06f * speed); ModifyWaterRetention(0.006f); break;
                case "MassGainer": ModifyMuscle(0.06f * speed); ModifyFat(0.28f * speed); ModifyWaterRetention(0.014f); break;
                case "PreWorkout": ModifyFat(-0.04f * speed); ModifyWaterRetention(-0.005f); break;
                case "Testosterone":
                    ModifyWaterRetention(0.012f);
                    AddSteroidStrain(0.16f);
                    Pawn.needs?.mood?.thoughts?.memories?.TryGainMemory(GymDefOf.GymExp_AnabolicConfidence);
                    break;
                case "Dianabol":
                    ModifyFat(0.08f * speed);
                    ModifyWaterRetention(0.024f);
                    AddSteroidStrain(0.24f);
                    break;
                case "Trenbolone":
                    ModifyFat(-0.14f * speed);
                    ModifyWaterRetention(-0.012f);
                    AddSteroidStrain(0.38f);
                    Pawn.needs?.mood?.thoughts?.memories?.TryGainMemory(GymDefOf.GymExp_TrenRage);
                    break;
                case "Anavar":
                    ModifyFat(-0.10f * speed);
                    ModifyWaterRetention(-0.008f);
                    AddSteroidStrain(0.10f);
                    Pawn.needs?.mood?.thoughts?.memories?.TryGainMemory(GymDefOf.GymExp_AnabolicConfidence);
                    break;
                case "Deca":
                    ModifyFat(0.05f * speed);
                    ModifyWaterRetention(0.018f);
                    AddSteroidStrain(0.18f);
                    break;
                case "Winstrol":
                    ModifyFat(-0.12f * speed);
                    ModifyWaterRetention(-0.018f);
                    AddSteroidStrain(0.14f);
                    break;
                case "PCT":
                    ClearSteroidStrain(0.50f);
                    break;
            }

            TryUpdateDynamicBodyType();
        }

        private void AddSteroidStrain(float amount)
        {
            if (Pawn?.health == null || GymDefOf.GymExp_SteroidStrain == null) return;
            int activeCount = GetActiveSteroids().Count;
            float stackMult = activeCount > 1 ? 1f + (activeCount - 1) * 0.35f : 1f;
            float total = amount * stackMult;

            Hediff strain = Pawn.health.hediffSet.GetFirstHediffOfDef(GymDefOf.GymExp_SteroidStrain);
            if (strain == null)
            {
                strain = HediffMaker.MakeHediff(GymDefOf.GymExp_SteroidStrain, Pawn);
                strain.Severity = Mathf.Clamp(total, 0.01f, 1.0f);
                Pawn.health.AddHediff(strain);
            }
            else strain.Severity = Mathf.Min(1.0f, strain.Severity + total);
        }

        private void ClearSteroidStrain(float amount)
        {
            if (Pawn?.health == null || GymDefOf.GymExp_SteroidStrain == null) return;
            Hediff strain = Pawn.health.hediffSet.GetFirstHediffOfDef(GymDefOf.GymExp_SteroidStrain);
            if (strain != null)
            {
                strain.Severity -= amount;
                if (strain.Severity <= 0.01f) Pawn.health.RemoveHediff(strain);
            }
        }

        public override void CompTickRare()
        {
            base.CompTickRare();
            Pawn pawn = Pawn;
            if (pawn == null || !pawn.Spawned || pawn.Dead) return;
            EnsureInitialized();

            ticksSinceLastWorkout += RareTickInterval;

            float speed = GymExpansionMod.Settings?.changeSpeedMultiplier ?? 1.0f;
            float dayFraction = (RareTickInterval / TicksPerDay) * speed;

            int activeSteroids = GetActiveSteroids().Count;
            if (activeSteroids > 0)
            {
                float foodPctS = pawn.needs?.food?.CurLevelPercentage ?? 0.5f;
                // Modest passive anabolic support only if recently trained (within 2 days); stacking increases strain
                if (foodPctS > 0.25f && ticksSinceLastWorkout < 120000)
                    ModifyMuscle(0.16f * GetSteroidMuscleBonus() * dayFraction);
                if (GetSteroidFatBurnBonus() > 0.05f)
                    ModifyFat(-0.26f * GetSteroidFatBurnBonus() * dayFraction);
                if (activeSteroids >= 2)
                    AddSteroidStrain(0.09f * (activeSteroids - 1) * dayFraction);
            }

            float foodPct = pawn.needs?.food?.CurLevelPercentage ?? 0.5f;
            float healthyLeanPct = HealthyLeanBodyFatPercent;
            if (foodPct < 0.12f)
            {
                ModifyFat(-1.40f * dayFraction);
                float muscleLoss = BodyFatPercent < 10f ? -0.75f : -0.20f;
                if (activeSteroids > 0) muscleLoss *= 0.35f;
                ModifyMuscle(muscleLoss * dayFraction, respectCap: false);
            }
            else if (foodPct < 0.24f && BodyFatPercent > healthyLeanPct)
            {
                // Normal pre-meal hunger only trims excess fat above healthy athletic baseline
                ModifyFat(-0.22f * dayFraction);
            }
            else if (foodPct > 0.90f && pawn.CurJobDef != null &&
                (pawn.CurJobDef == JobDefOf.LayDown || pawn.CurJobDef.defName == "SocialRelax" || pawn.CurJobDef.defName == "WatchTelevision"))
            {
                ModifyFat(0.22f * dayFraction);
            }

            if ((GymExpansionMod.Settings?.enableHeavyLaborGains ?? true) && pawn.CurJobDef != null)
            {
                JobDef job = pawn.CurJobDef;
                string jdn = job.defName;
                if (job == JobDefOf.Mine || job == JobDefOf.CutPlant || jdn == "FinishFrame" ||
                    job == JobDefOf.SmoothFloor || job == JobDefOf.SmoothWall)
                {
                    if (BodyFatPercent > healthyLeanPct)
                        ModifyFat(-0.22f * dayFraction);
                    if (MuscleRatio < 1.18f && foodPct > 0.30f) ModifyMuscle(0.18f * dayFraction);
                    ticksSinceLastWorkout = Math.Max(0, ticksSinceLastWorkout - RareTickInterval / 2);
                }
                else if (job == JobDefOf.HaulToCell || job == JobDefOf.HaulToContainer)
                {
                    if (BodyFatPercent > healthyLeanPct + 1.5f)
                        ModifyFat(-0.10f * dayFraction);
                }
            }

            if (activeSteroids == 0 && MuscleRatio > CurrentNaturalCap)
            {
                ModifyMuscle(-0.35f * dayFraction, respectCap: false);
            }
            else if (ticksSinceLastWorkout > 180000 && MuscleRatio > 1.10f && activeSteroids == 0)
            {
                ModifyMuscle(-0.18f * dayFraction, respectCap: false);
            }

            // Gym Rat misses the gym after 3 days without training
            if (IsGymRat && ticksSinceLastWorkout > 180000 && pawn.IsHashIntervalTick(15000) && GymDefOf.GymExp_MissedGym != null)
            {
                pawn.needs?.mood?.thoughts?.memories?.TryGainMemory(GymDefOf.GymExp_MissedGym);
            }

            // Natural water-balance homeostasis (drifts smoothly toward steroid/climate equilibrium)
            float targetWaterOffset = 0f;
            if (HasSteroid(GymDefOf.GymExp_DianabolCycle)) targetWaterOffset += 0.022f;
            if (HasSteroid(GymDefOf.GymExp_DecaCycle))     targetWaterOffset += 0.015f;
            if (HasSteroid(GymDefOf.GymExp_TestosteroneCycle)) targetWaterOffset += 0.008f;
            if (HasSteroid(GymDefOf.GymExp_WinstrolCycle)) targetWaterOffset -= 0.018f;
            if (HasSteroid(GymDefOf.GymExp_TrenboloneCycle)) targetWaterOffset -= 0.012f;
            if (HasSteroid(GymDefOf.GymExp_AnavarCycle))   targetWaterOffset -= 0.008f;
            if (pawn.AmbientTemperature > 34f) targetWaterOffset -= 0.014f;
            targetWaterOffset = Mathf.Clamp(targetWaterOffset, -0.045f, 0.040f);
            waterRetentionOffset = Mathf.MoveTowards(waterRetentionOffset, targetWaterOffset, 0.028f * dayFraction);

            float age = pawn.ageTracker?.AgeBiologicalYearsFloat ?? 25f;
            if (age < 18f) ClampMasses();

            if (pawn.IsHashIntervalTick(2000)) TryUpdateDynamicBodyType();
        }

        public void TryUpdateDynamicBodyType()
        {
            if (!(GymExpansionMod.Settings?.enableDynamicBodyType ?? true)) return;
            Pawn pawn = Pawn;
            if (pawn?.story == null || pawn.Dead) return;

            float age = pawn.ageTracker?.AgeBiologicalYearsFloat ?? 25f;
            if (age < 13f || pawn.story.bodyType == BodyTypeDefOf.Baby || pawn.story.bodyType == BodyTypeDefOf.Child) return;

            BodyTypeDef current = pawn.story.bodyType;
            BodyTypeDef desired = current;

            float bmi = BMI;
            float bf = BodyFatPercent;
            float mr = MuscleRatio;
            float fatThreshold = IsFemale ? 33f : 27f;

            if (mr >= 1.35f && bf < fatThreshold + 6f) desired = BodyTypeDefOf.Hulk;
            else if (bf >= fatThreshold + 2f || (bmi >= 31.0f && mr < 1.25f)) desired = BodyTypeDefOf.Fat;
            else if (bmi < 18.6f && mr < 0.96f) desired = BodyTypeDefOf.Thin;
            else if (mr < 1.28f && bf < fatThreshold - 2f && bmi >= 19.2f) desired = IsFemale ? BodyTypeDefOf.Female : BodyTypeDefOf.Male;

            if (desired != null && desired != current)
            {
                pawn.story.bodyType = desired;
                pawn.Drawer?.renderer?.SetAllGraphicsDirty();
            }
        }

        public float GetHeightVisualScale()
        {
            if (!(GymExpansionMod.Settings?.enableVisualHeightScale ?? true)) return 1f;
            EnsureInitialized();
            float adultRatio = geneticAdultHeightCm / AverageAdultHeightCm;
            float strength = GymExpansionMod.Settings?.heightScaleStrength ?? 1.0f;
            return Mathf.Clamp(1f + (adultRatio - 1f) * 0.72f * strength, 0.84f, 1.20f);
        }

        public float GetWidthVisualScale()
        {
            if (!(GymExpansionMod.Settings?.enableVisualHeightScale ?? true)) return 1f;
            EnsureInitialized();
            float strength = GymExpansionMod.Settings?.heightScaleStrength ?? 1.0f;
            float bmiDelta = (BMI - 22.5f) * 0.0068f * strength;
            float muscleBroadness = IsLeanBuild ? -0.03f * strength
                : (Category == PhysiqueCategory.EnhancedTitan ? 0.08f * strength
                : (Category == PhysiqueCategory.Powerhouse ? 0.045f * strength : 0f));
            float heightWidthDelta = (geneticAdultHeightCm / AverageAdultHeightCm - 1f) * 0.25f * strength;
            return Mathf.Clamp(1f + bmiDelta + heightWidthDelta + muscleBroadness, 0.90f, 1.18f);
        }

        // === BALANCED RIMWORLD STAT MODIFIERS (Rewarding & distinct without breaking vanilla combat!) ===

        public float CarryingCapacityFactor
        {
            get
            {
                EnsureInitialized();
                float muscleFactor = 1f + (MuscleRatio - 1f) * 0.42f;
                float heightFactor = 1f + (HeightRatio - 1f) * 0.16f;
                return Mathf.Clamp(muscleFactor * heightFactor, 0.80f, 1.45f);
            }
        }

        public float MeleeDamageFactor
        {
            get
            {
                EnsureInitialized();
                float muscleFactor = 1f + (MuscleRatio - 1f) * 0.32f;
                float massBonus = Mathf.Clamp((HumanTotalWeightKg - 70f) * 0.0012f, -0.04f, 0.07f);
                return Mathf.Clamp(muscleFactor + massBonus, 0.85f, 1.35f);
            }
        }

        public float MoveSpeedFactor
        {
            get
            {
                EnsureInitialized();
                float factor = 1f;
                PhysiqueCategory cat = Category;
                if (cat == PhysiqueCategory.ShreddedAthlete) factor += 0.09f;
                else if (cat == PhysiqueCategory.Lean) factor += 0.06f;
                else if (cat == PhysiqueCategory.Athletic) factor += 0.04f;
                else if (cat == PhysiqueCategory.Powerhouse) factor -= 0.03f;
                else if (cat == PhysiqueCategory.EnhancedTitan) factor -= 0.06f;
                else if (cat == PhysiqueCategory.Powerlifter) factor -= 0.05f;

                float fatPenaltyStart = IsFemale ? 31f : 25f;
                if (BodyFatPercent > fatPenaltyStart) factor -= (BodyFatPercent - fatPenaltyStart) * 0.008f;
                if (BMI < 17.5f) factor -= (17.5f - BMI) * 0.020f;
                return Mathf.Clamp(factor, 0.84f, 1.12f);
            }
        }

        public float MeleeDodgeOffset
        {
            get
            {
                EnsureInitialized();
                float offset = (1f - HeightRatio) * 5f;
                PhysiqueCategory cat = Category;
                if (cat == PhysiqueCategory.ShreddedAthlete) offset += 4.0f;
                else if (cat == PhysiqueCategory.Lean) offset += 2.5f;
                else if (cat == PhysiqueCategory.Athletic) offset += 1.5f;
                else if (cat == PhysiqueCategory.Powerhouse) offset -= 1.5f;
                else if (cat == PhysiqueCategory.EnhancedTitan) offset -= 3.0f;
                else if (cat == PhysiqueCategory.Powerlifter) offset -= 2.5f;

                float fatThreshold = IsFemale ? 30f : 24f;
                if (BodyFatPercent > fatThreshold) offset -= (BodyFatPercent - fatThreshold) * 0.16f;
                return Mathf.Clamp(offset, -4.5f, 5.0f);
            }
        }

        public float WorkSpeedFactor
        {
            get
            {
                EnsureInitialized();
                switch (Category)
                {
                    case PhysiqueCategory.ShreddedAthlete: return 1.06f;
                    case PhysiqueCategory.Athletic: return 1.04f;
                    case PhysiqueCategory.Lean: return 1.03f;
                    case PhysiqueCategory.Muscular: return 1.03f;
                    case PhysiqueCategory.Powerhouse: return 1.01f;
                    case PhysiqueCategory.EnhancedTitan: return 1.00f;
                    case PhysiqueCategory.Obese:
                    case PhysiqueCategory.Underweight: return 0.95f;
                    default: return 1.0f;
                }
            }
        }

        public float ColdInsulationOffset
        {
            get
            {
                EnsureInitialized();
                float baselineBf = IsFemale ? 22f : 16f;
                return Mathf.Clamp((BodyFatPercent - baselineBf) * 0.28f, -3.0f, 6.5f);
            }
        }

        public float HungerRateFactor
        {
            get
            {
                if (!(GymExpansionMod.Settings?.enableHungerScaling ?? true)) return 1f;
                EnsureInitialized();
                float weightFactor = HumanTotalWeightKg / 70f;
                float muscleMetabolism = 1f + (MuscleRatio - 1f) * 0.14f;
                float steroidMetabolism = IsEnhanced ? 1.10f : 1.0f;
                float metaTrait = MetabolismDegree == -1 ? 1.08f : (MetabolismDegree == 1 ? 0.93f : 1.0f);
                return Mathf.Clamp(Mathf.Lerp(1f, weightFactor * muscleMetabolism * steroidMetabolism * metaTrait, 0.45f), 0.84f, 1.38f);
            }
        }

        public override string CompInspectStringExtra()
        {
            if (!(GymExpansionMod.Settings?.showInspectSummary ?? true)) return null;
            if (Pawn == null || !Pawn.RaceProps.Humanlike) return null;
            EnsureInitialized();
            string enhancedTag = IsEnhanced ? " [" + "GymExp_EnhancedShort".Translate() + "]" : "";
            return "GymExp_InspectLine".Translate(
                CurrentHeightCm.ToString("F0"),
                TotalWeightKg.ToString("F1"),
                BMI.ToString("F1"),
                CategoryLabel) + enhancedTag;
        }
    }
}
