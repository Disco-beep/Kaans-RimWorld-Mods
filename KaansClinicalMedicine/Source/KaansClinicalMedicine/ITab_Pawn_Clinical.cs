using System.Collections.Generic;
using RimWorld;
using UnityEngine;
using Verse;

namespace KaansClinicalMedicine
{
    public class ITab_Pawn_Clinical : ITab
    {
        private static readonly Vector2 WinSize = new Vector2(445f, 575f);
        private Vector2 scrollPos;

        public ITab_Pawn_Clinical()
        {
            size = WinSize;
            labelKey = "CM_TabLabel";
        }

        public override bool IsVisible
        {
            get
            {
                Pawn p = SelPawn;
                return p != null && p.RaceProps.Humanlike && p.GetComp<CompClinicalPatient>() != null;
            }
        }

        protected override void FillTab()
        {
            Pawn pawn = SelPawn;
            CompClinicalPatient cp = pawn?.GetComp<CompClinicalPatient>();
            if (cp == null) return;
            cp.EnsureInit();
            cp.RecalculateVitals();

            Rect outer = new Rect(0f, 0f, size.x, size.y).ContractedBy(14f);
            float y = outer.y;

            Text.Font = GameFont.Medium;
            GUI.color = cp.IsInCodeBlue ? new Color(1f, 0.20f, 0.20f) : new Color(0.46f, 0.88f, 0.98f);
            Widgets.Label(new Rect(outer.x, y, outer.width - 96f, 30f), $"{pawn.LabelShortCap} — ICU Chart");

            // Blood Type Pill
            Rect btRect = new Rect(outer.xMax - 88f, y + 2f, 88f, 26f);
            Color btCol = BloodTypeUtility.GetColor(cp.BloodType);
            Widgets.DrawBoxSolid(btRect, new Color(btCol.r * 0.22f, btCol.g * 0.22f, btCol.b * 0.22f));
            Widgets.DrawBox(btRect);
            Text.Font = GameFont.Small;
            Text.Anchor = TextAnchor.MiddleCenter;
            GUI.color = btCol;
            Widgets.Label(btRect, $"Type {BloodTypeUtility.GetLabel(cp.BloodType)}");
            Text.Anchor = TextAnchor.UpperLeft;
            GUI.color = Color.white;
            y += 34f;

            // Live 4-Panel ICU Vital Signs Monitor (BPM | BP | SpO2 | Temp)
            float tileW = (outer.width - 18f) / 4f;
            Color hrCol = cp.IsInCodeBlue || cp.HeartRateBpm >= 135f || cp.HeartRateBpm < 48f ? new Color(1f, 0.28f, 0.28f)
                : (cp.HeartRateBpm >= 108f ? new Color(0.98f, 0.78f, 0.32f) : new Color(0.42f, 0.94f, 0.56f));
            Color bpCol = cp.SystolicBp < 78f || cp.SystolicBp >= 160f ? new Color(1f, 0.28f, 0.28f)
                : (cp.SystolicBp < 95f || cp.SystolicBp >= 140f ? new Color(0.98f, 0.78f, 0.32f) : new Color(0.42f, 0.94f, 0.56f));
            Color oxCol = cp.OxygenSpO2 < 85f ? new Color(1f, 0.28f, 0.28f)
                : (cp.OxygenSpO2 < 93f ? new Color(0.98f, 0.78f, 0.32f) : new Color(0.44f, 0.86f, 0.98f));
            Color tmpCol = cp.CoreTempC >= 39.2f ? new Color(1f, 0.32f, 0.28f)
                : (cp.CoreTempC >= 37.9f ? new Color(0.98f, 0.78f, 0.32f) : new Color(0.86f, 0.90f, 0.94f));

            DrawVitalTile(new Rect(outer.x, y, tileW, 48f), "HEART RATE", cp.IsInCodeBlue ? "ASYSTOLE" : $"{cp.HeartRateBpm:F0} bpm", hrCol);
            DrawVitalTile(new Rect(outer.x + (tileW + 6f), y, tileW, 48f), "BLOOD PRES", cp.IsInCodeBlue ? "0 / 0" : $"{cp.SystolicBp:F0}/{cp.DiastolicBp:F0}", bpCol);
            DrawVitalTile(new Rect(outer.x + (tileW + 6f) * 2f, y, tileW, 48f), "OXYGEN SpO2", $"{cp.OxygenSpO2:F0}%", oxCol);
            DrawVitalTile(new Rect(outer.x + (tileW + 6f) * 3f, y, tileW, 48f), "CORE TEMP", $"{cp.CoreTempC:F1}°C", tmpCol);
            y += 54f;

            // Emergency Banner Flags (Contagious / Undiagnosed / Code Blue)
            if (cp.IsInCodeBlue)
            {
                DrawBanner(new Rect(outer.x, y, outer.width, 22f), "CODE BLUE — CARDIAC ARREST! PERFORM CPR OR DEFIBRILLATE!", new Color(0.62f, 0.08f, 0.10f), Color.white);
                y += 26f;
            }
            if (cp.HasUndiagnosedCondition)
            {
                DrawBanner(new Rect(outer.x, y, outer.width, 22f), "DIAGNOSIS PENDING — Right-click with Doctor to Examine or use MRI!", new Color(0.42f, 0.32f, 0.08f), new Color(1f, 0.90f, 0.45f));
                y += 26f;
            }
            if (cp.IsContagious)
            {
                DrawBanner(new Rect(outer.x, y, outer.width, 22f), "CONTAGIOUS — Isolate in Sterile Hospital Room & give Antibiotics!", new Color(0.46f, 0.14f, 0.24f), new Color(1f, 0.72f, 0.80f));
                y += 26f;
            }

            // Compatible Donors & Pharmacology stats
            var compatDonors = new List<string>();
            for (int i = 0; i < 8; i++)
            {
                BloodType donor = (BloodType)i;
                if (BloodTypeUtility.IsCompatible(donor, cp.BloodType))
                    compatDonors.Add(BloodTypeUtility.GetLabel(donor));
            }
            Text.Font = GameFont.Tiny;
            GUI.color = new Color(0.80f, 0.86f, 0.90f);
            Widgets.Label(new Rect(outer.x, y, outer.width, 18f), $"Compatible Blood: {string.Join(", ", compatDonors)}");
            y += 17f;
            Widgets.Label(new Rect(outer.x, y, outer.width, 18f),
                $"Antibiotic Efficacy: {cp.AntibioticEfficacy:P0}   |   Revives: {cp.TimesRevived}   |   Donations: {cp.BloodDonationsGiven}");
            y += 17f;

            HediffSet hs = pawn.health?.hediffSet;
            bool iv = cp.HasLinkedHospitalFacility(ClinicalDefOf.CM_IVDripStand);
            bool defib = cp.HasLinkedHospitalFacility(ClinicalDefOf.CM_DefibCrashCart);
            bool mri = hs?.HasHediff(ClinicalDefOf.CM_DiagnosticScanBuff) == true;
            GUI.color = new Color(0.72f, 0.88f, 0.96f);
            Widgets.Label(new Rect(outer.x, y, outer.width, 18f),
                $"ICU Links: IV Drip [{(iv ? "ON" : "-")}]  •  Defib Cart [{(defib ? "READY" : "-")}]  •  MRI Profile [{(mri ? "ACTIVE" : "-")}]");
            GUI.color = Color.white;
            Text.Font = GameFont.Small;
            y += 22f;

            Widgets.DrawLineHorizontal(outer.x, y, outer.width);
            y += 6f;

            Widgets.Label(new Rect(outer.x, y, outer.width, 22f), "Active Clinical Conditions & Treatments:");
            y += 22f;

            var active = new List<Hediff>();
            if (hs != null)
            {
                foreach (Hediff h in hs.hediffs)
                {
                    if (h.def.defName.StartsWith("CM_") || h.def == HediffDefOf.BloodLoss || h.def == HediffDefOf.WoundInfection)
                        active.Add(h);
                }
            }

            Rect listRect = new Rect(outer.x, y, outer.width, outer.yMax - y);
            if (active.Count == 0)
            {
                GUI.color = new Color(0.55f, 0.88f, 0.65f);
                Widgets.Label(listRect, "All clinical vitals nominal — no active conditions.");
                GUI.color = Color.white;
                return;
            }

            float rowH = 30f;
            Rect viewRect = new Rect(0f, 0f, listRect.width - 16f, Mathf.Max(listRect.height, active.Count * rowH));
            Widgets.BeginScrollView(listRect, ref scrollPos, viewRect);
            for (int i = 0; i < active.Count; i++)
            {
                Hediff h = active[i];
                Rect r = new Rect(0f, i * rowH, viewRect.width, rowH - 3f);
                Widgets.DrawBoxSolid(r, new Color(0.15f, 0.16f, 0.20f));
                GUI.color = h.def.isBad ? new Color(0.98f, 0.56f, 0.48f) : new Color(0.48f, 0.90f, 0.84f);
                Widgets.Label(new Rect(r.x + 8f, r.y + 4f, r.width - 96f, 20f), h.LabelCap);
                GUI.color = new Color(0.84f, 0.84f, 0.86f);
                Text.Font = GameFont.Tiny;
                Text.Anchor = TextAnchor.MiddleRight;
                Widgets.Label(new Rect(r.xMax - 86f, r.y + 3f, 80f, 20f), $"{h.Severity:P0}");
                Text.Anchor = TextAnchor.UpperLeft;
                Text.Font = GameFont.Small;
                GUI.color = Color.white;
                TooltipHandler.TipRegion(r, h.def.description);
            }
            Widgets.EndScrollView();
        }

