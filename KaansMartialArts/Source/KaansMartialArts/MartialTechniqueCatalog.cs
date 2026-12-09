using System.Collections.Generic;
using UnityEngine;

namespace KaansMartialArts
{
    public enum MartialStyle
    {
        Boxing,
        MuayThai,
        BJJWrestling,
        KarateTaekwondo,
        KravMaga,
        Savate,
        Wrestling,
        Pankration,
        BlindMushin,
        Bartitsu
    }

    public enum BeltRank
    {
        White,        // 0 - 14
        Yellow,       // 15 - 24
        Orange,       // 25 - 39
        Green,        // 40 - 54
        Blue,         // 55 - 69
        Purple,       // 70 - 82
        Brown,        // 83 - 92
        Black,        // 93 - 99
        Grandmaster   // 100
    }

    public enum TechniqueEffectKind
    {
        Strike,          // Multi-hit / high-damage strike
        KnockoutStun,    // High damage + heavy stun
        SelfBuff,        // Defensive guard or combat focus stance
        LegCripple,      // Slows enemy movement (Muay Thai / BJJ)
        BleedCut,        // Deep elbow/blade cut bleeding
        Knockback,       // Physically launches enemy 1-3 tiles back (+ wall slam!)
        NonLethalChoke,  // Applies MA_ChokedOut unconscious sleep without killing!
        ArmCripple,      // Disables enemy manipulation (Armbar / Kimura)
        Disarm,          // Forces enemy to drop equipped weapon!
        BlindGouge,      // Reduces enemy sight & melee/shooting accuracy
        ArmorCrack       // Massive Armor Penetration blow against Marine Armor & Mechs!
    }

    public sealed class MartialTechniqueDef
    {
        public string Id;
        public MartialStyle Style;
        public int RequiredLevel;       // 10, 20, ..., 100 (or 15 for Blunt bonus)
        public bool RequiresBlunt;      // True for the 5 extra Blunt-weapon simultaneous moves!
        public string Label;
        public string ShortLabel;
        public string Description;
        public string Callout;
        public float BaseDamage;
        public float BaseArmorPen;
        public int HitCount;
        public int StunTicks;
        public int KnockbackTiles;
        public int CooldownTicks;
        public float Range;             // 1.5f = adjacent melee, 2.6f = lunge/flying knee, 0f = self buff
        public TechniqueEffectKind Effect;
    }

    public static class MartialTechniqueCatalog
    {
        public static readonly MartialStyle[] BaseStyles = new[]
        {
            MartialStyle.Boxing,
            MartialStyle.MuayThai,
            MartialStyle.BJJWrestling,
            MartialStyle.KarateTaekwondo,
            MartialStyle.KravMaga,
            MartialStyle.Savate,
            MartialStyle.Wrestling
        };

        public static readonly MartialStyle[] AllStyles = new[]
        {
            MartialStyle.Boxing,
            MartialStyle.MuayThai,
            MartialStyle.BJJWrestling,
            MartialStyle.KarateTaekwondo,
            MartialStyle.KravMaga,
            MartialStyle.Savate,
            MartialStyle.Wrestling,
            MartialStyle.Pankration,
            MartialStyle.BlindMushin,
            MartialStyle.Bartitsu
        };

        public static bool IsLegendaryStyle(MartialStyle style) =>
            style == MartialStyle.Pankration || style == MartialStyle.BlindMushin || style == MartialStyle.Bartitsu;

