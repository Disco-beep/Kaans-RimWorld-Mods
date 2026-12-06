using System.Collections.Generic;
using System.Linq;
using RimWorld;
using UnityEngine;
using Verse;

namespace KaansMartialArts
{
    public class RoomRoleWorker_Dojo : RoomRoleWorker
    {
        public override float GetScore(Room room)
        {
            float score = 0f;
            var things = room.ContainedAndAdjacentThings;
            for (int i = 0; i < things.Count; i++)
            {
                if (things[i] is Building b && b.TryGetComp<CompDojoStation>() != null)
                    score += b.TryGetComp<CompDojoStation>().Props.isSparringArena ? 18f : 8f;
            }
            return score;
        }

        public static void TryGiveImpressiveDojoThought(Pawn pawn, Room room)
        {
            if (pawn == null || room == null || room.PsychologicallyOutdoors) return;
            if (room.Role != MartialArtsDefOf.MA_DojoRoom) return;
            int scoreStage = RoomStatDefOf.Impressiveness.GetScoreStageIndex(room.GetStat(RoomStatDefOf.Impressiveness));
            if (scoreStage >= 3 && MartialArtsDefOf.MA_ImpressiveDojo != null)
            {
                Thought_Memory mem = ThoughtMaker.MakeThought(MartialArtsDefOf.MA_ImpressiveDojo, Mathf.Min(scoreStage, 5));
                pawn.needs?.mood?.thoughts?.memories?.TryGainMemory(mem);
            }
        }
    }

    public class GameComponent_FightNight : GameComponent
    {
        private int lastFightNightTick = -999999;
        private const int CooldownTicks = 15 * 60000; // 15 in-game days

        public GameComponent_FightNight(Game game) { }

        public bool CanHostNow(out int daysRemaining)
        {
            int elapsed = Find.TickManager.TicksGame - lastFightNightTick;
            if (elapsed >= CooldownTicks) { daysRemaining = 0; return true; }
            daysRemaining = Mathf.CeilToInt((CooldownTicks - elapsed) / 60000f);
            return false;
        }

        public bool TryHostFightNight(Map map)
        {
            if (map == null || !CanHostNow(out _)) return false;

            List<Pawn> fighters = map.mapPawns.FreeColonistsSpawned
                .Where(p => !p.Dead && !p.Downed && p.GetComp<CompMartialArts>() != null)
                .OrderByDescending(p => ScoreFighter(p))
                .ToList();

            if (fighters.Count < 2)
            {
                Messages.Message("MA_FightNightNeedTwo".Translate(), MessageTypeDefOf.RejectInput, historical: false);
                return false;
            }

            Building arena = map.listerBuildings.allBuildingsColonist
                .FirstOrDefault(b => b.TryGetComp<CompDojoStation>()?.Props.isSparringArena == true);
            if (arena == null)
            {
                Messages.Message("MA_FightNightNeedArena".Translate(), MessageTypeDefOf.RejectInput, historical: false);
                return false;
            }

            lastFightNightTick = Find.TickManager.TicksGame;

            // Main Event: Top 2 fighters face off!
            Pawn f1 = fighters[0];
            Pawn f2 = fighters[1];
            float s1 = ScoreFighter(f1) * Rand.Range(0.86f, 1.14f);
            float s2 = ScoreFighter(f2) * Rand.Range(0.86f, 1.14f);

            Pawn winner = s1 >= s2 ? f1 : f2;
            Pawn runnerUp = s1 >= s2 ? f2 : f1;

            CompMartialArts winMa = winner.GetComp<CompMartialArts>();
            CompMartialArts loseMa = runnerUp.GetComp<CompMartialArts>();
            winMa.FightWins++;
            loseMa.FightLosses++;
            winMa.AddMastery(winMa.ActiveStyle, 4.5f);
            loseMa.AddMastery(loseMa.ActiveStyle, 2.5f);

            // Clear old champion hediff & crown new Colony Fight Champion!
            foreach (Pawn p in map.mapPawns.FreeColonistsSpawned)
            {
                Hediff old = p.health?.hediffSet?.GetFirstHediffOfDef(MartialArtsDefOf.MA_FightChampion);
                if (old != null) p.health.RemoveHediff(old);
                p.needs?.mood?.thoughts?.memories?.TryGainMemory(MartialArtsDefOf.MA_FightNightFun);
            }

            if (MartialArtsDefOf.MA_FightChampion != null)
            {
                Hediff champ = HediffMaker.MakeHediff(MartialArtsDefOf.MA_FightChampion, winner);
                champ.Severity = 1f;
                winner.health.AddHediff(champ);
            }
            if (MartialArtsDefOf.MA_FightChampionThought != null)
            {
                winner.needs?.mood?.thoughts?.memories?.TryGainMemory(MartialArtsDefOf.MA_FightChampionThought);
            }

            GymPhysiqueSnapshot winSnap = GymExpansionBridge.GetSnapshot(winner);
            string weightInfo = GymExpansionBridge.IsGymExpansionActive
                ? $" ({winSnap.WeightClassLabel}, {winSnap.WeightKg:F0} kg)"
                : $" ({winSnap.WeightClassLabel})";

            string body = "MA_FightNightLetterBody".Translate(
                winner.LabelShortCap,
                weightInfo,
                MartialTechniqueCatalog.GetStyleLabel(winMa.ActiveStyle),
                MartialTechniqueCatalog.GetBeltLabel(winMa.ActiveBelt),
                runnerUp.LabelShortCap,
                MartialTechniqueCatalog.GetStyleLabel(loseMa.ActiveStyle),
                arena.LabelShort);

            Find.LetterStack.ReceiveLetter("MA_FightNightLetterTitle".Translate(), body, LetterDefOf.PositiveEvent, winner);
            return true;
        }

        private static float ScoreFighter(Pawn p)
        {
            CompMartialArts ma = p.GetComp<CompMartialArts>();
            GymPhysiqueSnapshot snap = GymExpansionBridge.GetSnapshot(p);
            int melee = p.skills?.GetSkill(SkillDefOf.Melee)?.Level ?? 4;
            return (ma?.ActiveMastery ?? 0f) * 1.4f + melee * 4.5f + snap.MuscleRatio * 20f + (snap.IsEnhanced ? 14f : 0f);
        }

        public override void ExposeData()
        {
            base.ExposeData();
            Scribe_Values.Look(ref lastFightNightTick, "ma_lastFightNightTick", -999999);
        }
    }
}
