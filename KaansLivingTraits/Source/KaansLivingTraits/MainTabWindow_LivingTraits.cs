using System.Collections.Generic;
using System.Linq;
using RimWorld;
using UnityEngine;
using Verse;

namespace KaansLivingTraits
{
    public class MainTabWindow_LivingTraits : MainTabWindow
    {
        private Vector2 scrollPos;
        public override Vector2 InitialSize => new Vector2(960f, 600f);

        public override void DoWindowContents(Rect inRect)
        {
            Map map = Find.CurrentMap;
            List<Pawn> colonists = map != null
                ? map.mapPawns.FreeColonistsSpawned.Where(p => p.GetComp<CompLivingTraits>() != null).OrderBy(p => p.LabelShortCap).ToList()
                : new List<Pawn>();

            // Title
            Text.Font = GameFont.Medium;
            GUI.color = new Color(0.45f, 0.92f, 0.68f);
            Widgets.Label(new Rect(inRect.x, inRect.y, inRect.width, 32f), "LT_DashboardTitle".Translate());
            GUI.color = Color.white;
            Text.Font = GameFont.Small;

            float y = inRect.y + 38f;

            // 4 KPI Cards
            int totalEvolved = colonists.Sum(p => p.GetComp<CompLivingTraits>().TraitsEvolvedCount);
            int totalOvercome = colonists.Sum(p => p.GetComp<CompLivingTraits>().IncapabilitiesOvercomeCount);
            int activeChallenges = colonists.Count(p => p.GetComp<CompLivingTraits>().ActiveChallengeTag != WorkTags.None);

            float cw = (inRect.width - 24f) / 4f;
            DrawCard(new Rect(inRect.x, y, cw, 56f), "LT_CardColonistsTracked".Translate(), "LT_CardColonistsActive".Translate(colonists.Count), new Color(0.45f, 0.85f, 0.98f));
            DrawCard(new Rect(inRect.x + (cw + 8f), y, cw, 56f), "LT_CardTraitsEvolved".Translate(), "LT_CardBreakthroughs".Translate(totalEvolved), new Color(0.98f, 0.82f, 0.34f));
            DrawCard(new Rect(inRect.x + (cw + 8f) * 2f, y, cw, 56f), "LT_CardLimitationsOvercome".Translate(), "LT_CardClearedActive".Translate(totalOvercome, activeChallenges), new Color(0.42f, 0.94f, 0.62f));
            DrawCard(new Rect(inRect.x + (cw + 8f) * 3f, y, cw, 56f), "LT_CardGymSynergy".Translate(),
                GymSynergyBridge.IsGymExpansionActive ? "LT_CardGymLinked".Translate() : "LT_CardGymStandalone".Translate(),
                GymSynergyBridge.IsGymExpansionActive ? new Color(1.00f, 0.72f, 0.26f) : Color.gray);
            y += 66f;

            // Table Header
            Rect hdr = new Rect(inRect.x, y, inRect.width, 24f);
            Widgets.DrawBoxSolid(hdr, new Color(0.18f, 0.20f, 0.24f));
            float cx = hdr.x + 8f;
            Widgets.Label(new Rect(cx, hdr.y + 3f, 140f, 20f), "LT_ColColonist".Translate()); cx += 145f;
            Widgets.Label(new Rect(cx, hdr.y + 3f, 250f, 20f), "LT_ColCurrentTraits".Translate()); cx += 255f;
            Widgets.Label(new Rect(cx, hdr.y + 3f, 230f, 20f), "LT_ColClosestBreakthrough".Translate()); cx += 235f;
            Widgets.Label(new Rect(cx, hdr.y + 3f, 195f, 20f), "LT_ColLimitationChallenge".Translate()); cx += 200f;
            Widgets.Label(new Rect(cx, hdr.y + 3f, 80f, 20f), "LT_ColInspect".Translate());
            y += 28f;

            Rect listOut = new Rect(inRect.x, y, inRect.width, inRect.yMax - y);
            float rowH = 36f;
            Rect view = new Rect(0f, 0f, listOut.width - 16f, Mathf.Max(listOut.height, colonists.Count * rowH));
            Widgets.BeginScrollView(listOut, ref scrollPos, view);
            Text.Font = GameFont.Tiny;
            for (int i = 0; i < colonists.Count; i++)
            {
                Pawn p = colonists[i];
                CompLivingTraits comp = p.GetComp<CompLivingTraits>();
                Rect row = new Rect(0f, i * rowH, view.width, rowH - 2f);
                if (i % 2 == 1) Widgets.DrawBoxSolid(row, new Color(1f, 1f, 1f, 0.035f));
                Widgets.DrawHighlightIfMouseover(row);

                float x = 8f;
                Widgets.ThingIcon(new Rect(x, row.y + 4f, 26f, 26f), p);
                Widgets.Label(new Rect(x + 30f, row.y + 9f, 112f, 20f), p.LabelShortCap); x += 145f;

                string traitsStr = p.story?.traits?.allTraits != null && p.story.traits.allTraits.Count > 0
                    ? string.Join(", ", p.story.traits.allTraits.Select(t => t.LabelCap))
                    : (string)"LT_None".Translate();
                Widgets.Label(new Rect(x, row.y + 5f, 248f, 26f), traitsStr); x += 255f;

                // Find highest-progress active track
                GrowthTrackInfo bestInfo = null;
                string bestMile = null;
                float bestProg = -1f;
                foreach (var info in GrowthTrackCatalog.AllTracks)
                {
                    if (!comp.CanAdvanceTrack(info.Id, out string mile)) continue;
                    float pr = comp.GetProgress(info.Id);
                    if (pr > bestProg) { bestProg = pr; bestInfo = info; bestMile = mile; }
                }

                if (bestInfo != null)
                {
                    GUI.color = bestInfo.Accent;
                    Widgets.Label(new Rect(x, row.y + 2f, 226f, 15f), $"{bestMile} ({bestProg:F0}%)");
                    GUI.color = Color.white;
                    Rect bar = new Rect(x, row.y + 19f, 218f, 9f);
                    Widgets.DrawBoxSolid(bar, new Color(0.10f, 0.10f, 0.12f));
                    Widgets.DrawBoxSolid(new Rect(bar.x + 1f, bar.y + 1f, (bar.width - 2f) * Mathf.Clamp01(bestProg / 100f), bar.height - 2f), bestInfo.Accent);
                }
                else
                {
                    GUI.color = Color.gray;
                    Widgets.Label(new Rect(x, row.y + 9f, 220f, 18f), "LT_TraitCapReached".Translate());
                    GUI.color = Color.white;
                }
                x += 235f;

                // Limitation Challenge Column
                if (comp.ActiveChallengeTag != WorkTags.None)
                {
                    GUI.color = new Color(0.45f, 0.94f, 0.62f);
                    Widgets.Label(new Rect(x, row.y + 8f, 192f, 20f),
                        $"{CompLivingTraits.FormatWorkTagLabel(comp.ActiveChallengeTag)}: {comp.ActiveChallengeProgress:F0}%");
                    GUI.color = Color.white;
                }
                else
                {
                    var disabled = comp.GetCurrentlyDisabledTags();
                    if (disabled.Count > 0)
                    {
                        string tagLbl = CompLivingTraits.FormatWorkTagLabel(disabled[0]);
                        if (Widgets.ButtonText(new Rect(x, row.y + 6f, 180f, 22f), "LT_BtnOvercomeTag".Translate(tagLbl)))
                            comp.StartOvercomingTag(disabled[0]);
                    }
                    else
                    {
                        GUI.color = Color.gray;
                        Widgets.Label(new Rect(x, row.y + 9f, 180f, 18f), "LT_NoIncapabilities".Translate());
                        GUI.color = Color.white;
                    }
                }
                x += 200f;

                if (Widgets.ButtonText(new Rect(x, row.y + 6f, 70f, 22f), "LT_BtnFocus".Translate()))
                {
                    CameraJumper.TryJumpAndSelect(p);
                    Close();
                }
            }
            Text.Font = GameFont.Small;
            Widgets.EndScrollView();
        }

        private static void DrawCard(Rect r, string title, string val, Color accent)
        {
            Widgets.DrawBoxSolid(r, new Color(0.14f, 0.15f, 0.18f));
            Widgets.DrawBoxSolid(new Rect(r.x, r.y, r.width, 3f), accent);
            Widgets.DrawBox(r);
            Text.Font = GameFont.Tiny;
            GUI.color = new Color(0.76f, 0.80f, 0.86f);
            Widgets.Label(new Rect(r.x + 8f, r.y + 7f, r.width - 16f, 16f), title);
            Text.Font = GameFont.Small;
            GUI.color = Color.white;
            Widgets.Label(new Rect(r.x + 8f, r.y + 25f, r.width - 16f, 24f), val);
        }
    }
}
