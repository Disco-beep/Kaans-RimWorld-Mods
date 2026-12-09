using RimWorld;
using Verse;

namespace KaansMartialArts
{
    [DefOf]
    public static class MartialArtsDefOf
    {
        // Jobs & Joy
        public static JobDef MA_DojoTrain;
        public static JobDef MA_LiveSpar;
        public static JoyKindDef MA_MartialTraining;
        public static RoomRoleDef MA_DojoRoom;

        // Combat & Training Hediffs
        public static HediffDef MA_ChokedOut;
        public static HediffDef MA_LegCrippled;
        public static HediffDef MA_ArmLocked;
        public static HediffDef MA_EyeGouged;
        public static HediffDef MA_DefensiveGuard;
        public static HediffDef MA_CombatFocus;
        public static HediffDef MA_FightChampion;

        // Thoughts
        public static ThoughtDef MA_GoodTraining;
        public static ThoughtDef MA_GreatSparring;
        public static ThoughtDef MA_SparringPartnerOpinion;
        public static ThoughtDef MA_ImpressiveDojo;
        public static ThoughtDef MA_FightNightFun;
        public static ThoughtDef MA_FightChampionThought;
        public static ThoughtDef MA_BeltPromoted;

        // Apparel, Weapons & Ancient Research
        public static ThingDef MA_ChampionshipBelt;
        public static ThingDef MA_CombatBlindfold;
        public static ResearchProjectDef MA_Res_AncientPankration;
        public static ResearchProjectDef MA_Res_BlindMushin;
        public static ResearchProjectDef MA_Res_VictorianBartitsu;

        static MartialArtsDefOf()
        {
            DefOfHelper.EnsureInitializedInCtor(typeof(MartialArtsDefOf));
        }
    }
}
