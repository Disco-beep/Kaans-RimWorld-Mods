using System.Collections.Generic;
using System.Linq;
using RimWorld;
using UnityEngine;
using Verse;

namespace KaansClinicalMedicine
{
    public class MainTabWindow_Clinic : MainTabWindow
    {
        private enum ClinicTab { Triage, BloodBank, Pathology }
        private ClinicTab curTab = ClinicTab.Triage;
        private Vector2 scrollPos;
        private string selectedSpecialty = "All";
        private string searchFilter = "";

        public override Vector2 RequestedTabSize => new Vector2(1020f, 620f);

        private static readonly (string Name, string Cat, string Treatment)[] PathologyGuide = new[]
        {
            ("Pneumonia", "Infectious / Lung", "Tend + Broad-Spectrum Antibiotics + IV Drip Stand"),
            ("Tuberculosis", "Infectious / Chronic Lung", "Sustained tending + Antibiotics (slow immunity race)"),
            ("Bacterial Meningitis", "Infectious / Urgent Brain", "Immediate high-quality tending + Antibiotics + IV Support"),
            ("Sepsis", "Emergency / Bloodstream", "Prevent by tending wounds & Appendicitis; treat with IV + Antibiotics"),
            ("Dengue Fever", "Infectious / Tropical Viral", "Rest, tending, Clinical Morphine & IV Saline hydration"),
            ("Cholera", "Infectious / Dehydration", "IV Saline Bag & IV Drip Stand rapidly stabilize fluid loss"),
            ("Severe Migraine", "Neurological", "Non-lethal; rapid relief from Clinical Morphine & rest"),
            ("Epilepsy", "Neurological / Chronic", "Tend regularly to suppress seizures; permanent cure via Neurosurgery"),
            ("Concussion", "Combat Head Trauma", "Caused by blunt head hits; heals with rest & tending"),
            ("Clinical Burnout", "Neurological / Stress", "Gradually lifts with supportive tending & good mood"),
            ("Hypertension", "Cardiovascular / Chronic", "Detectable via MRI Scan; tend regularly to avoid crisis"),
            ("Appendicitis", "Surgical Emergency!", "Schedule Appendectomy Surgery before 96% rupture into Sepsis!"),
            ("Kidney Stones", "Renal / Severe Pain", "Non-lethal; IV Saline & Morphine ease passage, or Lithotripsy surgery"),
            ("Internal Hemorrhage", "Combat Torso Trauma", "Heavy torso hits; stop via Trauma Surgery or expert tending"),
            ("Bone Fracture", "Combat Limb Trauma", "Apply Orthopedic Cast Kit for 2.5x faster healing & -45% pain"),
            ("Anemia", "Hematology / Post-Bleed", "Cured instantly by compatible Blood Transfusion or IV Saline"),
            ("Pneumothorax", "CRITICAL Lung Collapse", "Penetrating chest trauma — insert Chest Tube Surgery immediately!"),
            ("Circulatory Shock", "ICU Vital Failure (BP<75)", "Blood Transfusion, IV Saline Bag, IV Drip, or Epinephrine shot!"),
            ("Severe Hypoxia", "ICU Vital Failure (SpO2<82%)", "Treat lung collapse/pneumonia or inject Epinephrine for airway relief"),
            ("Tourniquet Ischemia", "Field Complication (>6h)", "Evacuate wounded to a bed and tend so tourniquet auto-releases"),
            ("Undiagnosed Symptoms", "Differential Diagnosis", "Doctors automatically examine or use MRI Scanner to identify"),
            ("Torn Ligament (ACL)", "Sports / Combat Injury", "Orthopedic Cast speeds healing, or Orthopedic Ligament Repair surgery"),
            ("Rotator Cuff Tear", "Lifting / Combat Injury", "Rest, tending & Orthopedic Cast restore shoulder strength"),
            ("Herniated Spinal Disc", "Deadlift / Crush Injury", "Morphine + bed rest, or Spinal Decompression surgery"),
            ("Dislocated Joint", "Combat / Fall Trauma", "Doctors rapidly reduce (pop back) via standard tending"),
            ("Tendinitis", "Overuse Inflammation", "Clears quickly with rest, tending, or Gym Ice Bath / Sauna"),
            ("Steroid Cardiomyopathy", "Gym Steroid Side-Effect", "Heavy stacked steroids -> elevated BP & heart risk; stop cycles & rest"),
            ("Steroid Hepatotoxicity", "Gym Oral Steroid Effect", "Oral anabolics (Dianabol/Winstrol/Anavar) -> flush with IV Saline"),
            ("Endocrine (HPTA) Crash", "Gym Post-Cycle Crash", "Coming off steroids without PCT -> take PCT or clinical recovery"),
            ("Rhabdomyolysis", "Gym Overtraining Crisis", "Extreme enhanced overtraining -> urgent IV Saline & IV Drip flush!")
        };

