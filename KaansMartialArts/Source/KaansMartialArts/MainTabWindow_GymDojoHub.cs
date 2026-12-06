using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using HarmonyLib;
using RimWorld;
using UnityEngine;
using Verse;

namespace KaansMartialArts
{
    /// <summary>
    /// Unified Gym &amp; Dojo Hub Window — automatically replaces the separate Gym &amp; Dojo bottom buttons
    /// when both Gym Expansion and Kaan's Martial Arts are installed together!
    /// Defaults to a clean Left-Right Split View (Left = Gym Expansion, Right = Dojo &amp; Martial Arts)
    /// with 1-click toggles into the full Gym Expansion dashboard or full Dojo dashboard.
    /// </summary>
    public class MainTabWindow_GymDojoHub : MainTabWindow
    {
        private enum HubViewMode
        {
            SplitSideBySide,
            FullGym,
            FullDojo
        }

        private HubViewMode viewMode = HubViewMode.SplitSideBySide;
        private Vector2 gymScrollPos;
        private Vector2 dojoScrollPos;

        private MainTabWindow gymWindow;
        private MainTabWindow_Dojo dojoWindow;

        private static Type gymMeetCompType;
        private static MethodInfo gymCanHostMethod;
        private static MethodInfo gymHostMeetMethod;
        private static Type gymPhysiqueTabType;
        private static bool gymReflectInit;

        public override Vector2 RequestedTabSize => new Vector2(1140f, 675f);

        private void EnsureSubWindows()
        {
            if (dojoWindow == null) dojoWindow = new MainTabWindow_Dojo();
            if (gymWindow == null)
            {
                try
                {
                    Type gymWinType = AccessTools.TypeByName("GymExpansion.MainTabWindow_Gym");
                    if (gymWinType != null)
                        gymWindow = Activator.CreateInstance(gymWinType) as MainTabWindow;
                }
                catch { }
            }
            if (!gymReflectInit)
            {
                gymReflectInit = true;
                try
                {
                    gymMeetCompType = AccessTools.TypeByName("GymExpansion.GameComponent_GymMeet");
                    if (gymMeetCompType != null)
                    {
                        gymCanHostMethod = AccessTools.Method(gymMeetCompType, "CanHostMeet");
                        gymHostMeetMethod = AccessTools.Method(gymMeetCompType, "HostLiftingMeet", new[] { typeof(Map) });
                    }
                    gymPhysiqueTabType = AccessTools.TypeByName("GymExpansion.ITab_Pawn_Physique");
                }
                catch { }
            }
        }

        public override void DoWindowContents(Rect inRect)
        {
            EnsureSubWindows();

            // === Top Mode Switcher Bar: [ GYM EXPANSION (Left) ] | [ SPLIT VIEW (Center) ] | [ DOJO & MARTIAL ARTS (Right) ] ===
            float barH = 34f;
            float gap = 8f;
            float sideW = (inRect.width - gap * 2f) * 0.35f;
            float midW  = inRect.width - sideW * 2f - gap * 2f;

            Rect leftBtn  = new Rect(inRect.x, inRect.y, sideW, barH);
            Rect midBtn   = new Rect(leftBtn.xMax + gap, inRect.y, midW, barH);
            Rect rightBtn = new Rect(midBtn.xMax + gap, inRect.y, sideW, barH);

            DrawModeButton(leftBtn,  "GYM EXPANSION (Full)",        viewMode == HubViewMode.FullGym,         new Color(0.98f, 0.80f, 0.34f), () => viewMode = HubViewMode.FullGym);
            DrawModeButton(midBtn,   "SPLIT VIEW: GYM  |  DOJO",    viewMode == HubViewMode.SplitSideBySide, new Color(0.46f, 0.92f, 0.64f), () => viewMode = HubViewMode.SplitSideBySide);
            DrawModeButton(rightBtn, "DOJO & MARTIAL ARTS (Full)",  viewMode == HubViewMode.FullDojo,        new Color(0.96f, 0.44f, 0.36f), () => viewMode = HubViewMode.FullDojo);

            Rect contentRect = new Rect(inRect.x, inRect.y + barH + 8f, inRect.width, inRect.height - barH - 8f);

            if (viewMode == HubViewMode.FullGym && gymWindow != null)
            {
                gymWindow.DoWindowContents(contentRect);
            }
            else if (viewMode == HubViewMode.FullDojo)
            {
                dojoWindow.DoWindowContents(contentRect);
            }
            else
            {
                DrawSplitSideBySide(contentRect);
            }
        }

