namespace TaskForce.Rts
{
    internal readonly struct DevelopmentEnergyGear
    {
        internal readonly int Capacity;
        internal readonly double Recovery;

        internal DevelopmentEnergyGear(UnitInventory inventory, int traitCapacity = 0, double traitRecovery = 0)
        {
            var gear = inventory.EnergyPackBonuses;
            Capacity = gear.Capacity + traitCapacity;
            Recovery = gear.Recovery + traitRecovery;
        }
    }

    internal sealed partial class DevelopmentRosterMember
    {
        private static readonly ItemDefinition MedicalKit = InventoryCatalog.FindPickup("gear.medical");
        private SupportEffectWindow medicalWindow;
        private RecoveryTuning medicalRecoveryTuning;
        private CombatShield armorShield;
        private bool startingArmorPending = true;

        internal void IssueDevelopmentStartingEquipment(ItemDefinition definition)
        {
            if (Design == null || !startingArmorPending) return;
            startingArmorPending = false;
            if (DevelopmentStartingItemDefinition(Design.ApprovedStartingItem.CatalogId) is { } starter)
                Inventory.RecordDevelopmentStartingItem(new ItemInstance(starter));
            if (Inventory.At(UnitInventory.ArmorSlot) == null && Inventory.TryEquip(new ItemInstance(definition), out _))
                armorShield.Reset(EquippedArmorShield - ShieldCapacityBonus);
            RefreshDevelopmentEquipment();
        }
        private ItemDefinition DevelopmentStartingItemDefinition(string id) =>
            UnitInventory.StartingItemRecordDefinition(Design, id);

        private bool RestoreDevelopmentStartingItem(ItemCheckpoint saved, System.Collections.Generic.HashSet<System.Guid> ids)
        {
            if (saved == null) return true;
            var item = ItemInstance.FromCheckpoint(saved, DevelopmentStartingItemDefinition, ids, clock, 0);
            return item != null && Inventory.RecordDevelopmentStartingItem(item);
        }

        private bool MigrateShieldCapacityExercise(double? saved)
        {
            // A legacy standalone exercise could be active only with no armor or temporary shield.
            if (!saved.HasValue) return true;
            if (Health <= 0 || PracticeInactive || ShieldCapacityBonus <= 0 || Inventory.At(UnitInventory.ArmorSlot) != null ||
                Shield > 0 || !CheckpointNumber.Time(saved.Value) || saved.Value > ShieldCapacityBonus) return false;
            double current = System.Math.Min(armorShield.Maximum, armorShield.Current + saved.Value);
            armorShield = CombatShield.FromCheckpoint(armorShield.Maximum, current, armorShield.CaptureDelay(clock), clock);
            return true;
        }
        internal double ArmorShield => armorShield.Current;
        internal double MaximumArmorShield => armorShield.Maximum;

        internal bool ReduceDevelopmentArmorShield(double amount)
        {
            if (!double.IsFinite(amount) || amount <= 0 || armorShield.Current <= 0 || Health <= 0) return false;
            armorShield.Reduce(amount, clock);
            return true;
        }

        private DevelopmentArmorShieldCheckpoint CaptureArmorShield() => armorShield.Maximum <= 0 ? null : new()
        {
            Current = armorShield.Current, RecoveryDelay = armorShield.CaptureDelay(clock)
        };

        private bool RestoreArmorShield(DevelopmentArmorShieldCheckpoint saved)
        {
            // Earlier QA16 checkpoints had only the equipped item. Start its shield through the normal equip delay.
            if (saved == null) return true;
            if (armorShield.Maximum <= 0 || !CheckpointNumber.Time(saved.Current) || saved.Current > armorShield.Maximum ||
                !CheckpointNumber.Time(saved.RecoveryDelay) || saved.RecoveryDelay > CombatShield.Delay) return false;
            armorShield = CombatShield.FromCheckpoint(armorShield.Maximum, saved.Current, saved.RecoveryDelay, clock);
            return true;
        }
        internal double MedicalRemaining => medicalWindow.Remaining(clock);
        internal float EquippedArmorMove => Inventory.At(UnitInventory.ArmorSlot)?.Definition.Armor.MoveStat ?? 0;
        internal float EquippedArmorShield => (Inventory.At(UnitInventory.ArmorSlot)?.Definition.Armor.Shield ?? 0) +
            (developmentTraits?.ShieldCapacityBonus ?? 0) + ShieldCapacityBonus;
        internal float NightSightBonus => Inventory.Passive(ItemEffect.NightVision) + (developmentTraits?.NightExplorationSight ?? 0);
        private ItemInstance movementPracticeFrame;
        internal ItemInstance MovementPracticeFrame => movementPracticeFrame?.Owner == Inventory ? movementPracticeFrame : null;
        private float MovementPracticeBonus => MovementPracticeFrame?.Definition.Part?.Move ?? 0;

        internal static bool IsMovementPracticeFrame(ItemDefinition definition) =>
            definition?.Id == EquipmentContent.LightFrameId && definition.Part is { Class: PartClass.Frame, Move: > 0 };

        internal bool ToggleMovementPracticeFrame(int slot, System.Guid expected)
        {
            if (Inventory.IsUsing || !Inventory.MatchesSlotItem(slot, expected) ||
                Inventory.At(slot) is not { } item || !IsMovementPracticeFrame(item.Definition)) return false;
            movementPracticeFrame = MovementPracticeFrame == item ? null : item;
            ApplyNavigationStats();
            return true;
        }

        private bool RestoreMovementPracticeFrame(System.Guid? saved)
        {
            if (!saved.HasValue) return true;
            for (int slot = 0; slot < Inventory.Capacity; slot++)
                if (Inventory.At(slot) is { } item && item.InstanceId == saved.Value &&
                    IsMovementPracticeFrame(item.Definition))
                {
                    movementPracticeFrame = item;
                    return true;
                }
            return false;
        }

        private void SetTrainingInventory(UnitInventory pack)
        {
            if (Inventory != null) Inventory.Changed -= RefreshDevelopmentEquipment;
            Inventory = pack;
            Inventory.Changed += RefreshDevelopmentEquipment;
            if (vitals != null) vitals.QuoteSupportEnergy = QuoteDevelopmentSupport;
            if (support != null) support.QuoteSupportEnergy = QuoteDevelopmentSupport;
            if (logistics != null) logistics.QuoteSupportEnergy = QuoteDevelopmentSupport;
            if (demolition != null) demolition.QuoteSupportEnergy = QuoteDevelopmentSupport;
            RefreshDevelopmentEquipment();
        }

        private DevelopmentEnergyGear DevelopmentEnergyGearFor(UnitInventory pack) =>
            new(pack, TraitEnergyCapacity, DevelopmentTraitValue(CommonTrait.EnergyCirculation, 0));

        private void RefreshDevelopmentEquipment()
        {
            if (movementPracticeFrame?.Owner != Inventory) movementPracticeFrame = null;
            if (UsesBasicResources && legacyEnergy.HasValue) legacyEnergy = System.Math.Min(Energy, MaximumEnergy);
            if (armorShield.Maximum != EquippedArmorShield) armorShield.SetMaximum(EquippedArmorShield, clock);
            var gear = DevelopmentEnergyGearFor(Inventory);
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
            medicalRecoveryTuning = new RecoveryTuning(item.Definition.Duration, item.Definition.Magnitude);
            medicalWindow = SupportEffectWindow.Start(clock, medicalRecoveryTuning.duration);
            item.ReuseReadyAt = clock + item.Definition.Cooldown;
            return SupplyActionResult.ItemApplied;
        }
    }
}
