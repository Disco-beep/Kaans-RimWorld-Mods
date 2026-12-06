using System.Collections.Generic;
using RimWorld;
using UnityEngine;
using Verse;
using Verse.AI;

namespace KaansMartialArts
{
    public class JoyGiver_DojoTrain : JoyGiver_InteractBuilding
    {
        protected override bool CanInteractWith(Pawn pawn, Thing t, bool inBed)
        {
            if (!base.CanInteractWith(pawn, t, inBed)) return false;
            if (pawn.GetComp<CompMartialArts>() == null) return false;
            CompDojoStation st = t.TryGetComp<CompDojoStation>();
            if (st == null || st.Props.isSparringArena) return false;
            if (pawn.needs?.food != null && pawn.needs.food.CurLevelPercentage < 0.20f) return false;
            if (pawn.needs?.rest != null && pawn.needs.rest.CurLevelPercentage < 0.22f) return false;
            return true;
        }

        protected override Job TryGivePlayJob(Pawn pawn, Thing bestGame)
        {
            return JobMaker.MakeJob(MartialArtsDefOf.MA_DojoTrain, bestGame);
        }
    }

    public class JoyGiver_LiveSpar : JoyGiver
    {
        public override Job TryGiveJob(Pawn pawn)
        {
            if (pawn?.Map == null || !pawn.RaceProps.Humanlike || pawn.GetComp<CompMartialArts>() == null) return null;
            if (pawn.needs?.food != null && pawn.needs.food.CurLevelPercentage < 0.25f) return null;
            if (pawn.needs?.rest != null && pawn.needs.rest.CurLevelPercentage < 0.25f) return null;

            Building bestPartnerArena = null;
            Building bestEmptyArena = null;

            foreach (Building b in pawn.Map.listerBuildings.allBuildingsColonist)
            {
                if (b == null || !b.Spawned || b.IsForbidden(pawn)) continue;
                CompDojoStation st = b.TryGetComp<CompDojoStation>();
                if (st == null || !st.Props.isSparringArena || !st.HasOpenSparSlot) continue;

                IntVec3 stand = st.GetAvailableSparCell(pawn);
                if (!stand.IsValid) continue;

                if (st.HasActiveUser && st.FighterA != pawn && st.FighterB != pawn)
                {
                    bestPartnerArena = b;
                    break;
                }
                if (bestEmptyArena == null) bestEmptyArena = b;
            }

            Building chosen = bestPartnerArena ?? bestEmptyArena;
            if (chosen == null) return null;
            CompDojoStation cst = chosen.TryGetComp<CompDojoStation>();
            IntVec3 cell = cst.GetAvailableSparCell(pawn);
            if (!cell.IsValid) return null;
            return JobMaker.MakeJob(MartialArtsDefOf.MA_LiveSpar, chosen, cell);
        }
    }

    public class JobDriver_DojoTrain : JobDriver
    {
        private CompDojoStation Station => TargetThingA?.TryGetComp<CompDojoStation>();

        public override bool TryMakePreToilReservations(bool errorOnFailed)
        {
            return pawn.Reserve(job.targetA, job, 1, -1, null, errorOnFailed);
        }

        protected override IEnumerable<Toil> MakeNewToils()
        {
            this.FailOnDespawnedNullOrForbidden(TargetIndex.A);
            yield return Toils_Goto.GotoThing(TargetIndex.A, PathEndMode.InteractionCell);

            CompDojoStation st = Station;
            int dur = st?.Props.durationTicks ?? 2200;

            Toil train = ToilMaker.MakeToil("DojoTrain");
            train.defaultCompleteMode = ToilCompleteMode.Delay;
            train.defaultDuration = dur;
            train.socialMode = RandomSocialMode.Normal;
            train.handlingFacing = true;
            train.WithProgressBarToilDelay(TargetIndex.A);

            train.initAction = () => Station?.RegisterFighter(pawn);
            train.tickIntervalAction = delegate(int delta)
            {
                CompDojoStation compSt = Station;
                CompMartialArts ma = pawn.GetComp<CompMartialArts>();
                if (compSt == null || ma == null) return;
                compSt.RegisterFighter(pawn);

                float perTickMastery = (compSt.Props.masteryGainPerSession / Mathf.Max(600f, compSt.Props.durationTicks)) * delta;
                ma.AddMastery(ma.ActiveStyle, perTickMastery);
                pawn.skills?.Learn(SkillDefOf.Melee, compSt.Props.meleeXpPerTick * delta);

                if (pawn.Map != null && pawn.IsHashIntervalTick(50))
                    FleckMaker.ThrowDustPuff(TargetThingA.DrawPos, pawn.Map, 0.45f);

                if (pawn.needs?.joy != null)
                {
                    JoyTickFullJoyAction fullAct = job.playerForced ? JoyTickFullJoyAction.None : JoyTickFullJoyAction.EndJob;
                    JoyUtility.JoyTickCheckEnd(pawn, delta, fullAct, compSt.Props.joyGainFactor, TargetThingA as Building);
                }
            };
            train.AddFinishAction(() =>
            {
                Station?.ClearFighter(pawn);
                pawn.needs?.mood?.thoughts?.memories?.TryGainMemory(MartialArtsDefOf.MA_GoodTraining);
                RoomRoleWorker_Dojo.TryGiveImpressiveDojoThought(pawn, TargetThingA?.GetRoom());
            });
            yield return train;
        }
    }

