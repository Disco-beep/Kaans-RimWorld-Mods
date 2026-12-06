using System.Collections.Generic;
using RimWorld;
using Verse;

namespace GymExpansion
{
    public class RoomRoleWorker_Gym : RoomRoleWorker
    {
        public override float GetScore(Room room)
        {
            int equipmentCount = 0;
            int decorCount = 0;
            List<Thing> things = room.ContainedAndAdjacentThings;
            for (int i = 0; i < things.Count; i++)
            {
                Thing t = things[i];
                if (t == null) continue;
                if (t.TryGetComp<CompGymEquipment>() != null)
                {
                    equipmentCount++;
                }
                else if (t.def != null && t.def.defName.StartsWith("GymExp_"))
                {
                    decorCount++;
                }
            }

            if (equipmentCount < 2) return 0f;
            // Strong score so a real gym room cleanly beats RecRoom
            return equipmentCount * 18f + decorCount * 4f;
        }

        public static float GetGymRoomEfficiencyFactor(Room room)
        {
            if (room == null || room.PsychologicallyOutdoors) return 1f;
            if (room.Role != GymDefOf.GymExp_GymRoom) return 1f;

            int stageIndex = RoomStatDefOf.Impressiveness.GetScoreStageIndex(room.GetStat(RoomStatDefOf.Impressiveness));
            // Stage 0-9 -> +4% up to +25% training efficiency in a wondrous gym!
            return 1.04f + stageIndex * 0.024f;
        }

        public static void TryGiveImpressiveGymThought(Pawn pawn, Room room)
        {
            if (pawn?.needs?.mood?.thoughts?.memories == null || room == null || room.PsychologicallyOutdoors) return;
            if (room.Role != GymDefOf.GymExp_GymRoom || GymDefOf.GymExp_ImpressiveGym == null) return;

            int scoreStage = RoomStatDefOf.Impressiveness.GetScoreStageIndex(room.GetStat(RoomStatDefOf.Impressiveness));
            if (GymDefOf.GymExp_ImpressiveGym.stages != null &&
                scoreStage >= 0 && scoreStage < GymDefOf.GymExp_ImpressiveGym.stages.Count &&
                GymDefOf.GymExp_ImpressiveGym.stages[scoreStage] != null)
            {
                pawn.needs.mood.thoughts.memories.TryGainMemory(ThoughtMaker.MakeThought(GymDefOf.GymExp_ImpressiveGym, scoreStage));
            }
        }
    }
}
