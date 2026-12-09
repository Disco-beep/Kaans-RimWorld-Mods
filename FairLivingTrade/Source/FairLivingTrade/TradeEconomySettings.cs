using UnityEngine;
using Verse;

namespace FairLivingTrade
{
    public class TradeEconomySettings : ModSettings
    {
        // Module 1: Full Stat-Based Item Re-Valuation (Vanilla + DLCs + Modded Items)
        public bool enableStatRevaluation = true;
        public bool revalueResourcesAndTextiles = true;
        public bool revalueMedicineAndDrugs = true;
        public bool revalueWeaponsAndArmor = true;
        public bool revalueOrgansAndBionics = true;
        public bool revalueAnimals = true;
        public bool revalueArtWealth = true;

        // Module 2: Fair Buy/Sell Spread & Colony-Crafted vs. Looted Weapons
        public float buyPriceFactor = 1.22f;
        public float sellPriceFactor = 0.72f;
        public bool enableCraftedWeaponBonus = true;
        public float craftedWeaponSellFactor = 0.65f;
        public float lootedWeaponSellFactor = 0.25f;

        // Module 3: Faction Goodwill, Tech-Level Markets & Living Supply/Demand
        public bool enableGoodwillBonus = true;
        public bool enableTechMarket = true;
        public bool enableSupplyDemand = true;
        public bool enableWorldEvents = true;
        public bool showTooltipBreakdown = true;

        public override void ExposeData()
        {
            base.ExposeData();
            Scribe_Values.Look(ref enableStatRevaluation, "flt_enableStatReval", true);
            Scribe_Values.Look(ref revalueResourcesAndTextiles, "flt_revalResTex", true);
            Scribe_Values.Look(ref revalueMedicineAndDrugs, "flt_revalMedDrugs", true);
            Scribe_Values.Look(ref revalueWeaponsAndArmor, "flt_revalWeapArm", true);
            Scribe_Values.Look(ref revalueOrgansAndBionics, "flt_revalOrgBio", true);
            Scribe_Values.Look(ref revalueAnimals, "flt_revalAnimals", true);
            Scribe_Values.Look(ref revalueArtWealth, "flt_revalArt", true);

            Scribe_Values.Look(ref buyPriceFactor, "flt_buyPriceFactor", 1.22f);
            Scribe_Values.Look(ref sellPriceFactor, "flt_sellPriceFactor", 0.72f);
            Scribe_Values.Look(ref enableCraftedWeaponBonus, "flt_enableCraftedWeapons", true);
            Scribe_Values.Look(ref craftedWeaponSellFactor, "flt_craftedWeaponFactor", 0.65f);
            Scribe_Values.Look(ref lootedWeaponSellFactor, "flt_lootedWeaponFactor", 0.25f);
            Scribe_Values.Look(ref enableGoodwillBonus, "flt_enableGoodwill", true);
            Scribe_Values.Look(ref enableTechMarket, "flt_enableTechMarket", true);
            Scribe_Values.Look(ref enableSupplyDemand, "flt_enableSupplyDemand", true);
            Scribe_Values.Look(ref enableWorldEvents, "flt_enableWorldEvents", true);
            Scribe_Values.Look(ref showTooltipBreakdown, "flt_showTooltip", true);
        }

        private void EnableAllReval(bool on)
        {
            enableStatRevaluation = on;
            revalueResourcesAndTextiles = on;
            revalueMedicineAndDrugs = on;
            revalueWeaponsAndArmor = on;
            revalueOrgansAndBionics = on;
            revalueAnimals = on;
            revalueArtWealth = on;
        }

        public void ApplyPresetBalanced()
        {
            EnableAllReval(true);
            buyPriceFactor = 1.22f;
            sellPriceFactor = 0.72f;
            enableCraftedWeaponBonus = true;
            craftedWeaponSellFactor = 0.65f;
            lootedWeaponSellFactor = 0.25f;
            enableGoodwillBonus = true;
            enableTechMarket = true;
            enableSupplyDemand = true;
            enableWorldEvents = true;
            showTooltipBreakdown = true;
        }

