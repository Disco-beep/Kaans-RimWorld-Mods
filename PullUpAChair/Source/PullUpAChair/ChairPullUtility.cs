using System;
using System.Collections.Generic;
using System.Runtime.CompilerServices;
using RimWorld;
using UnityEngine;
using Verse;
using Verse.AI;

namespace PullUpAChair
{
    [DefOf]
    public static class PullChairDefOf
    {
        public static JobDef PUC_PullChair;

        static PullChairDefOf()
        {
            DefOfHelper.EnsureInitializedInCtor(typeof(PullChairDefOf));
        }
    }

    public static class ChairPullUtility
    {
        private sealed class HandledMarker
        {
            public int loadId = int.MinValue;
        }

        private static readonly Dictionary<int, int> LastPullTickByPawn = new Dictionary<int, int>();
        private static readonly ConditionalWeakTable<Job, HandledMarker> HandledJobs = new ConditionalWeakTable<Job, HandledMarker>();

        public static bool WasJobHandled(Job job)
        {
            if (job == null) return true;
            return HandledJobs.TryGetValue(job, out HandledMarker marker) && marker.loadId == job.loadID;
        }

        public static void MarkJobHandled(Job job)
        {
            if (job == null) return;
            HandledJobs.GetOrCreateValue(job).loadId = job.loadID;
        }

        public static bool IsOnCooldown(Pawn pawn)
        {
            if (pawn == null) return true;
            int now = Find.TickManager.TicksGame;
            return LastPullTickByPawn.TryGetValue(pawn.thingIDNumber, out int last) && (now - last) < 180;
        }

        public static void MarkPullAttempt(Pawn pawn)
        {
            if (pawn == null) return;
            if (LastPullTickByPawn.Count > 256) LastPullTickByPawn.Clear();
            LastPullTickByPawn[pawn.thingIDNumber] = Find.TickManager.TicksGame;
        }

        public static bool IsChairDefEligible(ThingDef def)
        {
            if (def?.building == null || !def.building.isSittable) return false;
            if (!def.Minifiable || def.size != IntVec2.One) return false;

            string dn = def.defName ?? "";
            if (typeof(Building_Throne).IsAssignableFrom(def.thingClass)) return false;
            if (dn.IndexOf("Throne", StringComparison.OrdinalIgnoreCase) >= 0) return false;
            if (dn.IndexOf("Pew", StringComparison.OrdinalIgnoreCase) >= 0) return false;
            if (dn.IndexOf("Kneel", StringComparison.OrdinalIgnoreCase) >= 0) return false;
            if (dn.IndexOf("Meditation", StringComparison.OrdinalIgnoreCase) >= 0) return false;
            return true;
        }

        public static bool IsMovableChair(Thing t, Pawn seeker)
        {
            if (!(t is Building b) || !b.Spawned || b.Destroyed || b.IsBurning()) return false;
            if (b.Faction != null && b.Faction != Faction.OfPlayer) return false;
            if (!IsChairDefEligible(b.def)) return false;

            var settings = PullUpAChairMod.Settings;
            if (settings != null && !settings.allowArmchairs && b.GetStatValue(StatDefOf.Mass) >= 20f)
                return false;

            CompChairLock lockComp = b.TryGetComp<CompChairLock>();
            if (lockComp != null && lockComp.locked) return false;

            if (b.Map?.designationManager != null)
            {
                if (b.Map.designationManager.DesignationOn(b, DesignationDefOf.Deconstruct) != null ||
                    b.Map.designationManager.DesignationOn(b, DesignationDefOf.Uninstall) != null)
                    return false;
            }

            if (seeker != null && b.IsForbidden(seeker)) return false;
            return true;
        }

        public static bool IsAdjacentToDiningTable(IntVec3 cell, Map map)
        {
            if (map == null || !cell.InBounds(map)) return false;
            for (int i = 0; i < 4; i++)
            {
                IntVec3 adj = cell + GenAdj.CardinalDirections[i];
                if (!adj.InBounds(map)) continue;
                List<Thing> things = adj.GetThingList(map);
                for (int k = 0; k < things.Count; k++)
                {
                    if (things[k] is Building b && b.def.surfaceType == SurfaceType.Eat)
                        return true;
                }
            }
            return false;
        }

