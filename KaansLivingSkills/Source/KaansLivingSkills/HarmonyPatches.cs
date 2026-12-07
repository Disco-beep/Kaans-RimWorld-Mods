using System;
using System.Collections.Generic;
using System.Reflection;
using HarmonyLib;
using RimWorld;
using UnityEngine;
using Verse;

namespace KaansLivingSkills
{
    public static class LivingSkillsHarmonyPatches
    {
        private static FieldInfo skillRecordPawnField;

        public static void Apply(Harmony harmony)
        {
            skillRecordPawnField = AccessTools.Field(typeof(SkillRecord), "pawn");

            // 1. SkillRecord.Learn(float xp, bool direct = false, bool ignoreLearnRate = false)
            MethodInfo learnMethod = AccessTools.Method(typeof(SkillRecord), nameof(SkillRecord.Learn));
            if (learnMethod != null)
            {
                harmony.Patch(
                    learnMethod,
                    prefix: new HarmonyMethod(typeof(LivingSkillsHarmonyPatches), nameof(Prefix_SkillRecord_Learn)),
                    postfix: new HarmonyMethod(typeof(LivingSkillsHarmonyPatches), nameof(Postfix_SkillRecord_Learn)));
            }

            // 2. QualityUtility.GenerateQualityCreatedByPawn(Pawn pawn, SkillDef relevantSkill, bool consumeInspiration = true)
            MethodInfo qualMethod = AccessTools.Method(
                typeof(QualityUtility),
                nameof(QualityUtility.GenerateQualityCreatedByPawn),
                new[] { typeof(Pawn), typeof(SkillDef), typeof(bool) })
                ?? AccessTools.Method(typeof(QualityUtility), nameof(QualityUtility.GenerateQualityCreatedByPawn), new[] { typeof(Pawn), typeof(SkillDef) });

            if (qualMethod != null)
            {
                harmony.Patch(
                    qualMethod,
                    postfix: new HarmonyMethod(typeof(LivingSkillsHarmonyPatches), nameof(Postfix_GenerateQualityCreatedByPawn)));
            }
        }

        private static Pawn GetSkillPawn(SkillRecord sr)
        {
            if (sr == null || skillRecordPawnField == null) return null;
            return skillRecordPawnField.GetValue(sr) as Pawn;
        }

        public static void Prefix_SkillRecord_Learn(SkillRecord __instance, ref float xp, bool direct)
        {
            if (__instance == null || __instance.def == null || __instance.TotallyDisabled) return;
            Pawn pawn = GetSkillPawn(__instance);
            if (pawn == null || !pawn.RaceProps.Humanlike) return;

            CompLivingSkills comp = pawn.GetComp<CompLivingSkills>();
            if (comp == null) return;

            LivingSkillsSettings s = LivingSkillsMod.Settings;
            if (s == null) return;

            int rawLevel = __instance.GetLevel(includeAptitudes: false);

            // A. Skill Rust / Decay Protection (negative XP)
            if (xp < 0f)
            {
                if (!s.enableMuscleMemory) return;

                int floorLevel = comp.GetRustFloorLevel(__instance.def);
                if (rawLevel <= floorLevel && __instance.xpSinceLastLevel <= 10f)
                {
                    xp = 0f;
                    return;
                }

                xp *= Mathf.Clamp(s.decayMultiplier, 0f, 1f);
                if (rawLevel <= floorLevel && (__instance.xpSinceLastLevel + xp) < 0f)
                {
                    xp = -Mathf.Max(0f, __instance.xpSinceLastLevel);
                }
                return;
            }

            // B. Positive XP: Muscle Memory Re-Learn + Flow State + Organic Mentorship
            if (xp <= 0f || direct) return;

            float mult = 1f;

            // 1. Muscle Memory Re-Learn Boost when below Peak Level
            if (s.enableMuscleMemory && comp.IsBelowPeak(__instance.def))
            {
                mult *= Mathf.Clamp(s.relearnMultiplier, 1f, 5f);
            }

            // 2. Flow State Momentum
            if (s.enableFlowState)
            {
                comp.RecordPracticeForFlow(__instance.def, xp);
                mult *= comp.GetFlowXpMultiplier(__instance.def);
            }

            // 3. Organic Mentorship Aura (friendly Lv 10+ Master >= 4 levels higher within 7 tiles)
            if (s.enableMentorship && pawn.Spawned && pawn.Map != null && pawn.Faction != null && pawn.IsColonistPlayerControlled)
            {
                Pawn mentor = FindNearbyMentor(pawn, __instance.def, rawLevel);
                if (mentor != null)
                {
                    int mentorLvl = mentor.skills.GetSkill(__instance.def).GetLevel(includeAptitudes: false);
                    float bonus = s.mentorshipBonusFraction;
                    if (mentorLvl >= CompLivingSkills.MasterAscendLevel) bonus += 0.20f;
                    mult *= (1f + bonus);
                    comp.RecordMentorshipReceived(mentor, __instance.def);
                }
            }

            xp *= mult;
        }

        public static void Postfix_SkillRecord_Learn(SkillRecord __instance, float xp)
        {
            if (xp <= 0f || __instance?.def == null || __instance.TotallyDisabled) return;
            Pawn pawn = GetSkillPawn(__instance);
            if (pawn == null || !pawn.RaceProps.Humanlike) return;
            CompLivingSkills comp = pawn.GetComp<CompLivingSkills>();
            if (comp == null) return;

            comp.RecordLevelObservation(__instance.def, __instance.GetLevel(includeAptitudes: false), silent: false);
        }

        private static Pawn FindNearbyMentor(Pawn apprentice, SkillDef skill, int apprenticeLevel)
        {
            Map map = apprentice.Map;
            if (map?.mapPawns == null) return null;
            List<Pawn> colonists = map.mapPawns.FreeColonistsSpawned;
            Pawn best = null;
            int bestLvl = 0;

            for (int i = 0; i < colonists.Count; i++)
            {
                Pawn other = colonists[i];
                if (other == null || other == apprentice || other.Dead || other.Downed || !other.Awake()) continue;
                if (other.Position.DistanceToSquared(apprentice.Position) > 49) continue; // within 7 tiles
                SkillRecord osr = other.skills?.GetSkill(skill);
                if (osr == null || osr.TotallyDisabled) continue;
                int olvl = osr.GetLevel(includeAptitudes: false);
                if (olvl >= CompLivingSkills.SpecUnlockLevel && olvl >= apprenticeLevel + 4 && olvl > bestLvl)
                {
                    bestLvl = olvl;
                    best = other;
                }
            }
            return best;
        }

        public static void Postfix_GenerateQualityCreatedByPawn(Pawn pawn, SkillDef relevantSkill, ref QualityCategory __result)
        {
            if (pawn == null || relevantSkill == null || !pawn.RaceProps.Humanlike) return;
            if (__result >= QualityCategory.Masterwork) return; // Never spam free Legendaries

            CompLivingSkills comp = pawn.GetComp<CompLivingSkills>();
            if (comp == null) return;

            float chance = comp.GetQualityBumpChance(relevantSkill);
            if (chance > 0.001f && Rand.Value < chance)
            {
                __result = (QualityCategory)Mathf.Min((int)QualityCategory.Masterwork, (int)__result + 1);
            }
        }
    }
}
