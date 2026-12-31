using System;
using System.Collections.Generic;
using UnityEngine;

namespace TaskForce.Rts
{
    // Explicit development entry point, without a playable role, starting loadout or match UI binding.
    internal sealed partial class DevelopmentLogistics
    {
        private const double TransferInterval = 1, SupplyDelay = ClassSkills.LogisticsSupplyDelay;
        private const float SupplyRange = ClassSkills.LogisticsSupplyRange;
        private readonly double[] readyAt = new double[GrowthInvestment.SkillCount];
        private double nextTransfer;
        private PendingSupply pending;
        private bool delivering;

        internal UnitProgression Progression { get; }
        internal UnitInventory Inventory { get; }
        private static readonly DevelopmentRole RoleDefinition =
            MatchCoreRules.FindPreReleaseRole(DevelopmentRoleCatalog.LogisticsRoleId);
        internal (int? Health, int? Energy, float? Move) ApprovedStats => RoleDefinition.ApprovedStats;
        private DevelopmentEnergyGear energyGear;
        internal double Energy { get; private set; }

        internal void ApplyEnergyGear(DevelopmentEnergyGear gear)
        {
            energyGear = gear;
            Energy = Math.Min(Energy, MaximumEnergy);
        }
        internal int MaximumEnergy => RoleDefinition.TrainingBaseStats.Energy + energyGear.Capacity;
        internal double EnergyRecovery => MatchCoreRules.RecoveryPerSecond + energyGear.Recovery;
        internal Func<int, SupportEnergyQuote> QuoteSupportEnergy { get; set; }
        private SupportEnergyQuote Quote(int cost) => QuoteSupportEnergy?.Invoke(cost) ?? new SupportEnergyQuote(cost);
        // Self aid can consume the discount, so a pending order retains its full reservation.
        internal double SpendableEnergy => Energy - (pending?.Cost ?? 0);
        internal double Health { get; private set; }
        private int HealthEnhancement { get; set; }
        internal void SetHealthEnhancement(int value)
        {
            HealthEnhancement = value;
            Health = Math.Min(Health, MaximumHealth);
        }
        internal void RestoreHealth(double amount)
        {
            Health = Math.Clamp(Health + amount, 0, MaximumHealth);
            if (Health <= 0) CancelSupply();
        }
        internal void RestoreEnergy(double amount) => Energy = Math.Min(MaximumEnergy, Energy + amount);
        internal int MaximumHealth => RoleDefinition.TrainingBaseStats.Health + HealthEnhancement +
            Progression.CapacityBonus(GrowthAttribute.Health);
        internal double HealthRecovery => MatchCoreRules.RecoveryPerSecond +
            Progression.RecoveryBonus(GrowthAttribute.Health);
        private SkillRecharge selfAid = new();
        internal double SelfAidRemaining(double now) => CheckpointNumber.Remaining(selfAid.ReadyAt, now);
        internal bool AutoTransferEnabled { get; private set; }
        internal bool SupplyPending => pending != null;
        internal double SupplyRemaining(double now) => pending == null ? 0 : CheckpointNumber.Remaining(pending.Due, now);
        internal double SupplyCooldown(GrowthSkill slot, double now) =>
            IsSupplySkill(slot) ? CheckpointNumber.Remaining(readyAt[(int)slot], now) : 0;

        internal bool GearRollUnavailable { get; private set; }
        internal string PendingGearId => pending?.Slot == GrowthSkill.R ? pending.Contents[0].Id : null;

        internal static bool IsSupplySkill(GrowthSkill slot) => slot is GrowthSkill.W or GrowthSkill.E or GrowthSkill.R;

        internal static int SupplyCost(GrowthSkill slot) => slot switch
        {
            GrowthSkill.W => 60,
            GrowthSkill.E => 70,
            GrowthSkill.R => 100,
            _ => 0
        };