        public static bool IsChairOccupiedOrReservedByWorkstation(Building chair, Pawn seeker, Map map, bool forDining)
        {
            if (chair == null || map == null) return true;
            IntVec3 pos = chair.Position;

            // 1. Someone ELSE is standing/sitting directly on the chair (allow taking the chair seeker just stood up from!)
            Pawn occupant = pos.GetFirstPawn(map);
            if (occupant != null && occupant != seeker) return true;

            // 2. Chair or its cell is currently reserved by someone ELSE
            Pawn chairReserver = map.reservationManager.FirstRespectedReserver(chair, seeker);
            if (chairReserver != null && chairReserver != seeker) return true;
            Pawn cellReserver = map.reservationManager.FirstRespectedReserver(pos, seeker);
            if (cellReserver != null && cellReserver != seeker) return true;

            // 3. Protect chairs currently serving an adjacent workstation reserved by someone ELSE (e.g. crafter stepped away to haul materials!)
            for (int i = 0; i < 4; i++)
            {
                IntVec3 adj = pos + GenAdj.CardinalDirections[i];
                if (!adj.InBounds(map)) continue;
                List<Thing> things = adj.GetThingList(map);
                for (int k = 0; k < things.Count; k++)
                {
                    if (things[k] is Building station && station != chair && station.def.hasInteractionCell && station.InteractionCell == pos)
                    {
                        Pawn benchReserver = map.reservationManager.FirstRespectedReserver(station, seeker);
                        if (benchReserver != null && benchReserver != seeker)
                            return true;
                    }
                }
            }

            // 4. Protect dining table chairs from workshop borrowing (and don't drag an already-placed dining chair to another dining table)
            bool atDiningTable = IsAdjacentToDiningTable(pos, map);
            if (forDining && atDiningTable) return true;
            if (!forDining && (PullUpAChairMod.Settings?.protectDiningChairs ?? true) && atDiningTable) return true;

            // 5. Respect prison room boundary
            if (seeker != null)
            {
                Room r = chair.GetRoom();
                if (r != null && r.IsPrisonCell != seeker.IsPrisoner) return true;
            }

            return false;
        }

        public static bool HasSittableAt(IntVec3 cell, Map map)
        {
            if (map == null || !cell.InBounds(map)) return false;
            List<Thing> list = cell.GetThingList(map);
            for (int i = 0; i < list.Count; i++)
            {
                Thing t = list[i];
                if (t is Building b && b.def.building != null && b.def.building.isSittable)
                    return true;
                if (t is Blueprint bp && bp.def.entityDefToBuild is ThingDef btd && btd.building != null && btd.building.isSittable)
                    return true;
                if (t is Frame fr && fr.def.entityDefToBuild is ThingDef ftd && ftd.building != null && ftd.building.isSittable)
                    return true;
            }
            return false;
        }

        public static bool CanPlaceChairAt(IntVec3 cell, Map map)
        {
            if (map == null || !cell.InBounds(map)) return false;
            if (!cell.Standable(map)) return false;
            if (cell.GetDoor(map) != null) return false;
            if (cell.GetEdifice(map) != null) return false;

            List<Thing> list = cell.GetThingList(map);
            for (int i = 0; i < list.Count; i++)
            {
                Thing t = list[i];
                if (t is Building b && b.def.altitudeLayer == AltitudeLayer.Building)
                    return false;
                if (t is Blueprint bp && bp.def.entityDefToBuild is ThingDef btd && btd.altitudeLayer == AltitudeLayer.Building)
                    return false;
                if (t is Frame fr && fr.def.entityDefToBuild is ThingDef ftd && ftd.altitudeLayer == AltitudeLayer.Building)
                    return false;
            }
            return true;
        }

        public static Building FindBestChairFor(Pawn pawn, IntVec3 destCell, Building targetStation, bool forDining)
        {
            Map map = pawn?.Map;
            if (map == null || !destCell.IsValid) return null;

            var settings = PullUpAChairMod.Settings;
            bool sameRoomOnly = settings?.sameRoomOnly ?? true;
            int maxDist = settings?.maxSearchDistance ?? 12;
            float maxDistSq = maxDist * maxDist;

            Room destRoom = destCell.GetRoom(map);
            bool indoorRoom = destRoom != null && !destRoom.PsychologicallyOutdoors;

            Building best = null;
            float bestScore = float.NegativeInfinity;

            if (sameRoomOnly && indoorRoom)
            {
                var roomThings = destRoom.ContainedAndAdjacentThings;
                for (int i = 0; i < roomThings.Count; i++)
                {
                    EvaluateChairCandidate(roomThings[i], pawn, destCell, targetStation, destRoom, map, maxDistSq, forDining, ref best, ref bestScore);
                }
            }
            else
            {
                var allBuildings = map.listerBuildings.allBuildingsColonist;
                for (int i = 0; i < allBuildings.Count; i++)
                {
                    EvaluateChairCandidate(allBuildings[i], pawn, destCell, targetStation, destRoom, map, maxDistSq, forDining, ref best, ref bestScore);
                }
            }

            return best;
        }

