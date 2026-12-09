using System;
using System.Collections.Generic;
using RimWorld;
using UnityEngine;
using Verse;

namespace FairLivingTrade
{
    /// <summary>
    /// Re-evaluates RimWorld's item base MarketValues across Vanilla, all DLCs, and modded content
    /// based on actual in-game stats, combat performance, armor protection, medical potency,
    /// resource utility, and animal productivity. Stores original vanilla values so toggling off
    /// in Mod Settings cleanly restores exact vanilla prices live.
    /// </summary>
    public static class MarketRevaluationEngine
    {
        private struct CachedDynamicEval
        {
            public float Multiplier;
            public string Reason;
        }

        private static readonly Dictionary<ThingDef, float> OriginalExplicitMarketValues = new Dictionary<ThingDef, float>();
        private static readonly Dictionary<long, CachedDynamicEval> DynamicCache = new Dictionary<long, CachedDynamicEval>();
        private static bool baseCaptured;
        private static bool currentlyApplied;

        [ThreadStatic]
        private static bool insideStatEval;

        // Curated strategic overrides calibrated from RimWorld's actual Core + DLC XML stat & recipe audit
        private static readonly Dictionary<string, float> CuratedBaseValues = new Dictionary<string, float>(StringComparer.OrdinalIgnoreCase)
        {
            // Strategic Resources & Tech Components (Plasteel > Gold, Uranium > Jade, Neutroamine reflects medical value)
            { "Steel",               2.4f  }, // Vanilla 1.9
            { "Plasteel",            13.5f }, // Vanilla 9.0 (endgame armor/bionic alloy!)
            { "Uranium",             9.0f  }, // Vanilla 6.0 (slug turrets, heavy armor, mace/reactor metal)
            { "Gold",                11.5f }, // Vanilla 10.0
            { "Jade",                4.2f  }, // Vanilla 5.0 (decorative)
            { "WoodLog",             1.3f  }, // Vanilla 1.2
            { "Chemfuel",            3.4f  }, // Vanilla 2.3 (critical energy/shell/pod fuel)
            { "Neutroamine",         12.0f }, // Vanilla 6.0 (uncraftable pharmaceutical precursor)
            { "ComponentIndustrial", 42.0f }, // Vanilla 32.0
            { "ComponentSpacer",     240f  }, // Vanilla 200.0
            { "Bioferrite",          4.5f  }, // Anomaly strategic resource

            // Medicines (Fixes Vanilla bug where crafting Industrial Medicine destroyed 55% of ingredient value!)
            { "MedicineHerbal",      12.0f }, // Vanilla 10.0 (0.60 potency)
            { "MedicineIndustrial",  46.0f }, // Vanilla 18.0 (1.00 potency; Herbal+Neutro+Cloth+Work now worth crafting!)
            { "MedicineUltratech",   135f  }, // Vanilla 50.0 (1.60 potency uncraftable Glitterworld miracle!)

            // Drugs (Kills mindless Flake exploit, rewards refined Yayo & real combat/medical pharmaceuticals!)
            { "Flake",               9.5f  }, // Vanilla 14.0 (4 leaves — no longer breaks colony economy)
            { "Yayo",                25.0f }, // Vanilla 21.0 (8 leaves — better return for full refinement)
            { "PsychiteTea",         12.0f }, // Vanilla 10.0
            { "SmokeleafJoint",      9.5f  }, // Vanilla 11.0
            { "Beer",                14.0f }, // Vanilla 12.0 (multi-step brewing)
            { "Penoxycyline",        32.0f }, // Vanilla 18.0 (2 Neutroamine = $24 raw!)
            { "WakeUp",              58.0f }, // Vanilla 35.0 (2 Neutroamine + huge work buff)
            { "GoJuice",             88.0f }, // Vanilla 53.0 (2 Neutro + 1 Yayo + super-soldier combat buff!)
            { "Luciferium",          165f  }, // Vanilla 70.0 (uncraftable permanent mechanite enhancement!)

            // Food & Meals (Nutrition + Mood + Shelf-Life Utility)
            { "MealSimple",          16.0f }, // Vanilla 15.0
            { "MealFine",            24.0f }, // Vanilla 20.0
            { "MealLavish",          48.0f }, // Vanilla 40.0
            { "MealSurvivalPack",    34.0f }, // Vanilla 24.0 (infinite shelf-life caravan staple!)
            { "Pemmican",            1.9f  }, // Vanilla 1.4
            { "Chocolate",           4.8f  }, // Vanilla 3.0
            { "InsectJelly",         12.0f }, // Vanilla 8.0

            // Harvested Organs (Kills prisoner organ-farm billionaire exploit!)
            { "Lung",                450f  }, // Vanilla 1000
            { "Kidney",              420f  }, // Vanilla 900
            { "Heart",               580f  }, // Vanilla 1200
            { "Liver",               560f  }, // Vanilla 1200

            // Archotech God-Tier Uncraftable Implants (150% efficiency — should outclass marble sculptures!)
            { "ArchotechEye",        4400f }, // Vanilla 2800
            { "ArchotechArm",        4400f }, // Vanilla 2800
            { "ArchotechLeg",        4400f }, // Vanilla 2800

            // Game-Changing Single-Use Artifacts & Superweapons
            { "Apparel_PsychicShockLance",    1150f }, // Vanilla 550 (captures full Cataphract pawns!)
            { "Apparel_PsychicInsanityLance", 1350f }, // Vanilla 650
            { "Gun_DoomsdayRocket",           1950f }, // Vanilla 1000 (single-shot raid eraser!)
            { "Gun_TripleRocket",             1850f }, // Vanilla 1000
            { "MechSerumHealer",              2400f }, // Vanilla 1300
            { "MechSerumResurrector",         3600f }, // Vanilla 1700
            { "TechprofSubpersonaCore",       1800f }  // Vanilla 1000
        };

