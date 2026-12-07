using System.Collections.Generic;
using HarmonyLib;
using RimWorld;
using Verse;

namespace KaansLivingSkills
{
    [StaticConstructorOnStartup]
    public static class LivingSkillsBootstrap
    {
        static LivingSkillsBootstrap()
        {
            InjectStatParts();

            Harmony harmony = new Harmony("kaan.livingskills");
            LivingSkillsHarmonyPatches.Apply(harmony);

            RimTalkCompat.TryRegister();

            Log.Message("[Kaan's Living Skills] Initialized v1.0.0: Muscle Memory & Rust Protection, 24 Lv 10/16 Skill Specializations, Organic Mentorship, Flow State & RimTalk support.");
        }

        private static void InjectStatParts()
        {
            var statsToPatch = new HashSet<string>(SkillSpecializationCatalog.AffectedStatDefNames)
            {
                "WorkSpeedGlobal"
            };

            foreach (string defName in statsToPatch)
            {
                StatDef stat = DefDatabase<StatDef>.GetNamedSilentFail(defName);
                if (stat == null) continue;
                if (stat.parts == null) stat.parts = new List<StatPart>();
                if (!stat.parts.Any(p => p is StatPart_LivingSkills))
                {
                    stat.parts.Add(new StatPart_LivingSkills { parentStat = stat });
                }
            }
        }
    }
}
