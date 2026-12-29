namespace TaskForce.Rts
{
    internal sealed partial class UnitInventory
    {
        private PartClass? detaching;

        internal SupplyActionResult DetachPart(Combatant actor, PartClass part)
        {
            if (!CanUseInventory(actor)) return SupplyActionResult.SelectOneLivingMember;
            if (actor.ActionBlocked) return SupplyActionResult.ActionBlocked;
            if (IsUsing) return SupplyActionResult.Treating;
            var item = At(PrimarySlot)?.Attached(part);
            if (item == null) return SupplyActionResult.EquipmentUnavailable;
            if (FindSupplySpace(item.Definition) < 0) return SupplyActionResult.InventoryFull;
            QueueUse(actor, PrimarySlot, UseSeconds);
            detaching = part;
            return SupplyActionResult.Treating;
        }

        private SupplyActionResult CompletePartChange(int slot)
        {
            var primary = At(PrimarySlot);
            if (primary?.Definition.Weapon == null) return SupplyActionResult.EquipmentUnavailable;
            if (detaching is PartClass part)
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
                var incoming = At(slot);
                if (incoming?.Definition.Part is not PartStats stats || !primary.Definition.Weapon.Value.Supports(stats.Class))
                    return SupplyActionResult.EquipmentUnavailable;
                RemoveFrom(slot, incoming);
                var previous = primary.ExchangePart(stats.Class, incoming);
                if (previous != null) StoreAt(slot, previous);
            }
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