        public void ApplyPresetCraftsman()
        {
            EnableAllReval(true);
            buyPriceFactor = 1.15f;
            sellPriceFactor = 0.80f;
            enableCraftedWeaponBonus = true;
            craftedWeaponSellFactor = 0.78f;
            lootedWeaponSellFactor = 0.22f;
            enableGoodwillBonus = true;
            enableTechMarket = true;
            enableSupplyDemand = true;
            enableWorldEvents = true;
            showTooltipBreakdown = true;
        }

        public void ApplyPresetHardcore()
        {
            EnableAllReval(true);
            buyPriceFactor = 1.38f;
            sellPriceFactor = 0.58f;
            enableCraftedWeaponBonus = true;
            craftedWeaponSellFactor = 0.48f;
            lootedWeaponSellFactor = 0.16f;
            enableGoodwillBonus = true;
            enableTechMarket = true;
            enableSupplyDemand = true;
            enableWorldEvents = true;
            showTooltipBreakdown = true;
        }

        public void ApplyPresetVanillaPlusMarket()
        {
            EnableAllReval(false);
            buyPriceFactor = 1.40f;
            sellPriceFactor = 0.60f;
            enableCraftedWeaponBonus = false;
            craftedWeaponSellFactor = 0.65f;
            lootedWeaponSellFactor = 0.20f;
            enableGoodwillBonus = true;
            enableTechMarket = true;
            enableSupplyDemand = true;
            enableWorldEvents = true;
            showTooltipBreakdown = true;
        }
    }

    public class FairLivingTradeMod : Mod
    {
        public static TradeEconomySettings Settings { get; private set; }
        private Vector2 scrollPos;

        public FairLivingTradeMod(ModContentPack content) : base(content)
        {
            Settings = GetSettings<TradeEconomySettings>();
        }

        public override string SettingsCategory() => "FLT_SettingsTitle".Translate();

        public override void WriteSettings()
        {
            base.WriteSettings();
            MarketRevaluationEngine.ApplyOrRestoreFromSettings();
        }

