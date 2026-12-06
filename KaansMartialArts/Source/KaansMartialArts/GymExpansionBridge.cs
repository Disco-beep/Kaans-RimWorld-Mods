using System;
using System.Reflection;
using HarmonyLib;
using RimWorld;
using UnityEngine;
using Verse;

namespace KaansMartialArts
{
    public enum WeightClass
    {
        Featherweight,     // < 66 kg
        Lightweight,       // 66 - 77 kg
        Middleweight,      // 77 - 90 kg
        Heavyweight,       // 90 - 105 kg
        SuperHeavyweight   // 105+ kg
    }

    public struct GymPhysiqueSnapshot
    {
        public bool FromGymExpansion;
        public float HeightCm;
        public float WeightKg;
        public float MuscleRatio;
        public float MusclePercent;
        public float PowerliftingTotalKg;
        public float PunchForceKgf;
        public string CategoryLabel;
        public bool IsLeanBuild;
        public bool IsEnhanced;
        public WeightClass WeightClass;

        public string WeightClassLabel
        {
            get
            {
                switch (WeightClass)
                {
                    case WeightClass.Featherweight:    return "Featherweight";
                    case WeightClass.Lightweight:      return "Lightweight";
                    case WeightClass.Middleweight:     return "Middleweight";
                    case WeightClass.Heavyweight:      return "Heavyweight";
                    case WeightClass.SuperHeavyweight: return "Super Heavyweight";
                    default:                           return "Middleweight";
                }
            }
        }
    }

    /// <summary>
    /// Zero-dependency reflection bridge to Kaan's Gym Expansion (kaan.gymexpansion).
    /// When Gym Expansion is installed, reads live Weight, MuscleRatio, Lean/Power build,
    /// Steroid Enhanced status, and Punch Force PR directly from CompPhysique.
    /// When standalone, derives sensible Weight Classes from vanilla BodySize &amp; BodyType!
    /// </summary>
    [StaticConstructorOnStartup]
    public static class GymExpansionBridge
    {
        public static bool IsGymExpansionActive { get; private set; }

        private static Type compPhysiqueType;
        private static PropertyInfo propCurrentHeightCm;
        private static PropertyInfo propTotalWeightKg;
        private static PropertyInfo propMuscleRatio;
        private static PropertyInfo propMusclePercent;
        private static PropertyInfo propPowerliftingTotalKg;
        private static PropertyInfo propCategoryLabel;
        private static PropertyInfo propIsLeanBuild;
        private static PropertyInfo propIsEnhanced;
        private static MethodInfo methodGetMachinePR;
        private static object punchBagEnumVal;

        static GymExpansionBridge()
        {
            try
            {
                compPhysiqueType = AccessTools.TypeByName("GymExpansion.CompPhysique");
                if (compPhysiqueType != null)
                {
                    propCurrentHeightCm     = AccessTools.Property(compPhysiqueType, "CurrentHeightCm");
                    propTotalWeightKg       = AccessTools.Property(compPhysiqueType, "TotalWeightKg");
                    propMuscleRatio         = AccessTools.Property(compPhysiqueType, "MuscleRatio");
                    propMusclePercent       = AccessTools.Property(compPhysiqueType, "MusclePercent");
                    propPowerliftingTotalKg = AccessTools.Property(compPhysiqueType, "PowerliftingTotalKg");
                    propCategoryLabel       = AccessTools.Property(compPhysiqueType, "CategoryLabel");
                    propIsLeanBuild         = AccessTools.Property(compPhysiqueType, "IsLeanBuild");
                    propIsEnhanced          = AccessTools.Property(compPhysiqueType, "IsEnhanced");
                    Type animEnumType       = AccessTools.TypeByName("GymExpansion.GymAnimKind");
                    if (animEnumType != null)
                    {
                        methodGetMachinePR = AccessTools.Method(compPhysiqueType, "GetMachinePR", new[] { animEnumType });
                        try { punchBagEnumVal = Enum.Parse(animEnumType, "PunchingBag"); } catch { }
                    }

                    IsGymExpansionActive = propTotalWeightKg != null && propMuscleRatio != null;
                    if (IsGymExpansionActive)
                    {
                        Log.Message("[Kaan's Martial Arts] Detected Kaan's Gym Expansion — Weight Classes, Heavyweight Armor Penetration, Lean Strike Speed, Punch Force synergy & Unified Gym/Dojo Hub ENABLED!");
                    }
                }
            }
            catch (Exception ex)
            {
                IsGymExpansionActive = false;
                Log.Warning($"[Kaan's Martial Arts] Gym Expansion bridge skipped: {ex.Message}");
            }
        }

