using System;
using System.Collections.Generic;
using System.Linq;

namespace TaskForce.Rts
{
    internal static class SupplyTrainingRules
    {
        internal static (int Reserve, int BasicStack) Bonuses(int rank) => rank switch
        {
            1 => (5, 0),
            2 => (10, 0),
            3 => (10, 1),
            4 => (10, 2),
            _ => default
        };

        internal static int StackBonus(ItemDefinition item, int rank)
        {
            int bonus = Bonuses(rank).BasicStack;
            if (bonus == 0 || item.Kind is ItemKind.Magazine or ItemKind.MagazineBox) return 0;
            foreach (var supply in FarmPolicy.ApprovedBasicSupplies)
                if (supply.id == item.Id) return bonus;
            return 0;
        }
    }

    internal sealed partial class UnitInventory
    {
        internal const float TransferDistance = 9;
        internal const int StandardReserveLimit = 15, BandolierReserveLimit = 20;
        internal const int BoxCapacity = 15, StartingBoxQuantity = 4;
        private const float PenaltyPerReserve = .05f;
        private const float MinimumMoveStat = .5f;

        internal static bool InTransferRange(UnityEngine.Vector3 source, UnityEngine.Vector3 target) =>
            (source - target).sqrMagnitude <= TransferDistance * TransferDistance;

        internal int ReserveCount => HasEquipmentSlots ? Quantity(ReserveSlot) : 0;
        internal bool CanConsumeReserve(int quantity) => CanRemove(ReserveSlot, quantity);

        internal bool TryConsumeReserve(int quantity)
        {
            if (!CanConsumeReserve(quantity)) return false;
            RemoveBatch(ReserveSlot, quantity);
            NotifyMoved(ReserveSlot);
            return true;
        }

        internal bool TryCommitMagazine(ItemInstance primary)
        {
            if (!CanRemove(ReserveSlot, 1) || At(PrimarySlot) != primary || primary?.Definition.Weapon == null ||
                primary.GameMalfunction || primary.LoadedRounds >= primary.MagazineCapacity) return false;
            RemoveFrom(ReserveSlot, At(ReserveSlot));
            primary.FillMagazine();
            Changed?.Invoke();
            return true;
        }

        private int BandolierAllowance => bandolier ? BandolierReserveLimit - StandardReserveLimit : 0;
        internal int BackpackAddedAllowance => Math.Max(0, (int)Passive(ItemEffect.Backpack) - BandolierAllowance);
        internal int ReserveLimit => StandardReserveLimit + BandolierAllowance + BackpackAddedAllowance +
            SupplyTrainingRules.Bonuses(SupplyTrainingRank).Reserve;
        internal int Overload => Math.Max(0, ReserveCount - ReserveLimit);

        internal float Passive(ItemEffect effect) => ActivePassiveItem(effect)?.Definition.Magnitude ?? 0;

        internal bool OwnsModifierItem(string id, bool requireEquipped)
        {
            if (!HasEquipmentSlots) return false;
            if (requireEquipped)
                return ItemForInventoryUi(PrimarySlot)?.Definition.Id == id || At(ArmorSlot)?.Definition.Id == id;
            for (int slot = 0; slot < generalCount; slot++)
                if (At(slot)?.Definition.Id == id) return true;
            return false;
        }

        internal (int Capacity, float Recovery) EnergyPackBonuses
        {
            get
            {
                var pack = ActivePassiveItem(ItemEffect.EnergyPack)?.Definition;
                return pack == null ? default : (pack.BonusCapacity, pack.Magnitude);
            }
        }

        internal ItemInstance ActivePassiveItem(ItemEffect effect)
        {
            if (!HasEquipmentSlots) return null;
            for (int slot = 0; slot < generalCount; slot++)
            {
                var item = At(slot);
                if (item?.Definition.Kind == ItemKind.Passive && item.Definition.Effect == effect &&
                    ReferenceEquals(item.Owner, this) && item.Container == null) return item;
            }
            return null;
        }
        internal int StoredSupplyCount => HasEquipmentSlots ? ReserveCount + slots.Take(generalCount).Sum(
            slot => slot.Sum(item => item.BoxCount)) : 0;

