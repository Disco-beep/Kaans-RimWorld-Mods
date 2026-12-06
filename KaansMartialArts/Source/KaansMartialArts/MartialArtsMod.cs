using UnityEngine;
using Verse;

namespace KaansMartialArts
{
    public class MartialArtsSettings : ModSettings
    {
        public float trainingSpeedMultiplier = 1.0f;
        public bool enablePassiveCombatBonuses = true;
        public bool enableHeavyweightArmorPen = true;
        public bool enableBluntWeaponSynergy = true;
        public bool enableSharpWeaponSynergy = true;
        public bool enableAutoCastDefault = true;
        public bool showCombatCallouts = true;

        public override void ExposeData()
        {
            base.ExposeData();
            Scribe_Values.Look(ref trainingSpeedMultiplier, "trainingSpeedMultiplier", 1.0f);
            Scribe_Values.Look(ref enablePassiveCombatBonuses, "enablePassiveCombatBonuses", true);
            Scribe_Values.Look(ref enableHeavyweightArmorPen, "enableHeavyweightArmorPen", true);
            Scribe_Values.Look(ref enableBluntWeaponSynergy, "enableBluntWeaponSynergy", true);
            Scribe_Values.Look(ref enableSharpWeaponSynergy, "enableSharpWeaponSynergy", true);
            Scribe_Values.Look(ref enableAutoCastDefault, "enableAutoCastDefault", true);
            Scribe_Values.Look(ref showCombatCallouts, "showCombatCallouts", true);
        }
    }

    public class MartialArtsMod : Mod
    {
        public static MartialArtsSettings Settings { get; private set; }

        public MartialArtsMod(ModContentPack content) : base(content)
        {
            Settings = GetSettings<MartialArtsSettings>();
        }

        public override string SettingsCategory() => "MA_SettingsTitle".Translate();

        public override void DoSettingsWindowContents(Rect inRect)
        {
            var listing = new Listing_Standard();
            listing.Begin(inRect);

            listing.Label("MA_SettingTrainSpeed".Translate(Settings.trainingSpeedMultiplier.ToString("F2")));
            Settings.trainingSpeedMultiplier = listing.Slider(Settings.trainingSpeedMultiplier, 0.25f, 5.0f);
            listing.Gap(6f);

            listing.CheckboxLabeled("MA_SettingPassiveBonuses".Translate(), ref Settings.enablePassiveCombatBonuses, "MA_SettingPassiveBonusesDesc".Translate());
            listing.CheckboxLabeled("MA_SettingHeavyAP".Translate(), ref Settings.enableHeavyweightArmorPen, "MA_SettingHeavyAPDesc".Translate());
            listing.CheckboxLabeled("MA_SettingBluntSynergy".Translate(), ref Settings.enableBluntWeaponSynergy, "MA_SettingBluntSynergyDesc".Translate());
            listing.CheckboxLabeled("MA_SettingSharpSynergy".Translate(), ref Settings.enableSharpWeaponSynergy, "MA_SettingSharpSynergyDesc".Translate());
            listing.CheckboxLabeled("MA_SettingAutoCast".Translate(), ref Settings.enableAutoCastDefault, "MA_SettingAutoCastDesc".Translate());
            listing.CheckboxLabeled("MA_SettingCallouts".Translate(), ref Settings.showCombatCallouts, "MA_SettingCalloutsDesc".Translate());

            listing.Gap(12f);
            if (listing.ButtonText("MA_SettingReset".Translate()))
            {
                Settings.trainingSpeedMultiplier = 1.0f;
                Settings.enablePassiveCombatBonuses = true;
                Settings.enableHeavyweightArmorPen = true;
                Settings.enableBluntWeaponSynergy = true;
                Settings.enableSharpWeaponSynergy = true;
                Settings.enableAutoCastDefault = true;
                Settings.showCombatCallouts = true;
            }

            listing.End();
            base.DoSettingsWindowContents(inRect);
        }
    }
}
