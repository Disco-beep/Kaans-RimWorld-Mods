using System.Collections.Generic;
using RimWorld;
using UnityEngine;
using Verse;
using Verse.AI;

namespace GymExpansion
{
    public class CompProperties_GymEquipment : CompProperties
    {
        public GymWorkoutType workoutType = GymWorkoutType.Compound;
        public GymAnimKind animKind = GymAnimKind.None;
        public string exerciseCategory = "Compound";
        public string targetMuscles = "Full Body";
        public string activeTexPath = null;
        public float muscleGainPerDay = 2.4f;
        public float fatBurnPerDay = 1.2f;
        public float meleeXpPerTick = 0.03f;
        public float joyGainFactor = 1.0f;
        public float extraFoodFallPerTick = 0.000018f;
        public float extraRestFallPerTick = 0.000015f;
        public bool requiresPower = false;
        public int workoutDurationTicks = 2400;

        public CompProperties_GymEquipment()
        {
            compClass = typeof(CompGymEquipment);
        }
    }

    /// <summary>
    /// Custom Building subclass that instantly swaps to the bar-removed "_Active" Graphic_Multi
    /// the moment a colonist starts lifting/boxing, and restores the racked bar when finished!
    /// </summary>
    public class Building_GymEquipment : Building
    {
        private Graphic activeGraphic;
        private bool activeGraphicResolved;

        public override Graphic Graphic
        {
            get
            {
                CompGymEquipment eq = GetComp<CompGymEquipment>();
                if (eq != null && eq.HasActiveUser)
                {
                    Graphic ag = GetActiveGraphic(eq);
                    if (ag != null) return ag;
                }
                return base.Graphic;
            }
        }

        private Graphic GetActiveGraphic(CompGymEquipment eq)
        {
            if (!activeGraphicResolved)
            {
                activeGraphicResolved = true;
                string texPath = eq.Props.activeTexPath;
                if (!string.IsNullOrEmpty(texPath) && def?.graphicData != null)
                {
                    activeGraphic = GraphicDatabase.Get<Graphic_Multi>(
                        texPath,
                        ShaderDatabase.Cutout,
                        def.graphicData.drawSize,
                        DrawColor,
                        DrawColorTwo);
                }
            }
            return activeGraphic;
        }
    }

    public class CompGymEquipment : ThingComp
    {
        private Pawn activeUser;
        private Pawn activeSpotter;
        private int gravityTier; // 0 = 2G (Standard), 1 = 5G (Heavy), 2 = 10G (Extreme)

        public CompProperties_GymEquipment Props => (CompProperties_GymEquipment)props;

        public int GravityTier
        {
            get => gravityTier;
            set => gravityTier = Mathf.Clamp(value, 0, 2);
        }

        public float GravityGainMultiplier => Props.animKind != GymAnimKind.GravityChamber ? 1f : (gravityTier == 2 ? 1.75f : (gravityTier == 1 ? 1.35f : 1.0f));
        public float GravityDrainMultiplier => Props.animKind != GymAnimKind.GravityChamber ? 1f : (gravityTier == 2 ? 2.15f : (gravityTier == 1 ? 1.45f : 1.0f));
        public string GravityShortLabel => gravityTier == 2 ? "10G (Extreme)" : (gravityTier == 1 ? "5G (Heavy)" : "2G (Standard)");

        public override void PostExposeData()
        {
            base.PostExposeData();
            Scribe_Values.Look(ref gravityTier, "gym_gravityTier", 0);
        }

        public override string CompInspectStringExtra()
        {
            if (Props.animKind == GymAnimKind.GravityChamber)
            {
                int gainPct = Mathf.RoundToInt((GravityGainMultiplier - 1f) * 100f);
                int drainPct = Mathf.RoundToInt((GravityDrainMultiplier - 1f) * 100f);
                return "GymExp_GravityInspect".Translate(GravityShortLabel, gainPct, drainPct);
            }
            return base.CompInspectStringExtra();
        }

        public override IEnumerable<Gizmo> CompGetGizmosExtra()
        {
            foreach (Gizmo g in base.CompGetGizmosExtra()) yield return g;

            if (Props.animKind == GymAnimKind.GravityChamber && parent.Faction == Faction.OfPlayer)
            {
                yield return new Command_Action
                {
                    defaultLabel = "GymExp_GravityGizmoLabel".Translate(GravityShortLabel),
                    defaultDesc = "GymExp_GravityGizmoDesc".Translate(),
                    icon = ContentFinder<Texture2D>.Get("Things/Building/Gym/GravityChamber_north", false) ?? BaseContent.BadTex,
                    action = () =>
                    {
                        gravityTier = (gravityTier + 1) % 3;
                        Messages.Message("GymExp_GravityChangedMsg".Translate(GravityShortLabel), parent, MessageTypeDefOf.NeutralEvent, historical: false);
                    }
                };
            }
        }

        public bool SupportsSpotting =>
            Props.animKind == GymAnimKind.BenchPress ||
            Props.animKind == GymAnimKind.InclinePress ||
            Props.animKind == GymAnimKind.SquatRack ||
            Props.animKind == GymAnimKind.Deadlift;

