using System;
using System.Collections.Generic;
using System.Linq;
using RimWorld;
using UnityEngine;
using Verse;

namespace KaansLivingTraits
{
    public class CompProperties_LivingTraits : CompProperties
    {
        public CompProperties_LivingTraits()
        {
            compClass = typeof(CompLivingTraits);
        }
    }

    public class CompLivingTraits : ThingComp
    {
        private Dictionary<string, float> trackProgress = new Dictionary<string, float>();
        private HashSet<string> pausedTracks = new HashSet<string>();
        private List<string> chronicleEntries = new List<string>();
        private int overcomeWorkTagsMask;
        private int activeChallengeTagMask;
        private float activeChallengeProgress;
        private int traitsEvolvedCount;
        private int incapabilitiesOvercomeCount;
        private int ticksSinceLastDrug = 60000;

        [Unsaved] private IntVec3 lastObservedCell = IntVec3.Invalid;

        public Pawn Pawn => parent as Pawn;

        public WorkTags OvercomeWorkTags => (WorkTags)overcomeWorkTagsMask;
        public WorkTags ActiveChallengeTag => (WorkTags)activeChallengeTagMask;
        public float ActiveChallengeProgress => activeChallengeProgress;
        public int TraitsEvolvedCount => traitsEvolvedCount;
        public int IncapabilitiesOvercomeCount => incapabilitiesOvercomeCount;
        public IReadOnlyList<string> Chronicle => chronicleEntries ?? (chronicleEntries = new List<string>());

        public static readonly WorkTags[] OvercomableTags = new[]
        {
            WorkTags.ManualDumb,
            WorkTags.Hauling,
            WorkTags.Cleaning,
            WorkTags.Firefighting,
            WorkTags.Caring,
            WorkTags.Social,
            WorkTags.Cooking,
            WorkTags.PlantWork,
            WorkTags.Mining,
            WorkTags.Animals,
            WorkTags.Crafting,
            WorkTags.Artistic,
            WorkTags.Intellectual,
            WorkTags.ManualSkilled,
            WorkTags.Violent
        };

        public override void PostExposeData()
        {
            base.PostExposeData();
            Scribe_Collections.Look(ref trackProgress, "lt_trackProgress", LookMode.Value, LookMode.Value);
            Scribe_Collections.Look(ref pausedTracks, "lt_pausedTracks", LookMode.Value);
            Scribe_Collections.Look(ref chronicleEntries, "lt_chronicle", LookMode.Value);
            Scribe_Values.Look(ref overcomeWorkTagsMask, "lt_overcomeMask", 0);
            Scribe_Values.Look(ref activeChallengeTagMask, "lt_activeChallengeMask", 0);
            Scribe_Values.Look(ref activeChallengeProgress, "lt_activeChallengeProg", 0f);
            Scribe_Values.Look(ref traitsEvolvedCount, "lt_traitsEvolved", 0);
            Scribe_Values.Look(ref incapabilitiesOvercomeCount, "lt_incapOvercome", 0);
            Scribe_Values.Look(ref ticksSinceLastDrug, "lt_ticksSinceDrug", 60000);

            if (Scribe.mode == LoadSaveMode.PostLoadInit)
            {
                if (trackProgress == null) trackProgress = new Dictionary<string, float>();
                if (pausedTracks == null) pausedTracks = new HashSet<string>();
                if (chronicleEntries == null) chronicleEntries = new List<string>();
            }
        }

        public bool IsTrackPaused(GrowthTrackId id) => pausedTracks != null && pausedTracks.Contains(id.ToString());

        public void ToggleTrackPaused(GrowthTrackId id)
        {
            if (pausedTracks == null) pausedTracks = new HashSet<string>();
            string key = id.ToString();
            if (!pausedTracks.Remove(key)) pausedTracks.Add(key);
        }

        public float GetProgress(GrowthTrackId id)
        {
            if (trackProgress != null && trackProgress.TryGetValue(id.ToString(), out float v))
                return Mathf.Clamp(v, 0f, 100f);
            return 0f;
        }

        public void AddProgress(GrowthTrackId id, float amount, bool ignorePause = false)
        {
            Pawn p = Pawn;
            if (p == null || p.Dead || !p.IsColonist || amount <= 0f) return;
            if (!ignorePause && IsTrackPaused(id)) return;

            var info = GrowthTrackCatalog.GetInfo(id);
            if (info.IsQuirkOrGrimdark && !(LivingTraitsMod.Settings?.allowNegativeTraitEvolution ?? false)) return;
            if (info.RequiresGymExpansion && !GymSynergyBridge.IsGymExpansionActive) return;
            if (!CanAdvanceTrack(id, out _)) return;

            if (trackProgress == null) trackProgress = new Dictionary<string, float>();
            float speed = LivingTraitsMod.Settings?.growthSpeedMultiplier ?? 1.0f;
            float next = GetProgress(id) + amount * speed;

            if (next >= 100f)
            {
                trackProgress[id.ToString()] = 0f;
                TryTriggerBreakthrough(id);
            }
            else
            {
                trackProgress[id.ToString()] = next;
            }
        }

