using System;
using RimWorld;
using UnityEngine;
using Verse;

namespace GymExpansion
{
    public enum GymAnimKind
    {
        None,
        DumbbellRack,
        BenchPress,
        InclinePress,
        SquatRack,
        Deadlift,
        PullUpTower,
        TBarRow,
        LegPress,
        PreacherCurl,
        CableCrossover,
        LegExtension,
        LatPulldown,
        AbBench,
        PunchingBag,
        Treadmill,
        IceBath,
        Sauna,
        CalisthenicsSpot,
        AtlasStone,
        LogPress,
        TimberPullUp,
        BurlapSandbag,
        GravityChamber,
        CryoRecoveryPod
    }

    [StaticConstructorOnStartup]
    public static class GymAnimationSystem
    {
        private static readonly Material MatSteelBright = SolidColorMaterials.SimpleSolidColorMaterial(new Color(0.86f, 0.89f, 0.92f));
        private static readonly Material MatSteelMid    = SolidColorMaterials.SimpleSolidColorMaterial(new Color(0.56f, 0.60f, 0.65f));
        private static readonly Material MatSteelDark   = SolidColorMaterials.SimpleSolidColorMaterial(new Color(0.28f, 0.30f, 0.34f));
        private static readonly Material MatCable       = SolidColorMaterials.SimpleSolidColorMaterial(new Color(0.14f, 0.16f, 0.18f, 0.92f));
        private static readonly Material MatPlateRed    = SolidColorMaterials.SimpleSolidColorMaterial(new Color(0.70f, 0.24f, 0.23f));
        private static readonly Material MatPlateBlue   = SolidColorMaterials.SimpleSolidColorMaterial(new Color(0.28f, 0.48f, 0.68f));
        private static readonly Material MatPlateIron   = SolidColorMaterials.SimpleSolidColorMaterial(new Color(0.24f, 0.26f, 0.30f));
        private static readonly Material MatCreamBand   = SolidColorMaterials.SimpleSolidColorMaterial(new Color(0.86f, 0.82f, 0.72f));
        private static readonly Material MatFoamPad     = SolidColorMaterials.SimpleSolidColorMaterial(new Color(0.22f, 0.24f, 0.27f));
        private static readonly Material MatOutline     = SolidColorMaterials.SimpleSolidColorMaterial(new Color(0.04f, 0.04f, 0.05f));
        private static readonly Material MatShadow      = SolidColorMaterials.SimpleSolidColorMaterial(new Color(0.02f, 0.02f, 0.03f, 0.34f));
        private static readonly Material MatBeltStrip   = SolidColorMaterials.SimpleSolidColorMaterial(new Color(0.42f, 0.45f, 0.49f, 0.82f));
        private static readonly Material MatLedGreen    = SolidColorMaterials.SimpleSolidColorMaterial(new Color(0.32f, 0.94f, 0.48f, 0.90f));
        private static readonly Material MatImpactFlash = SolidColorMaterials.SimpleSolidColorMaterial(new Color(0.98f, 0.88f, 0.62f, 0.55f));
        private static readonly Material MatIceRipple   = SolidColorMaterials.SimpleSolidColorMaterial(new Color(0.78f, 0.94f, 1.00f, 0.42f));
        private static readonly Material MatEmberGlow   = SolidColorMaterials.SimpleSolidColorMaterial(new Color(0.98f, 0.44f, 0.14f, 0.48f));
        // v1.1 Tribal Strongman & Spacer Tech Materials
        private static readonly Material MatStoneBody   = SolidColorMaterials.SimpleSolidColorMaterial(new Color(0.56f, 0.57f, 0.59f));
        private static readonly Material MatStoneHi     = SolidColorMaterials.SimpleSolidColorMaterial(new Color(0.72f, 0.73f, 0.75f));
        private static readonly Material MatTimberWood  = SolidColorMaterials.SimpleSolidColorMaterial(new Color(0.56f, 0.36f, 0.20f));
        private static readonly Material MatTimberDark  = SolidColorMaterials.SimpleSolidColorMaterial(new Color(0.36f, 0.22f, 0.12f));
        private static readonly Material MatHempRope    = SolidColorMaterials.SimpleSolidColorMaterial(new Color(0.76f, 0.66f, 0.44f));
        private static readonly Material MatBurlap      = SolidColorMaterials.SimpleSolidColorMaterial(new Color(0.68f, 0.58f, 0.43f));
        private static readonly Material MatBurlapSeam  = SolidColorMaterials.SimpleSolidColorMaterial(new Color(0.32f, 0.24f, 0.16f));
        private static readonly Material MatGravityCyan = SolidColorMaterials.SimpleSolidColorMaterial(new Color(0.24f, 0.86f, 1.00f, 0.45f));
        private static readonly Material MatGravityCore = SolidColorMaterials.SimpleSolidColorMaterial(new Color(0.65f, 0.96f, 1.00f, 0.80f));
        private static readonly Material MatCryoFrost   = SolidColorMaterials.SimpleSolidColorMaterial(new Color(0.72f, 0.94f, 1.00f, 0.36f));

        /// <summary>Cycles Calisthenics Spot smoothly through 0=PushUps, 1=SitUps, 2=BodyweightSquats, 3=Shadowboxing.</summary>
        public static int GetCalisthenicsPhase(float t)
        {
            return ((int)Mathf.Floor(t / 9.0f)) & 3;
        }

        /// <summary>Cycles Gravity Chamber smoothly through 0=High-G PushUps, 1=High-G Squats, 2=High-G Shadowboxing.</summary>
        public static int GetGravityPhase(float t)
        {
            return ((int)Mathf.Floor(t / 7.5f)) % 3;
        }

        public static bool TryGetActiveMachine(Pawn pawn, out Building building, out CompGymEquipment eq)
        {
            building = null;
            eq = null;
            if (pawn?.jobs?.curJob == null || !pawn.Spawned || pawn.Dead) return false;
            JobDef jdef = pawn.jobs.curJob.def;
            if (jdef != GymDefOf.GymExp_Workout && jdef != GymDefOf.GymExp_Recovery) return false;

            building = pawn.jobs.curJob.targetA.Thing as Building;
            if (building == null || !building.Spawned) return false;

            if (pawn.Position != building.InteractionCell && pawn.Position.DistanceToSquared(building.Position) > 4)
            {
                return false;
            }

            eq = building.TryGetComp<CompGymEquipment>();
            return eq != null && eq.Props.animKind != GymAnimKind.None;
        }

        public static float GetAnimTime(int seed)
        {
            return (Find.TickManager.TicksGame + (seed % 97)) / 60f;
        }

        /// <summary>
        /// Realistic human exercise repetition curve (0 = start/rest, 1 = peak contraction):
        /// Fast explosive concentric drive -> brief peak lockout squeeze -> controlled slow eccentric -> brief brace pause.
        /// </summary>
        private static float HumanRepCurve(float t, float periodSec, float concentricFrac = 0.28f, float peakHoldFrac = 0.15f, float eccentricFrac = 0.43f)
        {
            float p = (t / periodSec) % 1f;
            if (p < 0f) p += 1f;

            if (p < concentricFrac)
            {
                float u = p / concentricFrac;
                return 1f - Mathf.Pow(1f - u, 2.4f);
            }
            p -= concentricFrac;
            if (p < peakHoldFrac) return 1f;
            p -= peakHoldFrac;
            if (p < eccentricFrac)
            {
                float u = p / eccentricFrac;
                return Mathf.SmoothStep(1f, 0f, u);
            }
            return 0f;
        }

        private static float DeadliftCurve(float t, float periodSec)
        {
            float p = (t / periodSec) % 1f;
            if (p < 0f) p += 1f;

            if (p < 0.28f)
            {
                float u = p / 0.28f;
                return Mathf.SmoothStep(0f, 1f, Mathf.Pow(u, 0.85f));
            }
            if (p < 0.48f) return 1f;
            if (p < 0.74f)
            {
                float u = (p - 0.48f) / 0.26f;
                return 1f - u * u;
            }
            if (p < 0.82f)
            {
                float u = (p - 0.74f) / 0.08f;
                return Mathf.Sin(u * Mathf.PI) * 0.09f;
            }
            return 0f;
        }

        private static void EvalBoxingCombo(float t, out float lunge, out float sideSign, out float bagRecoil, out float impactFlash, out float footBounce)
        {
            const float period = 2.1f;
            float p = (t / period) % 1f;
            if (p < 0f) p += 1f;

            footBounce = Mathf.Abs(Mathf.Sin(t * 7.5f));
            lunge = 0f;
            sideSign = 1f;
            bagRecoil = 0f;
            impactFlash = 0f;

            if (p >= 0.06f && p < 0.22f)
            {
                float u = (p - 0.06f) / 0.16f;
                lunge = Mathf.Sin(u * Mathf.PI) * 0.78f;
                sideSign = -1f;
            }
            else if (p >= 0.26f && p < 0.44f)
            {
                float u = (p - 0.26f) / 0.18f;
                lunge = Mathf.Sin(u * Mathf.PI) * 0.95f;
                sideSign = 1f;
            }
            else if (p >= 0.54f && p < 0.76f)
            {
                float u = (p - 0.54f) / 0.22f;
                lunge = Mathf.Sin(u * Mathf.PI) * 1.25f;
                sideSign = -1f;
            }

            if (p >= 0.12f && p < 0.28f)
            {
                float u = (p - 0.12f) / 0.16f;
                bagRecoil = Mathf.Sin(u * Mathf.PI) * 0.45f;
                impactFlash = u < 0.35f ? 1f - u / 0.35f : 0f;
            }
            else if (p >= 0.33f && p < 0.52f)
            {
                float u = (p - 0.33f) / 0.19f;
                bagRecoil = Mathf.Sin(u * Mathf.PI) * 0.68f;
                impactFlash = u < 0.35f ? 1f - u / 0.35f : 0f;
            }
            else if (p >= 0.62f && p < 0.92f)
            {
                float u = (p - 0.62f) / 0.30f;
                bagRecoil = Mathf.Sin(u * Mathf.PI) * 1.10f * (1f - u * 0.35f);
                impactFlash = u < 0.28f ? 1f - u / 0.28f : 0f;
            }
        }

        public static bool IsDeadliftTouchdownMoment(Pawn pawn)
        {
            if (pawn == null) return false;
            float p = (GetAnimTime(pawn.thingIDNumber) / 2.75f) % 1f;
            return p >= 0.73f && p <= 0.77f;
        }

        public static bool IsBoxingImpactMoment(Pawn pawn)
        {
            if (pawn == null) return false;
            float p = (GetAnimTime(pawn.thingIDNumber) / 2.1f) % 1f;
            return (p >= 0.33f && p <= 0.37f) || (p >= 0.62f && p <= 0.66f);
        }

        /// <summary>
        /// Direct world offset relative to building center (c.x + dx, y, c.z + dz).
        /// Used explicitly per direction (North/South/East/West) for zero guesswork!
        /// </summary>
        private static Vector3 OffsetPos(Building bldg, float dx, float dz, float y)
        {
            Vector3 c = bldg.DrawPos;
            return new Vector3(c.x + dx, y, c.z + dz);
        }

        /// <summary>
        /// Wall-safe visual offset: allows any position inside the building's own footprint OR on a standable tile,
        /// and automatically clamps back toward the pawn's guaranteed walkable cell if an adjacent wall blocks it.
        /// Makes clipping into walls mathematically impossible regardless of rotation or room layout!
        /// </summary>
        private static Vector3 SafeOffsetPos(Building bldg, Pawn pawn, float dx, float dz, float y)
        {
            Vector3 target = OffsetPos(bldg, dx, dz, y);
            if (bldg?.Map == null || pawn == null) return target;

            IntVec3 cell = target.ToIntVec3();
            if (!cell.InBounds(bldg.Map))
                return new Vector3(pawn.Position.x + 0.5f, y, pawn.Position.z + 0.5f);

            if (bldg.OccupiedRect().Contains(cell) || cell.Standable(bldg.Map))
                return target;

            Vector3 safeBase = pawn.Position.ToVector3Shifted();
            Vector3 delta = target - safeBase;
            delta.y = 0f;
            Vector3 mid = safeBase + delta * 0.45f;
            IntVec3 midCell = mid.ToIntVec3();
            if (midCell.InBounds(bldg.Map) && (bldg.OccupiedRect().Contains(midCell) || midCell.Standable(bldg.Map)))
                return new Vector3(mid.x, y, mid.z);

            return new Vector3(
                Mathf.Clamp(target.x, pawn.Position.x + 0.20f, pawn.Position.x + 0.80f),
                y,
                Mathf.Clamp(target.z, pawn.Position.z + 0.20f, pawn.Position.z + 0.80f));
        }

