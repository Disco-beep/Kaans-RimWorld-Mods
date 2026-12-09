using System;
using System.Text;
using RimWorld;
using UnityEngine;
using Verse;

namespace FairLivingTrade
{
    public enum MarketCategory
    {
        Weapons,
        Apparel,
        ArtFurniture,
        Drugs,
        Medicine,
        Food,
        Textiles,
        RawMaterials,
        ComponentsTech,
        AnimalsMisc
    }

    public struct TradeAdjustmentReport
    {
        public float BuyMultiplier;
        public float SellMultiplier;

        public float BaseBuyRatio;
        public float BaseSellRatio;
        public float WeaponSellMult;
        public bool WeaponIsCrafted;
        public float GoodwillBuyMult;
        public float GoodwillSellMult;
        public float TechMarketMult;
        public float SupplyDemandMult;
        public float WorldEventMult;
        public string WorldEventLabel;
        public MarketCategory Category;
    }

    public static class MarketCategoryUtility
    {
        public static MarketCategory Classify(Thing thing)
        {
            if (thing == null) return MarketCategory.AnimalsMisc;
            if (thing is Pawn) return MarketCategory.AnimalsMisc;
            ThingDef def = thing.GetInnerIfMinified()?.def ?? thing.def;
            if (def == null) return MarketCategory.AnimalsMisc;

            if (def.IsWeapon) return MarketCategory.Weapons;
            if (def.IsApparel) return MarketCategory.Apparel;
            if (def.IsMedicine) return MarketCategory.Medicine;
            if (def.IsDrug) return MarketCategory.Drugs;

            if (def.IsNutritionGivingIngestible && !def.IsDrug)
                return MarketCategory.Food;

            if (def.IsStuff)
            {
                if (def.stuffProps?.categories != null)
                {
                    if (def.stuffProps.categories.Contains(StuffCategoryDefOf.Fabric) ||
                        def.stuffProps.categories.Contains(StuffCategoryDefOf.Leathery))
                        return MarketCategory.Textiles;
                }
                return MarketCategory.RawMaterials;
            }

            if (def.thingCategories != null)
            {
                for (int i = 0; i < def.thingCategories.Count; i++)
                {
                    string cn = def.thingCategories[i]?.defName ?? "";
                    if (cn == "BuildingsArt" || cn == "BuildingsFurniture" || cn == "BuildingsJoy")
                        return MarketCategory.ArtFurniture;
                    if (cn == "BodyParts" || cn == "BodyPartsBionic" || cn == "BodyPartsProsthetic" || cn == "BodyPartsUltratech" || cn == "Manufactured")
                        return MarketCategory.ComponentsTech;
                    if (cn == "Medicine") return MarketCategory.Medicine;
                    if (cn == "Drugs") return MarketCategory.Drugs;
                    if (cn == "Textiles" || cn == "Leathers" || cn == "Wools") return MarketCategory.Textiles;
                    if (cn == "ResourcesRaw" || cn == "StoneBlocks") return MarketCategory.RawMaterials;
                    if (cn == "Foods" || cn == "FoodMeals" || cn == "FoodRaw" || cn == "MeatRaw" || cn == "PlantFoodRaw")
                        return MarketCategory.Food;
                }
            }

            if (def.Minifiable || def.category == ThingCategory.Building)
                return MarketCategory.ArtFurniture;

            if (def.defName != null && (def.defName.IndexOf("Component", StringComparison.OrdinalIgnoreCase) >= 0 ||
                                        def.defName.IndexOf("Neutroamine", StringComparison.OrdinalIgnoreCase) >= 0 ||
                                        def.defName.IndexOf("Chemfuel", StringComparison.OrdinalIgnoreCase) >= 0 ||
                                        def.defName.IndexOf("Subcore", StringComparison.OrdinalIgnoreCase) >= 0))
                return MarketCategory.ComponentsTech;

            return MarketCategory.AnimalsMisc;
        }

