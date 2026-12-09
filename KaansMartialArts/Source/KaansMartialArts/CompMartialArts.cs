using System;
using System.Collections.Generic;
using System.Linq;
using RimWorld;
using UnityEngine;
using Verse;

namespace KaansMartialArts
{
    public enum EquippedWeaponMode
    {
        Unarmed,
        Blunt,
        Sharp,
        Ranged
    }

    public enum StrikeAnimKind
    {
        StraightPunch,       // Clean jab/cross straight punch
        JabCrossCombo,       // Fast 2-3 hit alternating straight combo (Jab-Cross, Peek-a-Boo)
        HookSweep,           // Wide circular hook + hip twist + crescent arc (Liver Rip, Check Hook, KO)
        UppercutRise,        // Low dip -> explosive upward rising uppercut (Uppercut, Gazelle)
        DempseyWeave,        // Figure-8 bob-and-weave body sway + 4 alternating hooks!
        FrontPushKick,       // Lean back counterbalance + straight piston foot thrust (Teep, Front/Side/Groin/Gastrizein)
        LowShinChop,         // Low sweeping shin/foot chop across ankles (Low Calf Kick, Echo Sweep, Trip)
        RoundhouseKick,      // High-hip pivoted circular shin whip + wide crescent arc (Body Kick, Double Kick)
        SpinningKick360,     // Full 360-degree spinning body kick + airborne hop (Back Kick, Tornado, Dragon)
        FallingAxeKick,      // High overhead heel lift -> crashing downward slam + shock ring (Axe Kick)
        ClinchKnee,          // Dual hands grab neck/pull + twin rising knees (Plum Clinch Knee)
        FlyingKneeLeap,      // Airborne forward jump + leading knee strike + shockwave (Flying Knee, Tiger Knee)
        SlashingElbow,       // Tight cutting horizontal elbow slash (Slashing Elbow)
        SpinningElbow360,    // Full 360-degree spinning back elbow + crimson slash (Spinning Back Elbow)
        EightLimbsCombo,     // 4-phase Muay Thai sequence: Punch -> Elbow -> Knee -> Roundhouse Kick!
        DoubleLegTakedown,   // Low level-change bull rush + dual leg-wrap slam (Double-Leg, Phalanx Ram, Klimakismos)
        HipThrowSuplex,      // Clinch + dramatic back arch / hip pivot throwing victim overhead! (Hip Toss, Suplex, Earth-Slam)
        ChokeOrJointLock,    // Tight two-hand grappling wrap + pulsing wrench/squeeze (RNC, Guillotine, Kimura, Armbar, Heel Hook)
        OpenPalmShock,       // Crisp open palm / ridge-hand / Chi Sao flurry + internal shockwave (One-Inch, Dim Mak, Pak Sao, Palm Heel)
        StaffBluntWhirl,     // Full 360-degree whirling weapon/staff arc + shockwave (Blunt bonus moves)
        StanceWeaveBuff,     // Rhythmic boxing head-slip weave + high guard (Bob & Weave)
        StanceAuraBuff       // Poised defensive/crane/echo stance + expanding focus ring (Crane, Echo Focus, Philly Shell, Shin Check)
    }

    public enum VictimReactKind
    {
        None,
        StaggerBack,         // Snapped backward by kick / punch
        KnockedUp,           // Popped slightly up by Uppercut / Flying Knee
        SlammedFlat,         // Driven horizontally flat to the ground (Double-Leg / Takedown)
        FlippedThrow,        // Lifted in an overhead arc & flipped 180 deg upside-down! (Hip Toss / Suplex / Earth Slam)
        GrappleShudder       // Caught & shaking in choke / joint lock!
    }

    [StaticConstructorOnStartup]
    public static class MartialStyleIcons
    {
        public static readonly Texture2D Boxing          = ContentFinder<Texture2D>.Get("UI/MartialArts/Icon_Style_Boxing", false);
        public static readonly Texture2D MuayThai        = ContentFinder<Texture2D>.Get("UI/MartialArts/Icon_Style_MuayThai", false);
        public static readonly Texture2D BJJWrestling    = ContentFinder<Texture2D>.Get("UI/MartialArts/Icon_Style_BJJWrestling", false);
        public static readonly Texture2D KarateTaekwondo = ContentFinder<Texture2D>.Get("UI/MartialArts/Icon_Style_KarateTaekwondo", false);
        public static readonly Texture2D KravMaga        = ContentFinder<Texture2D>.Get("UI/MartialArts/Icon_Style_KravMaga", false);
        public static readonly Texture2D Savate          = ContentFinder<Texture2D>.Get("UI/MartialArts/Icon_Style_Savate", false);
        public static readonly Texture2D Wrestling       = ContentFinder<Texture2D>.Get("UI/MartialArts/Icon_Style_Wrestling", false);
        public static readonly Texture2D Pankration      = ContentFinder<Texture2D>.Get("UI/MartialArts/Icon_Style_Pankration", false);
        public static readonly Texture2D BlindMushin     = ContentFinder<Texture2D>.Get("UI/MartialArts/Icon_Style_BlindMushin", false);
        public static readonly Texture2D Bartitsu        = ContentFinder<Texture2D>.Get("UI/MartialArts/Icon_Style_Bartitsu", false);
        public static readonly Texture2D AutoTech        = ContentFinder<Texture2D>.Get("UI/MartialArts/Icon_AutoTech", false);