        /// <summary>
        /// Helper kept for synced flecks in JobDriver_GymWorkout (handles square mirror cleanly).
        /// </summary>
        public static Vector3 LocalToWorld(Building bldg, float localX, float localZ, float y)
        {
            bool mirrorX = bldg.Rotation == Rot4.South || bldg.Rotation == Rot4.West;
            Vector3 c = bldg.DrawPos;
            return new Vector3(c.x + (mirrorX ? -localX : localX), y, c.z + localZ);
        }

        /// <summary>
        /// Returns the exact world position of the hanging punching bag / burlap sandbag across all 4 rotations
        /// (accounting for swapped E/W sprites where E has bag on LEFT -X and W has bag on RIGHT +X).
        /// </summary>
        public static Vector3 GetPunchingBagImpactPos(Building bldg, GymAnimKind kind)
        {
            if (bldg == null) return Vector3.zero;
            Rot4 rot = bldg.Rotation;
            float baseOff = kind == GymAnimKind.BurlapSandbag ? 0.25f : 0.14f;
            float anchorX = (rot == Rot4.North || rot == Rot4.West) ? baseOff : -baseOff;
            return OffsetPos(bldg, anchorX, 0.04f, bldg.DrawPos.y);
        }

        /// <summary>
        /// Explicit per-machine, per-direction natural colonist facing (locked 60 FPS via rotOverride!).
        /// Every rotatable station respects all 4 rotations (North / East / South / West) cleanly!
        /// </summary>
        public static Rot4 GetDesiredFacing(Building bldg, GymAnimKind kind)
        {
            if (bldg == null) return Rot4.South;
            Rot4 rot = bldg.Rotation;

            switch (kind)
            {
                case GymAnimKind.LegExtension:
                    if (rot == Rot4.North) return Rot4.South; // Tower TOP, seated facing SOUTH toward ankle roller
                    if (rot == Rot4.South) return Rot4.North; // Tower BOTTOM, seated facing NORTH toward ankle roller
                    if (rot == Rot4.East)  return Rot4.East;  // Tower LEFT, seated facing EAST toward ankle roller
                    return Rot4.West;                         // Tower RIGHT, seated facing WEST toward ankle roller

                case GymAnimKind.TBarRow:
                    if (rot == Rot4.North) return Rot4.West;  // Plates LEFT, chest pad RIGHT: faces WEST pulling right
                    if (rot == Rot4.South) return Rot4.East;  // Plates RIGHT, chest pad LEFT: faces EAST pulling left
                    if (rot == Rot4.East)  return Rot4.North; // Plates TOP, chest pad BOTTOM: faces NORTH pulling down
                    return Rot4.South;                        // Plates BOTTOM, chest pad TOP: faces SOUTH pulling up

                case GymAnimKind.LatPulldown:
                case GymAnimKind.Treadmill:
                case GymAnimKind.LegPress:
                case GymAnimKind.PunchingBag:
                case GymAnimKind.BurlapSandbag:
                case GymAnimKind.AtlasStone:
                case GymAnimKind.PreacherCurl:
                case GymAnimKind.LogPress:
                    // All 8 stations face directly along building.Rotation (N->North, E->East, S->South, W->West)!
                    return rot;

                case GymAnimKind.CableCrossover:
                    if (rot == Rot4.North) return Rot4.South; // Steps South out of center
                    if (rot == Rot4.South) return Rot4.North; // Steps North out of center (matches ico=North!)
                    if (rot == Rot4.East)  return Rot4.West;  // Steps West out of center (matches ico=West!)
                    return Rot4.East;                         // Steps East out of center (matches ico=East!)

                case GymAnimKind.DumbbellRack:
                    if (rot == Rot4.East) return Rot4.East;   // Stands West side facing East toward rack
                    if (rot == Rot4.West) return Rot4.West;   // Stands East side facing West toward rack
                    return Rot4.South;                        // North/South: clear front-facing bicep curls

                // Lying / reclining / symmetric front-facing stations
                case GymAnimKind.BenchPress:
                case GymAnimKind.InclinePress:
                case GymAnimKind.AbBench:
                case GymAnimKind.IceBath:
                case GymAnimKind.CryoRecoveryPod:
                case GymAnimKind.SquatRack:
                case GymAnimKind.Deadlift:
                case GymAnimKind.PullUpTower:
                case GymAnimKind.TimberPullUp:
                case GymAnimKind.Sauna:
                case GymAnimKind.CalisthenicsSpot:
                case GymAnimKind.GravityChamber:
                default:
                    return Rot4.South;
            }
        }

        public static bool TryGetSpottedMachine(Pawn spotter, out Building building, out CompGymEquipment eq, out Pawn lifter)
        {
            building = null;
            eq = null;
            lifter = null;
            if (spotter?.jobs?.curJob == null || !spotter.Spawned || spotter.Dead) return false;
            if (spotter.jobs.curJob.def != GymDefOf.GymExp_SpotWorkout) return false;

            building = spotter.jobs.curJob.targetA.Thing as Building;
            if (building == null || !building.Spawned) return false;
            if (spotter.Position.DistanceToSquared(building.Position) > 9) return false;

            eq = building.TryGetComp<CompGymEquipment>();
            if (eq == null || !eq.SupportsSpotting) return false;

            lifter = eq.ActiveUser;
            return lifter != null && lifter != spotter;
        }

        /// <summary>
        /// Computes the exact walkable adjacent cell closest to the anatomically accurate spotter position
        /// (behind the lifter's head for Bench/Incline Press, or right beside the power cage / platform for Squat/Deadlift).
        /// </summary>
        public static IntVec3 GetSpotterStandCell(Building bldg)
        {
            if (bldg == null || bldg.Map == null) return IntVec3.Invalid;
            CompGymEquipment eq = bldg.TryGetComp<CompGymEquipment>();
            GymAnimKind kind = eq?.Props.animKind ?? GymAnimKind.None;
            Rot4 rot = bldg.Rotation;

            Vector3 desiredWorld;
            if (kind == GymAnimKind.BenchPress || kind == GymAnimKind.InclinePress)
            {
                if (rot == Rot4.North)      desiredWorld = OffsetPos(bldg, -1.0f,  0f,   0f);
                else if (rot == Rot4.South) desiredWorld = OffsetPos(bldg,  1.0f,  0f,   0f);
                else if (rot == Rot4.East)  desiredWorld = OffsetPos(bldg,  0f,    1.1f, 0f);
                else                        desiredWorld = OffsetPos(bldg,  0f,   -1.1f, 0f);
            }
            else
            {
                float sqSign = (rot == Rot4.South || rot == Rot4.West) ? -1f : 1f;
                desiredWorld = OffsetPos(bldg, 1.2f * sqSign, 0f, 0f);
            }

            IntVec3 bestCell = IntVec3.Invalid;
            float bestDistSq = float.MaxValue;
            Map map = bldg.Map;

            foreach (IntVec3 cell in GenAdj.CellsAdjacent8Way(bldg))
            {
                if (!cell.InBounds(map) || !cell.Standable(map) || cell == bldg.InteractionCell) continue;
                float dx = (cell.x + 0.5f) - desiredWorld.x;
                float dz = (cell.z + 0.5f) - desiredWorld.z;
                float dSq = dx * dx + dz * dz;
                if (dSq < bestDistSq)
                {
                    bestDistSq = dSq;
                    bestCell = cell;
                }
            }
            return bestCell;
        }

        public static Rot4 GetSpotterFacing(Building bldg, GymAnimKind kind)
        {
            if (bldg == null) return Rot4.South;
            Rot4 rot = bldg.Rotation;
            if (kind == GymAnimKind.BenchPress || kind == GymAnimKind.InclinePress)
            {
                if (rot == Rot4.North) return Rot4.East;   // Behind left head looking right over lifter's chest & barbell
                if (rot == Rot4.South) return Rot4.West;   // Behind right head looking left over lifter's chest & barbell
                if (rot == Rot4.East)  return Rot4.South;  // Behind top head looking down over lifter's chest & barbell
                return Rot4.North;                         // Behind bottom head looking up over lifter's chest & barbell
            }
            float sqSign = (rot == Rot4.South || rot == Rot4.West) ? -1f : 1f;
            return sqSign > 0f ? Rot4.West : Rot4.East;
        }

