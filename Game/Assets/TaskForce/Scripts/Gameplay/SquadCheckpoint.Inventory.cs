using System;
using System.Collections.Generic;
using System.Linq;

namespace TaskForce.Rts
{
    [Serializable]
    internal sealed class InventoryCheckpoint
    {
        public InventorySlotCheckpoint[] slots;
        public ItemCheckpoint[] displayEquipment;
        public int pendingSlot, detachingPart;
        public double useRemaining;
        public RecoveryItem automaticRecoveryPending, suppressedRecovery;
    }

    [Serializable]
    internal sealed class InventorySlotCheckpoint
    {
        public ItemCheckpoint[] items;
    }

    [Serializable]
    internal class ItemCheckpointValues
    {
        public string id, definition;
        public int loaded, rounds, charges;
        public bool malfunction, boxAcquired, installationState;
        [System.Runtime.Serialization.OptionalField] public bool logisticsCatalogRecord;
        [System.Runtime.Serialization.OptionalField] public bool luckyDrawCatalogRecord;
        public double installationMaximum, installationHealth, installationEnergy;
        public double shieldReady, shieldExpires, shieldRemaining, reuseRemaining, malfunctionRemaining;

        internal bool ValidTemporaryShield(ItemDefinition definition)
        {
            const double tolerance = .000001;
            if (!CheckpointNumber.Time(shieldReady) || !CheckpointNumber.Time(shieldExpires) ||
                !CheckpointNumber.Time(shieldRemaining)) return false;
            if (!definition.HasTemporaryShield)
                return shieldReady == 0 && shieldExpires == 0 && shieldRemaining == 0;
            if (shieldReady > InventoryCatalog.TemporaryShieldCooldown + tolerance) return false;
            if (shieldExpires == 0) return shieldRemaining == 0;

            // Activation starts both timers on the same item. An active shield cannot have a reset cooldown.
            return shieldExpires <= InventoryCatalog.TemporaryShieldDuration + tolerance &&
                shieldRemaining <= InventoryCatalog.TemporaryShieldAmount + tolerance &&
                Math.Abs(shieldReady - shieldExpires -
                    (InventoryCatalog.TemporaryShieldCooldown - InventoryCatalog.TemporaryShieldDuration)) <= tolerance;
        }
    }

    [Serializable]
    internal sealed class NestedItemCheckpoint : ItemCheckpointValues
    {
        // Keep the legacy JSON fields so unexpected grandchildren can still be rejected.
        public ItemCheckpointValues[] parts = Array.Empty<ItemCheckpointValues>(), contents = Array.Empty<ItemCheckpointValues>();

        internal bool HasValidShape => parts is { Length: 0 } && contents is { Length: 0 };
    }

    [Serializable]
    internal sealed class ItemCheckpoint : ItemCheckpointValues
    {
        public NestedItemCheckpoint[] parts, contents;

        internal static bool RegisterIds(ItemCheckpoint item, HashSet<Guid> ids)
        {
            return item != null && !string.IsNullOrWhiteSpace(item.definition) && WorldIdentity.Add(item.id, ids) &&
                item.parts is { Length: <= ItemInstance.PartSlotCount } &&
                item.contents is { Length: <= UnitInventory.BoxCapacity } &&
                item.parts.All(RegisterNested) && item.contents.All(RegisterNested);

            bool RegisterNested(NestedItemCheckpoint child) => child?.HasValidShape == true &&
                !string.IsNullOrWhiteSpace(child.definition) && WorldIdentity.Add(child.id, ids);
        }
    }

    internal sealed partial class ItemInstance
    {
        internal ItemCheckpoint CaptureItem(double now)
        {
            var item = CaptureValues<ItemCheckpoint>(now);
            item.parts = parts.Where(part => part != null).Select(part => part.CaptureNestedItem(now)).ToArray();
            item.contents = BoxContents.Select(content => content.CaptureNestedItem(now)).ToArray();
            return item;
        }

        internal NestedItemCheckpoint CaptureNestedItem(double now) => CaptureValues<NestedItemCheckpoint>(now);