        public static StrikeAnimKind GetAnimKindForTechnique(MartialTechniqueDef tech)
        {
            if (tech == null) return StrikeAnimKind.StraightPunch;
            switch (tech.Id)
            {
                // 1. BOXING
                case "Box_01": return StrikeAnimKind.JabCrossCombo;     // Jab-Cross Flurry
                case "Box_02": return StrikeAnimKind.StanceWeaveBuff;   // Bob & Weave
                case "Box_03": return StrikeAnimKind.HookSweep;         // Liver Rip (left body hook)
                case "Box_04": return StrikeAnimKind.HookSweep;         // Check Hook (pivoting hook)
                case "Box_05": return StrikeAnimKind.UppercutRise;      // Chin Uppercut
                case "Box_06": return StrikeAnimKind.StanceAuraBuff;    // Philly Shell Guard
                case "Box_07": return StrikeAnimKind.UppercutRise;      // Gazelle Punch (leaping rising hook)
                case "Box_08": return StrikeAnimKind.JabCrossCombo;     // Peek-a-Boo Rush 3x
                case "Box_09": return StrikeAnimKind.DempseyWeave;      // Dempsey Roll (figure-8 4 hooks!)
                case "Box_10": return StrikeAnimKind.HookSweep;         // Iron Chin Knockout haymaker
                case "Box_Blunt": return StrikeAnimKind.StaffBluntWhirl;// Skullcracker Haymaker

                // 2. MUAY THAI
                case "MT_01": return StrikeAnimKind.FrontPushKick;      // Teep Push Kick
                case "MT_02": return StrikeAnimKind.LowShinChop;        // Low Calf Kick
                case "MT_03": return StrikeAnimKind.ClinchKnee;         // Plum Clinch Knee
                case "MT_04": return StrikeAnimKind.SlashingElbow;      // Slashing Elbow
                case "MT_05": return StrikeAnimKind.StanceAuraBuff;     // Shin Check Stance
                case "MT_06": return StrikeAnimKind.RoundhouseKick;     // Switch Body Kick
                case "MT_07": return StrikeAnimKind.SpinningElbow360;   // Spinning Back Elbow (360!)
                case "MT_08": return StrikeAnimKind.FlyingKneeLeap;     // Flying Knee
                case "MT_09": return StrikeAnimKind.EightLimbsCombo;    // Eight-Limbs Barrage (Punch-Elbow-Knee-Kick!)
                case "MT_10": return StrikeAnimKind.FlyingKneeLeap;     // Tiger Knee Finisher
                case "MT_Blunt": return StrikeAnimKind.StaffBluntWhirl; // Sweeping Staff Smash

                // 3. BJJ & WRESTLING
                case "BJJ_01": return StrikeAnimKind.ChokeOrJointLock;  // Collar Tie Control
                case "BJJ_02": return StrikeAnimKind.DoubleLegTakedown; // Double-Leg Takedown
                case "BJJ_03": return StrikeAnimKind.LowShinChop;       // Arm Drag & Trip
                case "BJJ_04": return StrikeAnimKind.StanceAuraBuff;    // Defensive Guard
                case "BJJ_05": return StrikeAnimKind.ChokeOrJointLock;  // Kimura Arm Lock
                case "BJJ_06": return StrikeAnimKind.HipThrowSuplex;    // Judo Hip Toss (Ippon!)
                case "BJJ_07": return StrikeAnimKind.ChokeOrJointLock;  // Guillotine Choke
                case "BJJ_08": return StrikeAnimKind.HipThrowSuplex;    // German Suplex!
                case "BJJ_09": return StrikeAnimKind.ChokeOrJointLock;  // Heel Hook
                case "BJJ_10": return StrikeAnimKind.ChokeOrJointLock;  // Rear-Naked Choke
                case "BJJ_Blunt": return StrikeAnimKind.ChokeOrJointLock;// Baton Joint-Lock

                // 4. KARATE & TAEKWONDO
                case "Kar_01": return StrikeAnimKind.FrontPushKick;     // Snap Front Kick
                case "Kar_02": return StrikeAnimKind.OpenPalmShock;     // Ridge-Hand Strike
                case "Kar_03": return StrikeAnimKind.FrontPushKick;     // Side Thrust Kick
                case "Kar_04": return StrikeAnimKind.StanceAuraBuff;    // Crane Counter Stance
                case "Kar_05": return StrikeAnimKind.FallingAxeKick;    // Falling Axe Kick!
                case "Kar_06": return StrikeAnimKind.SpinningKick360;   // Spinning Back Kick (360!)
                case "Kar_07": return StrikeAnimKind.RoundhouseKick;    // Lightning Double-Kick
                case "Kar_08": return StrikeAnimKind.SpinningKick360;   // Tornado Kick (airborne 360!)
                case "Kar_09": return StrikeAnimKind.OpenPalmShock;     // One-Inch Punch (shockwave!)
                case "Kar_10": return StrikeAnimKind.SpinningKick360;   // Dragon Finisher
                case "Kar_Blunt": return StrikeAnimKind.StaffBluntWhirl;// Whirling Bo-Staff Sweep

                // 5. KRAV MAGA
                case "KM_01": return StrikeAnimKind.OpenPalmShock;      // Palm Heel Strike
                case "KM_02": return StrikeAnimKind.FrontPushKick;      // Tactical Groin Kick
                case "KM_03": return StrikeAnimKind.ChokeOrJointLock;   // Weapon Trap & Jam
                case "KM_04": return StrikeAnimKind.OpenPalmShock;      // Throat Jab
                case "KM_05": return StrikeAnimKind.OpenPalmShock;      // Active Weapon Disarm
                case "KM_06": return StrikeAnimKind.OpenPalmShock;      // Eye Gouge
                case "KM_07": return StrikeAnimKind.StanceAuraBuff;     // Tactical Readiness
                case "KM_08": return StrikeAnimKind.HookSweep;          // Anti-Armor Hammerfist
                case "KM_09": return StrikeAnimKind.DoubleLegTakedown;  // Disarm & Takedown
                case "KM_10": return StrikeAnimKind.EightLimbsCombo;    // Lethal Neutralization (3-strike CQC)
                case "KM_Blunt": return StrikeAnimKind.StaffBluntWhirl; // Armor-Shatter Baton

                // 6. ANCIENT PANKRATION (648 BC)
                case "Pank_01": return StrikeAnimKind.DoubleLegTakedown;// Klimakismos (Ladder Hold)
                case "Pank_02": return StrikeAnimKind.FrontPushKick;    // Gastrizein (Spartan Front Kick)
                case "Pank_03": return StrikeAnimKind.ChokeOrJointLock; // Trachelizein (Neck Wrench)
                case "Pank_04": return StrikeAnimKind.HipThrowSuplex;   // Anatropi (Hoplite Hip Throw)
                case "Pank_05": return StrikeAnimKind.OpenPalmShock;    // Spartan Rib-Crusher
                case "Pank_06": return StrikeAnimKind.DoubleLegTakedown;// Phalanx Shoulder Ram
                case "Pank_07": return StrikeAnimKind.ChokeOrJointLock; // Apopnixis (Olympic Strangle)
                case "Pank_08": return StrikeAnimKind.HipThrowSuplex;   // Herakles Earth-Slam!
                case "Pank_09": return StrikeAnimKind.ChokeOrJointLock; // Bronze Joint-Breaker
                case "Pank_10": return StrikeAnimKind.EightLimbsCombo;  // Wrath of Olympia
                case "Pank_Blunt": return StrikeAnimKind.StaffBluntWhirl;// Hoplite Skull-Breaker

                // 7. BLINDFOLDED MUSHIN (CHI SAO)
                case "BM_01": return StrikeAnimKind.OpenPalmShock;      // Chi Sao Sticky Deflect
                case "BM_02": return StrikeAnimKind.StanceAuraBuff;     // Echo-Step Awareness
                case "BM_03": return StrikeAnimKind.OpenPalmShock;      // Pak Sao Bridge-Palm
                case "BM_04": return StrikeAnimKind.ChokeOrJointLock;   // Blind Nerve-Trap
                case "BM_05": return StrikeAnimKind.LowShinChop;        // Acoustic Footwork Sweep
                case "BM_06": return StrikeAnimKind.OpenPalmShock;      // Phantom Touch Disarm
                case "BM_07": return StrikeAnimKind.ChokeOrJointLock;   // Silent Chin-Na Choke
                case "BM_08": return StrikeAnimKind.OpenPalmShock;      // Heartbeat Dim Mak (shockwave!)
                case "BM_09": return StrikeAnimKind.FrontPushKick;      // Shadow Step Counter
                case "BM_10": return StrikeAnimKind.OpenPalmShock;      // Mushin: Zero-Mind Flurry
                case "BM_Blunt": return StrikeAnimKind.StaffBluntWhirl; // Blind Monk's Staff Whirl

                // 8. SAVATE (FRENCH KICKBOXING & LA CANNE)
                case "Sav_01": return StrikeAnimKind.LowShinChop;       // Coup de Pied Bas
                case "Sav_02": return StrikeAnimKind.FrontPushKick;     // Chasse Frontal
                case "Sav_03": return StrikeAnimKind.StanceWeaveBuff;   // En Garde Footwork
                case "Sav_04": return StrikeAnimKind.RoundhouseKick;    // Fouette Whip Kick
                case "Sav_05": return StrikeAnimKind.FrontPushKick;     // Chasse Lateral
                case "Sav_06": return StrikeAnimKind.FallingAxeKick;    // Revers Frontal
                case "Sav_07": return StrikeAnimKind.SpinningKick360;   // Coup de Pied Tournant
                case "Sav_08": return StrikeAnimKind.SpinningKick360;   // Fouette Saute
                case "Sav_09": return StrikeAnimKind.EightLimbsCombo;   // Enchainement de Paris
                case "Sav_10": return StrikeAnimKind.SpinningKick360;   // Grand Maitre Savateur
                case "Sav_Blunt": return StrikeAnimKind.StaffBluntWhirl;// La Canne Moulinet

                // 9. VICTORIAN BARTITSU (SECRET HYBRID)
                case "Bart_01": return StrikeAnimKind.LowShinChop;      // Savate Shin Check
                case "Bart_02": return StrikeAnimKind.JabCrossCombo;    // Queensberry Cross
                case "Bart_03": return StrikeAnimKind.StanceAuraBuff;   // Victorian Gentleman's Guard
                case "Bart_04": return StrikeAnimKind.ChokeOrJointLock; // Coat-Collar Drag
                case "Bart_05": return StrikeAnimKind.OpenPalmShock;    // London Cane Disarm
                case "Bart_06": return StrikeAnimKind.HipThrowSuplex;   // Jujutsu Hip Throw
                case "Bart_07": return StrikeAnimKind.UppercutRise;     // Savate Boot & Uppercut
                case "Bart_08": return StrikeAnimKind.ChokeOrJointLock; // Overcoat Strangle
                case "Bart_09": return StrikeAnimKind.HipThrowSuplex;   // Reichenbach Falls Throw
                case "Bart_10": return StrikeAnimKind.EightLimbsCombo;  // Grand Master of Bartitsu
                case "Bart_Blunt": return StrikeAnimKind.StaffBluntWhirl;// Baker Street Cane Strike

                // 10. WRESTLING (OLYMPIC & POWER SLAMS)
                case "Wres_01": return StrikeAnimKind.DoubleLegTakedown;// Single-Leg Shoot
                case "Wres_02": return StrikeAnimKind.LowShinChop;      // Snapmare & Arm Drag
                case "Wres_03": return StrikeAnimKind.StanceAuraBuff;   // Sprawl & Heavy Base
                case "Wres_04": return StrikeAnimKind.HipThrowSuplex;   // Fireman's Carry Slam
                case "Wres_05": return StrikeAnimKind.HipThrowSuplex;   // Belly-to-Belly Suplex
                case "Wres_06": return StrikeAnimKind.HookSweep;        // Flying Lariat
                case "Wres_07": return StrikeAnimKind.DoubleLegTakedown;// Spinebuster Slam
                case "Wres_08": return StrikeAnimKind.HipThrowSuplex;   // Greco-Roman High Arch
                case "Wres_09": return StrikeAnimKind.HipThrowSuplex;   // Thunder Powerbomb
                case "Wres_10": return StrikeAnimKind.HipThrowSuplex;   // Olympic 5-Point Grand Slam
                case "Wres_Blunt": return StrikeAnimKind.StaffBluntWhirl;// Ringside Steel Smash

                default: return StrikeAnimKind.StraightPunch;
            }
        }