        // === PART 1A: LIVE 60 FPS POSITION + FACING LOCK (PawnRenderer.DynamicDrawPhaseAt Prefix) ===
        public static void ApplyPawnPositionAndFacing(Pawn pawn, ref Vector3 drawLoc, ref Rot4? rotOverride)
        {
            // Handle active Spotter / Gym Buddy positioning & synced rep tracking first!
            if (TryGetSpottedMachine(pawn, out Building spotBldg, out CompGymEquipment spotEq, out Pawn lifter))
            {
                ApplySpotterPositionAndFacing(spotBldg, pawn, spotEq.Props.animKind, lifter, ref drawLoc, ref rotOverride);
                return;
            }

            if (!TryGetActiveMachine(pawn, out Building bldg, out CompGymEquipment eq)) return;

            GymAnimKind kind = eq.Props.animKind;
            Rot4 rot = bldg.Rotation;
            float t = GetAnimTime(pawn.thingIDNumber);
            float y = drawLoc.y + 0.04f;
            float sqSign = (rot == Rot4.South || rot == Rot4.West) ? -1f : 1f;

            // Force exact natural facing every single frame so Pawn_RotationTracker can NEVER flip their back!
            rotOverride = GetDesiredFacing(bldg, kind);

            switch (kind)
            {
                // ================= RECTANGULAR MACHINES (EXPLICIT PER-DIRECTION N / S / E / W) =================

                case GymAnimKind.AbBench:
                {
                    float rep = HumanRepCurve(t, 1.90f, 0.30f, 0.14f, 0.42f);
                    if (rot == Rot4.North)
                        drawLoc = SafeOffsetPos(bldg, pawn, 0.24f - 0.24f * rep, 0.05f + 0.18f * rep, y);
                    else if (rot == Rot4.South)
                        drawLoc = SafeOffsetPos(bldg, pawn, -0.24f + 0.24f * rep, 0.05f + 0.18f * rep, y);
                    else if (rot == Rot4.East)
                        drawLoc = SafeOffsetPos(bldg, pawn, 0f, -0.34f + 0.26f * rep, y);
                    else
                        drawLoc = SafeOffsetPos(bldg, pawn, 0f,  0.34f - 0.26f * rep, y);
                    break;
                }

                case GymAnimKind.TBarRow:
                {
                    float rep = HumanRepCurve(t, 1.95f, 0.26f, 0.16f, 0.44f);
                    if (rot == Rot4.North)
                        drawLoc = SafeOffsetPos(bldg, pawn, 0.38f + 0.14f * rep, 0.05f + 0.06f * rep, y);
                    else if (rot == Rot4.South)
                        drawLoc = SafeOffsetPos(bldg, pawn, -0.38f - 0.14f * rep, 0.05f + 0.06f * rep, y);
                    else if (rot == Rot4.East)
                        drawLoc = SafeOffsetPos(bldg, pawn, 0f, -0.44f - 0.14f * rep, y);
                    else
                        drawLoc = SafeOffsetPos(bldg, pawn, 0f,  0.44f + 0.14f * rep, y);
                    break;
                }

                case GymAnimKind.LegExtension:
                {
                    float rep = HumanRepCurve(t, 2.05f, 0.28f, 0.16f, 0.42f);
                    if (rot == Rot4.North)
                        drawLoc = SafeOffsetPos(bldg, pawn, 0f, -0.30f + 0.05f * rep, y);
                    else if (rot == Rot4.South)
                        drawLoc = SafeOffsetPos(bldg, pawn, 0f,  0.30f - 0.05f * rep, y);
                    else if (rot == Rot4.East)
                        drawLoc = SafeOffsetPos(bldg, pawn, 0.12f - 0.05f * rep, -0.14f, y);
                    else
                        drawLoc = SafeOffsetPos(bldg, pawn, -0.12f + 0.05f * rep, -0.14f, y);
                    break;
                }

                case GymAnimKind.LatPulldown:
                {
                    float rep = HumanRepCurve(t, 2.25f, 0.28f, 0.16f, 0.43f);
                    if (rot == Rot4.North)
                        drawLoc = SafeOffsetPos(bldg, pawn, 0f, -0.66f - 0.08f * rep, y);
                    else if (rot == Rot4.South)
                        drawLoc = SafeOffsetPos(bldg, pawn, 0f,  0.66f + 0.08f * rep, y);
                    else if (rot == Rot4.East)
                        drawLoc = SafeOffsetPos(bldg, pawn, -0.35f - 0.08f * rep, -0.12f, y);
                    else
                        drawLoc = SafeOffsetPos(bldg, pawn,  0.35f + 0.08f * rep, -0.12f, y);
                    break;
                }

                case GymAnimKind.BenchPress:
                {
                    float rep = HumanRepCurve(t, 2.35f, 0.28f, 0.15f, 0.43f);
                    float strain = rep > 0.92f ? Mathf.Sin(t * 36f) * 0.008f : 0f;
                    if (rot == Rot4.North)
                        drawLoc = SafeOffsetPos(bldg, pawn,  0.16f + strain, -0.08f + 0.04f * rep, y);
                    else if (rot == Rot4.South)
                        drawLoc = SafeOffsetPos(bldg, pawn, -0.16f - strain, -0.08f + 0.04f * rep, y);
                    else if (rot == Rot4.East)
                        drawLoc = SafeOffsetPos(bldg, pawn, strain, -0.16f + 0.03f * rep, y);
                    else
                        drawLoc = SafeOffsetPos(bldg, pawn, strain,  0.16f - 0.03f * rep, y);
                    break;
                }

                case GymAnimKind.InclinePress:
                {
                    float rep = HumanRepCurve(t, 2.25f, 0.28f, 0.14f, 0.44f);
                    if (rot == Rot4.North)
                        drawLoc = SafeOffsetPos(bldg, pawn,  0.10f - 0.02f * rep, -0.02f + 0.05f * rep, y);
                    else if (rot == Rot4.South)
                        drawLoc = SafeOffsetPos(bldg, pawn, -0.10f + 0.02f * rep, -0.02f + 0.05f * rep, y);
                    else if (rot == Rot4.East)
                        drawLoc = SafeOffsetPos(bldg, pawn, 0f, -0.16f + 0.04f * rep, y);
                    else
                        drawLoc = SafeOffsetPos(bldg, pawn, 0f,  0.16f - 0.04f * rep, y);
                    break;
                }

                case GymAnimKind.Treadmill:
                {
                    float stride = Mathf.Sin(t * 11.2f);
                    float bounce = Mathf.Abs(stride);
                    if (rot == Rot4.North)
                        drawLoc = SafeOffsetPos(bldg, pawn,  0.055f * stride, -0.25f + 0.14f * bounce, y);
                    else if (rot == Rot4.South)
                        drawLoc = SafeOffsetPos(bldg, pawn, -0.055f * stride,  0.25f - 0.14f * bounce, y);
                    else if (rot == Rot4.East)
                        drawLoc = SafeOffsetPos(bldg, pawn, -0.22f + 0.04f * stride, -0.16f + 0.15f * bounce, y);
                    else
                        drawLoc = SafeOffsetPos(bldg, pawn,  0.22f - 0.04f * stride, -0.16f + 0.15f * bounce, y);
                    break;
                }

                case GymAnimKind.CableCrossover:
                {
                    float rep = HumanRepCurve(t, 2.15f, 0.28f, 0.18f, 0.42f);
                    if (rot == Rot4.North)
                        drawLoc = SafeOffsetPos(bldg, pawn, 0f, -0.18f - 0.16f * rep, y);
                    else if (rot == Rot4.South)
                        drawLoc = SafeOffsetPos(bldg, pawn, 0f,  0.18f + 0.16f * rep, y);
                    else if (rot == Rot4.East)
                        drawLoc = SafeOffsetPos(bldg, pawn, -0.16f - 0.16f * rep, 0f, y);
                    else
                        drawLoc = SafeOffsetPos(bldg, pawn,  0.16f + 0.16f * rep, 0f, y);
                    break;
                }

                case GymAnimKind.IceBath:
                {
                    float shiver = Mathf.Sin(t * 34f) * 0.024f;
                    float breath = Mathf.Sin(t * 1.4f) * 0.02f;
                    if (rot == Rot4.North)
                        drawLoc = SafeOffsetPos(bldg, pawn, shiver, -0.22f + breath, y);
                    else if (rot == Rot4.South)
                        drawLoc = SafeOffsetPos(bldg, pawn, shiver,  0.22f - breath, y);
                    else if (rot == Rot4.East)
                        drawLoc = SafeOffsetPos(bldg, pawn,  0.42f + shiver, -0.15f + breath, y);
                    else
                        drawLoc = SafeOffsetPos(bldg, pawn, -0.42f + shiver, -0.15f + breath, y);
                    break;
                }

                // ================= SQUARE & STANDING MACHINES (TRUE 4-DIRECTION N / E / S / W!) =================

                case GymAnimKind.DumbbellRack:
                {
                    float leftCurl = HumanRepCurve(t, 2.0f, 0.30f, 0.14f, 0.42f);
                    float rightCurl = HumanRepCurve(t + 1.0f, 2.0f, 0.30f, 0.14f, 0.42f);
                    float sway = (rightCurl - leftCurl) * 0.065f;
                    float heave = Mathf.Max(leftCurl, rightCurl) * 0.065f;
                    if (rot == Rot4.North)
                        drawLoc = SafeOffsetPos(bldg, pawn, sway, -0.82f + heave, y);
                    else if (rot == Rot4.South)
                        drawLoc = SafeOffsetPos(bldg, pawn, sway,  0.76f - heave, y);
                    else if (rot == Rot4.East)
                        drawLoc = SafeOffsetPos(bldg, pawn, -0.78f + heave, sway, y);
                    else
                        drawLoc = SafeOffsetPos(bldg, pawn,  0.78f - heave, sway, y);
                    break;
                }
                case GymAnimKind.SquatRack:
                {
                    float depth = HumanRepCurve(t, 2.70f, 0.42f, 0.14f, 0.30f);
                    drawLoc = SafeOffsetPos(bldg, pawn, 0f, -0.06f - 0.34f * depth, y);
                    break;
                }
                case GymAnimKind.Deadlift:
                {
                    float pull = DeadliftCurve(t, 2.75f);
                    float hinge = 1f - pull;
                    drawLoc = SafeOffsetPos(bldg, pawn, 0f, 0.14f - 0.18f * hinge + 0.14f * pull, y);
                    break;
                }
                case GymAnimKind.PullUpTower:
                {
                    float rep = HumanRepCurve(t, 2.20f, 0.30f, 0.16f, 0.40f);
                    drawLoc = SafeOffsetPos(bldg, pawn, 0f, -0.26f + 0.48f * rep, y + 0.02f);
                    break;
                }
                case GymAnimKind.LegPress:
                {
                    float rep = HumanRepCurve(t, 2.45f, 0.30f, 0.15f, 0.42f);
                    if (rot == Rot4.North)
                        drawLoc = SafeOffsetPos(bldg, pawn, 0f, -0.62f - 0.055f * rep, y);
                    else if (rot == Rot4.South)
                        drawLoc = SafeOffsetPos(bldg, pawn, 0f,  0.62f + 0.055f * rep, y);
                    else if (rot == Rot4.East)
                        drawLoc = SafeOffsetPos(bldg, pawn, -0.62f - 0.055f * rep, 0f, y);
                    else
                        drawLoc = SafeOffsetPos(bldg, pawn,  0.62f + 0.055f * rep, 0f, y);
                    break;
                }
                case GymAnimKind.PreacherCurl:
                {
                    float rep = HumanRepCurve(t, 2.15f, 0.30f, 0.16f, 0.42f);
                    if (rot == Rot4.North)
                        drawLoc = SafeOffsetPos(bldg, pawn, 0f, -0.44f + 0.06f * rep, y);
                    else if (rot == Rot4.South)
                        drawLoc = SafeOffsetPos(bldg, pawn, 0f,  0.44f - 0.06f * rep, y);
                    else if (rot == Rot4.East)
                        drawLoc = SafeOffsetPos(bldg, pawn, -0.44f + 0.06f * rep, 0f, y);
                    else
                        drawLoc = SafeOffsetPos(bldg, pawn,  0.44f - 0.06f * rep, 0f, y);
                    break;
                }
                case GymAnimKind.PunchingBag:
                {
                    EvalBoxingCombo(t, out float lunge, out float sideSign, out _, out _, out float footBounce);
                    float weave = 0.025f * Mathf.Sin(t * 4.2f);
                    if (rot == Rot4.North)
                        drawLoc = SafeOffsetPos(bldg, pawn,  0.14f + 0.08f * sideSign * lunge + weave, -0.78f + 0.26f * lunge + 0.04f * footBounce, y);
                    else if (rot == Rot4.South)
                        drawLoc = SafeOffsetPos(bldg, pawn, -0.14f - 0.08f * sideSign * lunge + weave,  0.76f - 0.26f * lunge + 0.04f * footBounce, y);
                    else if (rot == Rot4.East)
                        drawLoc = SafeOffsetPos(bldg, pawn, -0.78f + 0.26f * lunge, -0.04f + 0.08f * sideSign * lunge + 0.04f * footBounce, y);
                    else
                        drawLoc = SafeOffsetPos(bldg, pawn,  0.78f - 0.26f * lunge, -0.04f - 0.08f * sideSign * lunge + 0.04f * footBounce, y);
                    break;
                }
                case GymAnimKind.Sauna:
                {
                    float breath = Mathf.Sin(t * 1.35f) * 0.032f;
                    drawLoc = SafeOffsetPos(bldg, pawn, -0.22f * sqSign, 0.38f + breath, y);
                    break;
                }

                // ================= v1.1 ERAS OF IRON (CALISTHENICS, TRIBAL STRONGMAN, SPACER) =================
                case GymAnimKind.CalisthenicsSpot:
                {
                    int phase = GetCalisthenicsPhase(t);
                    if (phase == 0)
                    {
                        float rep = HumanRepCurve(t, 1.55f, 0.30f, 0.14f, 0.42f);
                        drawLoc = SafeOffsetPos(bldg, pawn, 0f, -0.06f + 0.13f * rep, y);
                    }
                    else if (phase == 1)
                    {
                        float rep = HumanRepCurve(t, 1.75f, 0.30f, 0.14f, 0.42f);
                        drawLoc = SafeOffsetPos(bldg, pawn, 0.14f - 0.16f * rep, -0.04f + 0.14f * rep, y);
                    }
                    else if (phase == 2)
                    {
                        float depth = HumanRepCurve(t, 1.95f, 0.38f, 0.14f, 0.34f);
                        drawLoc = SafeOffsetPos(bldg, pawn, 0f, 0.04f - 0.26f * depth, y);
                    }
                    else
                    {
                        EvalBoxingCombo(t, out float lunge, out float sideSign, out _, out _, out float footBounce);
                        drawLoc = SafeOffsetPos(bldg, pawn, 0.14f * sideSign * lunge + 0.04f * Mathf.Sin(t * 3.8f), 0.14f * lunge + 0.04f * footBounce, y);
                    }
                    break;
                }
                case GymAnimKind.AtlasStone:
                {
                    float pull = DeadliftCurve(t, 2.85f);
                    float hinge = 1f - pull;
                    float shift = -0.14f * hinge + 0.18f * pull;
                    if (rot == Rot4.North)
                        drawLoc = SafeOffsetPos(bldg, pawn, 0f, -0.54f + shift, y);
                    else if (rot == Rot4.South)
                        drawLoc = SafeOffsetPos(bldg, pawn, 0f,  0.54f - shift, y);
                    else if (rot == Rot4.East)
                        drawLoc = SafeOffsetPos(bldg, pawn, -0.54f + shift, 0f, y);
                    else
                        drawLoc = SafeOffsetPos(bldg, pawn,  0.54f - shift, 0f, y);
                    break;
                }
                case GymAnimKind.LogPress:
                {
                    float rep = HumanRepCurve(t, 2.40f, 0.28f, 0.16f, 0.42f);
                    if (rot == Rot4.North)
                        drawLoc = SafeOffsetPos(bldg, pawn, 0f, -0.54f + 0.10f * rep, y);
                    else if (rot == Rot4.South)
                        drawLoc = SafeOffsetPos(bldg, pawn, 0f,  0.54f - 0.10f * rep, y);
                    else if (rot == Rot4.East)
                        drawLoc = SafeOffsetPos(bldg, pawn, -0.52f + 0.08f * rep, 0f, y);
                    else
                        drawLoc = SafeOffsetPos(bldg, pawn,  0.52f - 0.08f * rep, 0f, y);
                    break;
                }
                case GymAnimKind.TimberPullUp:
                {
                    float rep = HumanRepCurve(t, 2.25f, 0.30f, 0.16f, 0.40f);
                    drawLoc = SafeOffsetPos(bldg, pawn, 0f, -0.22f + 0.46f * rep, y + 0.02f);
                    break;
                }
                case GymAnimKind.BurlapSandbag:
                {
                    EvalBoxingCombo(t, out float lunge, out float sideSign, out _, out _, out float footBounce);
                    float weave = 0.025f * Mathf.Sin(t * 4.2f);
                    if (rot == Rot4.North)
                        drawLoc = SafeOffsetPos(bldg, pawn,  0.24f + 0.08f * sideSign * lunge + weave, -0.78f + 0.25f * lunge + 0.04f * footBounce, y);
                    else if (rot == Rot4.South)
                        drawLoc = SafeOffsetPos(bldg, pawn, -0.24f - 0.08f * sideSign * lunge + weave,  0.76f - 0.25f * lunge + 0.04f * footBounce, y);
                    else if (rot == Rot4.East)
                        drawLoc = SafeOffsetPos(bldg, pawn, -0.78f + 0.25f * lunge, -0.06f + 0.08f * sideSign * lunge + 0.04f * footBounce, y);
                    else
                        drawLoc = SafeOffsetPos(bldg, pawn,  0.78f - 0.25f * lunge, -0.06f - 0.08f * sideSign * lunge + 0.04f * footBounce, y);
                    break;
                }
                case GymAnimKind.GravityChamber:
                {
                    int phase = GetGravityPhase(t);
                    float tierShake = 1f + eq.GravityTier * 0.45f;
                    if (phase == 0)
                    {
                        float rep = HumanRepCurve(t, 1.70f, 0.30f, 0.14f, 0.42f);
                        float vib = rep < 0.25f ? Mathf.Sin(t * 44f) * 0.012f * tierShake : 0f;
                        drawLoc = SafeOffsetPos(bldg, pawn, vib, -0.06f + 0.14f * rep, y + 0.03f);
                    }
                    else if (phase == 1)
                    {
                        float depth = HumanRepCurve(t, 2.30f, 0.40f, 0.15f, 0.32f);
                        float vibrate = depth > 0.78f ? Mathf.Sin(t * 42f) * 0.014f * tierShake : 0f;
                        drawLoc = SafeOffsetPos(bldg, pawn, vibrate, 0.08f - 0.30f * depth, y + 0.03f);
                    }
                    else
                    {
                        EvalBoxingCombo(t, out float lunge, out float sideSign, out _, out _, out float footBounce);
                        drawLoc = SafeOffsetPos(bldg, pawn, 0.16f * sideSign * lunge, 0.16f * lunge + 0.04f * footBounce, y + 0.03f);
                    }
                    break;
                }
                case GymAnimKind.CryoRecoveryPod:
                {
                    float breath = Mathf.Sin(t * 1.15f) * 0.018f;
                    if (rot == Rot4.North || rot == Rot4.South)
                        drawLoc = SafeOffsetPos(bldg, pawn, 0f, -0.14f + breath, y);
                    else if (rot == Rot4.East)
                        drawLoc = SafeOffsetPos(bldg, pawn, -0.14f + breath, 0f, y);
                    else
                        drawLoc = SafeOffsetPos(bldg, pawn,  0.14f + breath, 0f, y);
                    break;
                }
            }
        }

