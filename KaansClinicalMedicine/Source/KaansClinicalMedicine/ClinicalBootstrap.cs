using HarmonyLib;
using Verse;

namespace KaansClinicalMedicine
{
    [StaticConstructorOnStartup]
    public static class ClinicalBootstrap
    {
        static ClinicalBootstrap()
        {
            Harmony harmony = new Harmony("kaan.clinicalmedicine");
            ClinicalHarmonyPatches.Apply(harmony);
            RimTalkCompat.TryRegister();

            Log.Message("[Kaan's Clinical Medicine] Initialized v1.0.0: 16 clinical diseases, ABO/Rh Blood Types & Blood Bank, Code Blue CPR/Defib resuscitation, Field Tourniquets, MRI Diagnostics & ER Dashboard.");
        }
    }
}