        public static string GetCategoryLabel(MarketCategory cat)
        {
            switch (cat)
            {
                case MarketCategory.Weapons:        return "Weapons";
                case MarketCategory.Apparel:        return "Apparel & Armor";
                case MarketCategory.ArtFurniture:   return "Art & Furniture";
                case MarketCategory.Drugs:          return "Drugs & Stimulants";
                case MarketCategory.Medicine:       return "Medicine";
                case MarketCategory.Food:           return "Food & Provisions";
                case MarketCategory.Textiles:       return "Textiles & Leather";
                case MarketCategory.RawMaterials:   return "Raw Materials";
                case MarketCategory.ComponentsTech: return "Components & High-Tech";
                default:                            return "Livestock & Misc";
            }
        }

        public static float GetTechMarketMultiplier(Faction faction, MarketCategory cat)
        {
            if (faction?.def == null) return 1f;
            TechLevel tech = faction.def.techLevel;

            if (tech <= TechLevel.Neolithic)
            {
                switch (cat)
                {
                    case MarketCategory.Medicine:       return 1.25f;
                    case MarketCategory.ComponentsTech: return 1.20f;
                    case MarketCategory.Weapons:        return 1.18f;
                    case MarketCategory.RawMaterials:   return 1.12f;
                    case MarketCategory.Food:           return 0.85f;
                    case MarketCategory.Textiles:       return 0.86f;
                    case MarketCategory.AnimalsMisc:    return 0.90f;
                    case MarketCategory.ArtFurniture:   return 0.92f;
                    default:                            return 1.00f;
                }
            }

            if (tech == TechLevel.Medieval)
            {
                switch (cat)
                {
                    case MarketCategory.Medicine:       return 1.15f;
                    case MarketCategory.ComponentsTech: return 1.15f;
                    case MarketCategory.Drugs:          return 1.08f;
                    case MarketCategory.Food:           return 0.90f;
                    case MarketCategory.Weapons:        return 0.92f;
                    case MarketCategory.Textiles:       return 0.92f;
                    default:                            return 1.00f;
                }
            }

            if (tech == TechLevel.Industrial)
            {
                switch (cat)
                {
                    case MarketCategory.ArtFurniture:   return 1.08f;
                    case MarketCategory.Apparel:        return 1.05f;
                    case MarketCategory.Drugs:          return 1.05f;
                    case MarketCategory.RawMaterials:   return 0.94f;
                    case MarketCategory.ComponentsTech: return 0.96f;
                    default:                            return 1.00f;
                }
            }

            // Spacer / Ultra / Archotech (e.g. Shattered Empire, Spacer traders)
            switch (cat)
            {
                case MarketCategory.ArtFurniture:   return 1.18f;
                case MarketCategory.Textiles:       return 1.10f;
                case MarketCategory.AnimalsMisc:    return 1.10f;
                case MarketCategory.RawMaterials:   return 0.88f;
                case MarketCategory.ComponentsTech: return 0.90f;
                case MarketCategory.Medicine:       return 0.90f;
                default:                            return 1.00f;
            }
        }

        public static void GetGoodwillMultipliers(Faction faction, out float buyMult, out float sellMult)
        {
            buyMult = 1f;
            sellMult = 1f;
            if (faction == null || faction.IsPlayer || faction.Hidden) return;

            int gw = faction.PlayerGoodwill;
            if (gw > 0)
            {
                float bonus;
                if (gw >= 75)
                {
                    // Allied: +6% to +10% better prices!
                    bonus = 0.06f + Mathf.Clamp01((gw - 75f) / 25f) * 0.04f;
                }
                else
                {
                    // Friendly Neutral: up to +4%
                    bonus = (gw / 75f) * 0.04f;
                }
                buyMult = 1f - bonus;
                sellMult = 1f + bonus;
            }
            else if (gw < -20)
            {
                float penalty = Mathf.Clamp01((-gw - 20f) / 80f) * 0.04f;
                buyMult = 1f + penalty;
                sellMult = 1f - penalty;
            }
        }