        private T CaptureValues<T>(double now) where T : ItemCheckpointValues, new() => new()
        {
            id = InstanceId.ToString("N"), definition = Definition.Id, loaded = LoadedMagazines, rounds = LoadedRounds,
            charges = Charges, malfunction = GameMalfunctionRemaining(now) > 0,
            logisticsCatalogRecord = DevelopmentSupplySchedule.IsCatalogSupplyRecord(Definition),
            luckyDrawCatalogRecord = LuckyDrawReward.IsExclusiveRecord(Definition),
            malfunctionRemaining = GameMalfunctionRemaining(now), boxAcquired = boxAcquired,
            installationState = InstallationMaximum.HasValue, installationMaximum = InstallationMaximum ?? 0,
            installationHealth = InstallationHealth ?? 0, installationEnergy = InstallationEnergy ?? 0,
            reuseRemaining = CheckpointNumber.Remaining(ReuseReadyAt, now),
            shieldReady = CheckpointNumber.Remaining(ShieldReadyAt, now), shieldExpires = CheckpointNumber.Remaining(ShieldExpiresAt, now),
            shieldRemaining = ShieldExpiresAt > now ? ShieldRemaining : 0
        };

        internal static ItemInstance FromCheckpoint(ItemCheckpoint data, Func<string, ItemDefinition> resolve,
            HashSet<Guid> ids, double now, int magazineBonus)
        {
            if (data?.parts == null || data.contents == null || data.parts.Length > PartSlotCount ||
                data.contents.Length > UnitInventory.BoxCapacity) return null;
            return RestoreItem(data, data.parts, data.contents, resolve, ids, now, magazineBonus);
        }

        private static ItemInstance RestoreNested(NestedItemCheckpoint data, Func<string, ItemDefinition> resolve,
            HashSet<Guid> ids, double now) =>
            data?.HasValidShape != true ? null : RestoreItem(data, Array.Empty<NestedItemCheckpoint>(),
                Array.Empty<NestedItemCheckpoint>(), resolve, ids, now, 0);

        private static ItemInstance RestoreItem(ItemCheckpointValues data, NestedItemCheckpoint[] parts,
            NestedItemCheckpoint[] contents, Func<string, ItemDefinition> resolve, HashSet<Guid> ids, double now, int magazineBonus)
        {
            if (string.IsNullOrEmpty(data.definition) || !Guid.TryParseExact(data.id, "N", out var id) ||
                id == Guid.Empty || !ids.Add(id)) return null;
            if (data.logisticsCatalogRecord && data.luckyDrawCatalogRecord) return null;
            string lookupId = data.logisticsCatalogRecord ? DevelopmentSupplySchedule.CatalogSupplyRecordSavePrefix + data.definition :
                data.luckyDrawCatalogRecord ? LuckyDrawReward.ExclusiveSavePrefix + data.definition : data.definition;
            var definition = resolve(lookupId);
            if (definition == null || (data.logisticsCatalogRecord && !DevelopmentSupplySchedule.IsCatalogSupplyRecord(definition)) ||
                (data.luckyDrawCatalogRecord && !LuckyDrawReward.IsExclusiveRecord(definition)))
                return null;
            bool primary = definition.Kind == ItemKind.Primary;
            bool box = definition.Kind == ItemKind.MagazineBox;
            if ((!primary && (data.loaded != 0 || data.rounds != 0 || data.malfunction)) ||
                !CheckpointNumber.Time(data.malfunctionRemaining) ||
                data.malfunctionRemaining > ItemInstance.GameMalfunctionRecoverySeconds + .000001 ||
                (!data.malfunction && data.malfunctionRemaining != 0) ||
                (!primary && !definition.IsDisplayEquipment && parts.Length != 0) ||
                (!box && (data.boxAcquired || contents.Length != 0)) || data.loaded is < 0 or > 1 ||
                data.rounds < 0 || (data.loaded == 0 && data.rounds != 0) ||
                (definition.Effect == ItemEffect.FlareTool ? data.charges is < 1 or > EquipmentContent.LightToolCharges : data.charges != 0) ||
                !CheckpointNumber.Time(data.reuseRemaining) || (definition.Reusable ? data.reuseRemaining > definition.Cooldown + .000001 : data.reuseRemaining != 0) ||
                !data.ValidTemporaryShield(definition) ||
                !CheckpointNumber.Time(data.installationMaximum) || !CheckpointNumber.Time(data.installationHealth) ||
                !CheckpointNumber.Time(data.installationEnergy) ||
                (data.installationState ? !definition.Installation.HasValue || data.installationMaximum <= 0 ||
                    data.installationHealth > data.installationMaximum : data.installationMaximum != 0 ||
                    data.installationHealth != 0 || data.installationEnergy != 0))
                return null;

            var item = new ItemInstance(definition, restoredId: id)
            {
                Charges = data.charges, boxAcquired = data.boxAcquired,
                ReuseReadyAt = CheckpointNumber.Deadline(data.reuseRemaining, now),
                ShieldReadyAt = CheckpointNumber.Deadline(data.shieldReady, now),
                ShieldExpiresAt = CheckpointNumber.Deadline(data.shieldExpires, now), ShieldRemaining = data.shieldRemaining,
                InstallationMaximum = data.installationState ? data.installationMaximum : null,
                InstallationHealth = data.installationState ? data.installationHealth : null,
                InstallationEnergy = data.installationState ? data.installationEnergy : null
            };
            if (data.malfunction)
                item.RestoreGameMalfunction(now, data.malfunctionRemaining > 0
                    ? data.malfunctionRemaining : GameMalfunctionRecoverySeconds);
            foreach (var partData in parts)
            {
                var part = RestoreNested(partData, resolve, ids, now);
                if (part?.Definition.Part is not PartStats stats || item.Attached(stats.Class) != null ||
                    !item.Definition.SupportsInventoryPart(part.Definition)) return null;
                item.ExchangePart(stats.Class, part);
            }
            foreach (var magazineData in contents)
            {
                var magazine = RestoreNested(magazineData, resolve, ids, now);
                if (magazine?.Definition.Kind != ItemKind.Magazine) return null;
                item.PutMagazine(magazine);
            }
            if (data.rounds > item.MagazineCapacity + magazineBonus) return null;
            item.LoadedMagazines = data.loaded;
            item.LoadedRounds = data.rounds;
            return item;
        }
    }