        public static VictimReactKind GetVictimReactionForAnim(StrikeAnimKind anim)
        {
            switch (anim)
            {
                case StrikeAnimKind.HipThrowSuplex:    return VictimReactKind.FlippedThrow;
                case StrikeAnimKind.DoubleLegTakedown: return VictimReactKind.SlammedFlat;
                case StrikeAnimKind.ChokeOrJointLock:  return VictimReactKind.GrappleShudder;
                case StrikeAnimKind.UppercutRise:
                case StrikeAnimKind.FlyingKneeLeap:    return VictimReactKind.KnockedUp;
                case StrikeAnimKind.StanceWeaveBuff:
                case StrikeAnimKind.StanceAuraBuff:    return VictimReactKind.None;
                default:                               return VictimReactKind.StaggerBack;
            }
        }

        private static readonly List<MartialTechniqueDef> allTechniques = new List<MartialTechniqueDef>();
        private static readonly Dictionary<string, MartialTechniqueDef> byId = new Dictionary<string, MartialTechniqueDef>();

        static MartialTechniqueCatalog()
        {
            BuildBoxing();
            BuildMuayThai();
            BuildBJJ();
            BuildKarate();
            BuildKravMaga();
            BuildSavate();
            BuildWrestling();
            BuildPankration();
            BuildBlindMushin();
            BuildBartitsu();

            foreach (var t in allTechniques)
                byId[t.Id] = t;
        }

        public static IReadOnlyList<MartialTechniqueDef> All => allTechniques;

        public static MartialTechniqueDef GetById(string id) =>
            !string.IsNullOrEmpty(id) && byId.TryGetValue(id, out var def) ? def : null;

        public static List<MartialTechniqueDef> GetForStyle(MartialStyle style, bool includeBluntBonus = true)
        {
            var list = new List<MartialTechniqueDef>();
            for (int i = 0; i < allTechniques.Count; i++)
            {
                var t = allTechniques[i];
                if (t.Style == style && (includeBluntBonus || !t.RequiresBlunt))
                    list.Add(t);
            }
            return list;
        }

        public static string GetStyleLabel(MartialStyle style)
        {
            switch (style)
            {
                case MartialStyle.Boxing:          return "Boxing";
                case MartialStyle.MuayThai:        return "Muay Thai";
                case MartialStyle.BJJWrestling:    return "BJJ & Wrestling";
                case MartialStyle.KarateTaekwondo: return "Karate & Taekwondo";
                case MartialStyle.KravMaga:        return "Krav Maga";
                case MartialStyle.Savate:          return "Savate (French)";
                case MartialStyle.Wrestling:       return "Wrestling (Power)";
                case MartialStyle.Pankration:      return "Pankration (Ancient)";
                case MartialStyle.BlindMushin:     return "Mushin (Blindfolded)";
                case MartialStyle.Bartitsu:        return "Bartitsu (Victorian)";
                default:                           return style.ToString();
            }
        }

        public static Color GetStyleColor(MartialStyle style)
        {
            switch (style)
            {
                case MartialStyle.Boxing:          return new Color(0.95f, 0.42f, 0.36f);
                case MartialStyle.MuayThai:        return new Color(0.98f, 0.68f, 0.24f);
                case MartialStyle.BJJWrestling:    return new Color(0.40f, 0.72f, 0.98f);
                case MartialStyle.KarateTaekwondo: return new Color(0.92f, 0.92f, 0.96f);
                case MartialStyle.KravMaga:        return new Color(0.55f, 0.88f, 0.50f);
                case MartialStyle.Savate:          return new Color(0.32f, 0.82f, 0.94f);
                case MartialStyle.Wrestling:       return new Color(0.96f, 0.52f, 0.22f);
                case MartialStyle.Pankration:      return new Color(1.00f, 0.80f, 0.28f);
                case MartialStyle.BlindMushin:     return new Color(0.76f, 0.78f, 1.00f);
                case MartialStyle.Bartitsu:        return new Color(0.90f, 0.50f, 0.64f);
                default:                           return Color.white;
            }
        }

        public static BeltRank GetBeltRank(float mastery)
        {
            if (mastery >= 99.5f) return BeltRank.Grandmaster;
            if (mastery >= 92f)   return BeltRank.Black;
            if (mastery >= 82f)   return BeltRank.Brown;
            if (mastery >= 70f)   return BeltRank.Purple;
            if (mastery >= 55f)   return BeltRank.Blue;
            if (mastery >= 40f)   return BeltRank.Green;
            if (mastery >= 25f)   return BeltRank.Orange;
            if (mastery >= 12f)   return BeltRank.Yellow;
            return BeltRank.White;
        }

        public static string GetBeltLabel(BeltRank rank)
        {
            switch (rank)
            {
                case BeltRank.White:       return "White Belt";
                case BeltRank.Yellow:      return "Yellow Belt";
                case BeltRank.Orange:      return "Orange Belt";
                case BeltRank.Green:       return "Green Belt";
                case BeltRank.Blue:        return "Blue Belt";
                case BeltRank.Purple:      return "Purple Belt";
                case BeltRank.Brown:       return "Brown Belt";
                case BeltRank.Black:       return "Black Belt";
                case BeltRank.Grandmaster: return "Grandmaster";
                default:                   return "White Belt";
            }
        }

        public static Color GetBeltColor(BeltRank rank)
        {
            switch (rank)
            {
                case BeltRank.White:       return new Color(0.88f, 0.88f, 0.90f);
                case BeltRank.Yellow:      return new Color(0.98f, 0.88f, 0.30f);
                case BeltRank.Orange:      return new Color(0.98f, 0.56f, 0.22f);
                case BeltRank.Green:       return new Color(0.38f, 0.82f, 0.44f);
                case BeltRank.Blue:        return new Color(0.32f, 0.62f, 0.98f);
                case BeltRank.Purple:      return new Color(0.72f, 0.44f, 0.96f);
                case BeltRank.Brown:       return new Color(0.68f, 0.44f, 0.26f);
                case BeltRank.Black:       return new Color(0.28f, 0.30f, 0.35f);
                case BeltRank.Grandmaster: return new Color(1.00f, 0.82f, 0.26f);
                default:                   return Color.white;
            }
        }

