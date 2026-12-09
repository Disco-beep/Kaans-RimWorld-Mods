using System.Collections.Generic;
using System.Linq;
using LudeonTK;
using RimWorld;
using Verse;
using Verse.AI;

namespace KaansMartialArts
{
    public static class DojoDebugActions
    {
        [DebugAction("Kaan's Martial Arts", "Open Animation & Combat Tester (All Animations / 77 Moves)", allowedGameStates = AllowedGameStates.PlayingOnMap)]
        public static void OpenAnimationTester()
        {
            Find.WindowStack.Add(new Dialog_AnimationTester());
        }

        [DebugAction("Kaan's Martial Arts", "Spawn Full Showroom Dojo (All Stations, Weapons, Blindfold & Fighters)", allowedGameStates = AllowedGameStates.PlayingOnMap)]
        public static void SpawnShowcaseDojo()
        {
            Map map = Find.CurrentMap;
            if (map == null) return;

            IntVec3 center = UI.MouseCell();
            if (!center.InBounds(map) || center.x < 14 || center.z < 10 || center.x > map.Size.x - 16 || center.z > map.Size.z - 12)
                center = map.Center;

            int width = 23, height = 15;
            IntVec3 origin = center - new IntVec3(width / 2, 0, height / 2);
            TerrainDef tatami = DefDatabase<TerrainDef>.GetNamedSilentFail("MA_DojoTatamiFloor") ?? TerrainDefOf.WoodPlankFloor;
            ThingDef wallStuff = DefDatabase<ThingDef>.GetNamedSilentFail("BlocksSlate") ?? ThingDefOf.WoodLog;

            // 1. Unlock all 6 Martial Arts research projects immediately
            foreach (string rDef in new[] { "MA_Res_TraditionalDojo", "MA_Res_CombatSports", "MA_Res_ModernMMA", "MA_Res_AncientPankration", "MA_Res_BlindMushin", "MA_Res_VictorianBartitsu" })
            {
                ResearchProjectDef proj = DefDatabase<ResearchProjectDef>.GetNamedSilentFail(rDef);
                if (proj != null && !proj.IsFinished) Find.ResearchManager.FinishProject(proj, doCompletionDialog: false);
            }

            // 2. Build clean 23x15 Tatami Showroom Hall with warm lighting
            for (int x = 0; x < width; x++)
            {
                for (int z = 0; z < height; z++)
                {
                    IntVec3 c = origin + new IntVec3(x, 0, z);
                    if (!c.InBounds(map)) continue;
                    foreach (Thing t in c.GetThingList(map).ToList())
                    {
                        if (t is Pawn) continue;
                        if (t.def.destroyable) t.Destroy();
                    }
                    map.terrainGrid.SetTerrain(c, tatami);
                    map.roofGrid.SetRoof(c, RoofDefOf.RoofConstructed);

                    if (x == 0 || x == width - 1 || z == 0 || z == height - 1)
                    {
                        if ((x == width / 2 || x == width / 2 - 1) && z == 0)
                            SpawnThing(map, ThingDefOf.Door, ThingDefOf.WoodLog, c, Rot4.North);
                        else
                            SpawnThing(map, ThingDefOf.Wall, wallStuff, c, Rot4.North);
                    }
                }
            }

            // Corner Dojo Torches so screenshots stay warmly lit day or night!
            ThingDef torchDef = DefDatabase<ThingDef>.GetNamedSilentFail("TorchLamp");
            if (torchDef != null)
            {
                SpawnThing(map, torchDef, null, origin + new IntVec3(1, 0, 1), Rot4.North);
                SpawnThing(map, torchDef, null, origin + new IntVec3(width - 2, 0, 1), Rot4.North);
                SpawnThing(map, torchDef, null, origin + new IntVec3(1, 0, height - 2), Rot4.North);
                SpawnThing(map, torchDef, null, origin + new IntVec3(width - 2, 0, height - 2), Rot4.North);
                SpawnThing(map, torchDef, null, origin + new IntVec3(width / 2, 0, height - 2), Rot4.North);
            }

            // 3. North Wing: All 5 Solo Training Stations (well spaced for clean inspection!)
            Building speedBag  = SpawnMA(map, "MA_SpeedBag",       origin + new IntVec3(3,  0, 12), Rot4.North);
            Building woodDummy = SpawnMA(map, "MA_WoodenDummy",    origin + new IntVec3(7,  0, 12), Rot4.North);
            Building makiwara  = SpawnMA(map, "MA_MakiwaraPost",   origin + new IntVec3(11, 0, 12), Rot4.North);
            Building grapDummy = SpawnMA(map, "MA_GrapplingDummy", origin + new IntVec3(15, 0, 12), Rot4.North);
            Building heavyTire = SpawnMA(map, "MA_HeavyTire",      origin + new IntVec3(19, 0, 12), Rot4.North);

            // 4. Center Wing: All 3 Live 2-Pawn Sparring Arenas!
            Building tatamiMat = SpawnMA(map, "MA_TatamiMat",   origin + new IntVec3(4,  0, 6), Rot4.North);
            Building boxRing   = SpawnMA(map, "MA_BoxingRing",  origin + new IntVec3(10, 0, 6), Rot4.North);
            Building octagon   = SpawnMA(map, "MA_OctagonCage", origin + new IntVec3(17, 0, 6), Rot4.North);

            // 5. South Armory Display: Every single Weapon & Apparel item neatly laid out!
            ThingDef steel = ThingDefOf.Steel;
            ThingDef plasteel = ThingDefOf.Plasteel;
            ThingDef devilstrand = DefDatabase<ThingDef>.GetNamedSilentFail("DevilstrandCloth") ?? ThingDefOf.Cloth;

            SpawnItem(map, "MA_BrassKnuckles",      origin + new IntVec3(3,  0, 2), steel);
            SpawnItem(map, "MA_SpikedGrapplerRings",origin + new IntVec3(4,  0, 2), plasteel);
            SpawnItem(map, "MA_LaCanne",            origin + new IntVec3(5,  0, 2), ThingDefOf.WoodLog);
            SpawnItem(map, "MA_SpartanDory",        origin + new IntVec3(6,  0, 2), null);
            SpawnItem(map, "MA_BoStaff",            origin + new IntVec3(8,  0, 2), ThingDefOf.WoodLog);
            SpawnItem(map, "MA_IronTonfa",        origin + new IntVec3(13, 0, 2), steel);
            SpawnItem(map, "MA_CombatTanto",      origin + new IntVec3(15, 0, 2), steel);
            SpawnItem(map, "MA_ChampionshipBelt", origin + new IntVec3(17, 0, 2), null);
            SpawnItem(map, "MA_CombatBlindfold",  origin + new IntVec3(19, 0, 2), devilstrand);
            SpawnItem(map, "MA_CombatBlindfold",  origin + new IntVec3(20, 0, 2), ThingDefOf.Cloth);

            // 6. Spawn 13 well-fed Grandmaster fighters (5 solo + 6 live sparring + 2 showcase heroes ready to draft!)
            List<Pawn> fighters = new List<Pawn>();
            MartialStyle[] showcaseStyles =
            {
                MartialStyle.Boxing,          // 0: Speed Bag
                MartialStyle.BlindMushin,     // 1: Wooden Dummy (Blindfolded!)
                MartialStyle.KarateTaekwondo, // 2: Makiwara
                MartialStyle.BJJWrestling,    // 3: Grappling Dummy
                MartialStyle.KravMaga,        // 4: Heavy Tire
                MartialStyle.BlindMushin,     // 5: Tatami Spar A (Blindfolded!)
                MartialStyle.KarateTaekwondo, // 6: Tatami Spar B
                MartialStyle.Boxing,          // 7: Boxing Ring A
                MartialStyle.MuayThai,        // 8: Boxing Ring B
                MartialStyle.Pankration,      // 9: Octagon Cage A (Champ Belt!)
                MartialStyle.BJJWrestling,    // 10: Octagon Cage B
                MartialStyle.Pankration,      // 11: Draft-Ready Spartan Hero (Spartan Dory + Champ Belt!)
                MartialStyle.BlindMushin      // 12: Draft-Ready Blind Monk Hero (Blindfold + Bo Staff!)
            };

            for (int i = 0; i < showcaseStyles.Length; i++)
            {
                Pawn p = PawnGenerator.GeneratePawn(new PawnGenerationRequest(
                    PawnKindDefOf.Colonist, Faction.OfPlayer, PawnGenerationContext.NonPlayer, fixedBiologicalAge: Rand.Range(22f, 34f)));
                GenSpawn.Spawn(p, origin + new IntVec3(11, 0, 3), map);
                PrepShowroomFighter(p, showcaseStyles[i]);

                // Give showcase visual gear to highlight Blindfold, Championship Belt, Spartan Dory & Bo Staff!
                if (i == 1 || i == 5 || i == 12) WearItem(p, "MA_CombatBlindfold", devilstrand);
                if (i == 9 || i == 11)           WearItem(p, "MA_ChampionshipBelt", null);
                if (i == 11)                     EquipItem(p, "MA_SpartanDory", null);
                if (i == 12)                     EquipItem(p, "MA_BoStaff", ThingDefOf.WoodLog);

                fighters.Add(p);
            }

            // Assign 5 Solo Trainers
            int idx = 0;
            AssignSolo(fighters, ref idx, speedBag);
            AssignSolo(fighters, ref idx, woodDummy);
            AssignSolo(fighters, ref idx, makiwara);
            AssignSolo(fighters, ref idx, grapDummy);
            AssignSolo(fighters, ref idx, heavyTire);

            // Assign 3 Live 2-Pawn Sparring Matches
            AssignSparPair(fighters, ref idx, tatamiMat);
            AssignSparPair(fighters, ref idx, boxRing);
            AssignSparPair(fighters, ref idx, octagon);

            // Position the 2 Draft-Ready Showcase Heroes cleanly near the South Armory for instant combat/animation testing!
            PlaceIdleHero(fighters[11], origin + new IntVec3(10, 0, 2), Rot4.South);
            PlaceIdleHero(fighters[12], origin + new IntVec3(12, 0, 2), Rot4.South);

            Find.Selector.ClearSelection();
            Find.Selector.Select(fighters[12], playSound: false);
            CameraJumper.TryJump(origin + new IntVec3(width / 2, 0, height / 2), map);

            Messages.Message(
                "Full Showroom Dojo spawned! 5 solo animations, 3 live sparring matches, all weapons/apparel, and 2 draft-ready Grandmasters (Spartan & Blindfolded Monk)!",
                MessageTypeDefOf.PositiveEvent, historical: false);
        }