    public class JobDriver_LiveSpar : JobDriver
    {
        private static readonly string[] SparCallouts = { "Clean jab!", "Nice slip!", "Guard up!", "Good round!", "Tap out!", "Sharp kick!" };
        private CompDojoStation Station => TargetThingA?.TryGetComp<CompDojoStation>();

        public override bool TryMakePreToilReservations(bool errorOnFailed)
        {
            return pawn.Reserve(job.targetB, job, 1, -1, null, errorOnFailed);
        }

        protected override IEnumerable<Toil> MakeNewToils()
        {
            this.FailOnDespawnedNullOrForbidden(TargetIndex.A);
            yield return Toils_Goto.GotoCell(TargetIndex.B, PathEndMode.OnCell);

            CompDojoStation st = Station;
            int dur = st?.Props.durationTicks ?? 2400;

            Toil spar = ToilMaker.MakeToil("LiveSparring");
            spar.defaultCompleteMode = ToilCompleteMode.Delay;
            spar.defaultDuration = dur;
            spar.socialMode = RandomSocialMode.SuperActive;
            spar.handlingFacing = true;
            spar.WithProgressBarToilDelay(TargetIndex.A);

            bool hadPartner = false;
            bool syncedRound = false;
            int ticksAloneAfterPartner = 0;

            spar.initAction = () => Station?.RegisterFighter(pawn);
            spar.tickIntervalAction = delegate(int delta)
            {
                CompDojoStation compSt = Station;
                CompMartialArts ma = pawn.GetComp<CompMartialArts>();
                if (compSt == null || ma == null) return;
                compSt.RegisterFighter(pawn);

                Pawn partner = compSt.FighterA == pawn ? compSt.FighterB : compSt.FighterA;
                bool hasPartner = compSt.HasTwoFighters && partner != null && partner != pawn;
                if (hasPartner)
                {
                    if (!syncedRound)
                    {
                        // Synchronize round timer when 2nd fighter enters so Fighter A never leaves mid-round!
                        syncedRound = true;
                        int targetRemaining = Mathf.Max(1400, dur - 200);
                        if (ticksLeftThisToil < targetRemaining)
                            ticksLeftThisToil = targetRemaining;
                    }
                    hadPartner = true;
                    ticksAloneAfterPartner = 0;
                }
                else if (hadPartner)
                {
                    // Partner left the ring -> cleanly bow out within 1 second (never punch empty air!)
                    ticksAloneAfterPartner += delta;
                    if (ticksAloneAfterPartner >= 60)
                    {
                        ReadyForNextToil();
                        return;
                    }
                }

                // Safety abort only on genuine emergency hunger/exhaustion
                if ((pawn.needs?.food != null && pawn.needs.food.CurLevelPercentage < 0.12f) ||
                    (pawn.needs?.rest != null && pawn.needs.rest.CurLevelPercentage < 0.12f))
                {
                    ReadyForNextToil();
                    return;
                }

                float partnerBonus = hasPartner ? 1.38f : 0.85f; // Live 2-pawn sparring trains faster than solo drills!
                if (hasPartner)
                {
                    CompMartialArts partnerMa = partner.GetComp<CompMartialArts>();
                    if (partnerMa != null && partnerMa.HighestMastery > ma.ActiveMastery + 15f)
                        partnerBonus *= 1.12f; // Sparring with a higher-belt mentor accelerates growth!
                }

                float perTickMastery = (compSt.Props.masteryGainPerSession * partnerBonus / Mathf.Max(600f, compSt.Props.durationTicks)) * delta;
                ma.AddMastery(ma.ActiveStyle, perTickMastery);
                pawn.skills?.Learn(SkillDefOf.Melee, compSt.Props.meleeXpPerTick * partnerBonus * delta);
                if (hasPartner) pawn.skills?.Learn(SkillDefOf.Social, 0.035f * delta);

                if (hasPartner && pawn.Map != null && compSt.TryConsumeSparCalloutCooldown(4.5f))
                {
                    MartialCombatEngine.ThrowCallout(pawn, SparCallouts.RandomElement(), MartialTechniqueCatalog.GetStyleColor(ma.ActiveStyle));
                    FleckMaker.ThrowDustPuff(TargetThingA.DrawPos, pawn.Map, 0.55f);
                }

                if (pawn.needs?.joy != null)
                {
                    // Never abandon an active 2-pawn sparring partner just because Joy hit 100%!
                    JoyTickFullJoyAction fullAct = (job.playerForced || hasPartner) ? JoyTickFullJoyAction.None : JoyTickFullJoyAction.EndJob;
                    JoyUtility.JoyTickCheckEnd(pawn, delta, fullAct, compSt.Props.joyGainFactor * (hasPartner ? 1.25f : 1f));
                }
            };
            spar.AddFinishAction(() =>
            {
                CompDojoStation compSt = Station;
                Pawn partner = compSt != null ? (compSt.FighterA == pawn ? compSt.FighterB : compSt.FighterA) : null;
                compSt?.ClearFighter(pawn);

                CompMartialArts ma = pawn.GetComp<CompMartialArts>();
                if (ma != null) ma.SparringSessions++;

                pawn.needs?.mood?.thoughts?.memories?.TryGainMemory(MartialArtsDefOf.MA_GreatSparring);
                if (partner != null && partner != pawn && MartialArtsDefOf.MA_SparringPartnerOpinion != null)
                {
                    pawn.needs?.mood?.thoughts?.memories?.TryGainMemory(MartialArtsDefOf.MA_SparringPartnerOpinion, partner);
                }
                RoomRoleWorker_Dojo.TryGiveImpressiveDojoThought(pawn, TargetThingA?.GetRoom());
            });
            yield return spar;
        }
    }
}
