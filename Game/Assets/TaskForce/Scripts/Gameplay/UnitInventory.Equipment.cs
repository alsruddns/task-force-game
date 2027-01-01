namespace TaskForce.Rts
{
    internal sealed partial class UnitInventory
    {
        private PartClass? detaching;
        // F7 catalog gear owns its character stat bonuses separately from the legacy PrimarySlot.
        internal ItemInstance DisplayEquipment { get; private set; }
        internal ItemInstance DevelopmentStartingItem { get; private set; }

        internal (int EnergyCapacity, float EnergyRecovery, double CooldownReduction) CatalogPassives
        {
            get
            {
                var review = DisplayEquipment?.Definition.CatalogReview;
                return (review?.MaximumMpBonus ?? 0, review?.MpRecoveryPerSecond ?? 0,
                    (review?.ActiveCooldownReductionPercent ?? 0) / 100d);
            }
        }

        internal static ItemDefinition StartingItemRecordDefinition(DevelopmentRole design, string id) =>
            !string.IsNullOrEmpty(id) && id == design?.ApprovedStartingItem.CatalogId &&
            ApprovedEquipmentCatalog.TryGet(id, out var entry) ? ItemDefinition.ForTrainingStarter(entry) : null;

        internal static UnitInventory CreateIsolatedRoleInventory(DevelopmentRole design, CombatArmor armor, UnitProgression progress)
        {
            var inventory = design.Id == DevelopmentRoleCatalog.LogisticsRoleId
                ? CreateDevelopmentLogistics(progress) : CreateDevelopmentPack(design.Id);
            inventory.TryEquip(new ItemInstance(InventoryCatalog.StartingArmor(armor)), out _);
            if (StartingItemRecordDefinition(design, design.ApprovedStartingItem.CatalogId) is { } starter)
                inventory.RecordDevelopmentStartingItem(new ItemInstance(starter));
            return inventory;
        }

        internal bool RecordDevelopmentStartingItem(ItemInstance item)
        {
            if (DevelopmentStartingItem != null || item?.Definition.Kind != ItemKind.InventoryOnly || item.Owner != null) return false;
            DevelopmentStartingItem = item;
            item.Owner = this;
            return true;
        }

        internal ItemInstance ItemForInventoryUi(int slot) => slot == PrimarySlot ? DisplayEquipment ?? At(slot) : At(slot);

        private SupplyActionResult EquipDisplayEquipment(int from)
        {
            var next = At(from);
            if (!HasEquipmentSlots || (uint)from >= generalCount || next?.Definition.CanMountCatalogFor(role) != true || IsUsing || Quantity(from) != 1)
                return SupplyActionResult.EquipmentUnavailable;

            RemoveFrom(from, next);
            if (ClearDisplayEquipment() is ItemInstance previous) StoreAt(from, previous);
            DisplayEquipment = next;
            next.Owner = this;
            Changed?.Invoke();
            return SupplyActionResult.DisplayEquipped;
        }

        internal SupplyActionResult ReturnDisplayEquipment(int target)
        {
            if (DisplayEquipment == null || IsUsing) return SupplyActionResult.EquipmentUnavailable;
            if ((uint)target >= generalCount || At(target) != null) return SupplyActionResult.InventoryFull;

            StoreAt(target, ClearDisplayEquipment());
            Changed?.Invoke();
            return SupplyActionResult.DisplayUnequipped;
        }

        private ItemInstance ClearDisplayEquipment()
        {
            var previous = DisplayEquipment;
            DisplayEquipment = null;
            if (previous != null) previous.Owner = null;
            return previous;
        }

        internal ItemInstance RemoveEquipmentFromUi(int slot)
        {
            if (slot != PrimarySlot || DisplayEquipment == null) return Unequip(slot);
            if (IsUsing) return null;
            var item = ClearDisplayEquipment();
            Changed?.Invoke();
            return item;
        }

        private static bool IsDisplayPart(PartClass part) => part is PartClass.Reload or PartClass.AmmoModifier;

        private ItemInstance HostForPart(PartClass part) =>
            part == PartClass.Frame || IsDisplayPart(part) ? ItemForInventoryUi(PrimarySlot) : At(PrimarySlot);

        internal float FrameMovementBonus =>
            DisplayEquipment?.Attached(PartClass.Frame)?.Definition.Part?.Move ??
            At(PrimarySlot)?.Attached(PartClass.Frame)?.Definition.Part?.Move ?? 0;

        internal SupplyActionResult DetachPart(Combatant actor, PartClass part)
        {
            if (!CanUseInventory(actor)) return SupplyActionResult.SelectOneLivingMember;
            if (actor.ActionBlocked) return SupplyActionResult.ActionBlocked;
            if (IsUsing) return SupplyActionResult.Treating;
            var item = HostForPart(part)?.Attached(part);
            if (item == null) return SupplyActionResult.EquipmentUnavailable;
            if (FindSupplySpace(item.Definition) < 0) return SupplyActionResult.InventoryFull;
            QueueUse(actor, PrimarySlot, UseSeconds);
            detaching = part;
            return SupplyActionResult.Treating;
        }

        private SupplyActionResult CompletePartChange(int slot)
        {
            var incoming = At(slot);
            var selected = detaching ?? incoming?.Definition.Part?.Class;
            if (selected is not PartClass part || HostForPart(part) is not ItemInstance primary)
            {
                detaching = null;
                return SupplyActionResult.EquipmentUnavailable;
            }

            if (detaching.HasValue)
            {
                detaching = null;
                var mounted = primary.Attached(part);
                if (mounted == null) return SupplyActionResult.EquipmentUnavailable;
                int available = FindSupplySpace(mounted.Definition);
                if (available < 0) return SupplyActionResult.InventoryFull;
                StoreAt(available, primary.ExchangePart(part, null));
            }
            else
            {
                if (!primary.Definition.SupportsInventoryPart(incoming?.Definition))
                    return SupplyActionResult.EquipmentUnavailable;
                RemoveFrom(slot, incoming);
                var previous = primary.ExchangePart(part, incoming);
                if (previous != null) StoreAt(slot, previous);
            }
            if (!IsDisplayPart(part) && !(part == PartClass.Frame && primary.Definition.IsDisplayEquipment))
                EquipmentChanged?.Invoke();
            Changed?.Invoke();
            return SupplyActionResult.PartChanged;
        }

        internal bool TryPlaceSandboxInstallation(int slot, ItemInstance expected, System.Func<ItemInstance, bool> place)
        {
            if (!sandboxPack || IsUsing || (uint)slot >= generalCount || At(slot) != expected ||
                expected?.Definition.Installation is not (InstallationKind.SupplyStorage or InstallationKind.RestSite or
                    InstallationKind.FieldInfirmary or InstallationKind.Campfire or InstallationKind.Light or InstallationKind.Generator) ||
                !place(expected))
                return false;
            RemoveFrom(slot, expected);
            Changed?.Invoke();
            return true;
        }

        internal bool TryPlaceDevelopmentSupport(int slot, ItemInstance expected, System.Func<ItemInstance, bool> place)
        {
            if (IsUsing || (uint)slot >= generalCount || At(slot) != expected ||
                !UnitCommand.DevelopmentSupportKit(expected?.Definition) || !place(expected)) return false;
            RemoveFrom(slot, expected);
            Changed?.Invoke();
            return true;
        }

        internal bool TryUsePointItem(Combatant actor, int slot, ItemInstance expected, System.Func<ItemDefinition, bool> place)
        {
            if (!CanUseInventory(actor) || actor.ActionBlocked || IsUsing || (uint)slot >= generalCount ||
                At(slot) != expected || expected?.Definition.NeedsPoint != true ||
                (expected.Definition.Effect == ItemEffect.FlareTool && expected.Charges <= 0) ||
                !place(expected.Definition))
                return false;
            actor.RecordUse(expected.Definition.Id, skill: false);
            if (expected.Definition.Effect != ItemEffect.FlareTool || --expected.Charges == 0)
                RemoveFrom(slot, expected);
            Changed?.Invoke();
            return true;
        }
    }
}
