using System;
using System.Collections.Generic;
using System.Linq;
using RimWorld;
using UnityEngine;
using Verse;

namespace GymExpansion
{
    public class MainTabWindow_Gym : MainTabWindow
    {
        private enum GymSubTab
        {
            Colonists,
            Records,
            Equipment,
            Steroids
        }

        private enum SortColumn
        {
            Name,
            Height,
            Weight,
            BMI,
            Muscle,
            Fat,
            Water
        }

        private GymSubTab curTab = GymSubTab.Colonists;
        private SortColumn sortColumn = SortColumn.Muscle;
        private bool sortDescending = true;
        private GymAnimKind selectedPRMachine = GymAnimKind.None; // None = Powerlifting Big 3 Total
        private Vector2 scrollPos;

        public override Vector2 RequestedTabSize => new Vector2(1100f, 640f);

        public override void DoWindowContents(Rect inRect)
        {
            List<Pawn> colonists = GetColonyHumanlikes();
            List<Building> gymBuildings = GetMapGymBuildings();

            Rect headerRect = new Rect(inRect.x, inRect.y, inRect.width - 235f, 30f);
            Text.Font = GameFont.Medium;
            GUI.color = new Color(0.98f, 0.84f, 0.42f);
            Widgets.Label(headerRect, "GymExp_MainWindowTitle".Translate());
            GUI.color = Color.white;
            Text.Font = GameFont.Small;

            // Colony Lifting Meet button in top-right header
            GameComponent_GymMeet meetComp = Current.Game?.GetComponent<GameComponent_GymMeet>();
            if (meetComp != null)
            {
                Rect meetBtn = new Rect(inRect.xMax - 225f, inRect.y + 1f, 225f, 28f);
                bool canHost = meetComp.CanHostMeet(Find.CurrentMap, out string failReason);
                GUI.color = canHost ? new Color(1f, 0.88f, 0.48f) : new Color(0.62f, 0.62f, 0.65f);
                if (Widgets.ButtonText(meetBtn, "GymExp_Btn_HostMeet".Translate()))
                {
                    if (canHost)
                    {
                        meetComp.HostLiftingMeet(Find.CurrentMap);
                    }
                    else if (!string.IsNullOrEmpty(failReason))
                    {
                        Messages.Message(failReason, MessageTypeDefOf.RejectInput, historical: false);
                    }
                }
                GUI.color = Color.white;
                string tip = canHost ? "GymExp_Btn_HostMeetDesc".Translate().ToString() : failReason;
                if (meetComp.CurrentChampion != null)
                {
                    tip += "\n\n" + "GymExp_CurrentChampionLine".Translate(meetComp.CurrentChampion.LabelShortCap);
                }
                TooltipHandler.TipRegion(meetBtn, tip);
            }

            Rect cardsRect = new Rect(inRect.x, inRect.y + 34f, inRect.width, 62f);
            DrawSummaryCards(cardsRect, colonists, gymBuildings);

            Rect tabsContainer = new Rect(inRect.x, cardsRect.yMax + 38f, inRect.width, inRect.height - (cardsRect.yMax - inRect.y) - 38f);
            var tabs = new List<TabRecord>
            {
                new TabRecord("GymExp_SubTab_Colonists".Translate(colonists.Count), () => { curTab = GymSubTab.Colonists; scrollPos = Vector2.zero; }, curTab == GymSubTab.Colonists),
                new TabRecord("GymExp_SubTab_Records".Translate(), () => { curTab = GymSubTab.Records; scrollPos = Vector2.zero; }, curTab == GymSubTab.Records),
                new TabRecord("GymExp_SubTab_Equipment".Translate(gymBuildings.Count), () => { curTab = GymSubTab.Equipment; scrollPos = Vector2.zero; }, curTab == GymSubTab.Equipment),
                new TabRecord("GymExp_SubTab_Steroids".Translate(), () => { curTab = GymSubTab.Steroids; scrollPos = Vector2.zero; }, curTab == GymSubTab.Steroids)
            };

            Widgets.DrawMenuSection(tabsContainer);
            TabDrawer.DrawTabs(tabsContainer, tabs);

            Rect bodyRect = tabsContainer.ContractedBy(10f);
            switch (curTab)
            {
                case GymSubTab.Colonists: DrawColonistsTab(bodyRect, colonists); break;
                case GymSubTab.Records: DrawRecordsTab(bodyRect, colonists); break;
                case GymSubTab.Equipment: DrawEquipmentTab(bodyRect, gymBuildings); break;
                case GymSubTab.Steroids: DrawSteroidsTab(bodyRect, colonists); break;
            }
        }

        private static List<Pawn> GetColonyHumanlikes()
        {
            Map map = Find.CurrentMap;
            if (map != null)
            {
                return map.mapPawns.FreeColonistsSpawned
                    .Where(p => p.RaceProps.Humanlike && p.GetComp<CompPhysique>() != null)
                    .ToList();
            }
            return PawnsFinder.AllMapsCaravansAndTravellingTransporters_Alive_FreeColonists
                .Where(p => p.RaceProps.Humanlike && p.GetComp<CompPhysique>() != null)
                .ToList();
        }

        private static List<Building> GetMapGymBuildings()
        {
            Map map = Find.CurrentMap;
            if (map == null) return new List<Building>();
            return map.listerBuildings.allBuildingsColonist
                .Where(b => b.TryGetComp<CompGymEquipment>() != null)
                .ToList();
        }

