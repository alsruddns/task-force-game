using System.Collections.Generic;
using UnityEngine;

namespace TaskForce.Rts
{
    public sealed partial class Combatant
    {
        private readonly Dictionary<ItemEffect, (double Until, float Value, double Duration)> itemBuffs = new();
        private ItemInstance PrimaryItem => squadMember?.Inventory?.At(UnitInventory.PrimarySlot);
        private PartStats? MountedPart(PartClass part) => PrimaryItem?.Attached(part)?.Definition.Part;
        internal float Passive(ItemEffect effect) => squadMember?.Inventory?.Passive(effect) ?? 0;

        internal (double Multiplier, double Additive) NearbyMonsterStrengthStatModifier =>
            (1d + (encounter?.NearbyMonsterAuraFor(this).EffectStrengthBonus ?? 0), 0);

        internal (double Multiplier, double Additive) ReadGameStatModifiers(GameDamageClassification definition)
        {
            var typed = GameStatModifierRegistry.Approved.Resolve(definition, squadMember?.Inventory, traits);
            if (definition.Type is null or GameDamageType.None) return typed;
            var aura = NearbyMonsterStrengthStatModifier;
            return (typed.Multiplier * aura.Multiplier, typed.Additive + aura.Additive);
        }

        // Read-only character stat. Resolve from the first carried passive so duplicate items do not stack.
        internal (double Percent, double Multiplier) CarriedAttackStatModifier
        {
            get
            {
                double percent = Passive(ItemEffect.EnhancementModule);
                return (percent, 1d + percent / 100d);
            }
        }

        internal EquipmentDesignValues? EquippedCatalogStats => squadMember?.Inventory?.DisplayEquipment?.Definition.CatalogStats;

        // Character-sheet points from the mounted F7 catalog item and the current optic.
        internal double EquipmentCriticalStatPoints => (EquippedCatalogStats?.ApprovedCriticalPoints ?? 0) +
            System.Math.Round((MountedPart(PartClass.Optic)?.Critical ?? 0) * 100d, 4);

        private float Buff(ItemEffect effect) => itemBuffs.TryGetValue(effect, out var buff) ? buff.Value : 0;
        internal double SkillCooldownFactorAt(double now) =>
            GrowthInvestment.SkillCooldownFactor(AttributeRank(GrowthAttribute.Mastery), Passive(ItemEffect.Communications),
                RadioNetworkReductionAt(now), ActiveLeaderAura.CooldownReduction,
                squadMember?.Inventory?.CatalogPassives.CooldownReduction ?? 0);
        // This subtotal belongs to the character sheet. The leader aura has its own display.
        internal (long Capacity, int Bonus) CartridgeCapacityStat
        {
            get
            {
                var equipped = squadMember?.Inventory?.ItemForInventoryUi(UnitInventory.PrimarySlot);
                if (encounter?.IsolatedRoleRoster != true || traits?.Equipped(CommonTrait.CartridgeCapacity) != true ||
                    equipped == null || !ApprovedEquipmentCatalog.TryGet(equipped.Definition.Id, out var entry))
                    return default;
                int bonus = ApprovedCommonTraits.CartridgeCapacityStat(entry.Category);
                return (InventoryDisplayCapacity + (long)bonus, bonus);
            }
        }

        private int InventoryDisplayCapacity
        {
            get
            {
                var catalog = squadMember?.Inventory?.DisplayEquipment?.Definition;
                return catalog?.CatalogStats?.Quantity ?? catalog?.CatalogReview?.Capacity ?? GameMagazineCapacity;
            }
        }

        internal int GameMagazineCapacity => PrimaryItem?.MagazineCapacity ?? 0;
        internal double ArmorTemporaryShield => TemporaryShieldAt(Time.timeAsDouble);
        internal double TemporaryShield => ArmorTemporaryShield + PlasmaShieldAt(Time.timeAsDouble);
        private double TemporaryShieldAt(double now)
        {
            var item = squadMember?.Inventory?.At(UnitInventory.ArmorSlot);
            return item != null && now < item.ShieldExpiresAt ? item.ShieldRemaining : 0;
        }

        internal bool ActivateTemporaryShield(double now)
        {
            var item = squadMember?.Inventory?.At(UnitInventory.ArmorSlot);
            if (!Alive || ActionBlocked || item?.Definition.HasTemporaryShield != true || now < item.ShieldReadyAt) return false;
            item.ShieldReadyAt = now + InventoryCatalog.TemporaryShieldCooldown;
            item.ShieldExpiresAt = now + InventoryCatalog.TemporaryShieldDuration;
            item.ShieldRemaining = InventoryCatalog.TemporaryShieldAmount;
            HealthChanged?.Invoke();
            return true;
        }