        public static Texture2D GetForStyle(MartialStyle style)
        {
            Texture2D tex;
            switch (style)
            {
                case MartialStyle.Boxing:          tex = Boxing; break;
                case MartialStyle.MuayThai:        tex = MuayThai; break;
                case MartialStyle.BJJWrestling:    tex = BJJWrestling; break;
                case MartialStyle.KarateTaekwondo: tex = KarateTaekwondo; break;
                case MartialStyle.KravMaga:        tex = KravMaga; break;
                case MartialStyle.Savate:          tex = Savate; break;
                case MartialStyle.Wrestling:       tex = Wrestling; break;
                case MartialStyle.Pankration:      tex = Pankration; break;
                case MartialStyle.BlindMushin:     tex = BlindMushin; break;
                case MartialStyle.Bartitsu:        tex = Bartitsu; break;
                default:                           tex = Boxing; break;
            }
            return tex ?? TexCommand.AttackMelee;
        }
    }

    public class CompProperties_MartialArts : CompProperties
    {
        public CompProperties_MartialArts()
        {
            compClass = typeof(CompMartialArts);
        }
    }

    public class CompMartialArts : ThingComp
    {
        private bool initialized;
        private MartialStyle activeStyle = MartialStyle.Boxing;
        private Dictionary<string, float> masteries = new Dictionary<string, float>();
        private Dictionary<string, int> cooldownUntilTick = new Dictionary<string, int>();
        private List<string> pinnedTechIds = new List<string>();
        private bool autoCastEnabled = true;
        private int fightWins;
        private int fightLosses;
        private int sparringSessions;

        // Live 60 FPS multi-limb choreography & victim reaction visual feedback
        [Unsaved] public int LastStrikeTick = -9999;
        [Unsaved] public int LastStrikeDuration = 18;
        [Unsaved] public Vector3 LastStrikeDir = Vector3.forward;
        [Unsaved] public bool LastStrikeRightHand;
        [Unsaved] public bool LastStrikeIsHeavy;
        [Unsaved] public StrikeAnimKind LastStrikeKind = StrikeAnimKind.StraightPunch;
        [Unsaved] public Color LastStrikeAccent = new Color(1.00f, 0.88f, 0.45f);
        [Unsaved] public int LastStrikeHits = 1;

        [Unsaved] public int LastVictimTick = -9999;
        [Unsaved] public int LastVictimDuration = 24;
        [Unsaved] public Vector3 LastVictimDir = Vector3.forward;
        [Unsaved] public VictimReactKind LastVictimKind = VictimReactKind.None;
        [Unsaved] private int globalCooldownUntilTick = -9999;

        public bool IsOnGlobalCooldown()
        {
            return (Find.TickManager?.TicksGame ?? 0) < globalCooldownUntilTick;
        }

        public void StartGlobalCooldown(int ticks = 270)
        {
            globalCooldownUntilTick = (Find.TickManager?.TicksGame ?? 0) + ticks;
        }

        public override void CompTick()
        {
            base.CompTick();
            Pawn p = Pawn;
            if (p == null || !p.Spawned || p.Dead || p.Downed || !p.IsHashIntervalTick(60)) return;
            if (!AutoCastEnabled || !p.IsColonistPlayerControlled) return;
            if (GetEquippedWeaponMode(out _) == EquippedWeaponMode.Ranged) return;
            if (IsOnGlobalCooldown()) return;

            // Smart autonomous gap-closer / stance / technique trigger while engaging a hostile melee target!
            if (p.CurJobDef == JobDefOf.AttackMelee && p.CurJob?.targetA.Thing is Pawn target &&
                !target.Dead && !target.Downed && target.HostileTo(p))
            {
                MartialCombatEngine.TrySmartAutoCast(p, target);
            }
        }

        public void TriggerPunchVisual(Vector3 dir, bool heavy)
        {
            // Style-aware natural melee animation even on regular vanilla melee hits!
            StrikeAnimKind kind = PickStyleDefaultMeleeAnim();
            Color col = MartialTechniqueCatalog.GetStyleColor(ActiveStyle);
            TriggerStrikeVisual(dir, kind, heavy, col, 1);
        }

        public void TriggerStrikeVisual(Vector3 dir, StrikeAnimKind kind, bool heavy, Color accent, int hits = 1)
        {
            if (dir.sqrMagnitude > 0.0001f)
            {
                dir.y = 0f;
                LastStrikeDir = dir.normalized;
            }
            LastStrikeTick = Find.TickManager?.TicksGame ?? 0;
            LastStrikeRightHand = !LastStrikeRightHand;
            LastStrikeIsHeavy = heavy;
            LastStrikeKind = kind;
            LastStrikeAccent = accent;
            LastStrikeHits = Math.Max(1, hits);
            LastStrikeDuration = GetDurationForKind(kind, heavy);
        }

        public void TriggerVictimVisual(Vector3 awayDir, VictimReactKind kind, int durationTicks = 26)
        {
            if (awayDir.sqrMagnitude > 0.0001f)
            {
                awayDir.y = 0f;
                LastVictimDir = awayDir.normalized;
            }
            LastVictimTick = Find.TickManager?.TicksGame ?? 0;
            LastVictimKind = kind;
            LastVictimDuration = durationTicks;
        }