        private static void ApplySpotterPositionAndFacing(Building bldg, Pawn spotter, GymAnimKind kind, Pawn lifter, ref Vector3 drawLoc, ref Rot4? rotOverride)
        {
            Rot4 rot = bldg.Rotation;
            float t = GetAnimTime(lifter.thingIDNumber);
            float y = drawLoc.y + 0.05f;
            rotOverride = GetSpotterFacing(bldg, kind);

            switch (kind)
            {
                case GymAnimKind.BenchPress:
                {
                    float rep = HumanRepCurve(t, 2.35f, 0.28f, 0.15f, 0.43f);
                    float ready = 1f - rep;
                    if (rot == Rot4.North)
                        drawLoc = SafeOffsetPos(bldg, spotter, -0.84f + 0.09f * ready, -0.04f, y);
                    else if (rot == Rot4.South)
                        drawLoc = SafeOffsetPos(bldg, spotter,  0.84f - 0.09f * ready, -0.04f, y);
                    else if (rot == Rot4.East)
                        drawLoc = SafeOffsetPos(bldg, spotter, 0f,  0.92f - 0.09f * ready, y);
                    else
                        drawLoc = SafeOffsetPos(bldg, spotter, 0f, -0.92f + 0.09f * ready, y);
                    break;
                }
                case GymAnimKind.InclinePress:
                {
                    float rep = HumanRepCurve(t, 2.25f, 0.28f, 0.14f, 0.44f);
                    float ready = 1f - rep;
                    if (rot == Rot4.North)
                        drawLoc = SafeOffsetPos(bldg, spotter, -0.78f + 0.08f * ready, 0.18f - 0.04f * ready, y);
                    else if (rot == Rot4.South)
                        drawLoc = SafeOffsetPos(bldg, spotter,  0.78f - 0.08f * ready, 0.18f - 0.04f * ready, y);
                    else if (rot == Rot4.East)
                        drawLoc = SafeOffsetPos(bldg, spotter, 0f,  0.94f - 0.08f * ready, y);
                    else
                        drawLoc = SafeOffsetPos(bldg, spotter, 0f, -0.94f + 0.08f * ready, y);
                    break;
                }
                case GymAnimKind.SquatRack:
                {
                    float depth = HumanRepCurve(t, 2.70f, 0.42f, 0.14f, 0.30f);
                    float sqSign = (rot == Rot4.South || rot == Rot4.West) ? -1f : 1f;
                    drawLoc = SafeOffsetPos(bldg, spotter, 1.08f * sqSign, -0.08f - 0.16f * depth, y);
                    break;
                }
                case GymAnimKind.Deadlift:
                {
                    float pull = DeadliftCurve(t, 2.75f);
                    float sqSign = (rot == Rot4.South || rot == Rot4.West) ? -1f : 1f;
                    float hype = pull > 0.85f ? Mathf.Abs(Mathf.Sin(t * 14f)) * 0.05f : 0f;
                    drawLoc = SafeOffsetPos(bldg, spotter, 1.06f * sqSign, 0.08f + hype, y);
                    break;
                }
            }
        }

        // === PART 1B: LIVE 60 FPS BODY ANGLE / LYING / CRUNCH / HINGE (PawnRenderTree.GetRootTPRS Postfix) ===
        // Unity XZ plane (Y-up): AngleAxis(-90, Y) puts HEAD on LEFT (-X), AngleAxis(+90, Y) puts HEAD on RIGHT (+X).
        public static bool TryGetPawnBodyAngle(Pawn pawn, out float angle)
        {
            angle = 0f;

            // Subtle attentive spotting lean synced to the lifter's bar phase!
            if (TryGetSpottedMachine(pawn, out Building spotBldg, out CompGymEquipment spotEq, out Pawn lifter))
            {
                Rot4 sRot = spotBldg.Rotation;
                float lt = GetAnimTime(lifter.thingIDNumber);
                if (spotEq.Props.animKind == GymAnimKind.BenchPress || spotEq.Props.animKind == GymAnimKind.InclinePress)
                {
                    float rep = HumanRepCurve(lt, spotEq.Props.animKind == GymAnimKind.BenchPress ? 2.35f : 2.25f, 0.28f, 0.15f, 0.43f);
                    if (sRot == Rot4.North) { angle =  12f * (1f - rep); return true; }
                    if (sRot == Rot4.South) { angle = -12f * (1f - rep); return true; }
                    return false;
                }
                if (spotEq.Props.animKind == GymAnimKind.SquatRack)
                {
                    float depth = HumanRepCurve(lt, 2.70f, 0.42f, 0.14f, 0.30f);
                    float sqSign = (sRot == Rot4.South || sRot == Rot4.West) ? -1f : 1f;
                    angle = -10f * sqSign * depth;
                    return true;
                }
                return false;
            }

            if (!TryGetActiveMachine(pawn, out Building bldg, out CompGymEquipment eq)) return false;

            float t = GetAnimTime(pawn.thingIDNumber);
            Rot4 rot = bldg.Rotation;

            switch (eq.Props.animKind)
            {
                case GymAnimKind.AbBench:
                {
                    float rep = HumanRepCurve(t, 1.90f, 0.30f, 0.14f, 0.42f);
                    if (rot == Rot4.North) { angle =  78f - 50f * rep; return true; }
                    if (rot == Rot4.South) { angle = -78f + 50f * rep; return true; }
                    if (rot == Rot4.West)  { angle = 180f; return true; } // Vertical reversed: rollers BOTTOM, head TOP!
                    return false;
                }

                case GymAnimKind.TBarRow:
                {
                    float rep = HumanRepCurve(t, 1.95f, 0.26f, 0.16f, 0.44f);
                    if (rot == Rot4.North) { angle = -22f + 18f * rep; return true; }
                    if (rot == Rot4.South) { angle =  22f - 18f * rep; return true; }
                    return false;
                }

                case GymAnimKind.LatPulldown:
                {
                    float rep = HumanRepCurve(t, 2.25f, 0.28f, 0.16f, 0.43f);
                    if (rot == Rot4.East) { angle = -14f * rep; return true; }
                    if (rot == Rot4.West) { angle =  14f * rep; return true; }
                    return false;
                }

                case GymAnimKind.BenchPress:
                {
                    float rep = HumanRepCurve(t, 2.35f, 0.28f, 0.15f, 0.43f);
                    if (rot == Rot4.North) { angle = -90f + 3f * rep; return true; } // Head LEFT under bar
                    if (rot == Rot4.South) { angle =  90f - 3f * rep; return true; } // Head RIGHT under bar
                    if (rot == Rot4.West)  { angle = 180f; return true; }            // Head BOTTOM under bar!
                    return false; // East vertical: head TOP under bar!
                }

                case GymAnimKind.InclinePress:
                {
                    float rep = HumanRepCurve(t, 2.25f, 0.28f, 0.14f, 0.44f);
                    if (rot == Rot4.North) { angle = -56f + 5f * rep; return true; }
                    if (rot == Rot4.South) { angle =  56f - 5f * rep; return true; }
                    if (rot == Rot4.West)  { angle = 180f; return true; }            // Head BOTTOM under bar!
                    return false;
                }

                case GymAnimKind.IceBath:
                {
                    if (rot == Rot4.East)  { angle = -90f; return true; } // Lying horizontal, head LEFT toward chiller
                    if (rot == Rot4.West)  { angle =  90f; return true; } // Lying horizontal, head RIGHT toward chiller
                    if (rot == Rot4.South) { angle = 180f; return true; } // Lying vertical, head BOTTOM toward chiller
                    return false;
                }

                case GymAnimKind.SquatRack:
                {
                    float depth = HumanRepCurve(t, 2.70f, 0.42f, 0.14f, 0.30f);
                    angle = 5f * depth * Mathf.Sin(t * 1.5f);
                    return true;
                }

                case GymAnimKind.Deadlift:
                {
                    float pull = DeadliftCurve(t, 2.75f);
                    float sign = (rot == Rot4.South || rot == Rot4.West) ? -1f : 1f;
                    angle = 16f * sign * (1f - pull);
                    return true;
                }

                case GymAnimKind.DumbbellRack:
                {
                    float leftCurl = HumanRepCurve(t, 2.0f, 0.30f, 0.14f, 0.42f);
                    float rightCurl = HumanRepCurve(t + 1.0f, 2.0f, 0.30f, 0.14f, 0.42f);
                    angle = 11f * (rightCurl - leftCurl);
                    return true;
                }

                case GymAnimKind.PreacherCurl:
                {
                    float rep = HumanRepCurve(t, 2.15f, 0.30f, 0.16f, 0.42f);
                    angle = 7f - 6f * rep;
                    return true;
                }

                case GymAnimKind.PunchingBag:
                {
                    EvalBoxingCombo(t, out float lunge, out float sideSign, out _, out _, out _);
                    angle = 22f * sideSign * lunge;
                    return true;
                }

                case GymAnimKind.Treadmill:
                {
                    angle = 7.5f * Mathf.Sin(t * 11.2f);
                    return true;
                }

                // v1.1 Eras of Iron Body Angles
                case GymAnimKind.CalisthenicsSpot:
                {
                    int phase = GetCalisthenicsPhase(t);
                    if (phase == 0) // Push-ups (prone horizontal, pitching slightly as arms press up!)
                    {
                        float rep = HumanRepCurve(t, 1.55f, 0.30f, 0.14f, 0.42f);
                        angle = -86f + 14f * rep;
                        return true;
                    }
                    if (phase == 1) // Sit-ups (supine crunch!)
                    {
                        float rep = HumanRepCurve(t, 1.75f, 0.30f, 0.14f, 0.42f);
                        angle = 74f - 46f * rep;
                        return true;
                    }
                    if (phase == 3) // Shadowboxing weave
                    {
                        EvalBoxingCombo(t, out float lunge, out float sideSign, out _, out _, out _);
                        angle = 20f * sideSign * lunge;
                        return true;
                    }
                    return false;
                }
                case GymAnimKind.AtlasStone:
                {
                    float pull = DeadliftCurve(t, 2.85f);
                    angle = 18f * (1f - pull) - 6f * pull;
                    return true;
                }
                case GymAnimKind.LogPress:
                {
                    float rep = HumanRepCurve(t, 2.40f, 0.28f, 0.16f, 0.42f);
                    angle = -7f * rep;
                    return true;
                }
                case GymAnimKind.BurlapSandbag:
                {
                    EvalBoxingCombo(t, out float lunge, out float sideSign, out _, out _, out _);
                    angle = 22f * sideSign * lunge;
                    return true;
                }
                case GymAnimKind.GravityChamber:
                {
                    int phase = GetGravityPhase(t);
                    if (phase == 0) // High-G Push-Ups
                    {
                        float rep = HumanRepCurve(t, 1.70f, 0.30f, 0.14f, 0.42f);
                        angle = -86f + 13f * rep;
                        return true;
                    }
                    if (phase == 1) // High-G Squats
                    {
                        float depth = HumanRepCurve(t, 2.30f, 0.40f, 0.15f, 0.32f);
                        angle = 6f * depth * Mathf.Sin(t * 2.2f);
                        return true;
                    }
                    EvalBoxingCombo(t, out float lunge, out float sideSign, out _, out _, out _);
                    angle = 22f * sideSign * lunge;
                    return true;
                }
                case GymAnimKind.CryoRecoveryPod:
                {
                    if (rot == Rot4.East) { angle =  90f; return true; }
                    if (rot == Rot4.West) { angle = -90f; return true; }
                    return false;
                }

                default:
                    return false;
            }
        }

