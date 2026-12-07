using UnityEngine;
using Verse;

namespace KaansClinicalMedicine
{
    public class ClinicalSettings : ModSettings
    {
        public bool enableCodeBlue = true;
        public bool enableBloodTypes = true;
        public bool enableOrganicDiseases = true;
        public float organicDiseaseMultiplier = 1.0f;
        public bool enableTourniquet = true;
        public bool enableRimTalkIntegration = true;

        public override void ExposeData()
        {
            base.ExposeData();
            Scribe_Values.Look(ref enableCodeBlue, "enableCodeBlue", true);
            Scribe_Values.Look(ref enableBloodTypes, "enableBloodTypes", true);
            Scribe_Values.Look(ref enableOrganicDiseases, "enableOrganicDiseases", true);
            Scribe_Values.Look(ref organicDiseaseMultiplier, "organicDiseaseMultiplier", 1.0f);
            Scribe_Values.Look(ref enableTourniquet, "enableTourniquet", true);
            Scribe_Values.Look(ref enableRimTalkIntegration, "enableRimTalkIntegration", true);
        }

        public void ResetToDefaults()
        {
            enableCodeBlue = true;
            enableBloodTypes = true;
            enableOrganicDiseases = true;
            organicDiseaseMultiplier = 1.0f;
            enableTourniquet = true;
            enableRimTalkIntegration = true;
        }
    }

    public class ClinicalMedicineMod : Mod
    {
        public static ClinicalSettings Settings { get; private set; }

        public ClinicalMedicineMod(ModContentPack content) : base(content)
        {
            Settings = GetSettings<ClinicalSettings>();
        }

        public override string SettingsCategory() => "CM_SettingsTitle".Translate();

        public override void DoSettingsWindowContents(Rect inRect)
        {
            Listing_Standard list = new Listing_Standard();
            list.Begin(inRect);

            list.CheckboxLabeled("CM_EnableCodeBlue".Translate(), ref Settings.enableCodeBlue, "CM_EnableCodeBlueDesc".Translate());
            list.CheckboxLabeled("CM_EnableBloodTypes".Translate(), ref Settings.enableBloodTypes, "CM_EnableBloodTypesDesc".Translate());
            list.CheckboxLabeled("CM_EnableTourniquet".Translate(), ref Settings.enableTourniquet, "CM_EnableTourniquetDesc".Translate());
            list.GapLine();

            list.CheckboxLabeled("CM_EnableOrganicDiseases".Translate(), ref Settings.enableOrganicDiseases, "CM_EnableOrganicDiseasesDesc".Translate());
            if (Settings.enableOrganicDiseases)
            {
                list.Label("CM_OrganicRate".Translate(Settings.organicDiseaseMultiplier.ToString("F2")));
                Settings.organicDiseaseMultiplier = Mathf.Round(list.Slider(Settings.organicDiseaseMultiplier, 0.2f, 2.5f) * 10f) / 10f;
            }
            list.GapLine();

            list.CheckboxLabeled("CM_EnableRimTalk".Translate(), ref Settings.enableRimTalkIntegration, "CM_EnableRimTalkDesc".Translate());
            list.Gap();

            if (list.ButtonText("CM_ResetDefaults".Translate(), widthPct: 0.30f))
            {
                Settings.ResetToDefaults();
            }

            list.End();
            base.DoSettingsWindowContents(inRect);
        }
    }
}
