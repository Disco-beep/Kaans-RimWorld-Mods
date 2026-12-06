using System.Collections.Generic;
using RimWorld;
using Verse;
using Verse.AI;

namespace GymExpansion
{
    public class WorkGiver_DailyWorkout : WorkGiver_Scanner
    {
        public override ThingRequest PotentialWorkThingRequest => ThingRequest.ForGroup(ThingRequestGroup.BuildingArtificial);

        public override PathEndMode PathEndMode => PathEndMode.InteractionCell;

        public override bool ShouldSkip(Pawn pawn, bool forced = false)
        {
            if (pawn == null || !pawn.RaceProps.Humanlike || pawn.Drafted) return true;
            CompPhysique phys = pawn.GetComp<CompPhysique>();
            if (phys == null || !phys.DailyWorkoutEnabled || phys.TrainedToday) return true;
            if (pawn.needs?.food != null && pawn.needs.food.CurLevelPercentage < 0.28f) return true;
            if (pawn.needs?.rest != null && pawn.needs.rest.CurLevelPercentage < 0.32f) return true;
            if (pawn.health?.hediffSet?.HasHediff(GymDefOf.GymExp_MuscleStrain) == true) return true;
            return false;
        }

        public override bool HasJobOnThing(Pawn pawn, Thing t, bool forced = false)
        {
            CompGymEquipment eq = t.TryGetComp<CompGymEquipment>();
            if (eq == null) return false;
            if (eq.Props.workoutType == GymWorkoutType.Scale || eq.Props.workoutType == GymWorkoutType.Recovery) return false;
            if (!eq.IsUsableNow(out _)) return false;
            if (!pawn.CanReserveAndReach(t, PathEndMode.InteractionCell, Danger.None, 1, -1, null, forced)) return false;

            CompPhysique phys = pawn.GetComp<CompPhysique>();
            if (phys != null && !forced)
            {
                if (phys.Goal == TrainingGoal.LeanCut && eq.Props.workoutType == GymWorkoutType.Compound) return false;
                if (phys.Goal == TrainingGoal.MassBulk && eq.Props.workoutType == GymWorkoutType.Cardio) return false;
            }
            return true;
        }

        public override Job JobOnThing(Pawn pawn, Thing t, bool forced = false)
        {
            return JobMaker.MakeJob(GymDefOf.GymExp_Workout, t);
        }
    }
}
