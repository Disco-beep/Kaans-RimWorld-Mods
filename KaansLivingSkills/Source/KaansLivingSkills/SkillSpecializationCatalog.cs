using System.Collections.Generic;
using RimWorld;
using UnityEngine;
using Verse;

namespace KaansLivingSkills
{
    public enum SkillSpecBranch
    {
        None = 0,
        BranchA = 1,
        BranchB = 2
    }

    public class SpecStatMod
    {
        public string StatDefName;
        public bool IsFactor;       // false = additive offset, true = multiplicative factor (1 + val)
        public float Rank1Val;
        public float Rank2Val;
        public bool DraftedOnly;

        public SpecStatMod(string statDefName, bool isFactor, float r1, float r2, bool draftedOnly = false)
        {
            StatDefName = statDefName;
            IsFactor = isFactor;
            Rank1Val = r1;
            Rank2Val = r2;
            DraftedOnly = draftedOnly;
        }
    }

    public class SkillSpecDef
    {
        public string SkillDefName;
        public SkillSpecBranch Branch;
        public string Id;
        public string Title;
        public string ShortTag;
        public string Rank1Summary;
        public string Rank2Summary;
        public Color AccentColor;
        public float QualityBumpChanceR1; // Optional +1 quality tier chance (capped at Masterwork)
        public float QualityBumpChanceR2;
        public List<SpecStatMod> StatMods = new List<SpecStatMod>();
    }

    public static class SkillSpecializationCatalog
    {
        private static readonly List<SkillSpecDef> allSpecs = new List<SkillSpecDef>();
        private static readonly Dictionary<string, SkillSpecDef[]> bySkill = new Dictionary<string, SkillSpecDef[]>();
        private static readonly HashSet<string> affectedStatDefNames = new HashSet<string>();
        private static bool initialized;

        public static IReadOnlyList<SkillSpecDef> AllSpecs
        {
            get { EnsureInit(); return allSpecs; }
        }

        public static IReadOnlyCollection<string> AffectedStatDefNames
        {
            get { EnsureInit(); return affectedStatDefNames; }
        }

        public static SkillSpecDef GetSpec(string skillDefName, SkillSpecBranch branch)
        {
            if (string.IsNullOrEmpty(skillDefName) || branch == SkillSpecBranch.None) return null;
            EnsureInit();
            if (!bySkill.TryGetValue(skillDefName, out SkillSpecDef[] pair)) return null;
            return branch == SkillSpecBranch.BranchA ? pair[0] : pair[1];
        }

        public static SkillSpecDef[] GetPairForSkill(string skillDefName)
        {
            if (string.IsNullOrEmpty(skillDefName)) return null;
            EnsureInit();
            return bySkill.TryGetValue(skillDefName, out SkillSpecDef[] pair) ? pair : null;
        }

