using System;
using System.Collections.Generic;
using System.Reflection;
using HarmonyLib;
using RimWorld;
using UnityEngine;
using Verse;
using Verse.Sound;

namespace GymExpansion
{
    /// <summary>
    /// Zero-dependency compatibility &amp; commercial gym integration for Hospitality (Orion.Hospitality / 1.6-1.7 forks).
    /// Visiting guests autonomously work out or recover in your colony gym (within their allowed guest area)
    /// and pay a silver Gym Pass fee directly from their silver inventory based on equipment tech tier
    /// and gym room impressiveness—boosting guest satisfaction and turning your gym into a profitable resort club!
    /// </summary>
    public static class HospitalityCompat
    {
        public static bool IsHospitalityActive { get; private set; }

        private static Type compGuestType;
        private static MethodInfo isGuestMethod;
        private static readonly Dictionary<int, int> lastPaidDayByPawnId = new Dictionary<int, int>();

        public static void Initialize()
        {
            try
            {
                compGuestType = AccessTools.TypeByName("Hospitality.CompGuest");
                Type guestUtilType = AccessTools.TypeByName("Hospitality.Utilities.GuestUtility")
                                  ?? AccessTools.TypeByName("Hospitality.GuestUtility");
                if (guestUtilType != null)
                {
                    isGuestMethod = AccessTools.Method(guestUtilType, "IsGuest", new[] { typeof(Pawn), typeof(bool) })
                                 ?? AccessTools.Method(guestUtilType, "IsGuest", new[] { typeof(Pawn) });
                }

                IsHospitalityActive = compGuestType != null || isGuestMethod != null;
                if (IsHospitalityActive)
                {
                    Log.Message("[Gym Expansion] Hospitality detected — Visiting Guest Gym Pass silver fees & commercial gym resort synergy ENABLED!");
                }
            }
            catch (Exception ex)
            {
                IsHospitalityActive = false;
                Log.Warning($"[Gym Expansion] Optional Hospitality integration skipped: {ex.Message}");
            }
        }

        /// <summary>
        /// True when the pawn is a friendly visiting guest (Hospitality guest or non-hostile visitor)
        /// who does not belong to the player's colony.
        /// </summary>
        public static bool IsVisitingGuest(Pawn pawn)
        {
            if (pawn == null || pawn.Dead || pawn.Downed || !pawn.RaceProps.Humanlike) return false;
            if (pawn.IsColonist || pawn.IsPrisoner || pawn.IsSlave) return false;
            if (pawn.Faction == null || pawn.Faction.IsPlayer || pawn.HostileTo(Faction.OfPlayer)) return false;

            if (IsHospitalityActive)
            {
                try
                {
                    if (isGuestMethod != null)
                    {
                        var parms = isGuestMethod.GetParameters();
                        object res = parms.Length == 2
                            ? isGuestMethod.Invoke(null, new object[] { pawn, false })
                            : isGuestMethod.Invoke(null, new object[] { pawn });
                        if (res is bool b) return b;
                    }
                    if (compGuestType != null && pawn.AllComps != null)
                    {
                        for (int i = 0; i < pawn.AllComps.Count; i++)
                        {
                            if (pawn.AllComps[i] != null && compGuestType.IsInstanceOfType(pawn.AllComps[i]))
                                return true;
                        }
                    }
                }
                catch { }
            }

            // Friendly non-hostile visitors on player map also qualify cleanly!
            return pawn.Map != null && pawn.Map.IsPlayerHome;
        }

        public static bool HasPaidToday(Pawn guest)
        {
            if (guest == null) return false;
            int today = GenDate.DaysPassed;
            return lastPaidDayByPawnId.TryGetValue(guest.thingIDNumber, out int paidDay) && paidDay == today;
        }

        public static int GetGuestSilverCount(Pawn guest)
        {
            if (guest?.inventory?.innerContainer == null) return 0;
            int total = 0;
            var items = guest.inventory.innerContainer;
            for (int i = 0; i < items.Count; i++)
            {
                if (items[i]?.def == ThingDefOf.Silver)
                    total += items[i].stackCount;
            }
            return total;
        }

