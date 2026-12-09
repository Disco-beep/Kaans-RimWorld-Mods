using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using HarmonyLib;
using RimWorld;
using UnityEngine;
using Verse;

namespace KaansMartialArts
{
    public enum MartialStatKind
    {
        MeleeDamageFactor,
        MeleeDodgeChance,
        MeleeHitChance
    }

    public class StatPart_MartialArts : StatPart
    {
        public MartialStatKind statKind;

        public StatPart_MartialArts() { }
        public StatPart_MartialArts(MartialStatKind kind) { statKind = kind; }

        public override void TransformValue(StatRequest req, ref float val)
        {
            if (!req.HasThing || !(req.Thing is Pawn p) || !p.RaceProps.Humanlike) return;
            CompMartialArts ma = p.GetComp<CompMartialArts>();
            if (ma == null) return;

            if (statKind == MartialStatKind.MeleeDamageFactor)
                val *= ma.GetPassiveMeleeDamageMultiplier();
            else if (statKind == MartialStatKind.MeleeDodgeChance)
            {
                val *= ma.GetBlindSenseMultiplier(isHitChance: false);
                val += ma.GetPassiveDodgeOffset();
            }
            else if (statKind == MartialStatKind.MeleeHitChance)
            {
                float blindMult = ma.GetBlindSenseMultiplier(isHitChance: true);
                if (blindMult > 1.005f)
                {
                    val *= blindMult;
                    val += 2.0f + 4.0f * (ma.ActiveMastery / 100f);
                }
            }
        }

        public override string ExplanationPart(StatRequest req)
        {
            if (!req.HasThing || !(req.Thing is Pawn p) || !p.RaceProps.Humanlike) return null;
            CompMartialArts ma = p.GetComp<CompMartialArts>();
            if (ma == null) return null;

            string style = MartialTechniqueCatalog.GetStyleLabel(ma.ActiveStyle);
            string belt  = MartialTechniqueCatalog.GetBeltLabel(ma.ActiveBelt);

            if (statKind == MartialStatKind.MeleeDamageFactor)
            {
                float mult = ma.GetPassiveMeleeDamageMultiplier();
                if (Mathf.Abs(mult - 1f) < 0.005f) return null;
                return $"{style} ({belt}): x{mult:F2}";
            }
            if (statKind == MartialStatKind.MeleeDodgeChance)
            {
                float off = ma.GetPassiveDodgeOffset();
                float bm = ma.GetBlindSenseMultiplier(isHitChance: false);
                if (Mathf.Abs(off) < 0.05f && bm <= 1.005f) return null;
                return bm > 1.005f
                    ? $"{style} Blind Sense ({belt}): x{bm:F2}, +{off:F1}"
                    : $"{style} ({belt}): +{off:F1}";
            }
            if (statKind == MartialStatKind.MeleeHitChance)
            {
                float bm = ma.GetBlindSenseMultiplier(isHitChance: true);
                if (bm <= 1.005f) return null;
                float bonus = 2.0f + 4.0f * (ma.ActiveMastery / 100f);
                return $"{style} Blind Sense ({belt}): x{bm:F2} Sight negated, +{bonus:F1}";
            }
            return null;
        }
    }

    [StaticConstructorOnStartup]
    public static class MartialArtsBootstrap
    {
        public static bool IsCombatMotionActive { get; private set; }

        static MartialArtsBootstrap()
        {
            IsCombatMotionActive = AccessTools.TypeByName("CombatMotion.WeaponMotionExtension") != null
                                || ModsConfig.IsActive("choco.combatmotion");
            var harmony = new Harmony("kaan.martialarts");
            ApplyHarmonyPatchesSafely(harmony);
            InjectCompAndTabToHumanlikes();
            InjectStatParts();
            LongEventHandler.ExecuteWhenFinished(MergeGymAndDojoTabsIfBothInstalled);
            Log.Message($"[Kaan's Martial Arts] Initialized 10 styles (110 techniques, incl. French Savate, Power Wrestling, secret Ancient Pankration, Blindfolded Mushin & Victorian Bartitsu), multi-limb choreography, live 2-pawn sparring, Blunt/Sharp/Grappler synergy & balanced auto-cast (Gym Expansion: {(GymExpansionBridge.IsGymExpansionActive ? "ACTIVE" : "Standalone")}, Combat Motion & Parry: {(IsCombatMotionActive ? "COMPAT ACTIVE" : "Standalone")}).");
        }

