using UnityEngine;
using Verse;

namespace KaansLivingSkills
{
    public class LivingSkillsSettings : ModSettings
    {
        public bool enableMuscleMemory = true;
        public float decayMultiplier = 0.40f;
        public float relearnMultiplier = 3.0f;
        public int maxRustDropBelowPeak = 3;

        public bool enableSpecializations = true;
        public bool allowFreeRespec = false;

        public bool enableMentorship = true;
        public float mentorshipBonusFraction = 0.35f;

        public bool enableFlowState = true;
        public bool enableRimTalkIntegration = true;
        public bool showUnlockToasts = true;

        public override void ExposeData()
        {
            base.ExposeData();
            Scribe_Values.Look(ref enableMuscleMemory, "enableMuscleMemory", true);
            Scribe_Values.Look(ref decayMultiplier, "decayMultiplier", 0.40f);
            Scribe_Values.Look(ref relearnMultiplier, "relearnMultiplier", 3.0f);
            Scribe_Values.Look(ref maxRustDropBelowPeak, "maxRustDropBelowPeak", 3);
            Scribe_Values.Look(ref enableSpecializations, "enableSpecializations", true);
            Scribe_Values.Look(ref allowFreeRespec, "allowFreeRespec", false);
            Scribe_Values.Look(ref enableMentorship, "enableMentorship", true);
            Scribe_Values.Look(ref mentorshipBonusFraction, "mentorshipBonusFraction", 0.35f);
            Scribe_Values.Look(ref enableFlowState, "enableFlowState", true);
            Scribe_Values.Look(ref enableRimTalkIntegration, "enableRimTalkIntegration", true);
            Scribe_Values.Look(ref showUnlockToasts, "showUnlockToasts", true);
        }

        public void ResetToDefaults()
        {
            enableMuscleMemory = true;
            decayMultiplier = 0.40f;
            relearnMultiplier = 3.0f;
            maxRustDropBelowPeak = 3;
            enableSpecializations = true;
            allowFreeRespec = false;
            enableMentorship = true;
            mentorshipBonusFraction = 0.35f;
            enableFlowState = true;
            enableRimTalkIntegration = true;
            showUnlockToasts = true;
        }
    }

    public class LivingSkillsMod : Mod
    {
        public static LivingSkillsSettings Settings { get; private set; }

        public LivingSkillsMod(ModContentPack content) : base(content)
        {
            Settings = GetSettings<LivingSkillsSettings>();
        }

        public override string SettingsCategory() => "LS_SettingsTitle".Translate();

        public override void DoSettingsWindowContents(Rect inRect)
        {
            Listing_Standard list = new Listing_Standard();
            list.Begin(inRect);

            list.CheckboxLabeled("LS_EnableMuscleMemory".Translate(), ref Settings.enableMuscleMemory, "LS_EnableMuscleMemoryDesc".Translate());
            if (Settings.enableMuscleMemory)
            {
                list.Label("LS_DecayMultiplier".Translate(Settings.decayMultiplier.ToString("F2")));
                Settings.decayMultiplier = Mathf.Round(list.Slider(Settings.decayMultiplier, 0f, 1.0f) * 20f) / 20f;

                list.Label("LS_RelearnMultiplier".Translate(Settings.relearnMultiplier.ToString("F1")));
                Settings.relearnMultiplier = Mathf.Round(list.Slider(Settings.relearnMultiplier, 1.5f, 5.0f) * 2f) / 2f;

                list.Label("LS_RustFloorDrop".Translate(Settings.maxRustDropBelowPeak));
                Settings.maxRustDropBelowPeak = Mathf.RoundToInt(list.Slider(Settings.maxRustDropBelowPeak, 0f, 6f));
            }

            list.GapLine();
            list.CheckboxLabeled("LS_EnableSpecs".Translate(), ref Settings.enableSpecializations, "LS_EnableSpecsDesc".Translate());
            if (Settings.enableSpecializations)
            {
                list.CheckboxLabeled("LS_AllowFreeRespec".Translate(), ref Settings.allowFreeRespec, "LS_AllowFreeRespecDesc".Translate());
            }

            list.GapLine();
            list.CheckboxLabeled("LS_EnableMentorship".Translate(), ref Settings.enableMentorship, "LS_EnableMentorshipDesc".Translate());
            if (Settings.enableMentorship)
            {
                list.Label("LS_MentorshipBonus".Translate(Mathf.RoundToInt(Settings.mentorshipBonusFraction * 100f)));
                Settings.mentorshipBonusFraction = Mathf.Round(list.Slider(Settings.mentorshipBonusFraction, 0.15f, 0.75f) * 20f) / 20f;
            }

            list.GapLine();
            list.CheckboxLabeled("LS_EnableFlowState".Translate(), ref Settings.enableFlowState, "LS_EnableFlowStateDesc".Translate());
            list.CheckboxLabeled("LS_EnableRimTalk".Translate(), ref Settings.enableRimTalkIntegration, "LS_EnableRimTalkDesc".Translate());
            list.CheckboxLabeled("LS_ShowUnlockToasts".Translate(), ref Settings.showUnlockToasts, "LS_ShowUnlockToastsDesc".Translate());

            list.Gap();
            if (list.ButtonText("LS_ResetDefaults".Translate(), widthPct: 0.30f))
            {
                Settings.ResetToDefaults();
            }

            list.End();
            base.DoSettingsWindowContents(inRect);
        }
    }
}
