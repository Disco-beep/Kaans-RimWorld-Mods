using System.Collections.Generic;
using RimWorld;
using UnityEngine;
using Verse;
using Verse.AI;

namespace GymExpansion
{
    public class JoyGiver_GymWorkout : JoyGiver_InteractBuilding
    {
        public override float GetChance(Pawn pawn)
        {
            float chance = base.GetChance(pawn);
            CompPhysique phys = pawn?.GetComp<CompPhysique>();
            if (phys != null)
            {
                if (phys.IsGymRat) chance *= 1.85f;
                if (phys.DailyWorkoutEnabled) chance *= 1.45f;
            }
            if (HospitalityCompat.IsVisitingGuest(pawn) && (GymExpansionMod.Settings?.allowGuestGymUse ?? true))
            {
                chance *= 1.40f;
            }
            return chance;
        }

        protected override bool CanInteractWith(Pawn pawn, Thing t, bool inBed)
        {
            if (!base.CanInteractWith(pawn, t, inBed)) return false;
            CompPhysique phys = pawn.GetComp<CompPhysique>();
            if (phys == null) return false;
            if (pawn.IsPrisoner && !(GymExpansionMod.Settings?.allowPrisonerGymUse ?? true)) return false;

            CompGymEquipment eq = t.TryGetComp<CompGymEquipment>();
            if (eq == null) return false;
            if (eq.Props.workoutType == GymWorkoutType.Scale) return false;
            if (!eq.IsUsableNow(out _)) return false;

            if (HospitalityCompat.IsVisitingGuest(pawn) && !HospitalityCompat.CanGuestUseAndAfford(pawn, eq, t))
            {
                return false;
            }

            // Recovery stations (Ice Bath / Sauna / Cryo-Recovery Pod) are usable even when sore or tired!
            if (eq.Props.workoutType == GymWorkoutType.Recovery)
            {
                return true;
            }

            // Avoid working out if starving, exhausted, or nursing a Muscle Strain
            if (pawn.needs?.food != null && pawn.needs.food.CurLevelPercentage < 0.18f) return false;
            if (pawn.needs?.rest != null && pawn.needs.rest.CurLevelPercentage < 0.22f) return false;
            if (pawn.health?.hediffSet?.HasHediff(GymDefOf.GymExp_MuscleStrain) == true) return false;

            // Gentle goal preference (never high enough to block colonists when only 1-2 stations exist!)
            if (phys.Goal == TrainingGoal.LeanCut && eq.Props.workoutType == GymWorkoutType.Compound && Rand.Value < 0.35f)
            {
                return false;
            }
            if (phys.Goal == TrainingGoal.MassBulk && eq.Props.workoutType == GymWorkoutType.Cardio && Rand.Value < 0.35f)
            {
                return false;
            }

            return true;
        }

        protected override Job TryGivePlayJob(Pawn pawn, Thing bestGame)
        {
            CompGymEquipment eq = bestGame.TryGetComp<CompGymEquipment>();
            if (eq != null && eq.Props.workoutType == GymWorkoutType.Recovery)
            {
                return JobMaker.MakeJob(GymDefOf.GymExp_Recovery, bestGame);
            }
            return JobMaker.MakeJob(def.jobDef, bestGame);
        }
    }

    public class JobDriver_GymWorkout : JobDriver
    {
        private CompGymEquipment Equipment => TargetThingA?.TryGetComp<CompGymEquipment>();

        public override bool TryMakePreToilReservations(bool errorOnFailed)
        {
            return pawn.Reserve(job.targetA, job, 1, -1, null, errorOnFailed);
        }

