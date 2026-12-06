using System.Collections.Generic;
using System.Linq;
using LudeonTK;
using RimWorld;
using UnityEngine;
using Verse;
using Verse.AI;

namespace GymExpansion
{
    public static class GymDebugActions
    {
        [DebugAction("Gym Expansion", "Spawn Showcase Gym (+ Lifters & Spotters)", actionType = DebugActionType.ToolMap, allowedGameStates = AllowedGameStates.PlayingOnMap)]
        public static void SpawnShowcaseGym()
        {
            Map map = Find.CurrentMap;
            if (map == null) return;

            IntVec3 center = UI.MouseCell();
            IntVec3 origin = new IntVec3(center.x - 9, 0, center.z - 6);
            int width = 19;
            int height = 13;

            if (origin.x < 3 || origin.z < 3 || origin.x + width >= map.Size.x - 3 || origin.z + height >= map.Size.z - 4)
            {
                Messages.Message("Click closer to the center of the map (needs a 19x13 clear area).", MessageTypeDefOf.RejectInput, historical: false);
                return;
            }

            // 1. Clear area & lay dark Rubber Gym Mat + warm Wood Spa corner + Roof
            TerrainDef rubberDef = DefDatabase<TerrainDef>.GetNamedSilentFail("GymExp_RubberFloor") ?? TerrainDefOf.Concrete;
            TerrainDef woodDef = TerrainDefOf.WoodPlankFloor;
            ThingDef graniteBlocks = DefDatabase<ThingDef>.GetNamedSilentFail("BlocksGranite") ?? ThingDefOf.Steel;
            ThingDef wallDef = ThingDefOf.Wall;
            ThingDef doorDef = ThingDefOf.Door;
            ThingDef conduitDef = DefDatabase<ThingDef>.GetNamedSilentFail("HiddenConduit") ?? ThingDefOf.PowerConduit;
            ThingDef wallLampDef = DefDatabase<ThingDef>.GetNamedSilentFail("WallLamp");

            for (int x = -1; x <= width; x++)
            {
                for (int z = -1; z <= height + 2; z++)
                {
                    IntVec3 cell = origin + new IntVec3(x, 0, z);
                    if (!cell.InBounds(map)) continue;

                    List<Thing> things = cell.GetThingList(map).ToList();
                    foreach (Thing t in things)
                    {
                        if (t is Pawn) continue;
                        if (t.def.destroyable) t.Destroy(DestroyMode.Vanish);
                    }
                }
            }

            for (int x = 0; x < width; x++)
            {
                for (int z = 0; z < height; z++)
                {
                    IntVec3 cell = origin + new IntVec3(x, 0, z);
                    bool isBorder = (x == 0 || x == width - 1 || z == 0 || z == height - 1);
                    bool isDoor = (z == 0 && (x == 8 || x == 9));
                    bool isSpaCorner = (x >= 12 && x <= 17 && z >= 1 && z <= 4);

                    map.terrainGrid.SetTerrain(cell, isSpaCorner ? woodDef : rubberDef);
                    map.roofGrid.SetRoof(cell, RoofDefOf.RoofConstructed);

                    if (isDoor)
                    {
                        SpawnBuilding(map, doorDef, ThingDefOf.Steel, cell, Rot4.North);
                    }
                    else if (isBorder)
                    {
                        SpawnBuilding(map, wallDef, graniteBlocks, cell, Rot4.North);
                    }

                    // Hidden power grid across gym so all electric machines & lights power instantly
                    if (z == 2 || z == 6 || z == 11 || x == 9)
                    {
                        SpawnBuilding(map, conduitDef, null, cell, Rot4.North);
                    }
                }
            }

            // Free infinite power generator tucked right behind north wall (connected via conduit)
            ThingDef powerDef = DefDatabase<ThingDef>.GetNamedSilentFail("VanometricPowerCell")
                ?? DefDatabase<ThingDef>.GetNamedSilentFail("ChemfuelPoweredGenerator")
                ?? DefDatabase<ThingDef>.GetNamedSilentFail("SolarGenerator");
            if (powerDef != null)
            {
                SpawnBuilding(map, conduitDef, null, origin + new IntVec3(9, 0, height), Rot4.North);
                SpawnBuilding(map, powerDef, null, origin + new IntVec3(9, 0, height + 1), Rot4.North);
            }

            // Bright Wall Lamps along north & south walls
            if (wallLampDef != null)
            {
                SpawnBuilding(map, wallLampDef, ThingDefOf.Steel, origin + new IntVec3(4, 0, 11), Rot4.South);
                SpawnBuilding(map, wallLampDef, ThingDefOf.Steel, origin + new IntVec3(9, 0, 11), Rot4.South);
                SpawnBuilding(map, wallLampDef, ThingDefOf.Steel, origin + new IntVec3(14, 0, 11), Rot4.South);
                SpawnBuilding(map, wallLampDef, ThingDefOf.Steel, origin + new IntVec3(4, 0, 1), Rot4.North);
                SpawnBuilding(map, wallLampDef, ThingDefOf.Steel, origin + new IntVec3(14, 0, 1), Rot4.North);
            }

            // 2. Top Wall Decorations (z = 11)
            SpawnGym(map, "GymExp_GymLocker", origin + new IntVec3(2, 0, 11), Rot4.North);
            SpawnGym(map, "GymExp_GymMirror", origin + new IntVec3(6, 0, 11), Rot4.North);
            SpawnGym(map, "GymExp_GymPoster", origin + new IntVec3(9, 0, 11), Rot4.North);
            SpawnGym(map, "GymExp_GymMirror", origin + new IntVec3(11, 0, 11), Rot4.North);
            SpawnGym(map, "GymExp_PlateTree", origin + new IntVec3(16, 0, 11), Rot4.North);

            // 3. Heavy Compound Row (z = 8..9, generous spotter clearance!)
            Building squatRack  = SpawnGym(map, "GymExp_SquatRack",        origin + new IntVec3(2, 0, 8), Rot4.North);
            Building deadlift   = SpawnGym(map, "GymExp_DeadliftPlatform", origin + new IntVec3(6, 0, 8), Rot4.North);
            Building benchPress = SpawnGym(map, "GymExp_BenchPress",       origin + new IntVec3(11, 0, 9), Rot4.North);
            Building incline    = SpawnGym(map, "GymExp_InclinePress",     origin + new IntVec3(15, 0, 9), Rot4.North);

            // 4. Centerpiece & Isolation Row (z = 5..6)
            Building legPress   = SpawnGym(map, "GymExp_LegPress",         origin + new IntVec3(2, 0, 5), Rot4.North);
            Building pullUp     = SpawnGym(map, "GymExp_PullUpTower",      origin + new IntVec3(5, 0, 5), Rot4.North);
            Building cableCross = SpawnGym(map, "GymExp_CableCrossover",   origin + new IntVec3(8, 0, 6), Rot4.North);
            Building tBarRow    = SpawnGym(map, "GymExp_TBarRow",          origin + new IntVec3(11, 0, 6), Rot4.North);
            Building latPull    = SpawnGym(map, "GymExp_LatPulldown",      origin + new IntVec3(14, 0, 5), Rot4.North);
            Building legExt     = SpawnGym(map, "GymExp_LegExtension",     origin + new IntVec3(16, 0, 5), Rot4.North);

            // 5. Cardio, Boxing & Free Weights (z = 2..4)
            Building treadmill1 = SpawnGym(map, "GymExp_Treadmill",        origin + new IntVec3(2, 0, 2), Rot4.North);
            Building treadmill2 = SpawnGym(map, "GymExp_Treadmill",        origin + new IntVec3(4, 0, 2), Rot4.North);
            Building punchBag   = SpawnGym(map, "GymExp_PunchingBag",      origin + new IntVec3(6, 0, 3), Rot4.North);
            Building dumbbells  = SpawnGym(map, "GymExp_DumbbellRack",     origin + new IntVec3(8, 0, 3), Rot4.North);
            Building preacher   = SpawnGym(map, "GymExp_PreacherCurl",     origin + new IntVec3(10, 0, 3), Rot4.North);
            Building abBench    = SpawnGym(map, "GymExp_AbBench",          origin + new IntVec3(9, 0, 4), Rot4.North);

            // 6. Spa / Recovery & Supplement Showcase Corner (Wood Floor, x = 12..17, z = 1..4)
            SpawnGym(map, "GymExp_WaterCooler", origin + new IntVec3(12, 0, 3), Rot4.North);
            SpawnGym(map, "GymExp_BodyScale",   origin + new IntVec3(12, 0, 1), Rot4.North);
            Building iceBath    = SpawnGym(map, "GymExp_IceBath",          origin + new IntVec3(14, 0, 2), Rot4.North);
            Building sauna      = SpawnGym(map, "GymExp_Sauna",            origin + new IntVec3(16, 0, 2), Rot4.North);

            // Stocked Showcase Shelf with supplements, meal prep, steroids & fitness gear!
            ThingDef shelfDef = DefDatabase<ThingDef>.GetNamedSilentFail("Shelf");
            if (shelfDef != null)
            {
                IntVec3 shelfPos = origin + new IntVec3(12, 0, 4);
                SpawnBuilding(map, shelfDef, ThingDefOf.WoodLog, shelfPos, Rot4.North);
                SpawnItemAt(map, "GymExp_ProteinShake", shelfPos, 6);
                SpawnItemAt(map, "GymExp_ChickenRiceMeal", shelfPos, 4);
                SpawnItemAt(map, "GymExp_PreWorkout", shelfPos, 4);
                SpawnItemAt(map, "GymExp_TestosteroneEnanthate", shelfPos + new IntVec3(1, 0, 0), 4);
                SpawnItemAt(map, "GymExp_Trenbolone", shelfPos + new IntVec3(1, 0, 0), 3);
                SpawnItemAt(map, "GymExp_LiftingBelt", shelfPos + new IntVec3(1, 0, 0), 1);
            }

            // 7. Gather or spawn 10 colonists and put them live into action (including Spotters!)
            List<Pawn> colonists = map.mapPawns.FreeColonistsSpawned
                .Where(p => p != null && p.RaceProps.Humanlike && !p.Dead && !p.Downed && (p.ageTracker == null || p.ageTracker.AgeBiologicalYears >= 16))
                .ToList();

            while (colonists.Count < 10)
            {
                PawnGenerationRequest req = new PawnGenerationRequest(
                    PawnKindDefOf.Colonist,
                    Faction.OfPlayer,
                    PawnGenerationContext.NonPlayer,
                    fixedBiologicalAge: Rand.Range(22f, 34f));
                Pawn p = PawnGenerator.GeneratePawn(req);
                GenSpawn.Spawn(p, origin + new IntVec3(8, 0, 1), map);
                CompPhysique phys = p.GetComp<CompPhysique>();
                if (phys != null)
                {
                    phys.EnsureInitialized();
                    if (colonists.Count % 3 == 0) phys.ModifyMuscle(14f, respectCap: false);
                    else if (colonists.Count % 3 == 1) phys.ModifyFat(-5f);
                    phys.TryUpdateDynamicBodyType();
                }
                colonists.Add(p);
            }

            // Assign lifters to showcase stations!
            int idx = 0;
            AssignWorkout(colonists, ref idx, benchPress, GymDefOf.GymExp_Workout);
            AssignSpotter(colonists, ref idx, benchPress);
            AssignWorkout(colonists, ref idx, squatRack, GymDefOf.GymExp_Workout);
            AssignSpotter(colonists, ref idx, squatRack);
            AssignWorkout(colonists, ref idx, deadlift, GymDefOf.GymExp_Workout);
            AssignWorkout(colonists, ref idx, cableCross, GymDefOf.GymExp_Workout);
            AssignWorkout(colonists, ref idx, treadmill1, GymDefOf.GymExp_Workout);
            AssignWorkout(colonists, ref idx, punchBag, GymDefOf.GymExp_Workout);
            AssignWorkout(colonists, ref idx, legPress, GymDefOf.GymExp_Workout);
            AssignWorkout(colonists, ref idx, sauna, GymDefOf.GymExp_Recovery);

            // Unlock all Gym Research so user can test everything immediately
            foreach (string rDef in new[] { "GymExp_Res_TribalStrongman", "GymExp_Res_BasicIron", "GymExp_Res_ModernMachines", "GymExp_Res_SportsPharma", "GymExp_Res_SpacerFitness" })
            {
                ResearchProjectDef proj = DefDatabase<ResearchProjectDef>.GetNamedSilentFail(rDef);
                if (proj != null && !proj.IsFinished)
                {
                    Find.ResearchManager.FinishProject(proj, doCompletionDialog: false);
                }
            }

            CameraJumper.TryJump(origin + new IntVec3(9, 0, 6), map);
            Messages.Message("Showcase Gym spawned with live lifters & spotters! Press F11 to hide HUD for a clean screenshot.", MessageTypeDefOf.PositiveEvent, historical: false);
        }