        // === PART 1C: LIVE ATHLETIC SQUASH, STRETCH & CRUNCH SCALE (PawnRenderTree.GetRootTPRS Postfix) ===
        public static bool ApplyPawnAnimScale(Pawn pawn, ref Vector3 scale)
        {
            if (!TryGetActiveMachine(pawn, out Building bldg, out CompGymEquipment eq)) return false;
            float t = GetAnimTime(pawn.thingIDNumber);

            switch (eq.Props.animKind)
            {
                case GymAnimKind.AbBench:
                {
                    float rep = HumanRepCurve(t, 1.90f, 0.30f, 0.14f, 0.42f);
                    scale.z *= 1.03f - 0.16f * rep; // Torso visibly compresses into crunch!
                    scale.x *= 1.00f + 0.07f * rep;
                    return true;
                }
                case GymAnimKind.SquatRack:
                {
                    float depth = HumanRepCurve(t, 2.70f, 0.42f, 0.14f, 0.30f);
                    scale.z *= 1f - 0.17f * depth;
                    scale.x *= 1f + 0.10f * depth;
                    return true;
                }
                case GymAnimKind.Deadlift:
                {
                    float pull = DeadliftCurve(t, 2.75f);
                    scale.z *= 0.93f + 0.12f * pull;
                    scale.x *= 1.04f - 0.03f * pull;
                    return true;
                }
                case GymAnimKind.BenchPress:
                case GymAnimKind.InclinePress:
                {
                    float rep = HumanRepCurve(t, eq.Props.animKind == GymAnimKind.BenchPress ? 2.35f : 2.25f, 0.28f, 0.15f, 0.43f);
                    scale.x *= 1f + 0.08f * rep;
                    return true;
                }
                case GymAnimKind.CableCrossover:
                case GymAnimKind.LatPulldown:
                case GymAnimKind.TBarRow:
                {
                    float rep = HumanRepCurve(t, eq.Props.animKind == GymAnimKind.TBarRow ? 1.95f : 2.15f, 0.28f, 0.16f, 0.42f);
                    scale.x *= 1f + 0.12f * rep;
                    return true;
                }
                case GymAnimKind.LegExtension:
                {
                    float rep = HumanRepCurve(t, 2.05f, 0.28f, 0.16f, 0.42f);
                    scale.z *= 1f + 0.05f * rep;
                    return true;
                }
                case GymAnimKind.PullUpTower:
                {
                    float rep = HumanRepCurve(t, 2.20f, 0.30f, 0.16f, 0.40f);
                    scale.x *= 1f + 0.10f * rep;
                    scale.z *= 0.96f + 0.09f * rep;
                    return true;
                }
                case GymAnimKind.DumbbellRack:
                {
                    float l = HumanRepCurve(t, 2.0f, 0.30f, 0.14f, 0.42f);
                    float r = HumanRepCurve(t + 1.0f, 2.0f, 0.30f, 0.14f, 0.42f);
                    scale.x *= 1f + 0.06f * Mathf.Max(l, r);
                    return true;
                }
                case GymAnimKind.Treadmill:
                {
                    float bounce = Mathf.Abs(Mathf.Sin(t * 11.2f));
                    scale.z *= 0.96f + 0.07f * bounce;
                    scale.x *= 1.03f - 0.04f * bounce;
                    return true;
                }
                case GymAnimKind.PunchingBag:
                case GymAnimKind.BurlapSandbag:
                {
                    EvalBoxingCombo(t, out float lunge, out _, out _, out _, out _);
                    scale.z *= 1f + 0.06f * lunge;
                    scale.x *= 1f + 0.05f * lunge;
                    return true;
                }
                case GymAnimKind.CalisthenicsSpot:
                {
                    int phase = GetCalisthenicsPhase(t);
                    if (phase == 0) // Push-ups chest/shoulder pump
                    {
                        float rep = HumanRepCurve(t, 1.55f, 0.30f, 0.14f, 0.42f);
                        scale.x *= 1f + 0.08f * rep;
                        return true;
                    }
                    if (phase == 1) // Sit-ups crunch
                    {
                        float rep = HumanRepCurve(t, 1.75f, 0.30f, 0.14f, 0.42f);
                        scale.z *= 1.02f - 0.15f * rep;
                        scale.x *= 1f + 0.06f * rep;
                        return true;
                    }
                    if (phase == 2) // Bodyweight squats
                    {
                        float depth = HumanRepCurve(t, 1.95f, 0.38f, 0.14f, 0.34f);
                        scale.z *= 1f - 0.16f * depth;
                        scale.x *= 1f + 0.09f * depth;
                        return true;
                    }
                    return false;
                }
                case GymAnimKind.AtlasStone:
                {
                    float pull = DeadliftCurve(t, 2.85f);
                    scale.z *= 0.90f + 0.14f * pull;
                    scale.x *= 1.08f - 0.03f * pull;
                    return true;
                }
                case GymAnimKind.LogPress:
                {
                    float rep = HumanRepCurve(t, 2.40f, 0.28f, 0.16f, 0.42f);
                    scale.z *= 0.97f + 0.09f * rep;
                    scale.x *= 1f + 0.09f * rep;
                    return true;
                }
                case GymAnimKind.TimberPullUp:
                {
                    float rep = HumanRepCurve(t, 2.25f, 0.30f, 0.16f, 0.40f);
                    scale.x *= 1f + 0.10f * rep;
                    scale.z *= 0.96f + 0.09f * rep;
                    return true;
                }
                case GymAnimKind.GravityChamber:
                {
                    // Visibly compressed under intense simulated High-G gravity (2G / 5G / 10G)!
                    int phase = GetGravityPhase(t);
                    if (phase == 0)
                    {
                        float rep = HumanRepCurve(t, 1.70f, 0.30f, 0.14f, 0.42f);
                        scale.x *= 1f + 0.10f * rep;
                        return true;
                    }
                    if (phase == 1)
                    {
                        float depth = HumanRepCurve(t, 2.30f, 0.40f, 0.15f, 0.32f);
                        scale.z *= 1f - 0.21f * depth;
                        scale.x *= 1f + 0.13f * depth;
                        return true;
                    }
                    EvalBoxingCombo(t, out float lunge, out _, out _, out _, out _);
                    scale.z *= 1f + 0.06f * lunge;
                    scale.x *= 1f + 0.06f * lunge;
                    return true;
                }
                default:
                    return false;
            }
        }

