using System.Collections.Generic;
using RimWorld;
using UnityEngine;
using Verse;

namespace KaansLivingSkills
{
    public class CompProperties_LivingSkills : CompProperties
    {
        public CompProperties_LivingSkills()
        {
            compClass = typeof(CompLivingSkills);
        }
    }

    public class CompLivingSkills : ThingComp
    {
        public const int SpecUnlockLevel = 10;
        public const int MasterAscendLevel = 16;
        public const int RespecCooldownTicks = 60000 * 7; // 7 days

        private Dictionary<string, int> peakLevels = new Dictionary<string, int>();
        private Dictionary<string, int> chosenSpecs = new Dictionary<string, int>(); // skillDefName -> (int)SkillSpecBranch
        private Dictionary<string, int> lastRespecTicks = new Dictionary<string, int>();
        private HashSet<string> notifiedUnlock = new HashSet<string>();
        private HashSet<string> notifiedMaster = new HashSet<string>();

        // Transient Flow State & Mentorship tracking
        private string flowSkillDefName;
        private float flowIntensity; // 0..1
        private int lastFlowTick;
        private int lastMentoredMoteTick = -999999;
        private int mentorshipSessionsGiven;
        private int mentorshipSessionsReceived;

        private Pawn Pawn => parent as Pawn;

        public string FlowSkillDefName => flowSkillDefName;
        public float FlowIntensity => flowIntensity;
        public int MentorshipSessionsGiven => mentorshipSessionsGiven;
        public int MentorshipSessionsReceived => mentorshipSessionsReceived;

        public override void PostSpawnSetup(bool respawningAfterLoad)
        {
            base.PostSpawnSetup(respawningAfterLoad);
            SyncAllPeaks(silent: true);
        }

        public override void PostExposeData()
        {
            base.PostExposeData();
            Scribe_Collections.Look(ref peakLevels, "ls_peakLevels", LookMode.Value, LookMode.Value);
            Scribe_Collections.Look(ref chosenSpecs, "ls_chosenSpecs", LookMode.Value, LookMode.Value);
            Scribe_Collections.Look(ref lastRespecTicks, "ls_lastRespecTicks", LookMode.Value, LookMode.Value);
            Scribe_Collections.Look(ref notifiedUnlock, "ls_notifiedUnlock", LookMode.Value);
            Scribe_Collections.Look(ref notifiedMaster, "ls_notifiedMaster", LookMode.Value);
            Scribe_Values.Look(ref mentorshipSessionsGiven, "ls_mentorshipGiven", 0);
            Scribe_Values.Look(ref mentorshipSessionsReceived, "ls_mentorshipReceived", 0);

            if (Scribe.mode == LoadSaveMode.PostLoadInit)
            {
                if (peakLevels == null) peakLevels = new Dictionary<string, int>();
                if (chosenSpecs == null) chosenSpecs = new Dictionary<string, int>();
                if (lastRespecTicks == null) lastRespecTicks = new Dictionary<string, int>();
                if (notifiedUnlock == null) notifiedUnlock = new HashSet<string>();
                if (notifiedMaster == null) notifiedMaster = new HashSet<string>();
            }
        }

        public void SyncAllPeaks(bool silent = false)
        {
            Pawn p = Pawn;
            if (p?.skills?.skills == null) return;
            foreach (SkillRecord sr in p.skills.skills)
            {
                if (sr?.def == null || sr.TotallyDisabled) continue;
                RecordLevelObservation(sr.def, sr.GetLevel(includeAptitudes: false), silent);
            }
        }