        [DebugAction("Gym Expansion", "Spawn v1.1 Eras Showcase (Calisthenics + Tribal + Spacer)", allowedGameStates = AllowedGameStates.PlayingOnMap)]
        public static void SpawnV11ErasShowcase()
        {
            Map map = Find.CurrentMap;
            if (map == null) return;

            IntVec3 center = UI.MouseCell();
            if (!center.InBounds(map) || center.x < 12 || center.z < 12 || center.x > map.Size.x - 16 || center.z > map.Size.z - 14)
                center = map.Center;

            IntVec3 origin = center - new IntVec3(8, 0, 4);
            int width = 17, height = 9;
            TerrainDef woodFloor = TerrainDefOf.WoodPlankFloor;
            TerrainDef spacerFloor = DefDatabase<TerrainDef>.GetNamedSilentFail("MetalTile") ?? TerrainDefOf.Concrete;
            TerrainDef dirtFloor = TerrainDefOf.Soil;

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
                    TerrainDef fl = x < 4 ? dirtFloor : (x < 11 ? woodFloor : spacerFloor);
                    map.terrainGrid.SetTerrain(c, fl);
                    if (x >= 11) map.roofGrid.SetRoof(c, RoofDefOf.RoofConstructed);
                }
            }

            // Hidden Vanometric power for Spacer side
            ThingDef vano = DefDatabase<ThingDef>.GetNamedSilentFail("VanometricPowerCell");
            if (vano != null)
            {
                SpawnBuilding(map, vano, null, origin + new IntVec3(15, 0, 7), Rot4.North);
                SpawnBuilding(map, vano, null, origin + new IntVec3(15, 0, 1), Rot4.North);
            }