        public static void InitializeAndApply()
        {
            CaptureOriginalValuesOnce();
            ApplyOrRestoreFromSettings();
        }

        public static void ClearDynamicCache()
        {
            DynamicCache.Clear();
        }

        private static void CaptureOriginalValuesOnce()
        {
            if (baseCaptured) return;
            baseCaptured = true;
            OriginalExplicitMarketValues.Clear();

            var allDefs = DefDatabase<ThingDef>.AllDefsListForReading;
            for (int i = 0; i < allDefs.Count; i++)
            {
                ThingDef def = allDefs[i];
                if (def?.statBases == null) continue;
                StatModifier mvMod = def.statBases.Find(m => m.stat == StatDefOf.MarketValue);
                if (mvMod != null && mvMod.value > 0f)
                {
                    OriginalExplicitMarketValues[def] = mvMod.value;
                }
            }
        }

        public static void ApplyOrRestoreFromSettings()
        {
            CaptureOriginalValuesOnce();
            ClearDynamicCache();

            var settings = FairLivingTradeMod.Settings;
            bool enable = settings == null || settings.enableStatRevaluation;

            // Always restore exact vanilla values first so toggling individual categories is 100% deterministic
            foreach (var kv in OriginalExplicitMarketValues)
            {
                SetBaseMarketValue(kv.Key, kv.Value);
            }

            if (!enable)
            {
                currentlyApplied = false;
                return;
            }

            int revaluedCount = 0;
            var allDefs = DefDatabase<ThingDef>.AllDefsListForReading;
            for (int i = 0; i < allDefs.Count; i++)
            {
                ThingDef def = allDefs[i];
                if (def == null || def == ThingDefOf.Silver) continue;
                if (def.race != null && def.race.Humanlike) continue;
                if (!OriginalExplicitMarketValues.TryGetValue(def, out float origMv) || origMv <= 0f) continue;

                float? targetMv = ComputeExplicitTargetMarketValue(def, origMv, settings);
                if (targetMv.HasValue && Mathf.Abs(targetMv.Value - origMv) > 0.05f)
                {
                    float rounded = RoundPrice(targetMv.Value);
                    SetBaseMarketValue(def, rounded);
                    revaluedCount++;
                }
            }

            currentlyApplied = true;
            Log.Message($"[Fair & Living Trade] Stat-based revaluation active: calibrated {revaluedCount} base item/animal definitions (plus dynamic combat/armor/bionic/art scoring for all crafted & modded gear).");
        }

        private static void SetBaseMarketValue(ThingDef def, float val)
        {
            if (def?.statBases == null) return;
            for (int i = 0; i < def.statBases.Count; i++)
            {
                if (def.statBases[i].stat == StatDefOf.MarketValue)
                {
                    def.statBases[i].value = val;
                    return;
                }
            }
        }

