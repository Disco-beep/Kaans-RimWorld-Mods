using System.Collections.Generic;
using System.Linq;
using System.Text;
using RimWorld;
using UnityEngine;
using Verse;

namespace GymExpansion
{
    public class GameComponent_GymMeet : GameComponent
    {
        private const int CooldownTicks = 15 * 60000; // 15 in-game days
        private int lastMeetTick = -9999999;
        private int totalMeetsHosted;
        private Pawn currentChampion;

        public GameComponent_GymMeet(Game game) { }

        public Pawn CurrentChampion
        {
            get
            {
                if (currentChampion != null && (currentChampion.Dead || currentChampion.Destroyed ||
                    currentChampion.health?.hediffSet?.HasHediff(GymDefOf.GymExp_ColonyChampion) != true))
                {
                    currentChampion = null;
                }
                return currentChampion;
            }
        }

        public float CooldownDaysRemaining
        {
            get
            {
                int elapsed = Find.TickManager.TicksGame - lastMeetTick;
                if (elapsed >= CooldownTicks) return 0f;
                return (CooldownTicks - elapsed) / 60000f;
            }
        }

        public bool CanHostMeet(Map map, out string failReason)
        {
            failReason = null;
            if (map == null)
            {
                failReason = "No active colony map.";
                return false;
            }

            float cd = CooldownDaysRemaining;
            if (cd > 0.05f)
            {
                failReason = "GymExp_MeetCooldown".Translate(cd.ToString("F1"));
                return false;
            }

            bool hasGymMachine = map.listerBuildings.allBuildingsColonist.Any(b =>
            {
                CompGymEquipment eq = b?.TryGetComp<CompGymEquipment>();
                return eq != null && eq.Props.workoutType != GymWorkoutType.Scale && eq.Props.workoutType != GymWorkoutType.Recovery;
            });
            if (!hasGymMachine)
            {
                failReason = "GymExp_MeetNeedMachine".Translate();
                return false;
            }

            List<Pawn> eligible = GetEligibleCompetitors(map);
            if (eligible.Count < 2)
            {
                failReason = "GymExp_MeetNeedColonists".Translate();
                return false;
            }

            return true;
        }

        public static List<Pawn> GetEligibleCompetitors(Map map)
        {
            if (map == null) return new List<Pawn>();
            return map.mapPawns.FreeColonistsSpawned
                .Where(p => p != null && p.RaceProps.Humanlike && !p.Dead && !p.Downed && !p.InMentalState &&
                            (p.ageTracker == null || p.ageTracker.AgeBiologicalYears >= 13) &&
                            p.GetComp<CompPhysique>() != null)
                .ToList();
        }