        private static void PrepShowroomFighter(Pawn p, MartialStyle style)
        {
            if (p.needs?.food != null) p.needs.food.CurLevelPercentage = 1f;
            if (p.needs?.rest != null) p.needs.rest.CurLevelPercentage = 1f;
            if (p.needs?.joy  != null) p.needs.joy.CurLevelPercentage  = 0.85f;
            if (p.skills != null) p.skills.GetSkill(SkillDefOf.Melee).Level = 16;

            CompMartialArts ma = p.GetComp<CompMartialArts>();
            if (ma != null)
            {
                foreach (var s in MartialTechniqueCatalog.AllStyles)
                    ma.SetMasteryDirect(s, s == style ? 100f : 85f);
                ma.ActiveStyle = style;
            }
        }

        private static void PlaceIdleHero(Pawn p, IntVec3 pos, Rot4 rot)
        {
            p.Position = pos;
            p.Rotation = rot;
            p.Notify_Teleported(endCurrentJob: true, resetTweenedPos: true);
        }

        private static void WearItem(Pawn p, string defName, ThingDef stuff)
        {
            ThingDef td = DefDatabase<ThingDef>.GetNamedSilentFail(defName);
            if (td == null || p.apparel == null) return;
            ThingDef st = td.MadeFromStuff ? (stuff ?? GenStuff.DefaultStuffFor(td)) : null;
            Apparel app = ThingMaker.MakeThing(td, st) as Apparel;
            if (app != null) p.apparel.Wear(app, dropReplacedApparel: false);
        }