        private static void EnsureInit()
        {
            if (initialized) return;
            initialized = true;

            Color cRed    = new Color(0.95f, 0.42f, 0.38f);
            Color cOrange = new Color(0.96f, 0.62f, 0.28f);
            Color cGold   = new Color(0.95f, 0.80f, 0.34f);
            Color cGreen  = new Color(0.42f, 0.86f, 0.56f);
            Color cTeal   = new Color(0.32f, 0.84f, 0.82f);
            Color cBlue   = new Color(0.44f, 0.72f, 0.98f);
            Color cPurple = new Color(0.76f, 0.54f, 0.98f);
            Color cPink   = new Color(0.94f, 0.52f, 0.72f);

            // 1. SHOOTING
            Register("Shooting", SkillSpecBranch.BranchA, "DeadeyeMarksman", "Deadeye Marksman", "Precision",
                "+2.5 Shooting Acc, -6% Aim Time", "+4.5 Shooting Acc, -10% Aim Time", cRed, 0f, 0f,
                new SpecStatMod("ShootingAccuracyPawn", false, 2.5f, 4.5f),
                new SpecStatMod("AimingDelayFactor", true, -0.06f, -0.10f));
            Register("Shooting", SkillSpecBranch.BranchB, "SuppressiveGunner", "Suppressive Gunner", "Tempo",
                "-14% Aim Time, +6% Drafted Move Speed", "-22% Aim Time, +10% Drafted Move Speed", cOrange, 0f, 0f,
                new SpecStatMod("AimingDelayFactor", true, -0.14f, -0.22f),
                new SpecStatMod("MoveSpeed", true, 0.06f, 0.10f, draftedOnly: true));

            // 2. MELEE
            Register("Melee", SkillSpecBranch.BranchA, "VanguardJuggernaut", "Vanguard Juggernaut", "Power",
                "+10% Melee Damage, +8% Pain Shock", "+18% Melee Damage, +14% Pain Shock", cRed, 0f, 0f,
                new SpecStatMod("MeleeDamageFactor", true, 0.10f, 0.18f),
                new SpecStatMod("PainShockThreshold", false, 0.08f, 0.14f));
            Register("Melee", SkillSpecBranch.BranchB, "BladeDancer", "Blade Dancer", "Agility",
                "+3.0 Melee Dodge, +2.5 Melee Hit", "+5.5 Melee Dodge, +4.5 Melee Hit", cTeal, 0f, 0f,
                new SpecStatMod("MeleeDodgeChance", false, 3.0f, 5.5f),
                new SpecStatMod("MeleeHitChance", false, 2.5f, 4.5f));

            // 3. CONSTRUCTION
            Register("Construction", SkillSpecBranch.BranchA, "MasterArchitect", "Master Architect", "Quality",
                "+10% Success, +14% Quality Bump", "+18% Success, +26% Quality Bump", cGold, 0.14f, 0.26f,
                new SpecStatMod("ConstructSuccessChance", false, 0.10f, 0.18f));
            Register("Construction", SkillSpecBranch.BranchB, "RapidEngineer", "Rapid Engineer", "Speed",
                "+18% Build Speed, +12% Smooth Speed", "+32% Build Speed, +22% Smooth Speed", cOrange, 0f, 0f,
                new SpecStatMod("ConstructionSpeed", true, 0.18f, 0.32f),
                new SpecStatMod("SmoothingSpeed", true, 0.12f, 0.22f));

            // 4. MINING
            Register("Mining", SkillSpecBranch.BranchA, "Prospector", "Ore Prospector", "Yield",
                "+14% Mining Yield", "+25% Mining Yield", cGold, 0f, 0f,
                new SpecStatMod("MiningYield", true, 0.14f, 0.25f));
            Register("Mining", SkillSpecBranch.BranchB, "DeepTunneler", "Deep Tunneler", "Speed",
                "+18% Mining Speed, +10% Carry Cap", "+32% Mining Speed, +18% Carry Cap", cOrange, 0f, 0f,
                new SpecStatMod("MiningSpeed", true, 0.18f, 0.32f),
                new SpecStatMod("CarryingCapacity", true, 0.10f, 0.18f));

            // 5. COOKING
            Register("Cooking", SkillSpecBranch.BranchA, "ExecutiveChef", "Executive Chef", "Hygiene",
                "-60% Food Poison Risk, +12% Cook Speed", "-88% Food Poison Risk, +20% Cook Speed", cGreen, 0f, 0f,
                new SpecStatMod("FoodPoisonChance", true, -0.60f, -0.88f),
                new SpecStatMod("CookSpeed", true, 0.12f, 0.20f));
            Register("Cooking", SkillSpecBranch.BranchB, "MasterButcher", "Master Butcher", "Output",
                "+15% Butchery Yield, +22% Cook Speed", "+26% Butchery Yield, +36% Cook Speed", cOrange, 0f, 0f,
                new SpecStatMod("ButcheryFleshEfficiency", true, 0.15f, 0.26f),
                new SpecStatMod("CookSpeed", true, 0.22f, 0.36f));

            // 6. PLANTS
            Register("Plants", SkillSpecBranch.BranchA, "MasterBotanist", "Master Botanist", "Yield",
                "+14% Harvest Yield, +8% Drug Crop Yield", "+26% Harvest Yield, +14% Plant Speed", cGreen, 0f, 0f,
                new SpecStatMod("PlantHarvestYield", true, 0.14f, 0.26f),
                new SpecStatMod("PlantWorkSpeed", true, 0.04f, 0.14f));
            Register("Plants", SkillSpecBranch.BranchB, "FieldHarvester", "Field Harvester", "Speed",
                "+20% Plant Work Speed", "+35% Plant Work Speed", cTeal, 0f, 0f,
                new SpecStatMod("PlantWorkSpeed", true, 0.20f, 0.35f));

            // 7. ANIMALS
            Register("Animals", SkillSpecBranch.BranchA, "BeastTamer", "Beast Tamer", "Taming",
                "+14% Tame Chance, +14% Train Chance", "+26% Tame Chance, +26% Train Chance", cGreen, 0f, 0f,
                new SpecStatMod("TameAnimalChance", true, 0.14f, 0.26f),
                new SpecStatMod("TrainAnimalChance", true, 0.14f, 0.26f));
            Register("Animals", SkillSpecBranch.BranchB, "MasterRancher", "Master Rancher", "Ranching",
                "+18% Gather Yield, +16% Gather Speed", "+30% Gather Yield, +28% Gather Speed", cGold, 0f, 0f,
                new SpecStatMod("AnimalGatherYield", true, 0.18f, 0.30f),
                new SpecStatMod("AnimalGatherSpeed", true, 0.16f, 0.28f));

            // 8. CRAFTING
            Register("Crafting", SkillSpecBranch.BranchA, "GrandArtisan", "Grand Artisan", "Quality",
                "+10% Craft Speed, +15% Quality Bump", "+16% Craft Speed, +28% Quality Bump", cGold, 0.15f, 0.28f,
                new SpecStatMod("GeneralLaborSpeed", true, 0.10f, 0.16f));
            Register("Crafting", SkillSpecBranch.BranchB, "AssemblyForger", "Assembly Forger", "Volume",
                "+22% General Labor Speed, +16% Smelt", "+36% General Labor Speed, +28% Smelt", cOrange, 0f, 0f,
                new SpecStatMod("GeneralLaborSpeed", true, 0.22f, 0.36f),
                new SpecStatMod("SmeltingSpeed", true, 0.16f, 0.28f));

            // 9. ARTISTIC
            Register("Artistic", SkillSpecBranch.BranchA, "VisionarySculptor", "Visionary Sculptor", "Quality",
                "+10% Labor Speed, +16% Art Quality Bump", "+16% Labor Speed, +30% Art Quality Bump", cPurple, 0.16f, 0.30f,
                new SpecStatMod("GeneralLaborSpeed", true, 0.10f, 0.16f));
            Register("Artistic", SkillSpecBranch.BranchB, "ProlificArtist", "Prolific Artist", "Influence",
                "+20% Labor Speed, +8% Social Impact", "+32% Labor Speed, +16% Social Impact", cPink, 0f, 0f,
                new SpecStatMod("GeneralLaborSpeed", true, 0.20f, 0.32f),
                new SpecStatMod("SocialImpact", true, 0.08f, 0.16f));

            // 10. MEDICINE
            Register("Medicine", SkillSpecBranch.BranchA, "TraumaSurgeon", "Trauma Surgeon", "Precision",
                "+12% Surgery Success, +14% Tend Quality", "+22% Surgery Success, +24% Tend Quality", cBlue, 0f, 0f,
                new SpecStatMod("MedicalSurgerySuccessChance", true, 0.12f, 0.22f),
                new SpecStatMod("MedicalTendQuality", true, 0.14f, 0.24f));
            Register("Medicine", SkillSpecBranch.BranchB, "CombatMedic", "Combat Medic", "Triage",
                "+22% Tend Speed, +12% Self Immunity", "+38% Tend Speed, +20% Self Immunity", cTeal, 0f, 0f,
                new SpecStatMod("MedicalTendSpeed", true, 0.22f, 0.38f),
                new SpecStatMod("ImmunityGainSpeed", true, 0.12f, 0.20f));

            // 11. SOCIAL
            Register("Social", SkillSpecBranch.BranchA, "SilverEnvoy", "Silver-Tongued Envoy", "Trade",
                "+12% Trade Price, +14% Negotiation", "+22% Trade Price, +24% Negotiation", cPink, 0f, 0f,
                new SpecStatMod("TradePriceImprovement", false, 0.12f, 0.22f),
                new SpecStatMod("NegotiationAbility", true, 0.14f, 0.24f));
            Register("Social", SkillSpecBranch.BranchB, "IronWarden", "Iron Warden", "Authority",
                "+15% Arrest Chance, +18% Social Impact", "+28% Arrest Chance, +30% Social Impact", cPurple, 0f, 0f,
                new SpecStatMod("ArrestSuccessChance", true, 0.15f, 0.28f),
                new SpecStatMod("SocialImpact", true, 0.18f, 0.30f));

            // 12. INTELLECTUAL
            Register("Intellectual", SkillSpecBranch.BranchA, "LeadResearcher", "Lead Researcher", "Discovery",
                "+16% Research Speed, +10% Global Learn", "+28% Research Speed, +18% Global Learn", cBlue, 0f, 0f,
                new SpecStatMod("ResearchSpeed", true, 0.16f, 0.28f),
                new SpecStatMod("GlobalLearningFactor", true, 0.10f, 0.18f));
            Register("Intellectual", SkillSpecBranch.BranchB, "AlchemistAnalyst", "Alchemist & Analyst", "Synthesis",
                "+22% Drug Synthesis, +12% Research Speed", "+38% Drug Synthesis, +20% Research Speed", cTeal, 0f, 0f,
                new SpecStatMod("DrugSynthesisSpeed", true, 0.22f, 0.38f),
                new SpecStatMod("ResearchSpeed", true, 0.12f, 0.20f));
        }

        private static void Register(
            string skillDefName, SkillSpecBranch branch, string id, string title, string shortTag,
            string r1Summary, string r2Summary, Color color, float qR1, float qR2,
            params SpecStatMod[] mods)
        {
            var spec = new SkillSpecDef
            {
                SkillDefName = skillDefName,
                Branch = branch,
                Id = id,
                Title = title,
                ShortTag = shortTag,
                Rank1Summary = r1Summary,
                Rank2Summary = r2Summary,
                AccentColor = color,
                QualityBumpChanceR1 = qR1,
                QualityBumpChanceR2 = qR2
            };
            if (mods != null)
            {
                foreach (var m in mods)
                {
                    spec.StatMods.Add(m);
                    affectedStatDefNames.Add(m.StatDefName);
                }
            }
            allSpecs.Add(spec);
            if (!bySkill.TryGetValue(skillDefName, out SkillSpecDef[] pair))
            {
                pair = new SkillSpecDef[2];
                bySkill[skillDefName] = pair;
            }
            pair[branch == SkillSpecBranch.BranchA ? 0 : 1] = spec;
        }
    }
}
