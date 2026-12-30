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
            return new DevelopmentLogisticsCheckpoint
            {
                Progress = Progression.CaptureProgress(), Energy = Energy, Health = Health,
                SelfAid = selfAid.Capture("self-aid", now), Transfer = AutoTransferEnabled,
                TransferRemaining = CheckpointNumber.Remaining(nextTransfer, now),
                WRemaining = SupplyCooldown(GrowthSkill.W, now), ERemaining = SupplyCooldown(GrowthSkill.E, now),
                Pending = order == null ? null : new DevelopmentSupplyOrderCheckpoint
                {
                    Slot = order.Slot, Cost = order.Cost, Cooldown = order.Cooldown,
                    Remaining = CheckpointNumber.Remaining(order.Due, now), Landing = order.Landing,
                    Contents = order.Contents.ToArray()
                }
            };
        }

        private DevelopmentLogistics(UnitProgression progression, UnitInventory inventory)
        {
            Progression = progression;
            Inventory = inventory;
        }

        internal static DevelopmentLogistics Restore(DevelopmentLogisticsCheckpoint saved,
            UnitProgression progress, UnitInventory inventory, Func<Vector3, bool> validPoint, int healthEnhancement = 0, DevelopmentEnergyGear gear = default)
        {
            if (saved == null || !CheckpointNumber.Time(saved.Energy) ||
                !CheckpointNumber.Time(saved.TransferRemaining) || saved.TransferRemaining > TransferInterval ||
                (!saved.Transfer && saved.TransferRemaining != 0) ||
                (saved.Transfer && progress.SkillRank(GrowthSkill.Training) < 2) ||
                !CheckpointNumber.Time(saved.WRemaining) || saved.WRemaining > 180 ||
                !CheckpointNumber.Time(saved.ERemaining) || saved.ERemaining > 180 ||
                (saved.WRemaining > 0 && progress.SkillRank(GrowthSkill.W) == 0) ||
                (saved.ERemaining > 0 && progress.SkillRank(GrowthSkill.E) == 0)) return null;

            var state = new DevelopmentLogistics(progress, inventory)
            {
                Energy = saved.Energy, Health = saved.Health, HealthEnhancement = healthEnhancement, energyGear = gear,
                AutoTransferEnabled = saved.Transfer, nextTransfer = saved.TransferRemaining
            };
            if (!CheckpointNumber.Time(saved.Health) || saved.Health > state.MaximumHealth || saved.Energy > state.MaximumEnergy) return null;
            state.selfAid = saved.SelfAid is { maximum: 0, count: 0, remaining: 0, useLockRemaining: 0 }
                ? new SkillRecharge() : saved.SelfAid?.maximum == 1 ? SkillRecharge.FromCheckpoint(saved.SelfAid, 0) : null;
            if (state.selfAid == null) return null;
            state.readyAt[(int)GrowthSkill.W] = saved.WRemaining;
            state.readyAt[(int)GrowthSkill.E] = saved.ERemaining;
            var order = saved.Pending;
            if (order == null) return state;
            if (order.Slot is not (GrowthSkill.W or GrowthSkill.E) || progress.SkillRank(order.Slot) == 0 ||
                state.readyAt[(int)order.Slot] > 0 || order.Cost != (order.Slot == GrowthSkill.W ? 60 : 70) ||
                !CheckpointNumber.Time(order.Remaining) || order.Remaining > SupplyDelay ||
                !double.IsFinite(order.Cooldown) || order.Cooldown < 102 || order.Cooldown > 180 ||
                !validPoint(order.Landing) || order.Contents?.Length != (order.Slot == GrowthSkill.W ? 3 : 2))
                return null;
            var pool = order.Slot == GrowthSkill.W ? FarmPolicy.ApprovedBasicSupplies : FarmPolicy.ApprovedSpecialSupplies;
            if (order.Contents.Any(item => !pool.Any(entry => entry.id == item.Id && entry.quantity == item.Quantity)))
                return null;
            state.pending = new PendingSupply
            {
                Slot = order.Slot, Cost = order.Cost, Cooldown = order.Cooldown,
                Due = order.Remaining, Landing = order.Landing, Contents = order.Contents.ToArray()
            };
            return state;
        }
    }

    internal sealed class DevelopmentLogisticsCheckpoint
    {
        internal ProgressCheckpoint Progress;
        internal double Energy, Health, WRemaining, ERemaining, TransferRemaining;
        internal RechargeCheckpoint SelfAid;
        internal bool Transfer;
        internal DevelopmentSupplyOrderCheckpoint Pending;
    }

    internal sealed class DevelopmentSupplyOrderCheckpoint
    {
        internal GrowthSkill Slot;
        internal int Cost;
        internal double Cooldown, Remaining;
        internal Vector3 Landing;
        internal (string Id, int Quantity)[] Contents;
    }
}
