using System;
using System.Collections.Generic;

namespace TaskForce.Rts
{
    internal sealed partial class UnitInventory
    {
        internal const int GeneralSlots = 5, ReserveSlot = 5, PrimarySlot = 6, ArmorSlot = 7, SlotCount = 8;
        internal int DevelopmentStackBonus { get; set; }
        internal int SupplyManagementStackBonus { get; set; }
        private const double UseSeconds = 1;
        private readonly List<ItemInstance>[] slots;
        private readonly string role;
        private readonly UnitProgression supplyTraining;
        private int SupplyTrainingRank => supplyTraining?.SkillRank(GrowthSkill.Q) ?? 0;
        private readonly int generalCount;
        private readonly bool recoverNewBoxes, bandolier;
        internal int MagazineCapacityBonus => bandolier ? 50 : 0;
        internal const int StorageSlots = 8;
        private readonly bool isStorage, sandboxPack, isCargo;
        internal const int CargoSlots = 2;
        internal static UnitInventory CreateCargoPack() => new(CargoSlots, CargoSlots, null, isCargo: true);
        internal static UnitInventory CreateSandboxPack() => new(GeneralSlots, GeneralSlots, null, sandboxPack: true);
        internal static UnitInventory RestoreSandboxPack(SandboxPreset.Supply[] supplies, Func<string, ItemDefinition> resolve)
        {
            var pack = CreateSandboxPack();
            foreach (var item in supplies)
            {
                var definition = resolve(item.id);
                if (!IsSandboxRecovery(definition) || (uint)item.slot >= pack.Capacity || pack.At(item.slot) != null ||
                    item.quantity <= 0 || item.quantity > pack.GeneralStackLimit(definition)) return null;
                for (int i = 0; i < item.quantity; i++) pack.StoreAt(item.slot, new ItemInstance(definition));
            }
            return pack;
        }

        internal static UnitInventory CreateStorage() => new(StorageSlots, StorageSlots, null, isStorage: true);
        internal bool StorageEmpty
        {
            get
            {
                for (int slot = 0; slot < generalCount; slot++)
                    if (Quantity(slot) != 0) return false;
                return true;
            }
        }

        private int pendingSlot = -1;
        private double completesAt;
        private RecoveryItem automaticRecoveryPending, suppressedRecovery;
        internal RecoveryItem AutomaticRecoveryPending => automaticRecoveryPending;

        internal void ResetRecoverySuppression(RecoveryItem item) => suppressedRecovery &= ~item;

        internal bool CancelAutomaticRecovery(RecoveryItem item = RecoveryItem.All) =>
            (automaticRecoveryPending & item) != 0 && CancelUse();

        internal bool TryUseAutomaticRecovery(Combatant actor, RecoveryItem eligible)
        {
            if (IsUsing) return false;
            eligible &= ~suppressedRecovery;
            if (eligible == RecoveryItem.None) return false;
            foreach (var item in AutomaticRecoveryItems.Options)
            {
                if ((eligible & item) == 0) continue;
                for (int slot = 0; slot < generalCount; slot++)
                {
                    if (AutomaticRecoveryItems.Classify(At(slot)?.Definition) != item) continue;
                    var result = UseSlot(actor, slot);
                    if (result is SupplyActionResult.Healed or SupplyActionResult.InfectionCured or SupplyActionResult.ItemApplied)
                    {
                        suppressedRecovery |= item;
                        return true;
                    }
                    if (result != SupplyActionResult.Treating || !IsUsing) break;
                    automaticRecoveryPending = item;
                    return true;
                }
            }
            return false;
        }

        private ItemInstance manualAidReservation;

        internal bool IsUsing => pendingSlot >= 0 || manualAidReservation != null;

        internal bool HasManualAidReservation(ItemInstance item) => item != null && manualAidReservation == item;

        internal bool ReserveManualAid(int slot, ItemInstance item)
        {
            if (pendingSlot >= 0 || item == null || At(slot) != item ||
                (manualAidReservation != null && manualAidReservation != item)) return false;
            if (manualAidReservation == item) return true;
            manualAidReservation = item;
            Changed?.Invoke();
            return true;
        }

