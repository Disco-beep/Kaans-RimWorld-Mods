using System.Collections.Generic;
using RimWorld;
using UnityEngine;
using Verse;

namespace GymExpansion
{
    public class ITab_Pawn_Physique : ITab
    {
        private static readonly Vector2 WinSize = new Vector2(435f, 632f);

        public ITab_Pawn_Physique()
        {
            size = WinSize;
            labelKey = "GymExp_TabPhysique";
        }

        public override bool IsVisible
        {
            get
            {
                Pawn p = SelPawn;
                return p != null && p.RaceProps.Humanlike && p.GetComp<CompPhysique>() != null;
            }
        }

        protected override void FillTab()
        {
            Pawn pawn = SelPawn;
            CompPhysique phys = pawn?.GetComp<CompPhysique>();
            if (phys == null) return;

            phys.EnsureInitialized();

            Rect outer = new Rect(0f, 0f, size.x, size.y).ContractedBy(14f);
            float curY = outer.y;

            Text.Font = GameFont.Medium;
            GUI.color = phys.CategoryColor;
            Widgets.Label(new Rect(outer.x, curY, outer.width - 115f, 30f),
                "GymExp_TabHeader".Translate(pawn.LabelShortCap, phys.CategoryLabel));

            Text.Font = GameFont.Small;
            Text.Anchor = TextAnchor.MiddleRight;
            GUI.color = phys.IsEnhanced ? new Color(1f, 0.42f, 0.42f) : new Color(0.55f, 0.92f, 0.65f);
            Widgets.Label(new Rect(outer.x + outer.width - 115f, curY, 115f, 28f),
                phys.IsEnhanced ? "GymExp_StatusEnhanced".Translate() : "GymExp_StatusNatural".Translate());
            Text.Anchor = TextAnchor.UpperLeft;
            GUI.color = Color.white;
            curY += 30f;

            if (phys.IsLeanBuild)
            {
                GUI.color = new Color(0.45f, 0.90f, 0.85f);
                Widgets.Label(new Rect(outer.x, curY, outer.width, 20f), "GymExp_ArchetypeLeanHint".Translate());
                curY += 20f;
            }
            else if (phys.IsHeavyPowerBuild)
            {
                GUI.color = new Color(0.98f, 0.58f, 0.30f);
                Widgets.Label(new Rect(outer.x, curY, outer.width, 20f), "GymExp_ArchetypePowerHint".Translate());
                curY += 20f;
            }
            GUI.color = Color.white;

            Widgets.DrawLineHorizontal(outer.x, curY, outer.width);
            curY += 7f;

            float heightCm = phys.CurrentHeightCm;
            float totalInches = heightCm / 2.54f;
            int feet = Mathf.FloorToInt(totalInches / 12f);
            int inches = Mathf.RoundToInt(totalInches - feet * 12f);
            if (inches == 12) { feet++; inches = 0; }

            float weightKg = phys.TotalWeightKg;
            float weightLbs = weightKg * 2.20462f;

            DrawStatRow(outer.x, ref curY, outer.width, "GymExp_Height".Translate(), $"{heightCm:F1} cm ({feet}'{inches}\")");
            if (pawn.ageTracker != null && pawn.ageTracker.AgeBiologicalYearsFloat < 18f)
            {
                DrawStatRow(outer.x, ref curY, outer.width, "GymExp_AdultHeightEst".Translate(), $"{phys.GeneticAdultHeightCm * phys.RaceHeightMultiplier:F1} cm");
            }
            DrawStatRow(outer.x, ref curY, outer.width, "GymExp_Weight".Translate(), $"{weightKg:F1} kg ({weightLbs:F0} lb)");
            DrawStatRow(outer.x, ref curY, outer.width, "GymExp_BMI".Translate(), $"{phys.BMI:F1} — {phys.CategoryLabel}");

            // Training Goal & Daily Workout toggle row
            Rect goalRow = new Rect(outer.x, curY, outer.width, 24f);
            Widgets.Label(new Rect(goalRow.x, goalRow.y + 2f, 118f, 22f), "GymExp_TrainingGoal".Translate());
            if (Widgets.ButtonText(new Rect(goalRow.x + 120f, goalRow.y, 130f, 23f), phys.GoalLabel))
            {
                var opts = new List<FloatMenuOption>
                {
                    new FloatMenuOption("GymExp_Goal_Balanced".Translate(), () => phys.Goal = TrainingGoal.Balanced),
                    new FloatMenuOption("GymExp_Goal_LeanCut".Translate(), () => phys.Goal = TrainingGoal.LeanCut),
                    new FloatMenuOption("GymExp_Goal_MassBulk".Translate(), () => phys.Goal = TrainingGoal.MassBulk)
                };
                Find.WindowStack.Add(new FloatMenu(opts));
            }
            bool daily = phys.DailyWorkoutEnabled;
            Widgets.CheckboxLabeled(new Rect(goalRow.x + 258f, goalRow.y, outer.width - 258f, 23f), "GymExp_DailyShort".Translate(), ref daily);
            phys.DailyWorkoutEnabled = daily;
            curY += 28f;

            // Bars
            float muscleNorm = Mathf.Clamp01((phys.MuscleRatio - 0.55f) / 1.50f);
            DrawBar(outer.x, ref curY, outer.width,
                "GymExp_MuscleMass".Translate(phys.MuscleMassKg.ToString("F1"), phys.MusclePercent.ToString("F1")),
                muscleNorm,
                phys.IsEnhanced ? new Color(0.92f, 0.25f, 0.35f) : new Color(0.82f, 0.34f, 0.28f));

            float fatNorm = Mathf.Clamp01(phys.BodyFatPercent / 45f);
            DrawBar(outer.x, ref curY, outer.width,
                "GymExp_BodyFat".Translate(phys.FatMassKg.ToString("F1"), phys.BodyFatPercent.ToString("F1")),
                fatNorm,
                new Color(0.88f, 0.68f, 0.22f));

            float waterNorm = Mathf.Clamp01((phys.BodyWaterPercent - 38f) / 34f);
            DrawBar(outer.x, ref curY, outer.width,
                "GymExp_BodyWater".Translate(phys.BodyWaterKg.ToString("F1"), phys.BodyWaterPercent.ToString("F1"), phys.HydrationStatusLabel),
                waterNorm,
                new Color(0.24f, 0.72f, 0.92f));

            // Personal Records box (Big 3 summary + All 15 Machine PRs button)
            Rect prBox = new Rect(outer.x, curY, outer.width, 44f);
            Widgets.DrawBoxSolid(prBox, new Color(0.14f, 0.15f, 0.18f));
            Widgets.DrawBox(prBox);
            Text.Font = GameFont.Tiny;
            GUI.color = new Color(0.98f, 0.85f, 0.42f);
            Widgets.Label(new Rect(prBox.x + 8f, prBox.y + 3f, prBox.width - 110f, 16f),
                "GymExp_PRHeaderCount".Translate(phys.RecordedPRCount, CompPhysique.AllPRMachines.Length));
            GUI.color = Color.white;
            if (Widgets.ButtonText(new Rect(prBox.xMax - 98f, prBox.y + 3f, 92f, 18f), "GymExp_Btn_AllPRs".Translate()))
            {
                Find.WindowStack.Add(new Dialog_PawnMachinePRs(pawn, phys));
            }
            Widgets.Label(new Rect(prBox.x + 8f, prBox.y + 23f, prBox.width - 16f, 18f),
                "GymExp_PRLine".Translate(phys.BestBenchKg.ToString("F1"), phys.BestSquatKg.ToString("F1"), phys.BestDeadliftKg.ToString("F1"), phys.PowerliftingTotalKg.ToString("F1")));
            Text.Font = GameFont.Small;
            curY += 50f;

            List<Hediff> steroids = phys.GetActiveSteroids();
            if (steroids.Count > 0)
            {
                string names = string.Join(", ", steroids.ConvertAll(h => h.LabelCap));
                GUI.color = new Color(1f, 0.55f, 0.45f);
                Widgets.Label(new Rect(outer.x, curY, outer.width, 20f), "GymExp_ActiveCycles".Translate(names));
                GUI.color = Color.white;
                curY += 20f;
            }

            Widgets.DrawLineHorizontal(outer.x, curY, outer.width);
            curY += 6f;

            GUI.color = new Color(0.95f, 0.88f, 0.55f);
            Widgets.Label(new Rect(outer.x, curY, outer.width, 20f), "GymExp_ActiveEffects".Translate());
            GUI.color = Color.white;
            curY += 20f;

            DrawStatRow(outer.x, ref curY, outer.width, "GymExp_EffCarry".Translate(), FormatFactor(phys.CarryingCapacityFactor));
            DrawStatRow(outer.x, ref curY, outer.width, "GymExp_EffMelee".Translate(), FormatFactor(phys.MeleeDamageFactor));
            DrawStatRow(outer.x, ref curY, outer.width, "GymExp_EffMove".Translate(), FormatFactor(phys.MoveSpeedFactor));
            DrawStatRow(outer.x, ref curY, outer.width, "GymExp_EffDodge".Translate(), FormatOffset(phys.MeleeDodgeOffset, ""));
            DrawStatRow(outer.x, ref curY, outer.width, "GymExp_EffWork".Translate(), FormatFactor(phys.WorkSpeedFactor));
            DrawStatRow(outer.x, ref curY, outer.width, "GymExp_EffCold".Translate(), FormatOffset(phys.ColdInsulationOffset, "°C"));
            DrawStatRow(outer.x, ref curY, outer.width, "GymExp_EffHunger".Translate(), FormatFactor(phys.HungerRateFactor));

            if (Prefs.DevMode)
            {
                curY += 6f;
                float btnW = (outer.width - 15f) / 4f;
                if (Widgets.ButtonText(new Rect(outer.x, curY, btnW, 24f), "+4kg Mus"))
                {
                    phys.ModifyMuscle(4f, respectCap: false);
                    phys.TryUpdateDynamicBodyType();
                }
                if (Widgets.ButtonText(new Rect(outer.x + btnW + 5f, curY, btnW, 24f), "-4kg Mus"))
                {
                    phys.ModifyMuscle(-4f, respectCap: false);
                    phys.TryUpdateDynamicBodyType();
                }
                if (Widgets.ButtonText(new Rect(outer.x + (btnW + 5f) * 2f, curY, btnW, 24f), "+4kg Fat"))
                {
                    phys.ModifyFat(4f);
                    phys.TryUpdateDynamicBodyType();
                }
                if (Widgets.ButtonText(new Rect(outer.x + (btnW + 5f) * 3f, curY, btnW, 24f), "-4kg Fat"))
                {
                    phys.ModifyFat(-4f);
                    phys.TryUpdateDynamicBodyType();
                }

                // Second DevMode row: Height & Balanced Weight controls!
                curY += 28f;
                if (Widgets.ButtonText(new Rect(outer.x, curY, btnW, 24f), "+5cm Hgt"))
                {
                    phys.GeneticAdultHeightCm += 5f;
                    pawn.Drawer?.renderer?.SetAllGraphicsDirty();
                }
                if (Widgets.ButtonText(new Rect(outer.x + btnW + 5f, curY, btnW, 24f), "-5cm Hgt"))
                {
                    phys.GeneticAdultHeightCm -= 5f;
                    pawn.Drawer?.renderer?.SetAllGraphicsDirty();
                }
                if (Widgets.ButtonText(new Rect(outer.x + (btnW + 5f) * 2f, curY, btnW, 24f), "+5kg Wgt"))
                {
                    phys.ModifyMuscle(3f, respectCap: false);
                    phys.ModifyFat(2f);
                    phys.TryUpdateDynamicBodyType();
                }
                if (Widgets.ButtonText(new Rect(outer.x + (btnW + 5f) * 3f, curY, btnW, 24f), "-5kg Wgt"))
                {
                    phys.ModifyMuscle(-3f, respectCap: false);
                    phys.ModifyFat(-2f);
                    phys.TryUpdateDynamicBodyType();
                }
            }
        }