        private StrikeAnimKind PickStyleDefaultMeleeAnim()
        {
            int roll = ((Find.TickManager?.TicksGame ?? 0) + (parent?.thingIDNumber ?? 0)) % 4;
            switch (ActiveStyle)
            {
                case MartialStyle.Boxing:
                    return roll == 0 ? StrikeAnimKind.StraightPunch
                         : roll == 1 ? StrikeAnimKind.HookSweep
                         : roll == 2 ? StrikeAnimKind.UppercutRise
                         : StrikeAnimKind.JabCrossCombo;
                case MartialStyle.MuayThai:
                    return roll == 0 ? StrikeAnimKind.LowShinChop
                         : roll == 1 ? StrikeAnimKind.SlashingElbow
                         : roll == 2 ? StrikeAnimKind.RoundhouseKick
                         : StrikeAnimKind.ClinchKnee;
                case MartialStyle.BJJWrestling:
                    return roll == 0 ? StrikeAnimKind.ChokeOrJointLock
                         : roll == 1 ? StrikeAnimKind.LowShinChop
                         : roll == 2 ? StrikeAnimKind.DoubleLegTakedown
                         : StrikeAnimKind.HookSweep;
                case MartialStyle.KarateTaekwondo:
                    return roll == 0 ? StrikeAnimKind.FrontPushKick
                         : roll == 1 ? StrikeAnimKind.RoundhouseKick
                         : roll == 2 ? StrikeAnimKind.OpenPalmShock
                         : StrikeAnimKind.LowShinChop;
                case MartialStyle.KravMaga:
                    return roll == 0 ? StrikeAnimKind.OpenPalmShock
                         : roll == 1 ? StrikeAnimKind.FrontPushKick
                         : roll == 2 ? StrikeAnimKind.SlashingElbow
                         : StrikeAnimKind.HookSweep;
                case MartialStyle.Pankration:
                    return roll == 0 ? StrikeAnimKind.FrontPushKick
                         : roll == 1 ? StrikeAnimKind.HookSweep
                         : roll == 2 ? StrikeAnimKind.OpenPalmShock
                         : StrikeAnimKind.ChokeOrJointLock;
                case MartialStyle.BlindMushin:
                    return roll == 0 ? StrikeAnimKind.OpenPalmShock
                         : roll == 1 ? StrikeAnimKind.LowShinChop
                         : roll == 2 ? StrikeAnimKind.ChokeOrJointLock
                         : StrikeAnimKind.OpenPalmShock;
                case MartialStyle.Savate:
                    return roll == 0 ? StrikeAnimKind.LowShinChop
                         : roll == 1 ? StrikeAnimKind.FrontPushKick
                         : roll == 2 ? StrikeAnimKind.RoundhouseKick
                         : StrikeAnimKind.JabCrossCombo;
                case MartialStyle.Bartitsu:
                    return roll == 0 ? StrikeAnimKind.JabCrossCombo
                         : roll == 1 ? StrikeAnimKind.LowShinChop
                         : roll == 2 ? StrikeAnimKind.ChokeOrJointLock
                         : StrikeAnimKind.StaffBluntWhirl;
                case MartialStyle.Wrestling:
                    return roll == 0 ? StrikeAnimKind.DoubleLegTakedown
                         : roll == 1 ? StrikeAnimKind.HipThrowSuplex
                         : roll == 2 ? StrikeAnimKind.HookSweep
                         : StrikeAnimKind.ChokeOrJointLock;
                default:
                    return StrikeAnimKind.StraightPunch;
            }
        }

        private static int GetDurationForKind(StrikeAnimKind kind, bool heavy)
        {
            switch (kind)
            {
                case StrikeAnimKind.DempseyWeave:      return 38;
                case StrikeAnimKind.EightLimbsCombo:   return 38;
                case StrikeAnimKind.HipThrowSuplex:    return 32;
                case StrikeAnimKind.ChokeOrJointLock:  return 34;
                case StrikeAnimKind.SpinningKick360:   return 28;
                case StrikeAnimKind.SpinningElbow360:  return 26;
                case StrikeAnimKind.FallingAxeKick:    return 28;
                case StrikeAnimKind.FlyingKneeLeap:    return 28;
                case StrikeAnimKind.DoubleLegTakedown: return 28;
                case StrikeAnimKind.ClinchKnee:        return 28;
                case StrikeAnimKind.StaffBluntWhirl:   return 28;
                case StrikeAnimKind.StanceWeaveBuff:   return 40;
                case StrikeAnimKind.StanceAuraBuff:    return 32;
                case StrikeAnimKind.JabCrossCombo:     return 26;
                case StrikeAnimKind.RoundhouseKick:    return 24;
                default:                               return heavy ? 22 : 16;
            }
        }

        public Pawn Pawn => parent as Pawn;

        public MartialStyle ActiveStyle
        {
            get { EnsureInitialized(); return activeStyle; }
            set
            {
                EnsureInitialized();
                if (!IsStyleUnlocked(value)) return;
                if (activeStyle != value)
                {
                    activeStyle = value;
                    EnsureDefaultPinsForActiveStyle();
                }
            }
        }

        public bool AutoCastEnabled
        {
            get { EnsureInitialized(); return autoCastEnabled; }
            set => autoCastEnabled = value;
        }

        public int FightWins { get => fightWins; set => fightWins = value; }
        public int FightLosses { get => fightLosses; set => fightLosses = value; }
        public int SparringSessions { get => sparringSessions; set => sparringSessions = value; }

        public float ActiveMastery => GetMastery(ActiveStyle);
        public BeltRank ActiveBelt => MartialTechniqueCatalog.GetBeltRank(ActiveMastery);

        public float HighestMastery
        {
            get
            {
                EnsureInitialized();
                float max = 0f;
                foreach (var s in MartialTechniqueCatalog.AllStyles)
                    max = Mathf.Max(max, GetMastery(s));
                return max;
            }
        }

