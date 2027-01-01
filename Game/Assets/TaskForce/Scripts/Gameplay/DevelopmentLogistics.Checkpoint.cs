using System;
using System.Linq;
using UnityEngine;

namespace TaskForce.Rts
{
    internal sealed partial class DevelopmentLogistics
    {
        internal DevelopmentLogisticsCheckpoint Capture(double now)
        {
            var order = pending;
            var sharing = supplyShare.Capture(now);
            return new DevelopmentLogisticsCheckpoint
            {
                Progress = Progression.CaptureProgress(), Energy = Energy, Health = Health,
                SelfAid = selfAid.Capture("self-aid", now), Transfer = AutoTransferEnabled,
                TransferRemaining = sharing.remaining, TransferInterval = sharing.interval,
                WRemaining = SupplyCooldown(GrowthSkill.W, now), ERemaining = SupplyCooldown(GrowthSkill.E, now),
                RRemaining = SupplyCooldown(GrowthSkill.R, now),
                Pending = order == null ? null : new DevelopmentSupplyOrderCheckpoint
                {
                    Slot = order.Slot, Cost = order.Cost, Cooldown = order.Cooldown,
                    Remaining = CheckpointNumber.Remaining(order.Due, now), Landing = order.Landing,
                    Contents = order.Contents.ToArray(), Quantities = order.Quantities?.ToArray()
                }
            };
        }

        private DevelopmentLogistics(UnitProgression progression, UnitInventory inventory)
        {
            Progression = progression;
            Inventory = inventory;
        }

        internal static DevelopmentLogistics Restore(DevelopmentLogisticsCheckpoint saved,
            UnitProgression progress, UnitInventory inventory, Func<Vector3, bool> validPoint, int healthEnhancement = 0, DevelopmentEnergyGear gear = default, double trainingElapsed = 0, FarmTierPolicy? tiers = null)
        {
            if (saved == null) return null;
            var sharing = new SupplyShareCheckpoint
            {
                enabled = saved.Transfer, remaining = saved.TransferRemaining,
                interval = saved.Transfer && saved.TransferInterval == 0 ? 1 : saved.TransferInterval
            };
            if (!CheckpointNumber.Time(saved.Energy) || !sharing.Valid ||
                (saved.Transfer && progress.SkillRank(GrowthSkill.Training) < SupplyShareRules.RequiredRank) ||
                !CheckpointNumber.Time(saved.WRemaining) || saved.WRemaining > 180 ||
                !CheckpointNumber.Time(saved.ERemaining) || saved.ERemaining > 180 ||
                (saved.WRemaining > 0 && progress.SkillRank(GrowthSkill.W) == 0) ||
                (saved.ERemaining > 0 && progress.SkillRank(GrowthSkill.E) == 0) ||
                !CheckpointNumber.Time(saved.RRemaining) || saved.RRemaining > 300 ||
                (saved.RRemaining > 0 && progress.SkillRank(GrowthSkill.R) == 0)) return null;

            var state = new DevelopmentLogistics(progress, inventory)
            {
                Energy = saved.Energy, Health = saved.Health, HealthEnhancement = healthEnhancement, energyGear = gear,
                supplyShare = SupplyShareTimer.Restore(sharing, 0)
            };
            if (!CheckpointNumber.Time(saved.Health) || saved.Health > state.MaximumHealth || saved.Energy > state.MaximumEnergy) return null;
            state.selfAid = saved.SelfAid is { maximum: 0, count: 0, remaining: 0, useLockRemaining: 0 }
                ? new SkillRecharge() : saved.SelfAid?.maximum == 1 ? SkillRecharge.FromCheckpoint(saved.SelfAid, 0) : null;
            if (state.selfAid == null) return null;
            state.readyAt[(int)GrowthSkill.W] = saved.WRemaining;
            state.readyAt[(int)GrowthSkill.E] = saved.ERemaining;
            state.readyAt[(int)GrowthSkill.R] = saved.RRemaining;
            var order = saved.Pending;
            if (order == null) return state;
            if (!IsSupplySkill(order.Slot) || progress.SkillRank(order.Slot) == 0 ||
                state.readyAt[(int)order.Slot] > 0 || order.Cost != SupplyCost(order.Slot) ||
                !CheckpointNumber.Time(order.Remaining) || order.Remaining > SupplyDelay ||
                !double.IsFinite(order.Cooldown) || !validPoint(order.Landing)) return null;
            var quantities = order.Quantities?.ToArray();
            if (order.Slot == GrowthSkill.R)
            {
                if (order.Cooldown < 204 || order.Cooldown > 300 || order.Contents?.Length != 1 ||
                    order.Contents[0].Quantity != 1 || order.Quantities is { Length: > 0 }) return null;

                string id = order.Contents[0].Id;
                // Pending deliveries have not spent MP or entered cooldown. Omit removed items on continue.
                if (DevelopmentSupplySchedule.IsLegacyGearRequestItem(id, trainingElapsed, tiers)) return state;
                if (!DevelopmentSupplySchedule.AllowsGearRequest(id, trainingElapsed, tiers)) return null;
            }
            else
            {
                var bundles = order.Contents?.Select(item => new LogisticsSupplyBundle
                    { id = item.Id, quantity = item.Quantity }).ToArray();
                if (order.Cooldown < 102 || order.Cooldown > 180 ||
                    !LogisticsSupplyBundle.Valid(order.Slot, bundles, quantities)) return null;
                if (quantities == null || quantities.Length == 0)
                    quantities = LogisticsSupplyBundle.CaptureQuantities(order.Slot);
            }
            // Earlier checkpoints may contain an unspent order for a supplier at zero HP.
            if (state.Health <= 0) return state;
            state.pending = new PendingSupply
            {
                Slot = order.Slot, Cost = order.Cost, Cooldown = order.Cooldown,
                Due = order.Remaining, Landing = order.Landing, Contents = order.Contents.ToArray(),
                Quantities = quantities
            };
            return state;
        }
    }

    [Serializable]
    internal sealed class DevelopmentLogisticsCheckpoint
    {
        internal ProgressCheckpoint Progress;
        internal double Energy, Health, WRemaining, ERemaining, RRemaining, TransferRemaining;
        internal RechargeCheckpoint SelfAid;
        internal bool Transfer;
        [System.Runtime.Serialization.OptionalField] internal double TransferInterval;
        internal DevelopmentSupplyOrderCheckpoint Pending;
    }

    [Serializable]
    internal sealed class DevelopmentSupplyOrderCheckpoint
    {
        internal GrowthSkill Slot;
        internal int Cost;
        internal double Cooldown, Remaining;
        internal Vector3 Landing;
        internal (string Id, int Quantity)[] Contents;
        [System.Runtime.Serialization.OptionalField] internal SupplyBundleQuantities.Entry[] Quantities;
    }
}
