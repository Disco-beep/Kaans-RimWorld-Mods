using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using HarmonyLib;
using RimWorld;
using UnityEngine;
using Verse;

namespace GymExpansion
{
    /// <summary>
    /// Zero-dependency reflection integration for RimTalk (RimTalkPromptAPI).
    /// - Automatically injects a concise Physique section into RimTalk pawn dialogue context
    ///   so speakers and listeners are aware of each other's height, weight, build, muscle,
    ///   body fat, active steroid cycles, and lifting PRs out of the box.
    /// - Registers 10 custom Scriban prompt variables ({{pawn.height}}, {{pawn.weight}},
    ///   {{pawn.muscle}}, {{pawn.bodyfat}}, {{pawn.bmi}}, {{pawn.physique}}, {{pawn.gym_prs}}, etc.)
    ///   for advanced RimTalk prompt presets.
    /// </summary>
    public static class RimTalkCompat
    {
        private const string ModId = "kaan.gymexpansion";
        private static bool registered;

        public static void TryRegister()
        {
            if (registered) return;

            try
            {
                Type apiType = AccessTools.TypeByName("RimTalk.API.RimTalkPromptAPI");
                if (apiType == null) return; // RimTalk not installed — stay silent.

                int varsRegistered = RegisterCustomVariables(apiType);
                bool sectionInjected = TryInjectPhysiqueSection(apiType);

                if (varsRegistered > 0 || sectionInjected)
                {
                    registered = true;
                    Log.Message($"[Gym Expansion] RimTalk detected — registered {varsRegistered} Scriban pawn variables ({{{{pawn.height}}}}, {{{{pawn.weight}}}}, {{{{pawn.physique}}}}, {{{{pawn.muscle}}}}, {{{{pawn.bodyfat}}}}, {{{{pawn.gym_prs}}}}, etc.) and automatic pawn physique dialogue awareness: {(sectionInjected ? "ACTIVE" : "Variables Only")}.");
                }
            }
            catch (Exception ex)
            {
                Log.Warning($"[Gym Expansion] Optional RimTalk integration skipped: {ex.Message}");
            }
        }

        private static int RegisterCustomVariables(Type apiType)
        {
            MethodInfo regMethod = AccessTools.Method(
                apiType,
                "RegisterPawnVariable",
                new[] { typeof(string), typeof(string), typeof(Func<Pawn, string>), typeof(string), typeof(int) });

            if (regMethod == null) return 0;

            int count = 0;
            count += TryRegisterVar(regMethod, "height", FormatHeightFull, "Pawn height in cm and feet/inches (Gym Expansion)", 60);
            count += TryRegisterVar(regMethod, "height_cm", p => WithPhysique(p, ph => ph.CurrentHeightCm.ToString("F0")), "Pawn height in cm (Gym Expansion)", 61);
            count += TryRegisterVar(regMethod, "weight", FormatWeightFull, "Pawn weight in kg and lb (Gym Expansion)", 62);
            count += TryRegisterVar(regMethod, "weight_kg", p => WithPhysique(p, ph => ph.TotalWeightKg.ToString("F1")), "Pawn weight in kg (Gym Expansion)", 63);
            count += TryRegisterVar(regMethod, "bmi", p => WithPhysique(p, ph => ph.BMI.ToString("F1")), "Pawn Body Mass Index (Gym Expansion)", 64);
            count += TryRegisterVar(regMethod, "muscle", p => WithPhysique(p, ph => $"{ph.MuscleMassKg:F1} kg ({ph.MusclePercent:F0}%)"), "Pawn muscle mass and percentage (Gym Expansion)", 65);
            count += TryRegisterVar(regMethod, "bodyfat", p => WithPhysique(p, ph => $"{ph.FatMassKg:F1} kg ({ph.BodyFatPercent:F0}%)"), "Pawn body fat mass and percentage (Gym Expansion)", 66);
            count += TryRegisterVar(regMethod, "bodywater", p => WithPhysique(p, ph => $"{ph.BodyWaterKg:F1} kg ({ph.BodyWaterPercent:F0}% - {ph.HydrationStatusLabel})"), "Pawn total body water and hydration status (Gym Expansion)", 67);
            count += TryRegisterVar(regMethod, "physique", FormatPhysiqueStatus, "Pawn physique archetype and natural/enhanced status (Gym Expansion)", 68);
            count += TryRegisterVar(regMethod, "gym_prs", FormatGymPRs, "Pawn Bench, Squat, and Deadlift personal records (Gym Expansion)", 69);
            count += TryRegisterVar(regMethod, "physique_summary", BuildFullSummaryForVariable, "Compact full physique summary for AI dialogue (Gym Expansion)", 70);
            return count;
        }

        private static int TryRegisterVar(MethodInfo regMethod, string name, Func<Pawn, string> provider, string desc, int priority)
        {
            try
            {
                regMethod.Invoke(null, new object[] { ModId, name, provider, desc, priority });
                return 1;
            }
            catch
            {
                return 0;
            }
        }

