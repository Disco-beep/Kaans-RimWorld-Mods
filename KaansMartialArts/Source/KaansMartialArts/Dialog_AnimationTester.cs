using System.Collections.Generic;
using System.Linq;
using RimWorld;
using UnityEngine;
using Verse;
using Verse.AI;

namespace KaansMartialArts
{
    /// <summary>
    /// Interactive Dev Mode floating inspector allowing 1-click testing of EVERY animation:
    /// - Animated punching fists (Light Punch, Heavy Strike, Left/Right Flurry, Brass/Cestus Glint)
    /// - All 8 Dojo Stations & Live 2-Pawn Sparring Rings (teleport/assign immediately!)
    /// - All 6 Martial Arts Styles (including secret Ancient Pankration!) & all 66 Active Techniques!
    /// - Instant weapon swapping (Unarmed, Brass Knuckles, Ancient Bronze Cestus, Bo Staff, Iron Tonfa, Combat Tanto)
    /// - Live Hostile Sparring Dummy Raider (Marine Armor) spawning right next to the fighter!
    /// </summary>
    public class Dialog_AnimationTester : Window
    {
        private Vector2 techScroll;
        private Pawn cachedTargetDummy;

        public override Vector2 InitialSize => new Vector2(545f, 705f);

        public Dialog_AnimationTester()
        {
            doCloseX = true;
            draggable = true;
            preventCameraMotion = false;
            absorbInputAroundWindow = false;
            focusWhenOpened = false;
            forcePause = false;
        }

        private Pawn GetSelectedFighter()
        {
            Pawn sel = Find.Selector.SingleSelectedThing as Pawn;
            if (sel != null && sel.RaceProps.Humanlike && sel.GetComp<CompMartialArts>() != null)
                return sel;
            Map map = Find.CurrentMap;
            return map?.mapPawns?.FreeColonistsSpawned?.FirstOrDefault(p => p.GetComp<CompMartialArts>() != null);
        }