    internal sealed partial class UnitInventory
    {
        internal InventoryCheckpoint CaptureInventory(double now) => new()
        {
            slots = slots.Select(slot => new InventorySlotCheckpoint { items = slot.Select(item => item.CaptureItem(now)).ToArray() }).ToArray(),
            displayEquipment = DisplayEquipment == null ? null : new[] { DisplayEquipment.CaptureItem(now) },
            pendingSlot = pendingSlot, useRemaining = pendingSlot >= 0 ? CheckpointNumber.Remaining(completesAt, now) : 0,
            detachingPart = detaching.HasValue ? (int)detaching.Value : -1,
            automaticRecoveryPending = automaticRecoveryPending, suppressedRecovery = suppressedRecovery
        };

        internal static UnitInventory RestoreStorage(InventorySlotCheckpoint[] rows,
            Func<string, ItemDefinition> resolve, HashSet<Guid> ids, double now) =>
            RestoreContainer(CreateStorage(), rows, resolve, ids, now);

        internal static UnitInventory RestoreCargoPack(InventorySlotCheckpoint[] rows,
            Func<string, ItemDefinition> resolve, HashSet<Guid> ids, double now) =>
            RestoreContainer(CreateCargoPack(), rows, resolve, ids, now);

        private int CheckpointGeneralStackLimit(ItemDefinition definition) =>
            Math.Max(GeneralStackLimit(definition), definition.CheckpointStackLimit);

        private static UnitInventory RestoreContainer(UnitInventory storage, InventorySlotCheckpoint[] rows,
            Func<string, ItemDefinition> resolve, HashSet<Guid> ids, double now)
        {
            if (rows?.Length != storage.Capacity) return null;
            for (int slot = 0; slot < rows.Length; slot++)
            {
                var saved = rows[slot]?.items;
                if (saved == null) return null;
                foreach (var row in saved)
                {
                    var item = ItemInstance.FromCheckpoint(row, resolve, ids, now, storage.isCargo ? 50 : 0);
                    if (item == null || (!storage.isCargo && !CanStoreInContainer(item.Definition)) ||
                        saved.Length > storage.CheckpointGeneralStackLimit(item.Definition) ||
                        (storage.At(slot) is ItemInstance first && !first.Definition.SameDefinition(item.Definition))) return null;
                    storage.StoreAt(slot, item);
                }
            }
            return storage;
        }

