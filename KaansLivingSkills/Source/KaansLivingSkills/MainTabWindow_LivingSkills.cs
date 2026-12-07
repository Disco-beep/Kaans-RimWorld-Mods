using System.Collections.Generic;
using System.Linq;
using RimWorld;
using UnityEngine;
using Verse;

namespace KaansLivingSkills
{
    public class MainTabWindow_LivingSkills : MainTabWindow
    {
        private enum SubTab
        {
            Overview,
            Pending,
            Masters,
            Guide
        }

        private SubTab curTab = SubTab.Overview;
        private Vector2 scrollPos;

        public override Vector2 RequestedTabSize => new Vector2(1020f, 620f);

        public override void DoWindowContents(Rect inRect)
        {
            List<Pawn> colonists = GetColonyHumanlikes();
            int totalSpecs = 0, totalPending = 0, totalMasters = 0, totalMentored = 0;
            foreach (Pawn p in colonists)
            {
                CompLivingSkills c = p.GetComp<CompLivingSkills>();
                if (c == null) continue;
                c.SyncAllPeaks(silent: true);
                totalSpecs += c.CountActiveSpecs();
                totalPending += c.CountPendingSpecs();
                totalMasters += c.CountMasterSpecs();
                totalMentored += c.MentorshipSessionsReceived;
            }

            Text.Font = GameFont.Medium;
            GUI.color = new Color(0.96f, 0.84f, 0.44f);
            Widgets.Label(new Rect(inRect.x, inRect.y, inRect.width, 30f), "LS_DashboardTitle".Translate());
            GUI.color = Color.white;
            Text.Font = GameFont.Small;

            // 4 Summary Cards
            Rect cards = new Rect(inRect.x, inRect.y + 34f, inRect.width, 58f);
            float cardW = (cards.width - 24f) / 4f;
            DrawCard(new Rect(cards.x, cards.y, cardW, cards.height), "LS_Card_Specs".Translate(), totalSpecs.ToString(), new Color(0.42f, 0.84f, 0.96f));
            DrawCard(new Rect(cards.x + (cardW + 8f), cards.y, cardW, cards.height), "LS_Card_Pending".Translate(), totalPending.ToString(), totalPending > 0 ? new Color(1f, 0.84f, 0.34f) : new Color(0.55f, 0.88f, 0.62f));
            DrawCard(new Rect(cards.x + (cardW + 8f) * 2f, cards.y, cardW, cards.height), "LS_Card_Masters".Translate(), totalMasters.ToString(), new Color(0.86f, 0.56f, 0.98f));
            DrawCard(new Rect(cards.x + (cardW + 8f) * 3f, cards.y, cardW, cards.height), "LS_Card_Mentored".Translate(), totalMentored.ToString(), new Color(0.45f, 0.92f, 0.60f));

            Rect tabArea = new Rect(inRect.x, cards.yMax + 36f, inRect.width, inRect.yMax - (cards.yMax + 36f));
            var tabs = new List<TabRecord>
            {
                new TabRecord("LS_SubTab_Overview".Translate(colonists.Count), () => { curTab = SubTab.Overview; scrollPos = Vector2.zero; }, curTab == SubTab.Overview),
                new TabRecord("LS_SubTab_Pending".Translate(totalPending), () => { curTab = SubTab.Pending; scrollPos = Vector2.zero; }, curTab == SubTab.Pending),
                new TabRecord("LS_SubTab_Masters".Translate(), () => { curTab = SubTab.Masters; scrollPos = Vector2.zero; }, curTab == SubTab.Masters),
                new TabRecord("LS_SubTab_Guide".Translate(), () => { curTab = SubTab.Guide; scrollPos = Vector2.zero; }, curTab == SubTab.Guide)
            };

            Widgets.DrawMenuSection(tabArea);
            TabDrawer.DrawTabs(tabArea, tabs);

            Rect inner = tabArea.ContractedBy(10f);
            switch (curTab)
            {
                case SubTab.Overview: DrawOverviewTab(inner, colonists); break;
                case SubTab.Pending:  DrawPendingTab(inner, colonists); break;
                case SubTab.Masters:  DrawMastersTab(inner, colonists); break;
                case SubTab.Guide:    DrawGuideTab(inner); break;
            }
        }

