using UnityEngine;

namespace TaskForce.Rts
{
    internal enum SupplyActionResult
    {
        SelectOneLivingMember, NoCrateInRange, EmptyCrate, InventoryFull, Collected,
        NoTreatment, HealingUnavailable, Healed, InfectionCured, NotInfected, Treating, ActionBlocked,
        EmptyInventorySlot, EquipmentPassive, EquipmentUnavailable, EquipmentDropped,
        BoxEmptied, BoxEmpty, ItemsTransferred, TransferTooFar, TransferUnavailable, InventorySorted,
        ItemApplied, ItemUnavailable, PartChanged, ShieldActivated, AimItem,
        ApproachingPickup, PickupUnreachable, PickupCancelled, Installing, PickupRestoreSkipped, PickupQueued, TransferDifferentFloor, TransferPathBlocked, GroundSupplyCleared, ApproachingGroundSupplyClear, GroundSupplyClearCancelled,
        ArmorStunActivated, DisplayEquipped, DisplayUnequipped
    }

    internal sealed partial class SupplyCrate
    {
        private ItemInstance treatment;
        private ItemInstance equipment;
        private ItemInstance[] items;
        internal System.Guid EntityId { get; private set; } = System.Guid.NewGuid();
        internal SupplySource Source { get; }
        internal float PickupDistance { get; }
        internal int Revision { get; private set; }

        internal Vector3 Position { get; }
        internal bool IsEmpty { get; private set; }
        internal bool IsDestroyed { get; private set; }
        internal bool IsLooseSupply => equipment == null;
        internal ItemInstance MarkerItem => IsEmpty ? null : items is { Length: > 0 } ? items[0] : equipment ?? treatment;
        internal bool RequiresGroundContact => MarkerItem?.Definition is { } definition &&
            (definition.Effect == ItemEffect.Fuel || (Source switch
            {
                SupplySource.RadioSupport => definition.Kind is ItemKind.Treatment or ItemKind.InfectionCure,
                SupplySource.Fixed => UnitInventory.IsSandboxRecovery(definition) ||
                    definition.Effect is ItemEffect.RestSite or ItemEffect.FieldInfirmary or ItemEffect.SupplyStorage or
                        ItemEffect.Campfire or ItemEffect.PlacedLight,
                _ => false
            }));

        internal int ItemCount => IsEmpty ? 0 : items?.Length ?? (equipment != null || treatment != null ? 1 : 0);
        internal static int BundleUnits(ItemDefinition definition, int quantity) =>
            definition?.Kind is ItemKind.Primary or ItemKind.Armor ? 1 : quantity;
        internal static SupplyCrate CreateBundle(Vector3 point, ItemDefinition definition, int quantity, float pickupDistance,
            SupplySource source)
        {
            if (definition.Kind is ItemKind.Primary or ItemKind.Armor)
                return new SupplyCrate(point, new ItemInstance(definition), pickupDistance, source);

            var bundle = new ItemInstance[BundleUnits(definition, quantity)];
            for (int i = 0; i < bundle.Length; i++) bundle[i] = new ItemInstance(definition);
            return new SupplyCrate(point, bundle, pickupDistance, source);
        }

        internal void FillInitialSupplyBoxes(int count)
        {
            foreach (var box in items)
                while (box.BoxCount < count)
                    box.PutMagazine(new ItemInstance(ItemDefinition.Magazine));
        }

        internal bool ContainsInfectionCure => treatment?.Definition.Kind == ItemKind.InfectionCure;
        internal ItemDefinition Equipment => equipment?.Definition ?? (items?.Length > 0 ? items[0].Definition : null);

        internal SupplyCrate(Vector3 position, GeneralItemDefinition item, float pickupDistance)
        {
            Position = position;
            var definition = ItemDefinition.ForSupply(item);
            if (definition != null) treatment = new ItemInstance(definition);
            PickupDistance = pickupDistance;
        }

        internal SupplyCrate(Vector3 position, ItemInstance equipment, float pickupDistance, SupplySource source = SupplySource.Fixed)
        {
            Position = position;
            this.equipment = equipment;
            PickupDistance = pickupDistance;
            Source = source;
        }

        internal SupplyCrate(Vector3 position, ItemInstance[] items, float pickupDistance, SupplySource source = SupplySource.Fixed)
        {
            Position = position;
            this.items = items;
            PickupDistance = pickupDistance;
            Source = source;
        }

        internal bool ReceiveResolvedDamage(DamageResult result)
        {
            return result.Hit && double.IsFinite(result.Amount) && result.Amount > 0 && RemoveContents();
        }

        internal bool RemoveContents()
        {
            if (ItemCount == 0) return false;
            treatment = null;
            equipment = null;
            items = null;
            IsDestroyed = true;
            IsEmpty = true;
            Revision++;
            return true;
        }

        internal bool InRange(Vector3 origin) => (origin - Position).sqrMagnitude <= PickupDistance * PickupDistance;

        internal bool CanFitLoosePickup(UnitInventory inventory) => items != null
            ? inventory.CanReceiveLoose(items, ignoreActiveUse: true)
            : equipment != null || inventory.CanStoreItem(treatment, ignoreActiveUse: true);

        internal SupplyActionResult Take(UnitInventory inventory, bool alive, Vector3 origin,
            System.Action<ItemInstance> onCollected = null, System.Action<ItemInstance> placeReplacement = null)
        {
            if (!alive || inventory == null) return SupplyActionResult.SelectOneLivingMember;
            if (!InRange(origin)) return SupplyActionResult.NoCrateInRange;
            if (IsEmpty) return SupplyActionResult.EmptyCrate;
            if (equipment != null)
            {
                var picked = equipment;
                if (!inventory.TryEquip(picked, out var replaced)) return SupplyActionResult.EquipmentUnavailable;
                equipment = placeReplacement == null ? replaced : null;
                IsEmpty = equipment == null;
                if (replaced != null) placeReplacement?.Invoke(replaced);
                Revision++;
                onCollected?.Invoke(picked);
                return SupplyActionResult.Collected;
            }
            return TakeLoose(inventory, onCollected);
        }

        internal bool MatchesAutomaticPickup(uint allowed)
        {
            if (IsEmpty || equipment != null) return false;
            if (items == null) return AutomaticPickupOptions.Includes(allowed, treatment?.Definition.Id);
            foreach (var item in items)
                if (!AutomaticPickupOptions.Includes(allowed, item?.Definition.Id)) return false;
            return items.Length != 0;
        }

        internal SupplyActionResult TakeCargo(UnitInventory inventory)
        {
            if (IsEmpty) return SupplyActionResult.EmptyCrate;
            if (equipment == null) return TakeLoose(inventory);
            if (!inventory.TryStore(equipment)) return SupplyActionResult.InventoryFull;
            equipment = null;
            IsEmpty = true;
            Revision++;
            return SupplyActionResult.Collected;
        }

        internal SupplyActionResult TakeLoose(UnitInventory inventory, System.Action<ItemInstance> onCollected = null)
        {
            if (IsEmpty || equipment != null) return SupplyActionResult.EmptyCrate;
            var bundle = items;
            bool stored = bundle == null ? inventory.TryStore(treatment) : inventory.TryReceiveLoose(bundle);
            if (!stored) return SupplyActionResult.InventoryFull;
            items = null;
            IsEmpty = true;
            Revision++;
            if (onCollected != null)
            {
                if (bundle == null) onCollected(treatment);
                else foreach (var item in bundle) onCollected(item);
            }
            return SupplyActionResult.Collected;
        }
    }
}
