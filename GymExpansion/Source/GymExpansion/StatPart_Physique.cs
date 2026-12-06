using RimWorld;
using UnityEngine;
using Verse;

namespace GymExpansion
{
    public enum PhysiqueStatType
    {
        CarryingCapacity,
        MeleeDamageFactor,
        MoveSpeed,
        MeleeDodgeChance,
        WorkSpeedGlobal,
        InsulationCold,
        Mass
    }

    public class StatPart_Physique : StatPart
    {
        public PhysiqueStatType statType;

        public StatPart_Physique() { }

        public StatPart_Physique(PhysiqueStatType type)
        {
            statType = type;
        }

        private CompPhysique GetPhysique(StatRequest req)
        {
            if (statType != PhysiqueStatType.Mass && !(GymExpansionMod.Settings?.enableStatEffects ?? true)) return null;
            if (!req.HasThing) return null;
            Pawn pawn = req.Thing as Pawn;
            if (pawn == null || !pawn.RaceProps.Humanlike) return null;
            return pawn.GetComp<CompPhysique>();
        }

        public override void TransformValue(StatRequest req, ref float val)
        {
            CompPhysique phys = GetPhysique(req);
            if (phys == null) return;

            switch (statType)
            {
                case PhysiqueStatType.CarryingCapacity:
                    val *= phys.CarryingCapacityFactor;
                    break;
                case PhysiqueStatType.MeleeDamageFactor:
                    val *= phys.MeleeDamageFactor;
                    break;
                case PhysiqueStatType.MoveSpeed:
                    val *= phys.MoveSpeedFactor;
                    break;
                case PhysiqueStatType.MeleeDodgeChance:
                    val += phys.MeleeDodgeOffset;
                    break;
                case PhysiqueStatType.WorkSpeedGlobal:
                    val *= phys.WorkSpeedFactor;
                    break;
                case PhysiqueStatType.InsulationCold:
                    val += phys.ColdInsulationOffset;
                    break;
                case PhysiqueStatType.Mass:
                    if (val > 0.5f)
                    {
                        float targetMass = phys.TotalWeightKg;
                        val = Mathf.Clamp(targetMass, val * 0.30f, val * 3.50f);
                    }
                    break;
            }
        }

        public override string ExplanationPart(StatRequest req)
        {
            CompPhysique phys = GetPhysique(req);
            if (phys == null) return null;

            string label = "GymExp_StatSource".Translate(phys.CategoryLabel, phys.CurrentHeightCm.ToString("F0"), phys.TotalWeightKg.ToString("F1"));

            switch (statType)
            {
                case PhysiqueStatType.CarryingCapacity:
                    return Mathf.Abs(phys.CarryingCapacityFactor - 1f) > 0.005f
                        ? $"{label}: x{phys.CarryingCapacityFactor.ToStringPercent()}"
                        : null;
                case PhysiqueStatType.MeleeDamageFactor:
                    return Mathf.Abs(phys.MeleeDamageFactor - 1f) > 0.005f
                        ? $"{label}: x{phys.MeleeDamageFactor.ToStringPercent()}"
                        : null;
                case PhysiqueStatType.MoveSpeed:
                    return Mathf.Abs(phys.MoveSpeedFactor - 1f) > 0.005f
                        ? $"{label}: x{phys.MoveSpeedFactor.ToStringPercent()}"
                        : null;
                case PhysiqueStatType.MeleeDodgeChance:
                    return Mathf.Abs(phys.MeleeDodgeOffset) > 0.05f
                        ? $"{label}: {(phys.MeleeDodgeOffset >= 0 ? "+" : "")}{phys.MeleeDodgeOffset:F1}"
                        : null;
                case PhysiqueStatType.WorkSpeedGlobal:
                    return Mathf.Abs(phys.WorkSpeedFactor - 1f) > 0.005f
                        ? $"{label}: x{phys.WorkSpeedFactor.ToStringPercent()}"
                        : null;
                case PhysiqueStatType.InsulationCold:
                    return Mathf.Abs(phys.ColdInsulationOffset) > 0.1f
                        ? $"{label}: {(phys.ColdInsulationOffset >= 0 ? "+" : "")}{phys.ColdInsulationOffset:F1}°C"
                        : null;
                case PhysiqueStatType.Mass:
                    return $"{label}: synced to {phys.TotalWeightKg:F1} kg";
                default:
                    return null;
            }
        }
    }
}