        public Pawn ActiveUser
        {
            get
            {
                if (activeUser == null) return null;
                if (!activeUser.Spawned || activeUser.Dead || activeUser.CurJob == null || activeUser.CurJob.targetA.Thing != parent)
                {
                    activeUser = null;
                    return null;
                }
                return activeUser;
            }
        }

        public Pawn ActiveSpotter
        {
            get
            {
                if (activeSpotter == null) return null;
                if (!activeSpotter.Spawned || activeSpotter.Dead || activeSpotter.CurJob == null ||
                    activeSpotter.CurJob.def != GymDefOf.GymExp_SpotWorkout || activeSpotter.CurJob.targetA.Thing != parent)
                {
                    activeSpotter = null;
                    return null;
                }
                return activeSpotter;
            }
        }

        public bool HasActiveUser => ActiveUser != null;
        public bool HasActiveSpotter => ActiveSpotter != null;

        public void SetActiveUser(Pawn pawn)
        {
            activeUser = pawn;
        }

        public void ClearActiveUser(Pawn pawn)
        {
            if (activeUser == pawn) activeUser = null;
        }

        public void SetActiveSpotter(Pawn pawn)
        {
            activeSpotter = pawn;
        }

        public void ClearActiveSpotter(Pawn pawn)
        {
            if (activeSpotter == pawn) activeSpotter = null;
        }

        public override void PostDraw()
        {
            base.PostDraw();
            if (activeUser == null) return;

            if (!activeUser.Spawned || activeUser.Dead || activeUser.CurJob == null || activeUser.CurJob.targetA.Thing != parent)
            {
                activeUser = null;
                return;
            }

            Building b = parent as Building;
            if (b != null)
            {
                GymAnimationSystem.DrawAnimatedEquipmentOverlay(b, this, activeUser);
            }
        }

        public bool IsUsableNow(out string failReason)
        {
            failReason = null;
            if (Props.requiresPower)
            {
                CompPowerTrader power = parent.TryGetComp<CompPowerTrader>();
                if (power != null && !power.PowerOn)
                {
                    failReason = "NoPower".Translate();
                    return false;
                }
            }
            if (parent.IsForbidden(Faction.OfPlayer))
            {
                failReason = "CannotPrioritizeForbiddenOutsideAllowedArea".Translate();
                return false;
            }
            return true;
        }

        public override IEnumerable<FloatMenuOption> CompFloatMenuOptions(Pawn selPawn)
        {
            if (selPawn == null || !selPawn.RaceProps.Humanlike || selPawn.Dead || selPawn.Downed)
            {
                yield break;
            }

            if (selPawn.GetComp<CompPhysique>() == null) yield break;

            // Offer "Spot {Lifter}" right-click option whenever another colonist is lifting on a spot-eligible station!
            Building bldg = parent as Building;
            Pawn currentLifter = ActiveUser;
            if (SupportsSpotting && bldg != null && currentLifter != null && currentLifter != selPawn && !HasActiveSpotter)
            {
                IntVec3 spotCell = GymAnimationSystem.GetSpotterStandCell(bldg);
                if (spotCell.IsValid && selPawn.CanReserveAndReach(spotCell, PathEndMode.OnCell, Danger.Some))
                {
                    yield return new FloatMenuOption(
                        "GymExp_OrderSpot".Translate(currentLifter.LabelShortCap, parent.LabelShort),
                        () =>
                        {
                            Job spotJob = JobMaker.MakeJob(GymDefOf.GymExp_SpotWorkout, parent, spotCell, currentLifter);
                            selPawn.jobs.TryTakeOrderedJob(spotJob, JobTag.Misc);
                        });
                }
                yield break;
            }

            if (!selPawn.CanReserveAndReach(parent, PathEndMode.InteractionCell, Danger.Some))
            {
                yield return new FloatMenuOption("GymExp_CannotUse".Translate(parent.LabelShort), null);
                yield break;
            }

            if (!IsUsableNow(out string reason))
            {
                yield return new FloatMenuOption("GymExp_CannotUseReason".Translate(parent.LabelShort, reason), null);
                yield break;
            }

            if (Props.workoutType == GymWorkoutType.Scale)
            {
                yield return new FloatMenuOption("GymExp_OrderWeigh".Translate(parent.LabelShort), () =>
                {
                    Job job = JobMaker.MakeJob(GymDefOf.GymExp_WeighSelf, parent);
                    selPawn.jobs.TryTakeOrderedJob(job, JobTag.Misc);
                });
            }
            else if (Props.workoutType == GymWorkoutType.Recovery)
            {
                yield return new FloatMenuOption("GymExp_OrderRecovery".Translate(parent.LabelShort), () =>
                {
                    Job job = JobMaker.MakeJob(GymDefOf.GymExp_Recovery, parent);
                    selPawn.jobs.TryTakeOrderedJob(job, JobTag.Misc);
                });
            }
            else
            {
                yield return new FloatMenuOption("GymExp_OrderWorkout".Translate(parent.LabelShort), () =>
                {
                    Job job = JobMaker.MakeJob(GymDefOf.GymExp_Workout, parent);
                    selPawn.jobs.TryTakeOrderedJob(job, JobTag.Misc);
                });
            }
        }
    }
}