        private static float? ComputeExplicitTargetMarketValue(ThingDef def, float origMv, TradeEconomySettings settings)
        {
            string dn = def.defName ?? "";

            // 1. Curated core/DLC calibration anchors (only if relevant category is enabled)
            if (CuratedBaseValues.TryGetValue(dn, out float curated))
            {
                if (def.IsMedicine && !settings.revalueMedicineAndDrugs) return null;
                if (def.IsDrug && !settings.revalueMedicineAndDrugs) return null;
                if (IsOrganOrImplant(def) && !settings.revalueOrgansAndBionics) return null;
                if (!def.IsMedicine && !def.IsDrug && !IsOrganOrImplant(def) && !settings.revalueResourcesAndTextiles) return null;
                return curated;
            }

            // 2. Dynamic Textile & Leather Re-Valuation (Vanilla + ALL Modded Fabrics/Leathers!)
            //    Priced directly by real Sharp Armor, Blunt Armor, and Cold/Heat Insulation!
            if (settings.revalueResourcesAndTextiles && def.IsStuff && def.stuffProps?.categories != null &&
                (def.stuffProps.categories.Contains(StuffCategoryDefOf.Fabric) ||
                 def.stuffProps.categories.Contains(StuffCategoryDefOf.Leathery)))
            {
                float armSharp = def.GetStatValueAbstract(StatDefOf.StuffPower_Armor_Sharp);
                float armBlunt = def.GetStatValueAbstract(StatDefOf.StuffPower_Armor_Blunt);
                float insCold  = def.GetStatValueAbstract(StatDefOf.StuffPower_Insulation_Cold);
                float insHeat  = def.GetStatValueAbstract(StatDefOf.StuffPower_Insulation_Heat);

                // Benchmark: Cloth (0.36 sharp, 18 cold -> ~$1.5), Devilstrand (1.40 sharp -> ~$8.0),
                // Hyperweave (2.00 sharp -> ~$14.0), Thrumbofur (2.08 sharp, 34 cold -> ~$18.5)
                float armorScore = Mathf.Pow(Mathf.Max(0.25f, armSharp), 1.85f) * 3.1f + armBlunt * 1.4f;
                float insScore   = Mathf.Max(0f, (insCold + insHeat - 32f) * 0.08f);
                float computed   = Mathf.Clamp(0.85f + armorScore + insScore, 1.2f, 28f);

                // Blend 65% real stat score + 35% original designer intent so exotic modded textiles stay grounded
                return Mathf.Lerp(origMv, computed, 0.65f);
            }

            // 3. Dynamic Modded Medicine Re-Valuation (by MedicalPotency & TechLevel!)
            if (settings.revalueMedicineAndDrugs && def.IsMedicine)
            {
                float potency = def.GetStatValueAbstract(StatDefOf.MedicalPotency);
                if (potency > 0.1f)
                {
                    float techMult = def.techLevel >= TechLevel.Ultra ? 1.45f
                                   : (def.techLevel >= TechLevel.Spacer ? 1.25f
                                   : (def.techLevel >= TechLevel.Industrial ? 1.10f : 0.90f));
                    float computed = Mathf.Pow(potency, 2.05f) * 38f * techMult;
                    return Mathf.Clamp(Mathf.Lerp(origMv, computed, 0.70f), 8f, 350f);
                }
            }

            // 4. Dynamic Modded Natural Organs & Uncraftable Implants (by BodyPart Efficiency!)
            if (settings.revalueOrgansAndBionics && IsOrganOrImplant(def))
            {
                bool isNatural = def.thingCategories != null && def.thingCategories.Exists(c => c.defName == "BodyPartsNatural");
                if (isNatural)
                {
                    // Prevent prisoner organ-farming exploit on vanilla & modded natural organs
                    return Mathf.Clamp(origMv * 0.48f, 200f, 700f);
                }
                if (def.techLevel >= TechLevel.Archotech)
                {
                    return Mathf.Clamp(origMv * 1.50f, 2500f, 8000f);
                }
            }

            // 5. Dynamic Animal Valuation (Vanilla + ALL Modded Animals — Combat + BodySize/Pack + Resource Production!)
            if (settings.revalueAnimals && def.race != null && def.race.Animal)
            {
                float bodySize = Mathf.Max(0.15f, def.race.baseBodySize);
                float combatDps = EstimateMeleeToolsDps(def.tools, out _);
                float armSharp = def.GetStatValueAbstract(StatDefOf.ArmorRating_Sharp);

                bool isPack = def.race.packAnimal;
                bool producesMilk = def.HasComp(typeof(CompMilkable));
                bool producesWool = def.HasComp(typeof(CompShearable));
                bool producesEggs = def.HasComp(typeof(CompEggLayer));
                bool producesSpecial = def.comps != null && def.comps.Exists(c =>
                    c != null && c.compClass != null &&
                    (c.compClass.Name.IndexOf("HasGatherable", StringComparison.OrdinalIgnoreCase) >= 0 ||
                     c.compClass.Name.IndexOf("Chemfuel", StringComparison.OrdinalIgnoreCase) >= 0));

                float utilityMult = 1.00f;
                if (isPack) utilityMult += 0.16f;
                if (producesMilk) utilityMult += 0.14f;
                if (producesWool) utilityMult += 0.12f;
                if (producesEggs) utilityMult += 0.08f;
                if (producesSpecial) utilityMult += 0.45f; // Boomalope chemfuel & modded resource animals!
                if (def.race.baseBodySize >= 1.5f && def.GetStatValueAbstract(StatDefOf.MoveSpeed) >= 5.2f)
                    utilityMult += 0.18f; // Fast caravan mounts (Horses!)
                if (combatDps >= 9f)
                    utilityMult += Mathf.Clamp((combatDps - 8f) * 0.025f, 0f, 0.30f);
                if (armSharp >= 0.35f)
                    utilityMult += 0.12f;

                utilityMult = Mathf.Clamp(utilityMult, 0.90f, 1.70f);
                if (Mathf.Abs(utilityMult - 1f) > 0.03f)
                {
                    return Mathf.Clamp(origMv * utilityMult, 25f, 9000f);
                }
            }

            return null;
        }