        public void HostLiftingMeet(Map map)
        {
            if (!CanHostMeet(map, out _)) return;

            List<Pawn> competitors = GetEligibleCompetitors(map);
            if (competitors.Count < 2) return;

            lastMeetTick = Find.TickManager.TicksGame;
            totalMeetsHosted++;

            var results = new List<(Pawn pawn, float bench, float squat, float dead, float total, int prsBroken)>();

            foreach (Pawn p in competitors)
            {
                CompPhysique phys = p.GetComp<CompPhysique>();
                phys.EnsureInitialized();

                float adrenaline = Rand.Range(0.98f, 1.08f);
                float bench = Round25(phys.EstimateMachinePerformance(GymAnimKind.BenchPress) * adrenaline);
                float squat = Round25(phys.EstimateMachinePerformance(GymAnimKind.SquatRack) * adrenaline);
                float dead  = Round25(phys.EstimateMachinePerformance(GymAnimKind.Deadlift) * adrenaline);

                int broken = 0;
                if (bench >= phys.GetMachinePR(GymAnimKind.BenchPress) + 2.5f) { phys.SetMachinePR(GymAnimKind.BenchPress, bench); broken++; }
                if (squat >= phys.GetMachinePR(GymAnimKind.SquatRack)  + 2.5f) { phys.SetMachinePR(GymAnimKind.SquatRack, squat); broken++; }
                if (dead  >= phys.GetMachinePR(GymAnimKind.Deadlift)   + 2.5f) { phys.SetMachinePR(GymAnimKind.Deadlift, dead); broken++; }

                if (broken > 0 && GymDefOf.GymExp_NewPR != null)
                {
                    p.needs?.mood?.thoughts?.memories?.TryGainMemory(GymDefOf.GymExp_NewPR);
                }

                if (GymDefOf.GymExp_LiftingMeetFun != null)
                {
                    p.needs?.mood?.thoughts?.memories?.TryGainMemory(GymDefOf.GymExp_LiftingMeetFun);
                }
                if (p.needs?.joy != null)
                {
                    p.needs.joy.GainJoy(0.35f, GymDefOf.GymExp_Fitness ?? JoyKindDefOf.Social);
                }

                results.Add((p, bench, squat, dead, bench + squat + dead, broken));
            }

            results = results.OrderByDescending(r => r.total).ToList();
            var winner = results[0];

            // Clear old champion hediff from any previous holder
            foreach (Pawn p in PawnsFinder.AllMapsCaravansAndTravellingTransporters_Alive_Colonists)
            {
                Hediff old = p.health?.hediffSet?.GetFirstHediffOfDef(GymDefOf.GymExp_ColonyChampion);
                if (old != null) p.health.RemoveHediff(old);
            }

            // Crown new Colony Strongest Champion!
            currentChampion = winner.pawn;
            if (GymDefOf.GymExp_ColonyChampion != null && winner.pawn.health != null)
            {
                Hediff champ = HediffMaker.MakeHediff(GymDefOf.GymExp_ColonyChampion, winner.pawn);
                champ.Severity = 1f;
                winner.pawn.health.AddHediff(champ);
            }
            if (GymDefOf.GymExp_ColonyChampionThought != null)
            {
                winner.pawn.needs?.mood?.thoughts?.memories?.TryGainMemory(GymDefOf.GymExp_ColonyChampionThought);
            }
            if (winner.pawn.Map != null)
            {
                MoteMaker.ThrowText(winner.pawn.DrawPos, winner.pawn.Map,
                    "GymExp_MeetWinnerMote".Translate(winner.total.ToString("F1")),
                    new Color(1f, 0.85f, 0.22f), 5.5f);
            }

            // Build podium letter
            var sb = new StringBuilder();
            sb.AppendLine("GymExp_MeetLetterIntro".Translate(totalMeetsHosted, competitors.Count));
            sb.AppendLine();

            int podiumCount = Mathf.Min(results.Count, 5);
            for (int i = 0; i < podiumCount; i++)
            {
                var r = results[i];
                string place = i == 0 ? "1st (CHAMPION)" : (i == 1 ? "2nd" : (i == 2 ? "3rd" : $"{i + 1}th"));
                string prNote = r.prsBroken > 0 ? $" [+{r.prsBroken} PR!]" : "";
                sb.AppendLine($"  {place}: {r.pawn.LabelShortCap} — {r.total:F1} kg total (Bench {r.bench:F1} / Squat {r.squat:F1} / Deadlift {r.dead:F1}){prNote}");
            }

            sb.AppendLine();
            sb.AppendLine("GymExp_MeetLetterOutro".Translate(winner.pawn.LabelShortCap));

            Find.LetterStack.ReceiveLetter(
                "GymExp_MeetLetterTitle".Translate(winner.pawn.LabelShortCap),
                sb.ToString().TrimEnd(),
                LetterDefOf.PositiveEvent,
                winner.pawn);
        }

        private static float Round25(float v) => Mathf.Round(v / 2.5f) * 2.5f;

        public override void ExposeData()
        {
            base.ExposeData();
            Scribe_Values.Look(ref lastMeetTick, "gym_lastMeetTick", -9999999);
            Scribe_Values.Look(ref totalMeetsHosted, "gym_totalMeetsHosted", 0);
            Scribe_References.Look(ref currentChampion, "gym_currentChampion");
        }
    }
}