        private static void DrawSummaryCards(Rect rect, List<Pawn> colonists, List<Building> buildings)
        {
            float gap = 10f;
            float cardW = (rect.width - gap * 3f) / 4f;

            float avgHeight = 0f, avgWeight = 0f;
            int leanCount = 0, powerCount = 0, enhancedCount = 0;

            foreach (Pawn p in colonists)
            {
                CompPhysique phys = p.GetComp<CompPhysique>();
                if (phys == null) continue;
                phys.EnsureInitialized();
                avgHeight += phys.CurrentHeightCm;
                avgWeight += phys.TotalWeightKg;
                if (phys.IsLeanBuild || phys.Category == PhysiqueCategory.Athletic) leanCount++;
                if (phys.IsHeavyPowerBuild || phys.Category == PhysiqueCategory.Muscular) powerCount++;
                if (phys.IsEnhanced) enhancedCount++;
            }
            if (colonists.Count > 0)
            {
                avgHeight /= colonists.Count;
                avgWeight /= colonists.Count;
            }

            int compCount = buildings.Count(b => b.TryGetComp<CompGymEquipment>().Props.workoutType == GymWorkoutType.Compound);
            int isoCount = buildings.Count(b => b.TryGetComp<CompGymEquipment>().Props.workoutType == GymWorkoutType.Isolation);
            int cardioRecCount = buildings.Count(b =>
            {
                GymWorkoutType t = b.TryGetComp<CompGymEquipment>().Props.workoutType;
                return t == GymWorkoutType.Cardio || t == GymWorkoutType.Hybrid || t == GymWorkoutType.Recovery;
            });

            DrawCard(new Rect(rect.x, rect.y, cardW, rect.height),
                "GymExp_Card_Averages".Translate(),
                colonists.Count > 0 ? $"{avgHeight:F0} cm  |  {avgWeight:F1} kg" : "-",
                new Color(0.45f, 0.80f, 0.98f));

            DrawCard(new Rect(rect.x + (cardW + gap) * 1f, rect.y, cardW, rect.height),
                "GymExp_Card_Archetypes".Translate(),
                "GymExp_Card_ArchetypesVal".Translate(leanCount, powerCount),
                new Color(0.38f, 0.90f, 0.72f));

            DrawCard(new Rect(rect.x + (cardW + gap) * 2f, rect.y, cardW, rect.height),
                "GymExp_Card_Facility".Translate(),
                "GymExp_Card_FacilityVal".Translate(compCount, isoCount, cardioRecCount),
                new Color(0.95f, 0.78f, 0.35f));

            DrawCard(new Rect(rect.x + (cardW + gap) * 3f, rect.y, cardW, rect.height),
                "GymExp_Card_Cycles".Translate(),
                "GymExp_Card_CyclesVal".Translate(enhancedCount, colonists.Count),
                enhancedCount > 0 ? new Color(0.96f, 0.38f, 0.42f) : new Color(0.58f, 0.88f, 0.58f));
        }

        private static void DrawCard(Rect rect, string title, string value, Color accent)
        {
            Widgets.DrawBoxSolid(rect, new Color(0.13f, 0.14f, 0.16f, 0.95f));
            Widgets.DrawBoxSolid(new Rect(rect.x, rect.y, 4f, rect.height), accent);
            Widgets.DrawBox(rect);

            Rect inner = new Rect(rect.x + 12f, rect.y + 6f, rect.width - 18f, rect.height - 12f);
            Text.Font = GameFont.Tiny;
            GUI.color = new Color(0.75f, 0.78f, 0.82f);
            Widgets.Label(new Rect(inner.x, inner.y, inner.width, 18f), title);

            Text.Font = GameFont.Small;
            GUI.color = accent;
            Widgets.Label(new Rect(inner.x, inner.y + 20f, inner.width, 26f), value);
            GUI.color = Color.white;
        }

