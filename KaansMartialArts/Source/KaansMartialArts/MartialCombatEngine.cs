using System;
using System.Collections.Generic;
using RimWorld;
using UnityEngine;
using Verse;
using Verse.Sound;

namespace KaansMartialArts
{
    public static class MartialCombatEngine
    {
        public static bool ExecuteTechnique(Pawn caster, Pawn target, MartialTechniqueDef tech, CompMartialArts comp, bool ignoreCooldown = false)
        {
            if (caster == null || caster.Dead || caster.Downed || caster.Map == null || tech == null || comp == null)
                return false;
            if (!ignoreCooldown && (comp.IsOnCooldown(tech, out _) || comp.IsOnGlobalCooldown())) return false;

            if (!ignoreCooldown)
            {
                comp.StartCooldown(tech);
                comp.StartGlobalCooldown(270); // 4.5s shared combat rhythm cooldown prevents permastun spam
            }

            // 1. Self-Buff Stances (Bob & Weave, Philly Shell, Shin Check, Crane Guard, CQC Focus, Echo-Step, En Garde, Victorian Guard)
            if (tech.Effect == TechniqueEffectKind.SelfBuff)
            {
                HediffDef buffDef = (tech.Id == "Box_06" || tech.Id == "BJJ_04" || tech.Id == "MT_05" || tech.Id == "Bart_03" || tech.Id == "Wres_03")
                    ? MartialArtsDefOf.MA_DefensiveGuard
                    : MartialArtsDefOf.MA_CombatFocus;
                AddOrRefreshHediff(caster, buffDef, 1.0f);
                StrikeAnimKind stanceAnim = MartialTechniqueCatalog.GetAnimKindForTechnique(tech);
                comp.TriggerStrikeVisual(caster.Rotation.FacingCell.ToVector3(), stanceAnim, heavy: true, MartialTechniqueCatalog.GetStyleColor(tech.Style), 1);
                ThrowCallout(caster, tech.Callout, MartialTechniqueCatalog.GetStyleColor(tech.Style));
                FleckMaker.ThrowAirPuffUp(caster.DrawPos, caster.Map);
                comp.AddMastery(tech.Style, 0.25f);
                return true;
            }

            if (target == null || target.Dead || target.Map != caster.Map) return false;

            float dist = caster.Position.DistanceTo(target.Position);
            if (dist > tech.Range + 0.8f)
            {
                Messages.Message("MA_OutOfRange".Translate(tech.Label), caster, MessageTypeDefOf.RejectInput, historical: false);
                return false;
            }

            // Gap-closer leap for Flying Knee / Gazelle Punch / Double-Leg / Tornado Kick!
            if (dist > 1.6f)
            {
                IntVec3 landingCell = FindAdjacentStandableCell(caster, target);
                if (landingCell.IsValid)
                {
                    FleckMaker.ThrowDustPuff(caster.DrawPos, caster.Map, 0.7f);
                    caster.Position = landingCell;
                    caster.Notify_Teleported(endCurrentJob: false, resetTweenedPos: false);
                }
            }

            // Record 60 FPS biomechanics-accurate strike choreography & victim reaction!
            Vector3 strikeVec = target.DrawPos - caster.DrawPos;
            strikeVec.y = 0f;
            StrikeAnimKind animKind = MartialTechniqueCatalog.GetAnimKindForTechnique(tech);
            Color styleCol = MartialTechniqueCatalog.GetStyleColor(tech.Style);
            if (strikeVec.sqrMagnitude > 0.001f)
            {
                comp.TriggerStrikeVisual(strikeVec, animKind, heavy: true, styleCol, Math.Max(1, tech.HitCount));
                caster.Rotation = Rot4.FromAngleFlat(strikeVec.AngleFlat());

                VictimReactKind react = MartialTechniqueCatalog.GetVictimReactionForAnim(animKind);
                if (react != VictimReactKind.None)
                {
                    target.GetComp<CompMartialArts>()?.TriggerVictimVisual(strikeVec, react, comp.LastStrikeDuration);
                }
            }

            // Scale damage & Armor Penetration with grounded RimWorld balance caps!
            GymPhysiqueSnapshot snap = GymExpansionBridge.GetSnapshot(caster);
            float masteryMult = 0.78f + (comp.ActiveMastery / 100f) * 0.36f;
            float meleeSkillMult = 0.85f + ((caster.skills?.GetSkill(SkillDefOf.Melee)?.Level ?? 5) * 0.015f);
            float weightPowerMult = snap.WeightClass == WeightClass.SuperHeavyweight ? 1.12f
                                  : (snap.WeightClass == WeightClass.Heavyweight ? 1.06f : 1.0f);
            if (snap.IsEnhanced) weightPowerMult += 0.04f;

            EquippedWeaponMode mode = comp.GetEquippedWeaponMode(out ThingWithComps primary);
            string eqDefName = primary?.def?.defName ?? "";
            bool isGrappleMove = animKind == StrikeAnimKind.ChokeOrJointLock
                              || animKind == StrikeAnimKind.DoubleLegTakedown
                              || animKind == StrikeAnimKind.HipThrowSuplex
                              || animKind == StrikeAnimKind.ClinchKnee
                              || tech.Effect == TechniqueEffectKind.ArmCripple
                              || tech.Effect == TechniqueEffectKind.NonLethalChoke;
            bool spikedGrapplerBonus = eqDefName == "MA_SpikedGrapplerRings" && isGrappleMove;
            bool laCanneBonus = eqDefName == "MA_LaCanne" && (tech.Style == MartialStyle.Savate || tech.Style == MartialStyle.Bartitsu);

            float bluntWeaponBonus = (mode == EquippedWeaponMode.Blunt && primary != null) ? 1.08f : 1.0f;
            if (spikedGrapplerBonus) bluntWeaponBonus += 0.14f;
            else if (laCanneBonus) bluntWeaponBonus += 0.12f;

            float maxAp = tech.Effect == TechniqueEffectKind.ArmorCrack ? 0.65f : 0.55f;
            float ringAp = spikedGrapplerBonus ? 0.06f : 0f;
            float totalAP = Mathf.Clamp(tech.BaseArmorPen * 0.85f + comp.GetArmorPenetrationBonus() + ringAp, 0.05f, maxAp);
            int hits = Math.Max(1, tech.HitCount);
            float combinedMult = Mathf.Clamp(masteryMult * meleeSkillMult * weightPowerMult * bluntWeaponBonus, 0.70f, 1.62f);
            float multiHitBalance = hits >= 2 ? 0.80f : 1.0f;
            float dmgPerHit = tech.BaseDamage * 0.74f * combinedMult * multiHitBalance;

            DamageDef dmgDef = (tech.Effect == TechniqueEffectKind.BleedCut
                             || (spikedGrapplerBonus && tech.Effect != TechniqueEffectKind.NonLethalChoke)
                             || (mode == EquippedWeaponMode.Sharp && tech.Effect == TechniqueEffectKind.Strike))
                ? DamageDefOf.Cut
                : DamageDefOf.Blunt;

            // Apply strikes
            if (tech.BaseDamage > 0.1f)
            {
                for (int i = 0; i < hits; i++)
                {
                    if (target.Dead) break;
                    DamageInfo dinfo = new DamageInfo(dmgDef, dmgPerHit, totalAP, -1f, caster, null, primary?.def);
                    target.TakeDamage(dinfo);
                }
            }

            // Apply signature Martial Arts special effect!
            ApplySpecialEffect(caster, target, tech, snap, comp);

            // Visual impact juice & sound
            if (target.Map != null)
            {
                FleckMaker.ThrowDustPuff(target.DrawPos, target.Map, 0.85f);
                if (tech.Effect == TechniqueEffectKind.ArmorCrack || totalAP >= 0.45f)
                    FleckMaker.ThrowMicroSparks(target.DrawPos, target.Map);
            }
            ThrowCallout(caster, tech.Callout, MartialTechniqueCatalog.GetStyleColor(tech.Style));

            // Reward real combat Mastery & Melee XP
            comp.AddMastery(tech.Style, 0.45f);
            caster.skills?.Learn(SkillDefOf.Melee, 55f);
            return true;
        }

