using RimWorld;
using Verse;

namespace KaansClinicalMedicine
{
    [DefOf]
    public static class ClinicalDefOf
    {
        // 16 Clinical Diseases
        public static HediffDef CM_Pneumonia;
        public static HediffDef CM_Tuberculosis;
        public static HediffDef CM_Meningitis;
        public static HediffDef CM_Sepsis;
        public static HediffDef CM_DengueFever;
        public static HediffDef CM_Cholera;
        public static HediffDef CM_Migraine;
        public static HediffDef CM_Epilepsy;
        public static HediffDef CM_Concussion;
        public static HediffDef CM_ClinicalDepression;
        public static HediffDef CM_Hypertension;
        public static HediffDef CM_Appendicitis;
        public static HediffDef CM_KidneyStones;
        public static HediffDef CM_InternalHemorrhage;
        public static HediffDef CM_BoneFracture;
        public static HediffDef CM_Anemia;
        public static HediffDef CM_Pneumothorax;
        public static HediffDef CM_HypovolemicShock;
        public static HediffDef CM_Hypoxia;
        public static HediffDef CM_TourniquetIschemia;
        public static HediffDef CM_UndiagnosedSymptoms;
        public static HediffDef CM_TornACL;
        public static HediffDef CM_RotatorCuffTear;
        public static HediffDef CM_HerniatedDisc;
        public static HediffDef CM_DislocatedJoint;
        public static HediffDef CM_Tendinitis;
        public static HediffDef CM_SteroidCardiomyopathy;
        public static HediffDef CM_Hepatotoxicity;
        public static HediffDef CM_EndocrineCrash;
        public static HediffDef CM_Rhabdomyolysis;

        // Clinical Emergency & Treatment Hediffs
        public static HediffDef CM_CardiacArrest;
        public static HediffDef CM_PostResuscitation;
        public static HediffDef CM_TourniquetApplied;
        public static HediffDef CM_OrthopedicCastBuff;
        public static HediffDef CM_AntibioticsActive;
        public static HediffDef CM_MorphineActive;
        public static HediffDef CM_EpinephrineActive;
        public static HediffDef CM_SalineHydrated;
        public static HediffDef CM_DiagnosticScanBuff;
        public static HediffDef CM_HemolyticReaction;
        public static HediffDef CM_BloodDonorFatigue;

        // Buildings & Items
        public static ThingDef CM_IVDripStand;
        public static ThingDef CM_DefibCrashCart;
        public static ThingDef CM_BloodBankFridge;
        public static ThingDef CM_MRIScanner;
        public static ThingDef CM_MedicalCabinet;
        public static ThingDef CM_SurgicalLamp;
        public static ThingDef CM_VentilatorUnit;
        public static ThingDef CM_XRayLightbox;
        public static ThingDef CM_UltrasoundCart;
        public static ThingDef CM_AutoclaveSterilizer;
        public static ThingDef CM_OxygenCylinderRack;
        public static ThingDef CM_BloodPack;
        public static ThingDef CM_Antibiotics;
        public static ThingDef CM_Morphine;
        public static ThingDef CM_Epinephrine;
        public static ThingDef CM_SalineIVBag;
        public static ThingDef CM_OrthopedicCast;

        // Jobs, Recipes & Thoughts
        public static JobDef CM_PerformCPR;
        public static JobDef CM_ApplyTourniquet;
        public static JobDef CM_DrawBlood;
        public static JobDef CM_TransfuseBlood;
        public static JobDef CM_MRIScan;
        public static JobDef CM_ClinicalExamine;
        public static JobDef CM_AdministerClinicalSupply;

        public static RecipeDef CM_Surgery_ChestTube;
        public static RecipeDef CM_Surgery_Appendectomy;
        public static RecipeDef CM_Surgery_InternalHemorrhage;

        public static ThoughtDef CM_SavedMyLife;
        public static ThoughtDef CM_SurvivedCodeBlue;
        public static ThoughtDef CM_BloodDonorPride;

        static ClinicalDefOf()
        {
            DefOfHelper.EnsureInitializedInCtor(typeof(ClinicalDefOf));
        }
    }
}
