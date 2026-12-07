using System.Collections.Generic;
using Verse;

namespace KaansClinicalMedicine
{
    public class PathologyEntry
    {
        public string DefName;
        public string Label;
        public string Specialty;
        public string TreatmentHint;
        public bool IsBacterial;
        public bool NeedsSaline;
        public bool NeedsCast;
        public bool NeedsMorphine;
        public bool IsContagious;
        public bool CanBeUndiagnosed;
        public bool IsGymSteroid;
        public float FeverImpact;
        public float SpO2Drop;
        public float BPDrop;
        public float HRSpike;
        public string Trigger;
    }

    public static class PathologyCatalog
    {
        public static readonly List<PathologyEntry> All = new List<PathologyEntry>();
        public static readonly Dictionary<string, PathologyEntry> ByDefName = new Dictionary<string, PathologyEntry>();
        public static readonly List<string> Specialties = new List<string>();
        private static bool initialized;

        public static void EnsureInit()
        {
            if (initialized) return;
            initialized = true;
            Add("CM_Pneumonia", "Pneumonia", "Pulmonary", "Tend + Antibiotics + IV Drip + ICU Ventilator", "BSG", 2.2f, 14.0f, 0.0f, 16.0f, "Cold");
            Add("CM_Tuberculosis", "Tuberculosis", "Pulmonary", "Sustained tending + Antibiotics + Quarantine", "BG", 1.1f, 8.0f, 0.0f, 10.0f, "Dirty");
            Add("CM_Meningitis", "Bacterial Meningitis", "Infectious", "Immediate high-quality tending + Antibiotics + IV", "B", 2.9f, 4.0f, 10.0f, 24.0f, "Sporadic");
            Add("CM_Sepsis", "Sepsis", "Infectious", "Emergency IV Saline + Antibiotics + Tending", "BS", 3.1f, 6.0f, 42.0f, 32.0f, "Dirty");
            Add("CM_DengueFever", "Dengue Fever", "Infectious", "Rest, Clinical Morphine & IV Saline", "MS", 2.4f, 2.0f, 12.0f, 18.0f, "Heat");
            Add("CM_Cholera", "Cholera", "Gastroenterology", "IV Saline Bag & IV Drip Stand rapidly stabilize", "BSG", 1.0f, 2.0f, 34.0f, 22.0f, "Food");
            Add("CM_Migraine", "Severe Migraine", "Neurology", "Non-lethal; Clinical Morphine & rest", "M", 0.0f, 0.0f, 0.0f, 10.0f, "Sporadic");
            Add("CM_Epilepsy", "Epilepsy", "Neurology", "Regular tending or permanent Neurosurgery", "0", 0.0f, 2.0f, 0.0f, 12.0f, "Sporadic");
            Add("CM_Concussion", "Concussion", "Neurology", "Blunt head trauma; bed rest & clinical monitoring", "0", 0.0f, 2.0f, 4.0f, 8.0f, "Combat");
            Add("CM_ClinicalDepression", "Clinical Burnout", "Psychiatry", "Supportive tending, rest & high colony mood", "0", 0.0f, 0.0f, 0.0f, 4.0f, "Sporadic");
            Add("CM_Hypertension", "Hypertension", "Cardiology", "Detectable via MRI; regular tending controls BP", "U", 0.0f, 0.0f, -52.0f, 12.0f, "Age");
            Add("CM_Appendicitis", "Appendicitis", "Gastroenterology", "Auto-queued Appendectomy Surgery before rupture!", "U", 1.8f, 0.0f, 8.0f, 20.0f, "Sporadic");
            Add("CM_KidneyStones", "Kidney Stones", "Endocrine & Renal", "IV Saline & Morphine, or Lithotripsy Surgery", "MS", 0.5f, 0.0f, 0.0f, 16.0f, "Food");
            Add("CM_InternalHemorrhage", "Internal Hemorrhage", "Cardiology", "Torso trauma; Auto-queued Trauma Surgery & Blood", "SU", 0.0f, 6.0f, 38.0f, 28.0f, "Combat");
            Add("CM_BoneFracture", "Bone Fracture", "Orthopedics", "Orthopedic Cast speeds healing 2.5x & cuts pain", "C", 0.0f, 0.0f, 0.0f, 10.0f, "Combat");
            Add("CM_Anemia", "Anemia", "Autoimmune", "Cured instantly by compatible Blood Transfusion", "S", 0.0f, 4.0f, 10.0f, 14.0f, "Combat");
            Add("CM_Pneumothorax", "Pneumothorax (Collapsed Lung)", "Pulmonary", "Auto-queued Chest Tube Surgery + ICU Ventilator", "0", 0.0f, 22.0f, 12.0f, 25.0f, "Combat");
            Add("CM_HypovolemicShock", "Circulatory Shock", "Cardiology", "Blood Transfusion, IV Saline, IV Drip or Epinephrine", "S", 0.0f, 6.0f, 45.0f, 38.0f, "Combat");
            Add("CM_Hypoxia", "Severe Hypoxia", "Pulmonary", "ICU Ventilator (+15% SpO2) & Epinephrine airway relief", "0", 0.0f, 24.0f, 10.0f, 30.0f, "Combat");
            Add("CM_TourniquetIschemia", "Tourniquet Ischemia", "Orthopedics", "Evacuate wounded to a bed so tourniquet releases", "0", 0.0f, 0.0f, 0.0f, 8.0f, "Combat");
            Add("CM_UndiagnosedSymptoms", "Undiagnosed Symptoms", "Neurology", "Auto-examined by Doctor or pinpoint MRI Scan", "0", 1.2f, 0.0f, 0.0f, 14.0f, "Sporadic");
            Add("CM_TornACL", "Torn Ligament (ACL)", "Orthopedics", "Orthopedic Cast or Orthopedic Ligament Surgery", "C", 0.0f, 0.0f, 0.0f, 8.0f, "Gym");
            Add("CM_RotatorCuffTear", "Rotator Cuff Tear", "Orthopedics", "Rest, tending & Orthopedic Cast restore shoulder", "C", 0.0f, 0.0f, 0.0f, 8.0f, "Gym");
            Add("CM_HerniatedDisc", "Herniated Spinal Disc", "Orthopedics", "Morphine + rest, or Spinal Decompression Surgery", "M", 0.0f, 0.0f, 0.0f, 12.0f, "Gym");
            Add("CM_DislocatedJoint", "Dislocated Joint", "Orthopedics", "Doctors rapidly reduce (pop back) via tending", "M", 0.0f, 0.0f, 0.0f, 16.0f, "Combat");
            Add("CM_Tendinitis", "Chronic Tendinitis", "Orthopedics", "Rest, tending, or Gym Ice Bath / Sauna", "0", 0.0f, 0.0f, 0.0f, 4.0f, "Gym");
            Add("CM_SteroidCardiomyopathy", "Steroid Cardiomyopathy", "Gym Steroid", "Heavy steroid cycles -> elevated BP; stop cycles", "UY", 0.0f, 2.0f, -32.0f, 18.0f, "Gym");
            Add("CM_Hepatotoxicity", "Steroid Hepatotoxicity", "Gym Steroid", "Oral steroids (Dianabol/Winstrol/Anavar) -> IV Saline", "SY", 0.4f, 0.0f, 6.0f, 10.0f, "Gym");
            Add("CM_EndocrineCrash", "Endocrine (HPTA) Crash", "Gym Steroid", "Off steroids without PCT -> take PCT or recover", "Y", 0.0f, 0.0f, 8.0f, 6.0f, "Gym");
            Add("CM_Rhabdomyolysis", "Rhabdomyolysis", "Gym Steroid", "Enhanced overtraining breakdown -> urgent IV Saline!", "SY", 0.8f, 2.0f, 18.0f, 22.0f, "Gym");
            Add("CM_AcuteBronchitis", "Acute Bronchitis", "Pulmonary", "Antibiotics — Inflammation of the bronchial airways causing persistent chest cough, wheezing, and mild fever.", "B", 1.1f, 5.0f, 0.0f, 10.0f, "Cold");
            Add("CM_Pleurisy", "Pleurisy", "Pulmonary", "Antibiotics + Morphine — Sharp stabbing chest pain when inhaling due to inflamed pleural linings around the l...", "BM", 1.2f, 7.0f, 0.0f, 14.0f, "Cold");
            Add("CM_PulmonaryEmbolism", "Pulmonary Embolism", "Pulmonary", "IV Saline + Examine/MRI — A dangerous blood clot lodged in a pulmonary artery causing sudden chest pain and r...", "SU", 0.6f, 18.0f, 26.0f, 38.0f, "Age");
            Add("CM_BronchialAsthma", "Bronchial Asthma", "Pulmonary", "Isolate (Contagious) — Recurring airway constriction triggered by dust, smoke, or exertion. Relieved quickly ...", "G", 0.0f, 9.0f, 0.0f, 12.0f, "Sporadic");
            Add("CM_Sinusitis", "Acute Sinusitis", "Pulmonary", "Antibiotics — Painful facial pressure and nasal congestion from inflamed sinus cavities.", "B", 0.8f, 2.0f, 0.0f, 6.0f, "Cold");
            Add("CM_Tonsillitis", "Tonsillitis", "Pulmonary", "Antibiotics + Isolate (Contagious) — Swollen infected tonsils causing sore throat, fever, and difficulty spea...", "BG", 1.5f, 2.0f, 0.0f, 10.0f, "Cold");
            Add("CM_Laryngitis", "Laryngitis", "Pulmonary", "Tending & Bed Rest — Inflammation of the vocal cords leaving the patient hoarse or unable to speak clearly.", "0", 0.5f, 1.0f, 0.0f, 4.0f, "Cold");
            Add("CM_Emphysema", "Emphysema", "Pulmonary", "Tending & Bed Rest — Chronic progressive lung air-sac damage from smoke or dust exposure reducing oxygen rese...", "0", 0.0f, 10.0f, 0.0f, 8.0f, "Age");
            Add("CM_PulmonaryEdema", "Pulmonary Edema", "Pulmonary", "Examine/MRI — Fluid accumulation inside lung air sacs causing severe shortness of breath and low blood oxygen.", "U", 0.4f, 16.0f, 14.0f, 24.0f, "Age");
            Add("CM_AllergicRhinitis", "Allergic Rhinitis", "Pulmonary", "Tending & Bed Rest — Seasonal pollen and dust allergy causing sneezing, itchy eyes, and mild congestion.", "0", 0.0f, 1.0f, 0.0f, 2.0f, "Sporadic");
            Add("CM_AtrialFibrillation", "Atrial Fibrillation", "Cardiology", "Examine/MRI — Irregular rapid heartbeat causing fluttering palpitations, dizziness, and reduced stamina.", "U", 0.0f, 4.0f, 12.0f, 44.0f, "Age");
            Add("CM_DeepVeinThrombosis", "Deep Vein Thrombosis", "Cardiology", "Examine/MRI — A painful deep blood clot in the lower leg causing swelling and dangerous embolism risk if unte...", "U", 0.4f, 3.0f, 8.0f, 14.0f, "Age");
            Add("CM_Pericarditis", "Pericarditis", "Cardiology", "Antibiotics + Morphine — Inflammation of the heart's protective sac causing sharp chest discomfort and mild f...", "BM", 1.2f, 4.0f, 10.0f, 18.0f, "Sporadic");
            Add("CM_Myocarditis", "Myocarditis", "Cardiology", "Examine/MRI — Viral or inflammatory weakening of the heart muscle causing fatigue, arrhythmia, and shortness ...", "U", 1.4f, 7.0f, 18.0f, 26.0f, "Sporadic");
            Add("CM_VaricoseVeins", "Varicose Veins", "Cardiology", "Tending & Bed Rest — Enlarged aching leg veins from prolonged standing and heavy carrying.", "0", 0.0f, 0.0f, 0.0f, 2.0f, "Age");
            Add("CM_OrthostaticHypotension", "Orthostatic Hypotension", "Cardiology", "IV Saline — Sudden drops in arterial blood pressure upon standing, causing lightheadedness. Responds well to ...", "S", 0.0f, 1.0f, 24.0f, 16.0f, "Sporadic");
            Add("CM_SinusBradycardia", "Bradycardia", "Cardiology", "Examine/MRI — Abnormally slow resting heart rate causing sluggish circulation and drowsiness.", "U", 0.0f, 3.0f, 14.0f, -26.0f, "Age");
            Add("CM_AnginaPectoris", "Angina Pectoris", "Cardiology", "Morphine + Examine/MRI — Tight crushing chest pain during exertion due to narrowed coronary blood flow.", "MU", 0.0f, 5.0f, -16.0f, 22.0f, "Age");
            Add("CM_RaynaudsPhenomenon", "Raynaud's Phenomenon", "Cardiology", "Tending & Bed Rest — Cold-triggered blood vessel spasms causing numb, pale fingers and reduced dexterity.", "0", -0.5f, 0.0f, 0.0f, 4.0f, "Cold");
            Add("CM_Endocarditis", "Infective Endocarditis", "Cardiology", "Antibiotics + Examine/MRI — Serious bacterial infection of the inner heart valves causing high fever and bloo...", "BU", 2.4f, 8.0f, 20.0f, 30.0f, "Dirty");
            Add("CM_Gastritis", "Acute Gastritis", "Gastroenterology", "IV Saline — Painful stomach lining inflammation causing burning nausea and poor appetite.", "S", 0.5f, 0.0f, 4.0f, 8.0f, "Food");
            Add("CM_PepticUlcer", "Peptic Ulcer", "Gastroenterology", "Morphine + Examine/MRI — Eroded stomach or duodenal ulcer causing gnawing abdominal pain and slow internal bl...", "MU", 0.3f, 2.0f, 12.0f, 14.0f, "Food");
            Add("CM_Gallstones", "Gallstones (Cholecystitis)", "Gastroenterology", "IV Saline + Morphine + Examine/MRI — Blocked bile duct causing sharp upper-right abdominal colic, nausea, and...", "MSU", 1.1f, 1.0f, 6.0f, 16.0f, "Food");
            Add("CM_AcutePancreatitis", "Acute Pancreatitis", "Gastroenterology", "IV Saline + Morphine + Examine/MRI — Severe painful inflammation of the pancreas requiring urgent IV Saline h...", "MSU", 1.8f, 4.0f, 24.0f, 28.0f, "Food");
            Add("CM_ViralHepatitis", "Viral Hepatitis", "Gastroenterology", "IV Saline — Liver inflammation causing jaundice, dark fatigue, nausea, and reduced toxin filtration.", "S", 1.3f, 1.0f, 8.0f, 10.0f, "Food");
            Add("CM_Diverticulitis", "Diverticulitis", "Gastroenterology", "Antibiotics — Infected pouches in the intestinal wall causing lower-left abdominal cramping and fever.", "B", 1.6f, 1.0f, 6.0f, 14.0f, "Age");
            Add("CM_IBSFlare", "Irritable Bowel Flare", "Gastroenterology", "Tending & Bed Rest — Stress-induced intestinal cramping and digestive discomfort.", "0", 0.0f, 0.0f, 0.0f, 6.0f, "Sporadic");
            Add("CM_GERD", "Acid Reflux (GERD)", "Gastroenterology", "Tending & Bed Rest — Chronic stomach acid irritation causing heartburn and disrupted sleep.", "0", 0.0f, 0.0f, 0.0f, 2.0f, "Food");
            Add("CM_CeliacFlare", "Celiac Enteropathy", "Gastroenterology", "IV Saline — Autoimmune gut inflammation causing cramping, nutrient malabsorption, and fatigue.", "S", 0.2f, 0.0f, 4.0f, 6.0f, "Food");
            Add("CM_Peritonitis", "Peritonitis", "Gastroenterology", "Antibiotics + IV Saline + Examine/MRI — Severe abdominal cavity membrane infection causing rigid abdomen, hig...", "BSU", 2.8f, 6.0f, 28.0f, 36.0f, "Dirty");
            Add("CM_TyphoidFever", "Typhoid Fever", "Infectious", "Antibiotics + IV Saline + Isolate (Contagious) — Systemic enteric bacterial fever causing sustained high temp...", "BSG", 2.8f, 4.0f, 16.0f, 22.0f, "Dirty");
            Add("CM_LymeDisease", "Lyme Disease", "Infectious", "Antibiotics — Tick-borne bacterial infection causing bulls-eye rash, joint aches, and neurological fatigue.", "B", 1.4f, 1.0f, 4.0f, 10.0f, "Sporadic");
            Add("CM_Tetanus", "Tetanus", "Infectious", "Antibiotics + Morphine — Severe wound toxin causing painful jaw lock and rigid muscle spasms. Requires urgent...", "BM", 1.5f, 10.0f, 12.0f, 28.0f, "Dirty");
            Add("CM_Leptospirosis", "Leptospirosis", "Infectious", "Antibiotics + IV Saline — Waterborne bacterial infection causing fever, calf pain, and kidney/liver strain.", "BS", 2.2f, 3.0f, 14.0f, 20.0f, "Dirty");
            Add("CM_YellowFever", "Yellow Fever", "Infectious", "IV Saline — Serious tropical mosquito-borne viral fever causing jaundice, chills, and bleeding risk.", "S", 2.9f, 5.0f, 20.0f, 24.0f, "Heat");
            Add("CM_ScarletFever", "Scarlet Fever", "Infectious", "Antibiotics + Isolate (Contagious) — Streptococcal infection causing bright rash, sore throat, and high fever...", "BG", 2.1f, 2.0f, 6.0f, 16.0f, "Sporadic");
            Add("CM_Shingles", "Shingles (Herpes Zoster)", "Infectious", "Morphine — Painful blistering nerve-band rash triggered by stress or low immunity.", "M", 0.7f, 0.0f, 0.0f, 10.0f, "Age");
            Add("CM_Mononucleosis", "Mononucleosis", "Infectious", "Isolate (Contagious) — Prolonged viral fatigue, swollen lymph nodes, and sore throat lasting several days.", "G", 1.3f, 1.0f, 4.0f, 10.0f, "Sporadic");
            Add("CM_Cellulitis", "Cellulitis", "Infectious", "Antibiotics — Spreading painful bacterial skin and subcutaneous tissue infection requiring Antibiotics.", "B", 1.5f, 1.0f, 6.0f, 14.0f, "Dirty");
            Add("CM_Osteomyelitis", "Osteomyelitis", "Infectious", "Antibiotics + Morphine + Examine/MRI — Deep bone infection following severe trauma causing throbbing pain and...", "BMU", 2.0f, 2.0f, 10.0f, 20.0f, "Combat");
            Add("CM_FungalThrush", "Systemic Candidiasis", "Infectious", "Tending & Bed Rest — Opportunistic fungal infection causing oral discomfort and fatigue, especially after hea...", "0", 0.6f, 1.0f, 2.0f, 6.0f, "Dirty");
            Add("CM_Norovirus", "Norovirus Gastroenteritis", "Infectious", "IV Saline + Isolate (Contagious) — Rapid contagious stomach virus causing intense nausea and dehydration. Flu...", "SG", 1.1f, 1.0f, 16.0f, 18.0f, "Food");
            Add("CM_BellsPalsy", "Bell's Palsy", "Neurology", "Tending & Bed Rest — Sudden temporary one-sided facial nerve weakness impairing speech and blinking.", "0", 0.0f, 0.0f, 0.0f, 4.0f, "Cold");
            Add("CM_VertigoBPPV", "Acute Vertigo (BPPV)", "Neurology", "Tending & Bed Rest — Inner-ear balance disruption causing spinning dizziness and unsteady walking.", "0", 0.0f, 0.0f, 4.0f, 10.0f, "Sporadic");
            Add("CM_TrigeminalNeuralgia", "Trigeminal Neuralgia", "Neurology", "Morphine — Electric-shock facial nerve pain bursts; eased rapidly with Clinical Morphine.", "M", 0.0f, 0.0f, 0.0f, 16.0f, "Age");
            Add("CM_Sciatica", "Sciatica", "Neurology", "Morphine — Radiating lower-back-to-leg nerve pain from lumbar compression.", "M", 0.0f, 0.0f, 0.0f, 10.0f, "Gym");
            Add("CM_CarpalTunnel", "Carpal Tunnel Syndrome", "Neurology", "Orthopedic Cast — Compressed wrist nerve from nonstop crafting or benching causing hand tingling and weak grip.", "C", 0.0f, 0.0f, 0.0f, 4.0f, "Sporadic");
            Add("CM_PeripheralNeuropathy", "Peripheral Neuropathy", "Neurology", "Tending & Bed Rest — Nerve tingling and numbness in hands and feet impairing fine coordination.", "0", 0.0f, 0.0f, 0.0f, 4.0f, "Age");
            Add("CM_Tinnitus", "Acute Tinnitus", "Neurology", "Tending & Bed Rest — Persistent high-pitched ringing in the ears following explosions or gunfire.", "0", 0.0f, 0.0f, 0.0f, 4.0f, "Combat");
            Add("CM_ClusterHeadache", "Cluster Headache", "Neurology", "Morphine — Excruciating unilateral eye-socket headache attacks; Morphine provides immediate relief.", "M", 0.0f, 0.0f, 0.0f, 18.0f, "Sporadic");
            Add("CM_RestlessLegs", "Restless Legs Syndrome", "Neurology", "Tending & Bed Rest — Uncomfortable nighttime leg urges disrupting sleep quality and recovery.", "0", 0.0f, 0.0f, 0.0f, 4.0f, "Sporadic");
            Add("CM_OpticNeuritis", "Optic Neuritis", "Neurology", "Tending & Bed Rest — Inflammation of the optic nerve causing dim, blurred vision and eye ache.", "0", 0.3f, 0.0f, 0.0f, 6.0f, "Sporadic");
            Add("CM_MeniscusTear", "Meniscus Tear", "Orthopedics", "Orthopedic Cast — Torn knee cartilage causing catching pain and limp during sprinting or squatting.", "C", 0.0f, 0.0f, 0.0f, 8.0f, "Gym");
            Add("CM_AchillesRupture", "Achilles Tendon Rupture", "Orthopedics", "Orthopedic Cast + Morphine — Snapped heel tendon crippling sprinting until immobilized in an Orthopedic Cast.", "CM", 0.0f, 0.0f, 0.0f, 14.0f, "Gym");
            Add("CM_PlantarFasciitis", "Plantar Fasciitis", "Orthopedics", "Tending & Bed Rest — Stabbing heel-arch inflammation from endless marching and hauling.", "0", 0.0f, 0.0f, 0.0f, 4.0f, "Sporadic");
            Add("CM_ShinSplints", "Shin Splints", "Orthopedics", "Tending & Bed Rest — Aching tibial stress inflammation from heavy running and cardio sessions.", "0", 0.0f, 0.0f, 0.0f, 4.0f, "Gym");
            Add("CM_StressFracture", "Stress Fracture", "Orthopedics", "Orthopedic Cast — Microscopic hairline bone crack from repetitive heavy impact. Responds cleanly to an Orthop...", "C", 0.0f, 0.0f, 0.0f, 8.0f, "Gym");
            Add("CM_FrozenShoulder", "Frozen Shoulder", "Orthopedics", "Tending & Bed Rest — Stiff inflamed shoulder capsule limiting reach and overhead work.", "0", 0.0f, 0.0f, 0.0f, 6.0f, "Age");
            Add("CM_TennisElbow", "Lateral Epicondylitis", "Orthopedics", "Tending & Bed Rest — Overworked forearm tendonitis causing sharp grip pain during melee or crafting.", "0", 0.0f, 0.0f, 0.0f, 4.0f, "Gym");
            Add("CM_Bursitis", "Joint Bursitis", "Orthopedics", "Tending & Bed Rest — Swollen fluid sac cushioning the elbow, hip, or knee causing tender movement.", "0", 0.3f, 0.0f, 0.0f, 6.0f, "Sporadic");
            Add("CM_Costochondritis", "Costochondritis", "Orthopedics", "Morphine — Bruised inflamed rib cartilage causing chest tenderness when breathing deeply.", "M", 0.0f, 3.0f, 0.0f, 10.0f, "Combat");
            Add("CM_Whiplash", "Cervical Whiplash", "Orthopedics", "Morphine — Acute neck strain from explosions, throws, or blunt impacts causing stiff painful turning.", "M", 0.0f, 0.0f, 0.0f, 10.0f, "Combat");
            Add("CM_UrinaryTractInf", "Urinary Tract Infection", "Endocrine & Renal", "Antibiotics + IV Saline — Painful bacterial bladder infection causing discomfort and mild fever; clears swift...", "BS", 1.0f, 0.0f, 2.0f, 10.0f, "Dirty");
            Add("CM_Pyelonephritis", "Kidney Infection", "Endocrine & Renal", "Antibiotics + IV Saline — Serious ascending bacterial kidney infection causing flank pain, high fever, and fi...", "BS", 2.5f, 2.0f, 14.0f, 24.0f, "Dirty");
            Add("CM_Hypothyroidism", "Hypothyroidism", "Endocrine & Renal", "Examine/MRI — Underactive thyroid slowing metabolism, energy, and cold tolerance.", "U", -0.8f, 0.0f, 6.0f, -10.0f, "Age");
            Add("CM_Hyperthyroidism", "Hyperthyroidism", "Endocrine & Renal", "Examine/MRI — Overactive thyroid causing racing heart, heat sensitivity, and tremors.", "U", 0.9f, 0.0f, -14.0f, 28.0f, "Age");
            Add("CM_Hyperglycemia", "Hyperglycemia", "Endocrine & Renal", "IV Saline + Examine/MRI — Elevated blood sugar causing thirst, sluggish healing, and blurry vision; IV Saline...", "SU", 0.2f, 1.0f, 6.0f, 10.0f, "Food");
            Add("CM_Hypoglycemia", "Acute Hypoglycemia", "Endocrine & Renal", "IV Saline — Sudden blood sugar crash causing trembling, cold sweats, and dizziness.", "S", -0.4f, 1.0f, 12.0f, 22.0f, "Food");
            Add("CM_GoutFlare", "Acute Gout Flare", "Endocrine & Renal", "IV Saline + Morphine — Crystallized uric acid in toe and ankle joints causing intense fiery joint pain.", "MS", 0.6f, 0.0f, 0.0f, 14.0f, "Food");
            Add("CM_VitaminDDef", "Vitamin D Deficiency", "Endocrine & Renal", "Tending & Bed Rest — Low sunlight deficiency causing bone ache, low mood, and sluggish immunity.", "0", 0.0f, 0.0f, 0.0f, 2.0f, "Cold");
            Add("CM_Scurvy", "Scurvy", "Endocrine & Renal", "IV Saline — Severe vitamin C deficiency causing bleeding gums, weak connective tissue, and slow healing.", "S", 0.0f, 1.0f, 8.0f, 10.0f, "Food");
            Add("CM_ElectrolyteImbalance", "Electrolyte Imbalance", "Endocrine & Renal", "IV Saline — Low sodium and potassium from heavy sweating or heat causing muscle cramps and irregular pulse. C...", "S", 0.2f, 2.0f, 16.0f, 20.0f, "Heat");
            Add("CM_EczemaFlare", "Eczema Flare", "Dermatology", "Tending & Bed Rest — Itchy cracked inflamed skin patches distracting concentration.", "0", 0.0f, 0.0f, 0.0f, 4.0f, "Sporadic");
            Add("CM_Psoriasis", "Psoriasis", "Dermatology", "Tending & Bed Rest — Chronic scaly immune skin plaques causing mild discomfort and joint stiffness.", "0", 0.0f, 0.0f, 0.0f, 2.0f, "Sporadic");
            Add("CM_ContactDermatitis", "Contact Dermatitis", "Dermatology", "Tending & Bed Rest — Red blistering allergic skin rash from harsh chemicals or toxic plants.", "0", 0.2f, 0.0f, 0.0f, 6.0f, "Sporadic");
            Add("CM_SevereSunburn", "Severe Sunburn", "Dermatology", "IV Saline — Painful UV skin burn from blistering heatwaves causing tenderness and fluid loss.", "S", 0.9f, 0.0f, 6.0f, 12.0f, "Heat");
            Add("CM_Frostnip", "Frostnip", "Dermatology", "Tending & Bed Rest — Early cold-induced freezing of exposed skin causing stinging numbness before true frostb...", "0", -1.2f, 0.0f, 0.0f, 8.0f, "Cold");
            Add("CM_TrenchFoot", "Trench Foot", "Dermatology", "Antibiotics — Prolonged cold damp foot immersion causing painful swollen feet and limp.", "B", -0.4f, 0.0f, 0.0f, 8.0f, "Cold");
            Add("CM_HeatExhaustion", "Heat Exhaustion", "Dermatology", "IV Saline — Heavy sweating, nausea, and dizzy weakness in extreme heat. IV Saline rapidly restores balance!", "S", 1.8f, 2.0f, 20.0f, 28.0f, "Heat");
            Add("CM_UrticariaHives", "Acute Hives (Urticaria)", "Dermatology", "Tending & Bed Rest — Sudden raised allergic welts across the skin causing intense itching.", "0", 0.2f, 1.0f, 4.0f, 8.0f, "Sporadic");
            Add("CM_RheumatoidArthritis", "Rheumatoid Arthritis", "Autoimmune", "Morphine — Autoimmune joint inflammation causing morning stiffness, swelling, and aching hands.", "M", 0.4f, 0.0f, 0.0f, 6.0f, "Age");
            Add("CM_LupusFlare", "Lupus Flare", "Autoimmune", "Examine/MRI — Systemic autoimmune flare causing butterfly rash, fever, joint pain, and fatigue.", "U", 1.3f, 2.0f, 8.0f, 12.0f, "Sporadic");
            Add("CM_Thrombocytopenia", "Thrombocytopenia", "Autoimmune", "Examine/MRI — Critically low blood platelet count causing easy bruising and prolonged bleeding. Blood Transfu...", "U", 0.2f, 2.0f, 10.0f, 12.0f, "Sporadic");
            Add("CM_Hemochromatosis", "Hemochromatosis", "Autoimmune", "Examine/MRI — Excess iron buildup stressing liver and joints; safely relieved by periodic Blood Donation!", "U", 0.0f, 0.0f, 0.0f, 6.0f, "Age");
            Add("CM_BenignCyst", "Inflamed Benign Cyst", "Autoimmune", "Tending & Bed Rest — A tender localized benign fluid sac causing discomfort until tended or drained.", "0", 0.2f, 0.0f, 0.0f, 4.0f, "Sporadic");
            Add("CM_Lymphadenitis", "Lymphadenitis", "Autoimmune", "Antibiotics — Painfully swollen infected lymph nodes fighting off a localized bacterial threat.", "B", 1.4f, 1.0f, 4.0f, 12.0f, "Dirty");
            Add("CM_PanicDisorder", "Acute Panic Attack", "Psychiatry", "Tending & Bed Rest — Sudden surge of racing heart, hyperventilation, and overwhelming dread; passes cleanly w...", "0", 0.2f, 4.0f, -16.0f, 46.0f, "Sporadic");
            Add("CM_InsomniaDisorder", "Chronic Insomnia", "Psychiatry", "Tending & Bed Rest — Persistent difficulty falling asleep leaving the colonist exhausted and irritable.", "0", 0.0f, 0.0f, 0.0f, 8.0f, "Sporadic");
            Add("CM_PTSDEpisode", "Combat Stress (PTSD)", "Psychiatry", "Tending & Bed Rest — Intrusive battlefield hypervigilance and fatigue following brutal raids; eases with supp...", "0", 0.0f, 0.0f, -10.0f, 18.0f, "Combat");
            Add("CM_Gynecomastia", "Steroid Gynecomastia", "Gym Steroid", "Stop Steroids / PCT — Estrogen-rebound chest tissue tenderness caused by heavy aromatizing steroid cycles (Te...", "Y", 0.0f, 0.0f, 0.0f, 4.0f, "Gym");
        }

        private static void Add(string defName, string label, string spec, string hint, string flags, float fever, float spo2Drop, float bpDrop, float hrSpike, string trigger)
        {
            var e = new PathologyEntry
            {
                DefName = defName, Label = label, Specialty = spec, TreatmentHint = hint,
                IsBacterial = flags.Contains("B"), NeedsSaline = flags.Contains("S"),
                NeedsCast = flags.Contains("C"), NeedsMorphine = flags.Contains("M"),
                IsContagious = flags.Contains("G"), CanBeUndiagnosed = flags.Contains("U"),
                IsGymSteroid = flags.Contains("Y"),
                FeverImpact = fever, SpO2Drop = spo2Drop, BPDrop = bpDrop, HRSpike = hrSpike, Trigger = trigger
            };
            All.Add(e);
            ByDefName[defName] = e;
            if (!Specialties.Contains(spec)) Specialties.Add(spec);
        }
    }
}
