using System;
using System.Collections.Generic;
using RimWorld;
using UnityEngine;
using Verse;

namespace FairLivingTrade
{
    public class GameComponent_LivingMarket : GameComponent
    {
        public static GameComponent_LivingMarket Current => Verse.Current.Game?.GetComponent<GameComponent_LivingMarket>();

        private HashSet<int> craftedThingIds = new HashSet<int>();
        private Dictionary<string, float> marketPressure = new Dictionary<string, float>();

        // Rimwide World Market Event state
        private bool hasActiveEvent;
        private MarketCategory activeEventCategory = MarketCategory.Medicine;
        private float activeEventDelta;
        private string activeEventLabel = string.Empty;
        private int activeEventUntilTick;
        private int nextEventCheckTick = -1;

        private const float MinPressure = -0.35f;
        private const float MaxPressure = 0.25f;

        private static readonly (string Label, MarketCategory Cat, float Delta)[] EventTemplates =
        {
            ("Medicine Shortage",       MarketCategory.Medicine,       +0.22f),
            ("Bumper Grain Harvest",    MarketCategory.Food,           -0.18f),
            ("Art Collectors' Fair",    MarketCategory.ArtFurniture,   +0.20f),
            ("Industrial Steel Boom",   MarketCategory.RawMaterials,   -0.15f),
            ("Border Arms Escalation",  MarketCategory.Weapons,        +0.18f),
            ("Exotic Textile Craze",    MarketCategory.Textiles,       +0.20f),
            ("Component Scarcity",      MarketCategory.ComponentsTech, +0.20f),
            ("Caravan Garment Surplus", MarketCategory.Apparel,        -0.16f)
        };

        public GameComponent_LivingMarket(Game game)
        {
        }

        public bool HasActiveEvent => hasActiveEvent && Find.TickManager != null && Find.TickManager.TicksGame < activeEventUntilTick;
        public string ActiveEventSummary => HasActiveEvent
            ? $"{activeEventLabel} ({MarketCategoryUtility.GetCategoryLabel(activeEventCategory)} {MarketCategoryUtility.FormatSignedPct(activeEventDelta)})"
            : "None (Stable Equilibrium)";

        public void MarkPlayerCrafted(Thing thing)
        {
            if (thing == null || thing.thingIDNumber <= 0) return;
            if (craftedThingIds == null) craftedThingIds = new HashSet<int>();
            if (craftedThingIds.Count > 3000)
            {
                // Keep collection bounded without ever allocating heavy scans
                craftedThingIds.Clear();
            }
            craftedThingIds.Add(thing.thingIDNumber);
        }

        public bool IsPlayerCrafted(Thing thing)
        {
            if (thing == null || craftedThingIds == null) return false;
            return craftedThingIds.Contains(thing.thingIDNumber);
        }

        private static string MakeKey(Faction faction, MarketCategory cat)
        {
            return $"{faction.loadID}:{(int)cat}";
        }

        public float GetSupplyDemandMultiplier(Faction faction, MarketCategory cat)
        {
            if (faction == null || marketPressure == null) return 1f;
            if (marketPressure.TryGetValue(MakeKey(faction, cat), out float pressure))
            {
                return 1f + Mathf.Clamp(pressure, MinPressure, MaxPressure);
            }
            return 1f;
        }

        public float GetWorldEventMultiplier(MarketCategory cat, out string label)
        {
            label = null;
            if (!HasActiveEvent || activeEventCategory != cat) return 1f;
            label = activeEventLabel;
            return 1f + activeEventDelta;
        }

        public void RecordTradeVolume(Faction faction, MarketCategory cat, float silverVolume, bool playerSold)
        {
            if (faction == null || silverVolume <= 5f) return;
            if (!(FairLivingTradeMod.Settings?.enableSupplyDemand ?? true)) return;
            if (marketPressure == null) marketPressure = new Dictionary<string, float>();

            string key = MakeKey(faction, cat);
            marketPressure.TryGetValue(key, out float cur);

            // Every $1,200 sold pushes local price down -4% (capped at -35%); every $1,200 bought raises it +3% (capped at +25%)
            float shift = playerSold
                ? -0.04f * (silverVolume / 1200f)
                : +0.03f * (silverVolume / 1200f);

            float next = Mathf.Clamp(cur + shift, MinPressure, MaxPressure);
            if (Mathf.Abs(next) < 0.002f) marketPressure.Remove(key);
            else marketPressure[key] = next;
        }