        internal void CommitManualAid(int slot, ItemInstance item, Func<ItemDefinition, bool> apply)
        {
            if (!HasManualAidReservation(item) || At(slot) != item) return;
            if (apply(item.Definition)) RemoveFrom(slot, item);
            manualAidReservation = null;
            Changed?.Invoke();
        }
        internal int PendingUseSlot => pendingSlot;
        internal bool IsTreating => IsUsing && At(pendingSlot)?.Definition.Kind is ItemKind.Treatment or ItemKind.InfectionCure;
        internal int Capacity => generalCount;
        internal int TotalSlots => slots.Length;
        internal bool HasEquipmentSlots => slots.Length == SlotCount && generalCount == GeneralSlots;
        internal event Action Changed;
        internal event Action EquipmentChanged;

        internal UnitInventory(int capacity) : this(capacity, capacity, null) { }

        internal static UnitInventory CreateDevelopmentPack(string role) => new(GeneralSlots, SlotCount, role);

        internal static UnitInventory CreateDevelopmentLogistics(UnitProgression progression) =>
            new(GeneralSlots, SlotCount, DevelopmentRoleCatalog.LogisticsRoleId,
                supplyTraining: progression ?? throw new ArgumentNullException(nameof(progression)));

        internal UnitInventory(string role, CombatArmor startingArmor, bool recoverNewBoxes = false, bool bandolier = false) :
            this(GeneralSlots, SlotCount, role ?? "rifleman")
        {
            this.recoverNewBoxes = recoverNewBoxes;
            this.bandolier = bandolier;
            var primary = InventoryCatalog.StartingPrimary(this.role) ??
                throw new InvalidOperationException("No starting equipment for " + this.role);
            var starter = new ItemInstance(primary);
            StoreAt(PrimarySlot, starter);
            starter.FillMagazine();
            StoreAt(ArmorSlot, new ItemInstance(InventoryCatalog.StartingArmor(startingArmor)));
            for (int i = 0; i < 8; i++) StoreAt(ReserveSlot, new ItemInstance(ItemDefinition.Magazine));
        }

        private UnitInventory(int generalCount, int total, string role, bool recoverNewBoxes = false, bool bandolier = false,
            bool isStorage = false, bool sandboxPack = false, bool isCargo = false, UnitProgression supplyTraining = null)
        {
            this.supplyTraining = supplyTraining;
            this.isStorage = isStorage;
            this.sandboxPack = sandboxPack;
            this.isCargo = isCargo;
            this.generalCount = generalCount;
            this.role = role;
            this.recoverNewBoxes = recoverNewBoxes;
            this.bandolier = bandolier;
            slots = new List<ItemInstance>[total];
            for (int i = 0; i < total; i++) slots[i] = new List<ItemInstance>();
        }

        internal ItemInstance At(int slot) => (uint)slot < slots.Length && slots[slot].Count > 0 ? slots[slot][0] : null;
        internal int Quantity(int slot) => (uint)slot < slots.Length ? slots[slot].Count : 0;
        internal bool MatchesSlotItem(int slot, Guid? expected) => expected.HasValue && At(slot)?.InstanceId == expected;

        internal IEnumerable<string> EncyclopediaItemIds()
        {
            foreach (var slot in slots)
                foreach (var item in slot)
                    foreach (var id in item.EncyclopediaItemIds())
                        yield return id;
            if (DisplayEquipment != null) yield return DisplayEquipment.Definition.Id;
        }

        internal int Count(string itemId)
        {
            if (itemId == null) return 0;
            int count = DisplayEquipment?.Definition.Id == itemId ? 1 : 0;
            for (int i = 0; i < slots.Length; i++)
                if (At(i)?.Definition.Id == itemId) count += slots[i].Count;
            return count;
        }

        internal bool TryStore(GeneralItemDefinition item)
        {
            var definition = ItemDefinition.ForSupply(item);
            return definition != null && TryStore(new ItemInstance(definition));
        }

        internal bool CanStoreOne(ItemDefinition definition) => CanReceive(definition, 1);

        internal bool CanStoreItem(ItemInstance item, bool ignoreActiveUse = false) =>
            item != null && item.Owner == null && item.Container == null &&
            CanReceive(item.Definition, 1, ignoreActiveUse: ignoreActiveUse);

        internal bool TryStore(ItemInstance item)
        {
            if (!CanStoreItem(item)) return false;
            Receive(new[] { item });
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
                if (!current.SameDefinition(definition))
                {
                    if (LuckyDrawReward.IsSeparateSupplyRecord(current, definition)) continue;
                    return -1;
                }
                if (stack < 0 && slots[i].Count < GeneralStackLimit(definition)) stack = i;
            }
            return stack >= 0 ? stack : open;
        }