            // Tier 0: Day-1 Calisthenics Spots
            Building cal1 = SpawnGym(map, "GymExp_CalisthenicsSpot", origin + new IntVec3(2, 0, 6), Rot4.North);
            Building cal2 = SpawnGym(map, "GymExp_CalisthenicsSpot", origin + new IntVec3(2, 0, 2), Rot4.North);

            // Tier 1: Tribal Strongman
            Building atlas   = SpawnGym(map, "GymExp_AtlasStone",    origin + new IntVec3(6, 0, 6), Rot4.North);
            Building logPr   = SpawnGym(map, "GymExp_LogPress",      origin + new IntVec3(9, 0, 6), Rot4.North);
            Building pullUp  = SpawnGym(map, "GymExp_TimberPullUp",  origin + new IntVec3(6, 0, 2), Rot4.North);
            Building sandbag = SpawnGym(map, "GymExp_BurlapSandbag", origin + new IntVec3(9, 0, 2), Rot4.North);

            // Tier 4: Spacer High-Tech
            Building gravity = SpawnGym(map, "GymExp_GravityChamber",  origin + new IntVec3(13, 0, 4), Rot4.North);
            Building cryo    = SpawnGym(map, "GymExp_CryoRecoveryPod", origin + new IntVec3(15, 0, 4), Rot4.North);