        internal SkillRankData? SupplyPreview(GrowthSkill slot)
        {
            int rank = Progression.SkillRank(slot);
            if (!IsSupplySkill(slot) || rank is not (> 0 and <= 4)) return null;
            double factor = Progression.SkillRank(GrowthSkill.Training) >= 4 ? ClassSkills.LogisticsTrainedCooldownFactor : 1;
            if (slot == GrowthSkill.R)
                return new SkillRankData(SupplyCost(slot), (300 - (rank - 1) * 20) * factor, range: SupplyRange, delay: SupplyDelay);
            var skill = slot == GrowthSkill.W ? ClassSkills.LogisticsBasicSupply : ClassSkills.LogisticsSpecialSupply;
            return skill.TryGetRank(rank, out var data)
                ? new SkillRankData(data.Energy, data.Cooldown * factor, range: data.Range, delay: data.Delay)
                : null;
        }

        internal void RecoverResources(double seconds, double energyRecoveryBonus = 0)
        {
            if (Health <= 0) return;
            Energy = Math.Min(MaximumEnergy, Energy + seconds * (EnergyRecovery + energyRecoveryBonus));
            Health = Math.Min(MaximumHealth, Health + seconds * HealthRecovery);
        }

        internal void ApplyResolvedHealthLoss(double amount)
        {
            if (!double.IsFinite(amount) || amount <= 0) return;
            RestoreHealth(-amount);
        }

        internal void ApplyHealthInvestment() =>
            Health = Math.Min(MaximumHealth, Health + Progression.AttributeGrowth.healthCapacityPerRank);

        internal Func<double> SupportCooldownFactor { get; set; }

        internal bool TrySelfAid(double now, bool clearsStatus = false, int? healing = null)
        {
            if (!CheckpointNumber.Time(now) || Health <= 0 || (Health >= MaximumHealth && !clearsStatus) ||
                !SkillCatalog.SelfAid.TryRank(Progression, out var aid)) return false;
            var quote = Quote(aid.Energy);
            if (SpendableEnergy < quote.Cost) return false;
            double cooldown = aid.Cooldown * (SupportCooldownFactor?.Invoke() ?? 1d);
            selfAid.Update(now, 1, cooldown);
            if (!selfAid.CanSpend(now)) return false;
            Energy -= quote.Cost;
            selfAid.Spend(now, cooldown);
            quote.Commit();
            Health = Math.Min(MaximumHealth, Health + (healing ?? aid.Healing));
            return true;
        }
        internal (int Stamina, float Move) VeteranBonus => Progression.SkillRank(GrowthSkill.Training) >= 3 ? (20, .1f) : default;

        internal DevelopmentLogistics(UnitProgression progression = null)
        {
            Progression = progression ?? MatchCoreRules.NewProgression();
            Inventory = UnitInventory.CreateDevelopmentLogistics(Progression);
            Energy = RoleDefinition.TrainingBaseStats.Energy;
            Health = MaximumHealth;
        }

        internal bool SetAutoTransfer(bool enabled, double now)
        {
            if (!double.IsFinite(now) || (enabled && Progression.SkillRank(GrowthSkill.Training) < 2)) return false;
            if (AutoTransferEnabled == enabled) return true;
            AutoTransferEnabled = enabled;
            nextTransfer = enabled ? now + TransferInterval : 0;
            return true;
        }

        // The caller supplies eligible allies and their current ordinary world floor.
        internal bool AdvanceAutoTransfer(double now, Vector3 origin, int floor,
            IReadOnlyList<(UnitInventory Inventory, Vector3 Position, int Floor)> allies)
        {
            if (!AutoTransferEnabled || !double.IsFinite(now) || now < nextTransfer) return false;
            nextTransfer = now + TransferInterval;
            if (Inventory.ReserveCount <= 3 || Inventory.IsUsing) return false;

            UnitInventory recipient = null;
            int lowestCount = 5;
            bool tied = false;
            foreach (var ally in allies)
            {
                var inventory = ally.Inventory;
                if (inventory == null || inventory == Inventory || !inventory.HasEquipmentSlots || inventory.IsUsing ||
                    ally.Floor != floor || !UnitInventory.InTransferRange(origin, ally.Position)) continue;
                int count = inventory.StoredSupplyCount;
                if (count >= 5 || count > lowestCount) continue;
                if (count == lowestCount)
                {
                    tied |= inventory != recipient;
                    continue;
                }
                recipient = inventory;
                lowestCount = count;
                tied = false;
            }

            // No tie-breaker is approved. Retry on the next interval if a unique recipient is available.
            return !tied && recipient != null && Inventory.TransferTo(recipient, UnitInventory.ReserveSlot, 1);
        }