        public static int CalculateGymPassFee(CompGymEquipment eq, Room room)
        {
            int baseFee = Mathf.RoundToInt(GymExpansionMod.Settings?.guestGymPassFee ?? 10f);
            if (baseFee <= 0 || eq == null) return 0;

            float tierMult = 1.0f;
            switch (eq.Props.animKind)
            {
                case GymAnimKind.CalisthenicsSpot:
                    tierMult = 0.50f;
                    break;
                case GymAnimKind.AtlasStone:
                case GymAnimKind.LogPress:
                case GymAnimKind.TimberPullUp:
                case GymAnimKind.BurlapSandbag:
                    tierMult = 0.75f;
                    break;
                case GymAnimKind.GravityChamber:
                case GymAnimKind.CryoRecoveryPod:
                    tierMult = 2.00f;
                    break;
                case GymAnimKind.Sauna:
                case GymAnimKind.IceBath:
                    tierMult = 1.25f;
                    break;
            }

            float roomMult = 1.0f;
            if (room != null && !room.PsychologicallyOutdoors)
            {
                float imp = room.GetStat(RoomStatDefOf.Impressiveness);
                if (imp >= 120f) roomMult = 1.50f;      // Luxury Resort Gym
                else if (imp >= 65f) roomMult = 1.25f;  // Impressive Gym
            }

            return Mathf.Max(1, Mathf.RoundToInt(baseFee * tierMult * roomMult));
        }

        public static bool CanGuestUseAndAfford(Pawn guest, CompGymEquipment eq, Thing building)
        {
            if (!(GymExpansionMod.Settings?.allowGuestGymUse ?? true)) return false;
            if (guest == null || eq == null || building == null) return false;

            // If they already bought a Day Pass today, let them enjoy the gym freely for the rest of the day!
            if (HasPaidToday(guest)) return true;

            int fee = CalculateGymPassFee(eq, building.GetRoom());
            if (fee <= 0) return true;

            // Must carry at least 1 silver if a fee is set (prevents broke pawns from freeloading paid stations)
            return GetGuestSilverCount(guest) > 0;
        }

        /// <summary>
        /// Charges a visiting guest their daily Gym Pass silver fee upon completing a real workout or recovery session!
        /// Deducts directly from their silver inventory and drops unforbidden silver coins right beside the station.
        /// </summary>
        public static void TryChargeGuestGymFee(Pawn guest, Thing stationThing, CompGymEquipment eq, int ticksSpent)
        {
            if (guest == null || stationThing == null || eq == null || guest.Map == null) return;
            if (!(GymExpansionMod.Settings?.allowGuestGymUse ?? true)) return;
            if (!IsVisitingGuest(guest)) return;
            if (ticksSpent < 450) return; // Require at least ~7.5s of genuine workout/recovery (anti-cancel exploit)
            if (HasPaidToday(guest)) return;

            int fee = CalculateGymPassFee(eq, stationThing.GetRoom());
            if (fee <= 0) return;

            int available = GetGuestSilverCount(guest);
            if (available <= 0) return;

            int toPay = Math.Min(fee, available);
            int remaining = toPay;

            var inv = guest.inventory?.innerContainer;
            if (inv == null) return;

            for (int i = inv.Count - 1; i >= 0 && remaining > 0; i--)
            {
                Thing item = inv[i];
                if (item == null || item.def != ThingDefOf.Silver) continue;
                int take = Math.Min(remaining, item.stackCount);
                Thing split = item.SplitOff(take);
                if (split != null)
                {
                    if (GenPlace.TryPlaceThing(split, stationThing.Position, guest.Map, ThingPlaceMode.Near))
                    {
                        split.SetForbidden(false, warnOnFail: false);
                    }
                    else
                    {
                        split.Destroy();
                    }
                }
                remaining -= take;
            }

            int paid = toPay - remaining;
            if (paid <= 0) return;

            // Mark Day Pass paid for today (cleanly cap dictionary size over multi-year colonies)
            if (lastPaidDayByPawnId.Count > 256) lastPaidDayByPawnId.Clear();
            lastPaidDayByPawnId[guest.thingIDNumber] = GenDate.DaysPassed;

            // Golden floating payment feedback & subtle coin sound!
            MoteMaker.ThrowText(
                stationThing.DrawPos + new Vector3(0f, 0f, 0.35f),
                guest.Map,
                "GymExp_GuestPaidMote".Translate(paid),
                new Color(1.00f, 0.88f, 0.34f),
                4.0f);

            if (ThingDefOf.Silver?.soundDrop != null)
            {
                ThingDefOf.Silver.soundDrop.PlayOneShot(new TargetInfo(stationThing.Position, guest.Map));
            }
        }
    }
}