        internal static float ApplyLoad(float moveStat, int reserve, float movementFactor, bool blocked,
            int reserveLimit = StandardReserveLimit)
        {
            if (blocked) return 0;
            return Math.Max(MinimumMoveStat, (moveStat - Math.Max(0, reserve - reserveLimit) * PenaltyPerReserve) * movementFactor);
        }

        internal IReadOnlyList<ItemInstance> ItemsAt(int slot) => slots[slot].AsReadOnly();

        private bool CanRemove(int slot, int quantity) =>
            HasEquipmentSlots && !IsUsing && (uint)slot < slots.Length && quantity > 0 && quantity <= Quantity(slot);

        internal bool CanTransferTo(UnitInventory target, int slot, int quantity)
        {
            if (target == null || target == this) return false;
            if (slot == PrimarySlot && DisplayEquipment is ItemInstance displayed)
                return !IsUsing && quantity == 1 && target.CanReceive(displayed.Definition, 1);
            return CanRemove(slot, quantity) && target.CanReceive(At(slot).Definition, quantity, allowEquipment: true);
        }

        internal bool TransferTo(UnitInventory target, int slot, int quantity)
        {
            if (!CanTransferTo(target, slot, quantity)) return false;
            if (slot == PrimarySlot && DisplayEquipment != null)
            {
                target.Receive(new[] { ClearDisplayEquipment() });
                Changed?.Invoke();
                return true;
            }
            target.Receive(RemoveBatch(slot, quantity));
            NotifyMoved(slot);
            return true;
        }

        internal bool TransferLooseMagazineTo(UnitInventory target)
        {
            if (!CanTransferTo(target, ReserveSlot, 1)) return false;
            var item = At(ReserveSlot);
            RemoveFrom(ReserveSlot, item);
            target.StoreAt(ReserveSlot, item);
            target.Changed?.Invoke();
            NotifyMoved(ReserveSlot);
            return true;
        }

        internal bool CanTransferStorageItem(UnitInventory target, int slot) =>
            target != null && isStorage != target.isStorage && !IsUsing &&
            (uint)slot < generalCount && At(slot) is ItemInstance item &&
            CanStoreInContainer(item.Definition) && target.CanReceive(item.Definition, 1);

        internal bool TransferStorageItem(UnitInventory target, int slot)
        {
            if (!CanTransferStorageItem(target, slot)) return false;
            target.Receive(RemoveBatch(slot, 1));
            Changed?.Invoke();
            return true;
        }

        private static bool CanStoreInContainer(ItemDefinition definition) =>
            definition.Kind is not (ItemKind.Primary or ItemKind.Armor or ItemKind.Magazine);

        internal IEnumerable<ItemInstance[]> DrainStorage()
        {
            if (!isStorage && !isCargo) yield break;
            for (int slot = 0; slot < generalCount; slot++)
            {
                int count = Quantity(slot);
                if (count > 0) yield return RemoveBatch(slot, count);
            }
        }

        internal bool CanMoveGeneral(int source, int target, int quantity)
        {
            if ((uint)source >= generalCount || (uint)target >= generalCount || source == target ||
                !CanRemove(source, quantity)) return false;
            var definition = At(source).Definition;
            var destination = At(target);
            return (destination == null || destination.Definition.SameDefinition(definition)) &&
                quantity <= GeneralStackLimit(definition) - Quantity(target);
        }

        internal bool MoveGeneral(int source, int target, int quantity)
        {
            if (!CanMoveGeneral(source, target, quantity)) return false;
            foreach (var item in RemoveBatch(source, quantity)) StoreAt(target, item);
            Changed?.Invoke();
            return true;
        }