        private static void EquipItem(Pawn p, string defName, ThingDef stuff)
        {
            ThingDef td = DefDatabase<ThingDef>.GetNamedSilentFail(defName);
            if (td == null || p.equipment == null) return;
            if (p.equipment.Primary != null)
            {
                var old = p.equipment.Primary;
                p.equipment.Remove(old);
                old.Destroy();
            }
            ThingDef st = td.MadeFromStuff ? (stuff ?? GenStuff.DefaultStuffFor(td)) : null;
            ThingWithComps w = ThingMaker.MakeThing(td, st) as ThingWithComps;
            if (w != null) p.equipment.AddEquipment(w);
        }

        private static Building SpawnThing(Map map, ThingDef def, ThingDef stuff, IntVec3 pos, Rot4 rot)
        {
            if (def == null || !pos.InBounds(map)) return null;
            ThingDef st = def.MadeFromStuff ? (stuff ?? GenStuff.DefaultStuffFor(def)) : null;
            Thing t = ThingMaker.MakeThing(def, st);
            t.SetFactionDirect(Faction.OfPlayer);
            return GenSpawn.Spawn(t, pos, map, rot) as Building;
        }

        private static Building SpawnMA(Map map, string defName, IntVec3 pos, Rot4 rot) =>
            SpawnThing(map, DefDatabase<ThingDef>.GetNamedSilentFail(defName), ThingDefOf.WoodLog, pos, rot);

