using UnityEngine;
using Verse;

namespace GymExpansion
{
    public class GymExpansionSettings : ModSettings
    {
        public float changeSpeedMultiplier = 1.0f;
        public bool enableDynamicBodyType = true;
        public bool enableVisualHeightScale = true;
        public float heightScaleStrength = 1.0f;
        public bool enableStatEffects = true;
        public bool enableHungerScaling = true;
        public bool enableHeavyLaborGains = true;
        public bool showInspectSummary = true;
        public bool allowPrisonerGymUse = true;
        public bool enableRimTalkIntegration = true;
        public bool allowGuestGymUse = true;
        public float guestGymPassFee = 10f;

        public override void ExposeData()
        {
            base.ExposeData();
            Scribe_Values.Look(ref changeSpeedMultiplier, "changeSpeedMultiplier", 1.0f);
            Scribe_Values.Look(ref enableDynamicBodyType, "enableDynamicBodyType", true);
            Scribe_Values.Look(ref enableVisualHeightScale, "enableVisualHeightScale", true);
            Scribe_Values.Look(ref heightScaleStrength, "heightScaleStrength", 1.0f);
            Scribe_Values.Look(ref enableStatEffects, "enableStatEffects", true);
            Scribe_Values.Look(ref enableHungerScaling, "enableHungerScaling", true);
            Scribe_Values.Look(ref enableHeavyLaborGains, "enableHeavyLaborGains", true);
            Scribe_Values.Look(ref showInspectSummary, "showInspectSummary", true);
            Scribe_Values.Look(ref allowPrisonerGymUse, "allowPrisonerGymUse", true);
            Scribe_Values.Look(ref enableRimTalkIntegration, "enableRimTalkIntegration", true);
            Scribe_Values.Look(ref allowGuestGymUse, "allowGuestGymUse", true);
            Scribe_Values.Look(ref guestGymPassFee, "guestGymPassFee", 10f);
        }
    }

    public class GymExpansionMod : Mod
    {
        public static GymExpansionSettings Settings { get; private set; }

        public GymExpansionMod(ModContentPack content) : base(content)
        {
            Settings = GetSettings<GymExpansionSettings>();
        }

        public override string SettingsCategory()
        {
            return "GymExp_SettingsTitle".Translate();
        }

        public override void DoSettingsWindowContents(Rect inRect)
        {
            var listing = new Listing_Standard();
            listing.Begin(inRect);

            listing.Label("GymExp_SettingChangeSpeed".Translate(Settings.changeSpeedMultiplier.ToString("F2")));
            Settings.changeSpeedMultiplier = listing.Slider(Settings.changeSpeedMultiplier, 0.25f, 5.0f);
            listing.Gap(6f);

            listing.CheckboxLabeled(
                "GymExp_SettingDynamicBodyType".Translate(),
                ref Settings.enableDynamicBodyType,
                "GymExp_SettingDynamicBodyTypeDesc".Translate());

            listing.CheckboxLabeled(
                "GymExp_SettingVisualHeight".Translate(),
                ref Settings.enableVisualHeightScale,
                "GymExp_SettingVisualHeightDesc".Translate());

            if (Settings.enableVisualHeightScale)
            {
                listing.Label("GymExp_SettingHeightStrength".Translate(Settings.heightScaleStrength.ToString("F2")));
                Settings.heightScaleStrength = listing.Slider(Settings.heightScaleStrength, 0.25f, 2.0f);
            }

            listing.Gap(6f);

            listing.CheckboxLabeled(
                "GymExp_SettingStatEffects".Translate(),
                ref Settings.enableStatEffects,
                "GymExp_SettingStatEffectsDesc".Translate());

            listing.CheckboxLabeled(
                "GymExp_SettingHungerScaling".Translate(),
                ref Settings.enableHungerScaling,
                "GymExp_SettingHungerScalingDesc".Translate());

            listing.CheckboxLabeled(
                "GymExp_SettingHeavyLabor".Translate(),
                ref Settings.enableHeavyLaborGains,
                "GymExp_SettingHeavyLaborDesc".Translate());

            listing.CheckboxLabeled(
                "GymExp_SettingInspectSummary".Translate(),
                ref Settings.showInspectSummary,
                "GymExp_SettingInspectSummaryDesc".Translate());

            listing.CheckboxLabeled(
                "GymExp_SettingPrisonerGym".Translate(),
                ref Settings.allowPrisonerGymUse,
                "GymExp_SettingPrisonerGymDesc".Translate());

            listing.CheckboxLabeled(
                "GymExp_SettingRimTalk".Translate(),
                ref Settings.enableRimTalkIntegration,
                "GymExp_SettingRimTalkDesc".Translate());

            listing.CheckboxLabeled(
                "GymExp_SettingGuestGym".Translate(),
                ref Settings.allowGuestGymUse,
                "GymExp_SettingGuestGymDesc".Translate());

            if (Settings.allowGuestGymUse)
            {
                listing.Label("GymExp_SettingGuestFee".Translate(Mathf.RoundToInt(Settings.guestGymPassFee)));
                Settings.guestGymPassFee = Mathf.Round(listing.Slider(Settings.guestGymPassFee, 0f, 50f));
            }

            listing.Gap(12f);
            if (listing.ButtonText("GymExp_SettingReset".Translate()))
            {
                Settings.changeSpeedMultiplier = 1.0f;
                Settings.enableDynamicBodyType = true;
                Settings.enableVisualHeightScale = true;
                Settings.heightScaleStrength = 1.0f;
                Settings.enableStatEffects = true;
                Settings.enableHungerScaling = true;
                Settings.enableHeavyLaborGains = true;
                Settings.showInspectSummary = true;
                Settings.allowPrisonerGymUse = true;
                Settings.enableRimTalkIntegration = true;
                Settings.allowGuestGymUse = true;
                Settings.guestGymPassFee = 10f;
            }

            listing.End();
            base.DoSettingsWindowContents(inRect);
        }
    }
}
