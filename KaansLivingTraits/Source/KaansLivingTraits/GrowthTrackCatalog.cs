using System.Collections.Generic;
using UnityEngine;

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
        public string Label;
        public string ShortDesc;
        public string TargetHint;
        public Color Accent;
        public bool IsQuirkOrGrimdark;
        public bool RequiresGymExpansion;
    }

    public static class GrowthTrackCatalog
    {
        public static readonly List<GrowthTrackInfo> AllTracks = new List<GrowthTrackInfo>
        {
            // === CORE POSITIVE, VOCATION & OVERCOMING PATHS (31 incl. Gym Synergy) ===
            new GrowthTrackInfo
            {
                Id = GrowthTrackId.WorkEthic, Label = "Work Ethic",
                ShortDesc = "Built through steady crafting, building, hauling, mining, and farming.",
                TargetHint = "Slothful -> Lazy -> Hard Worker -> Industrious",
                Accent = new Color(0.96f, 0.78f, 0.30f)
            },
            new GrowthTrackInfo
            {
                Id = GrowthTrackId.CombatGrit, Label = "Combat Grit",
                ShortDesc = "Built by taking hits in combat and surviving real raids.",
                TargetHint = "Overcomes Wimp -> Tough -> Unbreakable",
                Accent = new Color(0.94f, 0.40f, 0.34f)
            },
            new GrowthTrackInfo
            {
                Id = GrowthTrackId.MentalResolve, Label = "Mental Resolve",
                ShortDesc = "Built by staying composed under low mood, raids, and colony hardship.",
                TargetHint = "Volatile -> Nervous -> Steadfast -> Iron-Willed -> Stoic",
                Accent = new Color(0.55f, 0.72f, 0.98f)
            },
            new GrowthTrackInfo
            {
                Id = GrowthTrackId.RunningEndurance, Label = "Running Endurance",
                ShortDesc = "Built by covering long distances hauling, hunting, and patrolling.",
                TargetHint = "Slowpoke / Clumsy -> Fast Walker -> Jogger -> Light-Footed",
                Accent = new Color(0.36f, 0.88f, 0.62f)
            },
            new GrowthTrackInfo
            {
                Id = GrowthTrackId.MedicalCompassion, Label = "Medicine & Compassion",
                ShortDesc = "Built by tending wounded colonists, performing surgery, and rescuing allies.",
                TargetHint = "Overcomes Abrasive -> Kind -> Field Medic -> Steady Hands",
                Accent = new Color(0.95f, 0.62f, 0.78f)
            },
            new GrowthTrackInfo
            {
                Id = GrowthTrackId.MeleeInstinct, Label = "Close-Quarters Mastery",
                ShortDesc = "Built through active melee combat and landing close-range kills.",
                TargetHint = "Nimble -> Duelist -> Brawler (for pure melee fighters)",
                Accent = new Color(0.96f, 0.56f, 0.24f)
            },
            new GrowthTrackInfo
            {
                Id = GrowthTrackId.Marksmanship, Label = "Marksmanship",
                ShortDesc = "Built by firing ranged weapons and landing ranged kills in defense.",
                TargetHint = "Careful Shooter / Trigger-Happy -> Deadeye (Shoot >= 10)",
                Accent = new Color(0.68f, 0.86f, 0.98f)
            },
            new GrowthTrackInfo
            {
                Id = GrowthTrackId.CraftMastery, Label = "Workshop Mastery",
                ShortDesc = "Built by forging weapons, tailoring apparel, and fabricating gear at workbenches.",
                TargetHint = "Earns Master Smith -> Tinkerer",
                Accent = new Color(0.96f, 0.66f, 0.32f)
            },
            new GrowthTrackInfo
            {
                Id = GrowthTrackId.ConstructionMastery, Label = "Master Architecture",
                ShortDesc = "Built by erecting walls, roofs, machinery, and repairing colony structures.",
                TargetHint = "Overcomes Clumsy -> Master Builder",
                Accent = new Color(0.86f, 0.72f, 0.44f)
            },
            new GrowthTrackInfo
            {
                Id = GrowthTrackId.AgricultureMastery, Label = "Botanical Craft",
                ShortDesc = "Built by sowing fields, tending crops, and bringing in harvests.",
                TargetHint = "Earns Green Thumb -> Herbalist (Medicine >= 7)",
                Accent = new Color(0.44f, 0.90f, 0.46f)
            },
            new GrowthTrackInfo
            {
                Id = GrowthTrackId.MiningMastery, Label = "Deep Excavation",
                ShortDesc = "Built by swinging a pickaxe into rock veins and operating deep drills.",
                TargetHint = "Earns Deep Miner -> Sapper",
                Accent = new Color(0.78f, 0.66f, 0.52f)
            },
            new GrowthTrackInfo
            {
                Id = GrowthTrackId.CulinaryCraft, Label = "Kitchen Mastery",
                ShortDesc = "Built by preparing hearty meals cleanly at the stove or campfire.",
                TargetHint = "Earns Head Chef (+Cooking, reduced food poisoning)",
                Accent = new Color(0.98f, 0.78f, 0.44f)
            },
            new GrowthTrackInfo
            {
                Id = GrowthTrackId.AnimalKinship, Label = "Animal Kinship",
                ShortDesc = "Built by taming wild creatures, training companions, and tending livestock.",
                TargetHint = "Earns Beast Whisperer",
                Accent = new Color(0.74f, 0.88f, 0.46f)
            },
            new GrowthTrackInfo
            {
                Id = GrowthTrackId.DiplomacyTrade, Label = "Silver Diplomacy",
                ShortDesc = "Built through colony conversations, recruiting prisoners, and trading.",
                TargetHint = "Earns Silver Tongue -> Natural Leader (Social >= 10)",
                Accent = new Color(0.98f, 0.84f, 0.52f)
            },
            new GrowthTrackInfo
            {
                Id = GrowthTrackId.HaulingLogistics, Label = "Heavy Hauling",
                ShortDesc = "Built by carrying heavy loads, organizing stockpiles, and supply runs.",
                TargetHint = "Earns Pack Mule -> Scavenger",
                Accent = new Color(0.82f, 0.68f, 0.48f)
            },
            new GrowthTrackInfo
            {
                Id = GrowthTrackId.SanitationDiscipline, Label = "Spotless Order",
                ShortDesc = "Built by diligently scrubbing floors and keeping colony rooms clean.",
                TargetHint = "Earns Neat Freak (+38% Cleaning Speed)",
                Accent = new Color(0.58f, 0.92f, 0.96f)
            },
            new GrowthTrackInfo
            {
                Id = GrowthTrackId.ColdEndurance, Label = "Frost Adaptation",
                ShortDesc = "Built by working and surviving outdoors in freezing cold (-5 C or colder).",
                TargetHint = "Earns Frostborn (-15 C comfy min cold tolerance)",
                Accent = new Color(0.52f, 0.84f, 1.00f)
            },
            new GrowthTrackInfo
            {
                Id = GrowthTrackId.HeatEndurance, Label = "Desert Adaptation",
                ShortDesc = "Built by working and surviving in scorching heat (34 C or hotter).",
                TargetHint = "Earns Desert Nomad (+15 C comfy max heat tolerance)",
                Accent = new Color(1.00f, 0.62f, 0.28f)
            },
            new GrowthTrackInfo
            {
                Id = GrowthTrackId.NightAdaptation, Label = "Night Adaptation",
                ShortDesc = "Built by consistently working night shifts (22:00 - 05:00).",
                TargetHint = "Earns Night Owl",
                Accent = new Color(0.62f, 0.54f, 0.96f)
            },
            new GrowthTrackInfo
            {
                Id = GrowthTrackId.ScholarlyMind, Label = "Scholarly Mastery",
                ShortDesc = "Built through research, intellectual study, and mastering skills.",
                TargetHint = "Slow Learner -> Fast Learner -> Great Memory -> Lab Rat -> Polymath -> Too Smart",
                Accent = new Color(0.42f, 0.88f, 0.94f)
            },
            new GrowthTrackInfo
            {
                Id = GrowthTrackId.PositiveOutlook, Label = "Positive Outlook",
                ShortDesc = "Built by thriving in sustained high mood (>= 78%).",
                TargetHint = "Depressive -> Pessimist -> Optimist -> Sanguine",
                Accent = new Color(0.98f, 0.90f, 0.42f)
            },
            new GrowthTrackInfo
            {
                Id = GrowthTrackId.HumilityAscetic, Label = "Simple Living",
                ShortDesc = "Built by living contentedly in modest quarters without luxury demands.",
                TargetHint = "Overcomes Greedy / Jealous / Big Appetite -> Frugal -> Ascetic",
                Accent = new Color(0.76f, 0.78f, 0.72f)
            },
            new GrowthTrackInfo
            {
                Id = GrowthTrackId.SubterraneanLife, Label = "Mountain Adaptation",
                ShortDesc = "Built by spending long stretches living, working, and mining under rock roofs.",
                TargetHint = "Earns Undergrounder",
                Accent = new Color(0.72f, 0.58f, 0.44f)
            },
            new GrowthTrackInfo
            {
                Id = GrowthTrackId.BionicEmbrace, Label = "Cybernetic Embrace",
                ShortDesc = "Built by living and working with 2+ artificial or bionic implants installed.",
                TargetHint = "Overcomes Body Purist -> Body Modder (Transhumanist)",
                Accent = new Color(0.38f, 0.88f, 0.98f)
            },
            new GrowthTrackInfo
            {
                Id = GrowthTrackId.IronImmunity, Label = "Hardened Immunity",
                ShortDesc = "Built by fighting off diseases, flu, malaria, and infections.",
                TargetHint = "Overcomes Sickly -> Super-Immune -> Fast Healer",
                Accent = new Color(0.48f, 0.94f, 0.46f)
            },
            new GrowthTrackInfo
            {
                Id = GrowthTrackId.SleepDiscipline, Label = "Sleep Discipline",
                ShortDesc = "Built by maintaining regular restful sleep in a proper bed & rising early.",
                TargetHint = "Overcomes Heavy Sleeper -> Quick Sleeper -> Early Bird",
                Accent = new Color(0.64f, 0.78f, 0.96f)
            },
            new GrowthTrackInfo
            {
                Id = GrowthTrackId.FireDiscipline, Label = "Fire Control",
                ShortDesc = "Built by courageously fighting and extinguishing colony fires.",
                TargetHint = "Overcomes Pyromaniac!",
                Accent = new Color(0.98f, 0.50f, 0.22f)
            },
            new GrowthTrackInfo
            {
                Id = GrowthTrackId.OpenMindedness, Label = "Social Harmony",
                ShortDesc = "Built through positive social chats and friendships across the colony.",
                TargetHint = "Overcomes Misandrist, Misogynist & Abrasive -> Charming!",
                Accent = new Color(0.96f, 0.70f, 0.86f)
            },
            new GrowthTrackInfo
            {
                Id = GrowthTrackId.SobrietyPath, Label = "Clean Living & Sobriety",
                ShortDesc = "Built by living cleanly and avoiding recreational drugs over long stretches.",
                TargetHint = "Chemical Fascination -> Interest -> Teetotaler",
                Accent = new Color(0.56f, 0.94f, 0.78f)
            },
            new GrowthTrackInfo
            {
                Id = GrowthTrackId.PsychicAttunement, Label = "Psychic Attunement",
                ShortDesc = "Built through meditation, anima rituals, and psychic focus.",
                TargetHint = "Deaf -> Dull -> Sensitive -> Hypersensitive",
                Accent = new Color(0.78f, 0.56f, 0.98f)
            },
            new GrowthTrackInfo
            {
                Id = GrowthTrackId.GymDedication, Label = "Gym Dedication",
                ShortDesc = "Built through dedicated workouts in Kaan's Gym Expansion.",
                TargetHint = "Earns Gym Rat",
                Accent = new Color(1.00f, 0.72f, 0.26f),
                RequiresGymExpansion = true
            },

            // === OPTIONAL QUIRK & GRIMDARK EVOLUTION PATHS (Toggleable in Mod Settings!) ===
            new GrowthTrackInfo
            {
                Id = GrowthTrackId.CulinaryDevotion, Label = "Culinary Obsession (Quirk)",
                ShortDesc = "Built by cooking countless meals and indulging in fine/lavish feasts.",
                TargetHint = "Earns Gourmand (+4 Cooking, food binge quirk)",
                Accent = new Color(0.96f, 0.68f, 0.34f),
                IsQuirkOrGrimdark = true
            },
            new GrowthTrackInfo
            {
                Id = GrowthTrackId.ArtisticSoul, Label = "Tormented Muse (Quirk)",
                ShortDesc = "Built by sculpting & crafting art while battling low mood and stress.",
                TargetHint = "Earns Tortured Artist",
                Accent = new Color(0.84f, 0.56f, 0.88f),
                IsQuirkOrGrimdark = true
            },
            new GrowthTrackInfo
            {
                Id = GrowthTrackId.NudistFreedom, Label = "Natural Freedom (Quirk)",
                ShortDesc = "Built by spending long comfortable stretches unclothed.",
                TargetHint = "Earns Nudist",
                Accent = new Color(0.92f, 0.82f, 0.62f),
                IsQuirkOrGrimdark = true
            },
            new GrowthTrackInfo
            {
                Id = GrowthTrackId.ChemicalCraving, Label = "Chemical Craving (Grimdark)",
                ShortDesc = "Built by repeatedly consuming recreational drugs and stimulants.",
                TargetHint = "Teetotaler -> Chemical Interest -> Chemical Fascination",
                Accent = new Color(0.84f, 0.44f, 0.94f),
                IsQuirkOrGrimdark = true
            },
            new GrowthTrackInfo
            {
                Id = GrowthTrackId.PerfectionistStress, Label = "Obsessive Perfectionism (Grimdark)",
                ShortDesc = "Built by grinding long shifts while under heavy mental stress.",
                TargetHint = "Neurotic -> Very Neurotic (+Work Speed, higher break threshold)",
                Accent = new Color(0.94f, 0.64f, 0.28f),
                IsQuirkOrGrimdark = true
            },
            new GrowthTrackInfo
            {
                Id = GrowthTrackId.PainTolerance, Label = "Pain Conditioning (Grimdark)",
                ShortDesc = "Built by surviving prolonged severe physical pain in battle.",
                TargetHint = "Awakens Masochist",
                Accent = new Color(0.90f, 0.34f, 0.52f),
                IsQuirkOrGrimdark = true
            },
            new GrowthTrackInfo
            {
                Id = GrowthTrackId.BloodTemper, Label = "Battle Frenzy (Grimdark)",
                ShortDesc = "Built by racking up relentless humanlike kills in battle.",
                TargetHint = "Awakens Bloodlust",
                Accent = new Color(0.88f, 0.22f, 0.26f),
                IsQuirkOrGrimdark = true
            },
            new GrowthTrackInfo
            {
                Id = GrowthTrackId.ColdDetachment, Label = "Cold Detachment (Grimdark)",
                ShortDesc = "Built by enduring relentless violence and killing with low social bonds.",
                TargetHint = "Cold-Blooded -> Psychopath",
                Accent = new Color(0.54f, 0.58f, 0.66f),
                IsQuirkOrGrimdark = true
            },
            new GrowthTrackInfo
            {
                Id = GrowthTrackId.DarkHunger, Label = "Forbidden Taste (Grimdark)",
                ShortDesc = "Built by consuming human meat during desperate survival.",
                TargetHint = "Awakens Cannibal",
                Accent = new Color(0.76f, 0.16f, 0.22f),
                IsQuirkOrGrimdark = true
            }
        };

        public static GrowthTrackInfo GetInfo(GrowthTrackId id)
        {
            for (int i = 0; i < AllTracks.Count; i++)
                if (AllTracks[i].Id == id) return AllTracks[i];
            return AllTracks[0];
        }
    }
}