        public void RecordLevelObservation(SkillDef def, int rawLevel, bool silent = false)
        {
            if (def == null) return;
            string key = def.defName;
            if (!peakLevels.TryGetValue(key, out int prevPeak) || rawLevel > prevPeak)
            {
                peakLevels[key] = rawLevel;
            }

            if (silent || Pawn == null || !Pawn.IsColonistPlayerControlled) return;
            if (!(LivingSkillsMod.Settings?.enableSpecializations ?? true)) return;

            if (rawLevel >= SpecUnlockLevel && GetChosenBranch(key) == SkillSpecBranch.None && !notifiedUnlock.Contains(key))
            {
                notifiedUnlock.Add(key);
                if (LivingSkillsMod.Settings?.showUnlockToasts ?? true)
                {
                    Messages.Message("LS_Msg_SpecUnlocked".Translate(Pawn.LabelShortCap, def.LabelCap), Pawn, MessageTypeDefOf.PositiveEvent, historical: false);
                }
            }

            if (rawLevel >= MasterAscendLevel && GetChosenBranch(key) != SkillSpecBranch.None && !notifiedMaster.Contains(key))
            {
                notifiedMaster.Add(key);
                SkillSpecDef spec = GetActiveSpecDef(key);
                if (spec != null)
                {
                    if (LivingSkillsDefOf.LS_MasteryBreakthrough != null)
                        Pawn.needs?.mood?.thoughts?.memories?.TryGainMemory(LivingSkillsDefOf.LS_MasteryBreakthrough);
                    if (LivingSkillsMod.Settings?.showUnlockToasts ?? true)
                    {
                        Messages.Message("LS_Msg_Rank2Ascended".Translate(Pawn.LabelShortCap, def.LabelCap, spec.Title), Pawn, MessageTypeDefOf.PositiveEvent, historical: true);
                    }
                }
            }
        }

        public int GetPeakLevel(SkillDef def)
        {
            if (def == null) return 0;
            int cur = Pawn?.skills?.GetSkill(def)?.GetLevel(includeAptitudes: false) ?? 0;
            if (!peakLevels.TryGetValue(def.defName, out int peak) || cur > peak)
            {
                peakLevels[def.defName] = cur;
                return cur;
            }
            return peak;
        }

        public bool IsBelowPeak(SkillDef def)
        {
            if (def == null || Pawn?.skills == null) return false;
            SkillRecord sr = Pawn.skills.GetSkill(def);
            if (sr == null || sr.TotallyDisabled) return false;
            return sr.GetLevel(includeAptitudes: false) < GetPeakLevel(def);
        }

        public int GetRustFloorLevel(SkillDef def)
        {
            int peak = GetPeakLevel(def);
            int drop = LivingSkillsMod.Settings?.maxRustDropBelowPeak ?? 3;
            return Mathf.Max(0, peak - drop);
        }

        public SkillSpecBranch GetChosenBranch(string skillDefName)
        {
            if (string.IsNullOrEmpty(skillDefName)) return SkillSpecBranch.None;
            if (chosenSpecs.TryGetValue(skillDefName, out int v))
                return (SkillSpecBranch)v;
            return SkillSpecBranch.None;
        }

        public SkillSpecDef GetActiveSpecDef(string skillDefName)
        {
            if (!(LivingSkillsMod.Settings?.enableSpecializations ?? true)) return null;
            SkillSpecBranch br = GetChosenBranch(skillDefName);
            if (br == SkillSpecBranch.None) return null;
            return SkillSpecializationCatalog.GetSpec(skillDefName, br);
        }

        public int GetActiveSpecRank(SkillDef def)
        {
            if (def == null || Pawn?.skills == null) return 0;
            if (!(LivingSkillsMod.Settings?.enableSpecializations ?? true)) return 0;
            if (GetChosenBranch(def.defName) == SkillSpecBranch.None) return 0;
            SkillRecord sr = Pawn.skills.GetSkill(def);
            if (sr == null || sr.TotallyDisabled) return 0;
            int effLvl = Mathf.Max(sr.GetLevel(includeAptitudes: false), GetPeakLevel(def) - 2);
            if (effLvl >= MasterAscendLevel) return 2;
            if (effLvl >= SpecUnlockLevel) return 1;
            return 0;
        }

        public bool CanSwitchSpec(string skillDefName, out float daysRemaining)
        {
            daysRemaining = 0f;
            if (LivingSkillsMod.Settings?.allowFreeRespec ?? false) return true;
            if (GetChosenBranch(skillDefName) == SkillSpecBranch.None) return true;
            if (!lastRespecTicks.TryGetValue(skillDefName, out int lastTick)) return true;
            int elapsed = Find.TickManager.TicksGame - lastTick;
            if (elapsed >= RespecCooldownTicks) return true;
            daysRemaining = (RespecCooldownTicks - elapsed) / 60000f;
            return false;
        }