        // === PART 2: EXPLICIT PER-DIRECTION MOVING EQUIPMENT OVERLAYS (CompGymEquipment.PostDraw) ===
        // Zero duplicate barbells: only draw bars where _Active hid the static bar, or clean handles/cables/rollers/belts!
        public static void DrawAnimatedEquipmentOverlay(Building building, CompGymEquipment eq, Pawn activeUser)
        {
            if (activeUser == null || building == null) return;
            float t = GetAnimTime(activeUser.thingIDNumber);
            Rot4 rot = building.Rotation;
            float sqSign = (rot == Rot4.South || rot == Rot4.West) ? -1f : 1f;
            float altOver = AltitudeLayer.PawnState.AltitudeFor() + 0.08f;
            float altMid  = AltitudeLayer.BuildingOnTop.AltitudeFor() + 0.03f;

            switch (eq.Props.animKind)
            {
                // ---- T-BAR ROW: NO fake barbell! Crisp steel V-handle pulling straight toward the colonist's chest! ----
                case GymAnimKind.TBarRow:
                {
                    float rep = HumanRepCurve(t, 1.95f, 0.26f, 0.16f, 0.44f);
                    if (rot == Rot4.North)
                    {
                        // Pulls RIGHT (+X) from (-0.05 -> +0.34) toward colonist's chest!
                        float hx = 0.14f + 0.28f * rep;
                        float hz = 0.00f + 0.06f * rep;
                        DrawWorldCable(building, -0.42f, 0.00f, hx, hz, altOver - 0.01f, 0.055f, MatSteelMid);
                        DrawWorldBoxOutlined(building, hx, hz, altOver, 0.10f, 0.34f, MatSteelBright);
                    }
                    else if (rot == Rot4.South)
                    {
                        // Pulls LEFT (-X) from (+0.05 -> -0.34) toward colonist's chest!
                        float hx = -0.14f - 0.28f * rep;
                        float hz = 0.00f + 0.06f * rep;
                        DrawWorldCable(building, 0.42f, 0.00f, hx, hz, altOver - 0.01f, 0.055f, MatSteelMid);
                        DrawWorldBoxOutlined(building, hx, hz, altOver, 0.10f, 0.34f, MatSteelBright);
                    }
                    else if (rot == Rot4.East)
                    {
                        float hz = -0.14f - 0.30f * rep;
                        DrawWorldCable(building, 0f, 0.65f, 0f, hz, altOver - 0.01f, 0.055f, MatSteelMid);
                        DrawWorldBoxOutlined(building, 0f, hz, altOver, 0.36f, 0.10f, MatSteelBright);
                    }
                    else
                    {
                        float hz = 0.14f + 0.30f * rep;
                        DrawWorldCable(building, 0f, -0.65f, 0f, hz, altOver - 0.01f, 0.055f, MatSteelMid);
                        DrawWorldBoxOutlined(building, 0f, hz, altOver, 0.36f, 0.10f, MatSteelBright);
                    }
                    break;
                }

                // ---- LEG EXTENSION: Clean ankle foam roller swinging forward + rear weight stack rising ----
                case GymAnimKind.LegExtension:
                {
                    float rep = HumanRepCurve(t, 2.05f, 0.28f, 0.16f, 0.42f);
                    float s = 1f + 0.18f * rep;
                    if (rot == Rot4.North)
                    {
                        DrawWorldBoxOutlined(building, 0f, 0.56f + 0.28f * rep, altMid + 0.02f, 0.46f, 0.16f, MatSteelDark);
                        DrawWorldBoxOutlined(building, 0f, -0.86f - 0.26f * rep, altOver, 0.62f * s, 0.15f * s, MatFoamPad);
                    }
                    else if (rot == Rot4.South)
                    {
                        DrawWorldBoxOutlined(building, 0f, -0.56f - 0.28f * rep, altMid + 0.02f, 0.46f, 0.16f, MatSteelDark);
                        DrawWorldBoxOutlined(building, 0f,  0.86f + 0.26f * rep, altOver, 0.62f * s, 0.15f * s, MatFoamPad);
                    }
                    else if (rot == Rot4.East)
                    {
                        DrawWorldBoxOutlined(building, -0.68f, -0.22f + 0.36f * rep, altMid + 0.02f, 0.24f, 0.16f, MatSteelDark);
                        DrawWorldCable(building, 0.42f, -0.42f, 0.56f + 0.26f * rep, -0.46f + 0.26f * rep, altOver - 0.01f, 0.05f, MatSteelMid);
                        DrawWorldBoxOutlined(building, 0.56f + 0.26f * rep, -0.46f + 0.26f * rep, altOver, 0.16f * s, 0.30f * s, MatFoamPad);
                    }
                    else
                    {
                        DrawWorldBoxOutlined(building, 0.68f, -0.22f + 0.36f * rep, altMid + 0.02f, 0.24f, 0.16f, MatSteelDark);
                        DrawWorldCable(building, -0.42f, -0.42f, -0.56f - 0.26f * rep, -0.46f + 0.26f * rep, altOver - 0.01f, 0.05f, MatSteelMid);
                        DrawWorldBoxOutlined(building, -0.56f - 0.26f * rep, -0.46f + 0.26f * rep, altOver, 0.16f * s, 0.30f * s, MatFoamPad);
                    }
                    break;
                }

                // ---- LAT PULLDOWN (static bar hidden by _Active!): Taut cable + wide chrome lat bar pulling straight down ----
                case GymAnimKind.LatPulldown:
                {
                    float rep = HumanRepCurve(t, 2.25f, 0.28f, 0.16f, 0.43f);
                    if (rot == Rot4.North)
                    {
                        float barZ = 0.02f - 0.54f * rep;
                        float s = 1.18f - 0.14f * rep;
                        DrawWorldBoxOutlined(building, 0f, 0.44f + 0.32f * rep, altMid + 0.02f, 0.42f, 0.16f, MatSteelDark);
                        DrawWorldCable(building, 0f, 0.40f, 0f, barZ, altOver - 0.01f, 0.036f, MatCable);
                        DrawWorldBoxOutlined(building, 0f, barZ, altOver, 0.98f * s, 0.08f * s, MatSteelBright);
                        DrawWorldBoxOutlined(building, -0.44f * s, barZ - 0.02f, altOver + 0.01f, 0.18f * s, 0.09f * s, MatFoamPad);
                        DrawWorldBoxOutlined(building,  0.44f * s, barZ - 0.02f, altOver + 0.01f, 0.18f * s, 0.09f * s, MatFoamPad);
                    }
                    else if (rot == Rot4.South)
                    {
                        float barZ = -0.02f + 0.54f * rep;
                        float s = 1.18f - 0.14f * rep;
                        DrawWorldBoxOutlined(building, 0f, -0.44f - 0.32f * rep, altMid + 0.02f, 0.42f, 0.16f, MatSteelDark);
                        DrawWorldCable(building, 0f, -0.40f, 0f, barZ, altOver - 0.01f, 0.036f, MatCable);
                        DrawWorldBoxOutlined(building, 0f, barZ, altOver, 0.98f * s, 0.08f * s, MatSteelBright);
                        DrawWorldBoxOutlined(building, -0.44f * s, barZ + 0.02f, altOver + 0.01f, 0.18f * s, 0.09f * s, MatFoamPad);
                        DrawWorldBoxOutlined(building,  0.44f * s, barZ + 0.02f, altOver + 0.01f, 0.18f * s, 0.09f * s, MatFoamPad);
                    }
                    else if (rot == Rot4.East)
                    {
                        // Side view: pulley at (-0.38, +0.52), lat bar pulls straight DOWN from +0.36 to -0.06 right to chest!
                        float barZ = 0.36f - 0.42f * rep;
                        DrawWorldCable(building, -0.38f, 0.54f, -0.38f, barZ, altOver - 0.01f, 0.036f, MatCable);
                        DrawWorldBoxOutlined(building, -0.38f, barZ, altOver, 0.54f, 0.08f, MatSteelBright);
                        DrawWorldBoxOutlined(building, -0.60f, barZ - 0.02f, altOver + 0.01f, 0.14f, 0.09f, MatFoamPad);
                        DrawWorldBoxOutlined(building, -0.16f, barZ - 0.02f, altOver + 0.01f, 0.14f, 0.09f, MatFoamPad);
                    }
                    else
                    {
                        float barZ = 0.36f - 0.42f * rep;
                        DrawWorldCable(building, 0.38f, 0.54f, 0.38f, barZ, altOver - 0.01f, 0.036f, MatCable);
                        DrawWorldBoxOutlined(building, 0.38f, barZ, altOver, 0.54f, 0.08f, MatSteelBright);
                        DrawWorldBoxOutlined(building, 0.16f, barZ - 0.02f, altOver + 0.01f, 0.14f, 0.09f, MatFoamPad);
                        DrawWorldBoxOutlined(building, 0.60f, barZ - 0.02f, altOver + 0.01f, 0.14f, 0.09f, MatFoamPad);
                    }
                    break;
                }

                // ---- BENCH PRESS (static bar hidden by _Active!) ----
                case GymAnimKind.BenchPress:
                {
                    float rep = HumanRepCurve(t, 2.35f, 0.28f, 0.15f, 0.43f);
                    if (rot == Rot4.North)
                    {
                        // Side view: compact perspective-accurate barbell + red Olympic plates pressing straight UP off chest!
                        float barZ = 0.02f + 0.36f * rep;
                        DrawSideProfileBarbell(building, -0.14f, barZ, altOver, 0.78f, tiltDeg: 10f, MatPlateRed, MatPlateBlue);
                    }
                    else if (rot == Rot4.South)
                    {
                        float barZ = 0.02f + 0.36f * rep;
                        DrawSideProfileBarbell(building, 0.14f, barZ, altOver, 0.78f, tiltDeg: -10f, MatPlateRed, MatPlateBlue);
                    }
                    else if (rot == Rot4.East)
                    {
                        float s = 1f + 0.26f * rep;
                        DrawWorldBox(building, 0f, 0.28f, altOver - 0.02f, 1.35f, 0.16f, MatShadow);
                        DrawWorldBarbell(building, 0f, 0.30f + 0.18f * rep, altOver, 1.46f * s, 0.085f * s, vertical: false, MatPlateRed, MatPlateBlue);
                    }
                    else
                    {
                        float s = 1f + 0.26f * rep;
                        DrawWorldBox(building, 0f, -0.28f, altOver - 0.02f, 1.35f, 0.16f, MatShadow);
                        DrawWorldBarbell(building, 0f, -0.30f - 0.18f * rep, altOver, 1.46f * s, 0.085f * s, vertical: false, MatPlateRed, MatPlateBlue);
                    }
                    break;
                }

                // ---- INCLINE PRESS (static bar hidden by _Active!) ----
                case GymAnimKind.InclinePress:
                {
                    float rep = HumanRepCurve(t, 2.25f, 0.28f, 0.14f, 0.44f);
                    if (rot == Rot4.North)
                    {
                        float barX = -0.10f - 0.05f * rep;
                        float barZ = 0.10f + 0.34f * rep;
                        DrawSideProfileBarbell(building, barX, barZ, altOver, 0.76f, tiltDeg: 16f, MatPlateBlue, MatPlateIron);
                    }
                    else if (rot == Rot4.South)
                    {
                        float barX = 0.10f + 0.05f * rep;
                        float barZ = 0.10f + 0.34f * rep;
                        DrawSideProfileBarbell(building, barX, barZ, altOver, 0.76f, tiltDeg: -16f, MatPlateBlue, MatPlateIron);
                    }
                    else if (rot == Rot4.East)
                    {
                        float s = 1f + 0.24f * rep;
                        DrawWorldBox(building, 0f, 0.28f, altOver - 0.02f, 1.32f, 0.15f, MatShadow);
                        DrawWorldBarbell(building, 0f, 0.30f + 0.18f * rep, altOver, 1.42f * s, 0.085f * s, vertical: false, MatPlateBlue, MatPlateIron);
                    }
                    else
                    {
                        float s = 1f + 0.24f * rep;
                        DrawWorldBox(building, 0f, -0.28f, altOver - 0.02f, 1.32f, 0.15f, MatShadow);
                        DrawWorldBarbell(building, 0f, -0.30f - 0.18f * rep, altOver, 1.42f * s, 0.085f * s, vertical: false, MatPlateBlue, MatPlateIron);
                    }
                    break;
                }

                // ---- TREADMILL: Continuous scrolling belt slats + pulsing green console LED ----
                case GymAnimKind.Treadmill:
                {
                    float scroll = (t * 3.4f) % 1f;
                    if (rot == Rot4.North)
                    {
                        for (int i = 0; i < 6; i++)
                        {
                            float frac = ((i / 6f) + scroll) % 1f;
                            DrawWorldBox(building, 0f, 0.52f - frac * 1.48f, altMid, 0.72f, 0.052f, MatBeltStrip);
                        }
                        if (Mathf.Sin(t * 6.5f) > 0f)
                            DrawWorldBox(building, 0f, 0.92f, altMid + 0.02f, 0.28f, 0.07f, MatLedGreen);
                    }
                    else if (rot == Rot4.South)
                    {
                        for (int i = 0; i < 6; i++)
                        {
                            float frac = ((i / 6f) + scroll) % 1f;
                            DrawWorldBox(building, 0f, -0.52f + frac * 1.48f, altMid, 0.72f, 0.052f, MatBeltStrip);
                        }
                        if (Mathf.Sin(t * 6.5f) > 0f)
                            DrawWorldBox(building, 0f, -0.92f, altMid + 0.02f, 0.28f, 0.07f, MatLedGreen);
                    }
                    else if (rot == Rot4.East)
                    {
                        // Horizontal belt scrolls LEFT (-X) under runner!
                        for (int i = 0; i < 6; i++)
                        {
                            float frac = ((i / 6f) + scroll) % 1f;
                            DrawWorldBox(building, 0.38f - frac * 1.26f, -0.45f, altMid, 0.052f, 0.32f, MatBeltStrip);
                        }
                        if (Mathf.Sin(t * 6.5f) > 0f)
                            DrawWorldBox(building, 0.62f, 0.32f, altMid + 0.02f, 0.12f, 0.18f, MatLedGreen);
                    }
                    else
                    {
                        // Horizontal belt scrolls RIGHT (+X) under runner!
                        for (int i = 0; i < 6; i++)
                        {
                            float frac = ((i / 6f) + scroll) % 1f;
                            DrawWorldBox(building, -0.38f + frac * 1.26f, -0.45f, altMid, 0.052f, 0.32f, MatBeltStrip);
                        }
                        if (Mathf.Sin(t * 6.5f) > 0f)
                            DrawWorldBox(building, -0.62f, 0.32f, altMid + 0.02f, 0.12f, 0.18f, MatLedGreen);
                    }
                    break;
                }

                // ---- CABLE CROSSOVER: Live taut steel cables sweeping inward to moving handles ----
                case GymAnimKind.CableCrossover:
                {
                    float rep = HumanRepCurve(t, 2.15f, 0.28f, 0.18f, 0.42f);
                    if (rot == Rot4.North)
                    {
                        float handX = Mathf.Lerp(0.76f, 0.15f, rep);
                        float handZ = -0.18f - 0.22f * rep;
                        DrawWorldCable(building, -1.18f, 0.32f, -handX, handZ, altOver + 0.01f, 0.035f, MatCable);
                        DrawWorldCable(building,  1.18f, 0.32f,  handX, handZ, altOver + 0.01f, 0.035f, MatCable);
                        DrawWorldBoxOutlined(building, -handX, handZ, altOver + 0.02f, 0.10f, 0.10f, MatSteelBright);
                        DrawWorldBoxOutlined(building,  handX, handZ, altOver + 0.02f, 0.10f, 0.10f, MatSteelBright);
                    }
                    else if (rot == Rot4.South)
                    {
                        float handX = Mathf.Lerp(0.76f, 0.15f, rep);
                        float handZ =  0.18f + 0.22f * rep;
                        DrawWorldCable(building, -1.18f, -0.32f, -handX, handZ, altOver + 0.01f, 0.035f, MatCable);
                        DrawWorldCable(building,  1.18f, -0.32f,  handX, handZ, altOver + 0.01f, 0.035f, MatCable);
                        DrawWorldBoxOutlined(building, -handX, handZ, altOver + 0.02f, 0.10f, 0.10f, MatSteelBright);
                        DrawWorldBoxOutlined(building,  handX, handZ, altOver + 0.02f, 0.10f, 0.10f, MatSteelBright);
                    }
                    else
                    {
                        float dirX = rot == Rot4.East ? -1f : 1f;
                        float handZ = Mathf.Lerp(0.72f, 0.15f, rep);
                        float handX = dirX * (0.14f + 0.22f * rep);
                        DrawWorldCable(building, 0f,  0.96f, handX,  handZ, altOver + 0.01f, 0.035f, MatCable);
                        DrawWorldCable(building, 0f, -0.96f, handX, -handZ, altOver + 0.01f, 0.035f, MatCable);
                        DrawWorldBoxOutlined(building, handX,  handZ, altOver + 0.02f, 0.10f, 0.10f, MatSteelBright);
                        DrawWorldBoxOutlined(building, handX, -handZ, altOver + 0.02f, 0.10f, 0.10f, MatSteelBright);
                    }
                    break;
                }

                // ---- ICE BATH: Shimmering cold-plunge water ripples ----
                case GymAnimKind.IceBath:
                {
                    float wave = Mathf.Sin(t * 4.5f) * 0.06f;
                    if (rot == Rot4.North)
                    {
                        DrawWorldBox(building, 0f, -0.50f + wave, altOver - 0.02f, 0.62f, 0.055f, MatIceRipple);
                        DrawWorldBox(building, 0f,  0.14f - wave, altOver - 0.02f, 0.58f, 0.05f,  MatIceRipple);
                    }
                    else if (rot == Rot4.South)
                    {
                        DrawWorldBox(building, 0f,  0.50f - wave, altOver - 0.02f, 0.62f, 0.055f, MatIceRipple);
                        DrawWorldBox(building, 0f, -0.14f + wave, altOver - 0.02f, 0.58f, 0.05f,  MatIceRipple);
                    }
                    else
                    {
                        float tubX = rot == Rot4.East ? 0.42f : -0.42f;
                        DrawWorldBox(building, tubX - 0.26f + wave, -0.15f, altOver - 0.02f, 0.055f, 0.52f, MatIceRipple);
                        DrawWorldBox(building, tubX + 0.26f - wave, -0.15f, altOver - 0.02f, 0.05f,  0.48f, MatIceRipple);
                    }
                    break;
                }

                // ---- SQUARE & STANDING MACHINES (TRUE 4-DIRECTION OVERLAYS!) ----

                case GymAnimKind.DumbbellRack:
                {
                    float leftCurl = HumanRepCurve(t, 2.0f, 0.30f, 0.14f, 0.42f);
                    float rightCurl = HumanRepCurve(t + 1.0f, 2.0f, 0.30f, 0.14f, 0.42f);
                    if (rot == Rot4.North)
                    {
                        DrawWorldDumbbell(building, -0.34f, -0.84f + 0.30f * leftCurl,  altOver, 1f + 0.22f * leftCurl);
                        DrawWorldDumbbell(building,  0.34f, -0.84f + 0.30f * rightCurl, altOver, 1f + 0.22f * rightCurl);
                    }
                    else if (rot == Rot4.South)
                    {
                        DrawWorldDumbbell(building, -0.34f,  0.74f + 0.26f * leftCurl,  altOver, 1f + 0.22f * leftCurl);
                        DrawWorldDumbbell(building,  0.34f,  0.74f + 0.26f * rightCurl, altOver, 1f + 0.22f * rightCurl);
                    }
                    else if (rot == Rot4.East)
                    {
                        DrawWorldDumbbell(building, -0.78f + 0.22f * leftCurl,  -0.28f, altOver, 1f + 0.20f * leftCurl);
                        DrawWorldDumbbell(building, -0.78f + 0.22f * rightCurl,  0.28f, altOver, 1f + 0.20f * rightCurl);
                    }
                    else
                    {
                        DrawWorldDumbbell(building,  0.78f - 0.22f * leftCurl,  -0.28f, altOver, 1f + 0.20f * leftCurl);
                        DrawWorldDumbbell(building,  0.78f - 0.22f * rightCurl,  0.28f, altOver, 1f + 0.20f * rightCurl);
                    }
                    break;
                }
                case GymAnimKind.SquatRack:
                {
                    // Static bar hidden by _Active!
                    float depth = HumanRepCurve(t, 2.70f, 0.42f, 0.14f, 0.30f);
                    float barZ = 0.24f - 0.34f * depth;
                    float s = 1.06f - 0.08f * depth;
                    DrawWorldBarbell(building, 0f, barZ, altOver, 1.88f * s, 0.095f * s, vertical: false, MatPlateRed, MatPlateBlue);
                    break;
                }
                case GymAnimKind.Deadlift:
                {
                    // Static bar hidden by _Active!
                    float pull = DeadliftCurve(t, 2.75f);
                    float s = 0.98f + 0.16f * pull;
                    DrawWorldBox(building, 0f, -0.12f, altMid, 1.92f, 0.18f, MatShadow);
                    DrawWorldBarbell(building, 0f, -0.12f + 0.38f * pull, altOver, 1.94f * s, 0.10f * s, vertical: false, MatPlateBlue, MatPlateRed);
                    break;
                }
                case GymAnimKind.PullUpTower:
                {
                    float rep = HumanRepCurve(t, 2.20f, 0.30f, 0.16f, 0.40f);
                    DrawWorldBoxOutlined(building, -0.32f, 0.56f, altOver, 0.13f, 0.09f, MatSteelBright);
                    DrawWorldBoxOutlined(building,  0.32f, 0.56f, altOver, 0.13f, 0.09f, MatSteelBright);
                    if (rep > 0.72f)
                        DrawWorldBox(building, 0f, 0.56f, altOver - 0.01f, 0.80f, 0.06f, MatSteelBright);
                    break;
                }
                case GymAnimKind.LegPress:
                {
                    float rep = HumanRepCurve(t, 2.45f, 0.30f, 0.15f, 0.42f);
                    float s = 0.98f + 0.15f * rep;
                    if (rot == Rot4.North)
                    {
                        float sledZ = 0.02f + 0.46f * rep;
                        DrawWorldBox(building, 0f, sledZ - 0.07f, altOver - 0.02f, 0.90f * s, 0.24f * s, MatShadow);
                        DrawWorldBoxOutlined(building, 0f, sledZ, altOver, 0.86f * s, 0.26f * s, MatSteelBright);
                    }
                    else if (rot == Rot4.South)
                    {
                        float sledZ = -0.02f - 0.46f * rep;
                        DrawWorldBox(building, 0f, sledZ + 0.07f, altOver - 0.02f, 0.90f * s, 0.24f * s, MatShadow);
                        DrawWorldBoxOutlined(building, 0f, sledZ, altOver, 0.86f * s, 0.26f * s, MatSteelBright);
                    }
                    else if (rot == Rot4.East)
                    {
                        float sledX = 0.02f + 0.46f * rep;
                        DrawWorldBox(building, sledX - 0.07f, 0f, altOver - 0.02f, 0.24f * s, 0.90f * s, MatShadow);
                        DrawWorldBoxOutlined(building, sledX, 0f, altOver, 0.26f * s, 0.86f * s, MatSteelBright);
                    }
                    else
                    {
                        float sledX = -0.02f - 0.46f * rep;
                        DrawWorldBox(building, sledX + 0.07f, 0f, altOver - 0.02f, 0.24f * s, 0.90f * s, MatShadow);
                        DrawWorldBoxOutlined(building, sledX, 0f, altOver, 0.26f * s, 0.86f * s, MatSteelBright);
                    }
                    break;
                }
                case GymAnimKind.PreacherCurl:
                {
                    // Static EZ-bar hidden by _Active!
                    float rep = HumanRepCurve(t, 2.15f, 0.30f, 0.16f, 0.42f);
                    float s = 0.96f + 0.22f * rep;
                    if (rot == Rot4.North)
                        DrawWorldBarbell(building, 0f, -0.32f + 0.38f * rep, altOver, 0.94f * s, 0.08f * s, vertical: false, MatPlateIron, MatSteelMid);
                    else if (rot == Rot4.South)
                        DrawWorldBarbell(building, 0f,  0.32f - 0.38f * rep, altOver, 0.94f * s, 0.08f * s, vertical: false, MatPlateIron, MatSteelMid);
                    else if (rot == Rot4.East)
                        DrawWorldBarbell(building, -0.32f + 0.38f * rep, 0f, altOver, 0.90f * s, 0.08f * s, vertical: true, MatPlateIron, MatSteelMid);
                    else
                        DrawWorldBarbell(building,  0.32f - 0.38f * rep, 0f, altOver, 0.90f * s, 0.08f * s, vertical: true, MatPlateIron, MatSteelMid);
                    break;
                }
                case GymAnimKind.PunchingBag:
                {
                    // Static bag hidden by _Active! Swings accurately away from the boxer in ALL 4 directions!
                    EvalBoxingCombo(t, out _, out float sideSign, out float recoil, out float flash, out _);
                    float idleSway = Mathf.Sin(t * 2.6f) * 0.03f;
                    float anchorX = (rot == Rot4.North || rot == Rot4.West) ? 0.14f : -0.14f;
                    float bagX, bagZ, flashX, flashZ;
                    if (rot == Rot4.North)
                    {
                        bagX = anchorX + idleSway + 0.09f * sideSign * recoil;
                        bagZ = 0.08f + 0.24f * recoil;
                        flashX = bagX; flashZ = bagZ - 0.26f;
                    }
                    else if (rot == Rot4.South)
                    {
                        bagX = anchorX + idleSway - 0.09f * sideSign * recoil;
                        bagZ = 0.08f - 0.24f * recoil;
                        flashX = bagX; flashZ = bagZ + 0.26f;
                    }
                    else if (rot == Rot4.East)
                    {
                        bagX = anchorX + 0.24f * recoil;
                        bagZ = 0.06f + 0.07f * sideSign * recoil + idleSway;
                        flashX = bagX - 0.20f; flashZ = bagZ;
                    }
                    else
                    {
                        bagX = anchorX - 0.24f * recoil;
                        bagZ = 0.06f - 0.07f * sideSign * recoil + idleSway;
                        flashX = bagX + 0.20f; flashZ = bagZ;
                    }
                    float s = 1f + 0.14f * recoil;
                    DrawWorldCable(building, anchorX, 0.62f, bagX, bagZ + 0.30f * s, altOver - 0.01f, 0.045f, MatSteelMid);
                    DrawWorldBoxOutlined(building, bagX, bagZ, altOver, 0.42f * s, 0.72f * s, MatPlateRed);
                    DrawWorldBox(building, bagX, bagZ - 0.02f, altOver + 0.01f, 0.40f * s, 0.17f * s, MatCreamBand);
                    if (flash > 0.05f)
                        DrawWorldBox(building, flashX, flashZ, altOver + 0.02f, 0.30f * flash, 0.18f * flash, MatImpactFlash);
                    break;
                }
                case GymAnimKind.Sauna:
                {
                    float pulse = 0.55f + 0.45f * Mathf.Sin(t * 2.8f);
                    DrawWorldBox(building, 0.54f * sqSign, -0.26f, altMid + 0.02f, 0.38f * (0.90f + 0.15f * pulse), 0.34f * (0.90f + 0.15f * pulse), MatEmberGlow);
                    break;
                }

                // ================= v1.1 ERAS OF IRON LIVE EQUIPMENT OVERLAYS (4-DIRECTIONAL!) =================
                case GymAnimKind.AtlasStone:
                {
                    float pull = DeadliftCurve(t, 2.85f);
                    float s = 0.94f + 0.20f * pull;
                    float sx = 0f, sz = 0f;
                    if (rot == Rot4.North)      { sz = -0.34f + 0.54f * pull; }
                    else if (rot == Rot4.South) { sz =  0.34f - 0.54f * pull; }
                    else if (rot == Rot4.East)  { sx = -0.34f + 0.50f * pull; sz = 0.16f * pull; }
                    else                        { sx =  0.34f - 0.50f * pull; sz = 0.16f * pull; }
                    DrawWorldBox(building, sx * 0.7f, sz - 0.10f, altMid, 0.50f, 0.20f, MatShadow);
                    DrawWorldBoxOutlined(building, sx, sz, altOver, 0.54f * s, 0.50f * s, MatStoneBody);
                    DrawWorldBox(building, sx - 0.06f * s, sz + 0.08f * s, altOver + 0.01f, 0.28f * s, 0.20f * s, MatStoneHi);
                    break;
                }
                case GymAnimKind.LogPress:
                {
                    float rep = HumanRepCurve(t, 2.40f, 0.28f, 0.16f, 0.42f);
                    float s = 0.96f + 0.16f * rep;
                    if (rot == Rot4.North)
                    {
                        float logZ = -0.30f + 0.54f * rep;
                        DrawWorldBoxOutlined(building, 0f, logZ, altOver, 1.56f * s, 0.28f * s, MatTimberWood);
                        DrawWorldBox(building, 0f, logZ - 0.05f * s, altOver + 0.008f, 1.50f * s, 0.07f * s, MatTimberDark);
                        DrawWorldBoxOutlined(building, -0.52f * s, logZ, altOver + 0.012f, 0.12f * s, 0.30f * s, MatHempRope);
                        DrawWorldBoxOutlined(building,  0.52f * s, logZ, altOver + 0.012f, 0.12f * s, 0.30f * s, MatHempRope);
                    }
                    else if (rot == Rot4.South)
                    {
                        float logZ = 0.30f - 0.54f * rep;
                        DrawWorldBoxOutlined(building, 0f, logZ, altOver, 1.56f * s, 0.28f * s, MatTimberWood);
                        DrawWorldBox(building, 0f, logZ - 0.05f * s, altOver + 0.008f, 1.50f * s, 0.07f * s, MatTimberDark);
                        DrawWorldBoxOutlined(building, -0.52f * s, logZ, altOver + 0.012f, 0.12f * s, 0.30f * s, MatHempRope);
                        DrawWorldBoxOutlined(building,  0.52f * s, logZ, altOver + 0.012f, 0.12f * s, 0.30f * s, MatHempRope);
                    }
                    else
                    {
                        float logX = (rot == Rot4.East ? -0.34f : 0.34f) + (rot == Rot4.East ? 0.42f : -0.42f) * rep;
                        DrawWorldBoxOutlined(building, logX, 0.04f + 0.14f * rep, altOver, 0.28f * s, 1.52f * s, MatTimberWood);
                        DrawWorldBoxOutlined(building, logX, -0.48f * s + 0.14f * rep, altOver + 0.012f, 0.30f * s, 0.12f * s, MatHempRope);
                        DrawWorldBoxOutlined(building, logX,  0.52f * s + 0.14f * rep, altOver + 0.012f, 0.30f * s, 0.12f * s, MatHempRope);
                    }
                    break;
                }
                case GymAnimKind.TimberPullUp:
                {
                    float rep = HumanRepCurve(t, 2.25f, 0.30f, 0.16f, 0.40f);
                    DrawWorldBoxOutlined(building, -0.32f, 0.64f, altOver, 0.14f, 0.10f, MatHempRope);
                    DrawWorldBoxOutlined(building,  0.32f, 0.64f, altOver, 0.14f, 0.10f, MatHempRope);
                    if (rep > 0.70f)
                        DrawWorldBox(building, 0f, 0.64f, altOver - 0.01f, 0.78f, 0.07f, MatTimberWood);
                    break;
                }
                case GymAnimKind.BurlapSandbag:
                {
                    // Static burlap bag hidden by _Active! Swings accurately away from the boxer in ALL 4 directions!
                    EvalBoxingCombo(t, out _, out float sideSign, out float recoil, out float flash, out _);
                    float idleSway = Mathf.Sin(t * 2.5f) * 0.03f;
                    float anchorX = (rot == Rot4.North || rot == Rot4.West) ? 0.26f : -0.26f;
                    float bagX, bagZ, flashX, flashZ;
                    if (rot == Rot4.North)
                    {
                        bagX = anchorX + idleSway + 0.09f * sideSign * recoil;
                        bagZ = -0.04f + 0.24f * recoil;
                        flashX = bagX; flashZ = bagZ - 0.24f;
                    }
                    else if (rot == Rot4.South)
                    {
                        bagX = anchorX + idleSway - 0.09f * sideSign * recoil;
                        bagZ = -0.04f - 0.24f * recoil;
                        flashX = bagX; flashZ = bagZ + 0.24f;
                    }
                    else if (rot == Rot4.East)
                    {
                        bagX = anchorX + 0.24f * recoil;
                        bagZ = -0.04f + 0.07f * sideSign * recoil + idleSway;
                        flashX = bagX - 0.20f; flashZ = bagZ;
                    }
                    else
                    {
                        bagX = anchorX - 0.24f * recoil;
                        bagZ = -0.04f - 0.07f * sideSign * recoil + idleSway;
                        flashX = bagX + 0.20f; flashZ = bagZ;
                    }
                    float s = 1f + 0.14f * recoil;
                    DrawWorldCable(building, anchorX, 0.68f, bagX, bagZ + 0.30f * s, altOver - 0.01f, 0.055f, MatHempRope);
                    DrawWorldBoxOutlined(building, bagX, bagZ, altOver, 0.40f * s, 0.68f * s, MatBurlap);
                    DrawWorldBox(building, bagX, bagZ, altOver + 0.01f, 0.05f * s, 0.58f * s, MatBurlapSeam);
                    if (flash > 0.05f)
                        DrawWorldBox(building, flashX, flashZ, altOver + 0.02f, 0.28f * flash, 0.16f * flash, MatImpactFlash);
                    break;
                }
                case GymAnimKind.GravityChamber:
                {
                    // Pulsing Spacer cyan gravity wave rings (faster & brighter at 5G / 10G!) + 4 corner emitter lenses!
                    float speedMult = 0.85f + eq.GravityTier * 0.55f;
                    float p1 = (t * speedMult) % 1f;
                    float p2 = (t * speedMult + 0.5f) % 1f;
                    float r1 = 0.55f + 1.55f * (1f - p1);
                    float r2 = 0.55f + 1.55f * (1f - p2);
                    float pulse = 0.65f + 0.35f * Mathf.Sin(t * (7.5f + eq.GravityTier * 4.5f));

                    DrawWorldBox(building, 0f, -r1 * 0.5f, altMid + 0.02f, r1, 0.06f, MatGravityCyan);
                    DrawWorldBox(building, 0f,  r1 * 0.5f, altMid + 0.02f, r1, 0.06f, MatGravityCyan);
                    DrawWorldBox(building, -r1 * 0.5f, 0f, altMid + 0.02f, 0.06f, r1, MatGravityCyan);
                    DrawWorldBox(building,  r1 * 0.5f, 0f, altMid + 0.02f, 0.06f, r1, MatGravityCyan);

                    DrawWorldBox(building, 0f, -r2 * 0.5f, altOver - 0.02f, r2, 0.045f, MatGravityCore);
                    DrawWorldBox(building, 0f,  r2 * 0.5f, altOver - 0.02f, r2, 0.045f, MatGravityCore);

                    // 4 Corner gravity emitter pylon glows aligned dead-on the corner lenses
                    float gSize = 0.26f * pulse;
                    DrawWorldBox(building, -1.14f,  1.14f, altOver, gSize, gSize, MatGravityCore);
                    DrawWorldBox(building,  1.14f,  1.14f, altOver, gSize, gSize, MatGravityCore);
                    DrawWorldBox(building, -1.14f, -1.14f, altOver, gSize, gSize, MatGravityCore);
                    DrawWorldBox(building,  1.14f, -1.14f, altOver, gSize, gSize, MatGravityCore);
                    break;
                }
                case GymAnimKind.CryoRecoveryPod:
                {
                    // Soft translucent frosted cryo-canopy shimmer over the resting colonist!
                    float shimmer = 0.85f + 0.15f * Mathf.Sin(t * 2.4f);
                    if (rot == Rot4.North || rot == Rot4.South)
                        DrawWorldBox(building, 0f, -0.06f, altOver, 0.72f * shimmer, 1.38f * shimmer, MatCryoFrost);
                    else
                        DrawWorldBox(building, 0f, 0f, altOver, 1.38f * shimmer, 0.72f * shimmer, MatCryoFrost);
                    break;
                }
                case GymAnimKind.CalisthenicsSpot:
                case GymAnimKind.AbBench:
                    // Clean pure-body animations with zero fake overlays!
                    break;
            }
        }

