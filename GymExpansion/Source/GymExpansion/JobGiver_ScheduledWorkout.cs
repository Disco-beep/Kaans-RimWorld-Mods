using System.Collections.Generic;
using System.Linq;
using RimWorld;
using Verse;
using Verse.AI;

namespace GymExpansion
{
    public class JobGiver_ScheduledWorkout : ThinkNode_JobGiver
    {
        private static bool WantsWorkoutNow(Pawn pawn, out bool isScheduledHour)
        {
            isScheduledHour = false;
            if (pawn == null || !pawn.RaceProps.Humanlike || pawn.Drafted) return false;

            // Safe prison cell / yard autonomous training for prisoners (works cleanly with Prison Expanded!)
            if (pawn.IsPrisoner)
            {
                if (!(GymExpansionMod.Settings?.allowPrisonerGymUse ?? true)) return false;
                if (pawn.needs?.food != null && pawn.needs.food.CurLevelPercentage < 0.28f) return false;
                if (pawn.needs?.rest != null && pawn.needs.rest.CurLevelPercentage < 0.30f) return false;
                CompPhysique pPhys = pawn.GetComp<CompPhysique>();
                return pPhys != null && pPhys.TicksSinceLastWorkout > 30000;
            }

            TimeAssignmentDef assignment = pawn.timetable?.CurrentAssignment;
            if (assignment == GymDefOf.GymExp_WorkoutTime)
            {
                isScheduledHour = true;
                return true;
            }

            // Colonists with "Daily Workout" toggled ON organically hit the gym once a day during Anything/Recreation!
            if (assignment == null || assignment == TimeAssignmentDefOf.Anything || assignment == TimeAssignmentDefOf.Joy)
            {
                CompPhysique phys = pawn.GetComp<CompPhysique>();
                if (phys != null && phys.DailyWorkoutEnabled && phys.TicksSinceLastWorkout > 48000)
                {
                    if (pawn.needs?.food != null && pawn.needs.food.CurLevelPercentage < 0.35f) return false;
                    if (pawn.needs?.rest != null && pawn.needs.rest.CurLevelPercentage < 0.35f) return false;
                    return true;
                }
            }
            return false;
        }

        public override float GetPriority(Pawn pawn)
        {
            if (!WantsWorkoutNow(pawn, out bool isScheduledHour)) return 0f;

            // Don't override critical starvation or collapse-level exhaustion
            if (pawn.needs?.food != null && pawn.needs.food.CurLevelPercentage < 0.14f) return 0f;
            if (pawn.needs?.rest != null && pawn.needs.rest.CurLevelPercentage < 0.14f) return 0f;

            if (pawn.IsPrisoner) return 4.2f;
            return isScheduledHour ? 8.2f : 6.2f;
        }

        protected override Job TryGiveJob(Pawn pawn)
        {
            if (pawn == null || pawn.Map == null || !pawn.RaceProps.Humanlike) return null;
            if (!WantsWorkoutNow(pawn, out _)) return null;

            CompPhysique phys = pawn.GetComp<CompPhysique>();
            if (phys == null) return null;

            Room prisonerRoom = pawn.IsPrisoner ? pawn.GetRoom() : null;
            List<Building> gymMachines = pawn.Map.listerBuildings.allBuildingsColonist
                .Where(b => b != null && b.Spawned && b.TryGetComp<CompGymEquipment>() != null &&
                            (!pawn.IsPrisoner || (prisonerRoom != null && b.GetRoom() == prisonerRoom)))
                .ToList();

            if (gymMachines.Count == 0) return null;

            // If nursing Muscle Strain or Muscle Soreness, prioritize Ice Bath / Gym Sauna recovery!
            bool needsRecovery = pawn.health?.hediffSet?.HasHediff(GymDefOf.GymExp_MuscleStrain) == true;
            if (needsRecovery)
            {
                Building recStation = gymMachines
                    .Where(b =>
                    {
                        CompGymEquipment eq = b.TryGetComp<CompGymEquipment>();
                        return eq.Props.workoutType == GymWorkoutType.Recovery &&
                               eq.IsUsableNow(out _) &&
                               pawn.CanReserveAndReach(b, PathEndMode.InteractionCell, Danger.None);
                    })
                    .OrderBy(b => b.Position.DistanceToSquared(pawn.Position))
                    .FirstOrDefault();

                if (recStation != null)
                {
                    return JobMaker.MakeJob(GymDefOf.GymExp_Recovery, recStation);
                }
                return null;
            }

            // Collect all usable workout stations
            List<Building> candidates = gymMachines.Where(b =>
            {
                CompGymEquipment eq = b.TryGetComp<CompGymEquipment>();
                return eq.Props.workoutType != GymWorkoutType.Scale &&
                       eq.Props.workoutType != GymWorkoutType.Recovery &&
                       eq.IsUsableNow(out _) &&
                       pawn.CanReserveAndReach(b, PathEndMode.InteractionCell, Danger.None);
            }).ToList();

            if (candidates.Count == 0)
            {
                // If all workout machines are currently occupied, automatically step up to SPOT a lifting buddy!
                foreach (Building b in gymMachines)
                {
                    CompGymEquipment eq = b.TryGetComp<CompGymEquipment>();
                    if (eq == null || !eq.SupportsSpotting || eq.ActiveUser == null || eq.ActiveUser == pawn || eq.HasActiveSpotter)
                        continue;
                    IntVec3 spotCell = GymAnimationSystem.GetSpotterStandCell(b);
                    if (spotCell.IsValid && pawn.CanReserveAndReach(spotCell, PathEndMode.OnCell, Danger.None))
                    {
                        return JobMaker.MakeJob(GymDefOf.GymExp_SpotWorkout, b, spotCell, eq.ActiveUser);
                    }
                }
                return null;
            }

            // Filter by colonist's Training Goal (Lean/Cut vs Mass/Bulk) if matching machines exist
            List<Building> preferred = candidates;
            if (phys.Goal == TrainingGoal.LeanCut)
            {
                var leanSet = candidates.Where(b =>
                {
                    GymWorkoutType wt = b.TryGetComp<CompGymEquipment>().Props.workoutType;
                    return wt == GymWorkoutType.Isolation || wt == GymWorkoutType.Cardio || wt == GymWorkoutType.Hybrid;
                }).ToList();
                if (leanSet.Count > 0) preferred = leanSet;
            }
            else if (phys.Goal == TrainingGoal.MassBulk)
            {
                var bulkSet = candidates.Where(b =>
                    b.TryGetComp<CompGymEquipment>().Props.workoutType == GymWorkoutType.Compound).ToList();
                if (bulkSet.Count > 0) preferred = bulkSet;
            }

            // Pick a random station from the preferred set so colonists rotate across all machines in your gym!
            Building chosen = preferred.RandomElement();
            return JobMaker.MakeJob(GymDefOf.GymExp_Workout, chosen);
        }
    }
}