        private static void MergeGymAndDojoTabsIfBothInstalled()
        {
            try
            {
                if (!GymExpansionBridge.IsGymExpansionActive) return;

                MainButtonDef gymTab  = DefDatabase<MainButtonDef>.GetNamedSilentFail("GymExp_MainTab");
                MainButtonDef dojoTab = DefDatabase<MainButtonDef>.GetNamedSilentFail("MA_DojoTab");
                if (gymTab == null || dojoTab == null) return;

                dojoTab.buttonVisible = false;
                gymTab.label = "gym & dojo";
                gymTab.description = "Open the unified Gym Expansion & Colony Dojo Hub side by side to manage physiques, PRs, steroids, fighting styles, belts, Lifting Meets, and Fight Nights.";
                gymTab.tabWindowClass = typeof(MainTabWindow_GymDojoHub);

                // Clear cached MainTabWindow instance so RimWorld instantiates the unified hub
                FieldInfo cachedField = AccessTools.Field(typeof(MainButtonDef), "tabWindowInt");
                cachedField?.SetValue(gymTab, null);

                Log.Message("[Kaan's Martial Arts] Unified 'Gym & Dojo' side-by-side hub activated (merged GymExp_MainTab + MA_DojoTab).");
            }
            catch (Exception ex)
            {
                Log.Warning($"[Kaan's Martial Arts] Could not merge Gym & Dojo tabs: {ex.Message}");
            }
        }

        private static void ApplyHarmonyPatchesSafely(Harmony harmony)
        {
            Assembly asm = typeof(MartialArtsBootstrap).Assembly;
            foreach (Type type in AccessTools.GetTypesFromAssembly(asm))
            {
                if (type.GetCustomAttributes(typeof(HarmonyPatch), inherit: true).Length == 0) continue;
                try
                {
                    harmony.CreateClassProcessor(type).Patch();
                }
                catch (Exception ex)
                {
                    Log.Warning($"[Kaan's Martial Arts] Optional Harmony patch skipped for {type.Name}: {ex.Message}");
                }
            }
        }

        private static void InjectCompAndTabToHumanlikes()
        {
            InspectTabBase maTab = InspectTabManager.GetSharedInstance(typeof(ITab_Pawn_MartialArts));
            foreach (ThingDef def in DefDatabase<ThingDef>.AllDefsListForReading)
            {
                if (def?.race == null || !def.race.Humanlike) continue;
                if (def.comps == null) def.comps = new List<CompProperties>();
                if (!def.comps.Any(c => c is CompProperties_MartialArts)) def.comps.Add(new CompProperties_MartialArts());

                if (def.inspectorTabs == null) def.inspectorTabs = new List<Type>();
                if (!def.inspectorTabs.Contains(typeof(ITab_Pawn_MartialArts))) def.inspectorTabs.Add(typeof(ITab_Pawn_MartialArts));

                if (def.inspectorTabsResolved == null) def.inspectorTabsResolved = new List<InspectTabBase>();
                if (maTab != null && !def.inspectorTabsResolved.Contains(maTab)) def.inspectorTabsResolved.Add(maTab);
            }
        }

        private static void InjectStatParts()
        {
            AddStatPart(StatDefOf.MeleeDamageFactor, MartialStatKind.MeleeDamageFactor);
            AddStatPart(StatDefOf.MeleeDodgeChance,  MartialStatKind.MeleeDodgeChance);
            AddStatPart(StatDefOf.MeleeHitChance,    MartialStatKind.MeleeHitChance);
        }

        private static void AddStatPart(StatDef def, MartialStatKind kind)
        {
            if (def == null) return;
            if (def.parts == null) def.parts = new List<StatPart>();
            if (!def.parts.Any(p => p is StatPart_MartialArts sp && sp.statKind == kind))
                def.parts.Add(new StatPart_MartialArts(kind));
        }
    }

    // 1. Live 60 FPS Dojo, Sparring, Combat Strike Lunge & Animated Punching Hands!
    [HarmonyPatch(typeof(PawnRenderer), nameof(PawnRenderer.DynamicDrawPhaseAt))]
    public static class Patch_MA_PawnRenderer_DynamicDrawPhaseAt
    {
        private static readonly AccessTools.FieldRef<PawnRenderer, Pawn> PawnRef =
            AccessTools.FieldRefAccess<PawnRenderer, Pawn>("pawn");

        public static void Prefix(PawnRenderer __instance, ref Vector3 drawLoc, ref Rot4? rotOverride)
        {
            Pawn p = PawnRef(__instance);
            if (p == null || !p.RaceProps.Humanlike) return;
            MartialAnimationSystem.ApplyPawnPositionAndFacing(p, ref drawLoc, ref rotOverride);
        }

        public static void Postfix(PawnRenderer __instance, DrawPhase phase, Vector3 drawLoc, Rot4? rotOverride)
        {
            if (phase != DrawPhase.Draw) return;
            Pawn p = PawnRef(__instance);
            if (p == null || !p.RaceProps.Humanlike) return;
            MartialAnimationSystem.DrawAnimatedHands(p, drawLoc, rotOverride);
        }
    }