        public static GymPhysiqueSnapshot GetSnapshot(Pawn pawn)
        {
            var snap = new GymPhysiqueSnapshot
            {
                FromGymExpansion = false,
                HeightCm = 172f,
                WeightKg = 74f,
                MuscleRatio = 1.0f,
                MusclePercent = 38f,
                PowerliftingTotalKg = 0f,
                PunchForceKgf = 220f,
                CategoryLabel = "Average",
                IsLeanBuild = false,
                IsEnhanced = false,
                WeightClass = WeightClass.Lightweight
            };

            if (pawn == null) return snap;

            if (IsGymExpansionActive && compPhysiqueType != null)
            {
                try
                {
                    var comps = pawn.AllComps;
                    for (int i = 0; i < comps.Count; i++)
                    {
                        ThingComp c = comps[i];
                        if (c != null && compPhysiqueType.IsInstanceOfType(c))
                        {
                            snap.FromGymExpansion = true;
                            if (propCurrentHeightCm != null) snap.HeightCm = (float)propCurrentHeightCm.GetValue(c, null);
                            snap.WeightKg    = (float)propTotalWeightKg.GetValue(c, null);
                            snap.MuscleRatio = (float)propMuscleRatio.GetValue(c, null);
                            if (propMusclePercent != null) snap.MusclePercent = (float)propMusclePercent.GetValue(c, null);
                            if (propPowerliftingTotalKg != null) snap.PowerliftingTotalKg = (float)propPowerliftingTotalKg.GetValue(c, null);
                            if (propCategoryLabel != null) snap.CategoryLabel = (propCategoryLabel.GetValue(c, null) as string) ?? "Average";
                            snap.IsLeanBuild = propIsLeanBuild != null && (bool)propIsLeanBuild.GetValue(c, null);
                            snap.IsEnhanced  = propIsEnhanced != null && (bool)propIsEnhanced.GetValue(c, null);
                            if (methodGetMachinePR != null && punchBagEnumVal != null)
                            {
                                float pr = (float)methodGetMachinePR.Invoke(c, new[] { punchBagEnumVal });
                                if (pr > 1f) snap.PunchForceKgf = pr;
                            }
                            snap.WeightClass = ClassifyWeight(snap.WeightKg);
                            return snap;
                        }
                    }
                }
                catch { }
            }

            // Standalone RimWorld fallback using BodyType + BodySize
            float estWeight = 74f * Mathf.Clamp(pawn.BodySize, 0.55f, 1.85f);
            BodyTypeDef bt = pawn.story?.bodyType;
            if (bt == BodyTypeDefOf.Hulk) { estWeight *= 1.32f; snap.MuscleRatio = 1.30f; }
            else if (bt == BodyTypeDefOf.Fat) { estWeight *= 1.24f; snap.MuscleRatio = 0.96f; }
            else if (bt == BodyTypeDefOf.Thin) { estWeight *= 0.82f; snap.IsLeanBuild = true; }
            else if (bt == BodyTypeDefOf.Female) { estWeight *= 0.88f; }

            if (HasTraitByName(pawn, "Brawler") || HasTraitByName(pawn, "Tough"))
            {
                snap.MuscleRatio += 0.12f;
                estWeight += 6f;
            }

            snap.WeightKg = estWeight;
            snap.WeightClass = ClassifyWeight(estWeight);
            return snap;
        }

        public static bool HasTraitByName(Pawn pawn, string traitDefName)
        {
            var traits = pawn?.story?.traits?.allTraits;
            if (traits == null) return false;
            for (int i = 0; i < traits.Count; i++)
            {
                if (traits[i]?.def?.defName == traitDefName) return true;
            }
            return false;
        }

        public static WeightClass ClassifyWeight(float kg)
        {
            if (kg < 66f) return WeightClass.Featherweight;
            if (kg < 77f) return WeightClass.Lightweight;
            if (kg < 90f) return WeightClass.Middleweight;
            if (kg < 105f) return WeightClass.Heavyweight;
            return WeightClass.SuperHeavyweight;
        }
    }
}