        public override void CompTickRare()
        {
            base.CompTickRare();
            Pawn p = Pawn;
            if (p == null || !p.Spawned || p.Dead || !p.IsColonist) return;

            ticksSinceLastDrug = Math.Min(ticksSinceLastDrug + 250, 9000000);

            // 0. Passive Recovery & Physical Conditions (even while resting in bed!)
            if (p.health?.hediffSet != null)
            {
                if (HasActiveImmunizableDisease(p))
                    AddProgress(GrowthTrackId.IronImmunity, 0.35f);

                float pain = p.health.hediffSet.PainTotal;
                if (pain >= 0.42f)
                {
                    AddProgress(GrowthTrackId.PainTolerance, 0.24f);
                    AddProgress(GrowthTrackId.CombatGrit, 0.06f);
                }

                if (p.IsHashIntervalTick(1000) && CountArtificialParts(p) >= 2)
                    AddProgress(GrowthTrackId.BionicEmbrace, 0.45f);
            }

            // Quality sleep discipline in an actual bed -> Heavy Sleeper overcome -> Quick Sleeper -> Early Bird!
            if (!p.Awake() && p.CurrentBed() != null && !p.Downed)
            {
                AddProgress(GrowthTrackId.SleepDiscipline, 0.09f);
                lastObservedCell = p.Position;
                return;
            }

            if (p.Downed || !p.Awake()) return;

            // 1. Track Active Incapability Overcome Challenge (Dumb Labor, Firefighting, Social, etc.)
            if (activeChallengeTagMask != 0 && (LivingTraitsMod.Settings?.allowOvercomeIncapabilities ?? true))
            {
                WorkTags tag = (WorkTags)activeChallengeTagMask;
                if ((p.CombinedDisabledWorkTags & tag) == WorkTags.None)
                {
                    activeChallengeTagMask = 0;
                    activeChallengeProgress = 0f;
                }
                else if (!p.InMentalState)
                {
                    float daysReq = Mathf.Max(2f, LivingTraitsMod.Settings?.daysToOvercomeIncapability ?? 12f);
                    float moodMult = (p.needs?.mood != null && p.needs.mood.CurLevel > 0.65f) ? 1.20f : 0.90f;
                    float workMult = (p.CurJob != null && p.CurJob.def != JobDefOf.GotoWander && p.CurJob.def != JobDefOf.Wait_Wander) ? 1.15f : 0.75f;
                    float perRareTick = (100f / (daysReq * 180f)) * moodMult * workMult * (LivingTraitsMod.Settings?.growthSpeedMultiplier ?? 1.0f);
                    activeChallengeProgress += perRareTick;
                    if (activeChallengeProgress >= 100f)
                        CompleteActiveChallenge();
                }
            }

            if (p.InMentalState) return;

            // 2. Movement / Running Endurance
            if (lastObservedCell.IsValid && lastObservedCell != p.Position)
            {
                float moved = Mathf.Min(18f, p.Position.DistanceTo(lastObservedCell));
                if (moved >= 2f) AddProgress(GrowthTrackId.RunningEndurance, moved * 0.018f);
            }
            lastObservedCell = p.Position;

            // 3. Job-Specific Growth (Core + All 11 Vocation Tracks!)
            JobDef jdef = p.CurJob?.def;
            bool isWorking = jdef != null && jdef != JobDefOf.Wait &&
                             jdef != JobDefOf.GotoWander && jdef != JobDefOf.Wait_Wander &&
                             jdef != JobDefOf.LayDown;

            float mood = p.needs?.mood?.CurLevel ?? 0.6f;

            if (isWorking)
            {
                AddProgress(GrowthTrackId.WorkEthic, 0.085f);

                int hour = GenLocalDate.HourOfDay(p);
                if (hour >= 22 || hour <= 4)
                    AddProgress(GrowthTrackId.NightAdaptation, 0.14f);

                string dn = jdef.defName ?? "";

                if (jdef == JobDefOf.Research)
                    AddProgress(GrowthTrackId.ScholarlyMind, 0.16f);
                else if (jdef == JobDefOf.BeatFire)
                    AddProgress(GrowthTrackId.FireDiscipline, 2.2f);
                else if (jdef == JobDefOf.Meditate)
                    AddProgress(GrowthTrackId.PsychicAttunement, 0.35f);
                else if (dn == "Mine" || dn == "OperateDeepDrill")
                    AddProgress(GrowthTrackId.MiningMastery, 0.18f);
                else if (dn == "FinishFrame" || dn == "Repair" || dn == "SmoothFloor" || dn == "SmoothWall" || dn == "BuildRoof" || dn == "Deconstruct")
                    AddProgress(GrowthTrackId.ConstructionMastery, 0.18f);
                else if (dn == "Sow" || dn == "Harvest" || dn == "HarvestDesignated" || dn == "CutPlant" || dn == "CutPlantDesignated")
                    AddProgress(GrowthTrackId.AgricultureMastery, 0.18f);
                else if (dn == "Tame" || dn == "Train" || dn == "Milk" || dn == "Shear" || dn == "Slaughter" || dn == "RopeToPen")
                    AddProgress(GrowthTrackId.AnimalKinship, 0.28f);
                else if (dn == "Clean")
                    AddProgress(GrowthTrackId.SanitationDiscipline, 0.24f);
                else if (dn.StartsWith("Haul"))
                    AddProgress(GrowthTrackId.HaulingLogistics, 0.22f);
                else if (dn == "PrisonerAttemptRecruit" || dn == "PrisonerConvert" || dn == "TradeWithPawn")
                    AddProgress(GrowthTrackId.DiplomacyTrade, 0.45f);
                else if (jdef == JobDefOf.DoBill)
                {
                    RecipeDef rec = p.CurJob?.RecipeDef;
                    SkillDef ws = rec?.workSkill;
                    string rName = rec?.defName ?? "";

                    if (ws == SkillDefOf.Cooking || rName.Contains("Cook") || rName.Contains("Meal"))
                    {
                        AddProgress(GrowthTrackId.CulinaryCraft, 0.18f);
                        AddProgress(GrowthTrackId.CulinaryDevotion, 0.16f);
                    }
                    else if (ws == SkillDefOf.Crafting)
                    {
                        AddProgress(GrowthTrackId.CraftMastery, 0.18f);
                    }
                    else if (ws == SkillDefOf.Intellectual)
                    {
                        AddProgress(GrowthTrackId.ScholarlyMind, 0.15f);
                    }
                    else if (ws == SkillDefOf.Medicine)
                    {
                        AddProgress(GrowthTrackId.MedicalCompassion, 0.22f);
                    }

                    if ((ws == SkillDefOf.Artistic || rName.Contains("Sculpture")) && mood < 0.55f)
                        AddProgress(GrowthTrackId.ArtisticSoul, 0.28f);
                }

                // Obsessive grinding under heavy stress -> Neurotic / Very Neurotic (if grimdark enabled)
                if (mood < 0.45f)
                    AddProgress(GrowthTrackId.PerfectionistStress, 0.15f);
            }

            // 4. Climate Survival (Freezing Cold -> Frostborn | Scorching Heat -> Desert Nomad)
            float temp = p.AmbientTemperature;
            if (temp <= -5f)
                AddProgress(GrowthTrackId.ColdEndurance, 0.15f);
            else if (temp >= 34f)
                AddProgress(GrowthTrackId.HeatEndurance, 0.15f);

            // 5. Mood & Stress Resilience
            if (mood >= 0.78f)
                AddProgress(GrowthTrackId.PositiveOutlook, 0.085f);
            else if (mood <= 0.42f)
                AddProgress(GrowthTrackId.MentalResolve, 0.12f);

            // 6. Mountain / Overhead Rock Roof -> Undergrounder
            RoofDef roof = p.Position.GetRoof(p.Map);
            if (roof != null && roof.isThickRoof)
                AddProgress(GrowthTrackId.SubterraneanLife, 0.11f);

            // 7. Simple Living -> Overcome Greedy/Jealous/Big Appetite -> Frugal -> Ascetic
            Room bedroom = p.ownership?.OwnedRoom;
            if (bedroom != null && !bedroom.PsychologicallyOutdoors && mood >= 0.60f && bedroom.GetStat(RoomStatDefOf.Impressiveness) < 48f)
                AddProgress(GrowthTrackId.HumilityAscetic, 0.055f);

            // 8. Clean Living / Sobriety (drug-free for at least 3+ days!)
            if (ticksSinceLastDrug >= 180000)
                AddProgress(GrowthTrackId.SobrietyPath, 0.06f);

            // 9. Nudist Freedom (comfortable while unclothed)
            if (p.apparel != null && p.apparel.WornApparelCount == 0 && mood >= 0.50f)
                AddProgress(GrowthTrackId.NudistFreedom, 0.22f);

            // 10. Optional Kaan's Gym Expansion Synergy!
            if (GymSynergyBridge.IsGymExpansionActive && p.IsHashIntervalTick(1500))
            {
                if (GymSynergyBridge.TryGetGymData(p, out int totalWorkouts, out string cat))
                {
                    if (totalWorkouts > 0)
                    {
                        float desiredGymProg = Mathf.Clamp((totalWorkouts / 32f) * 100f, 0f, 100f);
                        float cur = GetProgress(GrowthTrackId.GymDedication);
                        if (desiredGymProg > cur + 1f && CanAdvanceTrack(GrowthTrackId.GymDedication, out _))
                            AddProgress(GrowthTrackId.GymDedication, desiredGymProg - cur);
                    }
                    if (cat == "ShreddedAthlete" || cat == "Lean")
                        AddProgress(GrowthTrackId.RunningEndurance, 0.25f);
                    else if (cat == "Powerhouse" || cat == "EnhancedTitan")
                        AddProgress(GrowthTrackId.CombatGrit, 0.20f);
                }
            }
        }

