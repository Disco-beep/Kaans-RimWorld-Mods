using System;
using System.Runtime.CompilerServices;
using HarmonyLib;
using LudeonTK;
using RimWorld;
using UnityEngine;
using Verse;

namespace FairLivingTrade
{
    [StaticConstructorOnStartup]
    public static class FairLivingTradeBootstrap
    {
        static FairLivingTradeBootstrap()
        {
            Harmony harmony = new Harmony("kaan.fairlivingtrade");

            var postProduct = AccessTools.Method(typeof(GenRecipe), "PostProcessProduct");
            if (postProduct != null)
            {
                harmony.Patch(postProduct, postfix: new HarmonyMethod(typeof(FairTradeHarmonyPatches), nameof(FairTradeHarmonyPatches.Postfix_PostProcessProduct)));
            }

            var initPrice = AccessTools.Method(typeof(Tradeable), "InitPriceDataIfNeeded");
            if (initPrice != null)
            {
                harmony.Patch(initPrice, postfix: new HarmonyMethod(typeof(FairTradeHarmonyPatches), nameof(FairTradeHarmonyPatches.Postfix_InitPriceDataIfNeeded)));
            }

            var priceTooltip = AccessTools.Method(typeof(Tradeable), nameof(Tradeable.GetPriceTooltip));
            if (priceTooltip != null)
            {
                harmony.Patch(priceTooltip, postfix: new HarmonyMethod(typeof(FairTradeHarmonyPatches), nameof(FairTradeHarmonyPatches.Postfix_GetPriceTooltip)));
            }

            var resolveTrade = AccessTools.Method(typeof(Tradeable), nameof(Tradeable.ResolveTrade));
            if (resolveTrade != null)
            {
                harmony.Patch(resolveTrade, prefix: new HarmonyMethod(typeof(FairTradeHarmonyPatches), nameof(FairTradeHarmonyPatches.Prefix_ResolveTrade)));
            }

            var mvVal = AccessTools.Method(typeof(StatWorker_MarketValue), nameof(StatWorker_MarketValue.GetValueUnfinalized));
            if (mvVal != null)
            {
                harmony.Patch(mvVal, postfix: new HarmonyMethod(typeof(FairTradeHarmonyPatches), nameof(FairTradeHarmonyPatches.Postfix_MarketValue_GetValueUnfinalized)));
            }

            var mvExpl = AccessTools.Method(typeof(StatWorker_MarketValue), nameof(StatWorker_MarketValue.GetExplanationUnfinalized));
            if (mvExpl != null)
            {
                harmony.Patch(mvExpl, postfix: new HarmonyMethod(typeof(FairTradeHarmonyPatches), nameof(FairTradeHarmonyPatches.Postfix_MarketValue_GetExplanationUnfinalized)));
            }

            MarketRevaluationEngine.InitializeAndApply();

            Log.Message("[Fair & Living Trade] Initialized v1.0.0: Full stat-based item re-valuation, balanced trade spread, colony-crafted vs. looted weapon pricing, faction tech markets, and Living Supply & Demand.");
        }
    }

    public static class FairTradeHarmonyPatches
    {
        private static readonly AccessTools.FieldRef<Tradeable, float> BuyPriceRef =
            AccessTools.FieldRefAccess<Tradeable, float>("pricePlayerBuy");

        private static readonly AccessTools.FieldRef<Tradeable, float> SellPriceRef =
            AccessTools.FieldRefAccess<Tradeable, float>("pricePlayerSell");

        // Weak table guarantees each Tradeable instance is adjusted exactly once with zero collisions or leaks
        private static readonly ConditionalWeakTable<Tradeable, object> AdjustedTradeables = new ConditionalWeakTable<Tradeable, object>();
        private static readonly object Marker = new object();

        private static bool ShouldAdjust(Tradeable tr, out Thing sampleThing)
        {
            sampleThing = null;
            if (tr == null || tr.IsCurrency) return false;
            if (!TradeSession.Active || TradeSession.giftMode) return false;
            if (TradeSession.TradeCurrency != TradeCurrency.Silver) return false;
            if (TradeSession.trader == null) return false;

            sampleThing = tr.AnyThing;
            if (sampleThing == null || sampleThing.def == ThingDefOf.Silver) return false;
            return true;
        }

        /// <summary>
        /// 1. Tag every item crafted by a player colonist so fresh colony-forged weapons earn fair craftsman sell value!
        /// </summary>
        public static void Postfix_PostProcessProduct(Thing __result, Pawn worker)
        {
            try
            {
                if (__result == null || worker == null) return;
                if (worker.Faction != Faction.OfPlayer) return;
                GameComponent_LivingMarket.Current?.MarkPlayerCrafted(__result);
            }
            catch (Exception ex)
            {
                Log.Warning($"[Fair & Living Trade] PostProcessProduct skipped safely: {ex.Message}");
            }
        }

