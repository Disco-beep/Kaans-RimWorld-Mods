using System.Collections.Generic;
using UnityEngine;
using Verse;

namespace KaansLivingTraits
{
    public enum GrowthTrackId
    {
        WorkEthic,           // Slothful -> Lazy -> Hard Worker -> Industrious
        CombatGrit,          // Wimp -> Tough -> Unbreakable
        MentalResolve,       // Volatile -> Nervous -> Steadfast -> Iron-Willed -> Stoic
        RunningEndurance,    // Slowpoke / Clumsy -> Fast Walker -> Jogger -> Light-Footed
        MedicalCompassion,   // Abrasive -> Kind -> Field Medic -> Steady Hands
        MeleeInstinct,       // Nimble -> Duelist -> Brawler (for pure melee fighters)
        Marksmanship,        // Careful Shooter / Trigger-Happy -> Deadeye
        NightAdaptation,     // Night Owl
        ScholarlyMind,       // Slow Learner -> Fast Learner -> Great Memory -> Lab Rat -> Polymath -> Too Smart
        PositiveOutlook,     // Depressive -> Pessimist -> Optimist -> Sanguine
        HumilityAscetic,     // Greedy / Jealous / Big Appetite -> Frugal -> Ascetic
        SubterraneanLife,    // Undergrounder (living/mining under mountain roof)
        BionicEmbrace,       // Body Purist -> Transhumanist (Body Modder)
        IronImmunity,        // Sickly -> Super-Immune -> Fast Healer
        SleepDiscipline,     // Heavy Sleeper -> Quick Sleeper -> Early Bird
        FireDiscipline,      // Overcome Pyromaniac (extinguishing fires!)
        OpenMindedness,      // Overcome Misandrist / Misogynist / Abrasive (positive social chats!)
        SobrietyPath,        // Chemical Fascination -> Chemical Interest -> Teetotaler
        PsychicAttunement,   // Psychically Deaf -> Dull -> Sensitive -> Hypersensitive (meditation/psyfocus)
        CraftMastery,        // Master Smith -> Tinkerer (blacksmithing, tailoring, machining)
        ConstructionMastery, // Overcome Clumsy -> Master Builder (building, smoothing, repairing)
        AgricultureMastery,  // Green Thumb -> Herbalist (sowing & harvesting crops)
        MiningMastery,       // Deep Miner -> Sapper (mining rock & deep drilling)
        CulinaryCraft,       // Head Chef (dedicated cooking at stove/campfire)
        AnimalKinship,       // Beast Whisperer (taming, training, ranching animals)
        DiplomacyTrade,      // Silver Tongue -> Natural Leader (chats, wardening, trade)
        ColdEndurance,       // Frostborn (enduring freezing cold below -5 C)
        HeatEndurance,       // Desert Nomad (enduring scorching heat above 34 C)
        StomachAdaptation,   // Hardened Gut -> Iron Stomach (surviving food poisoning & rough rations)
        DarkAdaptation,      // Dark Vision (working and living in darkness)
        ToxinAdaptation,     // Toxin-Hardened -> Tox-Adapted (surviving toxic buildup, fallout & pollution)
        HaulingLogistics,    // Pack Mule -> Scavenger (heavy hauling & supply runs)
        SanitationDiscipline,// Neat Freak (dedicated cleaning & spotless upkeep)
        GymDedication,       // Gym Rat (Kaan's Gym Expansion automatic synergy!)
        CulinaryDevotion,    // Gourmand (extensive cooking & fine/lavish dining — quirk)
        ArtisticSoul,        // Tortured Artist (sculpting under stress — quirk)
        NudistFreedom,       // Nudist (living unclothed comfortably — quirk)
        ChemicalCraving,     // Teetotaler -> Chemical Interest -> Chemical Fascination (grimdark/drug use)
        PerfectionistStress, // Neurotic -> Very Neurotic (overworking under high stress — grimdark)
        PainTolerance,       // Masochist (enduring severe pain — grimdark)
        BloodTemper,         // Bloodlust (heavy humanlike kills — grimdark)
        ColdDetachment,      // Cold-Blooded -> Psychopath (extreme trauma/killing — grimdark)
        DarkHunger           // Cannibal (consuming human meat — grimdark)
    }

