using RimWorld;
using Verse;

namespace KaansLivingTraits
{
    [DefOf]
    public static class LivingTraitsDefOf
    {
        public static ThoughtDef LT_TraitBreakthrough;
        public static ThoughtDef LT_OvercameLimit;

        static LivingTraitsDefOf()
        {
            DefOfHelper.EnsureInitializedInCtor(typeof(LivingTraitsDefOf));
        }
    }
}
