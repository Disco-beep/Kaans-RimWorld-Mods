using System;
using System.Collections.Generic;
using System.Linq;
using HarmonyLib;
using LudeonTK;
using RimWorld;
using UnityEngine;
using Verse;
using Verse.AI;

namespace PullUpAChair
{
    [StaticConstructorOnStartup]
    public static class PullChairBootstrap
    {
        static PullChairBootstrap()
        {
            InjectChairLockComp();

            Harmony harmony = new Harmony("kaan.pullupachair");
            var startJob = AccessTools.Method(typeof(Pawn_JobTracker), nameof(Pawn_JobTracker.StartJob));
            if (startJob != null)
            {
                harmony.Patch(startJob, prefix: new HarmonyMethod(typeof(PullChairHarmonyPatches), nameof(PullChairHarmonyPatches.Prefix_StartJob)));
            }

            var drawPhase = AccessTools.Method(typeof(PawnRenderer), nameof(PawnRenderer.DynamicDrawPhaseAt));
            if (drawPhase != null)
            {
                harmony.Patch(drawPhase, postfix: new HarmonyMethod(typeof(PullChairHarmonyPatches), nameof(PullChairHarmonyPatches.Postfix_DynamicDrawPhaseAt)));
            }

            Log.Message("[Pull Up a Chair!] Initialized v1.0.1: Automatic workshop & dining chair-pulling with live visual carrying and 1-click Lock Chair gizmo.");
        }

        private static void InjectChairLockComp()
        {
            int count = 0;
            foreach (ThingDef def in DefDatabase<ThingDef>.AllDefsListForReading)
            {
                if (!ChairPullUtility.IsChairDefEligible(def)) continue;
                if (def.comps == null) def.comps = new List<CompProperties>();
                if (!def.comps.Any(c => c is CompProperties_ChairLock))
                {
                    def.comps.Add(new CompProperties_ChairLock());
                    count++;
                }
            }
            Log.Message($"[Pull Up a Chair!] Registered {count} movable chair types (vanilla + modded).");
        }
    }

    public static class PullChairHarmonyPatches
    {
        private static readonly AccessTools.FieldRef<Pawn_JobTracker, Pawn> TrackerPawnRef =
            AccessTools.FieldRefAccess<Pawn_JobTracker, Pawn>("pawn");

        private static readonly AccessTools.FieldRef<PawnRenderer, Pawn> RendererPawnRef =
            AccessTools.FieldRefAccess<PawnRenderer, Pawn>("pawn");

        public static void Prefix_StartJob(Pawn_JobTracker __instance, ref Job newJob, JobTag? tag, bool resumeCurJobAfterwards)
        {
            try
            {
                if (resumeCurJobAfterwards || newJob?.def == null || newJob.def == PullChairDefOf.PUC_PullChair) return;
                if (ChairPullUtility.WasJobHandled(newJob)) return;

                Pawn pawn = TrackerPawnRef(__instance);
                if (pawn == null || !pawn.Spawned || pawn.Dead || pawn.Downed || pawn.Drafted) return;
                if (!pawn.RaceProps.Humanlike || pawn.Faction != Faction.OfPlayer) return;
                if (pawn.carryTracker?.CarriedThing != null) return;
                if (ChairPullUtility.IsOnCooldown(pawn)) return;

                var settings = PullUpAChairMod.Settings;
                if (settings == null) return;

                // 1. WORKSTATIONS (Workbenches, Research Benches, Comms Consoles, Scanners, Study desks)
                if (settings.enableForWorkstations && TryFindWorkstationChairJob(pawn, newJob, settings, out Job pullWorkJob))
                {
                    ChairPullUtility.MarkJobHandled(newJob);
                    ChairPullUtility.MarkPullAttempt(pawn);
                    pullWorkJob.playerForced = newJob.playerForced;
                    __instance.jobQueue.EnqueueFirst(newJob, tag);
                    newJob = pullWorkJob;
                    return;
                }

                // 2. DINING TABLES (Pull a spare chair up to an open table edge instead of Ate Without Table!)
                if (settings.enableForDiningTables && newJob.def == JobDefOf.Ingest && TryFindDiningChairJob(pawn, newJob, out Job pullDiningJob))
                {
                    ChairPullUtility.MarkJobHandled(newJob);
                    ChairPullUtility.MarkPullAttempt(pawn);
                    pullDiningJob.playerForced = newJob.playerForced;
                    __instance.jobQueue.EnqueueFirst(newJob, tag);
                    newJob = pullDiningJob;
                }
            }
            catch (Exception ex)
            {
                Log.Warning($"[Pull Up a Chair!] Prefix_StartJob skipped safely: {ex.Message}");
            }
        }

