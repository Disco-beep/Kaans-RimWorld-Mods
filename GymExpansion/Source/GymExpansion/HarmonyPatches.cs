using System;
using System.Collections.Generic;
using System.Reflection;
using HarmonyLib;
using RimWorld;
using UnityEngine;
using Verse;

namespace GymExpansion
{
    [StaticConstructorOnStartup]
    public static class GymExpansionBootstrap
    {
        static GymExpansionBootstrap()
        {
            var harmony = new Harmony("kaan.gymexpansion");
            ApplyHarmonyPatchesSafely(harmony);
            InjectPhysiqueToHumanlikes();
            InjectStatParts();
            RimHudCompat.TryPatchRimHud(new Harmony("kaan.gymexpansion.rimhud"));
            RimTalkCompat.TryRegister();
            LongEventHandler.ExecuteWhenFinished(RimTalkCompat.TryRegister);
            HospitalityCompat.Initialize();
            LongEventHandler.ExecuteWhenFinished(HospitalityCompat.Initialize);
            Log.Message("[Gym Expansion] Initialized v1.2.0 Eras of Iron: dynamic physique (racial BodySize & Info Panel Mass sync), 25 animated stations, PR tracker, spotters, schedule workout, steroid systems, RimHUD, RimTalk & Hospitality Gym Pass integration.");
        }

        private static void ApplyHarmonyPatchesSafely(Harmony harmony)
        {
            // Explicit assembly lookup avoids Harmony 3.x / RimWorld 1.7 Assembly.GetExecutingAssembly() context issues
            // and isolates each patch class so an engine signature change never aborts unrelated systems.
            Assembly modAssembly = typeof(GymExpansionBootstrap).Assembly;
            foreach (Type type in AccessTools.GetTypesFromAssembly(modAssembly))
            {
                if (type.GetCustomAttributes(typeof(HarmonyPatch), inherit: true).Length == 0) continue;
                try
                {
                    harmony.CreateClassProcessor(type).Patch();
                }
                catch (Exception ex)
                {
                    Log.Warning($"[Gym Expansion] Optional Harmony patch skipped for {type.Name}: {ex.Message}");
                }
            }
        }

        private static void InjectPhysiqueToHumanlikes()
        {
            InspectTabBase physiqueTab = InspectTabManager.GetSharedInstance(typeof(ITab_Pawn_Physique));

            foreach (ThingDef def in DefDatabase<ThingDef>.AllDefsListForReading)
            {
                if (def?.race == null || !def.race.Humanlike) continue;

                if (def.comps == null) def.comps = new List<CompProperties>();
                if (!def.comps.Any(c => c is CompProperties_Physique)) def.comps.Add(new CompProperties_Physique());

                if (def.inspectorTabs == null) def.inspectorTabs = new List<System.Type>();
                if (!def.inspectorTabs.Contains(typeof(ITab_Pawn_Physique))) def.inspectorTabs.Add(typeof(ITab_Pawn_Physique));

                if (def.inspectorTabsResolved == null) def.inspectorTabsResolved = new List<InspectTabBase>();
                if (physiqueTab != null && !def.inspectorTabsResolved.Contains(physiqueTab)) def.inspectorTabsResolved.Add(physiqueTab);
            }
        }

        private static void InjectStatParts()
        {
            AddStatPart(StatDefOf.CarryingCapacity, PhysiqueStatType.CarryingCapacity);
            AddStatPart(StatDefOf.MeleeDamageFactor, PhysiqueStatType.MeleeDamageFactor);
            AddStatPart(StatDefOf.MoveSpeed, PhysiqueStatType.MoveSpeed);
            AddStatPart(StatDefOf.MeleeDodgeChance, PhysiqueStatType.MeleeDodgeChance);
            AddStatPart(StatDefOf.WorkSpeedGlobal, PhysiqueStatType.WorkSpeedGlobal);
            AddStatPart(StatDefOf.Insulation_Cold, PhysiqueStatType.InsulationCold);
            AddStatPart(StatDefOf.Mass, PhysiqueStatType.Mass);
        }

        private static void AddStatPart(StatDef statDef, PhysiqueStatType statType)
        {
            if (statDef == null) return;
            if (statDef.parts == null) statDef.parts = new List<StatPart>();
            if (!statDef.parts.Any(p => p is StatPart_Physique sp && sp.statType == statType))
            {
                var part = new StatPart_Physique(statType);
                if (statType == PhysiqueStatType.Mass)
                {
                    // Insert right after StatPart_BodySize (before gear/inventory & missing-limb mass)
                    // so bare body mass matches Physique exactly while worn armor/gear still adds cleanly!
                    int bodyIdx = statDef.parts.FindIndex(p => p is StatPart_BodySize);
                    if (bodyIdx >= 0 && bodyIdx + 1 <= statDef.parts.Count)
                        statDef.parts.Insert(bodyIdx + 1, part);
                    else
                        statDef.parts.Insert(0, part);
                }
                else
                {
                    statDef.parts.Add(part);
                }
            }
        }
    }