        // === TAB 1: COLONISTS TABLE ===
        private void DrawColonistsTab(Rect rect, List<Pawn> colonists)
        {
            Rect hdr = new Rect(rect.x, rect.y, rect.width - 16f, 26f);
            Widgets.DrawBoxSolid(hdr, new Color(0.16f, 0.17f, 0.20f));

            float x = hdr.x + 6f;
            DrawSortHeader(new Rect(x, hdr.y, 118f, 26f), "GymExp_Col_Name".Translate(), SortColumn.Name); x += 122f;
            DrawSortHeader(new Rect(x, hdr.y, 58f, 26f), "GymExp_Height".Translate(), SortColumn.Height); x += 62f;
            DrawSortHeader(new Rect(x, hdr.y, 64f, 26f), "GymExp_Weight".Translate(), SortColumn.Weight); x += 68f;
            DrawSortHeader(new Rect(x, hdr.y, 44f, 26f), "GymExp_BMI".Translate(), SortColumn.BMI); x += 48f;
            DrawSortHeader(new Rect(x, hdr.y, 112f, 26f), "GymExp_Col_Muscle".Translate(), SortColumn.Muscle); x += 116f;
            DrawSortHeader(new Rect(x, hdr.y, 102f, 26f), "GymExp_Col_Fat".Translate(), SortColumn.Fat); x += 106f;
            DrawSortHeader(new Rect(x, hdr.y, 88f, 26f), "GymExp_Col_Water".Translate(), SortColumn.Water); x += 92f;
            Widgets.Label(new Rect(x, hdr.y + 3f, 118f, 22f), "GymExp_Col_Physique".Translate()); x += 122f;
            Widgets.Label(new Rect(x, hdr.y + 3f, 64f, 22f), "GymExp_Col_Status".Translate()); x += 68f;
            Widgets.Label(new Rect(x, hdr.y + 3f, 102f, 22f), "GymExp_Col_Goal".Translate()); x += 106f;
            Widgets.Label(new Rect(x, hdr.y + 3f, 48f, 22f), "GymExp_DailyShort".Translate());

            IEnumerable<Pawn> sorted = colonists;
            switch (sortColumn)
            {
                case SortColumn.Name: sorted = sortDescending ? colonists.OrderByDescending(p => p.LabelShort) : colonists.OrderBy(p => p.LabelShort); break;
                case SortColumn.Height: sorted = sortDescending ? colonists.OrderByDescending(p => p.GetComp<CompPhysique>().CurrentHeightCm) : colonists.OrderBy(p => p.GetComp<CompPhysique>().CurrentHeightCm); break;
                case SortColumn.Weight: sorted = sortDescending ? colonists.OrderByDescending(p => p.GetComp<CompPhysique>().TotalWeightKg) : colonists.OrderBy(p => p.GetComp<CompPhysique>().TotalWeightKg); break;
                case SortColumn.BMI: sorted = sortDescending ? colonists.OrderByDescending(p => p.GetComp<CompPhysique>().BMI) : colonists.OrderBy(p => p.GetComp<CompPhysique>().BMI); break;
                case SortColumn.Muscle: sorted = sortDescending ? colonists.OrderByDescending(p => p.GetComp<CompPhysique>().MuscleRatio) : colonists.OrderBy(p => p.GetComp<CompPhysique>().MuscleRatio); break;
                case SortColumn.Fat: sorted = sortDescending ? colonists.OrderByDescending(p => p.GetComp<CompPhysique>().BodyFatPercent) : colonists.OrderBy(p => p.GetComp<CompPhysique>().BodyFatPercent); break;
                case SortColumn.Water: sorted = sortDescending ? colonists.OrderByDescending(p => p.GetComp<CompPhysique>().BodyWaterPercent) : colonists.OrderBy(p => p.GetComp<CompPhysique>().BodyWaterPercent); break;
            }
            List<Pawn> list = sorted.ToList();

            Rect listOut = new Rect(rect.x, hdr.yMax + 4f, rect.width, rect.height - 32f);
            float rowH = 34f;
            Rect viewRect = new Rect(0f, 0f, listOut.width - 16f, Mathf.Max(listOut.height, list.Count * rowH));

            Widgets.BeginScrollView(listOut, ref scrollPos, viewRect);
            for (int i = 0; i < list.Count; i++)
            {
                Pawn p = list[i];
                CompPhysique phys = p.GetComp<CompPhysique>();
                phys.EnsureInitialized();

                Rect row = new Rect(0f, i * rowH, viewRect.width, rowH - 2f);
                if (i % 2 == 1) Widgets.DrawBoxSolid(row, new Color(1f, 1f, 1f, 0.035f));
                Widgets.DrawHighlightIfMouseover(row);

                float cx = 6f;

                Widgets.ThingIcon(new Rect(cx, row.y + 3f, 26f, 26f), p);
                if (Widgets.ButtonInvisible(new Rect(cx, row.y, 118f, row.height))) CameraJumper.TryJumpAndSelect(p);
                Widgets.Label(new Rect(cx + 30f, row.y + 6f, 88f, 22f), p.LabelShortCap);
                cx += 122f;

                Widgets.Label(new Rect(cx, row.y + 6f, 58f, 22f), $"{phys.CurrentHeightCm:F0} cm"); cx += 62f;
                Widgets.Label(new Rect(cx, row.y + 6f, 64f, 22f), $"{phys.TotalWeightKg:F1} kg"); cx += 68f;
                Widgets.Label(new Rect(cx, row.y + 6f, 44f, 22f), $"{phys.BMI:F1}"); cx += 48f;

                DrawMiniBar(new Rect(cx, row.y + 5f, 108f, 22f),
                    Mathf.Clamp01((phys.MuscleRatio - 0.55f) / 1.50f),
                    $"{phys.MuscleMassKg:F1}kg ({phys.MusclePercent:F0}%)",
                    phys.IsEnhanced ? new Color(0.86f, 0.24f, 0.34f) : new Color(0.75f, 0.32f, 0.28f));
                cx += 116f;

                DrawMiniBar(new Rect(cx, row.y + 5f, 98f, 22f),
                    Mathf.Clamp01(phys.BodyFatPercent / 45f),
                    $"{phys.FatMassKg:F1}kg ({phys.BodyFatPercent:F0}%)",
                    new Color(0.78f, 0.58f, 0.18f));
                cx += 106f;

                Rect waterRect = new Rect(cx, row.y + 5f, 84f, 22f);
                DrawMiniBar(waterRect,
                    Mathf.Clamp01((phys.BodyWaterPercent - 38f) / 34f),
                    $"{phys.BodyWaterPercent:F0}%",
                    new Color(0.22f, 0.66f, 0.88f));
                TooltipHandler.TipRegion(waterRect, "GymExp_BodyWater".Translate(phys.BodyWaterKg.ToString("F1"), phys.BodyWaterPercent.ToString("F1"), phys.HydrationStatusLabel));
                cx += 92f;

                GUI.color = phys.CategoryColor;
                Widgets.Label(new Rect(cx, row.y + 6f, 118f, 22f), phys.CategoryLabel);
                GUI.color = Color.white;
                cx += 122f;

                GUI.color = phys.IsEnhanced ? new Color(1f, 0.40f, 0.42f) : new Color(0.55f, 0.90f, 0.65f);
                Widgets.Label(new Rect(cx, row.y + 6f, 64f, 22f),
                    phys.IsEnhanced ? "GymExp_EnhancedShort".Translate() : "GymExp_NaturalShort".Translate());
                GUI.color = Color.white;
                cx += 68f;

                if (Widgets.ButtonText(new Rect(cx, row.y + 4f, 100f, 24f), phys.GoalLabel))
                {
                    Pawn captured = p;
                    var opts = new List<FloatMenuOption>
                    {
                        new FloatMenuOption("GymExp_Goal_Balanced".Translate(), () => captured.GetComp<CompPhysique>().Goal = TrainingGoal.Balanced),
                        new FloatMenuOption("GymExp_Goal_LeanCut".Translate(), () => captured.GetComp<CompPhysique>().Goal = TrainingGoal.LeanCut),
                        new FloatMenuOption("GymExp_Goal_MassBulk".Translate(), () => captured.GetComp<CompPhysique>().Goal = TrainingGoal.MassBulk)
                    };
                    Find.WindowStack.Add(new FloatMenu(opts));
                }
                cx += 106f;

                // Daily Workout automatic routine checkbox
                bool daily = phys.DailyWorkoutEnabled;
                Widgets.Checkbox(new Vector2(cx + 8f, row.y + 4f), ref daily);
                phys.DailyWorkoutEnabled = daily;
                TooltipHandler.TipRegion(new Rect(cx, row.y, 44f, row.height), "GymExp_DailyTooltip".Translate());
                cx += 48f;

                if (Widgets.ButtonText(new Rect(cx, row.y + 4f, 62f, 24f), "GymExp_Btn_View".Translate()))
                {
                    CameraJumper.TryJumpAndSelect(p);
                }

                TooltipHandler.TipRegion(new Rect(0f, row.y, 680f, row.height),
                    $"{p.LabelShortCap} ({phys.CategoryLabel})\n" +
                    $"{"GymExp_EffCarry".Translate()}: x{phys.CarryingCapacityFactor:F2}\n" +
                    $"{"GymExp_EffMelee".Translate()}: x{phys.MeleeDamageFactor:F2}\n" +
                    $"{"GymExp_EffMove".Translate()}: x{phys.MoveSpeedFactor:F2}\n" +
                    $"{"GymExp_EffDodge".Translate()}: {(phys.MeleeDodgeOffset >= 0 ? "+" : "")}{phys.MeleeDodgeOffset:F1}\n" +
                    $"{"GymExp_EffHunger".Translate()}: x{phys.HungerRateFactor:F2}");
            }
            Widgets.EndScrollView();
        }