        public void EnsureInitialized()
        {
            if (initialized) return;
            initialized = true;
            if (masteries == null) masteries = new Dictionary<string, float>();
            if (cooldownUntilTick == null) cooldownUntilTick = new Dictionary<string, int>();
            if (pinnedTechIds == null) pinnedTechIds = new List<string>();
            autoCastEnabled = MartialArtsMod.Settings?.enableAutoCastDefault ?? true;

            Pawn p = Pawn;
            if (p == null) return;

            Rand.PushState(p.thingIDNumber ^ 0x51A7BEEF);
            try
            {
                // Seed starting style from the 5 base disciplines (Ancient Pankration is a secret unlockable!)
                int melee = p.skills?.GetSkill(SkillDefOf.Melee)?.Level ?? 3;
                activeStyle = MartialTechniqueCatalog.BaseStyles[Rand.Range(0, MartialTechniqueCatalog.BaseStyles.Length)];

                bool brawler = GymExpansionBridge.HasTraitByName(p, "Brawler");
                bool nimble  = GymExpansionBridge.HasTraitByName(p, "Nimble");
                bool tough   = GymExpansionBridge.HasTraitByName(p, "Tough");

                if (nimble) activeStyle = Rand.Bool ? MartialStyle.KarateTaekwondo : MartialStyle.Boxing;
                else if (tough) activeStyle = Rand.Bool ? MartialStyle.MuayThai : MartialStyle.BJJWrestling;

                float baseMastery = Mathf.Clamp((melee - 2) * 2.2f + (brawler ? 12f : 0f) + Rand.Range(0f, 6f), 0f, 38f);
                foreach (var s in MartialTechniqueCatalog.AllStyles)
                {
                    if (MartialTechniqueCatalog.IsLegendaryStyle(s))
                    {
                        masteries[s.ToString()] = 0f;
                        continue;
                    }
                    float val = s == activeStyle ? baseMastery : Mathf.Clamp(baseMastery * 0.20f, 0f, 10f);
                    masteries[s.ToString()] = val;
                }
                EnsureDefaultPinsForActiveStyle();
            }
            finally
            {
                Rand.PopState();
            }
        }

        public float GetMastery(MartialStyle style)
        {
            EnsureInitialized();
            if (masteries != null && masteries.TryGetValue(style.ToString(), out float v)) return v;
            return 0f;
        }

        public void AddMastery(MartialStyle style, float delta, bool notifyBelt = true)
        {
            EnsureInitialized();
            if (Mathf.Approximately(delta, 0f)) return;
            float prev = GetMastery(style);
            BeltRank prevBelt = MartialTechniqueCatalog.GetBeltRank(prev);

            float speed = delta > 0f ? (MartialArtsMod.Settings?.trainingSpeedMultiplier ?? 1.0f) : 1.0f;
            float curve = delta > 0f ? GetMasteryProgressionCurve(prev) : 1.0f;
            float blindBonus = (delta > 0f && IsWearingBlindfold()) ? 1.25f : 1.0f;
            float next = Mathf.Clamp(prev + delta * speed * curve * blindBonus, 0f, 100f);
            masteries[style.ToString()] = next;

            BeltRank nextBelt = MartialTechniqueCatalog.GetBeltRank(next);
            if (notifyBelt && nextBelt > prevBelt && Pawn != null && Pawn.IsColonistPlayerControlled)
            {
                Pawn.needs?.mood?.thoughts?.memories?.TryGainMemory(MartialArtsDefOf.MA_BeltPromoted);
                Messages.Message(
                    "MA_BeltPromotedMsg".Translate(Pawn.LabelShortCap, MartialTechniqueCatalog.GetBeltLabel(nextBelt), MartialTechniqueCatalog.GetStyleLabel(style)),
                    Pawn, MessageTypeDefOf.PositiveEvent);
                if (Pawn.Map != null)
                {
                    MoteMaker.ThrowText(Pawn.DrawPos, Pawn.Map, $"{MartialTechniqueCatalog.GetBeltLabel(nextBelt).ToUpper()}!", MartialTechniqueCatalog.GetBeltColor(nextBelt), 4.0f);
                }
            }

            if (style == ActiveStyle && pinnedTechIds.Count < 4)
            {
                EnsureDefaultPinsForActiveStyle();
            }
        }

        public static float GetMasteryProgressionCurve(float currentMastery)
        {
            if (currentMastery < 30f) return 1.00f; // Fast early belts (White -> Orange)
            if (currentMastery < 60f) return 0.72f; // Solid mid-tier (Green -> Blue)
            if (currentMastery < 80f) return 0.50f; // Dedicated climb to Lv.80 (Purple)
            if (currentMastery < 92f) return 0.38f; // Prestigious climb to Black Belt (Brown)
            return 0.28f;                           // True Grandmaster pinnacle (Black -> 100)
        }

        public void SetMasteryDirect(MartialStyle style, float value)
        {
            EnsureInitialized();
            masteries[style.ToString()] = Mathf.Clamp(value, 0f, 100f);
            if (style == ActiveStyle) EnsureDefaultPinsForActiveStyle();
        }

        public EquippedWeaponMode GetEquippedWeaponMode(out ThingWithComps primary)
        {
            primary = Pawn?.equipment?.Primary;
            if (primary == null) return EquippedWeaponMode.Unarmed;
            if (primary.def.IsRangedWeapon) return EquippedWeaponMode.Ranged;

            // Spiked Grappler Rings & Brass Knuckles count as full Blunt/Fist martial weapons so grapplers keep full Blunt bonus moves!
            string defName = primary.def.defName;
            if (defName == "MA_SpikedGrapplerRings" || defName == "MA_BrassKnuckles" || defName == "MA_LaCanne")
                return EquippedWeaponMode.Blunt;

            if (primary.def.tools != null && primary.def.tools.Count > 0)
            {
                bool hasBlunt = false;
                bool hasSharp = false;
                for (int i = 0; i < primary.def.tools.Count; i++)
                {
                    Tool tool = primary.def.tools[i];
                    if (tool?.capacities == null) continue;
                    for (int c = 0; c < tool.capacities.Count; c++)
                    {
                        string dn = tool.capacities[c]?.defName ?? "";
                        if (dn == "Blunt" || dn == "Poke") hasBlunt = true;
                        else if (dn == "Cut" || dn == "Stab" || dn == "Scratch" || dn == "Bite") hasSharp = true;
                    }
                }
                if (hasBlunt && !hasSharp) return EquippedWeaponMode.Blunt;
                if (hasSharp) return EquippedWeaponMode.Sharp;
            }
            return EquippedWeaponMode.Blunt;
        }