        private static bool HasActiveImmunizableDisease(Pawn p)
        {
            var hediffs = p.health.hediffSet.hediffs;
            for (int i = 0; i < hediffs.Count; i++)
            {
                Hediff h = hediffs[i];
                if (h != null && h.def.isBad && h.TryGetComp<HediffComp_Immunizable>() != null)
                    return true;
            }
            return false;
        }

        private static int CountArtificialParts(Pawn p)
        {
            int count = 0;
            var hediffs = p.health.hediffSet.hediffs;
            for (int i = 0; i < hediffs.Count; i++)
            {
                if (hediffs[i] is Hediff_AddedPart) count++;
            }
            return count;
        }

        // ==================== EVENT HOOKS FROM HARMONY ====================

        public void Notify_TookCombatDamage(float dmgAmount)
        {
            if (dmgAmount < 2f) return;
            AddProgress(GrowthTrackId.CombatGrit, Mathf.Clamp(dmgAmount * 0.24f, 0.4f, 4.5f));
            AddProgress(GrowthTrackId.MentalResolve, Mathf.Clamp(dmgAmount * 0.10f, 0.2f, 2.0f));
        }

        public void Notify_MeleeStrike()
        {
            AddProgress(GrowthTrackId.MeleeInstinct, 0.55f);
            AddProgress(GrowthTrackId.CombatGrit, 0.25f);
        }

        public void Notify_RangedShot()
        {
            AddProgress(GrowthTrackId.Marksmanship, 0.22f);
        }

        public void Notify_TendedPatient(bool surgery)
        {
            AddProgress(GrowthTrackId.MedicalCompassion, surgery ? 3.5f : 1.35f);
            AddProgress(GrowthTrackId.ScholarlyMind, surgery ? 1.2f : 0.35f);
        }

        public void Notify_KilledHostile(bool wasMelee)
        {
            AddProgress(GrowthTrackId.CombatGrit, 2.2f);
            AddProgress(GrowthTrackId.MentalResolve, 1.4f);
            if (wasMelee) AddProgress(GrowthTrackId.MeleeInstinct, 2.6f);
            else AddProgress(GrowthTrackId.Marksmanship, 2.0f);
            AddProgress(GrowthTrackId.BloodTemper, 3.8f);
            AddProgress(GrowthTrackId.ColdDetachment, 2.4f);
        }

        public void Notify_IngestedThing(Thing ingested)
        {
            if (ingested?.def == null) return;
            if (ingested.def.IsDrug && ingested.def.ingestible?.drugCategory != DrugCategory.Medical)
            {
                ticksSinceLastDrug = 0;
                AddProgress(GrowthTrackId.ChemicalCraving, 5.5f);
            }
            if (ingested.def.defName == "MealLavish" || ingested.def.defName == "MealFine")
            {
                AddProgress(GrowthTrackId.CulinaryDevotion, 1.2f);
            }
            if (FoodUtility.IsHumanlikeCorpseOrHumanlikeMeatOrIngredient(ingested))
            {
                AddProgress(GrowthTrackId.DarkHunger, 14f);
                AddProgress(GrowthTrackId.ColdDetachment, 4f);
            }
        }

        public void Notify_PositiveSocialInteraction(Pawn other)
        {
            if (other == null || other == Pawn) return;
            AddProgress(GrowthTrackId.OpenMindedness, 1.8f);
            AddProgress(GrowthTrackId.DiplomacyTrade, 0.85f);
            if (other.relations != null && Pawn.relations != null && Pawn.relations.OpinionOf(other) >= 20)
                AddProgress(GrowthTrackId.MedicalCompassion, 0.45f);
        }

        // ==================== OVERCOMING INCAPABILITIES (DUMB LABOR, ETC.) ====================

        public List<WorkTags> GetCurrentlyDisabledTags()
        {
            var list = new List<WorkTags>();
            Pawn p = Pawn;
            if (p == null) return list;

            WorkTags disabled = p.CombinedDisabledWorkTags;
            if (disabled == WorkTags.None) return list;

            for (int i = 0; i < OvercomableTags.Length; i++)
            {
                WorkTags t = OvercomableTags[i];
                if ((disabled & t) != WorkTags.None)
                {
                    if ((t == WorkTags.Hauling || t == WorkTags.Cleaning) && (disabled & WorkTags.ManualDumb) != WorkTags.None)
                        continue;
                    list.Add(t);
                }
            }
            return list;
        }

        public void StartOvercomingTag(WorkTags tag)
        {
            if (tag == WorkTags.None || activeChallengeTagMask == (int)tag) return;
            activeChallengeTagMask = (int)tag;
            activeChallengeProgress = 0f;
            Messages.Message($"{Pawn.LabelShortCap} began working to overcome their {FormatWorkTagLabel(tag)} limitation!", Pawn, MessageTypeDefOf.NeutralEvent, historical: false);
        }

        public void CancelActiveChallenge()
        {
            activeChallengeTagMask = 0;
            activeChallengeProgress = 0f;
        }

        public void CompleteActiveChallenge()
        {
            if (activeChallengeTagMask == 0) return;
            OvercomeTagDirect((WorkTags)activeChallengeTagMask);
        }

        public void OvercomeTagDirect(WorkTags tag)
        {
            if (tag == WorkTags.None || Pawn == null) return;
            overcomeWorkTagsMask |= (int)tag;
            if (tag == WorkTags.ManualDumb)
                overcomeWorkTagsMask |= (int)(WorkTags.Hauling | WorkTags.Cleaning);

            activeChallengeTagMask = 0;
            activeChallengeProgress = 0f;
            incapabilitiesOvercomeCount++;

            Pawn.Notify_DisabledWorkTypesChanged();
            string tagLabel = FormatWorkTagLabel(tag);
            AddChronicle($"Overcame incapability: {tagLabel}");

            if (LivingTraitsDefOf.LT_OvercameLimit != null)
                Pawn.needs?.mood?.thoughts?.memories?.TryGainMemory(LivingTraitsDefOf.LT_OvercameLimit);

            if (Pawn.Map != null)
                MoteMaker.ThrowText(Pawn.DrawPos, Pawn.Map, $"OVERCOME: {tagLabel.ToUpper()}!", new Color(0.42f, 0.96f, 0.62f), 4.5f);

            if (LivingTraitsMod.Settings?.showBreakthroughLetters ?? true)
            {
                Find.LetterStack.ReceiveLetter(
                    $"Limitation Overcome: {Pawn.LabelShortCap}",
                    $"Through steady discipline and colony life, {Pawn.LabelShortCap} has permanently overcome their refusal to perform {tagLabel}!",
                    LetterDefOf.PositiveEvent,
                    Pawn);
            }
        }

        public static string FormatWorkTagLabel(WorkTags tag)
        {
            switch (tag)
            {
                case WorkTags.ManualDumb:    return "Dumb Labor (Hauling & Cleaning)";
                case WorkTags.ManualSkilled: return "Skilled Labor";
                case WorkTags.PlantWork:     return "Plant Work";
                default:                     return tag.LabelTranslated().CapitalizeFirst();
            }
        }

        // ==================== ALL 40 TRAIT EVOLUTION PATHS ====================