        public override void GameComponentTick()
        {
            base.GameComponentTick();
            int now = Find.TickManager.TicksGame;
            if (now <= 0) return;

            // Every 6 in-game hours (15,000 ticks), markets recover 1% toward 1.00x equilibrium (4% per day)
            if (now % 15000 == 0 && marketPressure != null && marketPressure.Count > 0)
            {
                var keys = new List<string>(marketPressure.Keys);
                for (int i = 0; i < keys.Count; i++)
                {
                    string k = keys[i];
                    float v = marketPressure[k];
                    if (v > 0f) v = Mathf.Max(0f, v - 0.01f);
                    else if (v < 0f) v = Mathf.Min(0f, v + 0.01f);

                    if (Mathf.Abs(v) < 0.002f) marketPressure.Remove(k);
                    else marketPressure[k] = v;
                }
            }

            // Expire finished world market events cleanly
            if (hasActiveEvent && now >= activeEventUntilTick)
            {
                hasActiveEvent = false;
                activeEventLabel = string.Empty;
                activeEventDelta = 0f;
            }

            // Periodic Rimwide Market Events (every 14-22 days when enabled)
            if (now % 2500 == 0 && (FairLivingTradeMod.Settings?.enableWorldEvents ?? true))
            {
                if (nextEventCheckTick < 0)
                {
                    nextEventCheckTick = now + Rand.Range(60000 * 6, 60000 * 12);
                }
                else if (!hasActiveEvent && now >= nextEventCheckTick)
                {
                    TriggerRandomMarketEvent(sendLetter: true);
                    nextEventCheckTick = now + Rand.Range(60000 * 14, 60000 * 22);
                }
            }
        }

        public void TriggerRandomMarketEvent(bool sendLetter)
        {
            var picked = EventTemplates[Rand.Range(0, EventTemplates.Length)];
            int days = Rand.Range(5, 9);
            hasActiveEvent = true;
            activeEventLabel = picked.Label;
            activeEventCategory = picked.Cat;
            activeEventDelta = picked.Delta;
            activeEventUntilTick = Find.TickManager.TicksGame + days * 60000;

            if (sendLetter)
            {
                string label = "FLT_EventLetterLabel".Translate(activeEventLabel);
                string text = "FLT_EventLetterText".Translate(
                    activeEventLabel,
                    MarketCategoryUtility.GetCategoryLabel(activeEventCategory),
                    MarketCategoryUtility.FormatSignedPct(activeEventDelta),
                    days);
                Find.LetterStack?.ReceiveLetter(label, text, LetterDefOf.NeutralEvent);
            }
        }

        public void ResetAllMarketPressures()
        {
            marketPressure?.Clear();
            hasActiveEvent = false;
            activeEventLabel = string.Empty;
            activeEventDelta = 0f;
        }

        public override void ExposeData()
        {
            base.ExposeData();
            Scribe_Collections.Look(ref craftedThingIds, "flt_craftedIds", LookMode.Value);
            Scribe_Collections.Look(ref marketPressure, "flt_marketPressure", LookMode.Value, LookMode.Value);
            Scribe_Values.Look(ref hasActiveEvent, "flt_hasEvent", false);
            Scribe_Values.Look(ref activeEventCategory, "flt_eventCat", MarketCategory.Medicine);
            Scribe_Values.Look(ref activeEventDelta, "flt_eventDelta", 0f);
            Scribe_Values.Look(ref activeEventLabel, "flt_eventLabel", string.Empty);
            Scribe_Values.Look(ref activeEventUntilTick, "flt_eventUntil", 0);
            Scribe_Values.Look(ref nextEventCheckTick, "flt_nextEventCheck", -1);

            if (Scribe.mode == LoadSaveMode.PostLoadInit)
            {
                if (craftedThingIds == null) craftedThingIds = new HashSet<int>();
                if (marketPressure == null) marketPressure = new Dictionary<string, float>();
            }
        }
    }
}