        private static void Add(
            string id, MartialStyle style, int reqLvl, string label, string shortLabel,
            string desc, string callout, float dmg, float ap, int hits, int stun, int kb, int cdSec, float range,
            TechniqueEffectKind effect, bool reqBlunt = false)
        {
            allTechniques.Add(new MartialTechniqueDef
            {
                Id = id,
                Style = style,
                RequiredLevel = reqLvl,
                RequiresBlunt = reqBlunt,
                Label = label,
                ShortLabel = shortLabel,
                Description = desc,
                Callout = callout,
                BaseDamage = dmg,
                BaseArmorPen = ap,
                HitCount = hits,
                StunTicks = stun,
                KnockbackTiles = kb,
                CooldownTicks = cdSec * 60,
                Range = range,
                Effect = effect
            });
        }

        // ==================== 1. BOXING (10 Progressive Moves + 1 Blunt Bonus) ====================
        private static void BuildBoxing()
        {
            var s = MartialStyle.Boxing;
            Add("Box_01", s, 10, "Jab-Cross Flurry", "Jab-Cross", "Snap two crisp punches in rapid succession.", "1-2 COMBO!", 8f, 0.10f, 2, 30, 0, 10, 1.6f, TechniqueEffectKind.Strike);
            Add("Box_02", s, 20, "Bob & Weave", "Weave", "Enter rhythmic head-movement guard (+melee dodge & speed for 12s).", "SLIP & WEAVE!", 0f, 0f, 0, 0, 0, 18, 0f, TechniqueEffectKind.SelfBuff);
            Add("Box_03", s, 30, "Liver Rip", "Liver Rip", "Dig a vicious left hook into the ribs, doubling the target over.", "LIVER SHOT!", 14f, 0.18f, 1, 95, 0, 14, 1.6f, TechniqueEffectKind.KnockoutStun);
            Add("Box_04", s, 40, "Check Hook", "Check Hook", "Pivot off-angle and crack an incoming attacker with a sharp counter.", "CHECK HOOK!", 15f, 0.20f, 1, 60, 1, 14, 1.6f, TechniqueEffectKind.Knockback);
            Add("Box_05", s, 50, "Chin Uppercut", "Uppercut", "Explosive rising uppercut aimed straight for the jaw to stun.", "UPPERCUT!", 18f, 0.24f, 1, 130, 0, 18, 1.6f, TechniqueEffectKind.KnockoutStun);
            Add("Box_06", s, 60, "Philly Shell Guard", "Philly Shell", "Tighten shoulder-roll defense, deflecting heavy incoming blows.", "IRON GUARD!", 0f, 0f, 0, 0, 0, 22, 0f, TechniqueEffectKind.SelfBuff);
            Add("Box_07", s, 70, "Gazelle Punch", "Gazelle", "Spring forward up to 3 tiles into a leaping left-hook ambush!", "GAZELLE PUNCH!", 21f, 0.28f, 1, 90, 1, 20, 3.2f, TechniqueEffectKind.Knockback);
            Add("Box_08", s, 80, "Peek-a-Boo Rush", "Rush 3x", "Unleash a compact 3-punch inside barrage with high precision.", "PEEK-A-BOO!", 10f, 0.24f, 3, 75, 0, 22, 1.8f, TechniqueEffectKind.Strike);
            Add("Box_09", s, 90, "Dempsey Roll", "Dempsey", "Figure-eight weaving storm of 4 brutal alternating hooks!", "DEMPSEY ROLL!", 11f, 0.32f, 4, 110, 0, 28, 1.8f, TechniqueEffectKind.ArmorCrack);
            Add("Box_10", s, 100, "Iron Chin Knockout", "KO Blow", "Masterwork championship haymaker delivering massive KO stun & armor shock.", "KNOCKOUT!!", 34f, 0.42f, 1, 220, 2, 36, 1.8f, TechniqueEffectKind.KnockoutStun);
            // Blunt Weapon Bonus Move
            Add("Box_Blunt", s, 15, "Skullcracker Haymaker (Blunt)", "Skullcrack", "Blunt-integrated boxing hook leveraging weapon mass to crush helmets & stun.", "SKULLCRACKER!", 22f, 0.36f, 1, 135, 1, 16, 1.8f, TechniqueEffectKind.ArmorCrack, reqBlunt: true);
        }

        // ==================== 2. MUAY THAI (10 Progressive Moves + 1 Blunt Bonus) ====================
        private static void BuildMuayThai()
        {
            var s = MartialStyle.MuayThai;
            Add("MT_01", s, 10, "Teep Push Kick", "Teep Kick", "Snap a front push-kick into the torso to shove an enemy back.", "TEEP!", 10f, 0.12f, 1, 40, 2, 10, 1.9f, TechniqueEffectKind.Knockback);
            Add("MT_02", s, 20, "Low Calf Kick", "Low Kick", "Chop the lead leg with a shin kick, crippling enemy movement speed.", "LEG CHOP!", 12f, 0.15f, 1, 45, 0, 12, 1.8f, TechniqueEffectKind.LegCripple);
            Add("MT_03", s, 30, "Plum Clinch Knee", "Clinch Knee", "Drag the target's head down into two crushing knees to the midsection.", "CLINCH KNEE!", 11f, 0.22f, 2, 70, 0, 15, 1.6f, TechniqueEffectKind.Strike);
            Add("MT_04", s, 40, "Slashing Elbow", "Cut Elbow", "Whip a razor-sharp horizontal elbow that opens deep bleeding cuts.", "ELBOW CUT!", 16f, 0.24f, 1, 50, 0, 15, 1.6f, TechniqueEffectKind.BleedCut);
            Add("MT_05", s, 50, "Shin Check Stance", "Shin Check", "Brace iron-conditioned shins & focus for brutal counter-striking.", "IRON SHIN!", 0f, 0f, 0, 0, 0, 20, 0f, TechniqueEffectKind.SelfBuff);
            Add("MT_06", s, 60, "Switch Body Kick", "Body Kick", "Explosive switch-stance roundhouse cracking ribs through armor.", "BODY KICK!", 22f, 0.30f, 1, 80, 1, 18, 1.9f, TechniqueEffectKind.ArmorCrack);
            Add("MT_07", s, 70, "Spinning Back Elbow", "Spin Elbow", "360-degree blindside elbow causing heavy bleeding & stun.", "SPIN ELBOW!", 24f, 0.32f, 1, 115, 0, 22, 1.7f, TechniqueEffectKind.BleedCut);
            Add("MT_08", s, 80, "Flying Knee", "Fly Knee", "Launch up to 3.5 tiles across the field straight into a leaping knee!", "FLYING KNEE!", 26f, 0.35f, 1, 140, 1, 24, 3.6f, TechniqueEffectKind.KnockoutStun);
            Add("MT_09", s, 90, "Eight-Limbs Barrage", "8-Limbs", "Unrelenting 4-hit combination of punch, elbow, knee, and shin kick!", "EIGHT LIMBS!", 12f, 0.32f, 4, 90, 1, 28, 1.8f, TechniqueEffectKind.BleedCut);
            Add("MT_10", s, 100, "Tiger Knee Finisher", "Tiger Knee", "Devastating master-tier airborne knee shattering armor and crippling foes.", "TIGER KNEE!!", 36f, 0.45f, 1, 200, 2, 36, 3.2f, TechniqueEffectKind.ArmorCrack);
            // Blunt Weapon Bonus Move
            Add("MT_Blunt", s, 15, "Sweeping Staff Smash (Blunt)", "Sweep Smash", "Blunt-integrated low leg sweep followed by a heavy overhead smash.", "SWEEP SMASH!", 21f, 0.34f, 2, 85, 0, 16, 2.0f, TechniqueEffectKind.LegCripple, reqBlunt: true);
        }

