using RimWorld;

namespace KaansLivingSkills
{
    [DefOf]
    public static class LivingSkillsDefOf
    {
        public static ThoughtDef LS_MentoredSocial;
        public static ThoughtDef LS_ApprenticeSocial;
        public static ThoughtDef LS_MasteryBreakthrough;

        static LivingSkillsDefOf()
        {
            DefOfHelper.EnsureInitializedInCtor(typeof(LivingSkillsDefOf));
        }
    }
}