    public sealed class GrowthTrackInfo
    {
        public GrowthTrackId Id;
        public Color Accent;
        public bool IsQuirkOrGrimdark;
        public bool RequiresGymExpansion;

        public string Label => $"LT_Track_{Id}_Label".Translate();
        public string ShortDesc => $"LT_Track_{Id}_Desc".Translate();
        public string TargetHint => $"LT_Track_{Id}_Hint".Translate();
    }

    public static class GrowthTrackCatalog
    {
        public static readonly List<GrowthTrackInfo> AllTracks = new List<GrowthTrackInfo>
        {
            // === CORE POSITIVE, VOCATION & OVERCOMING PATHS (31 incl. Gym Synergy) ===
            new GrowthTrackInfo { Id = GrowthTrackId.WorkEthic, Accent = new Color(0.96f, 0.78f, 0.30f) },
            new GrowthTrackInfo { Id = GrowthTrackId.CombatGrit, Accent = new Color(0.94f, 0.40f, 0.34f) },
            new GrowthTrackInfo { Id = GrowthTrackId.MentalResolve, Accent = new Color(0.55f, 0.72f, 0.98f) },
            new GrowthTrackInfo { Id = GrowthTrackId.RunningEndurance, Accent = new Color(0.36f, 0.88f, 0.62f) },
            new GrowthTrackInfo { Id = GrowthTrackId.MedicalCompassion, Accent = new Color(0.95f, 0.62f, 0.78f) },
            new GrowthTrackInfo { Id = GrowthTrackId.MeleeInstinct, Accent = new Color(0.96f, 0.56f, 0.24f) },
            new GrowthTrackInfo { Id = GrowthTrackId.Marksmanship, Accent = new Color(0.68f, 0.86f, 0.98f) },
            new GrowthTrackInfo { Id = GrowthTrackId.CraftMastery, Accent = new Color(0.96f, 0.66f, 0.32f) },
            new GrowthTrackInfo { Id = GrowthTrackId.ConstructionMastery, Accent = new Color(0.86f, 0.72f, 0.44f) },
            new GrowthTrackInfo { Id = GrowthTrackId.AgricultureMastery, Accent = new Color(0.44f, 0.90f, 0.46f) },
            new GrowthTrackInfo { Id = GrowthTrackId.MiningMastery, Accent = new Color(0.78f, 0.66f, 0.52f) },
            new GrowthTrackInfo { Id = GrowthTrackId.CulinaryCraft, Accent = new Color(0.98f, 0.78f, 0.44f) },
            new GrowthTrackInfo { Id = GrowthTrackId.AnimalKinship, Accent = new Color(0.74f, 0.88f, 0.46f) },
            new GrowthTrackInfo { Id = GrowthTrackId.DiplomacyTrade, Accent = new Color(0.98f, 0.84f, 0.52f) },
            new GrowthTrackInfo { Id = GrowthTrackId.HaulingLogistics, Accent = new Color(0.82f, 0.68f, 0.48f) },
            new GrowthTrackInfo { Id = GrowthTrackId.SanitationDiscipline, Accent = new Color(0.58f, 0.92f, 0.96f) },
            new GrowthTrackInfo { Id = GrowthTrackId.ColdEndurance, Accent = new Color(0.52f, 0.84f, 1.00f) },
            new GrowthTrackInfo { Id = GrowthTrackId.HeatEndurance, Accent = new Color(1.00f, 0.62f, 0.28f) },
            new GrowthTrackInfo { Id = GrowthTrackId.StomachAdaptation, Accent = new Color(0.84f, 0.76f, 0.36f) },
            new GrowthTrackInfo { Id = GrowthTrackId.DarkAdaptation, Accent = new Color(0.56f, 0.60f, 0.96f) },
            new GrowthTrackInfo { Id = GrowthTrackId.ToxinAdaptation, Accent = new Color(0.58f, 0.92f, 0.34f) },
            new GrowthTrackInfo { Id = GrowthTrackId.NightAdaptation, Accent = new Color(0.62f, 0.54f, 0.96f) },
            new GrowthTrackInfo { Id = GrowthTrackId.ScholarlyMind, Accent = new Color(0.42f, 0.88f, 0.94f) },
            new GrowthTrackInfo { Id = GrowthTrackId.PositiveOutlook, Accent = new Color(0.98f, 0.90f, 0.42f) },
            new GrowthTrackInfo { Id = GrowthTrackId.HumilityAscetic, Accent = new Color(0.76f, 0.78f, 0.72f) },
            new GrowthTrackInfo { Id = GrowthTrackId.SubterraneanLife, Accent = new Color(0.72f, 0.58f, 0.44f) },
            new GrowthTrackInfo { Id = GrowthTrackId.BionicEmbrace, Accent = new Color(0.38f, 0.88f, 0.98f) },
            new GrowthTrackInfo { Id = GrowthTrackId.IronImmunity, Accent = new Color(0.48f, 0.94f, 0.46f) },
            new GrowthTrackInfo { Id = GrowthTrackId.SleepDiscipline, Accent = new Color(0.64f, 0.78f, 0.96f) },
            new GrowthTrackInfo { Id = GrowthTrackId.FireDiscipline, Accent = new Color(0.98f, 0.50f, 0.22f) },
            new GrowthTrackInfo { Id = GrowthTrackId.OpenMindedness, Accent = new Color(0.96f, 0.70f, 0.86f) },
            new GrowthTrackInfo { Id = GrowthTrackId.SobrietyPath, Accent = new Color(0.56f, 0.94f, 0.78f) },
            new GrowthTrackInfo { Id = GrowthTrackId.PsychicAttunement, Accent = new Color(0.78f, 0.56f, 0.98f) },
            new GrowthTrackInfo { Id = GrowthTrackId.GymDedication, Accent = new Color(1.00f, 0.72f, 0.26f), RequiresGymExpansion = true },

            // === OPTIONAL QUIRK & GRIMDARK EVOLUTION PATHS (Toggleable in Mod Settings!) ===
            new GrowthTrackInfo { Id = GrowthTrackId.CulinaryDevotion, Accent = new Color(0.96f, 0.68f, 0.34f), IsQuirkOrGrimdark = true },
            new GrowthTrackInfo { Id = GrowthTrackId.ArtisticSoul, Accent = new Color(0.84f, 0.56f, 0.88f), IsQuirkOrGrimdark = true },
            new GrowthTrackInfo { Id = GrowthTrackId.NudistFreedom, Accent = new Color(0.92f, 0.82f, 0.62f), IsQuirkOrGrimdark = true },
            new GrowthTrackInfo { Id = GrowthTrackId.ChemicalCraving, Accent = new Color(0.84f, 0.44f, 0.94f), IsQuirkOrGrimdark = true },
            new GrowthTrackInfo { Id = GrowthTrackId.PerfectionistStress, Accent = new Color(0.94f, 0.64f, 0.28f), IsQuirkOrGrimdark = true },
            new GrowthTrackInfo { Id = GrowthTrackId.PainTolerance, Accent = new Color(0.90f, 0.34f, 0.52f), IsQuirkOrGrimdark = true },
            new GrowthTrackInfo { Id = GrowthTrackId.BloodTemper, Accent = new Color(0.88f, 0.22f, 0.26f), IsQuirkOrGrimdark = true },
            new GrowthTrackInfo { Id = GrowthTrackId.ColdDetachment, Accent = new Color(0.54f, 0.58f, 0.66f), IsQuirkOrGrimdark = true },
            new GrowthTrackInfo { Id = GrowthTrackId.DarkHunger, Accent = new Color(0.76f, 0.16f, 0.22f), IsQuirkOrGrimdark = true }
        };

        public static GrowthTrackInfo GetInfo(GrowthTrackId id)
        {
            for (int i = 0; i < AllTracks.Count; i++)
                if (AllTracks[i].Id == id) return AllTracks[i];
            return AllTracks[0];
        }
    }
}