        public override void DoWindowContents(Rect inRect)
        {
            List<Pawn> colonists = GetColonyHumanlikes();
            Map map = Find.CurrentMap;
            List<Thing> bloodPacks = map != null && ClinicalDefOf.CM_BloodPack != null
                ? map.listerThings.ThingsOfDef(ClinicalDefOf.CM_BloodPack)
                : new List<Thing>();

            int codeBlueCount = 0, activeCases = 0, totalRevives = 0;
            foreach (Pawn p in colonists)
            {
                CompClinicalPatient cp = p.GetComp<CompClinicalPatient>();
                if (cp == null) continue;
                cp.EnsureInit();
                if (cp.IsInCodeBlue) codeBlueCount++;
                totalRevives += cp.TimesRevived;
                if (CountBadClinicalHediffs(p) > 0) activeCases++;
            }

            Text.Font = GameFont.Medium;
            GUI.color = new Color(0.46f, 0.90f, 0.98f);
            Widgets.Label(new Rect(inRect.x, inRect.y, inRect.width, 30f), "CM_DashboardTitle".Translate());
            GUI.color = Color.white;
            Text.Font = GameFont.Small;

            Rect cards = new Rect(inRect.x, inRect.y + 34f, inRect.width, 58f);
            float cardW = (cards.width - 24f) / 4f;
            DrawCard(new Rect(cards.x, cards.y, cardW, cards.height), "CM_Card_CodeBlue".Translate(), codeBlueCount.ToString(), codeBlueCount > 0 ? new Color(1f, 0.22f, 0.22f) : new Color(0.45f, 0.90f, 0.62f));
            DrawCard(new Rect(cards.x + (cardW + 8f), cards.y, cardW, cards.height), "CM_Card_ActiveCases".Translate(), activeCases.ToString(), activeCases > 0 ? new Color(0.98f, 0.72f, 0.32f) : new Color(0.45f, 0.90f, 0.62f));
            DrawCard(new Rect(cards.x + (cardW + 8f) * 2f, cards.y, cardW, cards.height), "CM_Card_BloodUnits".Translate(), bloodPacks.Count.ToString(), new Color(0.96f, 0.42f, 0.46f));
            DrawCard(new Rect(cards.x + (cardW + 8f) * 3f, cards.y, cardW, cards.height), "CM_Card_Revives".Translate(), totalRevives.ToString(), new Color(0.46f, 0.86f, 0.98f));

            Rect tabArea = new Rect(inRect.x, cards.yMax + 36f, inRect.width, inRect.yMax - (cards.yMax + 36f));
            var tabs = new List<TabRecord>
            {
                new TabRecord("CM_SubTab_Triage".Translate(colonists.Count), () => { curTab = ClinicTab.Triage; scrollPos = Vector2.zero; }, curTab == ClinicTab.Triage),
                new TabRecord("CM_SubTab_BloodBank".Translate(bloodPacks.Count), () => { curTab = ClinicTab.BloodBank; scrollPos = Vector2.zero; }, curTab == ClinicTab.BloodBank),
                new TabRecord("CM_SubTab_Pathology".Translate(), () => { curTab = ClinicTab.Pathology; scrollPos = Vector2.zero; }, curTab == ClinicTab.Pathology)
            };

            Widgets.DrawMenuSection(tabArea);
            TabDrawer.DrawTabs(tabArea, tabs);

            Rect inner = tabArea.ContractedBy(10f);
            switch (curTab)
            {
                case ClinicTab.Triage:    DrawTriageTab(inner, colonists); break;
                case ClinicTab.BloodBank: DrawBloodBankTab(inner, colonists, bloodPacks); break;
                case ClinicTab.Pathology: DrawPathologyTab(inner); break;
            }
        }

