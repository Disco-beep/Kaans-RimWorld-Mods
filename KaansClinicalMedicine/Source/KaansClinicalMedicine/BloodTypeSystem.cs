using System.Collections.Generic;
using RimWorld;
using UnityEngine;
using Verse;
using Verse.AI;

namespace KaansClinicalMedicine
{
    public enum BloodType
    {
        O_Neg = 0,
        O_Pos = 1,
        A_Neg = 2,
        A_Pos = 3,
        B_Neg = 4,
        B_Pos = 5,
        AB_Neg = 6,
        AB_Pos = 7
    }

    public static class BloodTypeUtility
    {
        public static string GetLabel(BloodType bt)
        {
            switch (bt)
            {
                case BloodType.O_Neg:  return "O-";
                case BloodType.O_Pos:  return "O+";
                case BloodType.A_Neg:  return "A-";
                case BloodType.A_Pos:  return "A+";
                case BloodType.B_Neg:  return "B-";
                case BloodType.B_Pos:  return "B+";
                case BloodType.AB_Neg: return "AB-";
                case BloodType.AB_Pos: return "AB+";
                default: return "O+";
            }
        }

        public static Color GetColor(BloodType bt)
        {
            switch (bt)
            {
                case BloodType.O_Neg:  return new Color(0.98f, 0.78f, 0.32f); // Universal donor gold!
                case BloodType.O_Pos:  return new Color(0.96f, 0.44f, 0.44f);
                case BloodType.A_Neg:
                case BloodType.A_Pos:  return new Color(0.46f, 0.78f, 0.98f);
                case BloodType.B_Neg:
                case BloodType.B_Pos:  return new Color(0.46f, 0.90f, 0.62f);
                default:               return new Color(0.84f, 0.56f, 0.98f); // AB universal recipient
            }
        }

        /// <summary>
        /// Real-world human population blood type distribution.
        /// </summary>
        public static BloodType RollRealisticBloodType(int seed)
        {
            Rand.PushState(seed * 7919 ^ 0x4B1D);
            try
            {
                float r = Rand.Value * 100f;
                if (r < 38f) return BloodType.O_Pos;
                if (r < 72f) return BloodType.A_Pos;
                if (r < 81f) return BloodType.B_Pos;
                if (r < 88f) return BloodType.O_Neg;
                if (r < 94f) return BloodType.A_Neg;
                if (r < 97f) return BloodType.AB_Pos;
                if (r < 99f) return BloodType.B_Neg;
                return BloodType.AB_Neg;
            }
            finally
            {
                Rand.PopState();
            }
        }

        /// <summary>
        /// Real ABO + Rh compatibility check: can donor safely transfuse into recipient?
        /// </summary>
        public static bool IsCompatible(BloodType donor, BloodType recipient)
        {
            bool donorRhPos = (int)donor % 2 == 1;
            bool recipRhPos = (int)recipient % 2 == 1;
            if (donorRhPos && !recipRhPos) return false; // Rh+ cannot donate to Rh-

            int donorAbo = (int)donor / 2;   // 0=O, 1=A, 2=B, 3=AB
            int recipAbo = (int)recipient / 2;
            if (donorAbo == 0) return true;  // O matches all ABO
            if (recipAbo == 3) return true;  // AB accepts all ABO
            return donorAbo == recipAbo;
        }
    }

    public class CompProperties_BloodPack : CompProperties
    {
        public CompProperties_BloodPack() { compClass = typeof(CompBloodPack); }
    }

    public class CompBloodPack : ThingComp
    {
        public BloodType bloodType = BloodType.O_Neg;
        public string donorName = "Donor";

        public override void PostExposeData()
        {
            base.PostExposeData();
            Scribe_Values.Look(ref bloodType, "cm_packBloodType", BloodType.O_Neg);
            Scribe_Values.Look(ref donorName, "cm_packDonorName", "Donor");
        }

