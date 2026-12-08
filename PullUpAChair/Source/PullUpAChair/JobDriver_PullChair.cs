using System.Collections.Generic;
using RimWorld;
using UnityEngine;
using Verse;
using Verse.AI;
using Verse.Sound;

namespace PullUpAChair
{
    public class JobDriver_PullChair : JobDriver
    {
        private Building heldChair;
        private Rot4 savedOriginalRot = Rot4.South;

        public Building HeldChair => heldChair;
        private Building TargetChair => TargetThingA as Building;
        private IntVec3 DestCell => TargetB.Cell;
        private Building TargetStation => TargetThingC as Building;

        public override void ExposeData()
        {
            base.ExposeData();
            if (Scribe.mode == LoadSaveMode.Saving && heldChair != null && heldChair.Spawned)
            {
                // Safety: never double-save a spawned chair via Scribe_Deep
                Building nullRef = null;
                Scribe_Deep.Look(ref nullRef, "puc_heldChair");
            }
            else
            {
                Scribe_Deep.Look(ref heldChair, "puc_heldChair");
            }
            Scribe_Values.Look(ref savedOriginalRot, "puc_savedOriginalRot", Rot4.South);
        }

        public override bool TryMakePreToilReservations(bool errorOnFailed)
        {
            // errorOnFailed: false guarantees silent graceful fallback if another pawn grabbed the chair first
            return pawn.Reserve(job.targetA, job, 1, -1, null, errorOnFailed: false)
                && pawn.Reserve(job.targetB, job, 1, -1, null, errorOnFailed: false);
        }

        protected override IEnumerable<Toil> MakeNewToils()
        {
            AddFinishAction(condition =>
            {
                if (heldChair != null)
                {
                    DropHeldChairSafely(pawn.PositionHeld, savedOriginalRot, playEffects: false);
                }
            });

            // 1. Walk to the idle chair (only fail if chair disappears before we pick it up!)
            Toil gotoChair = Toils_Goto.GotoThing(TargetIndex.A, PathEndMode.Touch);
            gotoChair.FailOn(() => heldChair == null && (TargetChair == null || !TargetChair.Spawned || TargetChair.IsForbidden(pawn)));
            yield return gotoChair;

            // 2. Brief natural grab delay, then pick up the chair cleanly without destroying/minifying its identity
            Toil grabDelay = Toils_General.Wait(14);
            grabDelay.FailOn(() => heldChair == null && (TargetChair == null || !TargetChair.Spawned || TargetChair.IsForbidden(pawn)));
            yield return grabDelay;

            Toil pickup = Toils_General.Do(() =>
            {
                if (heldChair != null) return;
                Building chair = TargetChair;
                Map map = pawn?.Map;
                if (chair == null || !chair.Spawned || map == null)
                {
                    EndJobWith(JobCondition.Incompletable);
                    return;
                }

                // Final safety re-check right at pickup moment (ignore our own pawn standing on the chair)
                Pawn occupant = chair.Position.GetFirstPawn(map);
                if ((occupant != null && occupant != pawn) || !ChairPullUtility.CanPlaceChairAt(DestCell, map))
                {
                    EndJobWith(JobCondition.Incompletable);
                    return;
                }

                savedOriginalRot = chair.Rotation;
                chair.def.soundPickup?.PlayOneShot(new TargetInfo(chair.Position, map));
                chair.DeSpawn(DestroyMode.Vanish);
                heldChair = chair;
            });
            yield return pickup;

            // 3. Carry the chair visibly to the workbench / dining table seat cell!
            Toil carryToDest = Toils_Goto.GotoCell(TargetIndex.B, PathEndMode.OnCell);
            carryToDest.FailOn(() => heldChair == null);
            yield return carryToDest;

            // 4. Turn toward the bench/table and set the chair cleanly down!
            Toil placeDelay = Toils_General.Wait(10);
            placeDelay.initAction = () =>
            {
                if (TargetStation != null)
                {
                    pawn.rotationTracker.FaceTarget(TargetStation);
                }
            };
            yield return placeDelay;

            Toil placeChair = Toils_General.Do(() =>
            {
                if (heldChair == null) return;
                Rot4 desiredRot = ChairPullUtility.GetFacingToward(DestCell, TargetStation);
                DropHeldChairSafely(DestCell, desiredRot, playEffects: true);
            });
            yield return placeChair;
        }

        private void DropHeldChairSafely(IntVec3 preferredCell, Rot4 preferredRot, bool playEffects)
        {
            if (heldChair == null) return;
            Building chair = heldChair;
            heldChair = null;
            if (chair.Destroyed || chair.Spawned) return;

            Map map = pawn?.MapHeld ?? Find.CurrentMap;
            if (map == null) return;

            IntVec3 dropCell = preferredCell;
            if (!dropCell.IsValid || !ChairPullUtility.CanPlaceChairAt(dropCell, map))
            {
                dropCell = ChairPullUtility.FindNearestDropCell(pawn != null ? pawn.PositionHeld : preferredCell, map);
            }

            if (dropCell.IsValid)
            {
                Rot4 finalRot = chair.def.rotatable ? preferredRot : Rot4.North;
                GenSpawn.Spawn(chair, dropCell, map, finalRot, WipeMode.VanishOrMoveAside, respawningAfterLoad: false);
                if (playEffects)
                {
                    SoundDef sfx = chair.def.soundPickup ?? SoundDefOf.Designate_PlaceBuilding;
                    sfx?.PlayOneShot(new TargetInfo(dropCell, map));
                    FleckMaker.ThrowDustPuff(dropCell.ToVector3Shifted(), map, 0.45f);
                    if (PullUpAChairMod.Settings?.showGrabCallout == true)
                    {
                        MoteMaker.ThrowText(dropCell.ToVector3Shifted() + new Vector3(0f, 0f, 0.35f), map, "PUC_PulledMote".Translate(), new Color(0.88f, 0.94f, 1f), 2.4f);
                    }
                }
            }
            else
            {
                // Ultimate fallback: minify and drop near pawn so a chair can NEVER be lost!
                MinifiedThing mini = chair.MakeMinified();
                GenPlace.TryPlaceThing(mini, pawn != null ? pawn.PositionHeld : preferredCell, map, ThingPlaceMode.Near);
            }
        }
    }
}
