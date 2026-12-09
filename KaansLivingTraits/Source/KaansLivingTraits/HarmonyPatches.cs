using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using HarmonyLib;
using RimWorld;
using Verse;

namespace KaansLivingTraits
{
    [StaticConstructorOnStartup]
    public static class LivingTraitsBootstrap
    {
        static LivingTraitsBootstrap()
        {
            var harmony = new Harmony("kaan.livingtraits");
            ApplyHarmonyPatchesSafely(harmony);
            InjectCompAndTabToHumanlikes();
            Log.Message($"[Kaan's Living Traits] Initialized 43 dynamic trait evolution tracks + 70 brand-new balanced traits & Incapability Overcome system (Gym Expansion synergy: {(GymSynergyBridge.IsGymExpansionActive ? "ACTIVE" : "Standalone")}).");
        }

        private static void ApplyHarmonyPatchesSafely(Harmony harmony)
        {
            Assembly asm = typeof(LivingTraitsBootstrap).Assembly;
            foreach (Type type in AccessTools.GetTypesFromAssembly(asm))
            {
                if (type.GetCustomAttributes(typeof(HarmonyPatch), inherit: true).Length == 0) continue;
                try
                {
                    harmony.CreateClassProcessor(type).Patch();
                }
                catch (Exception ex)
                {
                    Log.Warning($"[Kaan's Living Traits] Optional Harmony patch skipped for {type.Name}: {ex.Message}");
                }
            }
        }

        private static void InjectCompAndTabToHumanlikes()
        {
            InspectTabBase tab = InspectTabManager.GetSharedInstance(typeof(ITab_Pawn_LivingTraits));
            foreach (ThingDef def in DefDatabase<ThingDef>.AllDefsListForReading)
            {
                if (def?.race == null || !def.race.Humanlike) continue;

                if (def.comps == null) def.comps = new List<CompProperties>();
                if (!def.comps.Any(c => c is CompProperties_LivingTraits))
                    def.comps.Add(new CompProperties_LivingTraits());

                if (def.inspectorTabs == null) def.inspectorTabs = new List<Type>();
                if (!def.inspectorTabs.Contains(typeof(ITab_Pawn_LivingTraits)))
                    def.inspectorTabs.Add(typeof(ITab_Pawn_LivingTraits));

                if (def.inspectorTabsResolved == null) def.inspectorTabsResolved = new List<InspectTabBase>();
                if (tab != null && !def.inspectorTabsResolved.Contains(tab))
                    def.inspectorTabsResolved.Add(tab);
            }
        }
    }

    // 1. Permanently strip Overcome WorkTags (Dumb Labor, Firefighting, Social, etc.) cleanly without mutating backstories!
    [HarmonyPatch(typeof(Pawn), nameof(Pawn.CombinedDisabledWorkTags), MethodType.Getter)]
    public static class Patch_LT_CombinedDisabledWorkTags
    {
        public static void Postfix(Pawn __instance, ref WorkTags __result)
        {
            if (__result == WorkTags.None || __instance == null || !__instance.RaceProps.Humanlike) return;
            CompLivingTraits comp = __instance.GetComp<CompLivingTraits>();
            if (comp != null && comp.OvercomeWorkTags != WorkTags.None)
            {
                __result &= ~comp.OvercomeWorkTags;
            }
        }
    }

    // 2. Track real combat damage survived -> Combat Grit (Wimp -> Tough) & Mental Resolve!
    [HarmonyPatch(typeof(Pawn), nameof(Pawn.PostApplyDamage))]
    public static class Patch_LT_Pawn_PostApplyDamage
    {
        public static void Postfix(Pawn __instance, DamageInfo dinfo, float totalDamageDealt)
        {
            if (__instance == null || __instance.Dead || !__instance.IsColonist || totalDamageDealt < 2f) return;
            if (dinfo.Instigator == null || dinfo.Instigator == __instance) return;
            __instance.GetComp<CompLivingTraits>()?.Notify_TookCombatDamage(totalDamageDealt);
        }
    }

    // 3. Track melee attacks -> Close-Quarters Reflex (Nimble) & Combat Grit!
    [HarmonyPatch(typeof(Verb_MeleeAttack), "TryCastShot")]
    public static class Patch_LT_MeleeAttack
    {
        public static void Postfix(Verb_MeleeAttack __instance, bool __result)
        {
            if (!__result) return;
            Pawn caster = __instance?.CasterPawn;
            if (caster == null || !caster.IsColonist) return;
            caster.GetComp<CompLivingTraits>()?.Notify_MeleeStrike();
        }
    }

    // 4. Track ranged shots -> Marksmanship (Careful Shooter / Trigger-Happy)!
    [HarmonyPatch(typeof(Verb_LaunchProjectile), "TryCastShot")]
    public static class Patch_LT_RangedAttack
    {
        public static void Postfix(Verb_LaunchProjectile __instance, bool __result)
        {
            if (!__result) return;
            Pawn caster = __instance?.CasterPawn;
            if (caster == null || !caster.IsColonist) return;
            caster.GetComp<CompLivingTraits>()?.Notify_RangedShot();
        }
    }