        protected override IEnumerable<Toil> MakeNewToils()
        {
            this.FailOnDespawnedNullOrForbidden(TargetIndex.A);
            this.FailOn(() =>
            {
                CompGymEquipment eq = Equipment;
                return eq == null || !eq.IsUsableNow(out _);
            });

            yield return Toils_Goto.GotoThing(TargetIndex.A, PathEndMode.InteractionCell);

            CompGymEquipment equip = Equipment;
            int duration = equip?.Props.workoutDurationTicks ?? 2400;

            Toil workout = ToilMaker.MakeToil("GymWorkout");
            workout.defaultCompleteMode = ToilCompleteMode.Delay;
            workout.defaultDuration = duration;
            workout.socialMode = RandomSocialMode.Normal;
            workout.handlingFacing = true;
            workout.WithProgressBarToilDelay(TargetIndex.A);

            workout.initAction = delegate
            {
                CompGymEquipment eq = Equipment;
                if (eq != null)
                {
                    eq.SetActiveUser(pawn);
                    pawn.Rotation = GymAnimationSystem.GetDesiredFacing(TargetThingA as Building, eq.Props.animKind);
                }
            };

            int workoutTicksSpent = 0;
            workout.tickIntervalAction = delegate(int delta)
            {
                workoutTicksSpent += delta;
                CompGymEquipment eq = Equipment;
                CompPhysique phys = pawn.GetComp<CompPhysique>();
                Building bldg = TargetThingA as Building;
                if (eq != null && phys != null)
                {
                    eq.SetActiveUser(pawn);
                    if (bldg != null)
                    {
                        pawn.Rotation = GymAnimationSystem.GetDesiredFacing(bldg, eq.Props.animKind);
                    }

                    CompProperties_GymEquipment props = eq.Props;
                    Room room = TargetThingA.GetRoom();
                    float gravGain = eq.GravityGainMultiplier;
                    float gravDrain = eq.GravityDrainMultiplier;
                    phys.ApplyWorkoutTick(props.workoutType, props.muscleGainPerDay * gravGain, props.fatBurnPerDay * gravGain, delta, room, eq.HasActiveSpotter);

                    if (props.meleeXpPerTick > 0f && pawn.skills != null)
                    {
                        pawn.skills.Learn(SkillDefOf.Melee, props.meleeXpPerTick * gravGain * delta);
                    }

                    // Synchronized effort flecks matched to actual animation impact / rep phases
                    if (pawn.Map != null && bldg != null)
                    {
                        if ((props.animKind == GymAnimKind.PunchingBag || props.animKind == GymAnimKind.BurlapSandbag) &&
                            pawn.IsHashIntervalTick(12) && GymAnimationSystem.IsBoxingImpactMoment(pawn))
                        {
                            Vector3 bagHit = GymAnimationSystem.LocalToWorld(bldg, 0.14f, 0.04f, bldg.DrawPos.y);
                            FleckMaker.ThrowDustPuff(bagHit, pawn.Map, 0.55f);
                        }
                        else if ((props.animKind == GymAnimKind.Deadlift || props.animKind == GymAnimKind.AtlasStone) &&
                            pawn.IsHashIntervalTick(12) && GymAnimationSystem.IsDeadliftTouchdownMoment(pawn))
                        {
                            Vector3 leftPlate = GymAnimationSystem.LocalToWorld(bldg, -0.45f, -0.12f, bldg.DrawPos.y);
                            Vector3 rightPlate = GymAnimationSystem.LocalToWorld(bldg, 0.45f, -0.12f, bldg.DrawPos.y);
                            FleckMaker.ThrowDustPuff(leftPlate, pawn.Map, 0.45f);
                            FleckMaker.ThrowDustPuff(rightPlate, pawn.Map, 0.45f);
                        }
                        else if (props.animKind == GymAnimKind.GravityChamber && pawn.IsHashIntervalTick(eq.GravityTier == 2 ? 12 : (eq.GravityTier == 1 ? 20 : 30)))
                        {
                            Vector3 glowPos = bldg.DrawPos + new Vector3(Rand.Range(-0.72f, 0.72f), 0f, Rand.Range(-0.72f, 0.72f));
                            FleckMaker.ThrowLightningGlow(glowPos, pawn.Map, 0.50f + eq.GravityTier * 0.18f);
                        }
                        else if (pawn.IsHashIntervalTick(75) &&
                            (props.animKind == GymAnimKind.SquatRack || props.animKind == GymAnimKind.BenchPress ||
                             props.animKind == GymAnimKind.InclinePress || props.animKind == GymAnimKind.LegPress ||
                             props.animKind == GymAnimKind.PullUpTower || props.animKind == GymAnimKind.TimberPullUp ||
                             props.animKind == GymAnimKind.LogPress || props.animKind == GymAnimKind.CalisthenicsSpot ||
                             props.animKind == GymAnimKind.Treadmill))
                        {
                            FleckMaker.ThrowAirPuffUp(pawn.DrawPos + new Vector3(0f, 0f, 0.25f), pawn.Map);
                        }
                    }

                    if (pawn.needs?.food != null)
                    {
                        pawn.needs.food.CurLevel = Mathf.Max(0f, pawn.needs.food.CurLevel - props.extraFoodFallPerTick * gravDrain * delta);
                    }
                    if (pawn.needs?.rest != null)
                    {
                        float restMult = pawn.health?.hediffSet?.HasHediff(GymDefOf.GymExp_PreWorkoutHigh) == true ? 0.55f : 1f;
                        pawn.needs.rest.CurLevel = Mathf.Max(0f, pawn.needs.rest.CurLevel - props.extraRestFallPerTick * gravDrain * restMult * delta);
                    }

                    if (pawn.needs?.joy != null)
                    {
                        bool isScheduledWorkout = pawn.timetable?.CurrentAssignment == GymDefOf.GymExp_WorkoutTime;
                        JoyTickFullJoyAction fullAction = (job.playerForced || phys.DailyWorkoutEnabled || isScheduledWorkout)
                            ? JoyTickFullJoyAction.None
                            : JoyTickFullJoyAction.EndJob;
                        JoyUtility.JoyTickCheckEnd(pawn, delta, fullAction, props.joyGainFactor, bldg);
                    }
                }
            };

            workout.AddFinishAction(delegate
            {
                CompGymEquipment eq = Equipment;
                bool wasSpotted = eq?.HasActiveSpotter ?? false;
                eq?.ClearActiveUser(pawn);

                CompPhysique phys = pawn.GetComp<CompPhysique>();
                if (eq != null && phys != null)
                {
                    phys.RegisterWorkoutCompleted(eq.Props.workoutType, eq.Props.animKind, TargetThingA?.GetRoom(), wasSpotted);
                }
                if (pawn.needs?.mood != null && !pawn.IsPrisoner)
                {
                    JoyUtility.TryGainRecRoomThought(pawn);
                }
                if (eq != null)
                {
                    HospitalityCompat.TryChargeGuestGymFee(pawn, TargetThingA, eq, workoutTicksSpent);
                }
            });

            yield return workout;
        }
    }