        private static float GetEstimatedBillWorkAmount(Bill bill)
        {
            RecipeDef recipe = bill?.recipe;
            if (recipe == null) return -1f;
            if (recipe.workAmount > 0f) return recipe.workAmount;
            if (recipe.products != null && recipe.products.Count > 0 && recipe.products[0]?.thingDef != null)
            {
                return recipe.products[0].thingDef.GetStatValueAbstract(StatDefOf.WorkToMake);
            }
            return -1f;
        }

        private static bool TryFindWorkstationChairJob(Pawn pawn, Job job, PullChairSettings settings, out Job pullJob)
        {
            pullJob = null;
            JobDef jd = job.def;
            string jdn = jd.defName ?? "";

            bool isBill = jd == JobDefOf.DoBill;
            bool isDeskJob = jd == JobDefOf.Research
                          || jd == JobDefOf.UseCommsConsole
                          || jdn == "OperateScanner"
                          || jdn == "OperateLongRangeScanner"
                          || jdn == "OperateGroundPenetratingScanner"
                          || jdn == "StudyInteract"
                          || jdn == "StudyItem";

            if (!isBill && !isDeskJob) return false;

            Building bench = job.targetA.Thing as Building;
            if (bench == null || !bench.Spawned || !bench.def.hasInteractionCell) return false;

            // Skip bare dirt work spots (CraftingSpot, ButcherSpot, etc.)
            if (bench.def.fillPercent <= 0.1f && !bench.def.MadeFromStuff && (bench.def.costList == null || bench.def.costList.Count == 0))
                return false;

            if (isBill && job.bill?.recipe != null && settings.minBillWorkAmount > 0)
            {
                float estWork = GetEstimatedBillWorkAmount(job.bill);
                if (estWork > 0f && estWork < settings.minBillWorkAmount)
                    return false;
            }

            Map map = pawn.Map;
            IntVec3 seatCell = bench.InteractionCell;
            if (!seatCell.IsValid || !seatCell.InBounds(map)) return false;
            if (ChairPullUtility.HasSittableAt(seatCell, map)) return false;
            if (!ChairPullUtility.CanPlaceChairAt(seatCell, map)) return false;
            if (!pawn.CanReserveAndReach(seatCell, PathEndMode.OnCell, Danger.Some)) return false;

            Building chair = ChairPullUtility.FindBestChairFor(pawn, seatCell, bench, forDining: false);
            if (chair == null) return false;

            pullJob = JobMaker.MakeJob(PullChairDefOf.PUC_PullChair, chair, seatCell, bench);
            return true;
        }

        private static bool TryFindDiningChairJob(Pawn pawn, Job job, out Job pullJob)
        {
            pullJob = null;
            Thing food = job.targetA.Thing;
            if (food?.def == null || !food.def.IsNutritionGivingIngestible || food.def.IsDrug || food is Corpse)
                return false;

            // Only pull a chair if there isn't ALREADY a free dining chair at a nearby table!
            if (ChairPullUtility.HasFreeDiningSeatNear(pawn, 32f))
                return false;

            if (!ChairPullUtility.TryFindOpenDiningSpotNear(pawn, 32f, out Building table, out IntVec3 seatCell))
                return false;

            Building chair = ChairPullUtility.FindBestChairFor(pawn, seatCell, table, forDining: true);
            if (chair == null) return false;

            pullJob = JobMaker.MakeJob(PullChairDefOf.PUC_PullChair, chair, seatCell, table);
            return true;
        }