        public bool TryChooseSpec(SkillDef def, SkillSpecBranch branch)
        {
            if (def == null || Pawn?.skills == null) return false;
            SkillRecord sr = Pawn.skills.GetSkill(def);
            if (sr == null || sr.TotallyDisabled) return false;
            int maxLvl = Mathf.Max(sr.GetLevel(includeAptitudes: false), GetPeakLevel(def));
            if (maxLvl < SpecUnlockLevel) return false;
            if (!CanSwitchSpec(def.defName, out _)) return false;

            SkillSpecBranch prev = GetChosenBranch(def.defName);
            chosenSpecs[def.defName] = (int)branch;
            if (prev != SkillSpecBranch.None && prev != branch)
            {
                lastRespecTicks[def.defName] = Find.TickManager.TicksGame;
            }
            if (prev == SkillSpecBranch.None && LivingSkillsDefOf.LS_MasteryBreakthrough != null)
            {
                Pawn.needs?.mood?.thoughts?.memories?.TryGainMemory(LivingSkillsDefOf.LS_MasteryBreakthrough);
            }
            if (maxLvl >= MasterAscendLevel) notifiedMaster.Add(def.defName);
            return true;
        }

        public int CountActiveSpecs()
        {
            if (Pawn?.skills?.skills == null) return 0;
            int c = 0;
            foreach (SkillRecord sr in Pawn.skills.skills)
            {
                if (sr?.def != null && !sr.TotallyDisabled && GetActiveSpecRank(sr.def) > 0) c++;
            }
            return c;
        }

        public int CountPendingSpecs()
        {
            if (!(LivingSkillsMod.Settings?.enableSpecializations ?? true) || Pawn?.skills?.skills == null) return 0;
            int c = 0;
            foreach (SkillRecord sr in Pawn.skills.skills)
            {
                if (sr?.def == null || sr.TotallyDisabled) continue;
                int lvl = Mathf.Max(sr.GetLevel(includeAptitudes: false), GetPeakLevel(sr.def));
                if (lvl >= SpecUnlockLevel && GetChosenBranch(sr.def.defName) == SkillSpecBranch.None) c++;
            }
            return c;
        }

        public int CountMasterSpecs()
        {
            if (Pawn?.skills?.skills == null) return 0;
            int c = 0;
            foreach (SkillRecord sr in Pawn.skills.skills)
            {
                if (sr?.def != null && !sr.TotallyDisabled && GetActiveSpecRank(sr.def) >= 2) c++;
            }
            return c;
        }

        public void RecordPracticeForFlow(SkillDef def, float xp)
        {
            if (!(LivingSkillsMod.Settings?.enableFlowState ?? true) || def == null || xp <= 0f) return;
            int now = Find.TickManager.TicksGame;
            if (flowSkillDefName == def.defName && (now - lastFlowTick) < 3500)
            {
                flowIntensity = Mathf.Clamp01(flowIntensity + Mathf.Min(0.06f, xp * 0.00055f));
            }
            else if (flowSkillDefName != def.defName)
            {
                flowSkillDefName = def.defName;
                flowIntensity = Mathf.Min(0.10f, xp * 0.0004f);
            }
            lastFlowTick = now;
        }

        public float GetFlowXpMultiplier(SkillDef def)
        {
            if (!(LivingSkillsMod.Settings?.enableFlowState ?? true) || def == null) return 1f;
            if (flowSkillDefName != def.defName) return 1f;
            if (Find.TickManager.TicksGame - lastFlowTick > 3500) { flowIntensity = 0f; return 1f; }
            return 1f + (flowIntensity * 0.15f);
        }

        public float GetFlowWorkSpeedBonus()
        {
            if (!(LivingSkillsMod.Settings?.enableFlowState ?? true)) return 0f;
            if (string.IsNullOrEmpty(flowSkillDefName) || flowIntensity <= 0.05f) return 0f;
            if (Find.TickManager.TicksGame - lastFlowTick > 3500) { flowIntensity = 0f; return 0f; }
            return flowIntensity * 0.06f;
        }

