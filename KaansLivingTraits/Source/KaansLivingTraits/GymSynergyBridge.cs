using System;
using System.Reflection;
using HarmonyLib;
using Verse;

namespace KaansLivingTraits
{
    /// <summary>
    /// Zero-dependency reflection bridge into Kaan's Gym Expansion (when installed).
    /// Allows dedicated lifters to naturally earn Gym Rat and gain accelerated Tough / Jogger / Nimble growth!
    /// </summary>
    [StaticConstructorOnStartup]
    public static class GymSynergyBridge
    {
        public static readonly bool IsGymExpansionActive;

        private static readonly Type CompPhysiqueType;
        private static readonly PropertyInfo PropTotalWorkouts;
        private static readonly PropertyInfo PropCategory;

        static GymSynergyBridge()
        {
            try
            {
                CompPhysiqueType = AccessTools.TypeByName("GymExpansion.CompPhysique");
                if (CompPhysiqueType != null)
                {
                    PropTotalWorkouts = AccessTools.Property(CompPhysiqueType, "TotalWorkoutsCompleted");
                    PropCategory      = AccessTools.Property(CompPhysiqueType, "Category");
                    IsGymExpansionActive = PropTotalWorkouts != null;
                    if (IsGymExpansionActive)
                    {
                        Log.Message("[Kaan's Living Traits] Detected Kaan's Gym Expansion — Gym Rat organic trait evolution & athletic physique synergy ENABLED!");
                    }
                }
            }
            catch
            {
                IsGymExpansionActive = false;
            }
        }

        public static bool TryGetGymData(Pawn pawn, out int totalWorkouts, out string categoryName)
        {
            totalWorkouts = 0;
            categoryName = null;
            if (!IsGymExpansionActive || pawn == null || CompPhysiqueType == null) return false;
            try
            {
                var comps = pawn.AllComps;
                for (int i = 0; i < comps.Count; i++)
                {
                    if (CompPhysiqueType.IsInstanceOfType(comps[i]))
                    {
                        totalWorkouts = Convert.ToInt32(PropTotalWorkouts.GetValue(comps[i]));
                        categoryName = PropCategory?.GetValue(comps[i])?.ToString();
                        return true;
                    }
                }
            }
            catch { }
            return false;
        }
    }
}