        public override void DoSettingsWindowContents(Rect inRect)
        {
            Rect viewRect = new Rect(0f, 0f, inRect.width - 20f, 760f);
            Widgets.BeginScrollView(inRect, ref scrollPos, viewRect);

            Listing_Standard list = new Listing_Standard();
            list.Begin(viewRect);

            // 1. Quick Presets Row
            Text.Font = GameFont.Small;
            list.Label("FLT_PresetsHeader".Translate());
            Rect pRow = list.GetRect(28f);
            float bw = (pRow.width - 18f) / 4f;
            if (Widgets.ButtonText(new Rect(pRow.x, pRow.y, bw, 26f), "FLT_PresetBalanced".Translate()))
            {
                Settings.ApplyPresetBalanced();
                MarketRevaluationEngine.ApplyOrRestoreFromSettings();
            }
            if (Widgets.ButtonText(new Rect(pRow.x + (bw + 6f), pRow.y, bw, 26f), "FLT_PresetCraftsman".Translate()))
            {
                Settings.ApplyPresetCraftsman();
                MarketRevaluationEngine.ApplyOrRestoreFromSettings();
            }
            if (Widgets.ButtonText(new Rect(pRow.x + (bw + 6f) * 2f, pRow.y, bw, 26f), "FLT_PresetHardcore".Translate()))
            {
                Settings.ApplyPresetHardcore();
                MarketRevaluationEngine.ApplyOrRestoreFromSettings();
            }
            if (Widgets.ButtonText(new Rect(pRow.x + (bw + 6f) * 3f, pRow.y, bw, 26f), "FLT_PresetVanillaMarket".Translate()))
            {
                Settings.ApplyPresetVanillaPlusMarket();
                MarketRevaluationEngine.ApplyOrRestoreFromSettings();
            }
            list.GapLine(8f);

            // 2. Full Stat-Based Item Re-Valuation
            list.Label("FLT_RevalHeader".Translate());
            list.CheckboxLabeled("FLT_EnableStatReval".Translate(), ref Settings.enableStatRevaluation, "FLT_EnableStatRevalDesc".Translate());
            if (Settings.enableStatRevaluation)
            {
                list.CheckboxLabeled("FLT_RevalResources".Translate(), ref Settings.revalueResourcesAndTextiles);
                list.CheckboxLabeled("FLT_RevalMedDrugs".Translate(), ref Settings.revalueMedicineAndDrugs);
                list.CheckboxLabeled("FLT_RevalWeaponsArmor".Translate(), ref Settings.revalueWeaponsAndArmor);
                list.CheckboxLabeled("FLT_RevalOrgansBionics".Translate(), ref Settings.revalueOrgansAndBionics);
                list.CheckboxLabeled("FLT_RevalAnimals".Translate(), ref Settings.revalueAnimals);
                list.CheckboxLabeled("FLT_RevalArt".Translate(), ref Settings.revalueArtWealth);
            }
            list.GapLine(8f);

            // 3. Base Buy/Sell Spread
            list.Label("FLT_BaseSpreadHeader".Translate());
            list.Label("FLT_BuyFactor".Translate(Settings.buyPriceFactor.ToString("F2")));
            Settings.buyPriceFactor = Mathf.Round(list.Slider(Settings.buyPriceFactor, 0.90f, 1.80f) * 100f) / 100f;

            list.Label("FLT_SellFactor".Translate(Settings.sellPriceFactor.ToString("F2")));
            Settings.sellPriceFactor = Mathf.Round(list.Slider(Settings.sellPriceFactor, 0.35f, 1.00f) * 100f) / 100f;

            if (Settings.sellPriceFactor > Settings.buyPriceFactor - 0.12f)
                Settings.sellPriceFactor = Mathf.Max(0.35f, Mathf.Round((Settings.buyPriceFactor - 0.12f) * 100f) / 100f);

            list.GapLine(8f);

            // 4. Crafted vs Looted Weapons
            list.Label("FLT_WeaponSectionHeader".Translate());
            list.CheckboxLabeled("FLT_EnableCraftedWeapons".Translate(), ref Settings.enableCraftedWeaponBonus, "FLT_EnableCraftedWeaponsDesc".Translate());
            if (Settings.enableCraftedWeaponBonus)
            {
                list.Label("FLT_CraftedWeaponFactor".Translate(Settings.craftedWeaponSellFactor.ToString("F2")));
                Settings.craftedWeaponSellFactor = Mathf.Round(list.Slider(Settings.craftedWeaponSellFactor, 0.25f, 0.95f) * 100f) / 100f;

                list.Label("FLT_LootedWeaponFactor".Translate(Settings.lootedWeaponSellFactor.ToString("F2")));
                Settings.lootedWeaponSellFactor = Mathf.Round(list.Slider(Settings.lootedWeaponSellFactor, 0.10f, 0.60f) * 100f) / 100f;
            }
            list.GapLine(8f);

            // 5. Living Market Systems
            list.Label("FLT_LivingSectionHeader".Translate());
            list.CheckboxLabeled("FLT_EnableGoodwill".Translate(), ref Settings.enableGoodwillBonus, "FLT_EnableGoodwillDesc".Translate());
            list.CheckboxLabeled("FLT_EnableTechMarket".Translate(), ref Settings.enableTechMarket, "FLT_EnableTechMarketDesc".Translate());
            list.CheckboxLabeled("FLT_EnableSupplyDemand".Translate(), ref Settings.enableSupplyDemand, "FLT_EnableSupplyDemandDesc".Translate());
            list.CheckboxLabeled("FLT_EnableWorldEvents".Translate(), ref Settings.enableWorldEvents, "FLT_EnableWorldEventsDesc".Translate());
            list.CheckboxLabeled("FLT_ShowTooltip".Translate(), ref Settings.showTooltipBreakdown, "FLT_ShowTooltipDesc".Translate());

            list.Gap(8f);
            if (list.ButtonText("FLT_ResetDefaults".Translate(), widthPct: 0.28f))
            {
                Settings.ApplyPresetBalanced();
                MarketRevaluationEngine.ApplyOrRestoreFromSettings();
            }

            list.End();
            Widgets.EndScrollView();
            base.DoSettingsWindowContents(inRect);
        }
    }
}