        public void RecordMentorshipReceived(Pawn mentor, SkillDef skill)
        {
            mentorshipSessionsReceived++;
            CompLivingSkills mentorComp = mentor?.GetComp<CompLivingSkills>();
            if (mentorComp != null) mentorComp.mentorshipSessionsGiven++;

            int now = Find.TickManager.TicksGame;
            if (now - lastMentoredMoteTick > 25000 && Pawn?.Map != null && mentor != null)
            {
                lastMentoredMoteTick = now;
                MoteMaker.ThrowText(Pawn.DrawPos, Pawn.Map, "LS_Mote_Mentored".Translate(mentor.LabelShortCap), new Color(0.45f, 0.94f, 0.62f), 3.6f);
                if (LivingSkillsDefOf.LS_MentoredSocial != null)
                    Pawn.needs?.mood?.thoughts?.memories?.TryGainMemory(LivingSkillsDefOf.LS_MentoredSocial, mentor);
                if (LivingSkillsDefOf.LS_ApprenticeSocial != null)
                    mentor.needs?.mood?.thoughts?.memories?.TryGainMemory(LivingSkillsDefOf.LS_ApprenticeSocial, Pawn);
                mentor.skills?.Learn(SkillDefOf.Social, 18f, direct: true);
            }
        }

        public float GetQualityBumpChance(SkillDef relevantSkill)
        {
            if (!(LivingSkillsMod.Settings?.enableSpecializations ?? true) || relevantSkill == null) return 0f;
            int rank = GetActiveSpecRank(relevantSkill);
            if (rank <= 0) return 0f;
            SkillSpecDef spec = GetActiveSpecDef(relevantSkill.defName);
            if (spec == null) return 0f;
            return rank >= 2 ? spec.QualityBumpChanceR2 : spec.QualityBumpChanceR1;
        }

        public void GetStatContribution(StatDef stat, out float offsetTotal, out float factorTotal, List<string> labels = null)
        {
            offsetTotal = 0f;
            factorTotal = 1f;
            if (stat == null || Pawn?.skills?.skills == null) return;

            if (LivingSkillsMod.Settings?.enableFlowState ?? true)
            {
                if (stat == StatDefOf.WorkSpeedGlobal)
                {
                    float flowB = GetFlowWorkSpeedBonus();
                    if (flowB > 0.005f)
                    {
                        factorTotal *= (1f + flowB);
                        labels?.Add($"Flow State ({flowSkillDefName})");
                    }
                }
            }

            if (!(LivingSkillsMod.Settings?.enableSpecializations ?? true)) return;
            string statName = stat.defName;
            bool drafted = Pawn.Drafted;

            foreach (SkillRecord sr in Pawn.skills.skills)
            {
                if (sr?.def == null || sr.TotallyDisabled) continue;
                int rank = GetActiveSpecRank(sr.def);
                if (rank <= 0) continue;
                SkillSpecDef spec = GetActiveSpecDef(sr.def.defName);
                if (spec == null) continue;

                for (int i = 0; i < spec.StatMods.Count; i++)
                {
                    SpecStatMod m = spec.StatMods[i];
                    if (m.StatDefName != statName) continue;
                    if (m.DraftedOnly && !drafted) continue;
                    float val = rank >= 2 ? m.Rank2Val : m.Rank1Val;
                    if (m.IsFactor) factorTotal *= (1f + val);
                    else offsetTotal += val;
                    labels?.Add(rank >= 2 ? $"Master {spec.Title}" : spec.Title);
                }
            }
        }

        public override void CompTickRare()
        {
            base.CompTickRare();
            if (Pawn == null || !Pawn.Spawned || Pawn.Dead) return;
            if (flowIntensity > 0f && Find.TickManager.TicksGame - lastFlowTick > 3500)
            {
                flowIntensity = Mathf.Max(0f, flowIntensity - 0.08f);
            }
        }
    }
}