        // === LOW-LEVEL WORLD-AXIS RENDERING PRIMITIVES ===

        private static void DrawWorldBox(Building bldg, float dx, float dz, float y, float w, float h, Material mat)
        {
            Vector3 pos = OffsetPos(bldg, dx, dz, y);
            Graphics.DrawMesh(MeshPool.plane10, Matrix4x4.TRS(pos, Quaternion.identity, new Vector3(w, 1f, h)), mat, 0);
        }

        private static void DrawWorldBoxOutlined(Building bldg, float dx, float dz, float y, float w, float h, Material mat)
        {
            Vector3 pos = OffsetPos(bldg, dx, dz, y);
            Graphics.DrawMesh(MeshPool.plane10, Matrix4x4.TRS(new Vector3(pos.x, y - 0.008f, pos.z), Quaternion.identity, new Vector3(w + 0.055f, 1f, h + 0.055f)), MatOutline, 0);
            Graphics.DrawMesh(MeshPool.plane10, Matrix4x4.TRS(pos, Quaternion.identity, new Vector3(w, 1f, h)), mat, 0);
        }

        private static void DrawWorldCable(Building bldg, float dx1, float dz1, float dx2, float dz2, float y, float thickness, Material mat)
        {
            Vector3 p1 = OffsetPos(bldg, dx1, dz1, y);
            Vector3 p2 = OffsetPos(bldg, dx2, dz2, y);
            Vector3 diff = p2 - p1;
            diff.y = 0f;
            float len = diff.magnitude;
            if (len < 0.01f) return;

            Vector3 mid = (p1 + p2) * 0.5f;
            mid.y = y;
            float yaw = Mathf.Atan2(diff.x, diff.z) * Mathf.Rad2Deg;
            Quaternion lineRot = Quaternion.Euler(0f, yaw, 0f);
            Graphics.DrawMesh(MeshPool.plane10, Matrix4x4.TRS(mid, lineRot, new Vector3(thickness, 1f, len)), mat, 0);
        }