        /// <summary>
        /// 2. Apply Fair & Living Trade multipliers right after RimWorld computes cached Tradeable buy/sell prices,
        ///    enforcing an ironclad Sell &lt;= 0.90 * Buy anti-exploit invariant!
        /// </summary>
        public static void Postfix_InitPriceDataIfNeeded(Tradeable __instance)
        {
            try
            {
                if (!ShouldAdjust(__instance, out Thing sample)) return;

                if (AdjustedTradeables.TryGetValue(__instance, out _)) return;
                AdjustedTradeables.Add(__instance, Marker);

                float origBuy = BuyPriceRef(__instance);
                float origSell = SellPriceRef(__instance);
                if (origBuy <= 0f && origSell <= 0f) return;

                TradeAdjustmentReport rep = MarketCategoryUtility.Evaluate(sample, TradeSession.trader);

                float newBuy = origBuy > 0f
                    ? Mathf.Max(TradeUtility.MinimumBuyPrice, origBuy * rep.BuyMultiplier)
                    : origBuy;

                float newSell = origSell > 0f
                    ? Mathf.Max(TradeUtility.MinimumSellPrice, origSell * rep.SellMultiplier)
                    : origSell;

                // IRONCLAD ANTI-EXPLOIT INVARIANT: Sell price can NEVER exceed 90% of Buy price at the same trader!
                if (newBuy > 0.01f && newSell > newBuy * 0.90f)
                {
                    newSell = Mathf.Max(TradeUtility.MinimumSellPrice, Mathf.Floor(newBuy * 0.90f * 100f) / 100f);
                }

                BuyPriceRef(__instance) = newBuy;
                SellPriceRef(__instance) = newSell;
            }
            catch (Exception ex)
            {
                Log.Warning($"[Fair & Living Trade] InitPriceDataIfNeeded skipped safely: {ex.Message}");
            }
        }

        /// <summary>
        /// 3. Append transparent price breakdown lines to RimWorld's native Trade hover tooltip!
        /// </summary>
        public static void Postfix_GetPriceTooltip(Tradeable __instance, TradeAction action, ref string __result)
        {
            try
            {
                if (!(FairLivingTradeMod.Settings?.showTooltipBreakdown ?? true)) return;
                if (!ShouldAdjust(__instance, out Thing sample)) return;

                TradeAdjustmentReport rep = MarketCategoryUtility.Evaluate(sample, TradeSession.trader);
                string appendix = MarketCategoryUtility.BuildTooltipAppendix(rep, action, TradeSession.trader?.Faction);
                if (!string.IsNullOrEmpty(appendix))
                {
                    __result = (__result ?? string.Empty) + appendix;
                }
            }
            catch (Exception ex)
            {
                Log.Warning($"[Fair & Living Trade] GetPriceTooltip skipped safely: {ex.Message}");
            }
        }

        /// <summary>
        /// 4. Record settled trade volume into Living Market Supply &amp; Demand right before Tradeable resolves!
        /// </summary>
        public static void Prefix_ResolveTrade(Tradeable __instance)
        {
            try
            {
                if (!ShouldAdjust(__instance, out Thing sample)) return;
                TradeAction act = __instance.ActionToDo;
                if (act != TradeAction.PlayerBuys && act != TradeAction.PlayerSells) return;

                int count = Mathf.Abs(__instance.CountToTransfer);
                if (count <= 0) return;

                float unitPrice = __instance.GetPriceFor(act);
                float totalSilver = unitPrice * count;
                if (totalSilver <= 5f) return;

                MarketCategory cat = MarketCategoryUtility.Classify(sample);
                GameComponent_LivingMarket.Current?.RecordTradeVolume(
                    TradeSession.trader?.Faction,
                    cat,
                    totalSilver,
                    playerSold: act == TradeAction.PlayerSells);
            }
            catch (Exception ex)
            {
                Log.Warning($"[Fair & Living Trade] ResolveTrade skipped safely: {ex.Message}");
            }
        }
        /// <summary>
        /// 5. Dynamic stat-based MarketValue scaling for all Weapons (DPS/AP), Armor (Protection), Bionics, and Art!
        /// </summary>
        public static void Postfix_MarketValue_GetValueUnfinalized(StatRequest req, ref float __result)
        {
            try
            {
                if (__result <= 0f) return;
                if (MarketRevaluationEngine.TryGetDynamicStatMultiplier(req, out float mult, out _))
                {
                    __result *= mult;
                }
            }
            catch (Exception ex)
            {
                Log.Warning($"[Fair & Living Trade] MarketValue Postfix skipped safely: {ex.Message}");
            }
        }

        /// <summary>
        /// 6. Transparent Info Card breakdown under Market Value showing our stat-based valuation multiplier!
        /// </summary>
        public static void Postfix_MarketValue_GetExplanationUnfinalized(StatRequest req, ref string __result)
        {
            try
            {
                if (MarketRevaluationEngine.TryGetDynamicStatMultiplier(req, out float mult, out string reason) && !string.IsNullOrEmpty(reason))
                {
                    __result = (__result ?? string.Empty).TrimEnd() + $"\nFair & Living Trade ({reason}): x{mult:F2}";
                }
            }
            catch (Exception ex)
            {
                Log.Warning($"[Fair & Living Trade] MarketValue Explanation skipped safely: {ex.Message}");
            }
        }
    }

    public static class FairTradeDebugActions
    {
        [DebugAction("Fair & Living Trade", "Log Re-Valued Item Price Table", allowedGameStates = AllowedGameStates.PlayingOnMap)]
        public static void LogPriceTable()
        {
            Log.Message(MarketRevaluationEngine.BuildDebugPriceReport());
            Messages.Message("[Fair & Living Trade] Printed 37-item re-valued MarketValue report to Debug Log!", MessageTypeDefOf.PositiveEvent, historical: false);
        }

        [DebugAction("Fair & Living Trade", "Trigger Random Market Event", allowedGameStates = AllowedGameStates.PlayingOnMap)]
        public static void TriggerMarketEvent()
        {
            var m = GameComponent_LivingMarket.Current;
            if (m == null) return;
            m.TriggerRandomMarketEvent(sendLetter: true);
        }

        [DebugAction("Fair & Living Trade", "Reset All Market Saturation", allowedGameStates = AllowedGameStates.PlayingOnMap)]
        public static void ResetMarkets()
        {
            var m = GameComponent_LivingMarket.Current;
            if (m == null) return;
            m.ResetAllMarketPressures();
            Messages.Message("[Fair & Living Trade] Reset all faction supply & demand pressures to equilibrium.", MessageTypeDefOf.PositiveEvent, historical: false);
        }
    }
}