        // === TAB 2: COLONY PR LEADERBOARD (Big 3 + ALL 15 Individual Machines!) ===
        private void DrawRecordsTab(Rect rect, List<Pawn> colonists)
        {
            if (colonists.Count == 0)
            {
                Widgets.Label(rect, "GymExp_NoColonists".Translate());
                return;
            }

            foreach (Pawn p in colonists) p.GetComp<CompPhysique>().EnsureInitialized();

            // Machine selector bar
            Rect filterBar = new Rect(rect.x, rect.y, rect.width, 28f);
            Widgets.Label(new Rect(filterBar.x, filterBar.y + 4f, 150f, 22f), "GymExp_PRFilterLabel".Translate());
            string curFilterLabel = selectedPRMachine == GymAnimKind.None
                ? "GymExp_PRFilter_All".Translate().ToString()
                : $"{CompPhysique.GetMachinePRLabel(selectedPRMachine)} ({CompPhysique.GetMachinePRUnit(selectedPRMachine)})";
            if (Widgets.ButtonText(new Rect(filterBar.x + 154f, filterBar.y, 240f, 26f), curFilterLabel))
            {
                var opts = new List<FloatMenuOption>
                {
                    new FloatMenuOption("GymExp_PRFilter_All".Translate(), () => { selectedPRMachine = GymAnimKind.None; scrollPos = Vector2.zero; })
                };
                foreach (GymAnimKind mk in CompPhysique.AllPRMachines)
                {
                    GymAnimKind captured = mk;
                    opts.Add(new FloatMenuOption(
                        $"{CompPhysique.GetMachinePRLabel(captured)} ({CompPhysique.GetMachinePRUnit(captured)})",
                        () => { selectedPRMachine = captured; scrollPos = Vector2.zero; }));
                }
                Find.WindowStack.Add(new FloatMenu(opts));
            }

            float cardsY = filterBar.yMax + 8f;
            float gap = 10f;
            float cw = (rect.width - gap * 3f) / 4f;

            Pawn topBench = colonists.OrderByDescending(p => p.GetComp<CompPhysique>().BestBenchKg).First();
            Pawn topSquat = colonists.OrderByDescending(p => p.GetComp<CompPhysique>().BestSquatKg).First();
            Pawn topDead = colonists.OrderByDescending(p => p.GetComp<CompPhysique>().BestDeadliftKg).First();

            if (selectedPRMachine == GymAnimKind.None)
            {
                Pawn leanest = colonists.OrderBy(p => p.GetComp<CompPhysique>().BodyFatPercent).First();
                DrawCard(new Rect(rect.x, cardsY, cw, 56f), "GymExp_Champ_Bench".Translate(),
                    $"{topBench.LabelShortCap} — {topBench.GetComp<CompPhysique>().BestBenchKg:F1} kg", new Color(0.95f, 0.52f, 0.28f));
                DrawCard(new Rect(rect.x + (cw + gap) * 1f, cardsY, cw, 56f), "GymExp_Champ_Squat".Translate(),
                    $"{topSquat.LabelShortCap} — {topSquat.GetComp<CompPhysique>().BestSquatKg:F1} kg", new Color(0.96f, 0.78f, 0.30f));
                DrawCard(new Rect(rect.x + (cw + gap) * 2f, cardsY, cw, 56f), "GymExp_Champ_Deadlift".Translate(),
                    $"{topDead.LabelShortCap} — {topDead.GetComp<CompPhysique>().BestDeadliftKg:F1} kg", new Color(0.96f, 0.34f, 0.38f));
                DrawCard(new Rect(rect.x + (cw + gap) * 3f, cardsY, cw, 56f), "GymExp_Champ_Leanest".Translate(),
                    $"{leanest.LabelShortCap} — {leanest.GetComp<CompPhysique>().BodyFatPercent:F1}% BF", new Color(0.32f, 0.90f, 0.80f));
            }
            else
            {
                Pawn topSelected = colonists.OrderByDescending(p => p.GetComp<CompPhysique>().GetMachinePR(selectedPRMachine)).First();
                float topVal = topSelected.GetComp<CompPhysique>().GetMachinePR(selectedPRMachine);
                int recordedBy = colonists.Count(p => p.GetComp<CompPhysique>().GetMachinePR(selectedPRMachine) > 0.01f);
                float avgVal = recordedBy > 0 ? colonists.Where(p => p.GetComp<CompPhysique>().GetMachinePR(selectedPRMachine) > 0.01f).Average(p => p.GetComp<CompPhysique>().GetMachinePR(selectedPRMachine)) : 0f;

                DrawCard(new Rect(rect.x, cardsY, cw * 2f + gap, 56f),
                    "GymExp_Champ_Machine".Translate(CompPhysique.GetMachinePRLabel(selectedPRMachine)),
                    topVal > 0.01f ? $"{topSelected.LabelShortCap} — {CompPhysique.FormatMachinePR(selectedPRMachine, topVal)}" : "No record set yet",
                    new Color(0.98f, 0.82f, 0.32f));
                DrawCard(new Rect(rect.x + (cw + gap) * 2f, cardsY, cw, 56f),
                    "GymExp_PR_ColonyAvg".Translate(),
                    avgVal > 0.01f ? CompPhysique.FormatMachinePR(selectedPRMachine, avgVal) : "—",
                    new Color(0.45f, 0.84f, 0.95f));
                DrawCard(new Rect(rect.x + (cw + gap) * 3f, cardsY, cw, 56f),
                    "GymExp_PR_Tested".Translate(),
                    $"{recordedBy} / {colonists.Count}",
                    new Color(0.55f, 0.90f, 0.65f));
            }

            Rect hdr = new Rect(rect.x, cardsY + 64f, rect.width - 16f, 26f);
            Widgets.DrawBoxSolid(hdr, new Color(0.16f, 0.17f, 0.20f));
            float hx = hdr.x + 8f;
            Widgets.Label(new Rect(hx, hdr.y + 3f, 44f, 22f), "#"); hx += 46f;
            Widgets.Label(new Rect(hx, hdr.y + 3f, 150f, 22f), "GymExp_Col_Name".Translate()); hx += 154f;
            Widgets.Label(new Rect(hx, hdr.y + 3f, 115f, 22f), "GymExp_Col_Physique".Translate()); hx += 120f;

            if (selectedPRMachine == GymAnimKind.None)
            {
                Widgets.Label(new Rect(hx, hdr.y + 3f, 92f, 22f), "GymExp_PR_Bench".Translate()); hx += 96f;
                Widgets.Label(new Rect(hx, hdr.y + 3f, 92f, 22f), "GymExp_PR_Squat".Translate()); hx += 96f;
                Widgets.Label(new Rect(hx, hdr.y + 3f, 98f, 22f), "GymExp_PR_Deadlift".Translate()); hx += 102f;
                Widgets.Label(new Rect(hx, hdr.y + 3f, 102f, 22f), "GymExp_PR_Total".Translate()); hx += 106f;
            }
            else
            {
                Widgets.Label(new Rect(hx, hdr.y + 3f, 200f, 22f), CompPhysique.GetMachinePRLabel(selectedPRMachine)); hx += 206f;
                Widgets.Label(new Rect(hx, hdr.y + 3f, 190f, 22f), "GymExp_PR_Estimated".Translate()); hx += 194f;
            }
            Widgets.Label(new Rect(hx, hdr.y + 3f, 82f, 22f), "GymExp_Col_Workouts".Translate()); hx += 86f;
            Widgets.Label(new Rect(hx, hdr.y + 3f, 76f, 22f), "GymExp_Col_Status".Translate()); hx += 80f;
            Widgets.Label(new Rect(hx, hdr.y + 3f, 95f, 22f), "GymExp_PR_AllCol".Translate());

            List<Pawn> ranked = selectedPRMachine == GymAnimKind.None
                ? colonists.OrderByDescending(p => p.GetComp<CompPhysique>().PowerliftingTotalKg).ToList()
                : colonists.OrderByDescending(p => p.GetComp<CompPhysique>().GetMachinePR(selectedPRMachine)).ToList();

            Rect outRect = new Rect(rect.x, hdr.yMax + 4f, rect.width, rect.height - (hdr.yMax - rect.y) - 6f);
            float rowH = 34f;
            Rect view = new Rect(0f, 0f, outRect.width - 16f, Mathf.Max(outRect.height, ranked.Count * rowH));

            Widgets.BeginScrollView(outRect, ref scrollPos, view);
            for (int i = 0; i < ranked.Count; i++)
            {
                Pawn p = ranked[i];
                CompPhysique ph = p.GetComp<CompPhysique>();
                Rect row = new Rect(0f, i * rowH, view.width, rowH - 2f);
                if (i % 2 == 1) Widgets.DrawBoxSolid(row, new Color(1f, 1f, 1f, 0.035f));
                Widgets.DrawHighlightIfMouseover(row);

                float cx = 8f;
                GUI.color = i == 0 ? new Color(1f, 0.84f, 0.25f) : (i == 1 ? new Color(0.80f, 0.84f, 0.88f) : (i == 2 ? new Color(0.86f, 0.56f, 0.34f) : Color.gray));
                Widgets.Label(new Rect(cx, row.y + 6f, 44f, 22f), $"#{i + 1}");
                GUI.color = Color.white;
                cx += 46f;

                Widgets.ThingIcon(new Rect(cx, row.y + 3f, 26f, 26f), p);
                Widgets.Label(new Rect(cx + 30f, row.y + 6f, 120f, 22f), p.LabelShortCap);
                cx += 154f;

                GUI.color = ph.CategoryColor;
                Widgets.Label(new Rect(cx, row.y + 6f, 115f, 22f), ph.CategoryLabel);
                GUI.color = Color.white;
                cx += 120f;

                if (selectedPRMachine == GymAnimKind.None)
                {
                    Widgets.Label(new Rect(cx, row.y + 6f, 92f, 22f), $"{ph.BestBenchKg:F1} kg"); cx += 96f;
                    Widgets.Label(new Rect(cx, row.y + 6f, 92f, 22f), $"{ph.BestSquatKg:F1} kg"); cx += 96f;
                    Widgets.Label(new Rect(cx, row.y + 6f, 98f, 22f), $"{ph.BestDeadliftKg:F1} kg"); cx += 102f;
                    GUI.color = new Color(0.98f, 0.86f, 0.42f);
                    Widgets.Label(new Rect(cx, row.y + 6f, 102f, 22f), $"{ph.PowerliftingTotalKg:F1} kg");
                    GUI.color = Color.white;
                    cx += 106f;
                }
                else
                {
                    float prVal = ph.GetMachinePR(selectedPRMachine);
                    float estVal = ph.EstimateMachinePerformance(selectedPRMachine);
                    GUI.color = prVal > 0.01f ? new Color(0.98f, 0.86f, 0.42f) : Color.gray;
                    Widgets.Label(new Rect(cx, row.y + 6f, 200f, 22f), CompPhysique.FormatMachinePR(selectedPRMachine, prVal));
                    GUI.color = new Color(0.72f, 0.78f, 0.84f);
                    cx += 206f;
                    Widgets.Label(new Rect(cx, row.y + 6f, 190f, 22f), CompPhysique.FormatMachinePR(selectedPRMachine, estVal));
                    GUI.color = Color.white;
                    cx += 194f;
                }

                Widgets.Label(new Rect(cx, row.y + 6f, 82f, 22f), ph.TotalWorkoutsCompleted.ToString()); cx += 86f;

                GUI.color = ph.IsEnhanced ? new Color(1f, 0.40f, 0.42f) : new Color(0.55f, 0.90f, 0.65f);
                Widgets.Label(new Rect(cx, row.y + 6f, 76f, 22f), ph.IsEnhanced ? "GymExp_EnhancedShort".Translate() : "GymExp_NaturalShort".Translate());
                GUI.color = Color.white;
                cx += 80f;

                if (Widgets.ButtonText(new Rect(cx, row.y + 4f, 88f, 24f), $"{ph.RecordedPRCount}/{CompPhysique.AllPRMachines.Length} PRs"))
                {
                    Find.WindowStack.Add(new Dialog_PawnMachinePRs(p, ph));
                }
            }
            Widgets.EndScrollView();
        }