        private static bool TryInjectPhysiqueSection(Type apiType)
        {
            Type catPawnType = AccessTools.TypeByName("RimTalk.API.ContextCategories+Pawn");
            Type catStructType = AccessTools.TypeByName("RimTalk.API.ContextCategory");
            Type injectPosType = AccessTools.TypeByName("RimTalk.API.ContextHookRegistry+InjectPosition");
            if (catPawnType == null || catStructType == null || injectPosType == null) return false;

            FieldInfo anchorField = AccessTools.Field(catPawnType, "Health") ?? AccessTools.Field(catPawnType, "Race");
            if (anchorField == null) return false;

            object anchorVal = anchorField.GetValue(null);
            object beforeVal = Enum.Parse(injectPosType, "Before");

            MethodInfo injectMethod = AccessTools.Method(
                apiType,
                "InjectPawnSection",
                new[] { typeof(string), typeof(string), catStructType, injectPosType, typeof(Func<Pawn, string>), typeof(int) });

            if (injectMethod == null) return false;

            Func<Pawn, string> provider = BuildAutoInjectedSection;
            injectMethod.Invoke(null, new object[] { ModId, "physique", anchorVal, beforeVal, provider, 55 });
            return true;
        }

        private static string BuildAutoInjectedSection(Pawn pawn)
        {
            if (!(GymExpansionMod.Settings?.enableRimTalkIntegration ?? true)) return null;
            string summary = BuildFullSummary(pawn);
            if (string.IsNullOrEmpty(summary)) return null;
            return $"Physique: {summary}";
        }

        private static string BuildFullSummaryForVariable(Pawn pawn)
        {
            return BuildFullSummary(pawn) ?? string.Empty;
        }

        private static string BuildFullSummary(Pawn pawn)
        {
            if (pawn == null || !pawn.RaceProps.Humanlike) return null;
            CompPhysique phys = pawn.GetComp<CompPhysique>();
            if (phys == null) return null;
            phys.EnsureInitialized();

            string status = phys.IsEnhanced ? "Enhanced" : "Natural";
            string text = $"{FormatHeightFull(pawn)}, {phys.TotalWeightKg:F1} kg (BMI {phys.BMI:F1}) - {phys.CategoryLabel} ({status}); Muscle {phys.MuscleMassKg:F1} kg ({phys.MusclePercent:F0}%), Body Fat {phys.BodyFatPercent:F0}%, Body Water {phys.BodyWaterPercent:F0}% ({phys.HydrationStatusLabel})";

            List<Hediff> steroids = phys.GetActiveSteroids();
            if (steroids.Count > 0)
            {
                text += $"; On Cycle: {string.Join(", ", steroids.Select(h => h.LabelCap))}";
            }

            if (phys.BestBenchKg > 0.5f || phys.BestSquatKg > 0.5f || phys.BestDeadliftKg > 0.5f)
            {
                var prs = new List<string>(3);
                if (phys.BestBenchKg > 0.5f) prs.Add($"Bench {phys.BestBenchKg:F0}kg");
                if (phys.BestSquatKg > 0.5f) prs.Add($"Squat {phys.BestSquatKg:F0}kg");
                if (phys.BestDeadliftKg > 0.5f) prs.Add($"Deadlift {phys.BestDeadliftKg:F0}kg");
                text += $"; PRs: {string.Join("/", prs)}";
            }

            return text;
        }

        private static string FormatHeightFull(Pawn pawn)
        {
            return WithPhysique(pawn, phys =>
            {
                float cm = phys.CurrentHeightCm;
                float totalIn = cm / 2.54f;
                int ft = Mathf.FloorToInt(totalIn / 12f);
                int inch = Mathf.RoundToInt(totalIn - ft * 12f);
                if (inch == 12) { ft++; inch = 0; }
                return $"{cm:F0} cm ({ft}'{inch}\")";
            });
        }

        private static string FormatWeightFull(Pawn pawn)
        {
            return WithPhysique(pawn, phys =>
            {
                float kg = phys.TotalWeightKg;
                float lb = kg * 2.20462f;
                return $"{kg:F1} kg ({lb:F0} lb)";
            });
        }

        private static string FormatPhysiqueStatus(Pawn pawn)
        {
            return WithPhysique(pawn, phys =>
            {
                List<Hediff> steroids = phys.GetActiveSteroids();
                if (steroids.Count > 0)
                    return $"{phys.CategoryLabel} (Enhanced: {string.Join(", ", steroids.Select(h => h.LabelCap))})";
                return $"{phys.CategoryLabel} (Natural)";
            });
        }

        private static string FormatGymPRs(Pawn pawn)
        {
            return WithPhysique(pawn, phys =>
            {
                var prs = new List<string>(3);
                if (phys.BestBenchKg > 0.5f) prs.Add($"Bench {phys.BestBenchKg:F0} kg");
                if (phys.BestSquatKg > 0.5f) prs.Add($"Squat {phys.BestSquatKg:F0} kg");
                if (phys.BestDeadliftKg > 0.5f) prs.Add($"Deadlift {phys.BestDeadliftKg:F0} kg");
                return prs.Count > 0 ? string.Join(", ", prs) : "No lifting PRs yet";
            });
        }

        private static string WithPhysique(Pawn pawn, Func<CompPhysique, string> fn)
        {
            if (pawn == null || !pawn.RaceProps.Humanlike) return string.Empty;
            CompPhysique phys = pawn.GetComp<CompPhysique>();
            if (phys == null) return string.Empty;
            phys.EnsureInitialized();
            return fn(phys) ?? string.Empty;
        }
    }
}
