using System.Collections.Generic;
using RimWorld;
using UnityEngine;
using Verse;
using Verse.AI;

namespace KaansMartialArts
{
    public enum DojoStationKind
    {
        None,
        SpeedBag,
        WoodenDummy,
        MakiwaraPost,
        GrapplingDummy,
        HeavyTire,
        TatamiMat,
        BoxingRing,
        OctagonCage
    }

    public class CompProperties_DojoStation : CompProperties
    {
        public DojoStationKind stationKind = DojoStationKind.None;
        public bool isSparringArena = false;
        public MartialStyle primaryStyle = MartialStyle.Boxing;
        public string activeTexPath = null;
        public float masteryGainPerSession = 2.6f;
        public float meleeXpPerTick = 0.095f;
        public float joyGainFactor = 1.10f;
        public int durationTicks = 2300;

        public CompProperties_DojoStation()
        {
            compClass = typeof(CompDojoStation);
        }
    }

    public class Building_DojoStation : Building
    {
        private Graphic activeGraphic;
        private bool resolved;

        public override Graphic Graphic
        {
            get
            {
                CompDojoStation comp = GetComp<CompDojoStation>();
                if (comp != null && comp.HasActiveUser && !string.IsNullOrEmpty(comp.Props.activeTexPath))
                {
                    if (!resolved)
                    {
                        resolved = true;
                        activeGraphic = GraphicDatabase.Get<Graphic_Multi>(
                            comp.Props.activeTexPath, ShaderDatabase.Cutout, def.graphicData.drawSize, DrawColor, DrawColorTwo);
                    }
                    if (activeGraphic != null) return activeGraphic;
                }
                return base.Graphic;
            }
        }
    }

    public class CompDojoStation : ThingComp
    {
        private Pawn fighterA;
        private Pawn fighterB;
        private float nextSparCalloutRealTime;

        public CompProperties_DojoStation Props => (CompProperties_DojoStation)props;

        public bool TryConsumeSparCalloutCooldown(float realSeconds = 4.5f)
        {
            float now = Time.realtimeSinceStartup;
            if (now < nextSparCalloutRealTime) return false;
            nextSparCalloutRealTime = now + realSeconds;
            return true;
        }

        private bool IsValidStationFighter(Pawn p)
        {
            if (p == null || !p.Spawned || p.Dead || p.Downed) return false;
            if (p.CurJob == null || p.CurJob.targetA.Thing != parent) return false;
            JobDef jd = p.CurJobDef;
            return jd == MartialArtsDefOf.MA_LiveSpar || jd == MartialArtsDefOf.MA_DojoTrain;
        }

        public Pawn FighterA
        {
            get
            {
                if (fighterA != null && !IsValidStationFighter(fighterA))
                    fighterA = null;
                return fighterA;
            }
            set => fighterA = value;
        }

        public Pawn FighterB
        {
            get
            {
                if (fighterB != null && !IsValidStationFighter(fighterB))
                    fighterB = null;
                return fighterB;
            }
            set => fighterB = value;
        }

        public bool HasActiveUser => FighterA != null || FighterB != null;
        public bool HasTwoFighters =>
            FighterA != null && FighterB != null && FighterA != FighterB &&
            FighterA.pather?.MovingNow != true && FighterB.pather?.MovingNow != true &&
            FighterA.Position.DistanceToSquared(parent.Position) <= 16 &&
            FighterB.Position.DistanceToSquared(parent.Position) <= 16;
        public bool HasOpenSparSlot => Props.isSparringArena && (FighterA == null || FighterB == null);

        public IntVec3 GetAvailableSparCell(Pawn forPawn)
        {
            IntVec3 cellA = GetSparStandCell(false);
            IntVec3 cellB = GetSparStandCell(true);

            // If Slot A already has a fighter or its cell is already reserved by an incoming fighter, take Slot B!
            bool aTaken = (FighterA != null && FighterA != forPawn) ||
                          (forPawn?.Map != null && cellA.IsValid && !forPawn.CanReserve(cellA));
            if (!aTaken && cellA.IsValid && forPawn != null && forPawn.CanReserveAndReach(cellA, PathEndMode.OnCell, Danger.Some))
                return cellA;
            if (cellB.IsValid && forPawn != null && forPawn.CanReserveAndReach(cellB, PathEndMode.OnCell, Danger.Some))
                return cellB;
            return IntVec3.Invalid;
        }