        // ==================== 3. BJJ & WRESTLING (10 Progressive Moves + 1 Blunt Bonus) ====================
        private static void BuildBJJ()
        {
            var s = MartialStyle.BJJWrestling;
            Add("BJJ_01", s, 10, "Collar Tie Control", "Collar Tie", "Snap the opponent off balance with heavy wrestling hand-fighting.", "SNAP DOWN!", 9f, 0.14f, 1, 80, 0, 10, 1.6f, TechniqueEffectKind.KnockoutStun);
            Add("BJJ_02", s, 20, "Double-Leg Takedown", "Double-Leg", "Shoot up to 3 tiles and slam the target flat onto the ground!", "TAKEDOWN!", 14f, 0.22f, 1, 130, 0, 16, 3.0f, TechniqueEffectKind.KnockoutStun);
            Add("BJJ_03", s, 30, "Arm Drag & Trip", "Arm Drag", "Clear the guard and trip the opponent's legs out from under them.", "TRIP!", 11f, 0.18f, 1, 75, 0, 13, 1.7f, TechniqueEffectKind.LegCripple);
            Add("BJJ_04", s, 40, "Defensive Guard", "Grapple Grd", "Drop center of gravity for elite takedown defense & counter-control.", "BASE LOCK!", 0f, 0f, 0, 0, 0, 18, 0f, TechniqueEffectKind.SelfBuff);
            Add("BJJ_05", s, 50, "Kimura Arm Lock", "Kimura", "Hyper-extend the enemy's shoulder, severely crippling manipulation!", "ARM LOCKED!", 15f, 0.30f, 1, 90, 0, 18, 1.6f, TechniqueEffectKind.ArmCripple);
            Add("BJJ_06", s, 60, "Judo Hip Toss", "Hip Toss", "Launch an attacker cleanly over the hip 2 tiles into the dirt.", "IPPON THROW!", 19f, 0.32f, 1, 125, 2, 18, 1.6f, TechniqueEffectKind.Knockback);
            Add("BJJ_07", s, 70, "Guillotine Choke", "Guillotine", "Non-lethal front headlock choke draining consciousness cleanly!", "GUILLOTINE!", 6f, 0.50f, 1, 120, 0, 22, 1.6f, TechniqueEffectKind.NonLethalChoke);
            Add("BJJ_08", s, 80, "German Suplex", "Suplex", "Arch backward and drive an armored enemy head-first into the floor!", "SUPLEX!!", 28f, 0.44f, 1, 175, 1, 24, 1.6f, TechniqueEffectKind.ArmorCrack);
            Add("BJJ_09", s, 90, "Heel Hook", "Heel Hook", "Vicious lower-limb submission lock shredding mobility & balance.", "HEEL HOOK!", 18f, 0.42f, 1, 110, 0, 24, 1.6f, TechniqueEffectKind.LegCripple);
            Add("BJJ_10", s, 100, "Rear-Naked Choke", "RNC Sleep", "Master-level non-lethal submission putting humanoids straight to sleep for safe capture!", "CHOKED OUT!!", 4f, 0.80f, 1, 160, 0, 32, 1.6f, TechniqueEffectKind.NonLethalChoke);
            // Blunt Weapon Bonus Move
            Add("BJJ_Blunt", s, 15, "Baton Joint-Lock (Blunt)", "Joint Lock", "Use a staff, tonfa, or club as a painful leverage bar to lock the enemy's arm!", "JOINT LOCK!", 16f, 0.36f, 1, 115, 0, 16, 1.8f, TechniqueEffectKind.ArmCripple, reqBlunt: true);
        }

        // ==================== 4. KARATE & TAEKWONDO (10 Progressive Moves + 1 Blunt Bonus) ====================
        private static void BuildKarate()
        {
            var s = MartialStyle.KarateTaekwondo;
            Add("Kar_01", s, 10, "Snap Front Kick", "Front Kick", "Whip a lightning-fast front kick keeping raiders at range.", "KIAI!", 11f, 0.14f, 1, 35, 1, 9, 2.0f, TechniqueEffectKind.Knockback);
            Add("Kar_02", s, 20, "Ridge-Hand Strike", "Ridge Hand", "Whip a blazing knife-hand/ridge-hand strike into the neck.", "RIDGE HAND!", 14f, 0.20f, 1, 65, 0, 12, 1.7f, TechniqueEffectKind.Strike);
            Add("Kar_03", s, 30, "Side Thrust Kick", "Side Kick", "Drive a piston-straight side kick launching enemies 2 tiles back!", "SIDE THRUST!", 16f, 0.22f, 1, 70, 2, 14, 2.0f, TechniqueEffectKind.Knockback);
            Add("Kar_04", s, 40, "Crane Counter Stance", "Crane Stance", "Poised martial focus dramatically raising melee dodge & precision.", "ZANSHIN!", 0f, 0f, 0, 0, 0, 20, 0f, TechniqueEffectKind.SelfBuff);
            Add("Kar_05", s, 50, "Falling Axe Kick", "Axe Kick", "Bring the heel crashing down from overhead to crack heavy armor.", "AXE KICK!", 22f, 0.36f, 1, 95, 0, 18, 1.9f, TechniqueEffectKind.ArmorCrack);
            Add("Kar_06", s, 60, "Spinning Back Kick", "Back Kick", "Explosive spinning mule-kick rocketing targets 3 tiles backwards!", "BACK KICK!", 23f, 0.30f, 1, 100, 3, 20, 2.0f, TechniqueEffectKind.Knockback);
            Add("Kar_07", s, 70, "Lightning Double-Kick", "Double Kick", "Spring off the lead foot with a twin high-low aerial kick combo.", "TWIN KICK!", 14f, 0.28f, 2, 75, 1, 20, 2.4f, TechniqueEffectKind.Strike);
            Add("Kar_08", s, 80, "Tornado Kick", "Tornado!", "360-degree airborne tornado kick launching enemies across the room!", "TORNADO KICK!", 27f, 0.34f, 1, 130, 3, 25, 3.0f, TechniqueEffectKind.Knockback);
            Add("Kar_09", s, 90, "One-Inch Punch", "1-Inch AP", "Zero-windup shockwave punch delivering devastating internal armor penetration!", "ONE-INCH!!", 28f, 0.55f, 1, 145, 2, 28, 1.6f, TechniqueEffectKind.ArmorCrack);
            Add("Kar_10", s, 100, "Dragon Finisher", "Dragon Kick", "Grandmaster leaping dragon combo shattering armor & launching foes 3 tiles!", "DRAGON KICK!!", 36f, 0.48f, 2, 180, 3, 36, 3.4f, TechniqueEffectKind.Knockback);
            // Blunt Weapon Bonus Move
            Add("Kar_Blunt", s, 15, "Whirling Bo-Staff Sweep (Blunt)", "Staff Sweep", "Blunt-integrated sweeping strike that knocks enemies back with staff leverage!", "WHIRLING SWEEP!", 20f, 0.34f, 1, 90, 2, 15, 2.2f, TechniqueEffectKind.Knockback, reqBlunt: true);
        }