            List<Pawn> colonists = map.mapPawns.FreeColonistsSpawned.ToList();
            while (colonists.Count < 8)
            {
                PawnGenerationRequest req = new PawnGenerationRequest(
                    PawnKindDefOf.Colonist, Faction.OfPlayer, PawnGenerationContext.NonPlayer,
                    fixedBiologicalAge: Rand.Range(22f, 34f));
                Pawn p = PawnGenerator.GeneratePawn(req);
                GenSpawn.Spawn(p, origin + new IntVec3(8, 0, 0), map);
                colonists.Add(p);
            }

            int idx = 0;
            AssignWorkout(colonists, ref idx, cal1, GymDefOf.GymExp_Workout);
            AssignWorkout(colonists, ref idx, cal2, GymDefOf.GymExp_Workout);
            AssignWorkout(colonists, ref idx, atlas, GymDefOf.GymExp_Workout);
            AssignWorkout(colonists, ref idx, logPr, GymDefOf.GymExp_Workout);
            AssignWorkout(colonists, ref idx, pullUp, GymDefOf.GymExp_Workout);
            AssignWorkout(colonists, ref idx, sandbag, GymDefOf.GymExp_Workout);
            AssignWorkout(colonists, ref idx, gravity, GymDefOf.GymExp_Workout);
            AssignWorkout(colonists, ref idx, cryo, GymDefOf.GymExp_Recovery);