        private static bool IsOrganOrImplant(ThingDef def)
        {
            if (def?.thingCategories == null) return false;
            for (int i = 0; i < def.thingCategories.Count; i++)
            {
                string cn = def.thingCategories[i]?.defName ?? "";
                if (cn.StartsWith("BodyParts", StringComparison.OrdinalIgnoreCase)) return true;
            }
            return false;
        }

        /// <summary>
        /// Dynamic performance-based MarketValue multiplier for Weapons, Armor/Apparel, Bionics, and Art
        /// evaluated directly from each item's real combat DPS, armor protection, efficiency, and wealth balance.
        /// Cached per (ThingDef, StuffDef) for O(1) zero-allocation runtime performance!
        /// </summary>
        public static bool TryGetDynamicStatMultiplier(StatRequest req, out float mult, out string reason)
        {
            mult = 1f;
            reason = null;

            var settings = FairLivingTradeMod.Settings;
            if (settings == null || !settings.enableStatRevaluation || !currentlyApplied) return false;
            if (insideStatEval) return false;

            ThingDef def = req.Def as ThingDef;
            if (def == null || def == ThingDefOf.Silver) return false;
            if (def.race != null) return false; // Animals & pawns handled via explicit base or vanilla

            // Only apply dynamic performance scoring to crafted/equippable gear & art (not raw explicit resources)
            bool isWeapon = def.IsWeapon && !OriginalExplicitMarketValues.ContainsKey(def);
            bool isApparel = def.IsApparel && !OriginalExplicitMarketValues.ContainsKey(def);
            bool isArt = def.thingCategories != null && def.thingCategories.Exists(c => c.defName == "BuildingsArt");
            bool isCraftedBionic = IsOrganOrImplant(def) && !OriginalExplicitMarketValues.ContainsKey(def);

            if (!isWeapon && !isApparel && !isArt && !isCraftedBionic) return false;

            if (isWeapon && !settings.revalueWeaponsAndArmor) return false;
            if (isApparel && !settings.revalueWeaponsAndArmor) return false;
            if (isArt && !settings.revalueArtWealth) return false;
            if (isCraftedBionic && !settings.revalueOrgansAndBionics) return false;

            ThingDef stuff = req.StuffDef;
            long cacheKey = ((long)def.shortHash << 32) | (uint)(stuff?.shortHash ?? 0);
            if (DynamicCache.TryGetValue(cacheKey, out CachedDynamicEval cached))
            {
                mult = cached.Multiplier;
                reason = cached.Reason;
                return Mathf.Abs(mult - 1f) > 0.015f;
            }

            insideStatEval = true;
            try
            {
                CachedDynamicEval eval = ComputeDynamicEval(def, stuff, isWeapon, isApparel, isArt, isCraftedBionic);
                DynamicCache[cacheKey] = eval;
                mult = eval.Multiplier;
                reason = eval.Reason;
                return Mathf.Abs(mult - 1f) > 0.015f;
            }
            finally
            {
                insideStatEval = false;
            }
        }