        internal bool TryEquip(ItemInstance item, out ItemInstance replaced)
        {
            replaced = null;
            if (!HasEquipmentSlots || IsUsing || item == null || item.Owner != null || item.Container != null || !item.Definition.Compatible(role)) return false;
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
            for (int i = 0; i < generalCount; i++)
                if (itemId != null && At(i)?.Definition.Id == itemId)
                    return UseSlot(actor, i, replaceAutomaticRecovery: true);
            return IsUsing ? SupplyActionResult.Treating : SupplyActionResult.NoTreatment;
        }

        private bool CanUseInventory(Combatant actor) =>
            actor != null && actor.Alive && !actor.Enemy && actor.TryGetComponent<SquadUnit>(out var owner) &&
            !owner.HasExtracted && ReferenceEquals(owner.Inventory, this);

        internal SupplyActionResult UseSlot(Combatant actor, int slot, bool replaceAutomaticRecovery = false)
        {
            if (!CanUseInventory(actor)) return SupplyActionResult.SelectOneLivingMember;
            if (actor.ActionBlocked) return SupplyActionResult.ActionBlocked;
            var item = At(slot);
            if ((uint)slot < generalCount && item != null)
            {
                var carried = item.Definition;
                if (carried.Kind == ItemKind.InventoryOnly && !carried.CanMountInDisplaySlot)
                    return SupplyActionResult.ItemUnavailable;
                if (carried.Kind == ItemKind.Passive || carried.Effect == ItemEffect.Fuel)
                    return SupplyActionResult.EquipmentPassive;
            }
            bool canReplaceRecovery = replaceAutomaticRecovery && automaticRecoveryPending != RecoveryItem.None &&
                (uint)slot < generalCount && item != null;
            if (IsUsing && !canReplaceRecovery) return SupplyActionResult.Treating;
            if (slot == PrimarySlot && DisplayEquipment is ItemInstance mounted)
                return ReturnDisplayEquipment(FindSupplySpace(mounted.Definition));
            if (item == null) return SupplyActionResult.EmptyInventorySlot;
            var definition = item.Definition;
            if (slot == ArmorSlot && definition.HasTemporaryShield)
                return actor.ActivateTemporaryShield(UnityEngine.Time.timeAsDouble)
                    ? SupplyActionResult.ShieldActivated : SupplyActionResult.ItemUnavailable;
            if (slot == ArmorSlot && definition.HasShockGuardEffect)
                return actor.TryActivateShockGuard(UnityEngine.Time.timeAsDouble)
                    ? SupplyActionResult.ArmorStunActivated : SupplyActionResult.ItemUnavailable;
            if ((uint)slot >= generalCount) return SupplyActionResult.EquipmentPassive;
            if (definition.CanMountInDisplaySlot)
            {
                if (!definition.CanMountCatalogFor(role)) return SupplyActionResult.EquipmentUnavailable;
                ReplaceRecovery();
                return EquipDisplayEquipment(slot);
            }
            if (definition.Kind == ItemKind.CatalogPreview) return SupplyActionResult.ItemUnavailable;
            if (definition.NeedsPoint)
            {
                ReplaceRecovery();
                return SupplyActionResult.AimItem;
            }
            if (definition.Kind == ItemKind.Part)
                return HostForPart(definition.Part.Value.Class)?.Definition.SupportsInventoryPart(definition) == true
                    ? StartUse(UseSeconds) : SupplyActionResult.EquipmentUnavailable;
            if (definition.Reusable)
            {
                double now = UnityEngine.Time.timeAsDouble;
                if (!actor.CanReuseContent(item, now)) return SupplyActionResult.ItemUnavailable;
                if (definition.UseTime > 0) return StartUse(definition.UseTime);
                ReplaceRecovery();
                actor.SetOrder(Order.Stop);
                return CompleteActiveItem(actor, slot, now);
            }
            if (definition.Kind == ItemKind.Active)
            {
                if (!actor.CanUseContent(definition)) return SupplyActionResult.ItemUnavailable;
                if (!actor.UsesInjuries || !definition.InstantInMatch) return StartUse(definition.UseTime);
                ReplaceRecovery();
                actor.SetOrder(Order.Stop);
                return CompleteActiveItem(actor, slot, UnityEngine.Time.timeAsDouble);
            }
            if (definition.Kind == ItemKind.MagazineBox)
            {
                ReplaceRecovery();
                return EmptyMagazineBox(slot) ? SupplyActionResult.BoxEmptied : SupplyActionResult.BoxEmpty;
            }
            if (!actor.UsesInjuries)
            {
                ReplaceRecovery();
                return Complete(actor, slot);
            }
            var availability = definition.CanUse(actor);
            if (availability != SupplyActionResult.Treating) return availability;
            ReplaceRecovery();
            actor.SetOrder(Order.Stop);
            return Complete(actor, slot);

            SupplyActionResult StartUse(double seconds)
            {
                ReplaceRecovery();
                return QueueUse(actor, slot, seconds);
            }

            void ReplaceRecovery()
            {
                if (canReplaceRecovery) CancelAutomaticRecovery();
            }
        }