        private static void DrawModeButton(Rect r, string label, bool active, Color accent, Action onClick)
        {
            Widgets.DrawBoxSolid(r, active ? new Color(accent.r * 0.28f, accent.g * 0.28f, accent.b * 0.28f, 0.95f) : new Color(0.14f, 0.16f, 0.19f, 0.90f));
            GUI.color = active ? accent : new Color(0.45f, 0.48f, 0.52f);
            Widgets.DrawBox(r, active ? 2 : 1);
            if (active)
                Widgets.DrawBoxSolid(new Rect(r.x, r.y, r.width, 3f), accent);

            Text.Font = GameFont.Small;
            Text.Anchor = TextAnchor.MiddleCenter;
            GUI.color = active ? accent : new Color(0.84f, 0.86f, 0.88f);
            Widgets.Label(r, label);
            Text.Anchor = TextAnchor.UpperLeft;
            GUI.color = Color.white;

            Widgets.DrawHighlightIfMouseover(r);
            if (Widgets.ButtonInvisible(r)) onClick?.Invoke();
        }

        private void DrawSplitSideBySide(Rect rect)
        {
            float splitGap = 12f;
            float halfW = (rect.width - splitGap) * 0.5f;
            Rect leftPanel  = new Rect(rect.x, rect.y, halfW, rect.height);
            Rect rightPanel = new Rect(leftPanel.xMax + splitGap, rect.y, halfW, rect.height);

            Map map = Find.CurrentMap;
            List<Pawn> colonists = map != null
                ? map.mapPawns.FreeColonistsSpawned.Where(p => p.RaceProps.Humanlike).ToList()
                : new List<Pawn>();

            DrawLeftGymPane(leftPanel, map, colonists);
            DrawRightDojoPane(rightPanel, map, colonists);
        }

