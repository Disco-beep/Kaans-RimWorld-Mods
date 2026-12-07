using System.Collections.Generic;
using RimWorld;
using UnityEngine;
using Verse;

namespace KaansLivingSkills
{
    public class ITab_Pawn_LivingSkills : ITab
    {
        private static readonly Vector2 WinSize = new Vector2(465f, 560f);
        private Vector2 scrollPos;

        public ITab_Pawn_LivingSkills()
        {
            size = WinSize;
            labelKey = "LS_TabLabel";
        }

        public override bool IsVisible
        {
            get
            {
                Pawn p = SelPawn;
                return p != null && p.RaceProps.Humanlike && p.skills != null && p.GetComp<CompLivingSkills>() != null;
            }
        }

        protected override void FillTab()
        {
            Pawn pawn = SelPawn;
            CompLivingSkills comp = pawn?.GetComp<CompLivingSkills>();
            if (comp == null || pawn.skills == null) return;
            comp.SyncAllPeaks(silent: true);

            Rect outer = new Rect(0f, 0f, size.x, size.y).ContractedBy(12f);
            float y = outer.y;

            Text.Font = GameFont.Medium;
            GUI.color = new Color(0.96f, 0.84f, 0.44f);
            Widgets.Label(new Rect(outer.x, y, outer.width - 130f, 28f), $"{pawn.LabelShortCap} — Living Skills");
            Text.Font = GameFont.Tiny;
            Text.Anchor = TextAnchor.MiddleRight;
            GUI.color = new Color(0.66f, 0.88f, 0.96f);
            Widgets.Label(new Rect(outer.xMax - 130f, y, 130f, 28f),
                $"Specs: {comp.CountActiveSpecs()} | Mentored: {comp.MentorshipSessionsReceived}");
            Text.Anchor = TextAnchor.UpperLeft;
            GUI.color = Color.white;
            Text.Font = GameFont.Small;
            y += 30f;

            // Flow State banner if active
            if ((LivingSkillsMod.Settings?.enableFlowState ?? true) && !string.IsNullOrEmpty(comp.FlowSkillDefName) && comp.FlowIntensity > 0.08f)
            {
                Rect flowBar = new Rect(outer.x, y, outer.width, 20f);
                Widgets.DrawBoxSolid(flowBar, new Color(0.14f, 0.22f, 0.26f));
                Widgets.DrawBoxSolid(new Rect(flowBar.x + 1f, flowBar.y + 1f, (flowBar.width - 2f) * comp.FlowIntensity, flowBar.height - 2f), new Color(0.24f, 0.68f, 0.82f, 0.55f));
                Text.Font = GameFont.Tiny;
                Text.Anchor = TextAnchor.MiddleCenter;
                Widgets.Label(flowBar, "LS_FlowActive".Translate(comp.FlowSkillDefName, Mathf.RoundToInt(comp.FlowIntensity * 100f)));
                Text.Anchor = TextAnchor.UpperLeft;
                Text.Font = GameFont.Small;
                y += 24f;
            }

            Widgets.DrawLineHorizontal(outer.x, y, outer.width);
            y += 6f;

            List<SkillRecord> skills = pawn.skills.skills;
            Rect listRect = new Rect(outer.x, y, outer.width, outer.yMax - y);
            float rowH = 38f;
            Rect viewRect = new Rect(0f, 0f, listRect.width - 16f, Mathf.Max(listRect.height, skills.Count * rowH));

            Widgets.BeginScrollView(listRect, ref scrollPos, viewRect);
            for (int i = 0; i < skills.Count; i++)
            {
                SkillRecord sr = skills[i];
                if (sr?.def == null) continue;
                Rect row = new Rect(0f, i * rowH, viewRect.width, rowH - 3f);
                if (i % 2 == 1) Widgets.DrawBoxSolid(row, new Color(1f, 1f, 1f, 0.035f));

                int curLvl = sr.GetLevel(includeAptitudes: false);
                int peak = comp.GetPeakLevel(sr.def);
                bool disabled = sr.TotallyDisabled;

                // Skill Name & Level
                GUI.color = disabled ? Color.gray : Color.white;
                Text.Font = GameFont.Small;
                Widgets.Label(new Rect(row.x + 4f, row.y + 2f, 110f, 20f), sr.def.LabelCap);

                Text.Font = GameFont.Tiny;
                if (disabled)
                {
                    Widgets.Label(new Rect(row.x + 4f, row.y + 20f, 110f, 16f), "Disabled");
                    GUI.color = Color.white;
                    continue;
                }

                string lvlStr = peak > curLvl
                    ? $"Lv {curLvl}  (Peak {peak})"
                    : $"Lv {curLvl}";
                GUI.color = peak > curLvl ? new Color(0.45f, 0.90f, 0.98f) : new Color(0.84f, 0.84f, 0.84f);
                Widgets.Label(new Rect(row.x + 4f, row.y + 20f, 114f, 16f), lvlStr);
                GUI.color = Color.white;

                // Active Specialization Status / Summary
                SkillSpecBranch branch = comp.GetChosenBranch(sr.def.defName);
                SkillSpecDef spec = comp.GetActiveSpecDef(sr.def.defName);
                int rank = comp.GetActiveSpecRank(sr.def);
                int maxLvl = Mathf.Max(curLvl, peak);

                Rect infoRect = new Rect(row.x + 120f, row.y + 2f, row.width - 208f, row.height - 4f);
                if (spec != null)
                {
                    GUI.color = spec.AccentColor;
                    Text.Font = GameFont.Small;
                    string rankTag = rank >= 2 ? " [II]" : " [I]";
                    Widgets.Label(new Rect(infoRect.x, infoRect.y, infoRect.width, 19f), spec.Title + rankTag);
                    GUI.color = new Color(0.82f, 0.82f, 0.82f);
                    Text.Font = GameFont.Tiny;
                    Widgets.Label(new Rect(infoRect.x, infoRect.y + 18f, infoRect.width, 16f), rank >= 2 ? spec.Rank2Summary : spec.Rank1Summary);
                    GUI.color = Color.white;
                }
                else if (maxLvl >= CompLivingSkills.SpecUnlockLevel)
                {
                    GUI.color = new Color(1f, 0.86f, 0.36f);
                    Text.Font = GameFont.Small;
                    Widgets.Label(new Rect(infoRect.x, infoRect.y + 7f, infoRect.width, 20f), "Specialization Ready!");
                    GUI.color = Color.white;
                }
                else
                {
                    GUI.color = new Color(0.55f, 0.56f, 0.60f);
                    Text.Font = GameFont.Tiny;
                    Widgets.Label(new Rect(infoRect.x, infoRect.y + 9f, infoRect.width, 18f), "LS_LockedUntil10".Translate());
                    GUI.color = Color.white;
                }

                // Choose / Switch button
                Rect btnRect = new Rect(row.xMax - 82f, row.y + 6f, 78f, 24f);
                Text.Font = GameFont.Tiny;
                if (maxLvl >= CompLivingSkills.SpecUnlockLevel && (LivingSkillsMod.Settings?.enableSpecializations ?? true))
                {
                    bool canSwitch = comp.CanSwitchSpec(sr.def.defName, out float daysLeft);
                    GUI.color = spec == null ? new Color(1f, 0.88f, 0.42f) : (canSwitch ? Color.white : Color.gray);
                    string btnLabel = spec == null ? "LS_ChooseSpec".Translate() : "LS_SwitchSpec".Translate();
                    if (Widgets.ButtonText(btnRect, btnLabel))
                    {
                        if (canSwitch)
                            OpenSpecPicker(pawn, comp, sr.def);
                        else
                            Messages.Message("LS_RespecCooldown".Translate(daysLeft.ToString("F1")), MessageTypeDefOf.RejectInput, historical: false);
                    }
                    GUI.color = Color.white;
                }

                // Rich row tooltip
                string tip = $"{sr.def.LabelCap} — Lv {curLvl} (Peak {peak})";
                if (peak > curLvl && (LivingSkillsMod.Settings?.enableMuscleMemory ?? true))
                    tip += "\n" + "LS_MuscleMemoryActive".Translate((LivingSkillsMod.Settings?.relearnMultiplier ?? 3f).ToString("F1"));
                SkillSpecDef[] pair = SkillSpecializationCatalog.GetPairForSkill(sr.def.defName);
                if (pair != null && pair[0] != null && pair[1] != null)
                {
                    tip += $"\n\nOption A — {pair[0].Title}:\n  Lv 10: {pair[0].Rank1Summary}\n  Lv 16: {pair[0].Rank2Summary}";
                    tip += $"\n\nOption B — {pair[1].Title}:\n  Lv 10: {pair[1].Rank1Summary}\n  Lv 16: {pair[1].Rank2Summary}";
                }
                TooltipHandler.TipRegion(new Rect(row.x, row.y, row.width - 86f, row.height), tip);
            }
            Widgets.EndScrollView();
            Text.Font = GameFont.Small;
        }

        public static void OpenSpecPicker(Pawn pawn, CompLivingSkills comp, SkillDef skill)
        {
            SkillSpecDef[] pair = SkillSpecializationCatalog.GetPairForSkill(skill.defName);
            if (pair == null || pair[0] == null || pair[1] == null) return;

            var opts = new List<FloatMenuOption>
            {
                new FloatMenuOption(
                    $"{pair[0].Title}  ({pair[0].Rank1Summary}  |  Lv 16: {pair[0].Rank2Summary})",
                    () => comp.TryChooseSpec(skill, SkillSpecBranch.BranchA)),
                new FloatMenuOption(
                    $"{pair[1].Title}  ({pair[1].Rank1Summary}  |  Lv 16: {pair[1].Rank2Summary})",
                    () => comp.TryChooseSpec(skill, SkillSpecBranch.BranchB))
            };
            Find.WindowStack.Add(new FloatMenu(opts));
        }
    }
}
