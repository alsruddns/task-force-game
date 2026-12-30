namespace TaskForce.Rts
{
    internal readonly struct DevelopmentEnergyGear
    {
        internal readonly int Capacity;
        internal readonly double Recovery;

        internal DevelopmentEnergyGear(UnitInventory inventory)
        {
            Capacity = inventory.PassiveCapacity(ItemEffect.EnergyPack);
            Recovery = inventory.Passive(ItemEffect.EnergyPack);
        }
    }

    internal sealed partial class DevelopmentRosterMember
    {
        private static readonly ItemDefinition MedicalKit = InventoryCatalog.FindPickup("gear.medical");
        private double medicalUntil;
        internal double MedicalRemaining => CheckpointNumber.Remaining(medicalUntil, clock);
        internal float EquippedArmorMove => Inventory.At(UnitInventory.ArmorSlot)?.Definition.Armor.MoveStat ?? 0;
        internal float EquippedArmorShield => Inventory.At(UnitInventory.ArmorSlot)?.Definition.Armor.Shield ?? 0;
        internal float NightSightBonus => Inventory.Passive(ItemEffect.NightVision);

        private void SetTrainingInventory(UnitInventory pack)
        {
            if (Inventory != null) Inventory.Changed -= RefreshDevelopmentEquipment;
            Inventory = pack;
            Inventory.Changed += RefreshDevelopmentEquipment;
            RefreshDevelopmentEquipment();
        }

        private void RefreshDevelopmentEquipment()
        {
            var gear = new DevelopmentEnergyGear(Inventory);
            vitals?.ApplyEnergyGear(gear);
            support?.ApplyEnergyGear(gear);
            demolition?.ApplyEnergyGear(gear);
            logistics?.ApplyEnergyGear(gear);
            ApplyNavigationStats();
        }

        internal double MedicalKitCooldown(int slot) =>
            Inventory.At(slot) is { } item && item.Definition.Effect == ItemEffect.Medical
                ? CheckpointNumber.Remaining(item.ReuseReadyAt, clock) : 0;

        private SupplyActionResult UseMedicalGear(ItemInstance item)
        {
            if (Inventory.IsUsing) return SupplyActionResult.Treating;
            if (!CanExerciseRecovery || Health <= 0 || MedicalRemaining > 0 || clock < item.ReuseReadyAt)
                return SupplyActionResult.ItemUnavailable;
            navigation?.Stop();
            medicalUntil = clock + item.Definition.Duration;
            item.ReuseReadyAt = clock + item.Definition.Cooldown;
            return SupplyActionResult.ItemApplied;
        }
    }
}