        private static void DrawVitalTile(Rect r, string label, string value, Color accent)
        {
            Widgets.DrawBoxSolid(r, new Color(0.11f, 0.13f, 0.17f));
            Widgets.DrawBox(r);
            Widgets.DrawBoxSolid(new Rect(r.x, r.y, r.width, 3f), accent);
            Text.Anchor = TextAnchor.UpperCenter;
            Text.Font = GameFont.Tiny;
            GUI.color = new Color(0.72f, 0.76f, 0.82f);
            Widgets.Label(new Rect(r.x, r.y + 5f, r.width, 16f), label);
            Text.Font = GameFont.Small;
            GUI.color = accent;
            Widgets.Label(new Rect(r.x, r.y + 22f, r.width, 22f), value);
            GUI.color = Color.white;
            Text.Anchor = TextAnchor.UpperLeft;
        }

        private static void DrawBanner(Rect r, string text, Color bg, Color fg)
        {
            Widgets.DrawBoxSolid(r, bg);
            Text.Font = GameFont.Tiny;
            Text.Anchor = TextAnchor.MiddleCenter;
            GUI.color = fg;
            Widgets.Label(r, text);
            GUI.color = Color.white;
            Text.Anchor = TextAnchor.UpperLeft;
            Text.Font = GameFont.Small;
        }
    }
}