        private static void ApplySpecialEffect(Pawn caster, Pawn target, MartialTechniqueDef tech, GymPhysiqueSnapshot snap, CompMartialArts comp)
        {
            if (target == null || target.Dead) return;

            // Stun (balanced tactical opening, capped at 2.4s max to prevent permastun)
            if (tech.StunTicks > 0 && target.stances?.stunner != null)
            {
                float koMult = snap.WeightClass == WeightClass.SuperHeavyweight ? 1.15f
                             : (snap.WeightClass == WeightClass.Heavyweight ? 1.08f : 1.0f);
                int stunTicks = Mathf.Min(145, Mathf.RoundToInt(tech.StunTicks * 0.65f * koMult));
                target.stances.stunner.StunFor(stunTicks, caster);
            }

            switch (tech.Effect)
            {
                case TechniqueEffectKind.LegCripple:
                    AddOrRefreshHediff(target, MartialArtsDefOf.MA_LegCrippled, 0.85f);
                    break;

                case TechniqueEffectKind.ArmCripple:
                    AddOrRefreshHediff(target, MartialArtsDefOf.MA_ArmLocked, 0.85f);
                    break;

                case TechniqueEffectKind.BlindGouge:
                {
                    CompMartialArts targetMa = target.GetComp<CompMartialArts>();
                    if (targetMa != null && targetMa.IsBlindMushinSensoryActive())
                    {
                        ThrowCallout(target, "BLIND SENSE: IMMUNE!", new Color(0.76f, 0.78f, 1.00f));
                        break;
                    }
                    AddOrRefreshHediff(target, MartialArtsDefOf.MA_EyeGouged, 0.85f);
                    break;
                }

                case TechniqueEffectKind.NonLethalChoke:
                    if (target.RaceProps.IsFlesh)
                    {
                        // Builds non-lethal choke severity cleanly (typically 2 chokes or 1 on a weakened foe to knock out!)
                        float chokeSev = tech.RequiredLevel >= 95 ? 0.62f : 0.48f;
                        if (snap.WeightClass >= WeightClass.Heavyweight) chokeSev = Mathf.Min(0.72f, chokeSev + 0.06f);
                        AddOrRefreshHediff(target, MartialArtsDefOf.MA_ChokedOut, chokeSev, stack: true);
                    }
                    break;

                case TechniqueEffectKind.Disarm:
                    if (target.equipment?.Primary != null && target.Map != null)
                    {
                        ThingWithComps weapon = target.equipment.Primary;
                        if (target.equipment.TryDropEquipment(weapon, out _, target.Position, forbid: false))
                        {
                            ThrowCallout(target, "DISARMED!", new Color(1f, 0.42f, 0.30f));
                        }
                    }
                    break;
            }

            // Physical Knockback (+ Wall Slam impact!)
            if (tech.KnockbackTiles > 0 && target.Spawned && target.Map != null)
            {
                int tiles = tech.KnockbackTiles + (snap.WeightClass == WeightClass.SuperHeavyweight ? 1 : 0);
                ApplyKnockback(caster, target, tiles);
            }
        }