        private void DrawLeftGymPane(Rect panel, Map map, List<Pawn> colonists)
        {
            Color gold = new Color(0.98f, 0.80f, 0.34f);
            Widgets.DrawBoxSolid(panel, new Color(0.11f, 0.13f, 0.15f, 0.92f));
            GUI.color = new Color(gold.r, gold.g, gold.b, 0.45f);
            Widgets.DrawBox(panel, 1);
            Widgets.DrawBoxSolid(new Rect(panel.x, panel.y, panel.width, 4f), gold);
            GUI.color = Color.white;

            Rect inner = panel.ContractedBy(10f);
            float y = inner.y + 2f;

            // Header + Host Lifting Meet button
            Text.Font = GameFont.Medium;
            GUI.color = gold;
            Widgets.Label(new Rect(inner.x, y, inner.width - 155f, 28f), "GYM EXPANSION");
            GUI.color = Color.white;
            Text.Font = GameFont.Small;

            DrawGymMeetButton(new Rect(inner.xMax - 150f, y, 150f, 26f), map);
            y += 32f;

            // Snapshots sorted by Muscle Ratio descending
            var rows = colonists
                .Select(p => new { Pawn = p, Snap = GymExpansionBridge.GetSnapshot(p) })
                .OrderByDescending(x => x.Snap.MuscleRatio)
                .ToList();

            float avgH = rows.Count > 0 ? rows.Average(x => x.Snap.HeightCm) : 172f;
            float avgW = rows.Count > 0 ? rows.Average(x => x.Snap.WeightKg) : 74f;
            int enhancedCount = rows.Count(x => x.Snap.IsEnhanced);

            // Mini KPI strip
            Rect kpi = new Rect(inner.x, y, inner.width, 26f);
            Widgets.DrawBoxSolid(kpi, new Color(0.16f, 0.18f, 0.21f));
            Text.Font = GameFont.Tiny;
            GUI.color = new Color(0.94f, 0.88f, 0.72f);
            Widgets.Label(new Rect(kpi.x + 8f, kpi.y + 5f, kpi.width - 16f, 18f),
                $"Colonists: {rows.Count}   |   Avg: {avgH:F0} cm / {avgW:F1} kg   |   Enhanced: {enhancedCount}   |   Click 'Full' for PRs & Steroids");
            GUI.color = Color.white;
            Text.Font = GameFont.Small;
            y += 32f;

            // Column headers
            Rect hdr = new Rect(inner.x, y, inner.width, 22f);
            Widgets.DrawBoxSolid(hdr, new Color(0.19f, 0.21f, 0.25f));
            Text.Font = GameFont.Tiny;
            float hx = hdr.x + 6f;
            Widgets.Label(new Rect(hx, hdr.y + 3f, 128f, 18f), "Colonist"); hx += 130f;
            Widgets.Label(new Rect(hx, hdr.y + 3f, 108f, 18f), "Height / Weight"); hx += 110f;
            Widgets.Label(new Rect(hx, hdr.y + 3f, 118f, 18f), "Physique"); hx += 120f;
            Widgets.Label(new Rect(hx, hdr.y + 3f, 76f, 18f), "Big-3 PR"); hx += 78f;
            Widgets.Label(new Rect(hx, hdr.y + 3f, 60f, 18f), "Inspect");
            Text.Font = GameFont.Small;
            y += 24f;

            // Scrollable rows
            Rect listOut = new Rect(inner.x, y, inner.width, inner.yMax - y);
            float rowH = 34f;
            Rect view = new Rect(0f, 0f, listOut.width - 16f, Mathf.Max(listOut.height, rows.Count * rowH));
            Widgets.BeginScrollView(listOut, ref gymScrollPos, view);
            for (int i = 0; i < rows.Count; i++)
            {
                Pawn p = rows[i].Pawn;
                GymPhysiqueSnapshot s = rows[i].Snap;
                Rect r = new Rect(0f, i * rowH, view.width, rowH - 2f);
                if (i % 2 == 1) Widgets.DrawBoxSolid(r, new Color(1f, 1f, 1f, 0.035f));
                Widgets.DrawHighlightIfMouseover(r);

                float rx = 4f;
                Widgets.ThingIcon(new Rect(rx, r.y + 3f, 26f, 26f), p);
                Text.Font = GameFont.Tiny;
                Widgets.Label(new Rect(rx + 28f, r.y + 8f, 100f, 20f), p.LabelShortCap); rx += 130f;

                Widgets.Label(new Rect(rx, r.y + 8f, 108f, 20f), $"{s.HeightCm:F0}cm / {s.WeightKg:F0}kg"); rx += 110f;

                GUI.color = s.IsEnhanced ? new Color(1f, 0.48f, 0.48f) : (s.IsLeanBuild ? new Color(0.48f, 0.92f, 0.85f) : new Color(0.98f, 0.84f, 0.44f));
                Widgets.Label(new Rect(rx, r.y + 8f, 118f, 20f), s.CategoryLabel + (s.IsEnhanced ? " *" : "")); rx += 120f;

                GUI.color = Color.white;
                string prStr = s.PowerliftingTotalKg > 1f ? $"{s.PowerliftingTotalKg:F0} kg" : "-";
                Widgets.Label(new Rect(rx, r.y + 8f, 76f, 20f), prStr); rx += 78f;

                if (Widgets.ButtonText(new Rect(rx, r.y + 5f, Mathf.Min(64f, view.width - rx - 4f), 22f), "Gym"))
                {
                    CameraJumper.TryJumpAndSelect(p);
                    if (gymPhysiqueTabType != null) InspectPaneUtility.OpenTab(gymPhysiqueTabType);
                    Close();
                }
                Text.Font = GameFont.Small;
            }
            Widgets.EndScrollView();
        }

