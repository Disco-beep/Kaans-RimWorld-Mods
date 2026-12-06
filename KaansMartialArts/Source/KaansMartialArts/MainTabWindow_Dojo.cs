using System.Collections.Generic;
using System.Linq;
using RimWorld;
using UnityEngine;
using Verse;

namespace KaansMartialArts
{
    public class MainTabWindow_Dojo : MainTabWindow
    {
        private Vector2 scrollPos;
        public override Vector2 InitialSize => new Vector2(960f, 620f);

        public override void DoWindowContents(Rect inRect)
        {
            Map map = Find.CurrentMap;
            List<Pawn> colonists = map != null
                ? map.mapPawns.FreeColonistsSpawned.Where(p => p.GetComp<CompMartialArts>() != null).OrderByDescending(p => p.GetComp<CompMartialArts>().ActiveMastery).ToList()
                : new List<Pawn>();

            // Header + Host Colony Fight Night button
            Text.Font = GameFont.Medium;
            GUI.color = new Color(0.98f, 0.78f, 0.34f);
            Widgets.Label(new Rect(inRect.x, inRect.y, inRect.width - 230f, 32f), "KAAN'S MARTIAL ARTS — Colony Dojo & Fight Center");
            GUI.color = Color.white;
            Text.Font = GameFont.Small;

            GameComponent_FightNight fn = Current.Game?.GetComponent<GameComponent_FightNight>();
            if (fn != null)
            {
                bool ready = fn.CanHostNow(out int daysLeft);
                string btnLbl = ready ? "Host Colony Fight Night" : $"Fight Night ({daysLeft}d CD)";
                Rect fnRect = new Rect(inRect.xMax - 220f, inRect.y + 2f, 220f, 30f);
                GUI.color = ready ? new Color(1f, 0.76f, 0.32f) : Color.gray;
                if (Widgets.ButtonText(fnRect, btnLbl) && ready)
                    fn.TryHostFightNight(map);
                GUI.color = Color.white;
            }

            float y = inRect.y + 40f;

            // 4 KPI Summary Cards
            int blackBelts = colonists.Count(p => p.GetComp<CompMartialArts>().ActiveBelt >= BeltRank.Black);
            Pawn topFighter = colonists.FirstOrDefault();
            int stationsCount = map != null ? map.listerBuildings.allBuildingsColonist.Count(b => b.TryGetComp<CompDojoStation>() != null) : 0;

            float cw = (inRect.width - 24f) / 4f;
            DrawCard(new Rect(inRect.x, y, cw, 58f), "Active Martial Artists", $"{colonists.Count} Fighters ({blackBelts} Black Belts)", new Color(0.95f, 0.55f, 0.35f));
            DrawCard(new Rect(inRect.x + (cw + 8f), y, cw, 58f), "Top Ranked Fighter", topFighter != null ? $"{topFighter.LabelShortCap} ({topFighter.GetComp<CompMartialArts>().ActiveMastery:F0})" : "None", new Color(0.98f, 0.84f, 0.36f));
            DrawCard(new Rect(inRect.x + (cw + 8f) * 2f, y, cw, 58f), "Dojo Stations Installed", $"{stationsCount} Stations / Rings", new Color(0.45f, 0.80f, 0.98f));
            DrawCard(new Rect(inRect.x + (cw + 8f) * 3f, y, cw, 58f), "Gym Expansion Synergy", GymExpansionBridge.IsGymExpansionActive ? "LINKED (Live Weight & PRs)" : "Standalone Mode", GymExpansionBridge.IsGymExpansionActive ? new Color(0.45f, 0.94f, 0.58f) : Color.gray);
            y += 68f;

            // Table Header
            Rect hdr = new Rect(inRect.x, y, inRect.width, 24f);
            Widgets.DrawBoxSolid(hdr, new Color(0.18f, 0.20f, 0.24f));
            float cx = hdr.x + 8f;
            Widgets.Label(new Rect(cx, hdr.y + 3f, 145f, 20f), "Fighter"); cx += 150f;
            Widgets.Label(new Rect(cx, hdr.y + 3f, 130f, 20f), "Active Style"); cx += 135f;
            Widgets.Label(new Rect(cx, hdr.y + 3f, 105f, 20f), "Belt Rank"); cx += 110f;
            Widgets.Label(new Rect(cx, hdr.y + 3f, 125f, 20f), "Weight Class"); cx += 130f;
            Widgets.Label(new Rect(cx, hdr.y + 3f, 95f, 20f), "Armor Pen"); cx += 100f;
            Widgets.Label(new Rect(cx, hdr.y + 3f, 80f, 20f), "Record"); cx += 85f;
            Widgets.Label(new Rect(cx, hdr.y + 3f, 120f, 20f), "Actions");
            y += 28f;

            Rect listOut = new Rect(inRect.x, y, inRect.width, inRect.yMax - y);
            float rowH = 34f;
            Rect view = new Rect(0f, 0f, listOut.width - 16f, Mathf.Max(listOut.height, colonists.Count * rowH));
            Widgets.BeginScrollView(listOut, ref scrollPos, view);
            for (int i = 0; i < colonists.Count; i++)
            {
                Pawn p = colonists[i];
                CompMartialArts ma = p.GetComp<CompMartialArts>();
                GymPhysiqueSnapshot snap = GymExpansionBridge.GetSnapshot(p);
                Rect row = new Rect(0f, i * rowH, view.width, rowH - 2f);
                if (i % 2 == 1) Widgets.DrawBoxSolid(row, new Color(1f, 1f, 1f, 0.035f));
                Widgets.DrawHighlightIfMouseover(row);

                float x = 8f;
                Widgets.ThingIcon(new Rect(x, row.y + 3f, 26f, 26f), p);
                Widgets.Label(new Rect(x + 30f, row.y + 6f, 118f, 22f), p.LabelShortCap); x += 150f;

                GUI.color = MartialTechniqueCatalog.GetStyleColor(ma.ActiveStyle);
                Widgets.Label(new Rect(x, row.y + 6f, 130f, 22f), $"{MartialTechniqueCatalog.GetStyleLabel(ma.ActiveStyle)} ({ma.ActiveMastery:F0})"); x += 135f;

                GUI.color = MartialTechniqueCatalog.GetBeltColor(ma.ActiveBelt);
                Widgets.Label(new Rect(x, row.y + 6f, 105f, 22f), MartialTechniqueCatalog.GetBeltLabel(ma.ActiveBelt)); x += 110f;

                GUI.color = Color.white;
                Widgets.Label(new Rect(x, row.y + 6f, 125f, 22f), snap.WeightClassLabel); x += 130f;

                GUI.color = new Color(0.98f, 0.84f, 0.40f);
                Widgets.Label(new Rect(x, row.y + 6f, 95f, 22f), $"+{Mathf.RoundToInt(ma.GetArmorPenetrationBonus() * 100f)}% AP"); x += 100f;

                GUI.color = Color.white;
                Widgets.Label(new Rect(x, row.y + 6f, 80f, 22f), $"{ma.FightWins}W - {ma.FightLosses}L"); x += 85f;

                if (Widgets.ButtonText(new Rect(x, row.y + 4f, 68f, 24f), "Focus"))
                {
                    CameraJumper.TryJumpAndSelect(p);
                    Close();
                }
                if (Widgets.ButtonText(new Rect(x + 74f, row.y + 4f, 82f, 24f), ma.AutoCastEnabled ? "Auto: ON" : "Auto: OFF"))
                {
                    ma.AutoCastEnabled = !ma.AutoCastEnabled;
                }
            }
            Widgets.EndScrollView();
        }

        private static void DrawCard(Rect r, string title, string val, Color accent)
        {
            Widgets.DrawBoxSolid(r, new Color(0.14f, 0.15f, 0.18f));
            Widgets.DrawBoxSolid(new Rect(r.x, r.y, r.width, 3f), accent);
            Widgets.DrawBox(r);
            Text.Font = GameFont.Tiny;
            GUI.color = new Color(0.76f, 0.80f, 0.86f);
            Widgets.Label(new Rect(r.x + 8f, r.y + 8f, r.width - 16f, 16f), title);
            Text.Font = GameFont.Small;
            GUI.color = Color.white;
            Widgets.Label(new Rect(r.x + 8f, r.y + 27f, r.width - 16f, 24f), val);
        }
    }
}