    public class JobDriver_GymRecovery : JobDriver
    {
        private CompGymEquipment Equipment => TargetThingA?.TryGetComp<CompGymEquipment>();

        public override bool TryMakePreToilReservations(bool errorOnFailed)
        {
            return pawn.Reserve(job.targetA, job, 1, -1, null, errorOnFailed);
        }

        protected override IEnumerable<Toil> MakeNewToils()
        {
            this.FailOnDespawnedNullOrForbidden(TargetIndex.A);
            this.FailOn(() =>
            {
                CompGymEquipment eq = Equipment;
                return eq == null || !eq.IsUsableNow(out _);
            });

            yield return Toils_Goto.GotoThing(TargetIndex.A, PathEndMode.InteractionCell);

            Toil recover = ToilMaker.MakeToil("GymRecovery");
            recover.defaultCompleteMode = ToilCompleteMode.Delay;
            recover.defaultDuration = Equipment?.Props.workoutDurationTicks ?? 1800;
            recover.socialMode = RandomSocialMode.Normal;
            recover.handlingFacing = true;
            recover.WithProgressBarToilDelay(TargetIndex.A);

            recover.initAction = delegate
            {
                CompGymEquipment eq = Equipment;
                if (eq != null)
                {
                    eq.SetActiveUser(pawn);
                    pawn.Rotation = GymAnimationSystem.GetDesiredFacing(TargetThingA as Building, eq.Props.animKind);
                }
            };

            int recoverTicksSpent = 0;
            recover.tickIntervalAction = delegate(int delta)
            {
                recoverTicksSpent += delta;
                CompGymEquipment eq = Equipment;
                Building bldg = TargetThingA as Building;
                if (eq == null) return;
                eq.SetActiveUser(pawn);
                if (bldg != null)
                {
                    pawn.Rotation = GymAnimationSystem.GetDesiredFacing(bldg, eq.Props.animKind);
                }

                // Steam rising directly off the Sauna stove rocks / cool mist off the Ice Bath
                if (pawn.Map != null && bldg != null && pawn.IsHashIntervalTick(36))
                {
                    if (eq.Props.animKind == GymAnimKind.Sauna)
                    {
                        Vector3 stovePos = GymAnimationSystem.LocalToWorld(bldg, 0.48f + Rand.Range(-0.14f, 0.14f), -0.22f + Rand.Range(-0.12f, 0.12f), bldg.DrawPos.y);
                        FleckMaker.ThrowSmoke(stovePos, pawn.Map, 0.72f);
                    }
                    else if (eq.Props.animKind == GymAnimKind.IceBath || eq.Props.animKind == GymAnimKind.CryoRecoveryPod)
                    {
                        Vector3 tubPos = GymAnimationSystem.LocalToWorld(bldg, Rand.Range(-0.20f, 0.20f), -0.05f + Rand.Range(-0.22f, 0.22f), bldg.DrawPos.y);
                        FleckMaker.ThrowAirPuffUp(tubPos, pawn.Map);
                    }
                }

                if (pawn.needs?.joy != null)
                {
                    bool isScheduledWorkout = pawn.timetable?.CurrentAssignment == GymDefOf.GymExp_WorkoutTime;
                    JoyTickFullJoyAction fullAction = (job.playerForced || isScheduledWorkout)
                        ? JoyTickFullJoyAction.None
                        : JoyTickFullJoyAction.EndJob;
                    JoyUtility.JoyTickCheckEnd(pawn, delta, fullAction, eq.Props.joyGainFactor, bldg);
                }
            };

            recover.AddFinishAction(delegate
            {
                CompGymEquipment eq = Equipment;
                eq?.ClearActiveUser(pawn);

                CompPhysique phys = pawn.GetComp<CompPhysique>();
                if (eq != null && phys != null)
                {
                    phys.RegisterRecoveryCompleted(eq.Props.animKind);
                }
                RoomRoleWorker_Gym.TryGiveImpressiveGymThought(pawn, TargetThingA?.GetRoom());
                if (eq != null)
                {
                    HospitalityCompat.TryChargeGuestGymFee(pawn, TargetThingA, eq, recoverTicksSpent);
                }
            });

            yield return recover;
        }
    }