        private static CachedDynamicEval ComputeDynamicEval(ThingDef def, ThingDef stuff, bool isWeapon, bool isApparel, bool isArt, bool isCraftedBionic)
        {
            // 1. ART & SCULPTURES (Wealth-Sanity Balance: 0.80x so marble statues don't dwarf Archotech gear)
            if (isArt)
            {
                return new CachedDynamicEval { Multiplier = 0.80f, Reason = "Art wealth sanity balance" };
            }

            // 2. CRAFTED BIONICS & PROSTHETICS (Efficiency premium for high-tech implants!)
            if (isCraftedBionic)
            {
                float effMult = def.techLevel >= TechLevel.Spacer ? 1.18f
                              : (def.techLevel >= TechLevel.Industrial ? 1.06f : 1.00f);
                return new CachedDynamicEval { Multiplier = effMult, Reason = "Bionic efficiency valuation" };
            }

            // 3. WEAPONS (Real Combat Lethality: Ranged Burst DPS + AP + Range OR Melee DPS + AP!)
            if (isWeapon)
            {
                if (def.IsRangedWeapon)
                {
                    float score = EvaluateRangedCombatScore(def);
                    // Benchmark: Revolver ~0.90x, Pump Shotgun ~1.05x, Chain Shotgun ~1.22x,
                    // Assault Rifle ~1.24x, Sniper Rifle ~1.22x, Charge Rifle ~1.30x, Minigun ~1.34x
                    float mult = Mathf.Clamp(0.84f + score * 0.44f, 0.85f, 1.48f);
                    return new CachedDynamicEval { Multiplier = mult, Reason = "Ranged combat DPS & AP valuation" };
                }
                else
                {
                    float dps = EstimateMeleeToolsDps(def.tools, out float avgAp);
                    float stuffDmg = stuff != null ? stuff.GetStatValueAbstract(StatDefOf.SharpDamageMultiplier) : 1f;
                    float effDps = dps * Mathf.Clamp(stuffDmg, 0.7f, 1.5f);
                    // Benchmark: Wood Club (~5 DPS -> 0.88x), Steel Longsword (~12 DPS -> 1.14x), Monosword/Zeushammer (~22+ DPS, high AP -> 1.40x)
                    float mult = Mathf.Clamp(0.78f + (effDps / 34f) + avgAp * 0.28f, 0.84f, 1.48f);
                    return new CachedDynamicEval { Multiplier = mult, Reason = "Melee DPS & AP valuation" };
                }
            }

            // 4. ARMOR & APPAREL (Real Sharp/Blunt/Heat Armor Rating + Coverage + Stat Utility!)
            if (isApparel)
            {
                float armSharp = def.GetStatValueAbstract(StatDefOf.ArmorRating_Sharp, stuff);
                float armBlunt = def.GetStatValueAbstract(StatDefOf.ArmorRating_Blunt, stuff);
                float armHeat  = def.GetStatValueAbstract(StatDefOf.ArmorRating_Heat, stuff);

                int coverage = def.apparel?.bodyPartGroups?.Count ?? 1;
                float protScore = armSharp * 0.82f + armBlunt * 0.42f + armHeat * 0.18f;

                float mult = 1.00f;
                if (protScore >= 0.45f)
                {
                    // Fixes Flak Vest (1.00 sharp! -> ~1.40x) vs Flak Jacket (0.55 sharp -> ~1.08x),
                    // and scales Recon / Marine / Cataphract fairly by real ballistic protection!
                    float covFactor = Mathf.Clamp(0.85f + coverage * 0.08f, 0.90f, 1.25f);
                    mult = Mathf.Clamp(0.82f + protScore * 0.52f * covFactor, 0.95f, 1.50f);
                    return new CachedDynamicEval { Multiplier = mult, Reason = "Armor protection valuation" };
                }

                // Utility / stat-boosting apparel (e.g. helmets/cloaks/belts with combat or work stat offsets)
                if (def.equippedStatOffsets != null && def.equippedStatOffsets.Count >= 2)
                {
                    return new CachedDynamicEval { Multiplier = 1.12f, Reason = "Apparel stat utility valuation" };
                }
            }

            return new CachedDynamicEval { Multiplier = 1f, Reason = null };
        }