    // 1. Live 60 FPS Pawn Position + Bulletproof Facing Lock during Gym Workouts & Recovery
    [HarmonyPatch(typeof(PawnRenderer), nameof(PawnRenderer.DynamicDrawPhaseAt))]
    public static class Patch_PawnRenderer_DynamicDrawPhaseAt
    {
        private static readonly AccessTools.FieldRef<PawnRenderer, Pawn> PawnFieldRef =
            AccessTools.FieldRefAccess<PawnRenderer, Pawn>("pawn");

        public static void Prefix(PawnRenderer __instance, ref Vector3 drawLoc, ref Rot4? rotOverride)
        {
            try
            {
                Pawn pawn = PawnFieldRef(__instance);
                if (pawn == null || !pawn.RaceProps.Humanlike) return;
                GymAnimationSystem.ApplyPawnPositionAndFacing(pawn, ref drawLoc, ref rotOverride);
            }
            catch { }
        }
    }

    // 2A. Force uncached render path ONLY while a pawn has an active workout tilt/lying angle
    //     (RimWorld 1.6 skips BodyAngle for Standing pawns and rotates cached quads by 0 deg!)
    [HarmonyPatch(typeof(PawnRenderer), "ParallelGetPreRenderResults")]
    public static class Patch_PawnRenderer_ParallelGetPreRenderResults
    {
        private static readonly AccessTools.FieldRef<PawnRenderer, Pawn> PawnFieldRef =
            AccessTools.FieldRefAccess<PawnRenderer, Pawn>("pawn");

        public static void Prefix(PawnRenderer __instance, ref bool disableCache)
        {
            try
            {
                Pawn pawn = PawnFieldRef(__instance);
                if (pawn == null || !pawn.RaceProps.Humanlike) return;
                if (GymAnimationSystem.TryGetPawnBodyAngle(pawn, out _))
                {
                    disableCache = true;
                }
            }
            catch { }
        }
    }

    // 2B. Inject live 60 FPS workout lying / incline / crunch / hinge rotation directly into RimWorld's native GetDrawParms angle!
    [HarmonyPatch(typeof(PawnRenderer), "GetDrawParms")]
    public static class Patch_PawnRenderer_GetDrawParms
    {
        private static readonly AccessTools.FieldRef<PawnRenderer, Pawn> PawnFieldRef =
            AccessTools.FieldRefAccess<PawnRenderer, Pawn>("pawn");

        public static void Prefix(PawnRenderer __instance, ref float angle)
        {
            try
            {
                Pawn pawn = PawnFieldRef(__instance);
                if (pawn == null || !pawn.RaceProps.Humanlike) return;
                if (GymAnimationSystem.TryGetPawnBodyAngle(pawn, out float animAngle))
                {
                    angle = animAngle;
                }
            }
            catch { }
        }
    }

    // 3. Visual Height & Width Scaling + Live Workout Squash/Stretch
    [HarmonyPatch(typeof(PawnRenderTree), nameof(PawnRenderTree.GetRootTPRS))]
    public static class Patch_PawnRenderTree_GetRootTPRS
    {
        public static void Postfix(PawnRenderTree __instance, PawnDrawParms parms, ref Vector3 offset, ref Vector3 pivot, ref Quaternion rotation, ref Vector3 scale, ref bool __result)
        {
            if (parms.Portrait) return;

            Pawn pawn = __instance?.pawn;
            if (pawn == null || !pawn.RaceProps.Humanlike) return;

            bool modified = false;
            Vector3 desiredScale = __result ? scale : Vector3.one;

            CompPhysique phys = pawn.GetComp<CompPhysique>();
            if (phys != null && (GymExpansionMod.Settings?.enableVisualHeightScale ?? true))
            {
                float wScale = phys.GetWidthVisualScale();
                float hScale = phys.GetHeightVisualScale();
                if (Mathf.Abs(wScale - 1f) > 0.005f || Mathf.Abs(hScale - 1f) > 0.005f)
                {
                    desiredScale.x *= wScale;
                    desiredScale.z *= hScale;
                    modified = true;
                }
            }

            if (GymAnimationSystem.ApplyPawnAnimScale(pawn, ref desiredScale))
            {
                modified = true;
            }

            if (modified)
            {
                if (!__result)
                {
                    offset = Vector3.zero;
                    pivot = Vector3.zero;
                    rotation = Quaternion.identity;
                    __result = true;
                }
                scale = desiredScale;
            }
        }
    }

    [HarmonyPatch(typeof(Thing), nameof(Thing.Ingested))]
    public static class Patch_Thing_Ingested
    {
        public static void Postfix(Thing __instance, Pawn ingester, float __result)
        {
            if (__result <= 0f || ingester == null || !ingester.RaceProps.Humanlike) return;
            CompPhysique phys = ingester.GetComp<CompPhysique>();
            phys?.ApplyFoodIngestion(__instance, __result);
        }
    }

    [HarmonyPatch(typeof(Need_Food), nameof(Need_Food.FoodFallPerTickAssumingCategory))]
    public static class Patch_Need_Food_FoodFallPerTick
    {
        private static readonly AccessTools.FieldRef<Need, Pawn> PawnFieldRef =
            AccessTools.FieldRefAccess<Need, Pawn>("pawn");