    // 5. Track medical tending -> Compassion & Care (overcome Abrasive -> Kind)!
    [HarmonyPatch(typeof(TendUtility), nameof(TendUtility.DoTend))]
    public static class Patch_LT_MedicalTend
    {
        public static void Postfix(Pawn doctor, Pawn patient)
        {
            if (doctor == null || !doctor.IsColonist || doctor == patient) return;
            doctor.GetComp<CompLivingTraits>()?.Notify_TendedPatient(surgery: false);
        }
    }

    // 6. Track enemy kills -> Combat Grit, Marksmanship / Melee Reflex, and optional Bloodlust!
    [HarmonyPatch(typeof(Pawn), nameof(Pawn.Kill))]
    public static class Patch_LT_Pawn_Kill
    {
        public static void Prefix(Pawn __instance, DamageInfo? dinfo)
        {
            if (__instance == null || !dinfo.HasValue) return;
            Pawn killer = dinfo.Value.Instigator as Pawn;
            if (killer == null || killer == __instance || !killer.IsColonist) return;
            if (!__instance.HostileTo(killer)) return;
            bool wasMelee = dinfo.Value.Weapon == null || !dinfo.Value.Weapon.IsRangedWeapon;
            killer.GetComp<CompLivingTraits>()?.Notify_KilledHostile(wasMelee);
        }
    }

    // 7. Track food & drug ingestion -> Chemical Craving / Sobriety reset / Gourmand / Cannibal!
    [HarmonyPatch(typeof(Thing), nameof(Thing.Ingested))]
    public static class Patch_LT_Thing_Ingested
    {
        public static void Postfix(Thing __instance, Pawn ingester, float __result)
        {
            if (__result <= 0f || ingester == null || !ingester.IsColonist) return;
            ingester.GetComp<CompLivingTraits>()?.Notify_IngestedThing(__instance);
        }
    }

    // 8. Track positive social interactions -> Social Harmony (overcome Misandrist / Misogynist / Abrasive)!
    [HarmonyPatch(typeof(Pawn_InteractionsTracker), nameof(Pawn_InteractionsTracker.TryInteractWith))]
    public static class Patch_LT_SocialInteraction
    {
        private static readonly AccessTools.FieldRef<Pawn_InteractionsTracker, Pawn> PawnRef =
            AccessTools.FieldRefAccess<Pawn_InteractionsTracker, Pawn>("pawn");

        public static void Postfix(Pawn_InteractionsTracker __instance, Pawn recipient, InteractionDef intDef, bool __result)
        {
            if (!__result || recipient == null || intDef == null) return;
            if (intDef == InteractionDefOf.Insult || intDef.defName == "Slight") return;
            Pawn actor = PawnRef(__instance);
            if (actor != null && actor.IsColonist)
                actor.GetComp<CompLivingTraits>()?.Notify_PositiveSocialInteraction(recipient);
            if (recipient.IsColonist)
                recipient.GetComp<CompLivingTraits>()?.Notify_PositiveSocialInteraction(actor);
        }
    }

    // 9. Food Poisoning resistance (Hardened Gut 50% / Iron Stomach 100% immune) + Stomach Adaptation growth!
    [HarmonyPatch(typeof(FoodUtility), nameof(FoodUtility.AddFoodPoisoningHediff))]
    public static class Patch_LT_FoodPoisoning
    {
        public static bool Prefix(Pawn pawn)
        {
            if (pawn == null || !pawn.RaceProps.Humanlike) return true;
            if (pawn.IsColonist)
                pawn.GetComp<CompLivingTraits>()?.Notify_FoodPoisoned();

            var ts = pawn.story?.traits;
            if (ts == null) return true;
            if (CompLivingTraits.HasTraitByName(ts, "LT_IronStomach")) return false;
            if (CompLivingTraits.HasTraitByName(ts, "LT_HardenedGut") && Rand.Chance(0.50f)) return false;
            return true;
        }
    }

    // 10. Dark Vision trait removes "In darkness" mood penalty (works with or without Biotech!)
    [HarmonyPatch(typeof(ThoughtWorker_Dark), "CurrentStateInternal")]
    public static class Patch_LT_ThoughtWorker_Dark
    {
        public static void Postfix(Pawn p, ref ThoughtState __result)
        {
            if (!__result.Active || p?.story?.traits == null) return;
            if (CompLivingTraits.HasTraitByName(p.story.traits, "LT_DarkVision"))
                __result = ThoughtState.Inactive;
        }
    }

    // 11. Dark Vision trait removes darkness movement & global work speed penalties
    [HarmonyPatch(typeof(StatPart_Glow), "ActiveFor")]
    public static class Patch_LT_StatPart_Glow
    {
        public static void Postfix(Thing t, ref bool __result)
        {
            if (!__result) return;
            if (t is Pawn p && p.story?.traits != null && CompLivingTraits.HasTraitByName(p.story.traits, "LT_DarkVision"))
                __result = false;
        }
    }
}