        private void DrawCard(Rect rect, string title, string value, Color accent)
        {
            Widgets.DrawBoxSolid(rect, new Color(0.14f, 0.15f, 0.19f));
            Widgets.DrawBox(rect);
            Widgets.DrawBoxSolid(new Rect(rect.x, rect.y, rect.width, 3f), accent);
            Text.Font = GameFont.Tiny;
            GUI.color = new Color(0.78f, 0.80f, 0.84f);
            Widgets.Label(new Rect(rect.x + 10f, rect.y + 7f, rect.width - 20f, 18f), title);
            Text.Font = GameFont.Medium;
            GUI.color = accent;
            Widgets.Label(new Rect(rect.x + 10f, rect.y + 24f, rect.width - 20f, 28f), value);
            GUI.color = Color.white;
            Text.Font = GameFont.Small;
        }

        private void DrawTriageTab(Rect rect, List<Pawn> colonists)
        {
            var ordered = colonists
                .OrderByDescending(p => p.GetComp<CompClinicalPatient>()?.IsInCodeBlue == true ? 100 : 0)
                .ThenByDescending(p => p.health?.hediffSet?.BleedRateTotal ?? 0f)
                .ThenByDescending(CountBadClinicalHediffs)
                .ThenBy(p => p.LabelShort)
                .ToList();

            float rowH = 40f;
            Rect viewRect = new Rect(0f, 0f, rect.width - 16f, Mathf.Max(rect.height, ordered.Count * rowH));
            Widgets.BeginScrollView(rect, ref scrollPos, viewRect);

            for (int i = 0; i < ordered.Count; i++)
            {
                Pawn p = ordered[i];
                CompClinicalPatient cp = p.GetComp<CompClinicalPatient>();
                if (cp == null) continue;
                bool codeBlue = cp.IsInCodeBlue;
                float bleed = p.health?.hediffSet?.BleedRateTotal ?? 0f;

                Rect row = new Rect(0f, i * rowH, viewRect.width, rowH - 4f);
                Widgets.DrawBoxSolid(row, codeBlue ? new Color(0.38f, 0.10f, 0.12f) : (i % 2 == 0 ? new Color(0.14f, 0.15f, 0.19f) : new Color(0.16f, 0.18f, 0.22f)));
                Widgets.DrawHighlightIfMouseover(row);

                Widgets.ThingIcon(new Rect(row.x + 6f, row.y + 4f, 28f, 28f), p);
                Widgets.Label(new Rect(row.x + 38f, row.y + 8f, 118f, 22f), p.LabelShortCap);

                // Blood Type
                Color btCol = BloodTypeUtility.GetColor(cp.BloodType);
                GUI.color = btCol;
                Widgets.Label(new Rect(row.x + 158f, row.y + 8f, 44f, 22f), BloodTypeUtility.GetLabel(cp.BloodType));
                GUI.color = Color.white;

                // Compact Live ICU Vitals readout
                cp.RecalculateVitals();
                Text.Font = GameFont.Tiny;
                string vitStr = codeBlue ? "0 bpm | 0/0 | SpO2 LOW" : $"{cp.HeartRateBpm:F0}bpm | {cp.SystolicBp:F0}/{cp.DiastolicBp:F0} | {cp.OxygenSpO2:F0}% | {cp.CoreTempC:F1}°C";
                GUI.color = codeBlue || cp.SystolicBp < 78f || cp.OxygenSpO2 < 85f ? new Color(1f, 0.36f, 0.36f) : new Color(0.74f, 0.88f, 0.94f);
                Widgets.Label(new Rect(row.x + 206f, row.y + 10f, 226f, 20f), vitStr);
                GUI.color = Color.white;

                // Clinical Conditions Summary
                var names = new List<string>();
                if (codeBlue) names.Add("CODE BLUE!");
                if (cp.IsContagious) names.Add("[CONTAGIOUS]");
                if (cp.HasUndiagnosedCondition) names.Add("[EXAM NEEDED]");
                if (bleed >= 0.10f) names.Add($"Bleed {bleed:P0}/d");
                if (p.health?.hediffSet != null)
                {
                    foreach (Hediff h in p.health.hediffSet.hediffs)
                    {
                        if (h.def.defName.StartsWith("CM_") && h.def.isBad && h.def != ClinicalDefOf.CM_CardiacArrest && h.def != ClinicalDefOf.CM_UndiagnosedSymptoms)
                            names.Add($"{h.LabelCap} ({h.Severity:P0})");
                    }
                }
                string summary = names.Count > 0 ? string.Join(" • ", names) : "Healthy & Stable";
                GUI.color = codeBlue ? new Color(1f, 0.35f, 0.35f) : (names.Count > 0 ? new Color(0.98f, 0.78f, 0.42f) : new Color(0.55f, 0.88f, 0.65f));
                Widgets.Label(new Rect(row.x + 436f, row.y + 10f, row.width - 530f, 20f), summary);
                GUI.color = Color.white;
                Text.Font = GameFont.Small;

                if (Widgets.ButtonText(new Rect(row.xMax - 86f, row.y + 6f, 80f, 24f), "Chart"))
                {
                    CameraJumper.TryJumpAndSelect(p);
                    InspectPaneUtility.OpenTab(typeof(ITab_Pawn_Clinical));
                }
            }
            Widgets.EndScrollView();
        }