        public bool IsWearingBlindfold()
        {
            var worn = Pawn?.apparel?.WornApparel;
            if (worn == null) return false;
            for (int i = 0; i < worn.Count; i++)
            {
                string dn = worn[i]?.def?.defName;
                if (dn == "MA_CombatBlindfold" || dn == "Apparel_Blindfold") return true;
            }
            return false;
        }

        public bool IsBlindfoldedOrBlind()
        {
            if (IsWearingBlindfold()) return true;
            float sight = Pawn?.health?.capacities?.GetLevel(PawnCapacityDefOf.Sight) ?? 1f;
            return sight <= 0.30f;
        }

        public bool IsBlindMushinSensoryActive()
        {
            return ActiveStyle == MartialStyle.BlindMushin && IsBlindfoldedOrBlind();
        }

        public bool IsStyleUnlocked(MartialStyle style)
        {
            if (!MartialTechniqueCatalog.IsLegendaryStyle(style)) return true;
            if (GetMastery(style) >= 0.5f) return true;

            if (style == MartialStyle.Pankration)
            {
                if (MartialArtsDefOf.MA_Res_AncientPankration == null || !MartialArtsDefOf.MA_Res_AncientPankration.IsFinished)
                    return false;
                foreach (var baseStyle in MartialTechniqueCatalog.BaseStyles)
                    if (GetMastery(baseStyle) >= 80f) return true;
                return false;
            }

            if (style == MartialStyle.BlindMushin)
            {
                if (MartialArtsDefOf.MA_Res_BlindMushin == null || !MartialArtsDefOf.MA_Res_BlindMushin.IsFinished)
                    return false;
                if (IsBlindfoldedOrBlind()) return true;
                foreach (var baseStyle in MartialTechniqueCatalog.BaseStyles)
                    if (GetMastery(baseStyle) >= 60f) return true;
                return false;
            }

            if (style == MartialStyle.Bartitsu)
            {
                if (MartialArtsDefOf.MA_Res_VictorianBartitsu == null || !MartialArtsDefOf.MA_Res_VictorianBartitsu.IsFinished)
                    return false;
                int count50 = 0;
                foreach (var baseStyle in MartialTechniqueCatalog.BaseStyles)
                    if (GetMastery(baseStyle) >= 50f) count50++;
                if (count50 >= 2) return true;
                return GetMastery(MartialStyle.Boxing) >= 70f
                    || GetMastery(MartialStyle.Savate) >= 70f
                    || GetMastery(MartialStyle.BJJWrestling) >= 70f;
            }
            return true;
        }

        public string GetStyleLockReason(MartialStyle style)
        {
            if (IsStyleUnlocked(style)) return null;
            if (style == MartialStyle.Pankration)
            {
                bool resDone = MartialArtsDefOf.MA_Res_AncientPankration != null && MartialArtsDefOf.MA_Res_AncientPankration.IsFinished;
                bool hasMaster = false;
                foreach (var b in MartialTechniqueCatalog.BaseStyles)
                    if (GetMastery(b) >= 80f) { hasMaster = true; break; }

                if (!resDone && !hasMaster)
                    return "Secret Ancient Style: Research 'Ancient Pankration Scrolls' AND reach Lv.80+ mastery in any discipline to unlock!";
                if (!resDone)
                    return "Secret Ancient Style: Finish 'Ancient Pankration Scrolls' research to unlock!";
                return "Secret Ancient Style: Reach Lv.80+ mastery in any base discipline to unlock for this fighter!";
            }
            if (style == MartialStyle.BlindMushin)
            {
                bool resDone = MartialArtsDefOf.MA_Res_BlindMushin != null && MartialArtsDefOf.MA_Res_BlindMushin.IsFinished;
                if (!resDone)
                    return "Secret Sensory Style: Research 'Blindfolded Mushin & Chi Sao' and wear a Combat Blindfold (or reach Lv.60+ in any style / be blind) to unlock!";
                return "Secret Sensory Style: Equip a Combat Blindfold (or be blind / reach Lv.60+ in any discipline) to unlock!";
            }
            if (style == MartialStyle.Bartitsu)
            {
                bool resDone = MartialArtsDefOf.MA_Res_VictorianBartitsu != null && MartialArtsDefOf.MA_Res_VictorianBartitsu.IsFinished;
                if (!resDone)
                    return "Secret Victorian Style: Research 'Victorian Bartitsu Manuals' AND reach Lv.50+ in any 2 base styles (or Lv.70+ in Boxing, Savate, or BJJ) to unlock!";
                return "Secret Victorian Style: Reach Lv.50+ in any 2 base disciplines (or Lv.70+ in Boxing, Savate, or BJJ & Wrestling) to unlock!";
            }
            return null;
        }

        public bool IsTechniqueUnlocked(MartialTechniqueDef tech)
        {
            if (tech == null) return false;
            if (!IsStyleUnlocked(tech.Style)) return false;
            float m = GetMastery(tech.Style);
            if (m + 0.001f < tech.RequiredLevel) return false;
            if (tech.RequiresBlunt)
            {
                if (!(MartialArtsMod.Settings?.enableBluntWeaponSynergy ?? true)) return false;
                return GetEquippedWeaponMode(out _) == EquippedWeaponMode.Blunt;
            }
            return true;
        }

