using UnityEngine;
using Verse;

namespace PullUpAChair
{
    public class PullChairSettings : ModSettings
    {
        public bool enableForWorkstations = true;
        public bool enableForDiningTables = true;
        public bool protectDiningChairs = true;
        public bool sameRoomOnly = true;
        public bool allowArmchairs = true;
        public bool showGrabCallout = false;
        public int maxSearchDistance = 12;
        public int minBillWorkAmount = 300;

        public override void ExposeData()
        {
            base.ExposeData();
            Scribe_Values.Look(ref enableForWorkstations, "enableForWorkstations", true);
            Scribe_Values.Look(ref enableForDiningTables, "enableForDiningTables", true);
            Scribe_Values.Look(ref protectDiningChairs, "protectDiningChairs", true);
            Scribe_Values.Look(ref sameRoomOnly, "sameRoomOnly", true);
            Scribe_Values.Look(ref allowArmchairs, "allowArmchairs", true);
            Scribe_Values.Look(ref showGrabCallout, "showGrabCallout", false);
            Scribe_Values.Look(ref maxSearchDistance, "maxSearchDistance", 12);
            Scribe_Values.Look(ref minBillWorkAmount, "minBillWorkAmount", 300);
        }

        public void ResetToDefaults()
        {
            enableForWorkstations = true;
            enableForDiningTables = true;
            protectDiningChairs = true;
            sameRoomOnly = true;
            allowArmchairs = true;
            showGrabCallout = false;
            maxSearchDistance = 12;
            minBillWorkAmount = 300;
        }
    }

    public class PullUpAChairMod : Mod
    {
        public static PullChairSettings Settings { get; private set; }

        public PullUpAChairMod(ModContentPack content) : base(content)
        {
            Settings = GetSettings<PullChairSettings>();
        }

        public override string SettingsCategory() => "PUC_SettingsTitle".Translate();

        public override void DoSettingsWindowContents(Rect inRect)
        {
            Listing_Standard list = new Listing_Standard();
            list.Begin(inRect);

            list.CheckboxLabeled("PUC_EnableWorkstations".Translate(), ref Settings.enableForWorkstations, "PUC_EnableWorkstationsDesc".Translate());
            list.CheckboxLabeled("PUC_EnableDining".Translate(), ref Settings.enableForDiningTables, "PUC_EnableDiningDesc".Translate());
            list.GapLine();

            list.CheckboxLabeled("PUC_ProtectDiningChairs".Translate(), ref Settings.protectDiningChairs, "PUC_ProtectDiningChairsDesc".Translate());
            list.CheckboxLabeled("PUC_SameRoomOnly".Translate(), ref Settings.sameRoomOnly, "PUC_SameRoomOnlyDesc".Translate());
            list.CheckboxLabeled("PUC_AllowArmchairs".Translate(), ref Settings.allowArmchairs, "PUC_AllowArmchairsDesc".Translate());
            list.CheckboxLabeled("PUC_ShowCallout".Translate(), ref Settings.showGrabCallout, "PUC_ShowCalloutDesc".Translate());
            list.GapLine();

            list.Label("PUC_MaxDistance".Translate(Settings.maxSearchDistance));
            Settings.maxSearchDistance = Mathf.RoundToInt(list.Slider(Settings.maxSearchDistance, 4f, 28f));

            list.Label("PUC_MinWorkAmount".Translate(Settings.minBillWorkAmount), tooltip: "PUC_MinWorkAmountDesc".Translate());
            Settings.minBillWorkAmount = Mathf.RoundToInt(list.Slider(Settings.minBillWorkAmount, 0f, 1500f) / 50f) * 50;

            list.Gap();
            if (list.ButtonText("PUC_ResetDefaults".Translate(), widthPct: 0.28f))
            {
                Settings.ResetToDefaults();
            }

            list.End();
            base.DoSettingsWindowContents(inRect);
        }
    }
}