        private void DrawRightDojoPane(Rect panel, Map map, List<Pawn> colonists)
        {
            Color crimson = new Color(0.96f, 0.44f, 0.36f);
            Widgets.DrawBoxSolid(panel, new Color(0.11f, 0.13f, 0.15f, 0.92f));
            GUI.color = new Color(crimson.r, crimson.g, crimson.b, 0.45f);
            Widgets.DrawBox(panel, 1);
            Widgets.DrawBoxSolid(new Rect(panel.x, panel.y, panel.width, 4f), crimson);
            GUI.color = Color.white;

            Rect inner = panel.ContractedBy(10f);
            float y = inner.y + 2f;

            // Header + Host Fight Night button
            Text.Font = GameFont.Medium;
            GUI.color = crimson;
            Widgets.Label(new Rect(inner.x, y, inner.width - 155f, 28f), "DOJO & MARTIAL ARTS");
            GUI.color = Color.white;
            Text.Font = GameFont.Small;

            GameComponent_FightNight fn = Current.Game?.GetComponent<GameComponent_FightNight>();
            if (fn != null)
            {
                bool ready = fn.CanHostNow(out int daysLeft);
                string btnLbl = ready ? "Host Fight Night" : $"Fight Night ({daysLeft}d)";
                GUI.color = ready ? new Color(1f, 0.72f, 0.34f) : Color.gray;
                if (Widgets.ButtonText(new Rect(inner.xMax - 150f, y, 150f, 26f), btnLbl) && ready)
                    fn.TryHostFightNight(map);
                GUI.color = Color.white;
            }
            y += 32f;

            var fighters = colonists
                .Where(p => p.GetComp<CompMartialArts>() != null)
                .OrderByDescending(p => p.GetComp<CompMartialArts>().ActiveMastery)
                .ToList();

            int blackBelts = fighters.Count(p => p.GetComp<CompMartialArts>().ActiveBelt >= BeltRank.Black);
            int stations = map != null ? map.listerBuildings.allBuildingsColonist.Count(b => b.TryGetComp<CompDojoStation>() != null) : 0;

            // Mini KPI strip
            Rect kpi = new Rect(inner.x, y, inner.width, 26f);
            Widgets.DrawBoxSolid(kpi, new Color(0.16f, 0.18f, 0.21f));
            Text.Font = GameFont.Tiny;
            GUI.color = new Color(0.95f, 0.80f, 0.78f);
            Widgets.Label(new Rect(kpi.x + 8f, kpi.y + 5f, kpi.width - 16f, 18f),
                $"Fighters: {fighters.Count}   |   Black Belts: {blackBelts}   |   Dojo Stations: {stations}   |   Synergy: LINKED");
            GUI.color = Color.white;
            Text.Font = GameFont.Small;
            y += 32f;

            // Column headers
            Rect hdr = new Rect(inner.x, y, inner.width, 22f);
            Widgets.DrawBoxSolid(hdr, new Color(0.19f, 0.21f, 0.25f));
            Text.Font = GameFont.Tiny;
            float hx = hdr.x + 6f;
            Widgets.Label(new Rect(hx, hdr.y + 3f, 128f, 18f), "Fighter"); hx += 130f;
            Widgets.Label(new Rect(hx, hdr.y + 3f, 134f, 18f), "Style (Mastery)"); hx += 136f;
            Widgets.Label(new Rect(hx, hdr.y + 3f, 92f, 18f), "Belt"); hx += 94f;
            Widgets.Label(new Rect(hx, hdr.y + 3f, 74f, 18f), "Record"); hx += 76f;
            Widgets.Label(new Rect(hx, hdr.y + 3f, 60f, 18f), "Inspect");
            Text.Font = GameFont.Small;
            y += 24f;

            // Scrollable rows
            Rect listOut = new Rect(inner.x, y, inner.width, inner.yMax - y);
            float rowH = 34f;
            Rect view = new Rect(0f, 0f, listOut.width - 16f, Mathf.Max(listOut.height, fighters.Count * rowH));
            Widgets.BeginScrollView(listOut, ref dojoScrollPos, view);
            for (int i = 0; i < fighters.Count; i++)
            {
                Pawn p = fighters[i];
                CompMartialArts ma = p.GetComp<CompMartialArts>();
                Rect r = new Rect(0f, i * rowH, view.width, rowH - 2f);
                if (i % 2 == 1) Widgets.DrawBoxSolid(r, new Color(1f, 1f, 1f, 0.035f));
                Widgets.DrawHighlightIfMouseover(r);

                float rx = 4f;
                Widgets.ThingIcon(new Rect(rx, r.y + 3f, 26f, 26f), p);
                Text.Font = GameFont.Tiny;
                Widgets.Label(new Rect(rx + 28f, r.y + 8f, 100f, 20f), p.LabelShortCap); rx += 130f;

                GUI.color = MartialTechniqueCatalog.GetStyleColor(ma.ActiveStyle);
                Widgets.Label(new Rect(rx, r.y + 8f, 134f, 20f), $"{MartialTechniqueCatalog.GetStyleLabel(ma.ActiveStyle)} ({ma.ActiveMastery:F0})"); rx += 136f;

                GUI.color = MartialTechniqueCatalog.GetBeltColor(ma.ActiveBelt);
                Widgets.Label(new Rect(rx, r.y + 8f, 92f, 20f), MartialTechniqueCatalog.GetBeltLabel(ma.ActiveBelt)); rx += 94f;

                GUI.color = Color.white;
                Widgets.Label(new Rect(rx, r.y + 8f, 74f, 20f), $"{ma.FightWins}W - {ma.FightLosses}L"); rx += 76f;

                if (Widgets.ButtonText(new Rect(rx, r.y + 5f, Mathf.Min(64f, view.width - rx - 4f), 22f), "Dojo"))
                {
                    CameraJumper.TryJumpAndSelect(p);
                    InspectPaneUtility.OpenTab(typeof(ITab_Pawn_MartialArts));
                    Close();
                }
                Text.Font = GameFont.Small;
            }
            Widgets.EndScrollView();
        }

        private void DrawGymMeetButton(Rect r, Map map)
        {
            if (gymMeetCompType == null || gymHostMeetMethod == null || Current.Game == null) return;
            try
            {
                GameComponent comp = Current.Game.GetComponent(gymMeetCompType);
                if (comp == null) return;

                bool canHost = true;
                string failReason = null;
                if (gymCanHostMethod != null)
                {
                    object[] args = new object[] { map, null };
                    canHost = Convert.ToBoolean(gymCanHostMethod.Invoke(comp, args));
                    failReason = args[1] as string;
                }

                GUI.color = canHost ? new Color(1f, 0.88f, 0.48f) : Color.gray;
                if (Widgets.ButtonText(r, "Host Lifting Meet"))
                {
                    if (canHost) gymHostMeetMethod.Invoke(comp, new object[] { map });
                    else if (!string.IsNullOrEmpty(failReason))
                        Messages.Message(failReason, MessageTypeDefOf.RejectInput, historical: false);
                }
                GUI.color = Color.white;
                if (!string.IsNullOrEmpty(failReason)) TooltipHandler.TipRegion(r, failReason);
            }
            catch { }
        }
    }
}