        // ==================== 5. KRAV MAGA (10 Progressive Moves + 1 Blunt Bonus) ====================
        private static void BuildKravMaga()
        {
            var s = MartialStyle.KravMaga;
            Add("KM_01", s, 10, "Palm Heel Strike", "Palm Heel", "Drive the base of the palm directly into the nose to stagger instantly.", "PALM STRIKE!", 11f, 0.16f, 1, 65, 1, 10, 1.6f, TechniqueEffectKind.KnockoutStun);
            Add("KM_02", s, 20, "Tactical Groin Kick", "Low Blow", "No rules on the Rim—instantly stuns & disrupts any humanoid attacker.", "LOW BLOW!", 12f, 0.25f, 1, 145, 0, 15, 1.7f, TechniqueEffectKind.KnockoutStun);
            Add("KM_03", s, 30, "Weapon Trap & Jam", "Trap Arm", "Trap the attacker's weapon arm, crippling their manipulation & aim.", "ARM TRAPPED!", 13f, 0.22f, 1, 70, 0, 15, 1.6f, TechniqueEffectKind.ArmCripple);
            Add("KM_04", s, 40, "Throat Jab", "Throat Jab", "Surgical strike to the windpipe leaving the target gasping & stunned.", "THROAT JAB!", 16f, 0.28f, 1, 125, 0, 17, 1.6f, TechniqueEffectKind.KnockoutStun);
            Add("KM_05", s, 50, "Active Weapon Disarm", "DISARM!", "Strip the enemy's gun or melee weapon right out of their hands onto the floor!", "DISARMED!!", 10f, 0.25f, 1, 80, 0, 20, 1.7f, TechniqueEffectKind.Disarm);
            Add("KM_06", s, 60, "Eye Gouge", "Eye Gouge", "Brutal close-range eye rake crippling enemy sight and combat accuracy!", "BLINDED!", 13f, 0.30f, 1, 90, 0, 20, 1.6f, TechniqueEffectKind.BlindGouge);
            Add("KM_07", s, 70, "Tactical Readiness", "CQC Focus", "Heighten close-quarters combat reflexes (+dodge, +accuracy, +armor guard).", "CQC LOCKED!", 0f, 0f, 0, 0, 0, 22, 0f, TechniqueEffectKind.SelfBuff);
            Add("KM_08", s, 80, "Anti-Armor Hammerfist", "Armor Break", "Target visor seams and joint gaps with concentrated armor-piercing blows.", "JOINT CRACK!", 24f, 0.50f, 1, 100, 0, 22, 1.7f, TechniqueEffectKind.ArmorCrack);
            Add("KM_09", s, 90, "Disarm & Takedown", "CQC Takedwn", "Strip the enemy's weapon AND slam them to the ground in one fluid motion!", "STRIP & SLAM!", 18f, 0.38f, 1, 150, 0, 26, 2.2f, TechniqueEffectKind.Disarm);
            Add("KM_10", s, 100, "Lethal Neutralization", "Neutralize", "3-strike special-forces finisher targeting vitals, armor seams, and balance!", "NEUTRALIZED!!", 16f, 0.52f, 3, 180, 1, 34, 2.0f, TechniqueEffectKind.ArmorCrack);
            // Blunt Weapon Bonus Move
            Add("KM_Blunt", s, 15, "Armor-Shatter Baton (Blunt)", "Shatter", "Blunt-integrated tactical strike that cracks heavy armor plates & disorients.", "ARMOR SHATTER!", 23f, 0.44f, 1, 110, 0, 16, 1.8f, TechniqueEffectKind.ArmorCrack, reqBlunt: true);
        }

        // ==================== 6. ANCIENT PANKRATION (LEGENDARY SECRET STYLE — 648 BC — 10 Moves + 1 Blunt Bonus) ====================
        private static void BuildPankration()
        {
            var s = MartialStyle.Pankration;
            Add("Pank_01", s, 10, "Klimakismos (Ladder Hold)", "Klimakismos", "Ancient Greek back-climbing takedown slamming and stunning the foe.", "KLIMAKISMOS!", 13f, 0.20f, 1, 90, 0, 11, 1.7f, TechniqueEffectKind.KnockoutStun);
            Add("Pank_02", s, 20, "Gastrizein (Spartan Front Kick)", "Gastrizein", "Brutal ancient solar-plexus kick rocketing enemies 2 tiles backwards!", "GASTRIZEIN!", 16f, 0.24f, 1, 65, 2, 12, 2.0f, TechniqueEffectKind.Knockback);
            Add("Pank_03", s, 30, "Trachelizein (Neck Wrench)", "Neck Wrench", "Olympic headlock choke-crank draining enemy consciousness non-lethally.", "TRACHELIZEIN!", 9f, 0.35f, 1, 110, 0, 18, 1.6f, TechniqueEffectKind.NonLethalChoke);
            Add("Pank_04", s, 40, "Anatropi (Hoplite Hip Throw)", "Anatropi", "Explosive Spartan hip-throw smashing armored targets into the dirt!", "ANATROPI!", 20f, 0.30f, 1, 130, 1, 16, 1.7f, TechniqueEffectKind.KnockoutStun);
            Add("Pank_05", s, 50, "Spartan Rib-Crusher", "Rib Crusher", "Close-quarters bone-cracking torso palm & hook crippling arm balance.", "RIB CRUSH!", 22f, 0.36f, 1, 85, 0, 17, 1.6f, TechniqueEffectKind.ArmCripple);
            Add("Pank_06", s, 60, "Phalanx Shoulder Ram", "Phalanx Ram", "Charge up to 3.5 tiles in an unstoppable hoplite ram knocking foes back!", "PHALANX RAM!", 25f, 0.42f, 1, 115, 2, 20, 3.5f, TechniqueEffectKind.Knockback);
            Add("Pank_07", s, 70, "Apopnixis (Olympic Strangle)", "Apopnixis", "Legendary ancient standing strangle putting armored foes straight to sleep!", "APOPNIXIS!", 7f, 0.65f, 1, 150, 0, 24, 1.6f, TechniqueEffectKind.NonLethalChoke);
            Add("Pank_08", s, 80, "Herakles Earth-Slam", "Earth Slam", "Titanic overhead slam sending enemies flying 3 tiles & cracking heavy plate!", "HERAKLES SLAM!", 31f, 0.50f, 1, 165, 3, 26, 1.8f, TechniqueEffectKind.ArmorCrack);
            Add("Pank_09", s, 90, "Bronze Joint-Breaker", "Joint Break", "Ruthless ancient limb-snapping lock that disarms & shatters enemy leverage!", "JOINT SNAPPED!", 26f, 0.52f, 1, 135, 0, 26, 1.7f, TechniqueEffectKind.Disarm);
            Add("Pank_10", s, 100, "Wrath of Olympia", "Olympia!!", "Legendary 3-hit Spartan grandmaster barrage shattering armor & launching foes 3 tiles!", "WRATH OF OLYMPIA!!", 19f, 0.64f, 3, 210, 3, 36, 3.2f, TechniqueEffectKind.ArmorCrack);
            // Blunt Weapon Bonus Move
            Add("Pank_Blunt", s, 15, "Hoplite Skull-Breaker (Blunt)", "Hoplite Smash", "Spartan blunt-integrated power strike shattering helmets, shields, and mechanoid plating!", "HOPLITE SMASH!", 27f, 0.54f, 1, 150, 1, 17, 1.8f, TechniqueEffectKind.ArmorCrack, reqBlunt: true);
        }