        /// <summary>
        /// Renders the actual chair sprite smoothly in the colonist's hands while they carry/scoot it to the workbench or table!
        /// </summary>
        public static void Postfix_DynamicDrawPhaseAt(PawnRenderer __instance, DrawPhase phase, Vector3 drawLoc)
        {
            if (phase != DrawPhase.Draw) return;
            Pawn pawn = RendererPawnRef(__instance);
            if (pawn == null || !pawn.Spawned || pawn.Dead) return;

            if (!(pawn.jobs?.curDriver is JobDriver_PullChair drv)) return;
            Building chair = drv.HeldChair;
            if (chair == null || chair.Destroyed || chair.Graphic == null) return;

            Vector3 forward = pawn.Rotation.FacingCell.ToVector3() * 0.34f;
            float bob = Mathf.Abs(Mathf.Sin((Find.TickManager.TicksGame + pawn.thingIDNumber) * 0.18f)) * 0.055f;
            float yOff = pawn.Rotation == Rot4.North ? -0.02f : 0.06f;
            Vector3 carryPos = drawLoc + forward + new Vector3(0f, yOff, 0.10f + bob);
            Rot4 drawRot = chair.def.rotatable ? pawn.Rotation : Rot4.North;
            chair.Graphic.Draw(carryPos, drawRot, chair);
        }
    }

    public static class PullChairDebugActions
    {
        [DebugAction("Pull Up a Chair", "Spawn Workshop & Dining Demo", actionType = DebugActionType.ToolMap, allowedGameStates = AllowedGameStates.PlayingOnMap)]
        public static void SpawnDemo()
        {
            Map map = Find.CurrentMap;
            IntVec3 c = UI.MouseCell();
            if (map == null || !c.InBounds(map)) return;

            ThingDef wood = ThingDefOf.WoodLog;
            ThingDef steel = ThingDefOf.Steel;

            // Spawn 3 empty workbenches + 1 dining table + 2 spare DiningChairs!
            TrySpawn("ElectricTailoringBench", steel, c + new IntVec3(-3, 0, 2), Rot4.South, map);
            TrySpawn("TableMachining", null, c + new IntVec3(1, 0, 2), Rot4.South, map);
            TrySpawn("SimpleResearchBench", wood, c + new IntVec3(-3, 0, -2), Rot4.North, map);
            TrySpawn("Table1x2c", wood, c + new IntVec3(2, 0, -2), Rot4.North, map);

            TrySpawn("DiningChair", wood, c + new IntVec3(0, 0, 0), Rot4.South, map);
            TrySpawn("Armchair", ThingDefOf.Cloth, c + new IntVec3(-1, 0, 0), Rot4.South, map);

            Messages.Message("[Pull Up a Chair!] Spawned workshop benches, dining table, and 2 idle chairs — assign bills or eat to watch colonists pull chairs automatically!", MessageTypeDefOf.PositiveEvent, historical: false);
        }

        private static void TrySpawn(string defName, ThingDef stuff, IntVec3 pos, Rot4 rot, Map map)
        {
            ThingDef td = DefDatabase<ThingDef>.GetNamedSilentFail(defName);
            if (td == null || !pos.InBounds(map)) return;
            ThingDef useStuff = td.MadeFromStuff ? (stuff ?? GenStuff.DefaultStuffFor(td)) : null;
            Thing t = ThingMaker.MakeThing(td, useStuff);
            t.SetFaction(Faction.OfPlayer);
            GenSpawn.Spawn(t, pos, map, rot, WipeMode.Vanish);
        }
    }
}