        public List<MartialTechniqueDef> GetUnlockedForActiveStyle()
        {
            var list = MartialTechniqueCatalog.GetForStyle(ActiveStyle, includeBluntBonus: true);
            var result = new List<MartialTechniqueDef>();
            for (int i = 0; i < list.Count; i++)
                if (IsTechniqueUnlocked(list[i])) result.Add(list[i]);
            return result;
        }

        public bool IsOnCooldown(MartialTechniqueDef tech, out int ticksRemaining)
        {
            ticksRemaining = 0;
            if (tech == null || cooldownUntilTick == null) return false;
            if (cooldownUntilTick.TryGetValue(tech.Id, out int until))
            {
                ticksRemaining = until - Find.TickManager.TicksGame;
                return ticksRemaining > 0;
            }
            return false;
        }

        public void StartCooldown(MartialTechniqueDef tech)
        {
            if (tech == null) return;
            if (cooldownUntilTick == null) cooldownUntilTick = new Dictionary<string, int>();
            GymPhysiqueSnapshot snap = GymExpansionBridge.GetSnapshot(Pawn);
            // Lean Athletes recover technique cooldowns 12% faster!
            float cdMult = snap.IsLeanBuild ? 0.88f : 1.0f;
            cooldownUntilTick[tech.Id] = Find.TickManager.TicksGame + Mathf.RoundToInt(tech.CooldownTicks * cdMult);
        }

        public bool IsPinned(string techId) => pinnedTechIds != null && pinnedTechIds.Contains(techId);

        public void TogglePin(string techId)
        {
            EnsureInitialized();
            if (pinnedTechIds.Contains(techId))
            {
                pinnedTechIds.Remove(techId);
                return;
            }
            if (pinnedTechIds.Count >= 4)
                pinnedTechIds.RemoveAt(0);
            pinnedTechIds.Add(techId);
        }

        private void EnsureDefaultPinsForActiveStyle()
        {
            if (pinnedTechIds == null) pinnedTechIds = new List<string>();
            pinnedTechIds.RemoveAll(id =>
            {
                var t = MartialTechniqueCatalog.GetById(id);
                return t == null || t.Style != activeStyle;
            });

            var unlocked = GetUnlockedForActiveStyle();
            // Auto-pin the highest unlocked moves up to 4 so the Drafted bar is immediately ready!
            for (int i = unlocked.Count - 1; i >= 0 && pinnedTechIds.Count < 4; i--)
            {
                if (!pinnedTechIds.Contains(unlocked[i].Id))
                    pinnedTechIds.Add(unlocked[i].Id);
            }
        }

        // ==================== COMBAT STAT SCALING & GYM EXPANSION SYNERGY ====================

        /// <summary>
        /// Progressive Armor Penetration scaling with Style Mastery Level AND Heavyweight / Super Heavyweight mass!
        /// </summary>
        public float GetArmorPenetrationBonus()
        {
            if (!(MartialArtsMod.Settings?.enableHeavyweightArmorPen ?? true)) return 0f;
            float masteryFrac = ActiveMastery / 100f; // 0..1
            float levelAP = masteryFrac * 0.16f;      // Up to +16% AP from Black Belt / Grandmaster technique
            if (ActiveStyle == MartialStyle.Pankration || ActiveStyle == MartialStyle.Bartitsu) levelAP += 0.03f;
            if (IsBlindMushinSensoryActive()) levelAP += 0.05f * (0.35f + 0.65f * masteryFrac);

            GymPhysiqueSnapshot snap = GymExpansionBridge.GetSnapshot(Pawn);
            float weightAP = 0f;
            if (snap.WeightClass == WeightClass.Middleweight)          weightAP = 0.03f * masteryFrac;
            else if (snap.WeightClass == WeightClass.Heavyweight)      weightAP = 0.08f * (0.35f + 0.65f * masteryFrac);
            else if (snap.WeightClass == WeightClass.SuperHeavyweight) weightAP = 0.14f * (0.40f + 0.60f * masteryFrac);

            if (snap.IsEnhanced) weightAP += 0.03f;
            if (ActiveStyle == MartialStyle.KravMaga || ActiveStyle == MartialStyle.KarateTaekwondo || ActiveStyle == MartialStyle.Savate || ActiveStyle == MartialStyle.Wrestling)
                levelAP += 0.025f * masteryFrac;

            return Mathf.Clamp(levelAP + weightAP, 0f, 0.34f);
        }

        public float GetPassiveMeleeDamageMultiplier()
        {
            if (!(MartialArtsMod.Settings?.enablePassiveCombatBonuses ?? true)) return 1f;
            EquippedWeaponMode mode = GetEquippedWeaponMode(out ThingWithComps primary);
            if (mode == EquippedWeaponMode.Ranged) return 1f;

            float m = ActiveMastery / 100f;
            float sensoryBoost = IsBlindMushinSensoryActive() ? (0.05f + 0.07f * m) : 0f;
            string eqDef = primary?.def?.defName ?? "";
            float signatureBonus = 0f;
            if (eqDef == "MA_LaCanne" && (ActiveStyle == MartialStyle.Savate || ActiveStyle == MartialStyle.Bartitsu))
                signatureBonus = 0.12f;
            else if (eqDef == "MA_SpikedGrapplerRings" && (ActiveStyle == MartialStyle.BJJWrestling || ActiveStyle == MartialStyle.Wrestling || ActiveStyle == MartialStyle.Pankration || ActiveStyle == MartialStyle.MuayThai || ActiveStyle == MartialStyle.Bartitsu))
                signatureBonus = 0.10f;

            if (mode == EquippedWeaponMode.Unarmed)
            {
                // Unarmed Black Belts rival an Excellent Steel Longsword/Mace without outclassing ultratech blades
                GymPhysiqueSnapshot snap = GymExpansionBridge.GetSnapshot(Pawn);
                float punchBonus = snap.FromGymExpansion ? Mathf.Clamp((snap.PunchForceKgf - 200f) / 1800f, 0f, 0.12f) : 0f;
                return 1f + m * 0.34f + punchBonus + sensoryBoost;
            }
            if (mode == EquippedWeaponMode.Blunt && (MartialArtsMod.Settings?.enableBluntWeaponSynergy ?? true))
            {
                return 1f + m * 0.16f + sensoryBoost * 0.70f + signatureBonus;
            }
            if (mode == EquippedWeaponMode.Sharp && (MartialArtsMod.Settings?.enableSharpWeaponSynergy ?? true))
            {
                float sharpScale = (ActiveStyle == MartialStyle.KravMaga || ActiveStyle == MartialStyle.KarateTaekwondo) ? 0.11f : 0.08f;
                return 1f + m * sharpScale + sensoryBoost * 0.55f + signatureBonus;
            }
            return 1f;
        }

