using System;
using System.Collections.Generic;
using System.Reflection;
using HarmonyLib;
using RimWorld;
using Verse;

namespace KaansLivingSkills
{
    /// <summary>
    /// Zero-dependency RimTalk integration: registers {{pawn.specializations}} and
    /// shares earned skill specializations in RimTalk pawn context.
    /// </summary>
    public static class RimTalkCompat
    {
        private const string ModId = "kaan.livingskills";
        private static bool registered;

        public static void TryRegister()
        {
            if (registered) return;
            try
            {
                Type apiType = AccessTools.TypeByName("RimTalk.API.RimTalkPromptAPI");
                if (apiType == null) return;

                MethodInfo regMethod = AccessTools.Method(
                    apiType, "RegisterPawnVariable",
                    new[] { typeof(string), typeof(string), typeof(Func<Pawn, string>), typeof(string), typeof(int) });
                if (regMethod != null)
                {
                    regMethod.Invoke(null, new object[]
                    {
                        ModId,
                        "specializations",
                        (Func<Pawn, string>)FormatSpecializations,
                        "Pawn skill specializations and mastery ranks (Kaan's Living Skills)",
                        72
                    });
                }

                Type catPawnType = AccessTools.TypeByName("RimTalk.API.ContextCategories+Pawn");
                Type catStructType = AccessTools.TypeByName("RimTalk.API.ContextCategory");
                Type injectPosType = AccessTools.TypeByName("RimTalk.API.ContextHookRegistry+InjectPosition");
                if (catPawnType != null && catStructType != null && injectPosType != null)
                {
                    FieldInfo anchorField = AccessTools.Field(catPawnType, "Skills") ?? AccessTools.Field(catPawnType, "Traits") ?? AccessTools.Field(catPawnType, "Health");
                    MethodInfo injectMethod = AccessTools.Method(
                        apiType, "InjectPawnSection",
                        new[] { typeof(string), typeof(string), catStructType, injectPosType, typeof(Func<Pawn, string>), typeof(int) });
                    if (anchorField != null && injectMethod != null)
                    {
                        object anchorVal = anchorField.GetValue(null);
                        object afterVal = Enum.Parse(injectPosType, "After");
                        injectMethod.Invoke(null, new object[]
                        {
                            ModId, "living_skills", anchorVal, afterVal,
                            (Func<Pawn, string>)BuildContextSection, 62
                        });
                    }
                }

                registered = true;
                Log.Message("[Kaan's Living Skills] RimTalk detected — enabled {{pawn.specializations}} and dialogue expertise awareness.");
            }
            catch (Exception ex)
            {
                Log.Warning($"[Kaan's Living Skills] Optional RimTalk integration skipped: {ex.Message}");
            }
        }

        private static string BuildContextSection(Pawn pawn)
        {
            if (!(LivingSkillsMod.Settings?.enableRimTalkIntegration ?? true)) return null;
            string s = FormatSpecializations(pawn);
            return string.IsNullOrEmpty(s) ? null : $"Skill Specializations: {s}";
        }

        private static string FormatSpecializations(Pawn pawn)
        {
            if (pawn == null || !pawn.RaceProps.Humanlike || pawn.skills == null) return string.Empty;
            CompLivingSkills comp = pawn.GetComp<CompLivingSkills>();
            if (comp == null) return string.Empty;

            var list = new List<string>();
            foreach (SkillRecord sr in pawn.skills.skills)
            {
                if (sr?.def == null || sr.TotallyDisabled) continue;
                int rank = comp.GetActiveSpecRank(sr.def);
                if (rank <= 0) continue;
                SkillSpecDef spec = comp.GetActiveSpecDef(sr.def.defName);
                if (spec != null)
                    list.Add(rank >= 2 ? $"Master {spec.Title} ({sr.def.label})" : $"{spec.Title} ({sr.def.label})");
            }
            return string.Join(", ", list);
        }
    }
}