        internal bool TryActivateShockGuard(double now)
        {
            var item = squadMember?.Inventory?.At(UnitInventory.ArmorSlot);
            var floors = encounter?.PlacementFloors;
            var center = transform.position;
            if (!CanReceiveMatchEffects || ActionBlocked || item?.Definition.HasShockGuardEffect != true ||
                now < item.ReuseReadyAt || floors == null || !floors.TryResolveAreaFloor(center, out int floor)) return false;

            ApplyMonsterAreaStun(center, floor, InventoryCatalog.ShockGuardRadius, InventoryCatalog.ShockGuardDuration, now);
            item.ReuseReadyAt = now + item.Definition.Cooldown;
            return true;
        }

        private void SpendProtection(double amount)
        {
            double now = Time.timeAsDouble;
            double plasma = System.Math.Min(PlasmaShieldAt(now), amount);
            plasmaShield -= plasma;
            amount -= plasma;
            double temporary = System.Math.Min(TemporaryShieldAt(now), amount);
            if (temporary > 0) squadMember.Inventory.At(UnitInventory.ArmorSlot).ShieldRemaining -= temporary;
            shield.Reduce(amount - temporary, now);
        }

        private float MedicalKitRecoveryAt(double now) =>
            itemBuffs.TryGetValue(ItemEffect.Medical, out var buff) && now < buff.Until ? buff.Value : 0;

        private double MedicalKitRecoveryDuring(double start, double end)
        {
            if (!itemBuffs.TryGetValue(ItemEffect.Medical, out var buff)) return 0;
            return new SupportEffectWindow(buff.Until)
                .RecoveryDuring(start, end, buff.Duration, buff.Value);
        }

        internal (float Bonus, double Remaining) ReadItemEffect(ItemEffect effect, double now) =>
            itemBuffs.TryGetValue(effect, out var buff) && now < buff.Until
                ? (buff.Value, CheckpointNumber.Remaining(buff.Until, now)) : default;

        internal double MedicalKitRemainingAt(double now) =>
            itemBuffs.TryGetValue(ItemEffect.Medical, out var buff) ? CheckpointNumber.Remaining(buff.Until, now) : 0;

        internal bool CanReuseContent(ItemInstance item, double now) =>
            Alive && !ActionBlocked && item.Definition.Effect == ItemEffect.Medical &&
            now >= item.ReuseReadyAt && MedicalKitRecoveryAt(now) == 0;

        internal bool TryUseReusableContent(ItemInstance item, double now)
        {
            if (!CanReuseContent(item, now)) return false;
            itemBuffs[ItemEffect.Medical] = (now + item.Definition.Duration, item.Definition.Magnitude, item.Definition.Duration);
            item.ReuseReadyAt = now + item.Definition.Cooldown;
            return true;
        }

        internal bool CanUseContent(ItemDefinition item)
        {
            if (!Alive || ActionBlocked) return false;
            return item.Effect switch
            {
                ItemEffect.Energy => Energy < MaximumEnergy,
                ItemEffect.Stamina => navigation != null && navigation.CanRestoreStamina,
                ItemEffect.HealthUp or ItemEffect.Mobility => true,
                ItemEffect.Guard => !itemBuffs.ContainsKey(item.Effect),
                _ => false
            };
        }

        internal bool ApplyContent(ItemDefinition item, double now)
        {
            if (!CanUseContent(item)) return false;
            switch (item.Effect)
            {
                case ItemEffect.Energy:
                    double previous = Energy;
                    Energy = System.Math.Min(MaximumEnergy, Energy + item.Magnitude);
                    encounter.Statistics?.Support(squadMember, squadMember, mp: Energy - previous);
                    break;
                case ItemEffect.Stamina:
                    navigation.RestoreStamina(item.Magnitude);
                    break;
                default:
                    itemBuffs[item.Effect] = (now + item.Duration, item.Magnitude, 0);
                    break;
            }
            RefreshInventoryWalkSpeed();
            return true;
        }

        internal void AdvanceItemEffects(double now, double? recoveryStart = null)
        {
            bool changed = Expire(ItemEffect.HealthUp, now) | Expire(ItemEffect.Mobility, now) | Expire(ItemEffect.Guard, now);
            // Keep the kit effect until recovery has accounted for the final partial interval.
            if (Expire(ItemEffect.Medical, recoveryStart ?? now) | changed) RefreshInventoryWalkSpeed();

            bool Expire(ItemEffect effect, double at) => itemBuffs.TryGetValue(effect, out var buff) &&
                at >= buff.Until && itemBuffs.Remove(effect);
        }
    }
}