        public bool CanAdvanceTrack(GrowthTrackId id, out string nextMilestoneLabel)
        {
            nextMilestoneLabel = "Mastered";
            Pawn p = Pawn;
            var ts = p?.story?.traits;
            if (ts == null) return false;

            bool canShed = LivingTraitsMod.Settings?.allowShedBadTraits ?? true;
            bool allowDark = LivingTraitsMod.Settings?.allowNegativeTraitEvolution ?? false;
            bool unlimited = LivingTraitsMod.Settings?.unlimitedTraits ?? false;
            int maxTraits = LivingTraitsMod.Settings?.maxTotalTraits ?? 5;
            bool hasRoom = unlimited || ts.allTraits.Count < maxTraits;

            switch (id)
            {
                case GrowthTrackId.WorkEthic:
                    return CheckSpectrum(ts, "Industriousness", new[] { -2, -1, 0, 1, 2 },
                        new[] { "Shed Slothful", "Shed Lazy", "Earn Hard Worker", "Upgrade to Industrious" },
                        canShed, hasRoom, out nextMilestoneLabel);

                case GrowthTrackId.MentalResolve:
                    if (HasTraitByName(ts, "Neurotic") && canShed)
                    {
                        Trait nt = GetTraitByName(ts, "Neurotic");
                        if (nt != null && nt.Degree >= 2) { nextMilestoneLabel = "Calm Very Neurotic -> Neurotic"; return true; }
                    }
                    if (CheckSpectrum(ts, "Nerves", new[] { -2, -1, 0, 1, 2 },
                        new[] { "Shed Volatile", "Shed Nervous", "Earn Steadfast", "Upgrade to Iron-Willed" },
                        canShed, hasRoom, out nextMilestoneLabel)) return true;
                    if (CanGrantTrait(ts, "LT_Stoic", hasRoom)) { nextMilestoneLabel = "Earn Stoic"; return true; }
                    return false;

                case GrowthTrackId.RunningEndurance:
                    if (HasTraitByName(ts, "LT_Clumsy") && canShed) { nextMilestoneLabel = "Overcome Clumsy"; return true; }
                    if (CheckSpectrum(ts, "SpeedOffset", new[] { -1, 0, 1, 2 },
                        new[] { "Shed Slowpoke", "Earn Fast Walker", "Upgrade to Jogger" },
                        canShed, hasRoom, out nextMilestoneLabel)) return true;
                    if (CanGrantTrait(ts, "LT_LightFooted", hasRoom)) { nextMilestoneLabel = "Earn Light-Footed"; return true; }
                    return false;

                case GrowthTrackId.PositiveOutlook:
                    return CheckSpectrum(ts, "NaturalMood", new[] { -2, -1, 0, 1, 2 },
                        new[] { "Shed Depressive", "Shed Pessimist", "Earn Optimist", "Upgrade to Sanguine" },
                        canShed, hasRoom, out nextMilestoneLabel);

                case GrowthTrackId.IronImmunity:
                    if (CheckSpectrum(ts, "Immunity", new[] { -1, 0, 1 },
                        new[] { "Overcome Sickly", "Earn Super-Immune" },
                        canShed, hasRoom, out nextMilestoneLabel)) return true;
                    if (CanGrantTrait(ts, "LT_FastHealer", hasRoom)) { nextMilestoneLabel = "Earn Fast Healer"; return true; }
                    return false;

                case GrowthTrackId.SobrietyPath:
                    return CheckSpectrum(ts, "DrugDesire", new[] { 2, 1, 0, -1 },
                        new[] { "Curb Chemical Fascination", "Overcome Chemical Interest", "Earn Teetotaler" },
                        canShed, hasRoom, out nextMilestoneLabel);

                case GrowthTrackId.PsychicAttunement:
                    return CheckSpectrum(ts, "PsychicSensitivity", new[] { -2, -1, 0, 1, 2 },
                        new[] { "Awaken from Psychically Deaf", "Overcome Psychically Dull", "Earn Psychically Sensitive", "Ascend to Hypersensitive" },
                        canShed, hasRoom, out nextMilestoneLabel);

                case GrowthTrackId.CombatGrit:
                    if (HasTraitByName(ts, "Wimp")) { if (!canShed) return false; nextMilestoneLabel = "Overcome Wimp"; return true; }
                    if (CanGrantTrait(ts, "Tough", hasRoom)) { nextMilestoneLabel = "Earn Tough"; return true; }
                    if (CanGrantTrait(ts, "LT_Unbreakable", hasRoom)) { nextMilestoneLabel = "Earn Unbreakable"; return true; }
                    return false;

                case GrowthTrackId.MedicalCompassion:
                    if (HasTraitByName(ts, "Abrasive")) { if (!canShed) return false; nextMilestoneLabel = "Overcome Abrasive"; return true; }
                    if (!HasTraitByName(ts, "Psychopath") && CanGrantTrait(ts, "Kind", hasRoom)) { nextMilestoneLabel = "Earn Kind"; return true; }
                    int med = p.skills?.GetSkill(SkillDefOf.Medicine)?.Level ?? 0;
                    if (med >= 7 && CanGrantTrait(ts, "LT_FieldMedic", hasRoom)) { nextMilestoneLabel = "Earn Field Medic"; return true; }
                    if (med >= 11 && CanGrantTrait(ts, "LT_SteadyHands", hasRoom)) { nextMilestoneLabel = "Earn Steady Hands"; return true; }
                    return false;

                case GrowthTrackId.MeleeInstinct:
                    if (CanGrantTrait(ts, "Nimble", hasRoom)) { nextMilestoneLabel = "Earn Nimble"; return true; }
                    int melee = p.skills?.GetSkill(SkillDefOf.Melee)?.Level ?? 0;
                    int shootLvl = p.skills?.GetSkill(SkillDefOf.Shooting)?.Level ?? 0;
                    if (melee >= 7 && CanGrantTrait(ts, "LT_Duelist", hasRoom)) { nextMilestoneLabel = "Earn Duelist"; return true; }
                    if (GetTraitByName(ts, "ShootingAccuracy") == null && melee >= 10 && shootLvl <= 5 && CanGrantTrait(ts, "Brawler", hasRoom))
                    {
                        nextMilestoneLabel = "Earn Brawler";
                        return true;
                    }
                    return false;

                case GrowthTrackId.Marksmanship:
                    int shoot = p.skills?.GetSkill(SkillDefOf.Shooting)?.Level ?? 5;
                    if (GetTraitByName(ts, "ShootingAccuracy") == null && !HasTraitByName(ts, "Brawler") && hasRoom)
                    {
                        nextMilestoneLabel = shoot >= 9 ? "Earn Careful Shooter" : "Earn Trigger-Happy";
                        return true;
                    }
                    if (shoot >= 10 && CanGrantTrait(ts, "LT_Deadeye", hasRoom)) { nextMilestoneLabel = "Earn Deadeye"; return true; }
                    return false;

                case GrowthTrackId.CraftMastery:
                    if (CanGrantTrait(ts, "LT_MasterSmith", hasRoom)) { nextMilestoneLabel = "Earn Master Smith"; return true; }
                    if (CanGrantTrait(ts, "LT_Tinkerer", hasRoom)) { nextMilestoneLabel = "Earn Tinkerer"; return true; }
                    return false;

                case GrowthTrackId.ConstructionMastery:
                    if (HasTraitByName(ts, "LT_Clumsy") && canShed) { nextMilestoneLabel = "Overcome Clumsy"; return true; }
                    if (CanGrantTrait(ts, "LT_MasterBuilder", hasRoom)) { nextMilestoneLabel = "Earn Master Builder"; return true; }
                    return false;

                case GrowthTrackId.AgricultureMastery:
                    if (CanGrantTrait(ts, "LT_GreenThumb", hasRoom)) { nextMilestoneLabel = "Earn Green Thumb"; return true; }
                    int medHerb = p.skills?.GetSkill(SkillDefOf.Medicine)?.Level ?? 0;
                    if (medHerb >= 7 && CanGrantTrait(ts, "LT_Herbalist", hasRoom)) { nextMilestoneLabel = "Earn Herbalist"; return true; }
                    return false;

                case GrowthTrackId.MiningMastery:
                    if (CanGrantTrait(ts, "LT_DeepMiner", hasRoom)) { nextMilestoneLabel = "Earn Deep Miner"; return true; }
                    if (CanGrantTrait(ts, "LT_Demolitionist", hasRoom)) { nextMilestoneLabel = "Earn Sapper"; return true; }
                    return false;

                case GrowthTrackId.CulinaryCraft:
                    if (CanGrantTrait(ts, "LT_HeadChef", hasRoom)) { nextMilestoneLabel = "Earn Head Chef"; return true; }
                    return false;

                case GrowthTrackId.AnimalKinship:
                    if (CanGrantTrait(ts, "LT_BeastWhisperer", hasRoom)) { nextMilestoneLabel = "Earn Beast Whisperer"; return true; }
                    return false;

                case GrowthTrackId.DiplomacyTrade:
                    if (CanGrantTrait(ts, "LT_SilverTongue", hasRoom)) { nextMilestoneLabel = "Earn Silver Tongue"; return true; }
                    int soc = p.skills?.GetSkill(SkillDefOf.Social)?.Level ?? 0;
                    if (soc >= 10 && CanGrantTrait(ts, "LT_NaturalLeader", hasRoom)) { nextMilestoneLabel = "Earn Natural Leader"; return true; }
                    return false;

                case GrowthTrackId.HaulingLogistics:
                    if (CanGrantTrait(ts, "LT_PackMule", hasRoom)) { nextMilestoneLabel = "Earn Pack Mule"; return true; }
                    if (CanGrantTrait(ts, "LT_Scavenger", hasRoom)) { nextMilestoneLabel = "Earn Scavenger"; return true; }
                    return false;

                case GrowthTrackId.SanitationDiscipline:
                    if (CanGrantTrait(ts, "LT_NeatFreak", hasRoom)) { nextMilestoneLabel = "Earn Neat Freak"; return true; }
                    return false;

                case GrowthTrackId.ColdEndurance:
                    if (CanGrantTrait(ts, "LT_Frostborn", hasRoom)) { nextMilestoneLabel = "Earn Frostborn"; return true; }
                    return false;

                case GrowthTrackId.HeatEndurance:
                    if (CanGrantTrait(ts, "LT_DesertNomad", hasRoom)) { nextMilestoneLabel = "Earn Desert Nomad"; return true; }
                    return false;

                case GrowthTrackId.NightAdaptation:
                    if (CanGrantTrait(ts, "NightOwl", hasRoom)) { nextMilestoneLabel = "Earn Night Owl"; return true; }
                    return false;

                case GrowthTrackId.ScholarlyMind:
                    if (HasTraitByName(ts, "SlowLearner")) { if (!canShed) return false; nextMilestoneLabel = "Overcome Slow Learner"; return true; }
                    if (CanGrantTrait(ts, "FastLearner", hasRoom)) { nextMilestoneLabel = "Earn Fast Learner"; return true; }
                    if (CanGrantTrait(ts, "GreatMemory", hasRoom)) { nextMilestoneLabel = "Earn Great Memory"; return true; }
                    int intel = p.skills?.GetSkill(SkillDefOf.Intellectual)?.Level ?? 0;
                    if (intel >= 10 && CanGrantTrait(ts, "LT_LabRat", hasRoom)) { nextMilestoneLabel = "Earn Lab Rat"; return true; }
                    if (intel >= 13 && CanGrantTrait(ts, "LT_Polymath", hasRoom)) { nextMilestoneLabel = "Earn Polymath"; return true; }
                    if (intel >= 15 && CanGrantTrait(ts, "TooSmart", hasRoom)) { nextMilestoneLabel = "Earn Too Smart"; return true; }
                    return false;

                case GrowthTrackId.HumilityAscetic:
                    if (HasTraitByName(ts, "Greedy")) { if (!canShed) return false; nextMilestoneLabel = "Overcome Greedy"; return true; }
                    if (HasTraitByName(ts, "Jealous")) { if (!canShed) return false; nextMilestoneLabel = "Overcome Jealous"; return true; }
                    if (HasTraitByName(ts, "LT_BigAppetite")) { if (!canShed) return false; nextMilestoneLabel = "Overcome Big Appetite"; return true; }
                    if (CanGrantTrait(ts, "LT_Frugal", hasRoom)) { nextMilestoneLabel = "Earn Frugal"; return true; }
                    if (CanGrantTrait(ts, "Ascetic", hasRoom)) { nextMilestoneLabel = "Earn Ascetic"; return true; }
                    return false;

                case GrowthTrackId.SubterraneanLife:
                    if (CanGrantTrait(ts, "Undergrounder", hasRoom)) { nextMilestoneLabel = "Earn Undergrounder"; return true; }
                    return false;

                case GrowthTrackId.BionicEmbrace:
                    if (HasTraitByName(ts, "BodyPurist")) { if (!canShed) return false; nextMilestoneLabel = "Overcome Body Purist"; return true; }
                    if (CanGrantTrait(ts, "Transhumanist", hasRoom)) { nextMilestoneLabel = "Earn Body Modder"; return true; }
                    return false;

                case GrowthTrackId.SleepDiscipline:
                    if (HasTraitByName(ts, "LT_HeavySleeper") && canShed) { nextMilestoneLabel = "Overcome Heavy Sleeper"; return true; }
                    if (CanGrantTrait(ts, "QuickSleeper", hasRoom)) { nextMilestoneLabel = "Earn Quick Sleeper"; return true; }
                    if (CanGrantTrait(ts, "LT_EarlyBird", hasRoom)) { nextMilestoneLabel = "Earn Early Bird"; return true; }
                    return false;

                case GrowthTrackId.FireDiscipline:
                    if (HasTraitByName(ts, "Pyromaniac") && canShed) { nextMilestoneLabel = "Overcome Pyromaniac!"; return true; }
                    return false;

                case GrowthTrackId.OpenMindedness:
                    if (HasTraitByName(ts, "DislikesMen") && canShed) { nextMilestoneLabel = "Overcome Misandrist"; return true; }
                    if (HasTraitByName(ts, "DislikesWomen") && canShed) { nextMilestoneLabel = "Overcome Misogynist"; return true; }
                    if (HasTraitByName(ts, "Abrasive") && canShed) { nextMilestoneLabel = "Overcome Abrasive"; return true; }
                    if (CanGrantTrait(ts, "LT_Charming", hasRoom)) { nextMilestoneLabel = "Earn Charming"; return true; }
                    return false;

                case GrowthTrackId.GymDedication:
                    if (!GymSynergyBridge.IsGymExpansionActive || DefDatabase<TraitDef>.GetNamedSilentFail("GymExp_GymRat") == null) return false;
                    if (CanGrantTrait(ts, "GymExp_GymRat", hasRoom)) { nextMilestoneLabel = "Earn Gym Rat"; return true; }
                    return false;

                // === QUIRK / GRIMDARK TRACKS ===
                case GrowthTrackId.CulinaryDevotion:
                    if (allowDark && !HasTraitByName(ts, "Ascetic") && CanGrantTrait(ts, "Gourmand", hasRoom)) { nextMilestoneLabel = "Develop Gourmand"; return true; }
                    return false;

                case GrowthTrackId.ArtisticSoul:
                    if (allowDark && CanGrantTrait(ts, "TorturedArtist", hasRoom)) { nextMilestoneLabel = "Develop Tortured Artist"; return true; }
                    return false;

                case GrowthTrackId.NudistFreedom:
                    if (allowDark && CanGrantTrait(ts, "Nudist", hasRoom)) { nextMilestoneLabel = "Embrace Nudist"; return true; }
                    return false;

                case GrowthTrackId.ChemicalCraving:
                    if (!allowDark) return false;
                    return CheckSpectrum(ts, "DrugDesire", new[] { -1, 0, 1, 2 },
                        new[] { "Abandon Teetotaler", "Develop Chemical Interest", "Spiral to Chemical Fascination" },
                        true, hasRoom, out nextMilestoneLabel);

                case GrowthTrackId.PerfectionistStress:
                    if (!allowDark) return false;
                    return CheckSpectrum(ts, "Neurotic", new[] { 0, 1, 2 },
                        new[] { "Develop Neurotic", "Escalate to Very Neurotic" },
                        true, hasRoom, out nextMilestoneLabel);

                case GrowthTrackId.PainTolerance:
                    if (allowDark && !HasTraitByName(ts, "Wimp") && CanGrantTrait(ts, "Masochist", hasRoom)) { nextMilestoneLabel = "Awaken Masochist"; return true; }
                    return false;

                case GrowthTrackId.BloodTemper:
                    if (allowDark && !HasTraitByName(ts, "Kind") && CanGrantTrait(ts, "Bloodlust", hasRoom)) { nextMilestoneLabel = "Awaken Bloodlust"; return true; }
                    return false;

                case GrowthTrackId.ColdDetachment:
                    if (!allowDark || HasTraitByName(ts, "Kind")) return false;
                    if (CanGrantTrait(ts, "LT_ColdBlooded", hasRoom)) { nextMilestoneLabel = "Harden into Cold-Blooded"; return true; }
                    if (CanGrantTrait(ts, "Psychopath", hasRoom)) { nextMilestoneLabel = "Awaken Psychopath"; return true; }
                    return false;

                case GrowthTrackId.DarkHunger:
                    if (allowDark && CanGrantTrait(ts, "Cannibal", hasRoom)) { nextMilestoneLabel = "Awaken Cannibal"; return true; }
                    return false;
            }
            return false;
        }

