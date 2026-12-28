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
        ApproachingPickup, PickupUnreachable, PickupCancelled, Installing
    }

    internal sealed class SupplyCrate
    {
        private readonly GeneralItemDefinition item;
        private ItemInstance equipment;
        private ItemInstance[] items;
        internal float PickupDistance { get; }
        internal int Revision { get; private set; }

        internal Vector3 Position { get; }
        internal bool IsEmpty { get; private set; }
        internal bool ContainsInfectionCure => item is InfectionCureDefinition;
        internal ItemDefinition Equipment => equipment?.Definition ?? (items?.Length > 0 ? items[0].Definition : null);

        internal SupplyCrate(Vector3 position, GeneralItemDefinition item, float pickupDistance)
        {
            Position = position;
            this.item = item;
            PickupDistance = pickupDistance;
        }

        internal SupplyCrate(Vector3 position, ItemInstance equipment, float pickupDistance)
        {
            Position = position;
            this.equipment = equipment;
            PickupDistance = pickupDistance;
        }

        internal SupplyCrate(Vector3 position, ItemInstance[] items, float pickupDistance)
        {
            Position = position;
            this.items = items;
            PickupDistance = pickupDistance;
        }

        internal bool InRange(Vector3 origin) => (origin - Position).sqrMagnitude <= PickupDistance * PickupDistance;

        internal SupplyActionResult Take(UnitInventory inventory, bool alive, Vector3 origin)
        {
            if (!alive || inventory == null) return SupplyActionResult.SelectOneLivingMember;
            if (!InRange(origin)) return SupplyActionResult.NoCrateInRange;
            if (IsEmpty) return SupplyActionResult.EmptyCrate;
            if (items != null)
            {
                if (!inventory.TryReceiveLoose(items)) return SupplyActionResult.InventoryFull;
                items = null;
                IsEmpty = true;
                Revision++;
                return SupplyActionResult.Collected;
            }
            if (equipment != null)
            {
                if (!inventory.TryEquip(equipment, out var replaced)) return SupplyActionResult.EquipmentUnavailable;
                equipment = replaced;
                IsEmpty = replaced == null;
                Revision++;
                return SupplyActionResult.Collected;
            }
            IsEmpty = true;
            if (!inventory.TryStore(item))
            {
                IsEmpty = false;
                return SupplyActionResult.InventoryFull;
            }
            Revision++;
            return SupplyActionResult.Collected;
        }
    }
}
