using System.Collections.Generic;
using RimWorld;
using UnityEngine;
using Verse;

namespace KaansMartialArts
{
    public class ITab_Pawn_MartialArts : ITab
    {
        private static readonly Vector2 WinSize = new Vector2(475f, 728f);
        private Vector2 techScrollPos;

        public ITab_Pawn_MartialArts()
        {
            size = WinSize;
            labelKey = "MA_TabLabel";
        }

        public override bool IsVisible => SelPawn != null && SelPawn.RaceProps.Humanlike && SelPawn.GetComp<CompMartialArts>() != null;

        protected override void FillTab()
        {
            Pawn pawn = SelPawn;
            CompMartialArts ma = pawn?.GetComp<CompMartialArts>();
            if (ma == null) return;
            ma.EnsureInitialized();

            Rect outer = new Rect(0f, 0f, size.x, size.y).ContractedBy(14f);
            float y = outer.y;

            // Header: Style & Belt Rank
            Text.Font = GameFont.Medium;
            GUI.color = MartialTechniqueCatalog.GetStyleColor(ma.ActiveStyle);
            Widgets.Label(new Rect(outer.x, y, outer.width - 135f, 28f),
                $"{MartialTechniqueCatalog.GetStyleLabel(ma.ActiveStyle)}");
            Text.Anchor = TextAnchor.UpperRight;
            GUI.color = MartialTechniqueCatalog.GetBeltColor(ma.ActiveBelt);
            Widgets.Label(new Rect(outer.xMax - 135f, y + 2f, 135f, 26f),
                MartialTechniqueCatalog.GetBeltLabel(ma.ActiveBelt));
            Text.Anchor = TextAnchor.UpperLeft;
            GUI.color = Color.white;
            Text.Font = GameFont.Small;
            y += 30f;

            // Gym Expansion Synergy / Weight Class + Weapon Mode summary bar
            GymPhysiqueSnapshot snap = GymExpansionBridge.GetSnapshot(pawn);
            EquippedWeaponMode mode = ma.GetEquippedWeaponMode(out ThingWithComps primary);
            string modeStr = mode == EquippedWeaponMode.Unarmed ? "Unarmed (Full Focus)"
                           : (mode == EquippedWeaponMode.Blunt ? $"Blunt Synergy ({primary?.LabelShortCap}) +Bonus Move!"
                           : (mode == EquippedWeaponMode.Sharp ? $"Sharp Synergy ({primary?.LabelShortCap})" : "Ranged (Stance Inactive)"));

            Rect infoBox = new Rect(outer.x, y, outer.width, 54f);
            Widgets.DrawBoxSolid(infoBox, new Color(0.14f, 0.15f, 0.18f));
            Widgets.DrawBox(infoBox);
            Text.Font = GameFont.Tiny;
            GUI.color = snap.FromGymExpansion ? new Color(0.55f, 0.92f, 0.68f) : new Color(0.80f, 0.84f, 0.90f);
            string gymTag = snap.FromGymExpansion ? " [Gym Expansion Linked]" : "";
            Widgets.Label(new Rect(infoBox.x + 8f, infoBox.y + 4f, infoBox.width - 16f, 16f),
                $"Division: {snap.WeightClassLabel} ({snap.WeightKg:F0} kg){gymTag}  |  Record: {ma.FightWins}W - {ma.FightLosses}L");
            GUI.color = new Color(0.98f, 0.86f, 0.44f);
            Widgets.Label(new Rect(infoBox.x + 8f, infoBox.y + 20f, infoBox.width - 16f, 16f),
                $"Weapon Mode: {modeStr}");
            GUI.color = Color.white;
            Widgets.Label(new Rect(infoBox.x + 8f, infoBox.y + 36f, infoBox.width - 16f, 16f),
                $"Melee Dmg: x{ma.GetPassiveMeleeDamageMultiplier():F2}  |  Dodge: +{ma.GetPassiveDodgeOffset():F1}  |  Armor Pen Bonus: +{Mathf.RoundToInt(ma.GetArmorPenetrationBonus() * 100f)}%");
            Text.Font = GameFont.Small;
            y += 60f;

            // 5 Style Mastery Bars (click any style to switch active stance!)
            Text.Font = GameFont.Tiny;
            GUI.color = new Color(0.80f, 0.84f, 0.90f);
            Widgets.Label(new Rect(outer.x, y, outer.width, 16f), "Disciplines (click any style to switch active fighting stance):");
            GUI.color = Color.white;
            y += 17f;

            foreach (var style in MartialTechniqueCatalog.AllStyles)
            {
                bool unlocked = ma.IsStyleUnlocked(style);
                float m = ma.GetMastery(style);
                bool active = style == ma.ActiveStyle;
                Rect row = new Rect(outer.x, y, outer.width, 20f);
                if (active) Widgets.DrawBoxSolid(row, new Color(0.24f, 0.28f, 0.34f));
                else if (MartialTechniqueCatalog.IsLegendaryStyle(style)) Widgets.DrawBoxSolid(row, new Color(0.20f, 0.17f, 0.10f));
                Widgets.DrawHighlightIfMouseover(row);
                if (Widgets.ButtonInvisible(row))
                {
                    if (unlocked) ma.ActiveStyle = style;
                    else Messages.Message(ma.GetStyleLockReason(style), MessageTypeDefOf.RejectInput, historical: false);
                }

                string prefix = active ? "> " : (unlocked ? "   " : "[?] ");
                GUI.color = !unlocked ? new Color(0.68f, 0.60f, 0.40f)
                          : (active ? MartialTechniqueCatalog.GetStyleColor(style) : Color.white);
                Widgets.Label(new Rect(row.x + 4f, row.y + 2f, 162f, 18f), prefix + MartialTechniqueCatalog.GetStyleLabel(style));
                GUI.color = Color.white;

                Rect bar = new Rect(row.x + 168f, row.y + 3f, outer.width - 258f, 14f);
                Widgets.DrawBoxSolid(bar, new Color(0.12f, 0.12f, 0.14f));
                if (unlocked)
                    Widgets.DrawBoxSolid(new Rect(bar.x + 1f, bar.y + 1f, (bar.width - 2f) * (m / 100f), bar.height - 2f), MartialTechniqueCatalog.GetStyleColor(style));
                Widgets.DrawBox(bar);

                Text.Anchor = TextAnchor.UpperRight;
                GUI.color = unlocked ? Color.white : new Color(0.75f, 0.65f, 0.35f);
                Widgets.Label(new Rect(outer.xMax - 86f, row.y + 2f, 82f, 18f), unlocked ? $"{m:F0}/100" : "LOCKED");
                GUI.color = Color.white;
                Text.Anchor = TextAnchor.UpperLeft;
                if (!unlocked) TooltipHandler.TipRegion(row, ma.GetStyleLockReason(style));
                y += 22f;
            }

            y += 6f;
            // Auto-Cast Toggle + Techniques Header
            bool auto = ma.AutoCastEnabled;
            Widgets.CheckboxLabeled(new Rect(outer.x, y, 225f, 22f), "Auto-Cast Techniques in Melee", ref auto);
            ma.AutoCastEnabled = auto;
            GUI.color = new Color(0.95f, 0.85f, 0.48f);
            Text.Anchor = TextAnchor.UpperRight;
            Widgets.Label(new Rect(outer.x + 225f, y + 3f, outer.width - 225f, 18f), "Pin up to 4 moves to Draft bar");
            Text.Anchor = TextAnchor.UpperLeft;
            GUI.color = Color.white;
            y += 24f;

            // Scrollable 10 Progressive Techniques + Blunt Bonus Move!
            float devH = Prefs.DevMode ? 32f : 0f;
            Rect listOut = new Rect(outer.x, y, outer.width, outer.yMax - y - devH);
            var techs = MartialTechniqueCatalog.GetForStyle(ma.ActiveStyle, includeBluntBonus: true);
            float rowH = 40f;
            Rect view = new Rect(0f, 0f, listOut.width - 16f, Mathf.Max(listOut.height, techs.Count * rowH));
            Widgets.BeginScrollView(listOut, ref techScrollPos, view);
            for (int i = 0; i < techs.Count; i++)
            {
                var tech = techs[i];
                bool unlocked = ma.IsTechniqueUnlocked(tech);
                Rect r = new Rect(0f, i * rowH, view.width, rowH - 3f);
                Widgets.DrawBoxSolid(r, unlocked ? new Color(0.16f, 0.18f, 0.21f) : new Color(0.11f, 0.11f, 0.13f));
                Widgets.DrawBox(r);

                GUI.color = unlocked ? (tech.RequiresBlunt ? new Color(0.45f, 0.88f, 1.0f) : new Color(0.98f, 0.86f, 0.42f)) : Color.gray;
                string reqTag = tech.RequiresBlunt ? $"[Blunt Lv.{tech.RequiredLevel}]" : $"[Lv.{tech.RequiredLevel}]";
                Widgets.Label(new Rect(r.x + 6f, r.y + 3f, r.width - 78f, 16f), $"{reqTag} {tech.Label}");
                GUI.color = unlocked ? new Color(0.82f, 0.86f, 0.90f) : new Color(0.50f, 0.50f, 0.54f);
                Widgets.Label(new Rect(r.x + 6f, r.y + 19f, r.width - 78f, 16f), tech.Description);
                GUI.color = Color.white;

                if (unlocked)
                {
                    bool pinned = ma.IsPinned(tech.Id);
                    Rect pinBtn = new Rect(r.xMax - 64f, r.y + 8f, 58f, 22f);
                    GUI.color = pinned ? new Color(0.48f, 0.92f, 0.56f) : Color.white;
                    if (Widgets.ButtonText(pinBtn, pinned ? "Pinned" : "Pin"))
                        ma.TogglePin(tech.Id);
                    GUI.color = Color.white;
                }
                else
                {
                    Text.Anchor = TextAnchor.MiddleCenter;
                    GUI.color = Color.gray;
                    Widgets.Label(new Rect(r.xMax - 64f, r.y + 8f, 58f, 22f), "Locked");
                    GUI.color = Color.white;
                    Text.Anchor = TextAnchor.UpperLeft;
                }
            }
            Widgets.EndScrollView();
            Text.Font = GameFont.Small;

            // DevMode Mastery Controls (ONLY visible when Development Mode is ON!)
            if (Prefs.DevMode)
            {
                float dy = outer.yMax - 26f;
                float bw = (outer.width - 10f) / 3f;
                if (Widgets.ButtonText(new Rect(outer.x, dy, bw, 24f), "+20 Mastery"))
                    ma.AddMastery(ma.ActiveStyle, 20f);
                if (Widgets.ButtonText(new Rect(outer.x + bw + 5f, dy, bw, 24f), "Set Lv.100"))
                    ma.SetMasteryDirect(ma.ActiveStyle, 100f);
                if (Widgets.ButtonText(new Rect(outer.x + (bw + 5f) * 2f, dy, bw, 24f), "Max All 7"))
                {
                    foreach (var s in MartialTechniqueCatalog.AllStyles) ma.SetMasteryDirect(s, 100f);
                }
            }
        }
    }
}