        public void TryTriggerBreakthrough(GrowthTrackId id)
        {
            Pawn p = Pawn;
            var ts = p?.story?.traits;
            if (ts == null) return;

            bool canShed = LivingTraitsMod.Settings?.allowShedBadTraits ?? true;
            bool allowDark = LivingTraitsMod.Settings?.allowNegativeTraitEvolution ?? false;
            bool unlimited = LivingTraitsMod.Settings?.unlimitedTraits ?? false;
            int maxTraits = LivingTraitsMod.Settings?.maxTotalTraits ?? 5;
            bool hasRoom = unlimited || ts.allTraits.Count < maxTraits;

            string summary = null;

            switch (id)
            {
                case GrowthTrackId.WorkEthic:
                    summary = StepSpectrumUp(ts, "Industriousness", new[] { -2, -1, 0, 1, 2 }, canShed, hasRoom);
                    break;
                case GrowthTrackId.MentalResolve:
                {
                    Trait nt = GetTraitByName(ts, "Neurotic");
                    if (nt != null && nt.Degree >= 2 && canShed)
                    {
                        ts.RemoveTrait(nt);
                        TraitDef nd = DefDatabase<TraitDef>.GetNamedSilentFail("Neurotic");
                        if (nd != null) ts.GainTrait(new Trait(nd, 1));
                        summary = "calmed down from Very Neurotic to Neurotic";
                    }
                    else
                    {
                        summary = StepSpectrumUp(ts, "Nerves", new[] { -2, -1, 0, 1, 2 }, canShed, hasRoom);
                        if (summary == null && GrantTraitIfRoom(ts, "LT_Stoic", 0, hasRoom))
                            summary = "earned the Stoic trait";
                    }
                    break;
                }
                case GrowthTrackId.RunningEndurance:
                    if (RemoveTraitIfPresent(ts, "LT_Clumsy", canShed)) summary = "overcame Clumsy through agile footwork";
                    else
                    {
                        summary = StepSpectrumUp(ts, "SpeedOffset", new[] { -1, 0, 1, 2 }, canShed, hasRoom);
                        if (summary == null && GrantTraitIfRoom(ts, "LT_LightFooted", 0, hasRoom))
                            summary = "earned the Light-Footed trait";
                    }
                    break;
                case GrowthTrackId.PositiveOutlook:
                    summary = StepSpectrumUp(ts, "NaturalMood", new[] { -2, -1, 0, 1, 2 }, canShed, hasRoom);
                    break;
                case GrowthTrackId.IronImmunity:
                    summary = StepSpectrumUp(ts, "Immunity", new[] { -1, 0, 1 }, canShed, hasRoom);
                    if (summary == null && GrantTraitIfRoom(ts, "LT_FastHealer", 0, hasRoom))
                        summary = "earned the Fast Healer trait";
                    break;
                case GrowthTrackId.SobrietyPath:
                    summary = StepSpectrumUp(ts, "DrugDesire", new[] { 2, 1, 0, -1 }, canShed, hasRoom);
                    break;
                case GrowthTrackId.PsychicAttunement:
                    summary = StepSpectrumUp(ts, "PsychicSensitivity", new[] { -2, -1, 0, 1, 2 }, canShed, hasRoom);
                    break;
                case GrowthTrackId.CombatGrit:
                    if (RemoveTraitIfPresent(ts, "Wimp", canShed)) summary = "overcame Wimp through battle grit";
                    else if (GrantTraitIfRoom(ts, "Tough", 0, hasRoom)) summary = "earned the Tough trait";
                    else if (GrantTraitIfRoom(ts, "LT_Unbreakable", 0, hasRoom)) summary = "earned the Unbreakable trait";
                    break;
                case GrowthTrackId.MedicalCompassion:
                    if (RemoveTraitIfPresent(ts, "Abrasive", canShed)) summary = "overcame Abrasive through caring for others";
                    else if (!HasTraitByName(ts, "Psychopath") && GrantTraitIfRoom(ts, "Kind", 0, hasRoom)) summary = "earned the Kind trait";
                    else if (GrantTraitIfRoom(ts, "LT_FieldMedic", 0, hasRoom)) summary = "earned the Field Medic trait";
                    else if (GrantTraitIfRoom(ts, "LT_SteadyHands", 0, hasRoom)) summary = "earned the Steady Hands trait";
                    break;
                case GrowthTrackId.MeleeInstinct:
                    if (GrantTraitIfRoom(ts, "Nimble", 0, hasRoom)) summary = "earned the Nimble trait";
                    else if (GrantTraitIfRoom(ts, "LT_Duelist", 0, hasRoom)) summary = "earned the Duelist trait";
                    else if (GetTraitByName(ts, "ShootingAccuracy") == null && GrantTraitIfRoom(ts, "Brawler", 0, hasRoom)) summary = "earned the Brawler trait";
                    break;
                case GrowthTrackId.Marksmanship:
                    if (GetTraitByName(ts, "ShootingAccuracy") == null && !HasTraitByName(ts, "Brawler"))
                    {
                        int shoot = p.skills?.GetSkill(SkillDefOf.Shooting)?.Level ?? 5;
                        int deg = shoot >= 9 ? 1 : -1;
                        if (GrantTraitIfRoom(ts, "ShootingAccuracy", deg, hasRoom))
                            summary = deg > 0 ? "earned the Careful Shooter trait" : "earned the Trigger-Happy trait";
                    }
                    else if (GrantTraitIfRoom(ts, "LT_Deadeye", 0, hasRoom))
                    {
                        summary = "earned the Deadeye trait";
                    }
                    break;
                case GrowthTrackId.CraftMastery:
                    if (GrantTraitIfRoom(ts, "LT_MasterSmith", 0, hasRoom)) summary = "earned the Master Smith trait";
                    else if (GrantTraitIfRoom(ts, "LT_Tinkerer", 0, hasRoom)) summary = "earned the Tinkerer trait";
                    break;
                case GrowthTrackId.ConstructionMastery:
                    if (RemoveTraitIfPresent(ts, "LT_Clumsy", canShed)) summary = "overcame Clumsy through careful craftsmanship";
                    else if (GrantTraitIfRoom(ts, "LT_MasterBuilder", 0, hasRoom)) summary = "earned the Master Builder trait";
                    break;
                case GrowthTrackId.AgricultureMastery:
                    if (GrantTraitIfRoom(ts, "LT_GreenThumb", 0, hasRoom)) summary = "earned the Green Thumb trait";
                    else if (GrantTraitIfRoom(ts, "LT_Herbalist", 0, hasRoom)) summary = "earned the Herbalist trait";
                    break;
                case GrowthTrackId.MiningMastery:
                    if (GrantTraitIfRoom(ts, "LT_DeepMiner", 0, hasRoom)) summary = "earned the Deep Miner trait";
                    else if (GrantTraitIfRoom(ts, "LT_Demolitionist", 0, hasRoom)) summary = "earned the Sapper trait";
                    break;
                case GrowthTrackId.CulinaryCraft:
                    if (GrantTraitIfRoom(ts, "LT_HeadChef", 0, hasRoom)) summary = "earned the Head Chef trait";
                    break;
                case GrowthTrackId.AnimalKinship:
                    if (GrantTraitIfRoom(ts, "LT_BeastWhisperer", 0, hasRoom)) summary = "earned the Beast Whisperer trait";
                    break;
                case GrowthTrackId.DiplomacyTrade:
                    if (GrantTraitIfRoom(ts, "LT_SilverTongue", 0, hasRoom)) summary = "earned the Silver Tongue trait";
                    else if (GrantTraitIfRoom(ts, "LT_NaturalLeader", 0, hasRoom)) summary = "earned the Natural Leader trait";
                    break;
                case GrowthTrackId.HaulingLogistics:
                    if (GrantTraitIfRoom(ts, "LT_PackMule", 0, hasRoom)) summary = "earned the Pack Mule trait";
                    else if (GrantTraitIfRoom(ts, "LT_Scavenger", 0, hasRoom)) summary = "earned the Scavenger trait";
                    break;
                case GrowthTrackId.SanitationDiscipline:
                    if (GrantTraitIfRoom(ts, "LT_NeatFreak", 0, hasRoom)) summary = "earned the Neat Freak trait";
                    break;
                case GrowthTrackId.ColdEndurance:
                    if (GrantTraitIfRoom(ts, "LT_Frostborn", 0, hasRoom)) summary = "adapted into Frostborn";
                    break;
                case GrowthTrackId.HeatEndurance:
                    if (GrantTraitIfRoom(ts, "LT_DesertNomad", 0, hasRoom)) summary = "adapted into a Desert Nomad";
                    break;
                case GrowthTrackId.NightAdaptation:
                    if (GrantTraitIfRoom(ts, "NightOwl", 0, hasRoom)) summary = "adapted into a Night Owl";
                    break;
                case GrowthTrackId.ScholarlyMind:
                    if (RemoveTraitIfPresent(ts, "SlowLearner", canShed)) summary = "overcame Slow Learner through dedicated study";
                    else if (GrantTraitIfRoom(ts, "FastLearner", 0, hasRoom)) summary = "earned the Fast Learner trait";
                    else if (GrantTraitIfRoom(ts, "GreatMemory", 0, hasRoom)) summary = "earned the Great Memory trait";
                    else if (GrantTraitIfRoom(ts, "LT_LabRat", 0, hasRoom)) summary = "earned the Lab Rat trait";
                    else if (GrantTraitIfRoom(ts, "LT_Polymath", 0, hasRoom)) summary = "earned the Polymath trait";
                    else if (GrantTraitIfRoom(ts, "TooSmart", 0, hasRoom)) summary = "earned the Too Smart trait";
                    break;
                case GrowthTrackId.HumilityAscetic:
                    if (RemoveTraitIfPresent(ts, "Greedy", canShed)) summary = "overcame Greedy through simple living";
                    else if (RemoveTraitIfPresent(ts, "Jealous", canShed)) summary = "overcame Jealous through simple living";
                    else if (RemoveTraitIfPresent(ts, "LT_BigAppetite", canShed)) summary = "overcame Big Appetite through disciplined rations";
                    else if (GrantTraitIfRoom(ts, "LT_Frugal", 0, hasRoom)) summary = "earned the Frugal trait";
                    else if (GrantTraitIfRoom(ts, "Ascetic", 0, hasRoom)) summary = "earned the Ascetic trait";
                    break;
                case GrowthTrackId.SubterraneanLife:
                    if (GrantTraitIfRoom(ts, "Undergrounder", 0, hasRoom)) summary = "adapted into an Undergrounder";
                    break;
                case GrowthTrackId.BionicEmbrace:
                    if (RemoveTraitIfPresent(ts, "BodyPurist", canShed)) summary = "overcame Body Purist after embracing implants";
                    else if (GrantTraitIfRoom(ts, "Transhumanist", 0, hasRoom)) summary = "became a Body Modder";
                    break;
                case GrowthTrackId.SleepDiscipline:
                    if (RemoveTraitIfPresent(ts, "LT_HeavySleeper", canShed)) summary = "overcame Heavy Sleeper through disciplined rest";
                    else if (GrantTraitIfRoom(ts, "QuickSleeper", 0, hasRoom)) summary = "earned the Quick Sleeper trait";
                    else if (GrantTraitIfRoom(ts, "LT_EarlyBird", 0, hasRoom)) summary = "earned the Early Bird trait";
                    break;
                case GrowthTrackId.FireDiscipline:
                    if (RemoveTraitIfPresent(ts, "Pyromaniac", canShed)) summary = "overcame Pyromaniac by fighting fires";
                    break;
                case GrowthTrackId.OpenMindedness:
                    if (RemoveTraitIfPresent(ts, "DislikesMen", canShed)) summary = "overcame Misandrist through colony friendships";
                    else if (RemoveTraitIfPresent(ts, "DislikesWomen", canShed)) summary = "overcame Misogynist through colony friendships";
                    else if (RemoveTraitIfPresent(ts, "Abrasive", canShed)) summary = "overcame Abrasive through positive social bonds";
                    else if (GrantTraitIfRoom(ts, "LT_Charming", 0, hasRoom)) summary = "earned the Charming trait";
                    break;
                case GrowthTrackId.GymDedication:
                    if (GrantTraitIfRoom(ts, "GymExp_GymRat", 0, hasRoom)) summary = "earned the Gym Rat trait from relentless training";
                    break;

                // Quirks & Grimdark
                case GrowthTrackId.CulinaryDevotion:
                    if (allowDark && !HasTraitByName(ts, "Ascetic") && GrantTraitIfRoom(ts, "Gourmand", 0, hasRoom)) summary = "developed the Gourmand trait";
                    break;
                case GrowthTrackId.ArtisticSoul:
                    if (allowDark && GrantTraitIfRoom(ts, "TorturedArtist", 0, hasRoom)) summary = "developed the Tortured Artist trait";
                    break;
                case GrowthTrackId.NudistFreedom:
                    if (allowDark && GrantTraitIfRoom(ts, "Nudist", 0, hasRoom)) summary = "embraced the Nudist lifestyle";
                    break;
                case GrowthTrackId.ChemicalCraving:
                    if (allowDark) summary = StepSpectrumUp(ts, "DrugDesire", new[] { -1, 0, 1, 2 }, true, hasRoom);
                    break;
                case GrowthTrackId.PerfectionistStress:
                    if (allowDark) summary = StepSpectrumUp(ts, "Neurotic", new[] { 0, 1, 2 }, true, hasRoom);
                    break;
                case GrowthTrackId.PainTolerance:
                    if (allowDark && !HasTraitByName(ts, "Wimp") && GrantTraitIfRoom(ts, "Masochist", 0, hasRoom)) summary = "awakened Masochist from enduring pain";
                    break;
                case GrowthTrackId.BloodTemper:
                    if (allowDark && !HasTraitByName(ts, "Kind") && GrantTraitIfRoom(ts, "Bloodlust", 0, hasRoom)) summary = "awakened Bloodlust from relentless combat";
                    break;
                case GrowthTrackId.ColdDetachment:
                    if (allowDark && !HasTraitByName(ts, "Kind"))
                    {
                        if (GrantTraitIfRoom(ts, "LT_ColdBlooded", 0, hasRoom)) summary = "hardened into a Cold-Blooded killer";
                        else if (GrantTraitIfRoom(ts, "Psychopath", 0, hasRoom)) summary = "hardened into a Psychopath";
                    }
                    break;
                case GrowthTrackId.DarkHunger:
                    if (allowDark && GrantTraitIfRoom(ts, "Cannibal", 0, hasRoom)) summary = "developed the Cannibal trait";
                    break;
            }

            if (string.IsNullOrEmpty(summary)) return;

            traitsEvolvedCount++;
            AddChronicle($"{summary.CapitalizeFirst()}");
            p.Notify_DisabledWorkTypesChanged();

            if (LivingTraitsDefOf.LT_TraitBreakthrough != null)
                p.needs?.mood?.thoughts?.memories?.TryGainMemory(LivingTraitsDefOf.LT_TraitBreakthrough);

            if (p.Map != null)
                MoteMaker.ThrowText(p.DrawPos, p.Map, "TRAIT EVOLVED!", GrowthTrackCatalog.GetInfo(id).Accent, 4.2f);

            if (LivingTraitsMod.Settings?.showBreakthroughLetters ?? true)
            {
                Find.LetterStack.ReceiveLetter(
                    $"Trait Growth: {p.LabelShortCap}",
                    $"Through lived experience on the Rim, {p.LabelShortCap} has {summary}!",
                    LetterDefOf.PositiveEvent,
                    p);
            }
        }