    // 2A. Disable cached standing quad ONLY while pawn has a live Dojo/Sparring lean angle
    [HarmonyPatch(typeof(PawnRenderer), "ParallelGetPreRenderResults")]
    public static class Patch_MA_PawnRenderer_ParallelPreRender
    {
        private static readonly AccessTools.FieldRef<PawnRenderer, Pawn> PawnRef =
            AccessTools.FieldRefAccess<PawnRenderer, Pawn>("pawn");

        public static void Prefix(PawnRenderer __instance, ref bool disableCache)
        {
            Pawn p = PawnRef(__instance);
            if (p == null || !p.RaceProps.Humanlike) return;
            if (MartialAnimationSystem.TryGetPawnBodyAngle(p, out _)) disableCache = true;
        }
    }

    // 2B. Inject live 60 FPS Dojo & Sparring body lean angle
    [HarmonyPatch(typeof(PawnRenderer), "GetDrawParms")]
    public static class Patch_MA_PawnRenderer_GetDrawParms
    {
        private static readonly AccessTools.FieldRef<PawnRenderer, Pawn> PawnRef =
            AccessTools.FieldRefAccess<PawnRenderer, Pawn>("pawn");

        public static void Prefix(PawnRenderer __instance, ref float angle)
        {
            Pawn p = PawnRef(__instance);
            if (p == null || !p.RaceProps.Humanlike) return;
            if (MartialAnimationSystem.TryGetPawnBodyAngle(p, out float animAngle)) angle = animAngle;
        }
    }

    // 2C. Hide detached floating sideways Brass Knuckles / Spiked Grappler Rings sprite while held (rendered cleanly on animated fists instead!)
    [HarmonyPatch(typeof(PawnRenderUtility), nameof(PawnRenderUtility.DrawEquipmentAiming))]
    public static class Patch_MA_HideFloatingKnuckles
    {
        public static bool Prefix(Thing eq)
        {
            string dn = eq?.def?.defName;
            if (dn == "MA_BrassKnuckles" || dn == "MA_SpikedGrapplerRings") return false;
            return true;
        }
    }

    // 3. Inject Level + Heavyweight Armor Penetration into melee DamageInfos + trigger Auto-Cast Techniques!
    [HarmonyPatch(typeof(Verb_MeleeAttackDamage), "DamageInfosToApply")]
    public static class Patch_MA_VerbMelee_DamageInfos
    {
        public static void Postfix(Verb_MeleeAttackDamage __instance, LocalTargetInfo target, ref IEnumerable<DamageInfo> __result)
        {
            Pawn attacker = __instance?.CasterPawn;
            if (attacker == null || !attacker.RaceProps.Humanlike || __result == null) return;

            CompMartialArts ma = attacker.GetComp<CompMartialArts>();
            if (ma == null) return;

            EquippedWeaponMode mode = ma.GetEquippedWeaponMode(out _);
            if (mode == EquippedWeaponMode.Ranged) return;

            float bonusAP = ma.GetArmorPenetrationBonus();
            if (bonusAP > 0.005f)
            {
                var modified = new List<DamageInfo>();
                foreach (DamageInfo orig in __result)
                {
                    DamageInfo di = orig;
                    di.SetAmount(orig.Amount);
                    // Scale Armor Penetration cleanly without ever downgrading high-AP ultratech weapons (e.g. Monosword)
                    float capAP = Mathf.Max(orig.ArmorPenetrationInt, 0.60f);
                    float newAP = Mathf.Clamp(orig.ArmorPenetrationInt + bonusAP * (mode == EquippedWeaponMode.Unarmed ? 1f : 0.60f), 0f, capAP);
                    di = new DamageInfo(orig.Def, orig.Amount, newAP, orig.Angle, orig.Instigator, orig.HitPart, orig.Weapon, orig.Category, orig.IntendedTarget);
                    modified.Add(di);
                }
                __result = modified;
            }

            // Animate visible martial limbs on regular melee strikes ONLY when Combat Motion and Parry
            // is not already animating normal swings/hands (active 77 techniques & Dojo still animate fully!)
            if (!MartialArtsBootstrap.IsCombatMotionActive && target.HasThing && target.Thing != attacker)
            {
                Vector3 dir = target.Thing.DrawPos - attacker.DrawPos;
                ma.TriggerPunchVisual(dir, false);
            }

            // Modest live combat mastery gain + Auto-Cast active technique chance!
            ma.AddMastery(ma.ActiveStyle, 0.14f);
            if (target.Thing is Pawn targetPawn && targetPawn != attacker)
            {
                MartialCombatEngine.TryAutoCastDuringMelee(attacker, targetPawn);
            }
        }
    }
}