        private void DrawSortHeader(Rect rect, string label, SortColumn col)
        {
            string arrow = sortColumn == col ? (sortDescending ? " ▼" : " ▲") : "";
            if (Widgets.ButtonText(rect, label + arrow, drawBackground: false, doMouseoverSound: true, active: true))
            {
                if (sortColumn == col) sortDescending = !sortDescending;
                else { sortColumn = col; sortDescending = true; }
            }
        }

        private static void DrawMiniBar(Rect rect, float pct, string text, Color fill)
        {
            Widgets.DrawBoxSolid(rect, new Color(0.14f, 0.14f, 0.16f));
            Widgets.DrawBoxSolid(new Rect(rect.x + 1f, rect.y + 1f, (rect.width - 2f) * Mathf.Clamp01(pct), rect.height - 2f), fill);
            Widgets.DrawBox(rect);
            Text.Anchor = TextAnchor.MiddleCenter;
            Text.Font = GameFont.Tiny;
            Widgets.Label(rect, text);
            Text.Font = GameFont.Small;
            Text.Anchor = TextAnchor.UpperLeft;
        }

        // === TAB 3: EQUIPMENT & LEAN VS POWERHOUSE GUIDE ===
        private void DrawEquipmentTab(Rect rect, List<Building> buildings)
        {
            float leftW = rect.width * 0.65f;
            Rect leftRect = new Rect(rect.x, rect.y, leftW - 10f, rect.height);
            Rect rightRect = new Rect(rect.x + leftW, rect.y, rect.width - leftW, rect.height);

            Widgets.Label(new Rect(leftRect.x, leftRect.y, leftRect.width, 24f),
                "GymExp_FacilityHeader".Translate(buildings.Count));

            Rect listOut = new Rect(leftRect.x, leftRect.y + 28f, leftRect.width, leftRect.height - 28f);
            if (buildings.Count == 0)
            {
                GUI.color = Color.gray;
                Widgets.Label(listOut, "GymExp_NoEquipmentBuilt".Translate());
                GUI.color = Color.white;
            }
            else
            {
                float rowH = 44f;
                Rect view = new Rect(0f, 0f, listOut.width - 16f, Mathf.Max(listOut.height, buildings.Count * rowH));
                Widgets.BeginScrollView(listOut, ref scrollPos, view);

                var ordered = buildings
                    .OrderBy(b => b.TryGetComp<CompGymEquipment>().Props.workoutType)
                    .ThenBy(b => b.LabelCap)
                    .ToList();

                for (int i = 0; i < ordered.Count; i++)
                {
                    Building b = ordered[i];
                    CompGymEquipment eq = b.TryGetComp<CompGymEquipment>();
                    CompProperties_GymEquipment props = eq.Props;

                    Rect row = new Rect(0f, i * rowH, view.width, rowH - 4f);
                    Widgets.DrawBoxSolid(row, i % 2 == 0 ? new Color(0.15f, 0.16f, 0.19f) : new Color(0.18f, 0.19f, 0.22f));
                    Widgets.DrawHighlightIfMouseover(row);

                    Widgets.ThingIcon(new Rect(row.x + 6f, row.y + 4f, 32f, 32f), b);
                    Widgets.Label(new Rect(row.x + 44f, row.y + 3f, 200f, 20f), b.LabelCap);

                    Text.Font = GameFont.Tiny;
                    Color tagCol = props.workoutType == GymWorkoutType.Compound ? new Color(0.98f, 0.52f, 0.25f)
                        : (props.workoutType == GymWorkoutType.Isolation ? new Color(0.36f, 0.88f, 0.82f)
                        : (props.workoutType == GymWorkoutType.Recovery ? new Color(0.55f, 0.78f, 0.98f) : new Color(0.45f, 0.85f, 0.45f)));
                    GUI.color = tagCol;
                    string catKey = "GymExp_EqType_" + props.workoutType;
                    Widgets.Label(new Rect(row.x + 44f, row.y + 21f, 210f, 18f), $"{catKey.Translate()} • {props.targetMuscles}");
                    GUI.color = Color.white;

                    string statsTxt = props.workoutType == GymWorkoutType.Scale ? "GymExp_ScaleShortInfo".Translate().ToString()
                        : (props.workoutType == GymWorkoutType.Recovery ? "GymExp_RecoveryShortInfo".Translate().ToString()
                        : "GymExp_EqStats".Translate(props.muscleGainPerDay.ToString("F1"), props.fatBurnPerDay.ToString("F1")).ToString());
                    Widgets.Label(new Rect(row.x + 258f, row.y + 10f, 210f, 22f), statsTxt);
                    Text.Font = GameFont.Small;

                    bool usable = eq.IsUsableNow(out string failReason);
                    GUI.color = usable ? new Color(0.55f, 0.90f, 0.58f) : new Color(0.95f, 0.40f, 0.40f);
                    Widgets.Label(new Rect(row.x + 474f, row.y + 9f, 82f, 22f), usable ? "GymExp_Ready".Translate().ToString() : (failReason ?? "-"));
                    GUI.color = Color.white;

                    if (Widgets.ButtonText(new Rect(row.xMax - 68f, row.y + 7f, 62f, 26f), "GymExp_Btn_View".Translate()))
                    {
                        CameraJumper.TryJumpAndSelect(b);
                    }
                }
                Widgets.EndScrollView();
            }

            Widgets.DrawBoxSolid(rightRect, new Color(0.13f, 0.14f, 0.17f));
            Widgets.DrawBox(rightRect);
            Rect guideInner = rightRect.ContractedBy(12f);
            float gy = guideInner.y;

            Text.Font = GameFont.Small;
            GUI.color = new Color(0.98f, 0.84f, 0.42f);
            Widgets.Label(new Rect(guideInner.x, gy, guideInner.width, 24f), "GymExp_GuideTitle".Translate());
            gy += 26f;

            Widgets.DrawLineHorizontal(guideInner.x, gy, guideInner.width);
            gy += 8f;

            GUI.color = new Color(0.32f, 0.90f, 0.80f);
            Widgets.Label(new Rect(guideInner.x, gy, guideInner.width, 22f), "GymExp_GuideLeanTitle".Translate());
            gy += 22f;
            GUI.color = Color.white;
            Text.Font = GameFont.Tiny;
            Widgets.Label(new Rect(guideInner.x, gy, guideInner.width, 132f), "GymExp_GuideLeanBody".Translate());
            gy += 138f;

            Text.Font = GameFont.Small;
            GUI.color = new Color(0.98f, 0.50f, 0.25f);
            Widgets.Label(new Rect(guideInner.x, gy, guideInner.width, 22f), "GymExp_GuidePowerTitle".Translate());
            gy += 22f;
            GUI.color = Color.white;
            Text.Font = GameFont.Tiny;
            Widgets.Label(new Rect(guideInner.x, gy, guideInner.width, 148f), "GymExp_GuidePowerBody".Translate());
            Text.Font = GameFont.Small;
        }