        private static void ApplyKnockback(Pawn caster, Pawn target, int tiles)
        {
            Map map = target.Map;
            IntVec3 diff = target.Position - caster.Position;
            int stepX = Math.Sign(diff.x);
            int stepZ = Math.Sign(diff.z);
            if (stepX == 0 && stepZ == 0) stepZ = 1;

            IntVec3 current = target.Position;
            bool slammedWall = false;

            for (int i = 0; i < tiles; i++)
            {
                IntVec3 next = new IntVec3(current.x + stepX, 0, current.z + stepZ);
                if (!next.InBounds(map) || !next.Walkable(map) || next.Impassable(map))
                {
                    slammedWall = true;
                    break;
                }
                current = next;
            }

            if (current != target.Position)
            {
                target.Position = current;
                target.Notify_Teleported(endCurrentJob: false, resetTweenedPos: false);
                FleckMaker.ThrowDustPuff(target.DrawPos, map, 0.95f);
            }

            if (slammedWall && !target.Dead)
            {
                target.TakeDamage(new DamageInfo(DamageDefOf.Blunt, 10f, 0.30f, -1f, caster));
                target.stances?.stunner?.StunFor(70, caster);
                ThrowCallout(target, "WALL SLAM!", new Color(0.98f, 0.72f, 0.28f));
            }
        }

        public static void TryAutoCastDuringMelee(Pawn caster, Pawn target)
        {
            if (caster == null || target == null || caster.Dead || target.Dead || !target.HostileTo(caster)) return;
            CompMartialArts comp = caster.GetComp<CompMartialArts>();
            if (comp == null || !comp.AutoCastEnabled || comp.IsOnGlobalCooldown()) return;
            if (comp.GetEquippedWeaponMode(out _) == EquippedWeaponMode.Ranged) return;

            // Natural balanced rhythm (~20% per melee hit, gated by 4.5s shared GCD!)
            if (Rand.Value > 0.20f) return;
            TrySmartAutoCast(caster, target);
        }