        private void AddChronicle(string entry)
        {
            if (chronicleEntries == null) chronicleEntries = new List<string>();
            int day = GenDate.DaysPassed + 1;
            chronicleEntries.Insert(0, $"Day {day}: {entry}");
            if (chronicleEntries.Count > 35) chronicleEntries.RemoveAt(chronicleEntries.Count - 1);
        }

        private static bool CheckSpectrum(TraitSet ts, string defName, int[] steps, string[] labels, bool canShed, bool hasRoom, out string nextLabel)
        {
            nextLabel = "Mastered";
            Trait cur = GetTraitByName(ts, defName);
            int curDeg = cur?.Degree ?? 0;

            int idx = Array.IndexOf(steps, curDeg);
            if (idx < 0 || idx >= steps.Length - 1) return false;

            int nextDeg = steps[idx + 1];
            if (curDeg != 0 && nextDeg == 0 && !canShed) return false;
            if (curDeg == 0 && nextDeg != 0 && !hasRoom) return false;
            if (curDeg == 0 && nextDeg != 0 && ConflictsWithExisting(ts, defName)) return false;

            nextLabel = idx < labels.Length ? labels[idx] : "Advance Trait";
            return true;
        }

        private static string StepSpectrumUp(TraitSet ts, string defName, int[] steps, bool canShed, bool hasRoom)
        {
            TraitDef td = DefDatabase<TraitDef>.GetNamedSilentFail(defName);
            if (td == null) return null;

            Trait cur = GetTraitByName(ts, defName);
            int curDeg = cur?.Degree ?? 0;
            int idx = Array.IndexOf(steps, curDeg);
            if (idx < 0 || idx >= steps.Length - 1) return null;

            int nextDeg = steps[idx + 1];
            if (curDeg != 0 && nextDeg == 0 && !canShed) return null;
            if (curDeg == 0 && nextDeg != 0 && (!hasRoom || ConflictsWithExisting(ts, defName))) return null;

            string oldLabel = cur?.LabelCap;
            if (cur != null) ts.RemoveTrait(cur);

            if (nextDeg == 0)
                return $"overcame {oldLabel}";

            Trait newT = new Trait(td, nextDeg);
            ts.GainTrait(newT);
            return oldLabel != null
                ? $"evolved from {oldLabel} into {newT.LabelCap}"
                : $"earned the {newT.LabelCap} trait";
        }