        public override void DoWindowContents(Rect inRect)
        {
            Map map = Find.CurrentMap;
            Pawn fighter = GetSelectedFighter();
            CompMartialArts ma = fighter?.GetComp<CompMartialArts>();

            float y = inRect.y;

            Text.Font = GameFont.Medium;
            GUI.color = new Color(1.00f, 0.80f, 0.28f);
            Widgets.Label(new Rect(inRect.x, y, inRect.width, 28f), "Kaan's Martial Arts — Animation & Combat Tester");
            GUI.color = Color.white;
            Text.Font = GameFont.Small;
            y += 30f;

            if (fighter == null || ma == null || map == null)
            {
                Widgets.Label(new Rect(inRect.x, y, inRect.width, 40f), "Select any humanlike colonist on the map (or spawn Showcase Dojo first).");
                return;
            }

            // Fighter Info Bar + Quick Full Arena Spawn
            Rect topBar = new Rect(inRect.x, y, inRect.width, 30f);
            Widgets.DrawBoxSolid(topBar, new Color(0.14f, 0.15f, 0.18f));
            Widgets.DrawBox(topBar);
            Widgets.Label(new Rect(topBar.x + 8f, topBar.y + 5f, 290f, 22f),
                $"Fighter: {fighter.LabelShortCap}  |  {MartialTechniqueCatalog.GetStyleLabel(ma.ActiveStyle)} (Lv.{ma.ActiveMastery:F0})");
            if (Widgets.ButtonText(new Rect(topBar.xMax - 108f, topBar.y + 3f, 102f, 24f), "Max All + Unlock"))
            {
                UnlockAllResearchAndMastery(ma);
            }
            if (Widgets.ButtonText(new Rect(topBar.xMax - 222f, topBar.y + 3f, 110f, 24f), "Spawn Test Arena"))
            {
                DojoDebugActions.SpawnShowcaseDojo();
            }
            y += 36f;

            // SECTION 1: Instant Hand & Punch Animation Triggers
            DrawSectionHeader(ref y, inRect, "1. Hand, Blindfold & Punch Triggers (Live on Selected Pawn)");
            float bw5Top = (inRect.width - 16f) / 5f;
            if (Widgets.ButtonText(new Rect(inRect.x, y, bw5Top, 26f), "Light Punch"))
                TriggerDirectionalPunch(fighter, ma, false);
            if (Widgets.ButtonText(new Rect(inRect.x + (bw5Top + 4f), y, bw5Top, 26f), "Heavy Strike"))
                TriggerDirectionalPunch(fighter, ma, true);
            bool hasBlind = ma.IsWearingBlindfold();
            GUI.color = hasBlind ? new Color(0.76f, 0.78f, 1.00f) : Color.white;
            if (Widgets.ButtonText(new Rect(inRect.x + (bw5Top + 4f) * 2f, y, bw5Top, 26f), hasBlind ? "Blindfold: ON" : "Wear Blindfold"))
                ToggleTestBlindfold(fighter);
            GUI.color = Color.white;
            if (Widgets.ButtonText(new Rect(inRect.x + (bw5Top + 4f) * 3f, y, bw5Top, 26f), "Spawn Target"))
                SpawnCombatDummyNextTo(fighter);
            if (Widgets.ButtonText(new Rect(inRect.x + (bw5Top + 4f) * 4f, y, bw5Top, 26f), "Heal Target"))
                HealTargetDummy(fighter);
            y += 32f;

            // SECTION 2: Instant Weapon Equip (test RimWorld weapon textures + Blunt/Sharp synergy!)
            DrawSectionHeader(ref y, inRect, "2. Equip Weapon (Inspect Sprite + Blunt/Sharp Synergy)");
            float bw4 = (inRect.width - 12f) / 4f;
            DrawWeaponBtn(new Rect(inRect.x, y, bw4, 24f), fighter, "Unarmed", null);
            DrawWeaponBtn(new Rect(inRect.x + (bw4 + 4f), y, bw4, 24f), fighter, "Brass Knuckles", "MA_BrassKnuckles");
            DrawWeaponBtn(new Rect(inRect.x + (bw4 + 4f) * 2f, y, bw4, 24f), fighter, "Spiked Rings", "MA_SpikedGrapplerRings");
            DrawWeaponBtn(new Rect(inRect.x + (bw4 + 4f) * 3f, y, bw4, 24f), fighter, "La Canne", "MA_LaCanne");
            y += 28f;
            DrawWeaponBtn(new Rect(inRect.x, y, bw4, 24f), fighter, "Bo Staff", "MA_BoStaff");
            DrawWeaponBtn(new Rect(inRect.x + (bw4 + 4f), y, bw4, 24f), fighter, "Iron Tonfa", "MA_IronTonfa");
            DrawWeaponBtn(new Rect(inRect.x + (bw4 + 4f) * 2f, y, bw4, 24f), fighter, "Spartan Dory", "MA_SpartanDory");
            DrawWeaponBtn(new Rect(inRect.x + (bw4 + 4f) * 3f, y, bw4, 24f), fighter, "Combat Tanto", "MA_CombatTanto");
            y += 30f;

            // SECTION 3: Test Any of the 8 Dojo Station / Sparring Animations Instantly!
            float bw3 = (inRect.width - 8f) / 3f;
            DrawSectionHeader(ref y, inRect, "3. Station & Live Sparring Animations (Teleport & Start Job)");
            string[] soloDefs   = { "MA_SpeedBag", "MA_WoodenDummy", "MA_MakiwaraPost", "MA_GrapplingDummy", "MA_HeavyTire" };
            string[] soloLabels = { "Speed Bag", "Wooden Dummy", "Makiwara", "Grapple Dummy", "Heavy Tire" };
            float bw5 = (inRect.width - 16f) / 5f;
            for (int i = 0; i < soloDefs.Length; i++)
            {
                if (Widgets.ButtonText(new Rect(inRect.x + i * (bw5 + 4f), y, bw5, 24f), soloLabels[i]))
                    StartSoloStationTest(fighter, soloDefs[i]);
            }
            y += 28f;
            string[] sparDefs   = { "MA_TatamiMat", "MA_BoxingRing", "MA_OctagonCage" };
            string[] sparLabels = { "Spar: Tatami Mat", "Spar: Boxing Ring", "Spar: Octagon Cage" };
            for (int i = 0; i < sparDefs.Length; i++)
            {
                if (Widgets.ButtonText(new Rect(inRect.x + i * (bw3 + 4f), y, bw3, 24f), sparLabels[i]))
                    StartSparringArenaTest(fighter, sparDefs[i]);
            }
            y += 30f;

            // SECTION 4: Switch Active Style (All 10 incl. Savate, Power Wrestling, Pankration, Blindfolded Mushin & Bartitsu)
            DrawSectionHeader(ref y, inRect, "4. Active Fighting Style (All 10 Disciplines)");
            float bw5Style = (inRect.width - 16f) / 5f;
            for (int i = 0; i < MartialTechniqueCatalog.AllStyles.Length; i++)
            {
                MartialStyle st = MartialTechniqueCatalog.AllStyles[i];
                int row = i / 5;
                int col = i % 5;
                Rect r = new Rect(inRect.x + col * (bw5Style + 4f), y + row * 27f, bw5Style, 24f);
                bool active = ma.ActiveStyle == st;
                GUI.color = active ? MartialTechniqueCatalog.GetStyleColor(st) : Color.white;
                if (Widgets.ButtonText(r, MartialTechniqueCatalog.GetStyleLabel(st)))
                {
                    UnlockAllResearchAndMastery(ma);
                    ma.ActiveStyle = st;
                }
                GUI.color = Color.white;
            }
            y += 58f;

            // SECTION 5: Fire ANY of the Active Style's 11 Techniques Immediately (0 Cooldown!)
            DrawSectionHeader(ref y, inRect, $"5. Fire {MartialTechniqueCatalog.GetStyleLabel(ma.ActiveStyle)} Techniques Instantly (Spawns Target if Needed)");
            var techs = MartialTechniqueCatalog.GetForStyle(ma.ActiveStyle, includeBluntBonus: true);
            Rect listOut = new Rect(inRect.x, y, inRect.width, inRect.yMax - y);
            float rowH = 30f;
            Rect view = new Rect(0f, 0f, listOut.width - 16f, Mathf.Max(listOut.height, techs.Count * rowH));
            Widgets.BeginScrollView(listOut, ref techScroll, view);
            Text.Font = GameFont.Tiny;
            for (int i = 0; i < techs.Count; i++)
            {
                var tech = techs[i];
                Rect r = new Rect(0f, i * rowH, view.width, rowH - 3f);
                Widgets.DrawBoxSolid(r, new Color(0.15f, 0.16f, 0.19f));
                Widgets.DrawBox(r);

                GUI.color = tech.RequiresBlunt ? new Color(0.45f, 0.88f, 1f) : new Color(1.00f, 0.86f, 0.42f);
                string tag = tech.RequiresBlunt ? "[BLUNT]" : $"[Lv.{tech.RequiredLevel}]";
                Widgets.Label(new Rect(r.x + 6f, r.y + 5f, r.width - 90f, 20f), $"{tag} {tech.Label}  ({tech.Effect})");
                GUI.color = Color.white;

                if (Widgets.ButtonText(new Rect(r.xMax - 80f, r.y + 3f, 74f, 21f), "TEST!"))
                {
                    ExecuteTechniquePreview(fighter, ma, tech);
                }
            }
            Text.Font = GameFont.Small;
            Widgets.EndScrollView();
        }