        private void DrawCard(Rect rect, string title, string value, Color accent)
        {
            Widgets.DrawBoxSolid(rect, new Color(0.14f, 0.15f, 0.18f));
            Widgets.DrawBox(rect);
            Widgets.DrawBoxSolid(new Rect(rect.x, rect.y, rect.width, 3f), accent);
            Text.Font = GameFont.Tiny;
            GUI.color = new Color(0.78f, 0.78f, 0.80f);
            Widgets.Label(new Rect(rect.x + 10f, rect.y + 7f, rect.width - 20f, 18f), title);
            Text.Font = GameFont.Medium;
            GUI.color = accent;
            Widgets.Label(new Rect(rect.x + 10f, rect.y + 24f, rect.width - 20f, 28f), value);
            GUI.color = Color.white;
            Text.Font = GameFont.Small;
        }

        private void DrawOverviewTab(Rect rect, List<Pawn> colonists)
        {
            float rowH = 44f;
            Rect viewRect = new Rect(0f, 0f, rect.width - 16f, Mathf.Max(rect.height, colonists.Count * rowH));
            Widgets.BeginScrollView(rect, ref scrollPos, viewRect);

            for (int i = 0; i < colonists.Count; i++)
            {
                Pawn p = colonists[i];
                CompLivingSkills comp = p.GetComp<CompLivingSkills>();
                if (comp == null || p.skills == null) continue;

                Rect row = new Rect(0f, i * rowH, viewRect.width, rowH - 4f);
                Widgets.DrawBoxSolid(row, i % 2 == 0 ? new Color(0.14f, 0.15f, 0.18f) : new Color(0.16f, 0.17f, 0.21f));
                Widgets.DrawHighlightIfMouseover(row);

                Widgets.ThingIcon(new Rect(row.x + 6f, row.y + 6f, 28f, 28f), p);
                if (Widgets.ButtonInvisible(new Rect(row.x, row.y, 150f, row.height)))
                {
                    CameraJumper.TryJumpAndSelect(p);
                    InspectPaneUtility.OpenTab(typeof(ITab_Pawn_LivingSkills));
                }
                Widgets.Label(new Rect(row.x + 38f, row.y + 10f, 120f, 22f), p.LabelShortCap);

                // Collect active specs & pending count
                var activeNames = new List<string>();
                foreach (SkillRecord sr in p.skills.skills)
                {
                    if (sr?.def == null || sr.TotallyDisabled) continue;
                    int rank = comp.GetActiveSpecRank(sr.def);
                    if (rank > 0)
                    {
                        SkillSpecDef spec = comp.GetActiveSpecDef(sr.def.defName);
                        if (spec != null) activeNames.Add(rank >= 2 ? $"★ {spec.Title}" : spec.Title);
                    }
                }

                string specText = activeNames.Count > 0 ? string.Join("  •  ", activeNames) : "No specializations chosen yet";
                GUI.color = activeNames.Count > 0 ? new Color(0.86f, 0.92f, 0.96f) : new Color(0.55f, 0.56f, 0.60f);
                Text.Font = GameFont.Tiny;
                Widgets.Label(new Rect(row.x + 162f, row.y + 12f, row.width - 330f, 22f), specText);
                GUI.color = Color.white;

                int pending = comp.CountPendingSpecs();
                if (pending > 0)
                {
                    GUI.color = new Color(1f, 0.85f, 0.35f);
                    Widgets.Label(new Rect(row.xMax - 165f, row.y + 12f, 82f, 20f), $"{pending} Ready!");
                    GUI.color = Color.white;
                }

                if (Widgets.ButtonText(new Rect(row.xMax - 82f, row.y + 8f, 76f, 24f), "Inspect"))
                {
                    CameraJumper.TryJumpAndSelect(p);
                    InspectPaneUtility.OpenTab(typeof(ITab_Pawn_LivingSkills));
                }
                Text.Font = GameFont.Small;
            }

            Widgets.EndScrollView();
        }