        private static void SpawnItem(Map map, string defName, IntVec3 pos, ThingDef stuff)
        {
            ThingDef def = DefDatabase<ThingDef>.GetNamedSilentFail(defName);
            if (def == null || !pos.InBounds(map)) return;
            ThingDef st = def.MadeFromStuff ? (stuff ?? GenStuff.DefaultStuffFor(def)) : null;
            GenPlace.TryPlaceThing(ThingMaker.MakeThing(def, st), pos, map, ThingPlaceMode.Direct);
        }

        private static void AssignSolo(List<Pawn> list, ref int idx, Building b)
        {
            if (b == null || idx >= list.Count) return;
            Pawn p = list[idx++];
            p.Position = b.InteractionCell;
            p.Notify_Teleported(endCurrentJob: true, resetTweenedPos: true);
            Job j = JobMaker.MakeJob(MartialArtsDefOf.MA_DojoTrain, b);
            j.playerForced = true;
            p.jobs.TryTakeOrderedJob(j, JobTag.Misc);
        }

        private static void AssignSparPair(List<Pawn> list, ref int idx, Building arena)
        {
            if (arena == null) return;
            CompDojoStation st = arena.TryGetComp<CompDojoStation>();
            if (st == null) return;
            for (int slot = 0; slot < 2 && idx < list.Count; slot++)
            {
                Pawn p = list[idx++];
                IntVec3 cell = st.GetSparStandCell(slot == 1);
                p.Position = cell;
                p.Notify_Teleported(endCurrentJob: true, resetTweenedPos: true);
                st.RegisterFighter(p);
                Job j = JobMaker.MakeJob(MartialArtsDefOf.MA_LiveSpar, arena, cell);
                j.playerForced = true;
                p.jobs.TryTakeOrderedJob(j, JobTag.Misc);
            }
        }
    }
}
