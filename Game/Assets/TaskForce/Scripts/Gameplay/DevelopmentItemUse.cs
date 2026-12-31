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

        internal bool DevelopmentManualItemPending => IsUsing && automaticRecoveryPending == RecoveryItem.None;

        internal bool BeginDevelopmentAutomaticRecovery(double now, RecoveryItem eligible, System.Func<ItemDefinition, bool> canUse)
        {
            if (IsUsing) return false;
            eligible &= ~suppressedRecovery;
            foreach (var item in AutomaticRecoveryItems.Options)
            {
                if ((eligible & item) == 0) continue;
                for (int slot = 0; slot < generalCount; slot++)
                {
                    if (AutomaticRecoveryItems.Classify(At(slot)?.Definition) != item ||
                        BeginDevelopmentUse(slot, now, canUse) != SupplyActionResult.Treating) continue;
                    automaticRecoveryPending = item;
                    return true;
                }
            }
            return false;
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
        internal AutomaticRecoveryItems RecoveryOptions { get; private set; }
        internal AutomaticPickupPreference AutomaticPickup { get; set; }
        private double nextRecoveryScan;

        internal void ChangeDevelopmentRecoveryOption(RecoveryItem item, bool threshold)
        {
            var settings = RecoveryOptions;
            settings.ChangeOption(item, threshold);
            RecoveryOptions = settings;
            Inventory.CancelAutomaticRecovery(item);
            Inventory.ResetRecoverySuppression(item);
        }

        internal void CopyDevelopmentRecoveryOptions(AutomaticRecoveryItems settings)
        {
            foreach (var item in AutomaticRecoveryItems.Options)
            {
                if (RecoveryOptions.Threshold(item) == settings.Threshold(item) &&
                    ((RecoveryOptions.enabled ^ settings.enabled) & item) == 0) continue;
                Inventory.CancelAutomaticRecovery(item);
                Inventory.ResetRecoverySuppression(item);
            }
            RecoveryOptions = settings;
        }

        internal void AdvanceDevelopmentAutomaticRecovery(bool available)
        {
            if (RecoveryOptions.enabled == RecoveryItem.None || clock < nextRecoveryScan) return;
            nextRecoveryScan = clock + .2;
            var eligible = RecoveryItem.None;
            foreach (var item in AutomaticRecoveryItems.Options)
            {
                if ((RecoveryOptions.enabled & item) == 0) continue;
                var (current, maximum) = item switch
                {
                    RecoveryItem.Hp => (Health, (double)MaximumHealth),
                    RecoveryItem.Mp => (Energy, (double)MaximumEnergy),
                    _ => ((double)Stamina, (double)StaminaCapacity)
                };
                if (AutomaticRecoveryItems.Reached(current, maximum, RecoveryOptions.Threshold(item))) eligible |= item;
                else Inventory.ResetRecoverySuppression(item);
            }
            if (available && eligible != RecoveryItem.None &&
                Inventory.BeginDevelopmentAutomaticRecovery(clock, eligible, CanApplyDevelopmentItem))
                ItemUseResult = SupplyActionResult.Treating;
        }

        internal SupplyActionResult BeginDevelopmentItem(int slot)
        {
            if (DevelopmentActionLocked) return SupplyActionResult.ActionBlocked;
            var item = (uint)slot < Inventory.Capacity ? Inventory.At(slot) : null;
            if (Inventory.AutomaticRecoveryPending != RecoveryItem.None &&
                (UnitInventory.IsDevelopmentConsumable(item?.Definition) && CanApplyDevelopmentItem(item.Definition) ||
                 item?.Definition.Effect == ItemEffect.Medical && CanExerciseRecovery && Health > 0 &&
                 MedicalRemaining <= 0 && clock >= item.ReuseReadyAt))
                Inventory.CancelAutomaticRecovery();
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

        internal bool CanApplyDevelopmentItem(ItemDefinition definition)
        {
            if (Health <= 0) return false;
            if (definition.Kind == ItemKind.Treatment)
                return developmentInjuries.CanTreat(InjuryTreatment.FirstAidItem) ||
                    ((CanExerciseRecovery || UsesBasicResources) && definition.TreatmentHealing > 0 && Health < MaximumHealth);
            if (definition.Kind == ItemKind.InfectionCure)
                return developmentInjuries.CanTreat(InjuryTreatment.InfectionCure);
            return definition.Effect switch
            {
                ItemEffect.Energy => (CanExerciseRecovery || UsesBasicResources) && Energy < MaximumEnergy,
                ItemEffect.Stamina => navigation?.CanRestoreStamina == true,
                ItemEffect.HealthUp => CanExerciseRecovery || UsesBasicResources,
                ItemEffect.Mobility => Member.RoleId != ClassSkills.Rifleman || DevelopmentMedicMovement.Remaining <= 0,
                _ => false
            };
        }

        internal bool ApplyDevelopmentItem(ItemDefinition definition)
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
                    if (UsesBasicResources) legacyHealth = Health;
                    healthUntil = clock + definition.Duration;
                    SetHealthEnhancement((int)definition.Magnitude);
                    break;
                case ItemEffect.Mobility: mobilityUntil = clock + definition.Duration; break;
                default: return false;
            }
            return true;
        }

        internal void FillStartingResources()
        {
            if (Health < MaximumHealth) RestoreDevelopmentHealth(MaximumHealth - Health);
            if (Energy < MaximumEnergy) RestoreDevelopmentEnergy(MaximumEnergy - Energy);
        }

        private void RestoreDevelopmentHealth(double amount)
        {
            if (UsesBasicResources) legacyHealth = System.Math.Clamp(Health + amount, 0, MaximumHealth);
            vitals?.RestoreHealth(amount);
            support?.RestoreHealth(amount);
            demolition?.RestoreHealth(amount);
            logistics?.RestoreHealth(amount);
        }

        private void RestoreDevelopmentEnergy(double amount)
        {
            if (UsesBasicResources) legacyEnergy = System.Math.Clamp(Energy + amount, 0, MaximumEnergy);
            vitals?.RestoreEnergy(amount);
            support?.RestoreEnergy(amount);
            demolition?.RestoreEnergy(amount);
            logistics?.RestoreEnergy(amount);
        }

        private void SetHealthEnhancement(int value)
        {
            value += TraitHealthCapacity;
            vitals?.SetHealthEnhancement(value);
            support?.SetHealthEnhancement(value);
            demolition?.SetHealthEnhancement(value);
            logistics?.SetHealthEnhancement(value);
            if (UsesBasicResources && legacyHealth.HasValue)
                legacyHealth = System.Math.Min(legacyHealth.Value, MaximumHealth);
        }
    }
}
