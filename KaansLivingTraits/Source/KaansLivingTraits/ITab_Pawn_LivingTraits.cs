using System.Collections.Generic;
using RimWorld;
using UnityEngine;
using Verse;

namespace KaansLivingTraits
{
    public class ITab_Pawn_LivingTraits : ITab
    {
        private static readonly Vector2 WinSize = new Vector2(490f, 640f);
        private Vector2 tracksScroll;
        private Vector2 chronicleScroll;
        private int filterMode; // 0 = All Available, 1 = In Progress (>0%), 2 = Quirks/Grimdark

        public ITab_Pawn_LivingTraits()
        {
            size = WinSize;
            labelKey = "LT_TabLabel";
        }

        public override bool IsVisible =>
            SelPawn != null && SelPawn.RaceProps.Humanlike && SelPawn.GetComp<CompLivingTraits>() != null;

        protected override void FillTab()
        {
            Pawn pawn = SelPawn;
            CompLivingTraits comp = pawn?.GetComp<CompLivingTraits>();
            if (comp == null) return;

            Rect outer = new Rect(0f, 0f, size.x, size.y).ContractedBy(14f);
            float y = outer.y;

            // Header
            int curTraits = pawn.story?.traits?.allTraits?.Count ?? 0;
            bool unlimited = LivingTraitsMod.Settings?.unlimitedTraits ?? false;
            int maxTraits = LivingTraitsMod.Settings?.maxTotalTraits ?? 5;
            Text.Font = GameFont.Medium;
            GUI.color = new Color(0.45f, 0.92f, 0.68f);
            Widgets.Label(new Rect(outer.x, y, outer.width - 155f, 28f), "LT_TabHeader".Translate());
            Text.Anchor = TextAnchor.UpperRight;
            GUI.color = (!unlimited && curTraits >= maxTraits) ? new Color(0.98f, 0.72f, 0.34f) : Color.white;
            string capLabel = unlimited
                ? "LT_TraitsCapUnlimited".Translate(curTraits)
                : "LT_TraitsCapLimited".Translate(curTraits, maxTraits);
            Widgets.Label(new Rect(outer.xMax - 155f, y + 3f, 155f, 24f), capLabel);
            Text.Anchor = TextAnchor.UpperLeft;
            GUI.color = Color.white;
            Text.Font = GameFont.Tiny;
            y += 28f;

            GUI.color = new Color(0.76f, 0.82f, 0.88f);
            Widgets.Label(new Rect(outer.x, y, outer.width, 16f),
                "LT_TabStatsLine".Translate(comp.TraitsEvolvedCount, comp.IncapabilitiesOvercomeCount));
            GUI.color = Color.white;
            y += 20f;

            // SECTION 1: OVERCOMING INCAPABILITIES
            if (LivingTraitsMod.Settings?.allowOvercomeIncapabilities ?? true)
            {
                List<WorkTags> disabledTags = comp.GetCurrentlyDisabledTags();
                WorkTags activeTag = comp.ActiveChallengeTag;

                if (activeTag != WorkTags.None || disabledTags.Count > 0)
                {
                    float boxH = activeTag != WorkTags.None ? 52f : Mathf.Min(82f, 24f + disabledTags.Count * 24f);
                    Rect incBox = new Rect(outer.x, y, outer.width, boxH);
                    Widgets.DrawBoxSolid(incBox, new Color(0.13f, 0.17f, 0.15f));
                    Widgets.DrawBox(incBox);

                    float iy = incBox.y + 4f;
                    GUI.color = new Color(0.48f, 0.95f, 0.65f);
                    Widgets.Label(new Rect(incBox.x + 8f, iy, incBox.width - 16f, 16f), "LT_OvercomingSectionTitle".Translate());
                    GUI.color = Color.white;
                    iy += 18f;

                    if (activeTag != WorkTags.None)
                    {
                        string lbl = CompLivingTraits.FormatWorkTagLabel(activeTag);
                        float btnSpace = Prefs.DevMode ? 128f : 62f;
                        Rect bar = new Rect(incBox.x + 8f, iy + 2f, incBox.width - btnSpace - 20f, 18f);
                        Widgets.DrawBoxSolid(bar, new Color(0.10f, 0.11f, 0.12f));
                        Widgets.DrawBoxSolid(new Rect(bar.x + 1f, bar.y + 1f, (bar.width - 2f) * Mathf.Clamp01(comp.ActiveChallengeProgress / 100f), bar.height - 2f),
                            new Color(0.32f, 0.80f, 0.52f));
                        Widgets.DrawBox(bar);
                        Text.Anchor = TextAnchor.MiddleCenter;
                        Widgets.Label(bar, $"{lbl}: {comp.ActiveChallengeProgress:F0}%");
                        Text.Anchor = TextAnchor.UpperLeft;

                        if (Prefs.DevMode && Widgets.ButtonText(new Rect(incBox.xMax - 124f, iy + 1f, 58f, 20f), "LT_BtnFinish".Translate()))
                            comp.CompleteActiveChallenge();
                        if (Widgets.ButtonText(new Rect(incBox.xMax - 62f, iy + 1f, 54f, 20f), "LT_BtnCancel".Translate()))
                            comp.CancelActiveChallenge();
                    }
                    else
                    {
                        int shown = Mathf.Min(2, disabledTags.Count);
                        for (int i = 0; i < shown; i++)
                        {
                            WorkTags tag = disabledTags[i];
                            string lbl = CompLivingTraits.FormatWorkTagLabel(tag);
                            Widgets.Label(new Rect(incBox.x + 8f, iy + 2f, incBox.width - 125f, 18f), "LT_IncapableOf".Translate(lbl));
                            if (Widgets.ButtonText(new Rect(incBox.xMax - 114f, iy, 106f, 20f), "LT_BtnStartOvercoming".Translate()))
                                comp.StartOvercomingTag(tag);
                            iy += 23f;
                        }
                    }
                    y += boxH + 8f;
                }
            }

            // SECTION 2: FILTER PILLS + ALL 40 TRAIT GROWTH PATHS
            float fw = (outer.width - 8f) / 3f;
            DrawFilterBtn(new Rect(outer.x, y, fw, 20f), "LT_FilterAllAvailable".Translate(), 0);
            DrawFilterBtn(new Rect(outer.x + fw + 4f, y, fw, 20f), "LT_FilterInProgress".Translate(), 1);
            DrawFilterBtn(new Rect(outer.x + (fw + 4f) * 2f, y, fw, 20f), "LT_FilterQuirksGrimdark".Translate(), 2);
            y += 24f;

            float chronicleH = 108f;
            float tracksH = Mathf.Max(140f, outer.yMax - y - chronicleH - 22f);
            Rect tracksOut = new Rect(outer.x, y, outer.width, tracksH);

            var visibleTracks = new List<(GrowthTrackInfo info, string milestone, float prog, bool paused)>();
            foreach (var info in GrowthTrackCatalog.AllTracks)
            {
                if (info.RequiresGymExpansion && !GymSynergyBridge.IsGymExpansionActive) continue;
                if (info.IsQuirkOrGrimdark && !(LivingTraitsMod.Settings?.allowNegativeTraitEvolution ?? false))
                {
                    if (filterMode != 2) continue;
                }
                if (filterMode == 2 && !info.IsQuirkOrGrimdark) continue;

                if (!comp.CanAdvanceTrack(info.Id, out string nextLbl))
                {
                    if (filterMode == 2 && info.IsQuirkOrGrimdark && !(LivingTraitsMod.Settings?.allowNegativeTraitEvolution ?? false))
                        visibleTracks.Add((info, "LT_EnableInModSettings".Translate(), 0f, true));
                    continue;
                }

                float pr = comp.GetProgress(info.Id);
                if (filterMode == 1 && pr < 0.1f) continue;
                visibleTracks.Add((info, nextLbl, pr, comp.IsTrackPaused(info.Id)));
            }

            visibleTracks.Sort((a, b) =>
            {
                if (a.paused != b.paused) return a.paused ? 1 : -1;
                return b.prog.CompareTo(a.prog);
            });

            float rowH = 38f;
            Rect tracksView = new Rect(0f, 0f, tracksOut.width - 16f, Mathf.Max(tracksOut.height, visibleTracks.Count * rowH));
            Widgets.BeginScrollView(tracksOut, ref tracksScroll, tracksView);
            for (int i = 0; i < visibleTracks.Count; i++)
            {
                var item = visibleTracks[i];
                Rect r = new Rect(0f, i * rowH, tracksView.width, rowH - 4f);
                Widgets.DrawBoxSolid(r, item.paused ? new Color(0.11f, 0.11f, 0.12f) : new Color(0.14f, 0.15f, 0.18f));
                Widgets.DrawBox(r);

                float rightCtrlW = Prefs.DevMode ? 104f : 54f;

                GUI.color = item.paused ? Color.gray : item.info.Accent;
                Widgets.Label(new Rect(r.x + 6f, r.y + 2f, 165f, 16f), item.info.Label);
                GUI.color = item.paused ? Color.gray : new Color(0.86f, 0.88f, 0.92f);
                Text.Anchor = TextAnchor.UpperRight;
                Widgets.Label(new Rect(r.x + 170f, r.y + 2f, r.width - 176f - rightCtrlW, 16f), "LT_NextMilestone".Translate(item.milestone));
                Text.Anchor = TextAnchor.UpperLeft;
                GUI.color = Color.white;

                Rect bar = new Rect(r.x + 6f, r.y + 19f, r.width - 52f - rightCtrlW, 11f);
                Widgets.DrawBoxSolid(bar, new Color(0.09f, 0.10f, 0.12f));
                Widgets.DrawBoxSolid(new Rect(bar.x + 1f, bar.y + 1f, (bar.width - 2f) * Mathf.Clamp01(item.prog / 100f), bar.height - 2f),
                    item.paused ? Color.gray : item.info.Accent);
                Widgets.DrawBox(bar);

                Text.Anchor = TextAnchor.UpperRight;
                Widgets.Label(new Rect(bar.xMax + 3f, r.y + 17f, 38f, 15f), $"{item.prog:F0}%");
                Text.Anchor = TextAnchor.UpperLeft;

                // Per-Track Lock / Pause toggle
                bool settingsDisabledDark = item.info.IsQuirkOrGrimdark && !(LivingTraitsMod.Settings?.allowNegativeTraitEvolution ?? false);
                if (!settingsDisabledDark)
                {
                    Rect lockBtn = new Rect(r.xMax - (Prefs.DevMode ? 100f : 50f), r.y + 7f, 46f, 20f);
                    GUI.color = item.paused ? new Color(0.95f, 0.56f, 0.34f) : new Color(0.82f, 0.86f, 0.90f);
                    if (Widgets.ButtonText(lockBtn, item.paused ? "LT_BtnLocked".Translate() : "LT_BtnLock".Translate()))
                        comp.ToggleTrackPaused(item.info.Id);
                    GUI.color = Color.white;

                    if (Prefs.DevMode)
                    {
                        if (Widgets.ButtonText(new Rect(r.xMax - 50f, r.y + 7f, 46f, 20f), "+50%"))
                            comp.AddProgress(item.info.Id, 50f, ignorePause: true);
                    }
                }

                TooltipHandler.TipRegion(r, $"{item.info.Label}\n{item.info.ShortDesc}\n{item.info.TargetHint}");
            }
            if (visibleTracks.Count == 0)
            {
                Widgets.Label(new Rect(8f, 8f, tracksView.width - 16f, 36f),
                    filterMode == 1
                        ? "LT_EmptyInProgress".Translate()
                        : "LT_EmptyFilter".Translate());
            }
            Widgets.EndScrollView();

            y = tracksOut.yMax + 8f;

            // SECTION 3: PERSONAL LIFE CHRONICLE
            GUI.color = new Color(0.95f, 0.85f, 0.48f);
            Widgets.Label(new Rect(outer.x, y, outer.width, 16f), "LT_ChronicleHeader".Translate());
            GUI.color = Color.white;
            y += 16f;

            Rect cOut = new Rect(outer.x, y, outer.width, outer.yMax - y);
            Widgets.DrawBoxSolid(cOut, new Color(0.11f, 0.12f, 0.14f));
            Widgets.DrawBox(cOut);
            var entries = comp.Chronicle;
            Rect cView = new Rect(0f, 0f, cOut.width - 18f, Mathf.Max(cOut.height - 4f, entries.Count * 17f + 8f));
            Widgets.BeginScrollView(cOut.ContractedBy(3f), ref chronicleScroll, cView);
            if (entries.Count == 0)
            {
                GUI.color = Color.gray;
                Widgets.Label(new Rect(4f, 4f, cView.width - 8f, 22f), "LT_ChronicleEmpty".Translate());
                GUI.color = Color.white;
            }
            else
            {
                for (int i = 0; i < entries.Count; i++)
                    Widgets.Label(new Rect(4f, 2f + i * 17f, cView.width - 8f, 17f), "• " + entries[i]);
            }
            Widgets.EndScrollView();
            Text.Font = GameFont.Small;
        }

        private void DrawFilterBtn(Rect r, string label, int mode)
        {
            GUI.color = filterMode == mode ? new Color(0.45f, 0.92f, 0.68f) : Color.white;
            if (Widgets.ButtonText(r, label)) filterMode = mode;
            GUI.color = Color.white;
        }
    }
}