        private static void EvaluateChairCandidate(
            Thing t, Pawn pawn, IntVec3 destCell, Building targetStation, Room destRoom,
            Map map, float maxDistSq, bool forDining, ref Building best, ref float bestScore)
        {
            if (!IsMovableChair(t, pawn)) return;
            Building chair = (Building)t;
            if (chair.Position == destCell) return;

            float distSq = chair.Position.DistanceToSquared(destCell);
            if (distSq > maxDistSq) return;

            if (IsChairOccupiedOrReservedByWorkstation(chair, pawn, map, forDining)) return;
            if (!pawn.CanReserveAndReach(chair, PathEndMode.Touch, Danger.Some)) return;

            float comfort = chair.GetStatValue(StatDefOf.Comfort);
            float dist = Mathf.Sqrt(distSq);
            bool sameRoom = destRoom != null && chair.GetRoom() == destRoom;
            float score = comfort * 10f - dist * 0.45f + (sameRoom ? 3.5f : 0f);

            if (score > bestScore)
            {
                bestScore = score;
                best = chair;
            }
        }

        public static bool HasFreeDiningSeatNear(Pawn pawn, float maxDist = 32f)
        {
            Map map = pawn?.Map;
            if (map == null) return true;
            float maxDistSq = maxDist * maxDist;

            var buildings = map.listerBuildings.allBuildingsColonist;
            for (int i = 0; i < buildings.Count; i++)
            {
                Building b = buildings[i];
                if (b == null || !b.Spawned || b.def.surfaceType != SurfaceType.Eat) continue;
                if (b.Position.DistanceToSquared(pawn.Position) > maxDistSq) continue;

                foreach (IntVec3 cell in GenAdj.CellsAdjacentCardinal(b))
                {
                    if (!cell.InBounds(map)) continue;
                    List<Thing> things = cell.GetThingList(map);
                    for (int k = 0; k < things.Count; k++)
                    {
                        if (things[k] is Building seat && seat.def.building != null && seat.def.building.isSittable &&
                            !seat.IsForbidden(pawn) && cell.GetFirstPawn(map) == null &&
                            pawn.CanReserveAndReach(seat, PathEndMode.OnCell, Danger.Some))
                        {
                            return true;
                        }
                    }
                }
            }
            return false;
        }

        public static bool TryFindOpenDiningSpotNear(Pawn pawn, float maxDist, out Building table, out IntVec3 seatCell)
        {
            table = null;
            seatCell = IntVec3.Invalid;
            Map map = pawn?.Map;
            if (map == null) return false;
            float maxDistSq = maxDist * maxDist;
            float bestDistSq = float.MaxValue;

            var buildings = map.listerBuildings.allBuildingsColonist;
            for (int i = 0; i < buildings.Count; i++)
            {
                Building b = buildings[i];
                if (b == null || !b.Spawned || b.def.surfaceType != SurfaceType.Eat || b.IsForbidden(pawn)) continue;
                float tdSq = b.Position.DistanceToSquared(pawn.Position);
                if (tdSq > maxDistSq) continue;

                Room r = b.GetRoom();
                if (r != null && r.IsPrisonCell != pawn.IsPrisoner) continue;

                foreach (IntVec3 cell in GenAdj.CellsAdjacentCardinal(b))
                {
                    if (!CanPlaceChairAt(cell, map)) continue;
                    if (HasSittableAt(cell, map)) continue;
                    if (!pawn.CanReserveAndReach(cell, PathEndMode.OnCell, Danger.Some)) continue;

                    float dSq = cell.DistanceToSquared(pawn.Position);
                    if (dSq < bestDistSq)
                    {
                        bestDistSq = dSq;
                        table = b;
                        seatCell = cell;
                    }
                }
            }

            return table != null && seatCell.IsValid;
        }

        public static Rot4 GetFacingToward(IntVec3 seatCell, Building target)
        {
            if (target == null || !seatCell.IsValid) return Rot4.South;
            IntVec3 closest = target.OccupiedRect().ClosestCellTo(seatCell);
            int dx = closest.x - seatCell.x;
            int dz = closest.z - seatCell.z;
            if (dx == 0 && dz == 0) return target.Rotation;
            if (Mathf.Abs(dx) >= Mathf.Abs(dz))
                return dx > 0 ? Rot4.East : Rot4.West;
            return dz > 0 ? Rot4.North : Rot4.South;
        }

        public static IntVec3 FindNearestDropCell(IntVec3 origin, Map map)
        {
            if (map == null) return IntVec3.Invalid;
            foreach (IntVec3 c in GenRadial.RadialCellsAround(origin, 6f, useCenter: true))
            {
                if (CanPlaceChairAt(c, map)) return c;
            }
            return IntVec3.Invalid;
        }
    }
}