        private void DrawBloodBankTab(Rect rect, List<Pawn> colonists, List<Thing> packs)
        {
            int[] counts = new int[8];
            for (int i = 0; i < packs.Count; i++)
            {
                CompBloodPack bp = packs[i].TryGetComp<CompBloodPack>();
                if (bp != null) counts[(int)bp.bloodType]++;
            }

            // 8 Blood Type Stockpile Tiles across the top
            float tileW = (rect.width - 56f) / 8f;
            for (int i = 0; i < 8; i++)
            {
                BloodType bt = (BloodType)i;
                Rect t = new Rect(rect.x + i * (tileW + 8f), rect.y, tileW, 74f);
                Color c = BloodTypeUtility.GetColor(bt);
                Widgets.DrawBoxSolid(t, new Color(0.14f, 0.15f, 0.19f));
                Widgets.DrawBox(t);
                Widgets.DrawBoxSolid(new Rect(t.x, t.y, t.width, 4f), c);

                Text.Anchor = TextAnchor.MiddleCenter;
                Text.Font = GameFont.Medium;
                GUI.color = c;
                Widgets.Label(new Rect(t.x, t.y + 10f, t.width, 28f), BloodTypeUtility.GetLabel(bt));
                Text.Font = GameFont.Small;
                GUI.color = counts[i] > 0 ? Color.white : new Color(0.55f, 0.56f, 0.60f);
                Widgets.Label(new Rect(t.x, t.y + 42f, t.width, 24f), $"{counts[i]} units");
                GUI.color = Color.white;
                Text.Anchor = TextAnchor.UpperLeft;
            }

            float y = rect.y + 88f;
            Widgets.Label(new Rect(rect.x, y, rect.width, 24f), "Colony Donors & Blood Types (Right-click a Blood Bank Fridge with any healthy donor to draw a pack):");
            y += 26f;

            Rect listRect = new Rect(rect.x, y, rect.width, rect.yMax - y);
            float rowH = 34f;
            Rect viewRect = new Rect(0f, 0f, listRect.width - 16f, Mathf.Max(listRect.height, colonists.Count * rowH));
            Widgets.BeginScrollView(listRect, ref scrollPos, viewRect);
            for (int i = 0; i < colonists.Count; i++)
            {
                Pawn p = colonists[i];
                CompClinicalPatient cp = p.GetComp<CompClinicalPatient>();
                if (cp == null) continue;
                Rect r = new Rect(0f, i * rowH, viewRect.width, rowH - 3f);
                if (i % 2 == 1) Widgets.DrawBoxSolid(r, new Color(1f, 1f, 1f, 0.035f));

                Widgets.Label(new Rect(r.x + 8f, r.y + 5f, 150f, 22f), p.LabelShortCap);
                GUI.color = BloodTypeUtility.GetColor(cp.BloodType);
                Widgets.Label(new Rect(r.x + 166f, r.y + 5f, 70f, 22f), BloodTypeUtility.GetLabel(cp.BloodType));
                GUI.color = Color.white;

                bool fatigued = p.health?.hediffSet?.HasHediff(ClinicalDefOf.CM_BloodDonorFatigue) == true;
                float bl = p.health?.hediffSet?.GetFirstHediffOfDef(HediffDefOf.BloodLoss)?.Severity ?? 0f;
                bool ready = !fatigued && bl <= 0.15f && !p.Downed;
                GUI.color = ready ? new Color(0.45f, 0.92f, 0.62f) : new Color(0.86f, 0.68f, 0.42f);
                Widgets.Label(new Rect(r.x + 244f, r.y + 5f, 240f, 22f), ready ? "Ready to Donate" : (fatigued ? "Recovering from donation" : "Blood loss too high"));
                GUI.color = Color.white;

                Text.Font = GameFont.Tiny;
                Widgets.Label(new Rect(r.x + 500f, r.y + 7f, 180f, 20f), $"Total Donations: {cp.BloodDonationsGiven}");
                Text.Font = GameFont.Small;
            }
            Widgets.EndScrollView();
        }