        /// <summary>
        /// Context-aware autonomous martial arts execution for both drafted and undrafted colonists:
        /// - Fires gap-closers (Flying Knee, Double-Leg Takedown, Gazelle Punch, Tornado Kick, Phalanx Ram) when charging 2-3.5 tiles!
        /// - Prioritizes Disarm against armed enemies, activates SelfBuff stances when unbuffed, and weaves style techniques naturally!
        /// </summary>
        public static void TrySmartAutoCast(Pawn caster, Pawn target)
        {
            if (caster == null || target == null || caster.Dead || target.Dead || caster.Downed || !target.HostileTo(caster)) return;
            CompMartialArts comp = caster.GetComp<CompMartialArts>();
            if (comp == null || !comp.AutoCastEnabled || comp.IsOnGlobalCooldown()) return;
            if (comp.GetEquippedWeaponMode(out _) == EquippedWeaponMode.Ranged) return;

            var unlocked = comp.GetUnlockedForActiveStyle();
            if (unlocked.Count == 0) return;

            float dist = caster.Position.DistanceTo(target.Position);
            bool hasSelfBuff = caster.health?.hediffSet != null &&
                (caster.health.hediffSet.HasHediff(MartialArtsDefOf.MA_CombatFocus) ||
                 caster.health.hediffSet.HasHediff(MartialArtsDefOf.MA_DefensiveGuard));
            bool targetArmed = target.equipment?.Primary != null;

            // 1. Mid-range gap-closer leap (1.7 - 3.6 tiles away while rushing toward target!)
            if (dist > 1.65f && dist <= 3.8f)
            {
                var leapers = new List<MartialTechniqueDef>();
                for (int i = 0; i < unlocked.Count; i++)
                {
                    var t = unlocked[i];
                    if (t.Effect != TechniqueEffectKind.SelfBuff && t.Range >= 2.2f && dist <= t.Range + 0.5f && !comp.IsOnCooldown(t, out _))
                        leapers.Add(t);
                }
                if (leapers.Count > 0 && Rand.Value < 0.55f)
                {
                    ExecuteTechnique(caster, target, leapers.RandomElement(), comp);
                }
                return;
            }

            if (dist > 1.9f) return;

            // 2. Adjacent melee combat: smart tactical pick!
            var ready = new List<MartialTechniqueDef>();
            MartialTechniqueDef disarmPick = null;
            MartialTechniqueDef stancePick = null;

            for (int i = 0; i < unlocked.Count; i++)
            {
                var t = unlocked[i];
                if (comp.IsOnCooldown(t, out _)) continue;
                if (t.Effect == TechniqueEffectKind.SelfBuff)
                {
                    if (!hasSelfBuff) stancePick = t;
                    continue;
                }
                if (dist <= t.Range + 0.5f)
                {
                    ready.Add(t);
                    if (targetArmed && t.Effect == TechniqueEffectKind.Disarm) disarmPick = t;
                }
            }

            if (stancePick != null && Rand.Value < 0.30f)
            {
                ExecuteTechnique(caster, caster, stancePick, comp);
                return;
            }
            if (disarmPick != null && Rand.Value < 0.45f)
            {
                ExecuteTechnique(caster, target, disarmPick, comp);
                return;
            }
            if (ready.Count > 0)
            {
                ExecuteTechnique(caster, target, ready.RandomElement(), comp);
            }
        }

        private static IntVec3 FindAdjacentStandableCell(Pawn caster, Pawn target)
        {
            Map map = caster.Map;
            IntVec3 best = IntVec3.Invalid;
            float bestDist = float.MaxValue;
            foreach (IntVec3 c in GenAdj.CellsAdjacent8Way(target))
            {
                if (!c.InBounds(map) || !c.Standable(map)) continue;
                float d = c.DistanceToSquared(caster.Position);
                if (d < bestDist) { bestDist = d; best = c; }
            }
            return best;
        }

        private static void AddOrRefreshHediff(Pawn pawn, HediffDef def, float sev, bool stack = false)
        {
            if (pawn?.health == null || def == null) return;
            Hediff h = pawn.health.hediffSet.GetFirstHediffOfDef(def);
            if (h == null)
            {
                h = HediffMaker.MakeHediff(def, pawn);
                h.Severity = Mathf.Clamp(sev, 0.05f, 1.0f);
                pawn.health.AddHediff(h);
            }
            else
            {
                h.Severity = stack ? Mathf.Min(1.0f, h.Severity + sev * 0.65f) : Mathf.Max(h.Severity, sev);
            }
        }

        public static void ThrowCallout(Pawn pawn, string text, Color color)
        {
            if (!(MartialArtsMod.Settings?.showCombatCallouts ?? true)) return;
            if (pawn?.Map == null || string.IsNullOrEmpty(text)) return;
            MoteMaker.ThrowText(pawn.DrawPos + new Vector3(0f, 0f, 0.35f), pawn.Map, text, color, 2.2f);
        }
    }
}