        public float GetPassiveDodgeOffset()
        {
            if (!(MartialArtsMod.Settings?.enablePassiveCombatBonuses ?? true)) return 0f;
            EquippedWeaponMode mode = GetEquippedWeaponMode(out _);
            if (mode == EquippedWeaponMode.Ranged) return 0f;

            float m = ActiveMastery / 100f;
            float styleMult = (ActiveStyle == MartialStyle.Boxing || ActiveStyle == MartialStyle.KarateTaekwondo || ActiveStyle == MartialStyle.BlindMushin || ActiveStyle == MartialStyle.Savate) ? 1.20f
                            : (ActiveStyle == MartialStyle.Bartitsu ? 1.15f : 1.0f);
            GymPhysiqueSnapshot snap = GymExpansionBridge.GetSnapshot(Pawn);
            float leanBonus = snap.IsLeanBuild ? 1.8f * m : 0f;
            float blindSensoryDodge = IsBlindMushinSensoryActive() ? (3.0f + 5.0f * m) : 0f;
            float modeFactor = mode == EquippedWeaponMode.Unarmed ? 1.0f : (mode == EquippedWeaponMode.Blunt ? 0.78f : 0.58f);
            return (m * 5.2f * styleMult + leanBonus + blindSensoryDodge) * modeFactor;
        }

        /// <summary>
        /// Restores Sight-penalty loss on Melee Hit & Dodge when fighting Blindfolded/Blind in Mushin stance!
        /// </summary>
        public float GetBlindSenseMultiplier(bool isHitChance)
        {
            if (!IsBlindMushinSensoryActive()) return 1f;
            if (GetEquippedWeaponMode(out _) == EquippedWeaponMode.Ranged) return 1f;
            float sight = Mathf.Clamp01(Pawn?.health?.capacities?.GetLevel(PawnCapacityDefOf.Sight) ?? 1f);
            if (sight >= 0.95f) return 1f;
            float m = ActiveMastery / 100f;
            float floor = isHitChance ? 0.22f : 0.50f;
            float vanillaFactor = Mathf.Lerp(floor, 1.0f, sight);
            float fullRestore = 1.0f / Mathf.Max(floor, vanillaFactor);
            return Mathf.Lerp(1.0f, fullRestore, 0.55f + 0.45f * m);
        }

        // ==================== DRAFTED GIZMOS (CLEAN PINNED BAR + EXPANDABLE 10-MOVE MENU!) ====================

        public override IEnumerable<Gizmo> CompGetGizmosExtra()
        {
            Pawn p = Pawn;
            if (p == null || !p.Drafted || !p.IsColonistPlayerControlled || p.Dead || p.Downed)
                yield break;

            EnsureInitialized();
            EquippedWeaponMode mode = GetEquippedWeaponMode(out _);
            if (mode == EquippedWeaponMode.Ranged) yield break;

            // 1. Render up to 4 Pinned Active Techniques directly on the Drafted bar
            var unlocked = GetUnlockedForActiveStyle();
            int shown = 0;
            for (int i = 0; i < pinnedTechIds.Count && shown < 4; i++)
            {
                MartialTechniqueDef tech = MartialTechniqueCatalog.GetById(pinnedTechIds[i]);
                if (tech == null || !IsTechniqueUnlocked(tech)) continue;
                shown++;
                yield return BuildTechniqueGizmo(p, tech);
            }

            // If wielding a Blunt weapon and the Blunt bonus move isn't pinned yet, surface it directly!
            if (mode == EquippedWeaponMode.Blunt)
            {
                var bluntMove = unlocked.FirstOrDefault(t => t.RequiresBlunt);
                if (bluntMove != null && !IsPinned(bluntMove.Id))
                {
                    yield return BuildTechniqueGizmo(p, bluntMove);
                }
            }

            // 2. Compact expandable "All Techniques" menu gizmo (access all 10 style moves without cluttering HUD!)
            if (unlocked.Count > 0)
            {
                yield return new Command_Action
                {
                    defaultLabel = $"Techniques ({unlocked.Count})",
                    defaultDesc = $"Open full list of unlocked {MartialTechniqueCatalog.GetStyleLabel(ActiveStyle)} techniques ({unlocked.Count} ready). Pin your 4 favorites in the Martial Arts tab!",
                    icon = MartialStyleIcons.GetForStyle(ActiveStyle),
                    defaultIconColor = MartialTechniqueCatalog.GetStyleColor(ActiveStyle),
                    action = () =>
                    {
                        var opts = new List<FloatMenuOption>();
                        foreach (var tech in unlocked)
                        {
                            bool cd = IsOnCooldown(tech, out int rem);
                            string lbl = cd
                                ? $"{tech.Label} (CD: {Mathf.CeilToInt(rem / 60f)}s)"
                                : $"{tech.Label} [Lv.{tech.RequiredLevel}]";
                            MartialTechniqueDef captured = tech;
                            opts.Add(new FloatMenuOption(lbl, cd ? (Action)null : () => TriggerTechniqueSelection(p, captured)));
                        }
                        Find.WindowStack.Add(new FloatMenu(opts));
                    }
                };
            }

            // 3. Quick Style Switch + Auto-Cast Toggle
            yield return new Command_Action
            {
                defaultLabel = MartialTechniqueCatalog.GetStyleLabel(ActiveStyle),
                defaultDesc = $"Active Fighting Style: {MartialTechniqueCatalog.GetStyleLabel(ActiveStyle)} ({MartialTechniqueCatalog.GetBeltLabel(ActiveBelt)}, {ActiveMastery:F0}/100).\nClick to switch fighting stance immediately.",
                icon = MartialStyleIcons.GetForStyle(ActiveStyle),
                defaultIconColor = MartialTechniqueCatalog.GetStyleColor(ActiveStyle),
                action = () =>
                {
                    var opts = new List<FloatMenuOption>();
                    foreach (var s in MartialTechniqueCatalog.AllStyles)
                    {
                        MartialStyle captured = s;
                        float m = GetMastery(s);
                        opts.Add(new FloatMenuOption(
                            $"{MartialTechniqueCatalog.GetStyleLabel(s)} — {MartialTechniqueCatalog.GetBeltLabel(MartialTechniqueCatalog.GetBeltRank(m))} ({m:F0})",
                            () => ActiveStyle = captured));
                    }
                    Find.WindowStack.Add(new FloatMenu(opts));
                }
            };

            yield return new Command_Toggle
            {
                defaultLabel = "Auto-Tech",
                defaultDesc = "Automatically weave unlocked Martial Arts techniques during melee combat.",
                icon = MartialStyleIcons.AutoTech ?? TexCommand.FireAtWill,
                defaultIconColor = new Color(0.92f, 0.95f, 1.00f),
                isActive = () => AutoCastEnabled,
                toggleAction = () => AutoCastEnabled = !AutoCastEnabled
            };
        }