        // === TAB 4: STEROID CYCLES & COMPENDIUM ===
        private void DrawSteroidsTab(Rect rect, List<Pawn> colonists)
        {
            float leftW = rect.width * 0.44f;
            Rect leftRect = new Rect(rect.x, rect.y, leftW - 10f, rect.height);
            Rect rightRect = new Rect(rect.x + leftW, rect.y, rect.width - leftW, rect.height);

            GUI.color = new Color(0.98f, 0.46f, 0.46f);
            Widgets.Label(new Rect(leftRect.x, leftRect.y, leftRect.width, 24f), "GymExp_ActiveCyclesHeader".Translate());
            GUI.color = Color.white;

            List<Pawn> enhancedOrStrained = colonists.Where(p =>
            {
                CompPhysique ph = p.GetComp<CompPhysique>();
                return ph.IsEnhanced || ph.GetSteroidStrainSeverity() > 0.01f;
            }).ToList();

            Rect leftBody = new Rect(leftRect.x, leftRect.y + 28f, leftRect.width, leftRect.height - 28f);
            Widgets.DrawBoxSolid(leftBody, new Color(0.13f, 0.14f, 0.16f));
            Widgets.DrawBox(leftBody);

            Rect innerL = leftBody.ContractedBy(8f);
            if (enhancedOrStrained.Count == 0)
            {
                GUI.color = new Color(0.62f, 0.88f, 0.65f);
                Widgets.Label(innerL, "GymExp_AllNattyMsg".Translate());
                GUI.color = Color.white;
            }
            else
            {
                float cy = innerL.y;
                foreach (Pawn p in enhancedOrStrained)
                {
                    CompPhysique ph = p.GetComp<CompPhysique>();
                    List<Hediff> active = ph.GetActiveSteroids();
                    float strain = ph.GetSteroidStrainSeverity();

                    Rect card = new Rect(innerL.x, cy, innerL.width, 64f);
                    Widgets.DrawBoxSolid(card, new Color(0.18f, 0.16f, 0.18f));
                    Widgets.DrawBox(card);

                    Widgets.Label(new Rect(card.x + 8f, card.y + 4f, 180f, 22f), $"{p.LabelShortCap} ({ph.CategoryLabel})");
                    if (Widgets.ButtonText(new Rect(card.xMax - 68f, card.y + 4f, 62f, 22f), "GymExp_Btn_View".Translate()))
                    {
                        CameraJumper.TryJumpAndSelect(p);
                    }

                    Text.Font = GameFont.Tiny;
                    string activeNames = active.Count > 0 ? string.Join(", ", active.Select(h => h.LabelCap)) : "GymExp_OffCycleRecovery".Translate().ToString();
                    GUI.color = new Color(0.98f, 0.72f, 0.45f);
                    Widgets.Label(new Rect(card.x + 8f, card.y + 24f, card.width - 16f, 18f), activeNames);
                    GUI.color = Color.white;

                    DrawMiniBar(new Rect(card.x + 8f, card.y + 43f, card.width - 16f, 16f),
                        strain,
                        "GymExp_StrainBar".Translate((strain * 100f).ToString("F0")),
                        strain > 0.65f ? new Color(0.90f, 0.20f, 0.20f) : new Color(0.85f, 0.58f, 0.20f));
                    Text.Font = GameFont.Small;

                    cy += 70f;
                    if (cy + 64f > innerL.yMax) break;
                }
            }

            GUI.color = new Color(0.98f, 0.84f, 0.42f);
            Widgets.Label(new Rect(rightRect.x, rightRect.y, rightRect.width, 24f), "GymExp_CompendiumHeader".Translate());
            GUI.color = Color.white;

            string[] itemDefNames =
            {
                "GymExp_TestosteroneEnanthate",
                "GymExp_Dianabol",
                "GymExp_Trenbolone",
                "GymExp_Anavar",
                "GymExp_DecaDurabolin",
                "GymExp_Winstrol",
                "GymExp_PCTComplex",
                "GymExp_ProteinShake",
                "GymExp_MassGainer",
                "GymExp_PreWorkout",
                "GymExp_ChickenRiceMeal"
            };

            List<ThingDef> defs = itemDefNames
                .Select(dn => DefDatabase<ThingDef>.GetNamedSilentFail(dn))
                .Where(d => d != null)
                .ToList();

            Rect rightList = new Rect(rightRect.x, rightRect.y + 28f, rightRect.width, rightRect.height - 28f);
            float itemH = 66f;
            Rect viewR = new Rect(0f, 0f, rightList.width - 16f, Mathf.Max(rightList.height, defs.Count * itemH));

            Widgets.BeginScrollView(rightList, ref scrollPos, viewR);
            for (int i = 0; i < defs.Count; i++)
            {
                ThingDef d = defs[i];
                Rect row = new Rect(0f, i * itemH, viewR.width, itemH - 4f);
                Widgets.DrawBoxSolid(row, i % 2 == 0 ? new Color(0.14f, 0.15f, 0.18f) : new Color(0.17f, 0.18f, 0.21f));
                Widgets.DrawBox(row);

                Widgets.ThingIcon(new Rect(row.x + 8f, row.y + 12f, 38f, 38f), d);
                GUI.color = new Color(0.98f, 0.86f, 0.48f);
                Widgets.Label(new Rect(row.x + 54f, row.y + 4f, row.width - 62f, 21f), d.LabelCap);
                GUI.color = Color.white;

                Text.Font = GameFont.Tiny;
                Widgets.Label(new Rect(row.x + 54f, row.y + 24f, row.width - 62f, 36f), d.description.Truncate(185f));
                Text.Font = GameFont.Small;

                TooltipHandler.TipRegion(row, $"{d.LabelCap}\n\n{d.description}");
            }
            Widgets.EndScrollView();
        }
    }
}