        private static void DrawSectionHeader(ref float y, Rect inRect, string title)
        {
            Text.Font = GameFont.Tiny;
            GUI.color = new Color(0.75f, 0.84f, 0.96f);
            Widgets.Label(new Rect(inRect.x, y, inRect.width, 16f), title);
            GUI.color = Color.white;
            Text.Font = GameFont.Small;
            y += 17f;
        }

        private static void UnlockAllResearchAndMastery(CompMartialArts ma)
        {
            foreach (string rDef in new[] { "MA_Res_TraditionalDojo", "MA_Res_CombatSports", "MA_Res_ModernMMA", "MA_Res_AncientPankration", "MA_Res_BlindMushin", "MA_Res_VictorianBartitsu" })
            {
                ResearchProjectDef proj = DefDatabase<ResearchProjectDef>.GetNamedSilentFail(rDef);
                if (proj != null && !proj.IsFinished) Find.ResearchManager.FinishProject(proj, doCompletionDialog: false);
            }
            foreach (var s in MartialTechniqueCatalog.AllStyles)
                ma.SetMasteryDirect(s, 100f);
        }

        private static void ToggleTestBlindfold(Pawn fighter)
        {
            if (fighter?.apparel == null) return;
            Apparel existing = fighter.apparel.WornApparel.FirstOrDefault(a => a.def.defName == "MA_CombatBlindfold" || a.def.defName == "Apparel_Blindfold");
            if (existing != null)
            {
                fighter.apparel.Remove(existing);
                existing.Destroy();
                return;
            }
            ThingDef td = MartialArtsDefOf.MA_CombatBlindfold ?? DefDatabase<ThingDef>.GetNamedSilentFail("MA_CombatBlindfold");
            if (td == null) return;
            ThingDef stuff = DefDatabase<ThingDef>.GetNamedSilentFail("DevilstrandCloth") ?? ThingDefOf.Cloth;
            Apparel blind = ThingMaker.MakeThing(td, stuff) as Apparel;
            if (blind != null) fighter.apparel.Wear(blind, dropReplacedApparel: false);
        }