        public static float GetWeaponSellAdjustment(Thing thing, TradeEconomySettings settings, out bool isCrafted)
        {
            isCrafted = false;
            if (thing == null || !thing.def.IsWeapon) return 1f;

            float origFactor = thing.GetStatValue(StatDefOf.SellPriceFactor);
            // Only adjust weapons governed by vanilla's low weapon sell penalty (0.20x)
            if (origFactor > 0.35f) return 1f;

            float hpFrac = thing.def.useHitPoints && thing.MaxHitPoints > 0
                ? (float)thing.HitPoints / thing.MaxHitPoints
                : 1f;

            var market = GameComponent_LivingMarket.Current;
            bool playerCrafted = market != null && market.IsPlayerCrafted(thing);

            if (playerCrafted && hpFrac >= 0.85f)
            {
                isCrafted = true;
                float targetFactor = settings.craftedWeaponSellFactor;
                if (thing.TryGetQuality(out QualityCategory qc))
                {
                    switch (qc)
                    {
                        case QualityCategory.Awful:      targetFactor -= 0.12f; break;
                        case QualityCategory.Poor:       targetFactor -= 0.06f; break;
                        case QualityCategory.Normal:     break;
                        case QualityCategory.Good:       targetFactor += 0.03f; break;
                        case QualityCategory.Excellent:  targetFactor += 0.07f; break;
                        case QualityCategory.Masterwork: targetFactor += 0.11f; break;
                        case QualityCategory.Legendary:  targetFactor += 0.15f; break;
                    }
                }
                targetFactor = Mathf.Clamp(targetFactor, 0.32f, 0.92f);
                return targetFactor / Mathf.Max(0.05f, origFactor);
            }
            else
            {
                float targetFactor = settings.lootedWeaponSellFactor;
                if (hpFrac < 0.60f) targetFactor *= 0.65f;
                targetFactor = Mathf.Clamp(targetFactor, 0.08f, 0.65f);
                return targetFactor / Mathf.Max(0.05f, origFactor);
            }
        }

        public static TradeAdjustmentReport Evaluate(Thing thing, ITrader trader)
        {
            var report = new TradeAdjustmentReport
            {
                BuyMultiplier = 1f,
                SellMultiplier = 1f,
                BaseBuyRatio = 1f,
                BaseSellRatio = 1f,
                WeaponSellMult = 1f,
                GoodwillBuyMult = 1f,
                GoodwillSellMult = 1f,
                TechMarketMult = 1f,
                SupplyDemandMult = 1f,
                WorldEventMult = 1f,
                Category = Classify(thing)
            };

            var settings = FairLivingTradeMod.Settings;
            if (settings == null || thing == null) return report;

            // 1. Base global buy/sell spread adjustment (relative to vanilla 1.40x / 0.60x)
            report.BaseBuyRatio = settings.buyPriceFactor / 1.40f;
            report.BaseSellRatio = settings.sellPriceFactor / 0.60f;

            // 2. Colony-Crafted vs Looted Weapon Separation (sell only)
            if (settings.enableCraftedWeaponBonus && thing.def.IsWeapon)
            {
                report.WeaponSellMult = GetWeaponSellAdjustment(thing, settings, out report.WeaponIsCrafted);
            }

            // 3. Faction Goodwill Bonus
            Faction faction = trader?.Faction;
            if (settings.enableGoodwillBonus && faction != null)
            {
                GetGoodwillMultipliers(faction, out report.GoodwillBuyMult, out report.GoodwillSellMult);
            }

            // 4. Faction Tech-Level Market Pricing (symmetric on buy & sell!)
            if (settings.enableTechMarket && faction != null)
            {
                report.TechMarketMult = GetTechMarketMultiplier(faction, report.Category);
            }

            // 5. Dynamic Supply & Demand (symmetric on buy & sell!)
            var market = GameComponent_LivingMarket.Current;
            if (settings.enableSupplyDemand && market != null && faction != null)
            {
                report.SupplyDemandMult = market.GetSupplyDemandMultiplier(faction, report.Category);
            }

            // 6. Active Rimwide World Market Event (symmetric on buy & sell!)
            if (settings.enableWorldEvents && market != null)
            {
                report.WorldEventMult = market.GetWorldEventMultiplier(report.Category, out report.WorldEventLabel);
            }

            float symmetricMarket = report.TechMarketMult * report.SupplyDemandMult * report.WorldEventMult;
            report.BuyMultiplier = report.BaseBuyRatio * report.GoodwillBuyMult * symmetricMarket;
            report.SellMultiplier = report.BaseSellRatio * report.WeaponSellMult * report.GoodwillSellMult * symmetricMarket;
            return report;
        }

