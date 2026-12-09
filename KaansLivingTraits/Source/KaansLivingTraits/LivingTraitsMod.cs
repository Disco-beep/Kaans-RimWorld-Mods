using UnityEngine;
using Verse;

namespace KaansLivingTraits
{
    public class LivingTraitsSettings : ModSettings
    {
        public float growthSpeedMultiplier = 1.0f;
        public int maxTotalTraits = 5;
        public bool unlimitedTraits = false;
        public float daysToOvercomeIncapability = 12f;
        public bool allowShedBadTraits = true;
        public bool allowOvercomeIncapabilities = true;
        public bool allowNegativeTraitEvolution = false;
        public bool showBreakthroughLetters = true;

        public override void ExposeData()
        {
            base.ExposeData();
            Scribe_Values.Look(ref growthSpeedMultiplier, "lt_growthSpeed", 1.0f);
            Scribe_Values.Look(ref maxTotalTraits, "lt_maxTraits", 5);
            Scribe_Values.Look(ref unlimitedTraits, "lt_unlimitedTraits", false);
            Scribe_Values.Look(ref daysToOvercomeIncapability, "lt_overcomeDays", 12f);
            Scribe_Values.Look(ref allowShedBadTraits, "lt_allowShedBad", true);
            Scribe_Values.Look(ref allowOvercomeIncapabilities, "lt_allowOvercome", true);
            Scribe_Values.Look(ref allowNegativeTraitEvolution, "lt_allowNegative", false);
            Scribe_Values.Look(ref showBreakthroughLetters, "lt_showLetters", true);
        }
    }

    public class LivingTraitsMod : Mod
    {
        public static LivingTraitsSettings Settings;

        public LivingTraitsMod(ModContentPack content) : base(content)
        {
            Settings = GetSettings<LivingTraitsSettings>();
        }

        public override string SettingsCategory() => "LT_SettingsTitle".Translate();

        public override void DoSettingsWindowContents(Rect inRect)
        {
            Listing_Standard list = new Listing_Standard();
            list.Begin(inRect);

            list.Label($"{"LT_GrowthSpeed".Translate()}: {Settings.growthSpeedMultiplier:F2}x");
            Settings.growthSpeedMultiplier = list.Slider(Settings.growthSpeedMultiplier, 0.25f, 4.0f);
            list.Gap(8f);

            list.CheckboxLabeled("LT_UnlimitedTraits".Translate(), ref Settings.unlimitedTraits);
            if (Settings.unlimitedTraits)
            {
                list.Label($"{"LT_MaxTraits".Translate()}: {"LT_UnlimitedValue".Translate()}");
            }
            else
            {
                list.Label($"{"LT_MaxTraits".Translate()}: {Settings.maxTotalTraits}");
                Settings.maxTotalTraits = Mathf.RoundToInt(list.Slider(Settings.maxTotalTraits, 3f, 50f));
            }
            list.Gap(8f);

            list.Label($"{"LT_OvercomeDays".Translate()}: {"LT_DaysUnit".Translate(Settings.daysToOvercomeIncapability.ToString("F0"))}");
            Settings.daysToOvercomeIncapability = Mathf.Round(list.Slider(Settings.daysToOvercomeIncapability, 3f, 30f));
            list.Gap(10f);

            list.CheckboxLabeled("LT_AllowOvercome".Translate(), ref Settings.allowOvercomeIncapabilities);
            list.CheckboxLabeled("LT_AllowShedBad".Translate(), ref Settings.allowShedBadTraits);
            list.CheckboxLabeled("LT_AllowNegative".Translate(), ref Settings.allowNegativeTraitEvolution);
            list.CheckboxLabeled("LT_ShowLetters".Translate(), ref Settings.showBreakthroughLetters);

            list.Gap(12f);
            if (list.ButtonText("LT_ResetDefaults".Translate()))
            {
                Settings.growthSpeedMultiplier = 1.0f;
                Settings.maxTotalTraits = 5;
                Settings.unlimitedTraits = false;
                Settings.daysToOvercomeIncapability = 12f;
                Settings.allowShedBadTraits = true;
                Settings.allowOvercomeIncapabilities = true;
                Settings.allowNegativeTraitEvolution = false;
                Settings.showBreakthroughLetters = true;
            }

            list.End();
        }
    }
}
