using System.Collections.Generic;
using System.Linq;
using RimWorld;
using UnityEngine;
using Verse;
using Verse.AI;

namespace GymExpansion
{
    public class JoyGiver_SpotWorkout : JoyGiver
    {
        public override Job TryGiveJob(Pawn pawn)
        {
            if (pawn == null || pawn.Map == null || !pawn.RaceProps.Humanlike || pawn.Downed || pawn.Drafted) return null;
            if (pawn.ageTracker != null && pawn.ageTracker.AgeBiologicalYears < 13) return null;

            List<Building> spottable = pawn.Map.listerBuildings.allBuildingsColonist
                .Where(b =>
                {
                    if (b == null || !b.Spawned || b.IsForbidden(pawn)) return false;
                    CompGymEquipment eq = b.TryGetComp<CompGymEquipment>();
                    if (eq == null || !eq.SupportsSpotting) return false;
                    Pawn lifter = eq.ActiveUser;
                    if (lifter == null || lifter == pawn || eq.HasActiveSpotter) return false;
                    IntVec3 spotCell = GymAnimationSystem.GetSpotterStandCell(b);
                    return spotCell.IsValid && pawn.CanReserveAndReach(spotCell, PathEndMode.OnCell, Danger.None);
                })
                .ToList();

            if (spottable.Count == 0) return null;

            Building chosen = spottable.OrderBy(b => b.Position.DistanceToSquared(pawn.Position)).First();
            IntVec3 standCell = GymAnimationSystem.GetSpotterStandCell(chosen);
            Pawn targetLifter = chosen.TryGetComp<CompGymEquipment>().ActiveUser;
            return JobMaker.MakeJob(GymDefOf.GymExp_SpotWorkout, chosen, standCell, targetLifter);
        }
    }

    public class JobDriver_SpotWorkout : JobDriver
    {
        private static readonly string[] HypeLines = new[]
        {
            "One more rep!",
            "Light weight!",
            "All you!",
            "Drive it up!",
            "Lock it out!",
            "Clean form!"
        };

        private Building TargetMachine => TargetThingA as Building;
        private CompGymEquipment Equipment => TargetThingA?.TryGetComp<CompGymEquipment>();
        private Pawn Lifter => job.targetC.Thing as Pawn ?? Equipment?.ActiveUser;

        public override bool TryMakePreToilReservations(bool errorOnFailed)
        {
            // Reserve ONLY the spotter stand cell (TargetB) — never conflict with the lifter's reservation on TargetA!
            return pawn.Reserve(job.targetB, job, 1, -1, null, errorOnFailed);
        }

        protected override IEnumerable<Toil> MakeNewToils()
        {
            this.FailOnDespawnedNullOrForbidden(TargetIndex.A);
            this.FailOn(() =>
            {
                CompGymEquipment eq = Equipment;
                if (eq == null || !eq.SupportsSpotting) return true;
                Pawn lifter = eq.ActiveUser;
                return lifter == null || lifter == pawn || !lifter.Spawned || lifter.Dead;
            });

            yield return Toils_Goto.GotoCell(TargetIndex.B, PathEndMode.OnCell);

            Toil spot = ToilMaker.MakeToil("SpotWorkout");
            spot.defaultCompleteMode = ToilCompleteMode.Delay;
            spot.defaultDuration = 2600;
            spot.socialMode = RandomSocialMode.Off;
            spot.handlingFacing = true;

            int ticksSpotted = 0;

            spot.initAction = delegate
            {
                CompGymEquipment eq = Equipment;
                if (eq != null)
                {
                    eq.SetActiveSpotter(pawn);
                    pawn.Rotation = GymAnimationSystem.GetSpotterFacing(TargetMachine, eq.Props.animKind);
                }
            };

            spot.tickIntervalAction = delegate(int delta)
            {
                CompGymEquipment eq = Equipment;
                Building bldg = TargetMachine;
                if (eq == null || bldg == null || !eq.HasActiveUser || eq.ActiveUser == pawn)
                {
                    EndJobWith(JobCondition.Succeeded);
                    return;
                }

                eq.SetActiveSpotter(pawn);
                pawn.Rotation = GymAnimationSystem.GetSpotterFacing(bldg, eq.Props.animKind);
                ticksSpotted += delta;

                // Social skill & friendly gym hype callouts
                if (pawn.skills != null) pawn.skills.Learn(SkillDefOf.Social, 0.045f * delta);
                Pawn lifter = eq.ActiveUser;
                if (lifter?.skills != null) lifter.skills.Learn(SkillDefOf.Social, 0.025f * delta);

                if (pawn.Map != null && pawn.IsHashIntervalTick(320) && Rand.Value < 0.55f)
                {
                    string callout = HypeLines.RandomElement();
                    MoteMaker.ThrowText(pawn.DrawPos + new Vector3(0f, 0f, 0.5f), pawn.Map, callout, new Color(0.58f, 0.94f, 0.72f), 2.4f);
                }

                if (pawn.needs?.joy != null)
                {
                    bool isScheduledWorkout = pawn.timetable?.CurrentAssignment == GymDefOf.GymExp_WorkoutTime;
                    JoyTickFullJoyAction fullAct = (job.playerForced || isScheduledWorkout)
                        ? JoyTickFullJoyAction.None
                        : JoyTickFullJoyAction.EndJob;
                    JoyUtility.JoyTickCheckEnd(pawn, delta, fullAct, 0.95f);
                }
            };

            spot.AddFinishAction(delegate
            {
                CompGymEquipment eq = Equipment;
                Pawn lifter = Lifter;
                eq?.ClearActiveSpotter(pawn);

                if (ticksSpotted >= 350 && lifter != null && !lifter.Dead && lifter != pawn)
                {
                    if (GymDefOf.GymExp_SpottedWorkout != null)
                    {
                        pawn.needs?.mood?.thoughts?.memories?.TryGainMemory(GymDefOf.GymExp_SpottedWorkout);
                        lifter.needs?.mood?.thoughts?.memories?.TryGainMemory(GymDefOf.GymExp_SpottedWorkout);
                    }
                    if (GymDefOf.GymExp_GymBuddyOpinion != null)
                    {
                        pawn.needs?.mood?.thoughts?.memories?.TryGainMemory(GymDefOf.GymExp_GymBuddyOpinion, lifter);
                        lifter.needs?.mood?.thoughts?.memories?.TryGainMemory(GymDefOf.GymExp_GymBuddyOpinion, pawn);
                    }
                }
            });

            yield return spot;
        }
    }
}