        public static string BuildTooltipAppendix(TradeAdjustmentReport r, TradeAction action, Faction faction)
        {
            StringBuilder sb = new StringBuilder();
            bool anyLine = false;

            void AddLine(string text)
            {
                if (!anyLine)
                {
                    sb.AppendLine();
                    sb.AppendLine();
                    sb.AppendLine("--- Fair & Living Trade ---");
                    anyLine = true;
                }
                sb.AppendLine(text);
            }

            if (action == TradeAction.PlayerBuys)
            {
                if (Mathf.Abs(r.BaseBuyRatio - 1f) > 0.005f)
                    AddLine($"Fair Trade buy baseline: x{r.BaseBuyRatio:F2}");
                if (Mathf.Abs(r.GoodwillBuyMult - 1f) > 0.004f)
                    AddLine($"Faction goodwill ({faction?.PlayerGoodwill ?? 0}): {FormatSignedPct(r.GoodwillBuyMult - 1f)}");
            }
            else if (action == TradeAction.PlayerSells)
            {
                if (Mathf.Abs(r.BaseSellRatio - 1f) > 0.005f)
                    AddLine($"Fair Trade sell baseline: x{r.BaseSellRatio:F2}");
                if (Mathf.Abs(r.WeaponSellMult - 1f) > 0.01f)
                {
                    string lbl = r.WeaponIsCrafted ? "Colony-crafted weapon value" : "Looted battlefield weapon";
                    AddLine($"{lbl}: x{r.WeaponSellMult:F2}");
                }
                if (Mathf.Abs(r.GoodwillSellMult - 1f) > 0.004f)
                    AddLine($"Faction goodwill ({faction?.PlayerGoodwill ?? 0}): {FormatSignedPct(r.GoodwillSellMult - 1f)}");
            }

            if (Mathf.Abs(r.TechMarketMult - 1f) > 0.004f && faction?.def != null)
            {
                AddLine($"{faction.def.techLevel} market ({GetCategoryLabel(r.Category)}): {FormatSignedPct(r.TechMarketMult - 1f)}");
            }

            if (Mathf.Abs(r.SupplyDemandMult - 1f) > 0.004f)
            {
                string state = r.SupplyDemandMult < 1f ? "oversupplied" : "high demand";
                AddLine($"Local supply & demand ({state}): {FormatSignedPct(r.SupplyDemandMult - 1f)}");
            }

            if (Mathf.Abs(r.WorldEventMult - 1f) > 0.004f && !string.IsNullOrEmpty(r.WorldEventLabel))
            {
                AddLine($"World market event ({r.WorldEventLabel}): {FormatSignedPct(r.WorldEventMult - 1f)}");
            }

            return anyLine ? sb.ToString().TrimEnd() : string.Empty;
        }

        public static string FormatSignedPct(float delta)
        {
            int pct = Mathf.RoundToInt(delta * 100f);
            return pct >= 0 ? $"+{pct}%" : $"{pct}%";
        }
    }
}