        private static void DrawWorldBarbell(Building bldg, float dx, float dz, float y, float length, float shaftThick, bool vertical, Material outerPlateMat, Material innerPlateMat)
        {
            if (vertical)
            {
                DrawWorldBoxOutlined(bldg, dx, dz, y, shaftThick, length, MatSteelBright);
                float innerOff = length * 0.34f;
                float outerOff = length * 0.42f;
                DrawWorldBoxOutlined(bldg, dx, dz - innerOff, y + 0.008f, 0.36f, 0.11f, outerPlateMat);
                DrawWorldBoxOutlined(bldg, dx, dz + innerOff, y + 0.008f, 0.36f, 0.11f, outerPlateMat);
                DrawWorldBoxOutlined(bldg, dx, dz - outerOff, y + 0.012f, 0.28f, 0.09f, innerPlateMat);
                DrawWorldBoxOutlined(bldg, dx, dz + outerOff, y + 0.012f, 0.28f, 0.09f, innerPlateMat);
            }
            else
            {
                DrawWorldBoxOutlined(bldg, dx, dz, y, length, shaftThick, MatSteelBright);
                float innerOff = length * 0.34f;
                float outerOff = length * 0.42f;
                DrawWorldBoxOutlined(bldg, dx - innerOff, dz, y + 0.008f, 0.11f, 0.38f, outerPlateMat);
                DrawWorldBoxOutlined(bldg, dx + innerOff, dz, y + 0.008f, 0.11f, 0.38f, outerPlateMat);
                DrawWorldBoxOutlined(bldg, dx - outerOff, dz, y + 0.012f, 0.09f, 0.30f, innerPlateMat);
                DrawWorldBoxOutlined(bldg, dx + outerOff, dz, y + 0.012f, 0.09f, 0.30f, innerPlateMat);
            }
        }

        /// <summary>
        /// Draws a realistic side-profile 3/4 Olympic barbell (angled shaft + front/back plates) for Bench/Incline Press North &amp; South!
        /// </summary>
        private static void DrawSideProfileBarbell(Building bldg, float dx, float dz, float y, float length, float tiltDeg, Material plateMat, Material hubMat)
        {
            float rad = tiltDeg * Mathf.Deg2Rad;
            float half = length * 0.46f;
            float ox = Mathf.Sin(rad) * half;
            float oz = Mathf.Cos(rad) * half;

            // Back plate (slightly smaller for 3/4 perspective depth)
            DrawWorldBoxOutlined(bldg, dx + ox, dz + oz, y - 0.005f, 0.22f, 0.26f, plateMat);
            // Tilted steel barbell shaft connecting back plate to front plate
            DrawWorldCable(bldg, dx + ox, dz + oz, dx - ox, dz - oz, y + 0.005f, 0.065f, MatSteelBright);
            // Front plate (closer to camera, bold with silver collar hub)
            DrawWorldBoxOutlined(bldg, dx - ox, dz - oz, y + 0.012f, 0.28f, 0.32f, plateMat);
            DrawWorldBoxOutlined(bldg, dx - ox, dz - oz, y + 0.018f, 0.10f, 0.12f, hubMat);
        }

        private static void DrawWorldDumbbell(Building bldg, float dx, float dz, float y, float scale)
        {
            DrawWorldBoxOutlined(bldg, dx, dz, y, 0.26f * scale, 0.068f * scale, MatSteelBright);
            DrawWorldBoxOutlined(bldg, dx - 0.12f * scale, dz, y + 0.008f, 0.10f * scale, 0.17f * scale, MatPlateIron);
            DrawWorldBoxOutlined(bldg, dx + 0.12f * scale, dz, y + 0.008f, 0.10f * scale, 0.17f * scale, MatPlateIron);
        }
    }
}
