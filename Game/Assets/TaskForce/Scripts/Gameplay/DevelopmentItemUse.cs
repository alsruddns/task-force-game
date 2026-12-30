namespace TaskForce.Rts
{
    internal sealed partial class UnitInventory
    {
        internal static bool IsDevelopmentConsumable(ItemDefinition item) =>
            item != null && (item.Kind is ItemKind.Treatment or ItemKind.InfectionCure ||
                (item.Kind == ItemKind.Active && !item.Reusable &&
                    item.Effect is ItemEffect.Energy or ItemEffect.Stamina or ItemEffect.HealthUp or ItemEffect.Mobility));

        internal SupplyActionResult BeginDevelopmentUse(int slot, double now, System.Func<ItemDefinition, bool> eligible)
        {
            if (IsUsing) return SupplyActionResult.Treating;
            var item = (uint)slot < generalCount ? At(slot) : null;
            if (item == null) return SupplyActionResult.EmptyInventorySlot;
            return IsDevelopmentConsumable(item.Definition) && eligible(item.Definition)
                ? BeginUse(slot, item.Definition.UseTime, now) : SupplyActionResult.ItemUnavailable;
        }

        internal SupplyActionResult FinishDevelopmentUse(double now, System.Func<ItemDefinition, bool> apply)
        {
            if (!TryFinishUse(now, out int slot)) return SupplyActionResult.Treating;
            var item = At(slot);
            bool applied = IsDevelopmentConsumable(item?.Definition) && apply(item.Definition);
            if (applied) RemoveFrom(slot, item);
            Changed?.Invoke();
            return applied ? SupplyActionResult.ItemApplied : SupplyActionResult.ItemUnavailable;
        }
    }

    internal sealed partial class DevelopmentRosterMember
    {
        private static readonly ItemDefinition HealthEnhancer = InventoryCatalog.FindPickup("health-up");
        private static readonly ItemDefinition MobilityEnhancer = InventoryCatalog.FindPickup("mobility-up");
        private double healthUntil, mobilityUntil;
        internal double HealthEnhancementRemaining => CheckpointNumber.Remaining(healthUntil, clock);
        internal double MobilityEnhancementRemaining => CheckpointNumber.Remaining(mobilityUntil, clock);
        internal SupplyActionResult? ItemUseResult { get; private set; }

        internal SupplyActionResult BeginDevelopmentItem(int slot)
        {
            if (DevelopmentActionLocked) return SupplyActionResult.ActionBlocked;
            var item = (uint)slot < Inventory.Capacity ? Inventory.At(slot) : null;
            var result = item?.Definition.Effect == ItemEffect.Medical
                ? UseMedicalGear(item) : Inventory.BeginDevelopmentUse(slot, clock, CanApplyDevelopmentItem);
            if (result == SupplyActionResult.Treating) navigation?.Stop();
            ItemUseResult = result;
            return result;
        }

        internal bool CancelDevelopmentItem()
        {
            if (!Inventory.CancelUse()) return false;
            ItemUseResult = null;
            return true;
        }

        private bool CanApplyDevelopmentItem(ItemDefinition definition)
        {
            if (Health <= 0) return false;
            if (definition.Kind == ItemKind.Treatment)
                return developmentInjuries.CanTreat(InjuryTreatment.FirstAidItem) ||
                    (CanExerciseRecovery && definition.TreatmentHealing > 0 && Health < MaximumHealth);
            if (definition.Kind == ItemKind.InfectionCure)
                return developmentInjuries.CanTreat(InjuryTreatment.InfectionCure);
            return definition.Effect switch
            {
                ItemEffect.Energy => CanExerciseRecovery && Energy < MaximumEnergy,
                ItemEffect.Stamina => navigation?.CanRestoreStamina == true,
                ItemEffect.HealthUp => CanExerciseRecovery || HasLegacySupportResources,
                ItemEffect.Mobility => Member.RoleId != ClassSkills.Rifleman || DevelopmentMedicMovement.Remaining <= 0,
                _ => false
            };
        }

        private bool ApplyDevelopmentItem(ItemDefinition definition)
        {
            if (!CanApplyDevelopmentItem(definition)) return false;
            if (definition.Kind == ItemKind.Treatment)
            {
                developmentInjuries.Treat(InjuryTreatment.FirstAidItem);
                RestoreDevelopmentHealth(definition.TreatmentHealing);
                return true;
            }
            if (definition.Kind == ItemKind.InfectionCure)
                return developmentInjuries.Treat(InjuryTreatment.InfectionCure);
            switch (definition.Effect)
            {
                case ItemEffect.Energy: RestoreDevelopmentEnergy(definition.Magnitude); break;
                case ItemEffect.Stamina: navigation.RestoreStamina(definition.Magnitude); break;
                case ItemEffect.HealthUp:
                    if (HasLegacySupportResources) legacyHealth = Health;
                    healthUntil = clock + definition.Duration;
                    SetHealthEnhancement((int)definition.Magnitude);
                    break;
                case ItemEffect.Mobility: mobilityUntil = clock + definition.Duration; break;
                default: return false;
            }
            return true;
        }

        private void RestoreDevelopmentHealth(double amount)
        {
            if (HasLegacySupportResources) legacyHealth = System.Math.Clamp(Health + amount, 0, MaximumHealth);
            vitals?.RestoreHealth(amount);
            support?.RestoreHealth(amount);
            demolition?.RestoreHealth(amount);
            logistics?.RestoreHealth(amount);
        }

        private void RestoreDevelopmentEnergy(double amount)
        {
            if (HasLegacySupportResources) legacyEnergy = System.Math.Clamp(Energy + amount, 0, MaximumEnergy);
            vitals?.RestoreEnergy(amount);
            support?.RestoreEnergy(amount);
            demolition?.RestoreEnergy(amount);
            logistics?.RestoreEnergy(amount);
        }

        private void SetHealthEnhancement(int value)
        {
            vitals?.SetHealthEnhancement(value);
            support?.SetHealthEnhancement(value);
            demolition?.SetHealthEnhancement(value);
            logistics?.SetHealthEnhancement(value);
            if (HasLegacySupportResources && legacyHealth.HasValue)
                legacyHealth = System.Math.Min(legacyHealth.Value, MaximumHealth);
        }
    }
}
