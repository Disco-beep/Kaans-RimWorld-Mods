using HarmonyLib;
using RimWorld;
using UnityEngine;
using Verse;

namespace KaansClinicalMedicine
{
    public static class ClinicalHarmonyPatches
    {
        public static void Apply(Harmony harmony)
        {
            // 1. Code Blue (Cardiac Arrest) golden resuscitation window on resuscitable colonist death
            var killMethod = AccessTools.Method(typeof(Pawn), nameof(Pawn.Kill));
            if (killMethod != null)
            {
                harmony.Patch(killMethod, prefix: new HarmonyMethod(typeof(ClinicalHarmonyPatches), nameof(Prefix_Pawn_Kill)));
            }

            // 2. Organic Combat Trauma (Concussion, Bone Fracture, Internal Hemorrhage)
            var dmgMethod = AccessTools.Method(typeof(Pawn), nameof(Pawn.PostApplyDamage));
            if (dmgMethod != null)
            {
                harmony.Patch(dmgMethod, postfix: new HarmonyMethod(typeof(ClinicalHarmonyPatches), nameof(Postfix_PostApplyDamage)));
            }
        }

        public static bool Prefix_Pawn_Kill(Pawn __instance, DamageInfo? dinfo, Hediff exactCulprit)
        {
            if (__instance == null || !__instance.Spawned || !__instance.RaceProps.Humanlike) return true;
            if (!__instance.IsColonistPlayerControlled) return true;
            if (!(ClinicalMedicineMod.Settings?.enableCodeBlue ?? true)) return true;

            HediffSet hs = __instance.health?.hediffSet;
            if (hs == null) return true;

            // Never intercept if already in Code Blue or recently revived (prevents any loop/immortality)
            if (hs.HasHediff(ClinicalDefOf.CM_CardiacArrest) || hs.HasHediff(ClinicalDefOf.CM_PostResuscitation))
                return true;

            // Never intercept if Brain or Heart is destroyed/missing (must be physiologically resuscitable)
            BodyPartRecord brain = hs.GetBrain();
            if (brain == null || hs.PartIsMissing(brain)) return true;

            bool heartIntact = false;
            foreach (BodyPartRecord part in hs.GetNotMissingParts())
            {
                if (part.def == BodyPartDefOf.Heart) { heartIntact = true; break; }
            }
            if (!heartIntact) return true;

            // Only trigger Code Blue if lethal cause is resuscitable (BloodLoss, Shock, HeartAttack, Sepsis, Disease, Exposure)
            bool resuscitable = false;
            if (exactCulprit != null)
            {
                string dn = exactCulprit.def.defName;
                if (exactCulprit.def == HediffDefOf.BloodLoss ||
                    dn == "HeartAttack" ||
                    dn == "Hypothermia" ||
                    dn == "Heatstroke" ||
                    exactCulprit.def == ClinicalDefOf.CM_Sepsis ||
                    exactCulprit.def == ClinicalDefOf.CM_InternalHemorrhage ||
                    exactCulprit.def == ClinicalDefOf.CM_Pneumonia ||
                    exactCulprit.def == ClinicalDefOf.CM_Cholera ||
                    exactCulprit.def == ClinicalDefOf.CM_Meningitis ||
                    exactCulprit.def == ClinicalDefOf.CM_Pneumothorax ||
                    exactCulprit.def == ClinicalDefOf.CM_HypovolemicShock ||
                    exactCulprit.def == ClinicalDefOf.CM_Hypoxia ||
                    exactCulprit.def == ClinicalDefOf.CM_Rhabdomyolysis ||
                    exactCulprit.def == ClinicalDefOf.CM_SteroidCardiomyopathy)
                {
                    resuscitable = true;
                }
            }
            else if (dinfo.HasValue && (dinfo.Value.Def == DamageDefOf.Blunt || dinfo.Value.Def == DamageDefOf.Burn || dinfo.Value.Def == DamageDefOf.Bullet))
            {
                // Allow Code Blue on severe shock if torso/head aren't obliterated
                if (hs.GetFirstHediffOfDef(HediffDefOf.BloodLoss)?.Severity >= 0.75f)
                    resuscitable = true;
            }

            if (!resuscitable) return true;

            // Stabilize lethal culprit just below 1.0 so Cardiac Arrest becomes the 75-second countdown timer
            if (exactCulprit != null && exactCulprit.def.lethalSeverity > 0f && exactCulprit.Severity >= exactCulprit.def.lethalSeverity * 0.96f)
            {
                exactCulprit.Severity = exactCulprit.def.lethalSeverity * 0.91f;
            }
            Hediff bl = hs.GetFirstHediffOfDef(HediffDefOf.BloodLoss);
            if (bl != null && bl.Severity >= 0.95f) bl.Severity = 0.91f;

            Hediff arrest = HediffMaker.MakeHediff(ClinicalDefOf.CM_CardiacArrest, __instance);
            arrest.Severity = 0.05f;
            __instance.health.AddHediff(arrest);

            if (__instance.Map != null)
            {
                MoteMaker.ThrowText(__instance.DrawPos, __instance.Map, "CODE BLUE!", new Color(1f, 0.16f, 0.16f), 5.5f);
            }
            Messages.Message("CM_Msg_CodeBlue".Translate(__instance.LabelShortCap), __instance, MessageTypeDefOf.ThreatBig);
            return false;
        }