        private void DrawPendingTab(Rect rect, List<Pawn> colonists)
        {
            var pendingList = new List<(Pawn pawn, CompLivingSkills comp, SkillRecord sr)>();
            foreach (Pawn p in colonists)
            {
                CompLivingSkills comp = p.GetComp<CompLivingSkills>();
                if (comp == null || p.skills == null) continue;
                foreach (SkillRecord sr in p.skills.skills)
                {
                    if (sr?.def == null || sr.TotallyDisabled) continue;
                    int maxLvl = Mathf.Max(sr.GetLevel(includeAptitudes: false), comp.GetPeakLevel(sr.def));
                    if (maxLvl >= CompLivingSkills.SpecUnlockLevel && comp.GetChosenBranch(sr.def.defName) == SkillSpecBranch.None)
                        pendingList.Add((p, comp, sr));
                }
            }

            if (pendingList.Count == 0)
            {
                Text.Anchor = TextAnchor.MiddleCenter;
                GUI.color = new Color(0.55f, 0.90f, 0.65f);
                Widgets.Label(rect, "LS_NoPending".Translate());
                GUI.color = Color.white;
                Text.Anchor = TextAnchor.UpperLeft;
                return;
            }

            float rowH = 56f;
            Rect viewRect = new Rect(0f, 0f, rect.width - 16f, Mathf.Max(rect.height, pendingList.Count * rowH));
            Widgets.BeginScrollView(rect, ref scrollPos, viewRect);

            for (int i = 0; i < pendingList.Count; i++)
            {
                var item = pendingList[i];
                SkillSpecDef[] pair = SkillSpecializationCatalog.GetPairForSkill(item.sr.def.defName);
                if (pair == null || pair[0] == null || pair[1] == null) continue;

                Rect row = new Rect(0f, i * rowH, viewRect.width, rowH - 5f);
                Widgets.DrawBoxSolid(row, new Color(0.16f, 0.17f, 0.21f));
                Widgets.DrawBox(row);

                Widgets.ThingIcon(new Rect(row.x + 8f, row.y + 11f, 28f, 28f), item.pawn);
                Widgets.Label(new Rect(row.x + 42f, row.y + 6f, 160f, 20f), item.pawn.LabelShortCap);
                Text.Font = GameFont.Tiny;
                GUI.color = new Color(1f, 0.86f, 0.38f);
                Widgets.Label(new Rect(row.x + 42f, row.y + 27f, 160f, 18f), $"{item.sr.def.LabelCap} Lv {item.sr.GetLevel(false)}");
                GUI.color = Color.white;

                float btnW = (row.width - 224f) / 2f;
                Rect bA = new Rect(row.x + 206f, row.y + 7f, btnW - 6f, row.height - 14f);
                Rect bB = new Rect(bA.xMax + 8f, row.y + 7f, btnW - 6f, row.height - 14f);

                GUI.color = pair[0].AccentColor;
                if (Widgets.ButtonText(bA, $"{pair[0].Title}\n({pair[0].Rank1Summary})"))
                    item.comp.TryChooseSpec(item.sr.def, SkillSpecBranch.BranchA);

                GUI.color = pair[1].AccentColor;
                if (Widgets.ButtonText(bB, $"{pair[1].Title}\n({pair[1].Rank1Summary})"))
                    item.comp.TryChooseSpec(item.sr.def, SkillSpecBranch.BranchB);

                GUI.color = Color.white;
                Text.Font = GameFont.Small;
            }

            Widgets.EndScrollView();
        }