        private void TriggerDirectionalPunch(Pawn fighter, CompMartialArts ma, bool heavy)
        {
            Pawn dummy = FindNearbyTarget(fighter);
            Vector3 dir = dummy != null
                ? (dummy.DrawPos - fighter.DrawPos)
                : fighter.Rotation.FacingCell.ToVector3();
            ma.TriggerPunchVisual(dir, heavy);
            if (fighter.Map != null)
                MoteMaker.ThrowText(fighter.DrawPos, fighter.Map, heavy ? "HEAVY STRIKE!" : "JAB!", Color.yellow, 1.4f);
        }

        private void DrawWeaponBtn(Rect r, Pawn fighter, string label, string defName)
        {
            string cur = fighter.equipment?.Primary?.def?.defName;
            bool equipped = (defName == null && cur == null) || (defName != null && cur == defName);
            GUI.color = equipped ? new Color(0.45f, 0.94f, 0.58f) : Color.white;
            if (Widgets.ButtonText(r, label))
            {
                EquipTestWeapon(fighter, defName);
            }
            GUI.color = Color.white;
        }

        private static void EquipTestWeapon(Pawn fighter, string defName)
        {
            if (fighter.equipment == null) return;
            if (fighter.equipment.Primary != null)
            {
                ThingWithComps old = fighter.equipment.Primary;
                fighter.equipment.Remove(old);
                old.Destroy();
            }
            if (string.IsNullOrEmpty(defName)) return;
            ThingDef td = DefDatabase<ThingDef>.GetNamedSilentFail(defName);
            if (td == null) return;
            ThingDef stuff = td.MadeFromStuff ? GenStuff.DefaultStuffFor(td) : null;
            ThingWithComps w = ThingMaker.MakeThing(td, stuff) as ThingWithComps;
            if (w != null) fighter.equipment.AddEquipment(w);
        }

        private void StartSoloStationTest(Pawn fighter, string buildingDefName)
        {
            Map map = fighter.Map;
            if (map == null) return;
            Building b = map.listerBuildings.allBuildingsColonist.FirstOrDefault(x => x.def.defName == buildingDefName);
            if (b == null)
            {
                ThingDef td = DefDatabase<ThingDef>.GetNamedSilentFail(buildingDefName);
                if (td == null) return;
                IntVec3 cell = CellFinder.StandableCellNear(fighter.Position, map, 4f);
                if (!cell.IsValid) cell = fighter.Position;
                ThingDef st = td.MadeFromStuff ? GenStuff.DefaultStuffFor(td) : null;
                Thing t = ThingMaker.MakeThing(td, st);
                t.SetFactionDirect(Faction.OfPlayer);
                b = GenSpawn.Spawn(t, cell, map, Rot4.North) as Building;
            }
            if (b == null) return;
            fighter.Position = b.InteractionCell.InBounds(map) ? b.InteractionCell : b.Position;
            fighter.Notify_Teleported(endCurrentJob: true, resetTweenedPos: true);
            Job j = JobMaker.MakeJob(MartialArtsDefOf.MA_DojoTrain, b);
            j.playerForced = true;
            fighter.jobs.TryTakeOrderedJob(j, JobTag.Misc);
            CameraJumper.TryJump(b);
        }

        private void StartSparringArenaTest(Pawn fighter, string arenaDefName)
        {
            Map map = fighter.Map;
            if (map == null) return;
            Building arena = map.listerBuildings.allBuildingsColonist.FirstOrDefault(x => x.def.defName == arenaDefName);
            if (arena == null)
            {
                ThingDef td = DefDatabase<ThingDef>.GetNamedSilentFail(arenaDefName);
                if (td == null) return;
                IntVec3 cell = CellFinder.StandableCellNear(fighter.Position, map, 6f);
                if (!cell.IsValid) cell = fighter.Position;
                ThingDef st = td.MadeFromStuff ? GenStuff.DefaultStuffFor(td) : null;
                Thing t = ThingMaker.MakeThing(td, st);
                t.SetFactionDirect(Faction.OfPlayer);
                arena = GenSpawn.Spawn(t, cell, map, Rot4.North) as Building;
            }
            CompDojoStation comp = arena?.TryGetComp<CompDojoStation>();
            if (comp == null) return;

            Pawn partner = map.mapPawns.FreeColonistsSpawned.FirstOrDefault(p => p != fighter && !p.Downed);
            if (partner == null)
            {
                partner = PawnGenerator.GeneratePawn(new PawnGenerationRequest(
                    PawnKindDefOf.Colonist, Faction.OfPlayer, PawnGenerationContext.NonPlayer, fixedBiologicalAge: 26f));
                GenSpawn.Spawn(partner, arena.Position, map);
            }

            comp.FighterA = null;
            comp.FighterB = null;

            PlaceAndSpar(fighter, arena, comp, false);
            PlaceAndSpar(partner, arena, comp, true);
            CameraJumper.TryJump(arena);
        }