        private void DrawPathologyTab(Rect rect)
        {
            PathologyCatalog.EnsureInit();

            // Specialty dropdown + live search bar
            Rect topBar = new Rect(rect.x, rect.y, rect.width, 28f);
            if (Widgets.ButtonText(new Rect(topBar.x, topBar.y, 210f, 26f), $"Specialty: {selectedSpecialty}"))
            {
                var opts = new List<FloatMenuOption> { new FloatMenuOption($"All ({PathologyCatalog.All.Count})", () => { selectedSpecialty = "All"; scrollPos = Vector2.zero; }) };
                foreach (string sp in PathologyCatalog.Specialties)
                {
                    string captured = sp;
                    int cnt = PathologyCatalog.All.Count(e => e.Specialty == captured);
                    opts.Add(new FloatMenuOption($"{captured} ({cnt})", () => { selectedSpecialty = captured; scrollPos = Vector2.zero; }));
                }
                Find.WindowStack.Add(new FloatMenu(opts));
            }

            Widgets.Label(new Rect(topBar.x + 224f, topBar.y + 3f, 60f, 22f), "Search:");
            searchFilter = Widgets.TextField(new Rect(topBar.x + 284f, topBar.y, 260f, 26f), searchFilter ?? "");

            string q = (searchFilter ?? "").Trim().ToLowerInvariant();
            var filtered = PathologyCatalog.All.Where(e =>
                (selectedSpecialty == "All" || e.Specialty == selectedSpecialty) &&
                (string.IsNullOrEmpty(q) || e.Label.ToLowerInvariant().Contains(q) || e.Specialty.ToLowerInvariant().Contains(q) || e.TreatmentHint.ToLowerInvariant().Contains(q))
            ).ToList();

            Text.Anchor = TextAnchor.MiddleRight;
            GUI.color = new Color(0.76f, 0.88f, 0.94f);
            Widgets.Label(new Rect(topBar.xMax - 220f, topBar.y, 216f, 26f), $"Showing {filtered.Count} / {PathologyCatalog.All.Count} Clinical Cases");
            GUI.color = Color.white;
            Text.Anchor = TextAnchor.UpperLeft;

            Rect listRect = new Rect(rect.x, topBar.yMax + 6f, rect.width, rect.height - 34f);
            float rowH = 34f;
            Rect viewRect = new Rect(0f, 0f, listRect.width - 16f, Mathf.Max(listRect.height, filtered.Count * rowH));
            Widgets.BeginScrollView(listRect, ref scrollPos, viewRect);
            for (int i = 0; i < filtered.Count; i++)
            {
                PathologyEntry d = filtered[i];
                Rect r = new Rect(0f, i * rowH, viewRect.width, rowH - 3f);
                Widgets.DrawBoxSolid(r, i % 2 == 0 ? new Color(0.14f, 0.15f, 0.19f) : new Color(0.16f, 0.18f, 0.22f));

                GUI.color = new Color(0.98f, 0.84f, 0.44f);
                Widgets.Label(new Rect(r.x + 10f, r.y + 5f, 196f, 22f), d.Label);
                GUI.color = new Color(0.54f, 0.84f, 0.98f);
                Text.Font = GameFont.Tiny;
                Widgets.Label(new Rect(r.x + 210f, r.y + 7f, 128f, 20f), d.Specialty);
                GUI.color = new Color(0.88f, 0.90f, 0.92f);
                Widgets.Label(new Rect(r.x + 342f, r.y + 7f, r.width - 352f, 20f), d.TreatmentHint);
                GUI.color = Color.white;
                Text.Font = GameFont.Small;
            }
            Widgets.EndScrollView();
        }

        private static int CountBadClinicalHediffs(Pawn p)
        {
            if (p?.health?.hediffSet == null) return 0;
            int c = 0;
            foreach (Hediff h in p.health.hediffSet.hediffs)
                if (h.def.defName.StartsWith("CM_") && h.def.isBad) c++;
            return c;
        }

        private static List<Pawn> GetColonyHumanlikes()
        {
            Map map = Find.CurrentMap;
            if (map?.mapPawns == null) return new List<Pawn>();
            return map.mapPawns.FreeColonistsSpawned.Where(p => p.RaceProps.Humanlike).ToList();
        }
    }
}