    public class JobDriver_WeighSelf : JobDriver
    {
        public override bool TryMakePreToilReservations(bool errorOnFailed)
        {
            return pawn.Reserve(job.targetA, job, 1, -1, null, errorOnFailed);
        }

        protected override IEnumerable<Toil> MakeNewToils()
        {
            this.FailOnDespawnedNullOrForbidden(TargetIndex.A);
            yield return Toils_Goto.GotoThing(TargetIndex.A, PathEndMode.InteractionCell);

            Toil weigh = ToilMaker.MakeToil("WeighSelf");
            weigh.defaultCompleteMode = ToilCompleteMode.Delay;
            weigh.defaultDuration = 120;
            weigh.WithProgressBarToilDelay(TargetIndex.A);
            weigh.AddFinishAction(delegate
            {
                CompPhysique phys = pawn.GetComp<CompPhysique>();
                if (phys == null) return;

                phys.TryUpdateDynamicBodyType();

                if (pawn.Map != null)
                {
                    string readout = "GymExp_ScaleReadout".Translate(
                        phys.CurrentHeightCm.ToString("F0"),
                        phys.TotalWeightKg.ToString("F1"),
                        phys.BMI.ToString("F1"),
                        phys.CategoryLabel);
                    MoteMaker.ThrowText(pawn.DrawPos, pawn.Map, readout, phys.CategoryColor, 4.5f);
                }

                PhysiqueCategory cat = phys.Category;
                if (cat == PhysiqueCategory.ShreddedAthlete || cat == PhysiqueCategory.Athletic ||
                    cat == PhysiqueCategory.Muscular || cat == PhysiqueCategory.Powerhouse || cat == PhysiqueCategory.EnhancedTitan)
                {
                    pawn.needs?.mood?.thoughts?.memories?.TryGainMemory(GymDefOf.GymExp_GreatShape);
                }
                else if (cat == PhysiqueCategory.Obese || cat == PhysiqueCategory.Underweight)
                {
                    pawn.needs?.mood?.thoughts?.memories?.TryGainMemory(GymDefOf.GymExp_OutOfShape);
                }
            });

            yield return weigh;
        }
    }
}
