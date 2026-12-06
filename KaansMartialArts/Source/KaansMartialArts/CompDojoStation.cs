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

        public CompProperties_DojoStation Props => (CompProperties_DojoStation)props;

        public Pawn FighterA
        {
            get
            {
                if (fighterA != null && (!fighterA.Spawned || fighterA.Dead || fighterA.CurJob == null || fighterA.CurJob.targetA.Thing != parent))
                    fighterA = null;
                return fighterA;
            }
            set => fighterA = value;
        }

        public Pawn FighterB
        {
            get
            {
                if (fighterB != null && (!fighterB.Spawned || fighterB.Dead || fighterB.CurJob == null || fighterB.CurJob.targetA.Thing != parent))
                    fighterB = null;
                return fighterB;
            }
            set => fighterB = value;
        }

        public bool HasActiveUser => FighterA != null || FighterB != null;
        public bool HasOpenSparSlot => Props.isSparringArena && (FighterA == null || FighterB == null);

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
            int offX = isSecondFighter ? 1 : -1;
            if (b.def.size.x <= 2) offX = isSecondFighter ? 0 : -1;
            IntVec3 c = b.Position + new IntVec3(offX, 0, 0);
            if (c.InBounds(b.Map) && c.Standable(b.Map)) return c;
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
                if (partner != null && partner != selPawn && HasOpenSparSlot)
                {
                    IntVec3 standCell = GetSparStandCell(FighterA != null);
                    if (selPawn.CanReserveAndReach(standCell, PathEndMode.OnCell, Danger.Some))
                    {
                        yield return new FloatMenuOption(
                            "MA_OrderSparWith".Translate(partner.LabelShortCap, parent.LabelShort),
                            () =>
                            {
                                Job j = JobMaker.MakeJob(MartialArtsDefOf.MA_LiveSpar, parent, standCell);
                                j.playerForced = true;
                                selPawn.jobs.TryTakeOrderedJob(j, JobTag.Misc);
                            });
                    }
                    yield break;
                }

                if (HasOpenSparSlot)
                {
                    IntVec3 standCell = GetSparStandCell(false);
                    if (selPawn.CanReserveAndReach(standCell, PathEndMode.OnCell, Danger.Some))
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
