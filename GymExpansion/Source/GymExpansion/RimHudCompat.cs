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
    public static class RimHudCompat
    {
        private static PropertyInfo activePawnProp;

        public static void TryPatchRimHud(Harmony harmony)
        {
            try
            {
                Type activeType = AccessTools.TypeByName("RimHUD.Interface.Hud.Models.Active");
                if (activeType == null) return;

                activePawnProp = AccessTools.Property(activeType, "Pawn");
                if (activePawnProp == null) return;

                // 1. Append compact Height / Weight / Physique directly to RimHUD's subtitle line
                Type genderRaceType = AccessTools.TypeByName("RimHUD.Interface.Hud.Models.Values.GenderRaceAndAgeValue");
                MethodInfo getValMethod = genderRaceType != null ? AccessTools.Method(genderRaceType, "GetValue") : null;
                if (getValMethod != null)
                {
                    harmony.Patch(getValMethod, postfix: new HarmonyMethod(typeof(RimHudCompat), nameof(Postfix_GenderRaceAndAgeValue)));
                }

                // 2. Append full Physique, PRs & Active Cycle summary to RimHUD's Bio hover tooltip
                Type bioTooltipType = AccessTools.TypeByName("RimHUD.Interface.Hud.Tooltips.BioTooltip");
                MethodInfo bioGetMethod = bioTooltipType != null ? AccessTools.Method(bioTooltipType, "Get") : null;
                if (bioGetMethod != null)
                {
                    harmony.Patch(bioGetMethod, postfix: new HarmonyMethod(typeof(RimHudCompat), nameof(Postfix_BioTooltip)));
                }

                Log.Message("[Gym Expansion] RimHUD detected — enabled automatic HUD physique display, Bio tooltip integration, and 4 custom RimHUD widgets.");
            }
            catch (Exception ex)
            {
                Log.Warning($"[Gym Expansion] RimHUD optional integration skipped: {ex.Message}");
            }
        }

        private static Pawn GetActiveRimHudPawn()
        {
            if (activePawnProp == null) return null;
            try
            {
                return activePawnProp.GetValue(null, null) as Pawn;
            }
            catch
            {
                return null;
            }
        }

        private static void Postfix_GenderRaceAndAgeValue(ref string __result)
        {
            if (!(GymExpansionMod.Settings?.showInspectSummary ?? true)) return;
            if (string.IsNullOrEmpty(__result)) return;

            Pawn pawn = GetActiveRimHudPawn();
            if (pawn == null || !pawn.RaceProps.Humanlike) return;

            CompPhysique phys = pawn.GetComp<CompPhysique>();
            if (phys == null) return;
            phys.EnsureInitialized();

            string tag = phys.IsEnhanced ? " *" : "";
            __result = $"{__result}  •  {phys.CurrentHeightCm:F0} cm, {phys.TotalWeightKg:F1} kg ({phys.CategoryLabel}{tag})";
        }

        private static void Postfix_BioTooltip(ref string __result)
        {
            Pawn pawn = GetActiveRimHudPawn();
            if (pawn == null || !pawn.RaceProps.Humanlike) return;

            CompPhysique phys = pawn.GetComp<CompPhysique>();
            if (phys == null) return;

            string block = BuildPhysiqueTooltip(pawn, phys);
            if (string.IsNullOrEmpty(__result)) __result = block;
            else __result = __result + "\n\n" + block;
        }

        public static string BuildPhysiqueTooltip(Pawn pawn, CompPhysique phys)
        {
            phys.EnsureInitialized();
            string status = phys.IsEnhanced ? "Enhanced (On Cycle)" : "Natural (Natty)";
            string tip =
                $"Physique: {phys.CategoryLabel} [{status}]\n" +
                $"Height: {phys.CurrentHeightCm:F1} cm  |  Weight: {phys.TotalWeightKg:F1} kg  |  BMI: {phys.BMI:F1}\n" +
                $"Muscle: {phys.MuscleMassKg:F1} kg ({phys.MusclePercent:F1}%)  |  Body Fat: {phys.FatMassKg:F1} kg ({phys.BodyFatPercent:F1}%)\n" +
                $"Body Water: {phys.BodyWaterKg:F1} kg ({phys.BodyWaterPercent:F1}% — {phys.HydrationStatusLabel})\n" +
                $"Goal: {phys.GoalLabel}  |  Daily Workout: {(phys.DailyWorkoutEnabled ? "On" : "Off")}\n" +
                $"PRs — Bench: {phys.BestBenchKg:F1} kg | Squat: {phys.BestSquatKg:F1} kg | Deadlift: {phys.BestDeadliftKg:F1} kg\n" +
                $"Stats: Carry x{phys.CarryingCapacityFactor:F2} | Melee x{phys.MeleeDamageFactor:F2} | Move x{phys.MoveSpeedFactor:F2} | Dodge {(phys.MeleeDodgeOffset >= 0 ? "+" : "")}{phys.MeleeDodgeOffset:F1}";

            List<Hediff> active = phys.GetActiveSteroids();
            if (active.Count > 0)
            {
                tip += "\nActive Cycles: " + string.Join(", ", active.Select(h => h.LabelCap));
            }
            return tip;
        }

        public static void OpenPhysiqueTab(Pawn pawn)
        {
            if (pawn == null) return;
            Find.Selector.ClearSelection();
            Find.Selector.Select(pawn, playSound: false, forceDesignatorDeselect: false);
            InspectPaneUtility.OpenTab(typeof(ITab_Pawn_Physique));
        }
    }

    // === 4 OFFICIAL RIMHUD CUSTOM WIDGET PROVIDERS (RimHUD API v1) ===

    public static class RimHud_PhysiqueValue
    {
        public static (string, string, Func<string>, Action, Action) GetParameters(Pawn pawn)
        {
            CompPhysique phys = pawn?.GetComp<CompPhysique>();
            if (phys == null) return (null, null, null, null, null);
            phys.EnsureInitialized();

            string val = $"{phys.CurrentHeightCm:F0} cm | {phys.TotalWeightKg:F1} kg ({phys.CategoryLabel})";
            return (
                "Physique",
                val,
                () => RimHudCompat.BuildPhysiqueTooltip(pawn, phys),
                null,
                () => RimHudCompat.OpenPhysiqueTab(pawn)
            );
        }
    }

    public static class RimHud_PRValue
    {
        public static (string, string, Func<string>, Action, Action) GetParameters(Pawn pawn)
        {
            CompPhysique phys = pawn?.GetComp<CompPhysique>();
            if (phys == null) return (null, null, null, null, null);
            phys.EnsureInitialized();

            string val = $"B:{phys.BestBenchKg:F0} / S:{phys.BestSquatKg:F0} / D:{phys.BestDeadliftKg:F0} kg";
            return (
                "Gym PRs",
                val,
                () => $"Personal Records (1RM)\nBench Press: {phys.BestBenchKg:F1} kg\nSquat: {phys.BestSquatKg:F1} kg\nDeadlift: {phys.BestDeadliftKg:F1} kg\nTotal: {phys.PowerliftingTotalKg:F1} kg\nCompleted Sessions: {phys.TotalWorkoutsCompleted}",
                null,
                () => RimHudCompat.OpenPhysiqueTab(pawn)
            );
        }
    }

    public static class RimHud_MuscleBar
    {
        public static (string, string, float, float[], Func<string>, Action, Action) GetParameters(Pawn pawn)
        {
            CompPhysique phys = pawn?.GetComp<CompPhysique>();
            if (phys == null) return (null, null, 0f, null, null, null, null);
            phys.EnsureInitialized();

            float pct = Mathf.Clamp01((phys.MuscleRatio - 0.55f) / 1.50f);
            string text = $"{phys.MuscleMassKg:F1} kg ({phys.MusclePercent:F0}%)";
            return (
                "Muscle",
                text,
                pct,
                new[] { 0.45f, 0.70f },
                () => RimHudCompat.BuildPhysiqueTooltip(pawn, phys),
                null,
                () => RimHudCompat.OpenPhysiqueTab(pawn)
            );
        }
    }

    public static class RimHud_BodyFatBar
    {
        public static (string, string, float, float[], Func<string>, Action, Action) GetParameters(Pawn pawn)
        {
            CompPhysique phys = pawn?.GetComp<CompPhysique>();
            if (phys == null) return (null, null, 0f, null, null, null, null);
            phys.EnsureInitialized();

            float pct = Mathf.Clamp01(phys.BodyFatPercent / 45f);
            string text = $"{phys.FatMassKg:F1} kg ({phys.BodyFatPercent:F0}%)";
            return (
                "Body Fat",
                text,
                pct,
                new[] { 0.30f, 0.60f },
                () => RimHudCompat.BuildPhysiqueTooltip(pawn, phys),
                null,
                () => RimHudCompat.OpenPhysiqueTab(pawn)
            );
        }
    }

    public static class RimHud_BodyWaterBar
    {
        public static (string, string, float, float[], Func<string>, Action, Action) GetParameters(Pawn pawn)
        {
            CompPhysique phys = pawn?.GetComp<CompPhysique>();
            if (phys == null) return (null, null, 0f, null, null, null, null);
            phys.EnsureInitialized();

            float pct = Mathf.Clamp01((phys.BodyWaterPercent - 38f) / 34f);
            string text = $"{phys.BodyWaterKg:F1} kg ({phys.BodyWaterPercent:F0}%)";
            return (
                "Body Water",
                text,
                pct,
                new[] { 0.35f, 0.70f },
                () => RimHudCompat.BuildPhysiqueTooltip(pawn, phys),
                null,
                () => RimHudCompat.OpenPhysiqueTab(pawn)
            );
        }
    }
}