        internal static UnitInventory FromCheckpoint(InventoryCheckpoint data, string role, bool recover, bool bandolier,
            Func<string, ItemDefinition> resolve, HashSet<Guid> ids, double now, UnitProgression developmentLogistics = null,
            int developmentStackBonus = 0, int supplyManagementStackBonus = 0)
        {
            if (developmentLogistics != null && role != DevelopmentRoleCatalog.LogisticsRoleId) return null;
            if (data?.slots?.Length != SlotCount || data.pendingSlot is < -1 or >= SlotCount ||
                data.detachingPart is < -1 or >= ItemInstance.PartSlotCount || (data.detachingPart >= 0 && data.pendingSlot != PrimarySlot) ||
                (data.suppressedRecovery & ~RecoveryItem.All) != 0 ||
                !CheckpointNumber.Time(data.useRemaining) ||
                (data.pendingSlot < 0 && (data.useRemaining != 0 || data.automaticRecoveryPending != RecoveryItem.None))) return null;
            var result = new UnitInventory(GeneralSlots, SlotCount, role, recover, bandolier, supplyTraining: developmentLogistics)
            {
                DevelopmentStackBonus = developmentStackBonus,
                SupplyManagementStackBonus = supplyManagementStackBonus
            };
            for (int slot = 0; slot < SlotCount; slot++)
            {
                var saved = data.slots[slot]?.items;
                if (saved == null || (slot >= PrimarySlot && saved.Length > 1)) return null;
                // Preserve member stacks saved before their item limits were reduced.
                foreach (var itemData in saved)
                {
                    var item = ItemInstance.FromCheckpoint(itemData, resolve, ids, now,
                        slot == PrimarySlot && bandolier ? 50 : 0);
                    var definition = item?.Definition;
                    if (definition == null || !definition.Compatible(role)) return null;
                    if (slot == ReserveSlot ? definition.Kind != ItemKind.Magazine :
                        slot == PrimarySlot ? definition.Kind != ItemKind.Primary :
                        slot == ArmorSlot ? definition.Kind != ItemKind.Armor :
                        (definition.Kind is ItemKind.Primary or ItemKind.Armor or ItemKind.Magazine) ||
                        saved.Length > result.CheckpointGeneralStackLimit(definition) ||
                        (result.At(slot) is ItemInstance first && !first.Definition.SameDefinition(definition))) return null;
                    result.StoreAt(slot, item);
                }
            }
            if (data.displayEquipment is { Length: > 1 }) return null;
            if (data.displayEquipment is { Length: 1 })
            {
                var displayed = ItemInstance.FromCheckpoint(data.displayEquipment[0], resolve, ids, now, 0);
                if (displayed?.Definition.IsDisplayEquipment != true || !displayed.Definition.Compatible(role)) return null;
                result.DisplayEquipment = displayed;
                displayed.Owner = result;
            }
            result.suppressedRecovery = data.suppressedRecovery;
            if (data.pendingSlot >= 0)
            {
                var pending = result.At(data.pendingSlot);
                if (data.detachingPart >= 0)
                {
                    var part = (PartClass)data.detachingPart;
                    if (result.HostForPart(part)?.Attached(part) == null) return null;
                }
                else if (pending == null || pending.Definition.Kind is ItemKind.CatalogPreview or ItemKind.InventoryOnly)
                    return null;
                if (data.automaticRecoveryPending != RecoveryItem.None &&
                    (data.pendingSlot >= GeneralSlots || data.detachingPart >= 0 ||
                     AutomaticRecoveryItems.Classify(pending.Definition) != data.automaticRecoveryPending ||
                     data.useRemaining > pending.Definition.UseTime)) return null;
                result.automaticRecoveryPending = data.automaticRecoveryPending;
                result.pendingSlot = data.pendingSlot;
                result.completesAt = now + data.useRemaining;
                result.detaching = data.detachingPart < 0 ? null : (PartClass)data.detachingPart;
            }
            return result;
        }
    }
}