        private sealed class PendingSupply
        {
            internal GrowthSkill Slot;
            internal int Cost;
            internal double Cooldown, Due;
            internal Vector3 Landing;
            internal (string Id, int Quantity)[] Contents;
            internal SupplyBundleQuantities.Entry[] Quantities;
        }

        internal bool TryScheduleSupply(GrowthSkill slot, Vector3 origin, Vector3 requested, double now,
            Func<Vector3, Vector3?> resolveLanding, System.Random random, string gearId = null, double trainingElapsed = 0,
            DevelopmentGearGroup? gearGroup = null, Func<string, bool> capped = null, FarmTierPolicy? tiers = null)
        {
            GearRollUnavailable = false;
            if (!IsSupplySkill(slot) || Health <= 0 || pending != null || delivering ||
                !double.IsFinite(now) || now < readyAt[(int)slot] ||
                !CheckpointNumber.Vector(origin) || !CheckpointNumber.Vector(requested) ||
                (origin - requested).sqrMagnitude > SupplyRange * SupplyRange) return false;

            if (SupplyPreview(slot) is not SkillRankData skill || Energy < Quote(skill.Energy).Cost ||
                (slot == GrowthSkill.R && (gearGroup is DevelopmentGearGroup group
                    ? !DevelopmentSupplySchedule.IsGearRequestGroup(group)
                    : !DevelopmentSupplySchedule.AllowsGearRequest(gearId, trainingElapsed, tiers) || capped?.Invoke(gearId) == true))) return false;
            Vector3? landing = resolveLanding(requested);
            if (!landing.HasValue || !CheckpointNumber.Vector(landing.Value)) return false;
            if (slot == GrowthSkill.R && gearGroup.HasValue)
            {
                gearId = DevelopmentSupplySchedule.RollGearRequest(gearGroup.Value, trainingElapsed, random, capped, tiers);
                if (gearId == null)
                {
                    GearRollUnavailable = true;
                    return false;
                }
            }
            SupplyBundleQuantities.Entry[] quantities = null;
            var contents = slot == GrowthSkill.R ? new[] { (Id: gearId, Quantity: 1) } :
                Array.ConvertAll(LogisticsSupplyBundle.Roll(slot, random, out quantities), item => (item.id, item.quantity));
            pending = new PendingSupply { Slot = slot, Cost = skill.Energy, Cooldown = skill.Cooldown, Due = now + skill.Delay,
                Landing = landing.Value, Contents = contents, Quantities = quantities };
            return true;
        }

        internal void CancelSupply() => pending = null;

        // The caller validates the destination again and accepts the whole payload as one operation.
        internal bool AdvanceSupply(double now, Func<Vector3, IReadOnlyList<(string Id, int Quantity)>, bool> deliver)
        {
            var order = pending;
            if (order == null || !double.IsFinite(now) || now < order.Due) return false;
            pending = null;
            delivering = true;
            try
            {
                var quote = Quote(order.Cost);
                if (Energy < quote.Cost || !deliver(order.Landing, order.Contents)) return false;
                Energy -= quote.Cost;
                quote.Commit();
                readyAt[(int)order.Slot] = now + order.Cooldown * (SupportCooldownFactor?.Invoke() ?? 1d);
                return true;
            }
            finally { delivering = false; }
        }
    }
}