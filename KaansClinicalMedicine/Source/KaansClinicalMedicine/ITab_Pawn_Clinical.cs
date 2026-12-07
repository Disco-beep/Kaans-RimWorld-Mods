using System.Collections.Generic;
using RimWorld;
using UnityEngine;
using Verse;

namespace KaansClinicalMedicine
{
    public class ITab_Pawn_Clinical : ITab
    {
        private static readonly Vector2 WinSize = new Vector2(430f, 510f);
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

            Rect outer = new Rect(0f, 0f, size.x, size.y).ContractedBy(14f);
            float y = outer.y;

            Text.Font = GameFont.Medium;
            GUI.color = cp.IsInCodeBlue ? new Color(1f, 0.22f, 0.22f) : new Color(0.46f, 0.88f, 0.98f);
            Widgets.Label(new Rect(outer.x, y, outer.width - 96f, 30f), $"{pawn.LabelShortCap} — Clinical Chart");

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

            // Compatible Donors Info
            var compatDonors = new List<string>();
            for (int i = 0; i < 8; i++)
            {
                BloodType donor = (BloodType)i;
                if (BloodTypeUtility.IsCompatible(donor, cp.BloodType))
                    compatDonors.Add(BloodTypeUtility.GetLabel(donor));
            }
            Text.Font = GameFont.Tiny;
            GUI.color = new Color(0.80f, 0.86f, 0.90f);
            Widgets.Label(new Rect(outer.x, y, outer.width, 18f), $"Compatible Donor Blood: {string.Join(", ", compatDonors)}");
            y += 18f;
            Widgets.Label(new Rect(outer.x, y, outer.width, 18f), $"Code Blue Revives: {cp.TimesRevived}   |   Blood Donations: {cp.BloodDonationsGiven}");
            GUI.color = Color.white;
            Text.Font = GameFont.Small;
            y += 22f;

            Widgets.DrawLineHorizontal(outer.x, y, outer.width);
            y += 8f;

            // Vitals Summary Box
            HediffSet hs = pawn.health?.hediffSet;
            float bleed = hs?.BleedRateTotal ?? 0f;
            float bloodLoss = hs?.GetFirstHediffOfDef(HediffDefOf.BloodLoss)?.Severity ?? 0f;
            string vitalsStatus = cp.IsInCodeBlue ? "CODE BLUE — CARDIAC ARREST!"
                : (bleed >= 0.40f ? "CRITICAL BLEEDING"
                : (bloodLoss >= 0.55f ? "SEVERE BLOOD LOSS"
                : (bleed > 0.05f ? "BLEEDING" : "STABLE VITALS")));
            Color vitCol = cp.IsInCodeBlue ? new Color(1f, 0.18f, 0.18f)
                : (bleed >= 0.40f || bloodLoss >= 0.55f ? new Color(1f, 0.55f, 0.28f)
                : (bleed > 0.05f ? new Color(0.98f, 0.84f, 0.36f) : new Color(0.45f, 0.92f, 0.62f)));

            Rect vBox = new Rect(outer.x, y, outer.width, 54f);
            Widgets.DrawBoxSolid(vBox, new Color(0.14f, 0.15f, 0.19f));
            Widgets.DrawBox(vBox);
            GUI.color = vitCol;
            Widgets.Label(new Rect(vBox.x + 10f, vBox.y + 5f, vBox.width - 20f, 22f), vitalsStatus);
            GUI.color = new Color(0.84f, 0.86f, 0.88f);
            Text.Font = GameFont.Tiny;
            Widgets.Label(new Rect(vBox.x + 10f, vBox.y + 30f, vBox.width - 20f, 18f),
                $"Blood Loss: {bloodLoss:P0}   |   Bleed Rate: {bleed:P0}/day   |   Pain: {(hs?.PainTotal ?? 0f):P0}");
            GUI.color = Color.white;
            Text.Font = GameFont.Small;
            y += 62f;

            // Linked Hospital Support Indicators
            bool iv = cp.HasLinkedHospitalFacility(ClinicalDefOf.CM_IVDripStand);
            bool defib = cp.HasLinkedHospitalFacility(ClinicalDefOf.CM_DefibCrashCart);
            bool mri = hs?.HasHediff(ClinicalDefOf.CM_DiagnosticScanBuff) == true;
            Text.Font = GameFont.Tiny;
            GUI.color = new Color(0.75f, 0.88f, 0.95f);
            Widgets.Label(new Rect(outer.x, y, outer.width, 18f),
                $"Hospital Links: IV Drip [{(iv ? "ON" : "-")}]  •  Defib Cart [{(defib ? "READY" : "-")}]  •  MRI Profile [{(mri ? "ACTIVE" : "-")}]");
            GUI.color = Color.white;
            Text.Font = GameFont.Small;
            y += 24f;

            // Active Clinical Conditions & Treatments List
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
                Widgets.Label(listRect, "No active clinical illnesses or treatments.");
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
    }
}