        private Command_Action BuildTechniqueGizmo(Pawn pawn, MartialTechniqueDef tech)
        {
            bool onCd = IsOnCooldown(tech, out int remTicks);
            Color styleCol = MartialTechniqueCatalog.GetStyleColor(tech.Style);
            if (tech.Effect == TechniqueEffectKind.SelfBuff)
                styleCol = Color.Lerp(styleCol, Color.white, 0.35f);

            var cmd = new Command_Action
            {
                defaultLabel = onCd ? $"{tech.ShortLabel} ({Mathf.CeilToInt(remTicks / 60f)}s)" : tech.ShortLabel,
                defaultDesc = $"{tech.Label} [{MartialTechniqueCatalog.GetStyleLabel(tech.Style)} Lv.{tech.RequiredLevel}]\n{tech.Description}\n\nBase Dmg: {tech.BaseDamage:F0} × {Math.Max(1, tech.HitCount)} | Cooldown: {tech.CooldownTicks / 60}s | Range: {(tech.Range <= 0.1f ? "Self" : $"{tech.Range:F1} tiles")}",
                icon = MartialStyleIcons.GetForStyle(tech.Style),
                defaultIconColor = styleCol,
                Disabled = onCd,
                disabledReason = onCd ? $"Recharging ({Mathf.CeilToInt(remTicks / 60f)}s)" : null,
                action = () => TriggerTechniqueSelection(pawn, tech)
            };
            return cmd;
        }

        private void TriggerTechniqueSelection(Pawn caster, MartialTechniqueDef tech)
        {
            if (tech.Effect == TechniqueEffectKind.SelfBuff)
            {
                MartialCombatEngine.ExecuteTechnique(caster, caster, tech, this);
                return;
            }

            // If already engaged in melee with a hostile target in range, fire immediately OR allow clicking target!
            TargetingParameters tp = new TargetingParameters
            {
                canTargetPawns = true,
                canTargetBuildings = false,
                canTargetLocations = false,
                validator = t => t.Thing is Pawn target && target != caster && !target.Dead &&
                                 target.Position.DistanceTo(caster.Position) <= tech.Range + 0.6f
            };
            Find.Targeter.BeginTargeting(tp, localTarget =>
            {
                if (localTarget.Thing is Pawn target)
                {
                    MartialCombatEngine.ExecuteTechnique(caster, target, tech, this);
                }
            }, caster);
        }

        public override void PostExposeData()
        {
            base.PostExposeData();
            Scribe_Values.Look(ref initialized, "ma_initialized", false);
            Scribe_Values.Look(ref activeStyle, "ma_activeStyle", MartialStyle.Boxing);
            Scribe_Collections.Look(ref masteries, "ma_masteries", LookMode.Value, LookMode.Value);
            Scribe_Collections.Look(ref cooldownUntilTick, "ma_cooldowns", LookMode.Value, LookMode.Value);
            Scribe_Collections.Look(ref pinnedTechIds, "ma_pinnedTechs", LookMode.Value);
            Scribe_Values.Look(ref autoCastEnabled, "ma_autoCast", true);
            Scribe_Values.Look(ref fightWins, "ma_fightWins", 0);
            Scribe_Values.Look(ref fightLosses, "ma_fightLosses", 0);
            Scribe_Values.Look(ref sparringSessions, "ma_sparringSessions", 0);

            if (Scribe.mode == LoadSaveMode.PostLoadInit)
            {
                if (masteries == null) masteries = new Dictionary<string, float>();
                if (cooldownUntilTick == null) cooldownUntilTick = new Dictionary<string, int>();
                if (pinnedTechIds == null) pinnedTechIds = new List<string>();
            }
        }
    }
}