        public void RegisterFighter(Pawn p)
        {
            if (FighterA == p || FighterB == p) return;
            if (FighterA == null) FighterA = p;
            else if (Props.isSparringArena && FighterB == null) FighterB = p;
        }

        public void ClearFighter(Pawn p)
        {
            if (fighterA == p) fighterA = null;
            if (fighterB == p) fighterB = null;
        }

        public bool IsSlotB(Pawn p) => FighterB == p && FighterA != p;

        public IntVec3 GetSparStandCell(bool isSecondFighter)
        {
            Building b = parent as Building;
            if (b == null || b.Map == null) return parent.InteractionCell;
            CellRect rect = b.OccupiedRect();
            int z = rect.CenterCell.z;
            int xA = rect.Width >= 4 ? rect.minX + 1 : rect.minX;
            int xB = rect.Width >= 4 ? rect.maxX - 1 : rect.maxX;
            if (xA == xB && rect.Width >= 2)
            {
                xA = rect.minX;
                xB = rect.maxX;
            }
            IntVec3 primary = new IntVec3(xA, 0, z);
            IntVec3 secondary = new IntVec3(xB, 0, z);
            IntVec3 c = isSecondFighter ? secondary : primary;
            if (c.InBounds(b.Map) && c.Standable(b.Map)) return c;
            foreach (IntVec3 cell in rect.Cells)
            {
                if (cell.InBounds(b.Map) && cell.Standable(b.Map))
                {
                    if (!isSecondFighter || cell != primary)
                        return cell;
                }
            }
            return b.InteractionCell;
        }

        public override void PostDraw()
        {
            base.PostDraw();
            if (!HasActiveUser) return;
            Building b = parent as Building;
            if (b != null)
            {
                MartialAnimationSystem.DrawStationOverlay(b, this);
            }
        }

        public override IEnumerable<FloatMenuOption> CompFloatMenuOptions(Pawn selPawn)
        {
            if (selPawn == null || !selPawn.RaceProps.Humanlike || selPawn.Dead || selPawn.Downed) yield break;
            if (selPawn.GetComp<CompMartialArts>() == null) yield break;
            if (parent.IsForbidden(Faction.OfPlayer)) yield break;

            if (Props.isSparringArena)
            {
                Pawn partner = FighterA ?? FighterB;
                IntVec3 standCell = GetAvailableSparCell(selPawn);
                if (partner != null && partner != selPawn && HasOpenSparSlot && standCell.IsValid)
                {
                    yield return new FloatMenuOption(
                        "MA_OrderSparWith".Translate(partner.LabelShortCap, parent.LabelShort),
                        () =>
                        {
                            Job j = JobMaker.MakeJob(MartialArtsDefOf.MA_LiveSpar, parent, standCell);
                            j.playerForced = true;
                            selPawn.jobs.TryTakeOrderedJob(j, JobTag.Misc);
                        });
                    yield break;
                }

                if (HasOpenSparSlot && standCell.IsValid)
                {
                    yield return new FloatMenuOption(
                        "MA_OrderPracticeArena".Translate(parent.LabelShort),
                        () =>
                        {
                            Job j = JobMaker.MakeJob(MartialArtsDefOf.MA_LiveSpar, parent, standCell);
                            j.playerForced = true;
                            selPawn.jobs.TryTakeOrderedJob(j, JobTag.Misc);
                        });
                }
            }
            else
            {
                if (selPawn.CanReserveAndReach(parent, PathEndMode.InteractionCell, Danger.Some))
                {
                    yield return new FloatMenuOption(
                        "MA_OrderTrain".Translate(parent.LabelShort),
                        () =>
                        {
                            Job j = JobMaker.MakeJob(MartialArtsDefOf.MA_DojoTrain, parent);
                            j.playerForced = true;
                            selPawn.jobs.TryTakeOrderedJob(j, JobTag.Misc);
                        });
                }
            }
        }
    }
}