        private static void DrawStatRow(float x, ref float curY, float width, string label, string value)
        {
            Rect row = new Rect(x, curY, width, 19f);
            Widgets.Label(new Rect(row.x, row.y, width * 0.56f, row.height), label);
            Text.Anchor = TextAnchor.UpperRight;
            Widgets.Label(new Rect(row.x + width * 0.56f, row.y, width * 0.44f, row.height), value);
            Text.Anchor = TextAnchor.UpperLeft;
            curY += 19f;
        }

        private static void DrawBar(float x, ref float curY, float width, string label, float fillPercent, Color barColor)
        {
            Widgets.Label(new Rect(x, curY, width, 19f), label);
            curY += 18f;
            Rect barRect = new Rect(x, curY, width, 13f);
            Widgets.DrawBoxSolid(barRect, new Color(0.15f, 0.15f, 0.15f));
            Rect fillRect = new Rect(barRect.x + 1f, barRect.y + 1f, (barRect.width - 2f) * Mathf.Clamp01(fillPercent), barRect.height - 2f);
            Widgets.DrawBoxSolid(fillRect, barColor);
            Widgets.DrawBox(barRect);
            curY += 17f;
        }

        private static string FormatFactor(float factor)
        {
            int pct = Mathf.RoundToInt((factor - 1f) * 100f);
            return pct >= 0 ? $"+{pct}% (x{factor:F2})" : $"{pct}% (x{factor:F2})";
        }