        internal ItemInstance[] Drop(int slot, int quantity)
        {
            if (!CanRemove(slot, quantity)) return null;
            var items = RemoveBatch(slot, quantity);
            NotifyMoved(slot);
            return items;
        }

        internal bool SortGeneral(Func<ItemDefinition, bool> include = null)
        {
            if (!HasEquipmentSlots || IsUsing) return false;
            var sortable = new List<ItemInstance>();
            var planned = new UnitInventory(generalCount, slots.Length, role, supplyTraining: supplyTraining)
            {
                DevelopmentStackBonus = DevelopmentStackBonus,
                SupplyManagementStackBonus = SupplyManagementStackBonus
            };
            for (int slot = 0; slot < generalCount; slot++)
            {
                var items = slots[slot];
                if (include == null || items.Count == 0 || include(items[0].Definition))
                    sortable.AddRange(items);
                else
                    planned.slots[slot].AddRange(items);
            }
            foreach (var item in sortable.OrderBy(item => item.Definition.Id, StringComparer.Ordinal))
            {
                int slot = planned.FindSupplySpace(item.Definition);
                if (slot < 0) return false;
                planned.slots[slot].Add(item);
            }
            for (int i = 0; i < generalCount; i++)
            {
                slots[i].Clear();
                slots[i].AddRange(planned.slots[i]);
            }
            Changed?.Invoke();
            return true;
        }

        internal bool TryReceiveLoose(ItemInstance[] items)
        {
            if (!CanReceiveLoose(items)) return false;
            Receive(items);
            return true;
        }

        internal bool CanReceiveLoose(ItemInstance[] items, bool ignoreActiveUse = false) =>
            items is { Length: > 0 } && LoosePickupCount(items, ignoreActiveUse) == items.Length;

        internal int LoosePickupCount(ItemInstance[] items, bool ignoreActiveUse = false)
        {
            if (items == null || items.Length == 0 || items[0] == null) return 0;
            var definition = items[0].Definition;
            var ids = new HashSet<Guid>();
            foreach (var item in items)
                if (item == null || item.Owner != null || item.Container != null ||
                    !item.Definition.SameDefinition(definition) || !ids.Add(item.InstanceId)) return 0;

            return (int)Math.Min(items.Length, ReceivingCapacity(definition, allowEquipment: false, ignoreActiveUse));
        }

        internal bool TransferCargoTo(UnitInventory target, int slot, int quantity)
        {
            if (!isCargo || target?.HasEquipmentSlots != true || quantity <= 0 || quantity > Quantity(slot)) return false;
            var definition = At(slot).Definition;
            if ((definition.Kind is ItemKind.Primary or ItemKind.Armor) && quantity != 1) return false;
            if (!target.CanReceive(definition, quantity, allowEquipment: true)) return false;
            target.Receive(RemoveBatch(slot, quantity));
            Changed?.Invoke();
            return true;
        }

        private bool CanReceive(ItemDefinition definition, int quantity, bool allowEquipment = false, bool ignoreActiveUse = false) =>
            quantity > 0 && ReceivingCapacity(definition, allowEquipment, ignoreActiveUse) >= quantity;

        private long ReceivingCapacity(ItemDefinition definition, bool allowEquipment, bool ignoreActiveUse)
        {
            if ((!isCargo && !definition.Compatible(role)) || (!ignoreActiveUse && IsUsing)) return 0;
            if (!isCargo)
            {
                switch (definition.Kind)
                {
                    case ItemKind.Magazine: return HasEquipmentSlots ? long.MaxValue : 0;
                    case ItemKind.Primary: return allowEquipment && HasEquipmentSlots && At(PrimarySlot) == null ? 1 : 0;
                    case ItemKind.Armor: return allowEquipment && HasEquipmentSlots && At(ArmorSlot) == null ? 1 : 0;
                    case ItemKind.MagazineBox:
                        if (!HasEquipmentSlots && !isStorage) return 0;
                        break;
                }
            }
            long space = 0;
            int limit = GeneralStackLimit(definition);
            for (int slot = 0; slot < generalCount; slot++)
            {
                var existing = At(slot)?.Definition;
                if (existing == null) space += limit;
                else if (existing.Id == definition.Id)
                {
                    if (!existing.SameDefinition(definition))
                    {
                        if (LuckyDrawReward.IsSeparateSupplyRecord(existing, definition)) continue;
                        return 0;
                    }
                    space += Math.Max(0, limit - Quantity(slot));
                }
            }
            return space;
        }