        private static float EvaluateRangedCombatScore(ThingDef def)
        {
            if (def?.Verbs == null || def.Verbs.Count == 0) return 0.25f;
            VerbProperties v = def.Verbs[0];
            if (v == null) return 0.25f;

            ThingDef proj = v.defaultProjectile;
            float dmg = proj?.projectile != null ? proj.projectile.GetDamageAmount((Thing)null) : 10f;
            float ap  = proj?.projectile != null ? proj.projectile.GetArmorPenetration((Thing)null) : 0.15f;
            int burst = Mathf.Max(1, v.burstShotCount);
            float burstTime = (burst - 1) * (v.ticksBetweenBurstShots / 60f);
            float cooldown = def.GetStatValueAbstract(StatDefOf.RangedWeapon_Cooldown);
            float cycle = Mathf.Max(0.45f, v.warmupTime + cooldown + burstTime);

            float dps = (dmg * burst) / cycle;
            float rangeScore = Mathf.Clamp(v.range / 45f, 0.15f, 1.0f);
            float dpsScore = Mathf.Clamp(dps / 20f, 0.10f, 1.25f);
            float apScore = Mathf.Clamp(ap / 0.55f, 0.10f, 1.0f);

            return dpsScore * 0.58f + apScore * 0.24f + rangeScore * 0.18f;
        }

        private static float EstimateMeleeToolsDps(List<Tool> tools, out float avgAp)
        {
            avgAp = 0.12f;
            if (tools == null || tools.Count == 0) return 4f;
            float bestDps = 0f;
            float apSum = 0f;
            int apCnt = 0;
            for (int i = 0; i < tools.Count; i++)
            {
                Tool t = tools[i];
                if (t == null || t.cooldownTime <= 0.05f) continue;
                float dps = t.power / t.cooldownTime;
                if (dps > bestDps) bestDps = dps;
                if (t.armorPenetration > 0f) { apSum += t.armorPenetration; apCnt++; }
            }
            if (apCnt > 0) avgAp = apSum / apCnt;
            return bestDps;
        }

        private static float RoundPrice(float v)
        {
            if (v >= 100f) return Mathf.Round(v / 5f) * 5f;
            if (v >= 20f)  return Mathf.Round(v);
            return Mathf.Round(v * 10f) / 10f;
        }

        public static string BuildDebugPriceReport()
        {
            string[] sampleDefs =
            {
                "Steel", "Plasteel", "Uranium", "Gold", "Jade", "Chemfuel", "Neutroamine",
                "ComponentIndustrial", "ComponentSpacer",
                "Cloth", "Synthread", "DevilstrandCloth", "Hyperweave", "Leather_Thrumbo",
                "MedicineHerbal", "MedicineIndustrial", "MedicineUltratech",
                "Flake", "Yayo", "WakeUp", "GoJuice", "Luciferium",
                "Gun_Revolver", "Gun_AssaultRifle", "Gun_ChargeRifle", "Gun_DoomsdayRocket",
                "Apparel_FlakVest", "Apparel_FlakJacket", "Apparel_PowerArmor", "Apparel_PsychicShockLance",
                "Lung", "Heart", "BionicArm", "ArchotechArm", "Boomalope", "Horse", "Thrumbo"
            };

            var sb = new System.Text.StringBuilder();
            sb.AppendLine("[Fair & Living Trade] === Re-Valued Item MarketValue Report ===");
            for (int i = 0; i < sampleDefs.Length; i++)
            {
                ThingDef d = DefDatabase<ThingDef>.GetNamedSilentFail(sampleDefs[i]);
                if (d == null) continue;
                ThingDef stuff = d.MadeFromStuff ? GenStuff.DefaultStuffFor(d) : null;
                float cur = d.GetStatValueAbstract(StatDefOf.MarketValue, stuff);
                string origStr = OriginalExplicitMarketValues.TryGetValue(d, out float orig) ? $" (vanilla ${orig:F1})" : "";
                sb.AppendLine($"  {d.defName,-30} -> ${cur:F1}{origStr}");
            }
            return sb.ToString();
        }
    }
}