        // ==================== 7. BLINDFOLDED MUSHIN / CHI SAO (SECRET SENSORY STYLE — 10 Moves + 1 Blunt Bonus) ====================
        private static void BuildBlindMushin()
        {
            var s = MartialStyle.BlindMushin;
            Add("BM_01", s, 10, "Chi Sao Sticky Deflect", "Chi Sao", "Read enemy momentum through forearm contact and snap them off-balance.", "CHI SAO!", 11f, 0.18f, 1, 80, 0, 10, 1.6f, TechniqueEffectKind.KnockoutStun);
            Add("BM_02", s, 20, "Echo-Step Awareness", "Echo Focus", "Tune out sight completely—hyper-acute acoustic & tactile dodge stance!", "MUSHIN!", 0f, 0f, 0, 0, 0, 18, 0f, TechniqueEffectKind.SelfBuff);
            Add("BM_03", s, 30, "Pak Sao Bridge-Palm", "Pak Sao", "Slap-trap the enemy's guard by touch and drive twin crisp palm strikes.", "PAK SAO!", 10f, 0.24f, 2, 60, 0, 13, 1.6f, TechniqueEffectKind.Strike);
            Add("BM_04", s, 40, "Blind Nerve-Trap", "Nerve Trap", "Sense the attacker's wrist torque in darkness and lock their weapon arm!", "NERVE LOCK!", 15f, 0.30f, 1, 95, 0, 16, 1.6f, TechniqueEffectKind.ArmCripple);
            Add("BM_05", s, 50, "Acoustic Footwork Sweep", "Echo Sweep", "Track footsteps by sound alone to sweep the attacker's lead leg clean.", "BLIND SWEEP!", 16f, 0.26f, 1, 85, 0, 15, 1.8f, TechniqueEffectKind.LegCripple);
            Add("BM_06", s, 60, "Phantom Touch Disarm", "Ghost Disarm", "Slide along the enemy's blade or barrel by touch and strip it onto the floor!", "DISARMED!", 12f, 0.32f, 1, 95, 0, 19, 1.7f, TechniqueEffectKind.Disarm);
            Add("BM_07", s, 70, "Silent Chin-Na Choke", "Silent Choke", "Non-lethal tactile carotid pressure lock putting humanoids quietly to sleep.", "SILENT SLEEP!", 5f, 0.65f, 1, 145, 0, 22, 1.6f, TechniqueEffectKind.NonLethalChoke);
            Add("BM_08", s, 80, "Heartbeat Dim Mak", "Dim Mak", "Pinpoint blindfolded shockwave strike piercing armor seams & vitals!", "DIM MAK!", 26f, 0.56f, 1, 130, 0, 22, 1.7f, TechniqueEffectKind.ArmorCrack);
            Add("BM_09", s, 90, "Shadow Step Counter", "Shadow Step", "Close up to 3.5 tiles on pure acoustic lock and blast the target back 2 tiles!", "SHADOW STEP!", 27f, 0.44f, 1, 120, 2, 24, 3.5f, TechniqueEffectKind.Knockback);
            Add("BM_10", s, 100, "Mushin: Zero-Mind Flurry", "Zero-Mind!!", "Grandmaster 4-hit blindfolded tactile storm that shatters armor & stuns!", "ZERO-MIND!!", 14f, 0.58f, 4, 175, 1, 32, 2.2f, TechniqueEffectKind.ArmorCrack);
            // Blunt Weapon Bonus Move (iconic Blind Monk Bo Staff / Baton mastery!)
            Add("BM_Blunt", s, 15, "Blind Monk's Staff Whirl (Blunt)", "Staff Whirl", "Sweeping tactile staff or baton counter-whirl launching foes back & cracking armor!", "BLIND WHIRL!", 23f, 0.42f, 1, 115, 2, 16, 2.2f, TechniqueEffectKind.Knockback, reqBlunt: true);
        }

        // ==================== 8. SAVATE / FRENCH KICKBOXING (6th BASE STYLE — 10 Moves + La Canne Blunt Bonus) ====================
        private static void BuildSavate()
        {
            var s = MartialStyle.Savate;
            Add("Sav_01", s, 10, "Coup de Pied Bas", "Low Boot", "Snap a razor-sharp Savate boot tip into the opponent's shin to cripple mobility.", "BAS!", 11f, 0.16f, 1, 45, 0, 10, 1.9f, TechniqueEffectKind.LegCripple);
            Add("Sav_02", s, 20, "Chasse Frontal", "Chasse", "Fencing-distance piston front kick shoving incoming foes 2 tiles back!", "CHASSE!", 14f, 0.20f, 1, 55, 2, 12, 2.1f, TechniqueEffectKind.Knockback);
            Add("Sav_03", s, 30, "En Garde Footwork", "En Garde", "Light Parisian fencing-distance guard dramatically boosting dodge & counter-tempo.", "EN GARDE!", 0f, 0f, 0, 0, 0, 18, 0f, TechniqueEffectKind.SelfBuff);
            Add("Sav_04", s, 40, "Fouette (Whip Kick)", "Fouette", "Snapping boot-tip whip kick lashing around guards in twin rapid strikes.", "FOUETTE!", 12f, 0.24f, 2, 65, 0, 14, 2.1f, TechniqueEffectKind.Strike);
            Add("Sav_05", s, 50, "Chasse Lateral", "Side Chasse", "Explosive sideways hip-piston kick rocketing targets 2 tiles across the floor!", "LATERAL!", 20f, 0.28f, 1, 90, 2, 16, 2.2f, TechniqueEffectKind.Knockback);
            Add("Sav_06", s, 60, "Revers Frontal", "Revers!", "High hooking heel-arc sweep that strips the opponent's weapon clean onto the ground!", "REVERS!!", 15f, 0.30f, 1, 85, 0, 19, 2.0f, TechniqueEffectKind.Disarm);
            Add("Sav_07", s, 70, "Coup de Pied Tournant", "Spin Boot", "360-degree spinning back-boot thrust launching armored foes 3 tiles away!", "TOURNANT!", 24f, 0.34f, 1, 110, 3, 21, 2.2f, TechniqueEffectKind.Knockback);
            Add("Sav_08", s, 80, "Fouette Saute", "Leap Whip", "Spring forward up to 3.4 tiles into an airborne whip-kick ambush to the jaw!", "SAUTE!", 26f, 0.36f, 1, 140, 1, 23, 3.4f, TechniqueEffectKind.KnockoutStun);
            Add("Sav_09", s, 90, "Enchainement de Paris", "Paris 3x", "Seamless 3-hit Savate barrage: low boot, sharp cross, and armor-cracking high fouette!", "ENCHAINEMENT!", 14f, 0.42f, 3, 105, 1, 26, 2.2f, TechniqueEffectKind.ArmorCrack);
            Add("Sav_10", s, 100, "Grand Maitre Savateur", "Savateur!!", "Master-tier Parisian whip-kick storm shattering heavy armor & hurling foes 2 tiles!", "SAVATEUR!!", 35f, 0.50f, 2, 185, 2, 34, 3.2f, TechniqueEffectKind.ArmorCrack);
            // Blunt / La Canne Bonus Move
            Add("Sav_Blunt", s, 15, "La Canne Moulinet (Blunt)", "Moulinet", "Classical French walking-cane figure-8 whirl cracking armor and disorienting attackers!", "MOULINET!", 22f, 0.38f, 2, 95, 1, 16, 2.1f, TechniqueEffectKind.ArmorCrack, reqBlunt: true);
        }