        private SupplyActionResult QueueUse(Combatant actor, int slot, double seconds)
        {
            actor.SetOrder(Order.Stop);
            return BeginUse(slot, seconds, UnityEngine.Time.timeAsDouble);
        }

        private SupplyActionResult BeginUse(int slot, double seconds, double now)
        {
            pendingSlot = slot;
            completesAt = now + seconds;
            Changed?.Invoke();
            return SupplyActionResult.Treating;
        }

        internal void AdvanceUse(Combatant actor, double now)
        {
            if (pendingSlot < 0) return;
            if (!CanUseInventory(actor) || actor.ActionBlocked || actor.Current != Order.Stop)
            {
                CancelUse();
                return;
            }
            if (!TryFinishUse(now, out int slot)) return;
            if (detaching.HasValue || At(slot)?.Definition.Kind == ItemKind.Part)
            {
                CompletePartChange(slot);
                return;
            }
            if (At(slot)?.Definition.Kind == ItemKind.Active)
            {
                CompleteActiveItem(actor, slot, now);
                return;
            }
            if (Complete(actor, slot) is not (SupplyActionResult.Healed or SupplyActionResult.InfectionCured))
                Changed?.Invoke();
        }

        private SupplyActionResult CompleteActiveItem(Combatant actor, int slot, double now)
        {
            var item = At(slot);
            bool reusable = item.Definition.Reusable;
            bool applied = reusable ? actor.TryUseReusableContent(item, now) : actor.ApplyContent(item.Definition, now);
            if (applied)
            {
                if (!reusable) RemoveFrom(slot, item);
                actor.RecordUse(item.Definition.Id, skill: false);
            }
            Changed?.Invoke();
            return applied ? SupplyActionResult.ItemApplied : SupplyActionResult.ItemUnavailable;
        }

        private bool TryFinishUse(double now, out int slot)
        {
            slot = pendingSlot;
            if (slot < 0 || now < completesAt) return false;
            pendingSlot = -1;
            // A low-resource episode can start at most one automatic use.
            suppressedRecovery |= automaticRecoveryPending;
            automaticRecoveryPending = RecoveryItem.None;
            return true;
        }

        internal static bool IsSandboxRecovery(ItemDefinition definition) => definition != null &&
            (definition.Kind is ItemKind.Treatment or ItemKind.InfectionCure ||
                definition.Effect is ItemEffect.Energy or ItemEffect.Stamina);

        internal SupplyActionResult BeginSandboxRecovery(int slot, double now, Func<ItemDefinition, bool> hasEffect)
        {
            if (!sandboxPack || IsUsing) return SupplyActionResult.ActionBlocked;
            var item = At(slot);
            if (!IsSandboxRecovery(item?.Definition) || !hasEffect(item.Definition)) return SupplyActionResult.ItemUnavailable;
            return BeginUse(slot, item.Definition.UseTime, now);
        }

        internal SupplyActionResult AdvanceSandboxRecovery(double now, Func<ItemDefinition, bool> apply)
        {
            if (!sandboxPack || !TryFinishUse(now, out int slot)) return SupplyActionResult.Treating;
            var item = At(slot);
            bool applied = IsSandboxRecovery(item?.Definition) && apply(item.Definition);
            if (applied) RemoveFrom(slot, item);
            Changed?.Invoke();
            return applied ? SupplyActionResult.ItemApplied : SupplyActionResult.ItemUnavailable;
        }

        internal bool CancelUse()
        {
            if (!IsUsing) return false;
            suppressedRecovery |= automaticRecoveryPending;
            automaticRecoveryPending = RecoveryItem.None;
            pendingSlot = -1;
            manualAidReservation = null;
            detaching = null;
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
                actor.RecordUse(item.Definition.Id, skill: false);
                Changed?.Invoke();
            }
            else slots[slot].Insert(0, item);
            return result;
        }
    }
}
