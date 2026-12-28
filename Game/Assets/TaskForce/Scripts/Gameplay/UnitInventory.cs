using System;
using System.Collections.Generic;

namespace TaskForce.Rts
{
    internal sealed class UnitInventory
    {
        internal const int GeneralSlots = 5, ReserveSlot = 5, PrimarySlot = 6, ArmorSlot = 7, SlotCount = 8;
        private const double UseSeconds = 1;
        private readonly List<ItemInstance>[] slots;
        private readonly string role;
        private readonly int generalCount;
        private int pendingSlot = -1;
        private double completesAt;

        internal bool IsUsing => pendingSlot >= 0;
        internal int Capacity => generalCount;
        internal int TotalSlots => slots.Length;
        internal bool HasEquipmentSlots => slots.Length == SlotCount && generalCount == GeneralSlots;
        internal event Action Changed;
        internal event Action EquipmentChanged;

        internal UnitInventory(int capacity) : this(capacity, capacity, null) { }

        internal UnitInventory(string role, CombatArmor startingArmor) : this(GeneralSlots, SlotCount, role ?? "rifleman")
        {
            var primary = InventoryCatalog.StartingPrimary(this.role) ??
                throw new InvalidOperationException("No starting equipment for " + this.role);
            StoreAt(PrimarySlot, new ItemInstance(primary, loadedMagazines: 1));
            StoreAt(ArmorSlot, new ItemInstance(InventoryCatalog.StartingArmor(startingArmor)));
            for (int i = 0; i < 8; i++) StoreAt(ReserveSlot, new ItemInstance(ItemDefinition.Magazine));
        }

        private UnitInventory(int generalCount, int total, string role)
        {
            this.generalCount = generalCount;
            this.role = role;
            slots = new List<ItemInstance>[total];
            for (int i = 0; i < total; i++) slots[i] = new List<ItemInstance>();
        }

        internal ItemInstance At(int slot) => (uint)slot < slots.Length && slots[slot].Count > 0 ? slots[slot][0] : null;
        internal int Quantity(int slot) => (uint)slot < slots.Length ? slots[slot].Count : 0;

        internal int Count(string itemId)
        {
            int count = 0;
            for (int i = 0; i < slots.Length; i++)
                if (At(i)?.Definition.Id == itemId && itemId != null) count += slots[i].Count;
            return count;
        }

        internal bool TryStore(GeneralItemDefinition item)
        {
            var definition = ItemDefinition.ForSupply(item);
            return definition != null && TryStore(new ItemInstance(definition));
        }

        internal bool TryStore(ItemInstance item)
        {
            if (item == null || item.Owner != null || !item.Definition.Compatible(role)) return false;
            var definition = item.Definition;
            int slot;
            if (definition.Kind == ItemKind.Magazine && HasEquipmentSlots)
                slot = ReserveSlot;
            else if (definition.IsSupply)
                slot = FindSupplySpace(definition);
            else
                return false;
            if (slot < 0) return false;
            StoreAt(slot, item);
            Changed?.Invoke();
            return true;
        }

        private int FindSupplySpace(ItemDefinition definition)
        {
            int open = -1, stack = -1;
            for (int i = 0; i < generalCount; i++)
            {
                var current = At(i)?.Definition;
                if (current == null)
                {
                    if (open < 0) open = i;
                    continue;
                }
                if (current.Id != definition.Id) continue;
                if (!current.SameDefinition(definition)) return -1;
                if (stack < 0 && slots[i].Count < (HasEquipmentSlots ? definition.StackLimit : 1)) stack = i;
            }
            return stack >= 0 ? stack : open;
        }

        internal bool TryEquip(ItemInstance item, out ItemInstance replaced)
        {
            replaced = null;
            if (!HasEquipmentSlots || IsUsing || item == null || item.Owner != null || !item.Definition.Compatible(role)) return false;
            int slot = item.Definition.Kind switch { ItemKind.Primary => PrimarySlot, ItemKind.Armor => ArmorSlot, _ => -1 };
            if (slot < 0) return false;
            replaced = At(slot);
            if (replaced != null) RemoveFrom(slot, replaced);
            StoreAt(slot, item);
            EquipmentChanged?.Invoke();
            Changed?.Invoke();
            return true;
        }

        internal ItemInstance Unequip(int slot)
        {
            if (!HasEquipmentSlots || IsUsing || slot is not (PrimarySlot or ArmorSlot)) return null;
            var item = At(slot);
            if (item == null) return null;
            RemoveFrom(slot, item);
            EquipmentChanged?.Invoke();
            Changed?.Invoke();
            return item;
        }

        private void StoreAt(int slot, ItemInstance item)
        {
            slots[slot].Add(item);
            item.Owner = this;
        }

        private void RemoveFrom(int slot, ItemInstance item)
        {
            slots[slot].Remove(item);
            item.Owner = null;
        }

        internal SupplyActionResult UseItem(Combatant actor, string itemId)
        {
            if (!CanUseInventory(actor)) return SupplyActionResult.SelectOneLivingMember;
            if (actor.ActionBlocked) return SupplyActionResult.ActionBlocked;
            if (IsUsing) return SupplyActionResult.Treating;
            for (int i = 0; i < generalCount; i++)
                if (At(i)?.Definition.Id == itemId && itemId != null) return UseSlot(actor, i);
            return SupplyActionResult.NoTreatment;
        }

        private bool CanUseInventory(Combatant actor) =>
            actor != null && actor.Alive && !actor.Enemy && actor.TryGetComponent<SquadUnit>(out var owner) &&
            ReferenceEquals(owner.Inventory, this);

        internal SupplyActionResult UseSlot(Combatant actor, int slot)
        {
            if (!CanUseInventory(actor)) return SupplyActionResult.SelectOneLivingMember;
            if (actor.ActionBlocked) return SupplyActionResult.ActionBlocked;
            if (IsUsing) return SupplyActionResult.Treating;
            var item = At(slot);
            if (item == null) return SupplyActionResult.EmptyInventorySlot;
            if ((uint)slot >= generalCount) return SupplyActionResult.EquipmentPassive;
            if (!actor.UsesInjuries) return Complete(actor, slot);
            var availability = item.Definition.CanUse(actor);
            if (availability != SupplyActionResult.Treating) return availability;
            actor.SetOrder(Order.Stop);
            pendingSlot = slot;
            completesAt = UnityEngine.Time.timeAsDouble + UseSeconds;
            Changed?.Invoke();
            return SupplyActionResult.Treating;
        }

        internal void AdvanceUse(Combatant actor, double now)
        {
            if (!IsUsing) return;
            if (!CanUseInventory(actor) || actor.ActionBlocked || actor.Current != Order.Stop)
            {
                CancelUse();
                return;
            }
            if (now < completesAt) return;
            int slot = pendingSlot;
            pendingSlot = -1;
            if (Complete(actor, slot) is not (SupplyActionResult.Healed or SupplyActionResult.InfectionCured))
                Changed?.Invoke();
        }

        internal bool CancelUse()
        {
            if (!IsUsing) return false;
            pendingSlot = -1;
            Changed?.Invoke();
            return true;
        }

        private SupplyActionResult Complete(Combatant actor, int slot)
        {
            var item = At(slot);
            slots[slot].RemoveAt(0);
            var result = item.Definition.Use(actor);
            if (result is SupplyActionResult.Healed or SupplyActionResult.InfectionCured)
            {
                item.Owner = null;
                Changed?.Invoke();
            }
            else slots[slot].Insert(0, item);
            return result;
        }
    }
}