        private void DrawMastersTab(Rect rect, List<Pawn> colonists)
        {
            List<SkillDef> allSkills = DefDatabase<SkillDef>.AllDefsListForReading;
            float rowH = 38f;
            Rect viewRect = new Rect(0f, 0f, rect.width - 16f, Mathf.Max(rect.height, allSkills.Count * rowH));
            Widgets.BeginScrollView(rect, ref scrollPos, viewRect);

            for (int i = 0; i < allSkills.Count; i++)
            {
                SkillDef skill = allSkills[i];
                Rect row = new Rect(0f, i * rowH, viewRect.width, rowH - 4f);
                if (i % 2 == 1) Widgets.DrawBoxSolid(row, new Color(1f, 1f, 1f, 0.035f));

                Pawn topPawn = null;
                int topLvl = -1;
                foreach (Pawn p in colonists)
                {
                    SkillRecord sr = p.skills?.GetSkill(skill);
                    if (sr == null || sr.TotallyDisabled) continue;
                    int lv = sr.GetLevel(false);
                    if (lv > topLvl) { topLvl = lv; topPawn = p; }
                }

                Widgets.Label(new Rect(row.x + 8f, row.y + 7f, 130f, 22f), skill.LabelCap);
                if (topPawn != null)
                {
                    CompLivingSkills c = topPawn.GetComp<CompLivingSkills>();
                    SkillSpecDef spec = c?.GetActiveSpecDef(skill.defName);
                    int rank = c?.GetActiveSpecRank(skill) ?? 0;

                    Widgets.ThingIcon(new Rect(row.x + 144f, row.y + 4f, 26f, 26f), topPawn);
                    Widgets.Label(new Rect(row.x + 176f, row.y + 7f, 150f, 22f), $"{topPawn.LabelShortCap} (Lv {topLvl})");

                    if (spec != null)
                    {
                        GUI.color = spec.AccentColor;
                        Widgets.Label(new Rect(row.x + 334f, row.y + 7f, 230f, 22f), (rank >= 2 ? "Master " : "") + spec.Title);
                        GUI.color = Color.white;
                    }
                    Text.Font = GameFont.Tiny;
                    GUI.color = new Color(0.65f, 0.88f, 0.72f);
                    string mentorNote = topLvl >= CompLivingSkills.SpecUnlockLevel ? "Active Mentor Aura (7 tiles)" : "Needs Lv 10 to Mentor";
                    Widgets.Label(new Rect(row.x + 574f, row.y + 9f, 240f, 20f), mentorNote);
                    GUI.color = Color.white;
                    Text.Font = GameFont.Small;

                    if (Widgets.ButtonText(new Rect(row.xMax - 82f, row.y + 5f, 76f, 24f), "Focus"))
                        CameraJumper.TryJumpAndSelect(topPawn);
                }
            }

            Widgets.EndScrollView();
        }

        private void DrawGuideTab(Rect rect)
        {
            List<SkillDef> allSkills = DefDatabase<SkillDef>.AllDefsListForReading;
            float rowH = 68f;
            Rect viewRect = new Rect(0f, 0f, rect.width - 16f, Mathf.Max(rect.height, allSkills.Count * rowH));
            Widgets.BeginScrollView(rect, ref scrollPos, viewRect);

            for (int i = 0; i < allSkills.Count; i++)
            {
                SkillDef skill = allSkills[i];
                SkillSpecDef[] pair = SkillSpecializationCatalog.GetPairForSkill(skill.defName);
                if (pair == null || pair[0] == null || pair[1] == null) continue;

                Rect row = new Rect(0f, i * rowH, viewRect.width, rowH - 6f);
                Widgets.DrawBoxSolid(row, new Color(0.14f, 0.15f, 0.18f));
                Widgets.DrawBox(row);

                Widgets.Label(new Rect(row.x + 10f, row.y + 20f, 118f, 24f), skill.LabelCap);
                float colW = (row.width - 140f) / 2f;

                DrawSpecBox(new Rect(row.x + 130f, row.y + 5f, colW - 6f, row.height - 10f), pair[0]);
                DrawSpecBox(new Rect(row.x + 130f + colW + 2f, row.y + 5f, colW - 6f, row.height - 10f), pair[1]);
            }

            Widgets.EndScrollView();
        }

        private void DrawSpecBox(Rect r, SkillSpecDef spec)
        {
            Widgets.DrawBoxSolid(r, new Color(0.18f, 0.19f, 0.23f));
            Widgets.DrawBoxSolid(new Rect(r.x, r.y, 4f, r.height), spec.AccentColor);
            Text.Font = GameFont.Small;
            GUI.color = spec.AccentColor;
            Widgets.Label(new Rect(r.x + 10f, r.y + 2f, r.width - 14f, 20f), $"{spec.Title} ({spec.ShortTag})");
            Text.Font = GameFont.Tiny;
            GUI.color = new Color(0.86f, 0.86f, 0.88f);
            Widgets.Label(new Rect(r.x + 10f, r.y + 22f, r.width - 14f, 16f), $"Lv 10: {spec.Rank1Summary}");
            GUI.color = new Color(0.98f, 0.88f, 0.56f);
            Widgets.Label(new Rect(r.x + 10f, r.y + 36f, r.width - 14f, 16f), $"Lv 16: {spec.Rank2Summary}");
            GUI.color = Color.white;
            Text.Font = GameFont.Small;
        }

        private static List<Pawn> GetColonyHumanlikes()
        {
            Map map = Find.CurrentMap;
            if (map?.mapPawns == null) return new List<Pawn>();
            return map.mapPawns.FreeColonistsSpawned.Where(p => p.RaceProps.Humanlike && p.skills != null).OrderBy(p => p.LabelShort).ToList();
        }
    }
}