        private static string FormatOffset(float offset, string unit)
        {
            return offset >= 0f ? $"+{offset:F1}{unit}" : $"{offset:F1}{unit}";
        }
    }

    public class Dialog_PawnMachinePRs : Window
    {
        private readonly Pawn pawn;
        private readonly CompPhysique phys;

        public override Vector2 InitialSize => new Vector2(560f, 540f);

        public Dialog_PawnMachinePRs(Pawn pawn, CompPhysique phys)
        {
            this.pawn = pawn;
            this.phys = phys;
            doCloseX = true;
            doCloseButton = true;
            closeOnClickedOutside = true;
            absorbInputAroundWindow = false;
        }

        public override void DoWindowContents(Rect inRect)
        {
            Text.Font = GameFont.Medium;
            GUI.color = new Color(0.98f, 0.85f, 0.42f);
            Widgets.Label(new Rect(inRect.x, inRect.y, inRect.width, 30f),
                "GymExp_AllPRsTitle".Translate(pawn.LabelShortCap));
            GUI.color = Color.white;
            Text.Font = GameFont.Small;

            Widgets.DrawLineHorizontal(inRect.x, inRect.y + 32f, inRect.width);

            float y = inRect.y + 42f;
            float colW = (inRect.width - 16f) * 0.5f;
            var machines = CompPhysique.AllPRMachines;
            int rowsPerCol = Mathf.CeilToInt(machines.Length / 2f);

            for (int i = 0; i < machines.Length; i++)
            {
                GymAnimKind kind = machines[i];
                int col = i / rowsPerCol;
                int row = i % rowsPerCol;
                float rx = inRect.x + col * (colW + 16f);
                float ry = y + row * 36f;

                Rect card = new Rect(rx, ry, colW, 31f);
                Widgets.DrawBoxSolid(card, new Color(0.14f, 0.15f, 0.18f));
                Widgets.DrawBox(card);

                float val = phys.GetMachinePR(kind);
                string label = CompPhysique.GetMachinePRLabel(kind);
                string valStr = CompPhysique.FormatMachinePR(kind, val);

                Widgets.Label(new Rect(card.x + 8f, card.y + 5f, card.width * 0.58f, 22f), label);
                Text.Anchor = TextAnchor.UpperRight;
                GUI.color = val > 0.01f ? new Color(0.98f, 0.86f, 0.42f) : Color.gray;
                Widgets.Label(new Rect(card.x + card.width * 0.56f, card.y + 5f, card.width * 0.40f, 22f), valStr);
                GUI.color = Color.white;
                Text.Anchor = TextAnchor.UpperLeft;
            }

            float footY = inRect.yMax - 68f;
            Widgets.DrawLineHorizontal(inRect.x, footY, inRect.width);
            GUI.color = new Color(0.76f, 0.80f, 0.85f);
            Text.Font = GameFont.Tiny;
            Widgets.Label(new Rect(inRect.x, footY + 6f, inRect.width, 20f),
                "GymExp_AllPRsFooter".Translate(phys.PowerliftingTotalKg.ToString("F1"), phys.TotalWorkoutsCompleted));
            GUI.color = Color.white;
            Text.Font = GameFont.Small;
        }
    }
}
