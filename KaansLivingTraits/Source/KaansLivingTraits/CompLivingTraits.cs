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

                if (p.health.hediffSet.HasHediff(HediffDefOf.FoodPoisoning))
                    AddProgress(GrowthTrackId.StomachAdaptation, 0.38f);

                if (p.health.hediffSet.HasHediff(HediffDefOf.ToxicBuildup))
                    AddProgress(GrowthTrackId.ToxinAdaptation, 0.42f);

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

                if (jdef == JobDefOf.Research || dn == "Reading")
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

            // 4. Climate & Environmental Adaptation (Cold -> Frostborn | Heat -> Desert Nomad | Dark -> Dark Vision | Tox -> Tox Resistance)
            float temp = p.AmbientTemperature;
            if (temp <= -5f)
                AddProgress(GrowthTrackId.ColdEndurance, 0.15f);
            else if (temp >= 34f)
                AddProgress(GrowthTrackId.HeatEndurance, 0.15f);

            if (p.Map?.glowGrid != null && p.Map.glowGrid.GroundGlowAt(p.Position) <= 0.30f)
                AddProgress(GrowthTrackId.DarkAdaptation, isWorking ? 0.14f : 0.08f);

            bool inToxicEnv = p.Position.IsPolluted(p.Map) ||
                (!p.Position.Roofed(p.Map) && p.Map.gameConditionManager != null && p.Map.gameConditionManager.ConditionIsActive(GameConditionDefOf.ToxicFallout));
            if (inToxicEnv)
                AddProgress(GrowthTrackId.ToxinAdaptation, 0.20f);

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
            if (ingested.def.defName == "MealNutrientPaste" ||
                (ingested.def.ingestible != null && ingested.def.ingestible.preferability > FoodPreferability.Undefined && ingested.def.ingestible.preferability <= FoodPreferability.RawBad))
            {
                AddProgress(GrowthTrackId.StomachAdaptation, 2.2f);
            }
        }

        public void Notify_FoodPoisoned()
        {
            AddProgress(GrowthTrackId.StomachAdaptation, 24f);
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
            Messages.Message("LT_Msg_StartOvercoming".Translate(Pawn.LabelShortCap, FormatWorkTagLabel(tag)), Pawn, MessageTypeDefOf.NeutralEvent, historical: false);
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
            AddChronicle("LT_Chronicle_OvercameIncap".Translate(tagLabel));

            if (LivingTraitsDefOf.LT_OvercameLimit != null)
                Pawn.needs?.mood?.thoughts?.memories?.TryGainMemory(LivingTraitsDefOf.LT_OvercameLimit);

            if (Pawn.Map != null)
                MoteMaker.ThrowText(Pawn.DrawPos, Pawn.Map, "LT_Mote_Overcome".Translate(tagLabel.ToUpper()), new Color(0.42f, 0.96f, 0.62f), 4.5f);

            if (LivingTraitsMod.Settings?.showBreakthroughLetters ?? true)
            {
                Find.LetterStack.ReceiveLetter(
                    "LT_Letter_LimitOvercomeTitle".Translate(Pawn.LabelShortCap),
                    "LT_Letter_LimitOvercomeBody".Translate(Pawn.LabelShortCap, tagLabel),
                    LetterDefOf.PositiveEvent,
                    Pawn);
            }
        }

        public static string FormatWorkTagLabel(WorkTags tag)
        {
            switch (tag)
            {
                case WorkTags.ManualDumb:    return "LT_WorkTag_ManualDumb".Translate();
                case WorkTags.ManualSkilled: return "LT_WorkTag_ManualSkilled".Translate();
                case WorkTags.PlantWork:     return "LT_WorkTag_PlantWork".Translate();
                default:                     return tag.LabelTranslated().CapitalizeFirst();
            }
        }

        private static string GetTraitLabel(Pawn p, string defName, int degree = 0)
        {
            TraitDef td = DefDatabase<TraitDef>.GetNamedSilentFail(defName);
            if (td != null)
            {
                TraitDegreeData data = td.DataAtDegree(degree);
                if (data != null)
                {
                    if (p != null) return data.GetLabelCapFor(p);
                    if (!string.IsNullOrEmpty(data.label)) return data.label.CapitalizeFirst();
                }
                if (td.degreeDatas != null && td.degreeDatas.Count > 0)
                {
                    var first = td.degreeDatas[0];
                    if (p != null) return first.GetLabelCapFor(p);
                    if (!string.IsNullOrEmpty(first.label)) return first.label.CapitalizeFirst();
                }
            }
            return defName;
        }

        // ==================== ALL 40 TRAIT EVOLUTION PATHS ====================

        public bool CanAdvanceTrack(GrowthTrackId id, out string nextMilestoneLabel)
        {
            nextMilestoneLabel = "LT_Mile_Mastered".Translate();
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
                        new string[]
                        {
                            "LT_Mile_Shed".Translate(GetTraitLabel(p, "Industriousness", -2)),
                            "LT_Mile_Shed".Translate(GetTraitLabel(p, "Industriousness", -1)),
                            "LT_Mile_Earn".Translate(GetTraitLabel(p, "Industriousness", 1)),
                            "LT_Mile_Upgrade".Translate(GetTraitLabel(p, "Industriousness", 2))
                        },
                        canShed, hasRoom, out nextMilestoneLabel);

                case GrowthTrackId.MentalResolve:
                    if (HasTraitByName(ts, "Neurotic") && canShed)
                    {
                        Trait nt = GetTraitByName(ts, "Neurotic");
                        if (nt != null && nt.Degree >= 2)
                        {
                            nextMilestoneLabel = "LT_Mile_Calm".Translate(GetTraitLabel(p, "Neurotic", 2), GetTraitLabel(p, "Neurotic", 1));
                            return true;
                        }
                    }
                    if (CheckSpectrum(ts, "Nerves", new[] { -2, -1, 0, 1, 2 },
                        new string[]
                        {
                            "LT_Mile_Shed".Translate(GetTraitLabel(p, "Nerves", -2)),
                            "LT_Mile_Shed".Translate(GetTraitLabel(p, "Nerves", -1)),
                            "LT_Mile_Earn".Translate(GetTraitLabel(p, "Nerves", 1)),
                            "LT_Mile_Upgrade".Translate(GetTraitLabel(p, "Nerves", 2))
                        },
                        canShed, hasRoom, out nextMilestoneLabel)) return true;
                    if (CanGrantTrait(ts, "LT_Stoic", hasRoom)) { nextMilestoneLabel = "LT_Mile_Earn".Translate(GetTraitLabel(p, "LT_Stoic")); return true; }
                    return false;

                case GrowthTrackId.RunningEndurance:
                    if (HasTraitByName(ts, "LT_Clumsy") && canShed) { nextMilestoneLabel = "LT_Mile_Overcome".Translate(GetTraitLabel(p, "LT_Clumsy")); return true; }
                    if (CheckSpectrum(ts, "SpeedOffset", new[] { -1, 0, 1, 2 },
                        new string[]
                        {
                            "LT_Mile_Shed".Translate(GetTraitLabel(p, "SpeedOffset", -1)),
                            "LT_Mile_Earn".Translate(GetTraitLabel(p, "SpeedOffset", 1)),
                            "LT_Mile_Upgrade".Translate(GetTraitLabel(p, "SpeedOffset", 2))
                        },
                        canShed, hasRoom, out nextMilestoneLabel)) return true;
                    if (CanGrantTrait(ts, "LT_LightFooted", hasRoom)) { nextMilestoneLabel = "LT_Mile_Earn".Translate(GetTraitLabel(p, "LT_LightFooted")); return true; }
                    return false;

                case GrowthTrackId.PositiveOutlook:
                    return CheckSpectrum(ts, "NaturalMood", new[] { -2, -1, 0, 1, 2 },
                        new string[]
                        {
                            "LT_Mile_Shed".Translate(GetTraitLabel(p, "NaturalMood", -2)),
                            "LT_Mile_Shed".Translate(GetTraitLabel(p, "NaturalMood", -1)),
                            "LT_Mile_Earn".Translate(GetTraitLabel(p, "NaturalMood", 1)),
                            "LT_Mile_Upgrade".Translate(GetTraitLabel(p, "NaturalMood", 2))
                        },
                        canShed, hasRoom, out nextMilestoneLabel);

                case GrowthTrackId.IronImmunity:
                    if (CheckSpectrum(ts, "Immunity", new[] { -1, 0, 1 },
                        new string[]
                        {
                            "LT_Mile_Overcome".Translate(GetTraitLabel(p, "Immunity", -1)),
                            "LT_Mile_Earn".Translate(GetTraitLabel(p, "Immunity", 1))
                        },
                        canShed, hasRoom, out nextMilestoneLabel)) return true;
                    if (CanGrantTrait(ts, "LT_FastHealer", hasRoom)) { nextMilestoneLabel = "LT_Mile_Earn".Translate(GetTraitLabel(p, "LT_FastHealer")); return true; }
                    return false;

                case GrowthTrackId.SobrietyPath:
                    return CheckSpectrum(ts, "DrugDesire", new[] { 2, 1, 0, -1 },
                        new string[]
                        {
                            "LT_Mile_Curb".Translate(GetTraitLabel(p, "DrugDesire", 2)),
                            "LT_Mile_Overcome".Translate(GetTraitLabel(p, "DrugDesire", 1)),
                            "LT_Mile_Earn".Translate(GetTraitLabel(p, "DrugDesire", -1))
                        },
                        canShed, hasRoom, out nextMilestoneLabel);

                case GrowthTrackId.PsychicAttunement:
                    return CheckSpectrum(ts, "PsychicSensitivity", new[] { -2, -1, 0, 1, 2 },
                        new string[]
                        {
                            "LT_Mile_AwakenFrom".Translate(GetTraitLabel(p, "PsychicSensitivity", -2)),
                            "LT_Mile_Overcome".Translate(GetTraitLabel(p, "PsychicSensitivity", -1)),
                            "LT_Mile_Earn".Translate(GetTraitLabel(p, "PsychicSensitivity", 1)),
                            "LT_Mile_Ascend".Translate(GetTraitLabel(p, "PsychicSensitivity", 2))
                        },
                        canShed, hasRoom, out nextMilestoneLabel);

                case GrowthTrackId.CombatGrit:
                    if (HasTraitByName(ts, "Wimp")) { if (!canShed) return false; nextMilestoneLabel = "LT_Mile_Overcome".Translate(GetTraitLabel(p, "Wimp")); return true; }
                    if (CanGrantTrait(ts, "Tough", hasRoom)) { nextMilestoneLabel = "LT_Mile_Earn".Translate(GetTraitLabel(p, "Tough")); return true; }
                    if (CanGrantTrait(ts, "LT_Unbreakable", hasRoom)) { nextMilestoneLabel = "LT_Mile_Earn".Translate(GetTraitLabel(p, "LT_Unbreakable")); return true; }
                    return false;

                case GrowthTrackId.MedicalCompassion:
                    if (HasTraitByName(ts, "Abrasive")) { if (!canShed) return false; nextMilestoneLabel = "LT_Mile_Overcome".Translate(GetTraitLabel(p, "Abrasive")); return true; }
                    if (!HasTraitByName(ts, "Psychopath") && CanGrantTrait(ts, "Kind", hasRoom)) { nextMilestoneLabel = "LT_Mile_Earn".Translate(GetTraitLabel(p, "Kind")); return true; }
                    int med = p.skills?.GetSkill(SkillDefOf.Medicine)?.Level ?? 0;
                    if (med >= 7 && CanGrantTrait(ts, "LT_FieldMedic", hasRoom)) { nextMilestoneLabel = "LT_Mile_Earn".Translate(GetTraitLabel(p, "LT_FieldMedic")); return true; }
                    if (med >= 11 && CanGrantTrait(ts, "LT_SteadyHands", hasRoom)) { nextMilestoneLabel = "LT_Mile_Earn".Translate(GetTraitLabel(p, "LT_SteadyHands")); return true; }
                    if (med >= 14 && CanGrantTrait(ts, "LT_SilverHealer", hasRoom)) { nextMilestoneLabel = "LT_Mile_Earn".Translate(GetTraitLabel(p, "LT_SilverHealer")); return true; }
                    return false;

                case GrowthTrackId.MeleeInstinct:
                    if (CanGrantTrait(ts, "Nimble", hasRoom)) { nextMilestoneLabel = "LT_Mile_Earn".Translate(GetTraitLabel(p, "Nimble")); return true; }
                    int melee = p.skills?.GetSkill(SkillDefOf.Melee)?.Level ?? 0;
                    int shootLvl = p.skills?.GetSkill(SkillDefOf.Shooting)?.Level ?? 0;
                    if (melee >= 7 && CanGrantTrait(ts, "LT_Duelist", hasRoom)) { nextMilestoneLabel = "LT_Mile_Earn".Translate(GetTraitLabel(p, "LT_Duelist")); return true; }
                    if (GetTraitByName(ts, "ShootingAccuracy") == null && melee >= 10 && shootLvl <= 5 && CanGrantTrait(ts, "Brawler", hasRoom))
                    {
                        nextMilestoneLabel = "LT_Mile_Earn".Translate(GetTraitLabel(p, "Brawler"));
                        return true;
                    }
                    return false;

                case GrowthTrackId.Marksmanship:
                    int shoot = p.skills?.GetSkill(SkillDefOf.Shooting)?.Level ?? 5;
                    if (GetTraitByName(ts, "ShootingAccuracy") == null && !HasTraitByName(ts, "Brawler") && hasRoom)
                    {
                        nextMilestoneLabel = "LT_Mile_Earn".Translate(GetTraitLabel(p, "ShootingAccuracy", shoot >= 9 ? 1 : -1));
                        return true;
                    }
                    if (shoot >= 10 && CanGrantTrait(ts, "LT_Deadeye", hasRoom)) { nextMilestoneLabel = "LT_Mile_Earn".Translate(GetTraitLabel(p, "LT_Deadeye")); return true; }
                    return false;

                case GrowthTrackId.CraftMastery:
                    if (CanGrantTrait(ts, "LT_MasterSmith", hasRoom)) { nextMilestoneLabel = "LT_Mile_Earn".Translate(GetTraitLabel(p, "LT_MasterSmith")); return true; }
                    if (CanGrantTrait(ts, "LT_Tinkerer", hasRoom)) { nextMilestoneLabel = "LT_Mile_Earn".Translate(GetTraitLabel(p, "LT_Tinkerer")); return true; }
                    int craftLvl = p.skills?.GetSkill(SkillDefOf.Crafting)?.Level ?? 0;
                    if (craftLvl >= 11 && CanGrantTrait(ts, "LT_Mechanist", hasRoom)) { nextMilestoneLabel = "LT_Mile_Earn".Translate(GetTraitLabel(p, "LT_Mechanist")); return true; }
                    return false;

                case GrowthTrackId.ConstructionMastery:
                    if (HasTraitByName(ts, "LT_Clumsy") && canShed) { nextMilestoneLabel = "LT_Mile_Overcome".Translate(GetTraitLabel(p, "LT_Clumsy")); return true; }
                    if (CanGrantTrait(ts, "LT_MasterBuilder", hasRoom)) { nextMilestoneLabel = "LT_Mile_Earn".Translate(GetTraitLabel(p, "LT_MasterBuilder")); return true; }
                    return false;

                case GrowthTrackId.AgricultureMastery:
                    if (CanGrantTrait(ts, "LT_GreenThumb", hasRoom)) { nextMilestoneLabel = "LT_Mile_Earn".Translate(GetTraitLabel(p, "LT_GreenThumb")); return true; }
                    int medHerb = p.skills?.GetSkill(SkillDefOf.Medicine)?.Level ?? 0;
                    if (medHerb >= 7 && CanGrantTrait(ts, "LT_Herbalist", hasRoom)) { nextMilestoneLabel = "LT_Mile_Earn".Translate(GetTraitLabel(p, "LT_Herbalist")); return true; }
                    int plantLvl = p.skills?.GetSkill(SkillDefOf.Plants)?.Level ?? 0;
                    if (plantLvl >= 11 && CanGrantTrait(ts, "LT_Botanist", hasRoom)) { nextMilestoneLabel = "LT_Mile_Earn".Translate(GetTraitLabel(p, "LT_Botanist")); return true; }
                    return false;

                case GrowthTrackId.MiningMastery:
                    if (CanGrantTrait(ts, "LT_DeepMiner", hasRoom)) { nextMilestoneLabel = "LT_Mile_Earn".Translate(GetTraitLabel(p, "LT_DeepMiner")); return true; }
                    if (CanGrantTrait(ts, "LT_Demolitionist", hasRoom)) { nextMilestoneLabel = "LT_Mile_Earn".Translate(GetTraitLabel(p, "LT_Demolitionist")); return true; }
                    return false;

                case GrowthTrackId.CulinaryCraft:
                    if (CanGrantTrait(ts, "LT_HeadChef", hasRoom)) { nextMilestoneLabel = "LT_Mile_Earn".Translate(GetTraitLabel(p, "LT_HeadChef")); return true; }
                    int cookLvl = p.skills?.GetSkill(SkillDefOf.Cooking)?.Level ?? 0;
                    if (cookLvl >= 9 && CanGrantTrait(ts, "LT_MasterButcher", hasRoom)) { nextMilestoneLabel = "LT_Mile_Earn".Translate(GetTraitLabel(p, "LT_MasterButcher")); return true; }
                    return false;

                case GrowthTrackId.AnimalKinship:
                    if (CanGrantTrait(ts, "LT_BeastWhisperer", hasRoom)) { nextMilestoneLabel = "LT_Mile_Earn".Translate(GetTraitLabel(p, "LT_BeastWhisperer")); return true; }
                    int animLvl = p.skills?.GetSkill(SkillDefOf.Animals)?.Level ?? 0;
                    if (animLvl >= 9 && CanGrantTrait(ts, "LT_Rancher", hasRoom)) { nextMilestoneLabel = "LT_Mile_Earn".Translate(GetTraitLabel(p, "LT_Rancher")); return true; }
                    return false;

                case GrowthTrackId.DiplomacyTrade:
                    if (CanGrantTrait(ts, "LT_SilverTongue", hasRoom)) { nextMilestoneLabel = "LT_Mile_Earn".Translate(GetTraitLabel(p, "LT_SilverTongue")); return true; }
                    int soc = p.skills?.GetSkill(SkillDefOf.Social)?.Level ?? 0;
                    if (soc >= 10 && CanGrantTrait(ts, "LT_NaturalLeader", hasRoom)) { nextMilestoneLabel = "LT_Mile_Earn".Translate(GetTraitLabel(p, "LT_NaturalLeader")); return true; }
                    if (soc >= 12 && CanGrantTrait(ts, "LT_Warden", hasRoom)) { nextMilestoneLabel = "LT_Mile_Earn".Translate(GetTraitLabel(p, "LT_Warden")); return true; }
                    return false;

                case GrowthTrackId.HaulingLogistics:
                    if (CanGrantTrait(ts, "LT_PackMule", hasRoom)) { nextMilestoneLabel = "LT_Mile_Earn".Translate(GetTraitLabel(p, "LT_PackMule")); return true; }
                    if (CanGrantTrait(ts, "LT_Scavenger", hasRoom)) { nextMilestoneLabel = "LT_Mile_Earn".Translate(GetTraitLabel(p, "LT_Scavenger")); return true; }
                    return false;

                case GrowthTrackId.SanitationDiscipline:
                    if (CanGrantTrait(ts, "LT_NeatFreak", hasRoom)) { nextMilestoneLabel = "LT_Mile_Earn".Translate(GetTraitLabel(p, "LT_NeatFreak")); return true; }
                    return false;

                case GrowthTrackId.ColdEndurance:
                    if (CanGrantTrait(ts, "LT_Frostborn", hasRoom)) { nextMilestoneLabel = "LT_Mile_Earn".Translate(GetTraitLabel(p, "LT_Frostborn")); return true; }
                    return false;

                case GrowthTrackId.HeatEndurance:
                    if (CanGrantTrait(ts, "LT_DesertNomad", hasRoom)) { nextMilestoneLabel = "LT_Mile_Earn".Translate(GetTraitLabel(p, "LT_DesertNomad")); return true; }
                    return false;

                case GrowthTrackId.StomachAdaptation:
                    if (HasTraitByName(ts, "LT_IronStomach")) return false;
                    if (HasTraitByName(ts, "LT_HardenedGut")) { nextMilestoneLabel = "LT_Mile_Upgrade".Translate(GetTraitLabel(p, "LT_IronStomach")); return true; }
                    if (CanGrantTrait(ts, "LT_HardenedGut", hasRoom)) { nextMilestoneLabel = "LT_Mile_Earn".Translate(GetTraitLabel(p, "LT_HardenedGut")); return true; }
                    return false;

                case GrowthTrackId.DarkAdaptation:
                    if (CanGrantTrait(ts, "LT_DarkVision", hasRoom)) { nextMilestoneLabel = "LT_Mile_Earn".Translate(GetTraitLabel(p, "LT_DarkVision")); return true; }
                    return false;

                case GrowthTrackId.ToxinAdaptation:
                    if (HasTraitByName(ts, "LT_ToxAdapted")) return false;
                    if (HasTraitByName(ts, "LT_ToxHardened")) { nextMilestoneLabel = "LT_Mile_Upgrade".Translate(GetTraitLabel(p, "LT_ToxAdapted")); return true; }
                    if (CanGrantTrait(ts, "LT_ToxHardened", hasRoom)) { nextMilestoneLabel = "LT_Mile_Earn".Translate(GetTraitLabel(p, "LT_ToxHardened")); return true; }
                    return false;

                case GrowthTrackId.NightAdaptation:
                    if (CanGrantTrait(ts, "NightOwl", hasRoom)) { nextMilestoneLabel = "LT_Mile_Earn".Translate(GetTraitLabel(p, "NightOwl")); return true; }
                    return false;

                case GrowthTrackId.ScholarlyMind:
                    if (HasTraitByName(ts, "SlowLearner")) { if (!canShed) return false; nextMilestoneLabel = "LT_Mile_Overcome".Translate(GetTraitLabel(p, "SlowLearner")); return true; }
                    if (CanGrantTrait(ts, "FastLearner", hasRoom)) { nextMilestoneLabel = "LT_Mile_Earn".Translate(GetTraitLabel(p, "FastLearner")); return true; }
                    if (CanGrantTrait(ts, "GreatMemory", hasRoom)) { nextMilestoneLabel = "LT_Mile_Earn".Translate(GetTraitLabel(p, "GreatMemory")); return true; }
                    int intel = p.skills?.GetSkill(SkillDefOf.Intellectual)?.Level ?? 0;
                    if (intel >= 8 && CanGrantTrait(ts, "LT_Bookworm", hasRoom)) { nextMilestoneLabel = "LT_Mile_Earn".Translate(GetTraitLabel(p, "LT_Bookworm")); return true; }
                    if (intel >= 10 && CanGrantTrait(ts, "LT_LabRat", hasRoom)) { nextMilestoneLabel = "LT_Mile_Earn".Translate(GetTraitLabel(p, "LT_LabRat")); return true; }
                    if (intel >= 13 && CanGrantTrait(ts, "LT_Polymath", hasRoom)) { nextMilestoneLabel = "LT_Mile_Earn".Translate(GetTraitLabel(p, "LT_Polymath")); return true; }
                    if (intel >= 15 && CanGrantTrait(ts, "TooSmart", hasRoom)) { nextMilestoneLabel = "LT_Mile_Earn".Translate(GetTraitLabel(p, "TooSmart")); return true; }
                    return false;

                case GrowthTrackId.HumilityAscetic:
                    if (HasTraitByName(ts, "Greedy")) { if (!canShed) return false; nextMilestoneLabel = "LT_Mile_Overcome".Translate(GetTraitLabel(p, "Greedy")); return true; }
                    if (HasTraitByName(ts, "Jealous")) { if (!canShed) return false; nextMilestoneLabel = "LT_Mile_Overcome".Translate(GetTraitLabel(p, "Jealous")); return true; }
                    if (HasTraitByName(ts, "LT_BigAppetite")) { if (!canShed) return false; nextMilestoneLabel = "LT_Mile_Overcome".Translate(GetTraitLabel(p, "LT_BigAppetite")); return true; }
                    if (CanGrantTrait(ts, "LT_Frugal", hasRoom)) { nextMilestoneLabel = "LT_Mile_Earn".Translate(GetTraitLabel(p, "LT_Frugal")); return true; }
                    if (CanGrantTrait(ts, "Ascetic", hasRoom)) { nextMilestoneLabel = "LT_Mile_Earn".Translate(GetTraitLabel(p, "Ascetic")); return true; }
                    return false;

                case GrowthTrackId.SubterraneanLife:
                    if (CanGrantTrait(ts, "Undergrounder", hasRoom)) { nextMilestoneLabel = "LT_Mile_Earn".Translate(GetTraitLabel(p, "Undergrounder")); return true; }
                    return false;

                case GrowthTrackId.BionicEmbrace:
                    if (HasTraitByName(ts, "BodyPurist")) { if (!canShed) return false; nextMilestoneLabel = "LT_Mile_Overcome".Translate(GetTraitLabel(p, "BodyPurist")); return true; }
                    if (CanGrantTrait(ts, "Transhumanist", hasRoom)) { nextMilestoneLabel = "LT_Mile_Earn".Translate(GetTraitLabel(p, "Transhumanist")); return true; }
                    return false;

                case GrowthTrackId.SleepDiscipline:
                    if (HasTraitByName(ts, "LT_HeavySleeper") && canShed) { nextMilestoneLabel = "LT_Mile_Overcome".Translate(GetTraitLabel(p, "LT_HeavySleeper")); return true; }
                    if (CanGrantTrait(ts, "QuickSleeper", hasRoom)) { nextMilestoneLabel = "LT_Mile_Earn".Translate(GetTraitLabel(p, "QuickSleeper")); return true; }
                    if (CanGrantTrait(ts, "LT_EarlyBird", hasRoom)) { nextMilestoneLabel = "LT_Mile_Earn".Translate(GetTraitLabel(p, "LT_EarlyBird")); return true; }
                    return false;

                case GrowthTrackId.FireDiscipline:
                    if (HasTraitByName(ts, "Pyromaniac") && canShed) { nextMilestoneLabel = "LT_Mile_OvercomeExcl".Translate(GetTraitLabel(p, "Pyromaniac")); return true; }
                    if (CanGrantTrait(ts, "LT_Fireproof", hasRoom)) { nextMilestoneLabel = "LT_Mile_Earn".Translate(GetTraitLabel(p, "LT_Fireproof")); return true; }
                    return false;

                case GrowthTrackId.OpenMindedness:
                    if (HasTraitByName(ts, "DislikesMen") && canShed) { nextMilestoneLabel = "LT_Mile_Overcome".Translate(GetTraitLabel(p, "DislikesMen")); return true; }
                    if (HasTraitByName(ts, "DislikesWomen") && canShed) { nextMilestoneLabel = "LT_Mile_Overcome".Translate(GetTraitLabel(p, "DislikesWomen")); return true; }
                    if (HasTraitByName(ts, "Abrasive") && canShed) { nextMilestoneLabel = "LT_Mile_Overcome".Translate(GetTraitLabel(p, "Abrasive")); return true; }
                    if (CanGrantTrait(ts, "LT_Charming", hasRoom)) { nextMilestoneLabel = "LT_Mile_Earn".Translate(GetTraitLabel(p, "LT_Charming")); return true; }
                    return false;

                case GrowthTrackId.GymDedication:
                    if (!GymSynergyBridge.IsGymExpansionActive || DefDatabase<TraitDef>.GetNamedSilentFail("GymExp_GymRat") == null) return false;
                    if (CanGrantTrait(ts, "GymExp_GymRat", hasRoom)) { nextMilestoneLabel = "LT_Mile_Earn".Translate(GetTraitLabel(p, "GymExp_GymRat")); return true; }
                    return false;

                // === QUIRK / GRIMDARK TRACKS ===
                case GrowthTrackId.CulinaryDevotion:
                    if (allowDark && !HasTraitByName(ts, "Ascetic") && CanGrantTrait(ts, "Gourmand", hasRoom)) { nextMilestoneLabel = "LT_Mile_Develop".Translate(GetTraitLabel(p, "Gourmand")); return true; }
                    return false;

                case GrowthTrackId.ArtisticSoul:
                    if (allowDark && CanGrantTrait(ts, "TorturedArtist", hasRoom)) { nextMilestoneLabel = "LT_Mile_Develop".Translate(GetTraitLabel(p, "TorturedArtist")); return true; }
                    return false;

                case GrowthTrackId.NudistFreedom:
                    if (allowDark && CanGrantTrait(ts, "Nudist", hasRoom)) { nextMilestoneLabel = "LT_Mile_Embrace".Translate(GetTraitLabel(p, "Nudist")); return true; }
                    return false;

                case GrowthTrackId.ChemicalCraving:
                    if (!allowDark) return false;
                    return CheckSpectrum(ts, "DrugDesire", new[] { -1, 0, 1, 2 },
                        new string[]
                        {
                            "LT_Mile_Abandon".Translate(GetTraitLabel(p, "DrugDesire", -1)),
                            "LT_Mile_Develop".Translate(GetTraitLabel(p, "DrugDesire", 1)),
                            "LT_Mile_Spiral".Translate(GetTraitLabel(p, "DrugDesire", 2))
                        },
                        true, hasRoom, out nextMilestoneLabel);

                case GrowthTrackId.PerfectionistStress:
                    if (!allowDark) return false;
                    return CheckSpectrum(ts, "Neurotic", new[] { 0, 1, 2 },
                        new string[]
                        {
                            "LT_Mile_Develop".Translate(GetTraitLabel(p, "Neurotic", 1)),
                            "LT_Mile_Escalate".Translate(GetTraitLabel(p, "Neurotic", 2))
                        },
                        true, hasRoom, out nextMilestoneLabel);

                case GrowthTrackId.PainTolerance:
                    if (allowDark && !HasTraitByName(ts, "Wimp") && CanGrantTrait(ts, "Masochist", hasRoom)) { nextMilestoneLabel = "LT_Mile_Awaken".Translate(GetTraitLabel(p, "Masochist")); return true; }
                    return false;

                case GrowthTrackId.BloodTemper:
                    if (allowDark && !HasTraitByName(ts, "Kind") && CanGrantTrait(ts, "Bloodlust", hasRoom)) { nextMilestoneLabel = "LT_Mile_Awaken".Translate(GetTraitLabel(p, "Bloodlust")); return true; }
                    return false;

                case GrowthTrackId.ColdDetachment:
                    if (!allowDark || HasTraitByName(ts, "Kind")) return false;
                    if (CanGrantTrait(ts, "LT_ColdBlooded", hasRoom)) { nextMilestoneLabel = "LT_Mile_Harden".Translate(GetTraitLabel(p, "LT_ColdBlooded")); return true; }
                    if (CanGrantTrait(ts, "Psychopath", hasRoom)) { nextMilestoneLabel = "LT_Mile_Awaken".Translate(GetTraitLabel(p, "Psychopath")); return true; }
                    return false;

                case GrowthTrackId.DarkHunger:
                    if (allowDark && CanGrantTrait(ts, "Cannibal", hasRoom)) { nextMilestoneLabel = "LT_Mile_Awaken".Translate(GetTraitLabel(p, "Cannibal")); return true; }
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
                        summary = "LT_Sum_Calmed".Translate(GetTraitLabel(p, "Neurotic", 2), GetTraitLabel(p, "Neurotic", 1));
                    }
                    else
                    {
                        summary = StepSpectrumUp(ts, "Nerves", new[] { -2, -1, 0, 1, 2 }, canShed, hasRoom);
                        if (summary == null && GrantTraitIfRoom(ts, "LT_Stoic", 0, hasRoom))
                            summary = "LT_Sum_Earned".Translate(GetTraitLabel(p, "LT_Stoic"));
                    }
                    break;
                }
                case GrowthTrackId.RunningEndurance:
                    if (RemoveTraitIfPresent(ts, "LT_Clumsy", canShed)) summary = "LT_Sum_OvercameAgile".Translate(GetTraitLabel(p, "LT_Clumsy"));
                    else
                    {
                        summary = StepSpectrumUp(ts, "SpeedOffset", new[] { -1, 0, 1, 2 }, canShed, hasRoom);
                        if (summary == null && GrantTraitIfRoom(ts, "LT_LightFooted", 0, hasRoom))
                            summary = "LT_Sum_Earned".Translate(GetTraitLabel(p, "LT_LightFooted"));
                    }
                    break;
                case GrowthTrackId.PositiveOutlook:
                    summary = StepSpectrumUp(ts, "NaturalMood", new[] { -2, -1, 0, 1, 2 }, canShed, hasRoom);
                    break;
                case GrowthTrackId.IronImmunity:
                    summary = StepSpectrumUp(ts, "Immunity", new[] { -1, 0, 1 }, canShed, hasRoom);
                    if (summary == null && GrantTraitIfRoom(ts, "LT_FastHealer", 0, hasRoom))
                        summary = "LT_Sum_Earned".Translate(GetTraitLabel(p, "LT_FastHealer"));
                    break;
                case GrowthTrackId.SobrietyPath:
                    summary = StepSpectrumUp(ts, "DrugDesire", new[] { 2, 1, 0, -1 }, canShed, hasRoom);
                    break;
                case GrowthTrackId.PsychicAttunement:
                    summary = StepSpectrumUp(ts, "PsychicSensitivity", new[] { -2, -1, 0, 1, 2 }, canShed, hasRoom);
                    break;
                case GrowthTrackId.CombatGrit:
                    if (RemoveTraitIfPresent(ts, "Wimp", canShed)) summary = "LT_Sum_OvercameBattle".Translate(GetTraitLabel(p, "Wimp"));
                    else if (GrantTraitIfRoom(ts, "Tough", 0, hasRoom)) summary = "LT_Sum_Earned".Translate(GetTraitLabel(p, "Tough"));
                    else if (GrantTraitIfRoom(ts, "LT_Unbreakable", 0, hasRoom)) summary = "LT_Sum_Earned".Translate(GetTraitLabel(p, "LT_Unbreakable"));
                    break;
                case GrowthTrackId.MedicalCompassion:
                    if (RemoveTraitIfPresent(ts, "Abrasive", canShed)) summary = "LT_Sum_OvercameCaring".Translate(GetTraitLabel(p, "Abrasive"));
                    else if (!HasTraitByName(ts, "Psychopath") && GrantTraitIfRoom(ts, "Kind", 0, hasRoom)) summary = "LT_Sum_Earned".Translate(GetTraitLabel(p, "Kind"));
                    else if (GrantTraitIfRoom(ts, "LT_FieldMedic", 0, hasRoom)) summary = "LT_Sum_Earned".Translate(GetTraitLabel(p, "LT_FieldMedic"));
                    else if (GrantTraitIfRoom(ts, "LT_SteadyHands", 0, hasRoom)) summary = "LT_Sum_Earned".Translate(GetTraitLabel(p, "LT_SteadyHands"));
                    else if (GrantTraitIfRoom(ts, "LT_SilverHealer", 0, hasRoom)) summary = "LT_Sum_Earned".Translate(GetTraitLabel(p, "LT_SilverHealer"));
                    break;
                case GrowthTrackId.MeleeInstinct:
                    if (GrantTraitIfRoom(ts, "Nimble", 0, hasRoom)) summary = "LT_Sum_Earned".Translate(GetTraitLabel(p, "Nimble"));
                    else if (GrantTraitIfRoom(ts, "LT_Duelist", 0, hasRoom)) summary = "LT_Sum_Earned".Translate(GetTraitLabel(p, "LT_Duelist"));
                    else if (GetTraitByName(ts, "ShootingAccuracy") == null && GrantTraitIfRoom(ts, "Brawler", 0, hasRoom)) summary = "LT_Sum_Earned".Translate(GetTraitLabel(p, "Brawler"));
                    break;
                case GrowthTrackId.Marksmanship:
                    if (GetTraitByName(ts, "ShootingAccuracy") == null && !HasTraitByName(ts, "Brawler"))
                    {
                        int shoot = p.skills?.GetSkill(SkillDefOf.Shooting)?.Level ?? 5;
                        int deg = shoot >= 9 ? 1 : -1;
                        if (GrantTraitIfRoom(ts, "ShootingAccuracy", deg, hasRoom))
                            summary = "LT_Sum_Earned".Translate(GetTraitLabel(p, "ShootingAccuracy", deg));
                    }
                    else if (GrantTraitIfRoom(ts, "LT_Deadeye", 0, hasRoom))
                    {
                        summary = "LT_Sum_Earned".Translate(GetTraitLabel(p, "LT_Deadeye"));
                    }
                    break;
                case GrowthTrackId.CraftMastery:
                    if (GrantTraitIfRoom(ts, "LT_MasterSmith", 0, hasRoom)) summary = "LT_Sum_Earned".Translate(GetTraitLabel(p, "LT_MasterSmith"));
                    else if (GrantTraitIfRoom(ts, "LT_Tinkerer", 0, hasRoom)) summary = "LT_Sum_Earned".Translate(GetTraitLabel(p, "LT_Tinkerer"));
                    else if (GrantTraitIfRoom(ts, "LT_Mechanist", 0, hasRoom)) summary = "LT_Sum_Earned".Translate(GetTraitLabel(p, "LT_Mechanist"));
                    break;
                case GrowthTrackId.ConstructionMastery:
                    if (RemoveTraitIfPresent(ts, "LT_Clumsy", canShed)) summary = "LT_Sum_OvercameCraft".Translate(GetTraitLabel(p, "LT_Clumsy"));
                    else if (GrantTraitIfRoom(ts, "LT_MasterBuilder", 0, hasRoom)) summary = "LT_Sum_Earned".Translate(GetTraitLabel(p, "LT_MasterBuilder"));
                    break;
                case GrowthTrackId.AgricultureMastery:
                    if (GrantTraitIfRoom(ts, "LT_GreenThumb", 0, hasRoom)) summary = "LT_Sum_Earned".Translate(GetTraitLabel(p, "LT_GreenThumb"));
                    else if (GrantTraitIfRoom(ts, "LT_Herbalist", 0, hasRoom)) summary = "LT_Sum_Earned".Translate(GetTraitLabel(p, "LT_Herbalist"));
                    else if (GrantTraitIfRoom(ts, "LT_Botanist", 0, hasRoom)) summary = "LT_Sum_Earned".Translate(GetTraitLabel(p, "LT_Botanist"));
                    break;
                case GrowthTrackId.MiningMastery:
                    if (GrantTraitIfRoom(ts, "LT_DeepMiner", 0, hasRoom)) summary = "LT_Sum_Earned".Translate(GetTraitLabel(p, "LT_DeepMiner"));
                    else if (GrantTraitIfRoom(ts, "LT_Demolitionist", 0, hasRoom)) summary = "LT_Sum_Earned".Translate(GetTraitLabel(p, "LT_Demolitionist"));
                    break;
                case GrowthTrackId.CulinaryCraft:
                    if (GrantTraitIfRoom(ts, "LT_HeadChef", 0, hasRoom)) summary = "LT_Sum_Earned".Translate(GetTraitLabel(p, "LT_HeadChef"));
                    else if (GrantTraitIfRoom(ts, "LT_MasterButcher", 0, hasRoom)) summary = "LT_Sum_Earned".Translate(GetTraitLabel(p, "LT_MasterButcher"));
                    break;
                case GrowthTrackId.AnimalKinship:
                    if (GrantTraitIfRoom(ts, "LT_BeastWhisperer", 0, hasRoom)) summary = "LT_Sum_Earned".Translate(GetTraitLabel(p, "LT_BeastWhisperer"));
                    else if (GrantTraitIfRoom(ts, "LT_Rancher", 0, hasRoom)) summary = "LT_Sum_Earned".Translate(GetTraitLabel(p, "LT_Rancher"));
                    break;
                case GrowthTrackId.DiplomacyTrade:
                    if (GrantTraitIfRoom(ts, "LT_SilverTongue", 0, hasRoom)) summary = "LT_Sum_Earned".Translate(GetTraitLabel(p, "LT_SilverTongue"));
                    else if (GrantTraitIfRoom(ts, "LT_NaturalLeader", 0, hasRoom)) summary = "LT_Sum_Earned".Translate(GetTraitLabel(p, "LT_NaturalLeader"));
                    else if (GrantTraitIfRoom(ts, "LT_Warden", 0, hasRoom)) summary = "LT_Sum_Earned".Translate(GetTraitLabel(p, "LT_Warden"));
                    break;
                case GrowthTrackId.HaulingLogistics:
                    if (GrantTraitIfRoom(ts, "LT_PackMule", 0, hasRoom)) summary = "LT_Sum_Earned".Translate(GetTraitLabel(p, "LT_PackMule"));
                    else if (GrantTraitIfRoom(ts, "LT_Scavenger", 0, hasRoom)) summary = "LT_Sum_Earned".Translate(GetTraitLabel(p, "LT_Scavenger"));
                    break;
                case GrowthTrackId.SanitationDiscipline:
                    if (GrantTraitIfRoom(ts, "LT_NeatFreak", 0, hasRoom)) summary = "LT_Sum_Earned".Translate(GetTraitLabel(p, "LT_NeatFreak"));
                    break;
                case GrowthTrackId.ColdEndurance:
                    if (GrantTraitIfRoom(ts, "LT_Frostborn", 0, hasRoom)) summary = "LT_Sum_AdaptedInto".Translate(GetTraitLabel(p, "LT_Frostborn"));
                    break;
                case GrowthTrackId.HeatEndurance:
                    if (GrantTraitIfRoom(ts, "LT_DesertNomad", 0, hasRoom)) summary = "LT_Sum_AdaptedInto".Translate(GetTraitLabel(p, "LT_DesertNomad"));
                    break;
                case GrowthTrackId.StomachAdaptation:
                    if (HasTraitByName(ts, "LT_HardenedGut"))
                    {
                        string oldLbl = GetTraitLabel(p, "LT_HardenedGut");
                        RemoveTraitIfPresent(ts, "LT_HardenedGut", true);
                        if (GrantTraitIfRoom(ts, "LT_IronStomach", 0, true))
                            summary = "LT_Sum_Evolved".Translate(oldLbl, GetTraitLabel(p, "LT_IronStomach"));
                    }
                    else if (GrantTraitIfRoom(ts, "LT_HardenedGut", 0, hasRoom))
                    {
                        summary = "LT_Sum_Earned".Translate(GetTraitLabel(p, "LT_HardenedGut"));
                    }
                    break;
                case GrowthTrackId.DarkAdaptation:
                    if (GrantTraitIfRoom(ts, "LT_DarkVision", 0, hasRoom)) summary = "LT_Sum_Earned".Translate(GetTraitLabel(p, "LT_DarkVision"));
                    break;
                case GrowthTrackId.ToxinAdaptation:
                    if (HasTraitByName(ts, "LT_ToxHardened"))
                    {
                        string oldLbl = GetTraitLabel(p, "LT_ToxHardened");
                        RemoveTraitIfPresent(ts, "LT_ToxHardened", true);
                        if (GrantTraitIfRoom(ts, "LT_ToxAdapted", 0, true))
                            summary = "LT_Sum_Evolved".Translate(oldLbl, GetTraitLabel(p, "LT_ToxAdapted"));
                    }
                    else if (GrantTraitIfRoom(ts, "LT_ToxHardened", 0, hasRoom))
                    {
                        summary = "LT_Sum_Earned".Translate(GetTraitLabel(p, "LT_ToxHardened"));
                    }
                    break;
                case GrowthTrackId.NightAdaptation:
                    if (GrantTraitIfRoom(ts, "NightOwl", 0, hasRoom)) summary = "LT_Sum_AdaptedInto".Translate(GetTraitLabel(p, "NightOwl"));
                    break;
                case GrowthTrackId.ScholarlyMind:
                    if (RemoveTraitIfPresent(ts, "SlowLearner", canShed)) summary = "LT_Sum_OvercameStudy".Translate(GetTraitLabel(p, "SlowLearner"));
                    else if (GrantTraitIfRoom(ts, "FastLearner", 0, hasRoom)) summary = "LT_Sum_Earned".Translate(GetTraitLabel(p, "FastLearner"));
                    else if (GrantTraitIfRoom(ts, "GreatMemory", 0, hasRoom)) summary = "LT_Sum_Earned".Translate(GetTraitLabel(p, "GreatMemory"));
                    else if (GrantTraitIfRoom(ts, "LT_Bookworm", 0, hasRoom)) summary = "LT_Sum_Earned".Translate(GetTraitLabel(p, "LT_Bookworm"));
                    else if (GrantTraitIfRoom(ts, "LT_LabRat", 0, hasRoom)) summary = "LT_Sum_Earned".Translate(GetTraitLabel(p, "LT_LabRat"));
                    else if (GrantTraitIfRoom(ts, "LT_Polymath", 0, hasRoom)) summary = "LT_Sum_Earned".Translate(GetTraitLabel(p, "LT_Polymath"));
                    else if (GrantTraitIfRoom(ts, "TooSmart", 0, hasRoom)) summary = "LT_Sum_Earned".Translate(GetTraitLabel(p, "TooSmart"));
                    break;
                case GrowthTrackId.HumilityAscetic:
                    if (RemoveTraitIfPresent(ts, "Greedy", canShed)) summary = "LT_Sum_OvercameSimple".Translate(GetTraitLabel(p, "Greedy"));
                    else if (RemoveTraitIfPresent(ts, "Jealous", canShed)) summary = "LT_Sum_OvercameSimple".Translate(GetTraitLabel(p, "Jealous"));
                    else if (RemoveTraitIfPresent(ts, "LT_BigAppetite", canShed)) summary = "LT_Sum_OvercameRations".Translate(GetTraitLabel(p, "LT_BigAppetite"));
                    else if (GrantTraitIfRoom(ts, "LT_Frugal", 0, hasRoom)) summary = "LT_Sum_Earned".Translate(GetTraitLabel(p, "LT_Frugal"));
                    else if (GrantTraitIfRoom(ts, "Ascetic", 0, hasRoom)) summary = "LT_Sum_Earned".Translate(GetTraitLabel(p, "Ascetic"));
                    break;
                case GrowthTrackId.SubterraneanLife:
                    if (GrantTraitIfRoom(ts, "Undergrounder", 0, hasRoom)) summary = "LT_Sum_AdaptedInto".Translate(GetTraitLabel(p, "Undergrounder"));
                    break;
                case GrowthTrackId.BionicEmbrace:
                    if (RemoveTraitIfPresent(ts, "BodyPurist", canShed)) summary = "LT_Sum_OvercameImplants".Translate(GetTraitLabel(p, "BodyPurist"));
                    else if (GrantTraitIfRoom(ts, "Transhumanist", 0, hasRoom)) summary = "LT_Sum_Became".Translate(GetTraitLabel(p, "Transhumanist"));
                    break;
                case GrowthTrackId.SleepDiscipline:
                    if (RemoveTraitIfPresent(ts, "LT_HeavySleeper", canShed)) summary = "LT_Sum_OvercameRest".Translate(GetTraitLabel(p, "LT_HeavySleeper"));
                    else if (GrantTraitIfRoom(ts, "QuickSleeper", 0, hasRoom)) summary = "LT_Sum_Earned".Translate(GetTraitLabel(p, "QuickSleeper"));
                    else if (GrantTraitIfRoom(ts, "LT_EarlyBird", 0, hasRoom)) summary = "LT_Sum_Earned".Translate(GetTraitLabel(p, "LT_EarlyBird"));
                    break;
                case GrowthTrackId.FireDiscipline:
                    if (RemoveTraitIfPresent(ts, "Pyromaniac", canShed)) summary = "LT_Sum_OvercameFire".Translate(GetTraitLabel(p, "Pyromaniac"));
                    else if (GrantTraitIfRoom(ts, "LT_Fireproof", 0, hasRoom)) summary = "LT_Sum_Earned".Translate(GetTraitLabel(p, "LT_Fireproof"));
                    break;
                case GrowthTrackId.OpenMindedness:
                    if (RemoveTraitIfPresent(ts, "DislikesMen", canShed)) summary = "LT_Sum_OvercameFriendships".Translate(GetTraitLabel(p, "DislikesMen"));
                    else if (RemoveTraitIfPresent(ts, "DislikesWomen", canShed)) summary = "LT_Sum_OvercameFriendships".Translate(GetTraitLabel(p, "DislikesWomen"));
                    else if (RemoveTraitIfPresent(ts, "Abrasive", canShed)) summary = "LT_Sum_OvercameSocial".Translate(GetTraitLabel(p, "Abrasive"));
                    else if (GrantTraitIfRoom(ts, "LT_Charming", 0, hasRoom)) summary = "LT_Sum_Earned".Translate(GetTraitLabel(p, "LT_Charming"));
                    break;
                case GrowthTrackId.GymDedication:
                    if (GrantTraitIfRoom(ts, "GymExp_GymRat", 0, hasRoom)) summary = "LT_Sum_EarnedGym".Translate(GetTraitLabel(p, "GymExp_GymRat"));
                    break;

                // Quirks & Grimdark
                case GrowthTrackId.CulinaryDevotion:
                    if (allowDark && !HasTraitByName(ts, "Ascetic") && GrantTraitIfRoom(ts, "Gourmand", 0, hasRoom)) summary = "LT_Sum_Developed".Translate(GetTraitLabel(p, "Gourmand"));
                    break;
                case GrowthTrackId.ArtisticSoul:
                    if (allowDark && GrantTraitIfRoom(ts, "TorturedArtist", 0, hasRoom)) summary = "LT_Sum_Developed".Translate(GetTraitLabel(p, "TorturedArtist"));
                    break;
                case GrowthTrackId.NudistFreedom:
                    if (allowDark && GrantTraitIfRoom(ts, "Nudist", 0, hasRoom)) summary = "LT_Sum_EmbracedLifestyle".Translate(GetTraitLabel(p, "Nudist"));
                    break;
                case GrowthTrackId.ChemicalCraving:
                    if (allowDark) summary = StepSpectrumUp(ts, "DrugDesire", new[] { -1, 0, 1, 2 }, true, hasRoom);
                    break;
                case GrowthTrackId.PerfectionistStress:
                    if (allowDark) summary = StepSpectrumUp(ts, "Neurotic", new[] { 0, 1, 2 }, true, hasRoom);
                    break;
                case GrowthTrackId.PainTolerance:
                    if (allowDark && !HasTraitByName(ts, "Wimp") && GrantTraitIfRoom(ts, "Masochist", 0, hasRoom)) summary = "LT_Sum_AwakenedPain".Translate(GetTraitLabel(p, "Masochist"));
                    break;
                case GrowthTrackId.BloodTemper:
                    if (allowDark && !HasTraitByName(ts, "Kind") && GrantTraitIfRoom(ts, "Bloodlust", 0, hasRoom)) summary = "LT_Sum_AwakenedCombat".Translate(GetTraitLabel(p, "Bloodlust"));
                    break;
                case GrowthTrackId.ColdDetachment:
                    if (allowDark && !HasTraitByName(ts, "Kind"))
                    {
                        if (GrantTraitIfRoom(ts, "LT_ColdBlooded", 0, hasRoom)) summary = "LT_Sum_HardenedKiller".Translate(GetTraitLabel(p, "LT_ColdBlooded"));
                        else if (GrantTraitIfRoom(ts, "Psychopath", 0, hasRoom)) summary = "LT_Sum_HardenedInto".Translate(GetTraitLabel(p, "Psychopath"));
                    }
                    break;
                case GrowthTrackId.DarkHunger:
                    if (allowDark && GrantTraitIfRoom(ts, "Cannibal", 0, hasRoom)) summary = "LT_Sum_Developed".Translate(GetTraitLabel(p, "Cannibal"));
                    break;
            }

            if (string.IsNullOrEmpty(summary)) return;

            traitsEvolvedCount++;
            AddChronicle($"{summary.CapitalizeFirst()}");
            p.Notify_DisabledWorkTypesChanged();

            if (LivingTraitsDefOf.LT_TraitBreakthrough != null)
                p.needs?.mood?.thoughts?.memories?.TryGainMemory(LivingTraitsDefOf.LT_TraitBreakthrough);

            if (p.Map != null)
                MoteMaker.ThrowText(p.DrawPos, p.Map, "LT_Mote_TraitEvolved".Translate(), GrowthTrackCatalog.GetInfo(id).Accent, 4.2f);

            if (LivingTraitsMod.Settings?.showBreakthroughLetters ?? true)
            {
                Find.LetterStack.ReceiveLetter(
                    "LT_Letter_TraitGrowthTitle".Translate(p.LabelShortCap),
                    "LT_Letter_TraitGrowthBody".Translate(p.LabelShortCap, summary),
                    LetterDefOf.PositiveEvent,
                    p);
            }
        }

        private void AddChronicle(string entry)
        {
            if (chronicleEntries == null) chronicleEntries = new List<string>();
            int day = GenDate.DaysPassed + 1;
            chronicleEntries.Insert(0, "LT_ChronicleDay".Translate(day, entry));
            if (chronicleEntries.Count > 35) chronicleEntries.RemoveAt(chronicleEntries.Count - 1);
        }

        private static bool CheckSpectrum(TraitSet ts, string defName, int[] steps, string[] labels, bool canShed, bool hasRoom, out string nextLabel)
        {
            nextLabel = "LT_Mile_Mastered".Translate();
            Trait cur = GetTraitByName(ts, defName);
            int curDeg = cur?.Degree ?? 0;

            int idx = Array.IndexOf(steps, curDeg);
            if (idx < 0 || idx >= steps.Length - 1) return false;

            int nextDeg = steps[idx + 1];
            if (curDeg != 0 && nextDeg == 0 && !canShed) return false;
            if (curDeg == 0 && nextDeg != 0 && !hasRoom) return false;
            if (curDeg == 0 && nextDeg != 0 && ConflictsWithExisting(ts, defName)) return false;

            nextLabel = idx < labels.Length ? labels[idx] : (string)"LT_Mile_Advance".Translate();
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
                return "LT_Sum_Overcame".Translate(oldLabel);

            Trait newT = new Trait(td, nextDeg);
            ts.GainTrait(newT);
            return oldLabel != null
                ? (string)"LT_Sum_Evolved".Translate(oldLabel, newT.LabelCap)
                : (string)"LT_Sum_Earned".Translate(newT.LabelCap);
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