        public override string TransformLabel(string label)
        {
            return $"{label} ({BloodTypeUtility.GetLabel(bloodType)})";
        }

        public override string CompInspectStringExtra()
        {
            string univ = bloodType == BloodType.O_Neg ? " — Universal Donor" : "";
            return $"Blood Type: {BloodTypeUtility.GetLabel(bloodType)}{univ}\nDonor: {donorName}";
        }
    }

    public class CompProperties_BloodBank : CompProperties
    {
        public CompProperties_BloodBank() { compClass = typeof(CompBloodBank); }
    }

    public class CompBloodBank : ThingComp
    {
        public bool IsPowered => parent.TryGetComp<CompPowerTrader>()?.PowerOn ?? false;

        public override void CompTickRare()
        {
            base.CompTickRare();
            if (!IsPowered || parent.Map == null) return;
            // Keep all stored blood packs chilled (zero rot progress while inside powered Blood Bank!)
            List<Thing> things = parent.Position.GetThingList(parent.Map);
            for (int i = 0; i < things.Count; i++)
            {
                CompRottable rot = things[i].TryGetComp<CompRottable>();
                if (rot != null && things[i].def == ClinicalDefOf.CM_BloodPack)
                {
                    rot.RotProgress = 0f;
                }
            }
        }

        public override IEnumerable<FloatMenuOption> CompFloatMenuOptions(Pawn selPawn)
        {
            if (selPawn == null || !selPawn.RaceProps.Humanlike || selPawn.Dead || selPawn.Downed) yield break;
            CompClinicalPatient cp = selPawn.GetComp<CompClinicalPatient>();
            if (cp == null) yield break;
            if (selPawn.health?.hediffSet?.HasHediff(ClinicalDefOf.CM_BloodDonorFatigue) == true)
            {
                yield return new FloatMenuOption("Cannot donate blood (recent donation)", null);
                yield break;
            }
            float bloodLoss = selPawn.health?.hediffSet?.GetFirstHediffOfDef(HediffDefOf.BloodLoss)?.Severity ?? 0f;
            if (bloodLoss > 0.15f)
            {
                yield return new FloatMenuOption("Cannot donate blood (too much blood loss)", null);
                yield break;
            }
            if (selPawn.CanReserveAndReach(parent, PathEndMode.Touch, Danger.Some))
            {
                string bt = BloodTypeUtility.GetLabel(cp.BloodType);
                yield return new FloatMenuOption(
                    "CM_OrderDrawBlood".Translate(bt, parent.LabelShort),
                    () =>
                    {
                        Job j = JobMaker.MakeJob(ClinicalDefOf.CM_DrawBlood, selPawn, parent);
                        j.playerForced = true;
                        selPawn.jobs.TryTakeOrderedJob(j, JobTag.Misc);
                    });
            }
        }
    }

    public class CompProperties_MRIScanner : CompProperties
    {
        public CompProperties_MRIScanner() { compClass = typeof(CompMRIScanner); }
    }

    public class CompMRIScanner : ThingComp
    {
        public bool IsPowered => parent.TryGetComp<CompPowerTrader>()?.PowerOn ?? false;

        public override IEnumerable<FloatMenuOption> CompFloatMenuOptions(Pawn selPawn)
        {
            if (selPawn == null || !selPawn.RaceProps.Humanlike || selPawn.Dead || selPawn.Downed) yield break;
            if (!IsPowered)
            {
                yield return new FloatMenuOption("MRI Scanner unpowered", null);
                yield break;
            }
            if (selPawn.CanReserveAndReach(parent, PathEndMode.InteractionCell, Danger.Some))
            {
                yield return new FloatMenuOption(
                    "CM_OrderMRIScan".Translate(),
                    () =>
                    {
                        Job j = JobMaker.MakeJob(ClinicalDefOf.CM_MRIScan, parent);
                        j.playerForced = true;
                        selPawn.jobs.TryTakeOrderedJob(j, JobTag.Misc);
                    });
            }
        }
    }
}