        public static void Postfix_PostApplyDamage(Pawn __instance, DamageInfo dinfo, float totalDamageDealt)
        {
            if (__instance == null || __instance.Dead || !__instance.RaceProps.Humanlike) return;
            if (!(ClinicalMedicineMod.Settings?.enableOrganicDiseases ?? true)) return;
            if (totalDamageDealt < 12f) return;

            HediffSet hs = __instance.health?.hediffSet;
            if (hs == null) return;
            float mult = ClinicalMedicineMod.Settings?.organicDiseaseMultiplier ?? 1f;

            BodyPartRecord hitPart = dinfo.HitPart;
            if (hitPart == null) return;
            string partDef = hitPart.def?.defName ?? "";

            // 1. Heavy blunt head hit -> Concussion
            if (dinfo.Def == DamageDefOf.Blunt && (partDef == "Head" || partDef == "Skull" || partDef == "Brain"))
            {
                if (!hs.HasHediff(ClinicalDefOf.CM_Concussion) && Rand.Value < 0.24f * mult)
                {
                    Hediff c = HediffMaker.MakeHediff(ClinicalDefOf.CM_Concussion, __instance);
                    c.Severity = Mathf.Clamp(0.35f + totalDamageDealt * 0.015f, 0.35f, 0.78f);
                    __instance.health.AddHediff(c);
                }
            }
            // 2. Heavy blunt/crush limb hit -> Bone Fracture, Dislocated Joint, or Torn ACL
            else if ((dinfo.Def == DamageDefOf.Blunt || dinfo.Def == DamageDefOf.Crush) &&
                     totalDamageDealt >= 14f &&
                     (partDef == "Arm" || partDef == "Leg" || partDef == "Shoulder" || partDef == "Tibia" || partDef == "Femur" || partDef == "Humerus"))
            {
                float r = Rand.Value;
                if (r < 0.16f * mult && !hs.HasHediff(ClinicalDefOf.CM_BoneFracture))
                {
                    Hediff f = HediffMaker.MakeHediff(ClinicalDefOf.CM_BoneFracture, __instance);
                    f.Severity = Mathf.Clamp(0.42f + totalDamageDealt * 0.012f, 0.42f, 0.80f);
                    __instance.health.AddHediff(f);
                }
                else if (r < 0.25f * mult && !hs.HasHediff(ClinicalDefOf.CM_DislocatedJoint))
                {
                    Hediff dj = HediffMaker.MakeHediff(ClinicalDefOf.CM_DislocatedJoint, __instance);
                    dj.Severity = 0.56f;
                    __instance.health.AddHediff(dj);
                }
                else if (r < 0.32f * mult && (partDef == "Leg" || partDef == "Tibia" || partDef == "Femur") && !hs.HasHediff(ClinicalDefOf.CM_TornACL))
                {
                    Hediff acl = HediffMaker.MakeHediff(ClinicalDefOf.CM_TornACL, __instance);
                    acl.Severity = 0.52f;
                    __instance.health.AddHediff(acl);
                }
            }
            // 3. Penetrating chest/lung trauma -> Pneumothorax (Collapsed Lung!)
            else if ((dinfo.Def == DamageDefOf.Bullet || dinfo.Def == DamageDefOf.Stab || dinfo.Def == DamageDefOf.Cut) &&
                     totalDamageDealt >= 14f &&
                     (partDef == "Lung" || partDef == "Ribcage" || partDef == "Torso"))
            {
                if (!hs.HasHediff(ClinicalDefOf.CM_Pneumothorax) && Rand.Value < 0.14f * mult)
                {
                    Hediff pn = HediffMaker.MakeHediff(ClinicalDefOf.CM_Pneumothorax, __instance);
                    pn.Severity = 0.25f;
                    __instance.health.AddHediff(pn);
                }
            }
            // 4. Heavy torso trauma -> Internal Hemorrhage (may start undiagnosed!)
            if (totalDamageDealt >= 18f &&
                (partDef == "Torso" || partDef == "Ribcage" || partDef == "Stomach" || partDef == "Liver"))
            {
                if (!hs.HasHediff(ClinicalDefOf.CM_InternalHemorrhage) && Rand.Value < 0.13f * mult)
                {
                    CompClinicalPatient cp = __instance.GetComp<CompClinicalPatient>();
                    if (cp != null && __instance.IsColonistPlayerControlled && !cp.HasUndiagnosedCondition)
                        cp.SeedUndiagnosedDisease(ClinicalDefOf.CM_InternalHemorrhage, 0.22f);
                    else
                    {
                        Hediff ih = HediffMaker.MakeHediff(ClinicalDefOf.CM_InternalHemorrhage, __instance);
                        ih.Severity = 0.22f;
                        __instance.health.AddHediff(ih);
                    }
                }
            }
        }
    }
}
