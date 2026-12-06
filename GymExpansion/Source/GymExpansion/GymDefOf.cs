using RimWorld;
using Verse;

namespace GymExpansion
{
    [DefOf]
    public static class GymDefOf
    {
        public static JobDef GymExp_Workout;
        public static JobDef GymExp_WeighSelf;
        public static JobDef GymExp_Recovery;
        public static JobDef GymExp_SpotWorkout;

        public static JoyKindDef GymExp_Fitness;
        public static RoomRoleDef GymExp_GymRoom;
        public static TimeAssignmentDef GymExp_WorkoutTime;

        // Training, Recovery & Supplement Hediffs
        public static HediffDef GymExp_WorkoutPump;
        public static HediffDef GymExp_CardioEndurance;
        public static HediffDef GymExp_ProteinBoost;
        public static HediffDef GymExp_PreWorkoutHigh;
        public static HediffDef GymExp_MuscleSoreness;
        public static HediffDef GymExp_MuscleStrain;
        public static HediffDef GymExp_IceBathRecovery;
        public static HediffDef GymExp_SaunaRelaxed;
        public static HediffDef GymExp_CryoRegen;
        public static HediffDef GymExp_ColonyChampion;

        // Anabolic Steroid & Hormonal Strain Hediffs
        public static HediffDef GymExp_TestosteroneCycle;
        public static HediffDef GymExp_DianabolCycle;
        public static HediffDef GymExp_TrenboloneCycle;
        public static HediffDef GymExp_AnavarCycle;
        public static HediffDef GymExp_DecaCycle;
        public static HediffDef GymExp_WinstrolCycle;
        public static HediffDef GymExp_SteroidStrain;

        // Thoughts
        public static ThoughtDef GymExp_PostWorkoutGlow;
        public static ThoughtDef GymExp_GreatShape;
        public static ThoughtDef GymExp_OutOfShape;
        public static ThoughtDef GymExp_TrenRage;
        public static ThoughtDef GymExp_AnabolicConfidence;
        public static ThoughtDef GymExp_ImpressiveGym;
        public static ThoughtDef GymExp_NewPR;
        public static ThoughtDef GymExp_MissedGym;
        public static ThoughtDef GymExp_GymRatJoy;
        public static ThoughtDef GymExp_RecoveryBliss;
        public static ThoughtDef GymExp_SpottedWorkout;
        public static ThoughtDef GymExp_GymBuddyOpinion;
        public static ThoughtDef GymExp_LiftingMeetFun;
        public static ThoughtDef GymExp_ColonyChampionThought;

        // Traits
        public static TraitDef GymExp_GymRat;
        public static TraitDef GymExp_MetabolismType;

        // Apparel
        public static ThingDef GymExp_LiftingBelt;
        public static ThingDef GymExp_GymTankTop;
        public static ThingDef GymExp_AthleticTracksuit;

        static GymDefOf()
        {
            DefOfHelper.EnsureInitializedInCtor(typeof(GymDefOf));
        }
    }
}