        public static void Postfix(Need_Food __instance, ref float __result)
        {
            if (!(GymExpansionMod.Settings?.enableHungerScaling ?? true)) return;
            Pawn pawn = PawnFieldRef(__instance);
            if (pawn == null || !pawn.RaceProps.Humanlike) return;

            CompPhysique phys = pawn.GetComp<CompPhysique>();
            if (phys != null)
            {
                __result *= phys.HungerRateFactor;
            }
        }
    }

    // 4. Add native "Workout" brush right next to Work / Recreation / Sleep / Meditate in the Schedule tab!
    [HarmonyPatch(typeof(TimeAssignmentSelector), "DrawTimeAssignmentSelectorFor")]
    public static class Patch_TimeAssignmentSelector_DrawFor
    {
        public static Rect LastButtonRect;
        public static bool HasDrawnButton;
        internal static bool DrawingWorkout;

        public static void Prefix(Rect rect, TimeAssignmentDef ta)
        {
            if (DrawingWorkout || ta == GymDefOf.GymExp_WorkoutTime) return;
            LastButtonRect = rect;
            HasDrawnButton = true;
        }
    }

    [HarmonyPatch(typeof(TimeAssignmentSelector), nameof(TimeAssignmentSelector.DrawTimeAssignmentSelectorGrid))]
    public static class Patch_TimeAssignmentSelector_DrawGrid
    {
        private static readonly MethodInfo DrawForMethod =
            AccessTools.Method(typeof(TimeAssignmentSelector), "DrawTimeAssignmentSelectorFor", new[] { typeof(Rect), typeof(TimeAssignmentDef) });

        public static void Prefix()
        {
            Patch_TimeAssignmentSelector_DrawFor.HasDrawnButton = false;
        }

        public static void Postfix(Rect rect)
        {
            if (DrawForMethod == null || !Patch_TimeAssignmentSelector_DrawFor.HasDrawnButton) return;
            TimeAssignmentDef workoutDef = GymDefOf.GymExp_WorkoutTime;
            if (workoutDef == null) return;

            Rect last = Patch_TimeAssignmentSelector_DrawFor.LastButtonRect;
            Rect workoutRect = last;
            workoutRect.x += workoutRect.width;

            // Keep cleanly on-screen even on narrow monitors or with other schedule-extending mods
            if (workoutRect.xMax > UI.screenWidth - 16f)
            {
                workoutRect.x = rect.x;
                workoutRect.y = last.yMax + 2f;
            }

            try
            {
                Patch_TimeAssignmentSelector_DrawFor.DrawingWorkout = true;
                DrawForMethod.Invoke(null, new object[] { workoutRect, workoutDef });
                TooltipHandler.TipRegion(
                    workoutRect,
                    "Workout: Colonists train on gym machines matching their Training Goal (or use Ice Bath / Sauna if nursing Muscle Strain).");
            }
            finally
            {
                Patch_TimeAssignmentSelector_DrawFor.DrawingWorkout = false;
            }
        }
    }

    // =========================================================================
    // CUSTOM TimeAssignmentDef ("Workout") SAFETY PATCHES
    // Vanilla JobGiver_GetRest, JobGiver_Work, and ThinkNode_Priority_GetJoy
    // throw NotImplementedException on any unrecognized TimeAssignmentDef!
    // =========================================================================
    [HarmonyPatch(typeof(JobGiver_GetRest), nameof(JobGiver_GetRest.GetPriority))]
    public static class Patch_JobGiver_GetRest_WorkoutTime
    {
        public static bool Prefix(Pawn pawn, ref float __result)
        {
            if (pawn?.timetable?.CurrentAssignment != GymDefOf.GymExp_WorkoutTime) return true;
            if (pawn.needs?.rest != null && pawn.needs.rest.CurLevel < 0.14f)
                __result = 8f;
            else
                __result = 0f;
            return false;
        }
    }

    [HarmonyPatch(typeof(JobGiver_Work), nameof(JobGiver_Work.GetPriority))]
    public static class Patch_JobGiver_Work_WorkoutTime
    {
        public static bool Prefix(Pawn pawn, ref float __result)
        {
            if (pawn?.timetable?.CurrentAssignment != GymDefOf.GymExp_WorkoutTime) return true;
            // Lower than JobGiver_ScheduledWorkout (8.2f) so colonists work out first,
            // and gracefully fall back to normal colony work if all gym stations are busy/unbuilt.
            __result = 5.5f;
            return false;
        }
    }

    [HarmonyPatch(typeof(ThinkNode_Priority_GetJoy), nameof(ThinkNode_Priority_GetJoy.GetPriority))]
    public static class Patch_ThinkNode_GetJoy_WorkoutTime
    {
        public static bool Prefix(Pawn pawn, ref float __result)
        {
            if (pawn?.timetable?.CurrentAssignment != GymDefOf.GymExp_WorkoutTime) return true;
            __result = 0f;
            return false;
        }
    }
}