        // ==================== 9. VICTORIAN BARTITSU (SECRET 3rd LEGENDARY HYBRID — 10 Moves + Cane Bonus) ====================
        private static void BuildBartitsu()
        {
            var s = MartialStyle.Bartitsu;
            Add("Bart_01", s, 10, "Savate Shin Check", "Shin Check", "Open with a crisp Victorian Savate boot tap to ruin the assailant's footing.", "SHIN CHECK!", 12f, 0.18f, 1, 60, 0, 11, 1.9f, TechniqueEffectKind.LegCripple);
            Add("Bart_02", s, 20, "Queensberry Cross", "Cross 2x", "Classic 1898 London bare-knuckle boxing 1-2 snapping cleanly into the chin.", "QUEENSBERRY!", 11f, 0.22f, 2, 85, 0, 13, 1.7f, TechniqueEffectKind.KnockoutStun);
            Add("Bart_03", s, 30, "Victorian Gentleman's Guard", "Iron Guard", "Poised cane-and-shoulder counter stance boosting melee armor & parry defense!", "STEADY ON!", 0f, 0f, 0, 0, 0, 20, 0f, TechniqueEffectKind.SelfBuff);
            Add("Bart_04", s, 40, "Coat-Collar Drag", "Collar Lock", "Twist the foe's jacket lapel into a punishing Jujutsu wrist-and-shoulder lock!", "COLLAR LOCK!", 16f, 0.30f, 1, 95, 0, 16, 1.7f, TechniqueEffectKind.ArmCripple);
            Add("Bart_05", s, 50, "London Street Disarm", "Disarm!", "Hook the attacker's weapon wrist and rip their gun or blade straight to the cobblestones!", "DISARMED!", 13f, 0.30f, 1, 90, 0, 19, 1.8f, TechniqueEffectKind.Disarm);
            Add("Bart_06", s, 60, "Jujutsu Hip Throw", "Jujutsu!", "Classic Barton-Wright Jujutsu hip throw flinging an assailant 2 tiles backward!", "JUJUTSU THROW!", 21f, 0.36f, 1, 130, 2, 18, 1.7f, TechniqueEffectKind.Knockback);
            Add("Bart_07", s, 70, "Boot & Uppercut Ambush", "Uppercut", "Close 3.2 tiles with a Savate feint into a devastating Queensberry jaw uppercut!", "ELEMENTARY!", 25f, 0.40f, 1, 150, 0, 22, 3.2f, TechniqueEffectKind.KnockoutStun);
            Add("Bart_08", s, 80, "Overcoat Strangle", "Lapel Choke", "Non-lethal Victorian Jujutsu collar choke putting troublemakers neatly to sleep!", "GOODNIGHT!", 6f, 0.70f, 1, 150, 0, 24, 1.6f, TechniqueEffectKind.NonLethalChoke);
            Add("Bart_09", s, 90, "Reichenbach Falls Throw", "Reichenbach!", "Legendary Sherlock Holmes counter-throw hurling foes 3 tiles & shattering heavy plate!", "REICHENBACH!!", 30f, 0.52f, 1, 175, 3, 26, 2.0f, TechniqueEffectKind.ArmorCrack);
            Add("Bart_10", s, 100, "Grand Master of Bartitsu", "Bartitsu!!", "Seamless 3-art Victorian finale: Savate kick, Queensberry hook, and Jujutsu slam!", "BARTITSU!!", 18f, 0.60f, 3, 200, 2, 34, 3.0f, TechniqueEffectKind.ArmorCrack);
            // Blunt / La Canne Bonus Move
            Add("Bart_Blunt", s, 15, "Baker Street Cane Parry (Blunt)", "Cane Parry", "Hook and disarm an attacker with La Canne before snapping a heavy brass-ferrule counter!", "BAKER STREET!", 24f, 0.46f, 1, 125, 1, 16, 2.1f, TechniqueEffectKind.Disarm, reqBlunt: true);
        }

        // ==================== 10. WRESTLING / OLYMPIC & POWER SLAMS (7th BASE STYLE — 10 Moves + Blunt Bonus) ====================
        private static void BuildWrestling()
        {
            var s = MartialStyle.Wrestling;
            Add("Wres_01", s, 10, "Single-Leg Shoot", "Single-Leg", "Explosive low wrestling shot sweeping the attacker straight off their feet.", "TAKEDOWN!", 11f, 0.16f, 1, 90, 0, 11, 2.4f, TechniqueEffectKind.KnockoutStun);
            Add("Wres_02", s, 20, "Snapmare & Arm Drag", "Snapmare", "Snap the opponent over the shoulder to wrench their footing and leg balance.", "SNAPMARE!", 13f, 0.20f, 1, 75, 0, 12, 1.7f, TechniqueEffectKind.LegCripple);
            Add("Wres_03", s, 30, "Sprawl & Heavy Base", "Heavy Base", "Drop hips low into an immovable wrestling sprawl (+armor guard & takedown defense).", "SPRAWL!", 0f, 0f, 0, 0, 0, 18, 0f, TechniqueEffectKind.SelfBuff);
            Add("Wres_04", s, 40, "Fireman's Carry Slam", "Fireman Slam", "Hoist the opponent across the shoulders and slam them flat into the floor!", "BODY SLAM!", 18f, 0.26f, 1, 130, 1, 15, 1.7f, TechniqueEffectKind.KnockoutStun);
            Add("Wres_05", s, 50, "Belly-to-Belly Suplex", "Belly Suplex", "Lock both arms around the torso and launch the enemy 2 tiles overhead!", "SUPLEX!", 21f, 0.30f, 1, 125, 2, 17, 1.7f, TechniqueEffectKind.Knockback);
            Add("Wres_06", s, 60, "Flying Lariat", "Lariat!", "Charge up to 3.2 tiles and flatten the target with a thunderous clothesline!", "LARIAT!!", 23f, 0.32f, 1, 120, 2, 19, 3.2f, TechniqueEffectKind.Knockback);
            Add("Wres_07", s, 70, "Spinebuster Slam", "Spinebuster", "Drive forward, lift the attacker airborne, and smash their armor straight down!", "SPINEBUSTER!", 26f, 0.42f, 1, 155, 0, 21, 2.6f, TechniqueEffectKind.ArmorCrack);
            Add("Wres_08", s, 80, "Greco-Roman High Arch", "High Arch!", "Olympic-grade high-amplitude bodylock throw flinging foes 3 tiles away!", "FIVE POINTS!", 28f, 0.44f, 1, 150, 3, 24, 1.8f, TechniqueEffectKind.Knockback);
            Add("Wres_09", s, 90, "Thunder Powerbomb", "Powerbomb!!", "Hoist an armored foe high overhead and crater them through heavy plate!", "POWERBOMB!!", 32f, 0.54f, 1, 190, 2, 27, 1.8f, TechniqueEffectKind.ArmorCrack);
            Add("Wres_10", s, 100, "Olympic Grand Slam", "Grand Slam!!", "Legendary 3-slam wrestling sequence: shoot, suplex, and earth-shaking powerbomb!", "GRAND SLAM!!", 18f, 0.56f, 3, 210, 3, 35, 2.8f, TechniqueEffectKind.ArmorCrack);
            // Blunt Weapon Bonus Move
            Add("Wres_Blunt", s, 15, "Ringside Steel Smash (Blunt)", "Steel Smash", "Heavy wrestling-style overhead blunt smash staggering foes & cracking helmets!", "STEEL SMASH!", 23f, 0.40f, 1, 135, 1, 16, 1.9f, TechniqueEffectKind.KnockoutStun, reqBlunt: true);
        }
    }
}