            CameraJumper.TryJump(origin + new IntVec3(8, 0, 4), map);
            Messages.Message("v1.1 Eras of Iron Showcase spawned (Calisthenics + Tribal Strongman + Spacer Tech)!", MessageTypeDefOf.PositiveEvent, historical: false);
        }

        private static Building SpawnBuilding(Map map, ThingDef def, ThingDef stuff, IntVec3 pos, Rot4 rot)
        {
            if (def == null || !pos.InBounds(map)) return null;
            ThingDef actualStuff = def.MadeFromStuff ? (stuff ?? GenStuff.DefaultStuffFor(def)) : null;
            Thing t = ThingMaker.MakeThing(def, actualStuff);
            t.SetFactionDirect(Faction.OfPlayer);
            return GenSpawn.Spawn(t, pos, map, rot) as Building;
        }

        private static Building SpawnGym(Map map, string defName, IntVec3 pos, Rot4 rot)
        {
            ThingDef def = DefDatabase<ThingDef>.GetNamedSilentFail(defName);
            return SpawnBuilding(map, def, ThingDefOf.Steel, pos, rot);
        }

        private static void SpawnItemAt(Map map, string defName, IntVec3 pos, int count)
        {
            ThingDef def = DefDatabase<ThingDef>.GetNamedSilentFail(defName);
            if (def == null || !pos.InBounds(map)) return;
            ThingDef stuff = def.MadeFromStuff ? GenStuff.DefaultStuffFor(def) : null;
            Thing t = ThingMaker.MakeThing(def, stuff);
            t.stackCount = Mathf.Min(count, def.stackLimit);
            GenPlace.TryPlaceThing(t, pos, map, ThingPlaceMode.Direct);
        }

        private static void AssignWorkout(List<Pawn> list, ref int idx, Building bldg, JobDef jobDef)
        {
            if (bldg == null || jobDef == null || idx >= list.Count) return;
            Pawn p = list[idx++];
            p.Position = bldg.InteractionCell;
            p.Notify_Teleported(endCurrentJob: true, resetTweenedPos: true);
            Job j = JobMaker.MakeJob(jobDef, bldg);
            j.playerForced = true;
            p.jobs.TryTakeOrderedJob(j, JobTag.Misc);
        }

        private static void AssignSpotter(List<Pawn> list, ref int idx, Building bldg)
        {
            if (bldg == null || idx >= list.Count) return;
            CompGymEquipment eq = bldg.TryGetComp<CompGymEquipment>();
            IntVec3 spotCell = GymAnimationSystem.GetSpotterStandCell(bldg);
            if (eq == null || !spotCell.IsValid) return;

            Pawn spotter = list[idx++];
            spotter.Position = spotCell;
            spotter.Notify_Teleported(endCurrentJob: true, resetTweenedPos: true);
            Pawn lifter = bldg.Map.thingGrid.ThingAt<Pawn>(bldg.InteractionCell);
            if (lifter != null)
            {
                eq.SetActiveUser(lifter);
                Job j = JobMaker.MakeJob(GymDefOf.GymExp_SpotWorkout, bldg, spotCell, lifter);
                j.playerForced = true;
                spotter.jobs.TryTakeOrderedJob(j, JobTag.Misc);
            }
        }
    }
}