        private static bool RemoveTraitIfPresent(TraitSet ts, string defName, bool canShed)
        {
            if (!canShed) return false;
            Trait t = GetTraitByName(ts, defName);
            if (t == null) return false;
            ts.RemoveTrait(t);
            return true;
        }

        private static bool ConflictsWithExisting(TraitSet ts, string defName)
        {
            TraitDef td = DefDatabase<TraitDef>.GetNamedSilentFail(defName);
            if (td == null || ts?.allTraits == null) return false;
            for (int i = 0; i < ts.allTraits.Count; i++)
            {
                Trait existing = ts.allTraits[i];
                if (existing?.def == null) continue;
                if (existing.def == td || td.ConflictsWith(existing)) return true;
            }
            return false;
        }

        private static bool CanGrantTrait(TraitSet ts, string defName, bool hasRoom)
        {
            if (!hasRoom || HasTraitByName(ts, defName)) return false;
            TraitDef td = DefDatabase<TraitDef>.GetNamedSilentFail(defName);
            if (td == null) return false;
            return !ConflictsWithExisting(ts, defName);
        }

        private static bool GrantTraitIfRoom(TraitSet ts, string defName, int degree, bool hasRoom)
        {
            if (!CanGrantTrait(ts, defName, hasRoom)) return false;
            TraitDef td = DefDatabase<TraitDef>.GetNamedSilentFail(defName);
            if (td == null) return false;
            ts.GainTrait(new Trait(td, degree));
            return true;
        }

        public static Trait GetTraitByName(TraitSet ts, string defName)
        {
            if (ts?.allTraits == null) return null;
            for (int i = 0; i < ts.allTraits.Count; i++)
                if (ts.allTraits[i]?.def?.defName == defName) return ts.allTraits[i];
            return null;
        }

        public static bool HasTraitByName(TraitSet ts, string defName) => GetTraitByName(ts, defName) != null;
    }
}