        private static void PlaceAndSpar(Pawn p, Building arena, CompDojoStation comp, bool slotB)
        {
            IntVec3 c = comp.GetSparStandCell(slotB);
            p.Position = c;
            p.Notify_Teleported(endCurrentJob: true, resetTweenedPos: true);
            comp.RegisterFighter(p);
            Job j = JobMaker.MakeJob(MartialArtsDefOf.MA_LiveSpar, arena, c);
            j.playerForced = true;
            p.jobs.TryTakeOrderedJob(j, JobTag.Misc);
        }

        private Pawn FindNearbyTarget(Pawn fighter)
        {
            if (cachedTargetDummy != null && cachedTargetDummy.Spawned && !cachedTargetDummy.Dead && cachedTargetDummy.Map == fighter.Map)
                return cachedTargetDummy;
            return fighter.Map?.mapPawns?.AllPawnsSpawned?.FirstOrDefault(p =>
                p != fighter && !p.Dead && !p.Downed && p.RaceProps.Humanlike && p.Position.DistanceTo(fighter.Position) <= 4.5f && p.HostileTo(fighter));
        }

        private Pawn SpawnCombatDummyNextTo(Pawn fighter)
        {
            Map map = fighter.Map;
            if (map == null) return null;
            Faction enemyFac = Find.FactionManager.FirstFactionOfDef(FactionDefOf.Pirate) ?? Find.FactionManager.RandomEnemyFaction();
            Pawn dummy = PawnGenerator.GeneratePawn(new PawnGenerationRequest(
                PawnKindDefOf.Pirate, enemyFac, PawnGenerationContext.NonPlayer, fixedBiologicalAge: 30f));

            IntVec3 pos = fighter.Position + IntVec3.East;
            if (!pos.InBounds(map) || !pos.Standable(map))
                pos = CellFinder.StandableCellNear(fighter.Position, map, 2.5f);

            GenSpawn.Spawn(dummy, pos, map);
            // Put tough Marine Armor on the target dummy so you can also test Heavyweight Armor Penetration!
            ThingDef armorDef = DefDatabase<ThingDef>.GetNamedSilentFail("Apparel_PowerArmor");
            if (armorDef != null && dummy.apparel != null)
            {
                Apparel armor = ThingMaker.MakeThing(armorDef) as Apparel;
                if (armor != null) dummy.apparel.Wear(armor, dropReplacedApparel: false);
            }
            cachedTargetDummy = dummy;
            Messages.Message($"Spawned armored test target {dummy.LabelShortCap} next to {fighter.LabelShortCap}!", dummy, MessageTypeDefOf.NeutralEvent, historical: false);
            return dummy;
        }

        private void HealTargetDummy(Pawn fighter)
        {
            Pawn dummy = FindNearbyTarget(fighter);
            if (dummy == null) return;
            dummy.health?.RemoveAllHediffs();
            if (dummy.Map != null) MoteMaker.ThrowText(dummy.DrawPos, dummy.Map, "HEALED!", Color.green, 2f);
        }

        private void ExecuteTechniquePreview(Pawn fighter, CompMartialArts ma, MartialTechniqueDef tech)
        {
            UnlockAllResearchAndMastery(ma);
            ma.ActiveStyle = tech.Style;

            if (tech.RequiresBlunt && ma.GetEquippedWeaponMode(out _) != EquippedWeaponMode.Blunt)
            {
                EquipTestWeapon(fighter, "MA_BrassKnuckles");
            }

            if (tech.Range <= 0.01f)
            {
                MartialCombatEngine.ExecuteTechnique(fighter, fighter, tech, ma, ignoreCooldown: true);
                return;
            }

            Pawn dummy = FindNearbyTarget(fighter) ?? SpawnCombatDummyNextTo(fighter);
            if (dummy == null) return;

            // Ensure target is right in range for instant visual testing
            if (dummy.Position.DistanceTo(fighter.Position) > Mathf.Max(1.8f, tech.Range))
            {
                IntVec3 near = fighter.Position + IntVec3.East;
                if (near.InBounds(fighter.Map) && near.Standable(fighter.Map))
                {
                    dummy.Position = near;
                    dummy.Notify_Teleported(endCurrentJob: true, resetTweenedPos: true);
                }
            }
            MartialCombatEngine.ExecuteTechnique(fighter, dummy, tech, ma, ignoreCooldown: true);
        }
    }
}