        private void Receive(ItemInstance[] items)
        {
            var kind = items[0].Definition.Kind;
            foreach (var item in items)
            {
                if (isCargo)
                {
                    StoreAt(FindSupplySpace(item.Definition), item);
                    continue;
                }
                switch (kind)
                {
                    case ItemKind.Magazine: StoreMagazine(item); break;
                    case ItemKind.MagazineBox:
                        if (!isStorage) item.RecordFirstBoxAcquisition(recoverNewBoxes);
                        StoreAt(FindSupplySpace(item.Definition), item);
                        break;
                    case ItemKind.Primary: StoreAt(PrimarySlot, item); break;
                    case ItemKind.Armor: StoreAt(ArmorSlot, item); break;
                    default: StoreAt(FindSupplySpace(item.Definition), item); break;
                }
            }
            if (!isCargo && (kind is ItemKind.Primary or ItemKind.Armor)) EquipmentChanged?.Invoke();
            Changed?.Invoke();
        }

        internal int GeneralStackLimit(ItemDefinition definition) =>
            HasEquipmentSlots || isStorage || sandboxPack || isCargo
                ? definition.StackLimit + SupplyTrainingRules.StackBonus(definition, SupplyTrainingRank) +
                    SupplyManagementBonus(definition)
                : 1;

        private int SupplyManagementBonus(ItemDefinition definition)
        {
            if (definition.Reusable || definition.Kind is ItemKind.Magazine or ItemKind.MagazineBox) return 0;
            if (SupplyManagementStackBonus > 0 && (IsDevelopmentConsumable(definition) ||
                FarmPolicy.ApprovedBasicSupplies.Any(item => item.id == definition.Id) ||
                FarmPolicy.ApprovedSpecialSupplies.Any(item => item.id == definition.Id)))
                return SupplyManagementStackBonus;

            // Preserve existing training-only item limits and their saved sizes.
            return DevelopmentStackBonus > 0 && (IsDevelopmentConsumable(definition) ||
                UnitCommand.DevelopmentSupportKit(definition) || UnitCommand.DevelopmentLightItem(definition))
                ? DevelopmentStackBonus : 0;
        }

        private void StoreMagazine(ItemInstance item)
        {
            for (int slot = 0; slot < generalCount; slot++)
            {
                var box = At(slot);
                if (box?.Definition.Kind != ItemKind.MagazineBox || box.BoxCount == BoxCapacity) continue;
                box.PutMagazine(item);
                return;
            }
            StoreAt(ReserveSlot, item);
        }

        internal bool EmptyMagazineBox(int slot)
        {
            var item = At(slot);
            if (!HasEquipmentSlots || IsUsing || item?.Definition.Kind != ItemKind.MagazineBox || item.BoxCount == 0) return false;
            foreach (var magazine in item.EmptyBox()) StoreAt(ReserveSlot, magazine);
            Changed?.Invoke();
            return true;
        }

        private ItemInstance[] RemoveBatch(int slot, int quantity)
        {
            var batch = slots[slot].GetRange(0, quantity).ToArray();
            slots[slot].RemoveRange(0, quantity);
            foreach (var item in batch) item.Owner = null;
            return batch;
        }

        private void NotifyMoved(int slot)
        {
            if (slot is PrimarySlot or ArmorSlot) EquipmentChanged?.Invoke();
            Changed?.Invoke();
        }
    }
}
