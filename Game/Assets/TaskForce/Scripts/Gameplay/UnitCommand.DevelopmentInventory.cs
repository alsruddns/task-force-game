using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace TaskForce.Rts
{
    public sealed partial class UnitCommand
    {
        internal IReadOnlyList<SupplyCrate> DevelopmentFixedSupplies => trainingRoster?.FixedSupplies as IReadOnlyList<SupplyCrate>
            ?? System.Array.Empty<SupplyCrate>();
        internal IReadOnlyList<SupplyCrate> DevelopmentScheduledSupplies => trainingRoster?.ScheduledSupplies as IReadOnlyList<SupplyCrate>
            ?? System.Array.Empty<SupplyCrate>();
        internal IReadOnlyList<SupplyCrate> DevelopmentDroppedGear => trainingRoster?.DroppedGear as IReadOnlyList<SupplyCrate>
            ?? System.Array.Empty<SupplyCrate>();
        internal UnitInventory DevelopmentLocker => trainingRoster?.Locker;
        internal bool DevelopmentLockerAvailable => DevelopmentSkillMember is { Health: > 0, DevelopmentActionLocked: false } &&
            !DevelopmentTrainingPaused && trainingRoster.LockerPoint is Vector3 point &&
            UnitInventory.InTransferRange(selection.Selected[0].transform.position, point) &&
            SameDevelopmentInventoryFloor(selection.Selected[0].transform.position, point);

        private void PopulateDevelopmentFixedSupplies(DevelopmentRoster roster)
        {
            if (roster.FixedSuppliesPopulated) return;
            roster.FixedSuppliesPopulated = true;
            var placement = new MapSupplyPlacement(mapPreview);
            var supplies = settings.supplies;
            var occupied = new HashSet<Vector3>();
            var stations = new HashSet<Vector3>();
            var aid = ItemDefinition.ForSupply(supplies.treatment);

            foreach (var point in supplies.cratePositions ?? System.Array.Empty<Vector3>())
                TryAddFixed(aid, point, 1, 1);
            foreach (var row in supplies.equipment ?? System.Array.Empty<SupplySettings.EquipmentPlacement>())
            {
                if (row == null) continue;
                var definition = MapSupplyPlacement.FixedItem(supplies, row);
                if (definition?.Effect == ItemEffect.SupplyStorage)
                {
                    if (!roster.LockerPoint.HasValue && placement.TryResolve(row.position, row.floor, out var locker))
                        roster.LockerPoint = locker;
                    continue;
                }
                if (definition?.Kind == ItemKind.Armor && DevelopmentSupplySchedule.Allows(definition) &&
                    placement.TryResolve(row.position, row.floor, out var equipmentPoint)) stations.Add(equipmentPoint);
                TryAddFixed(definition, row.position, row.floor, row.quantity);
            }

            var points = stations.OrderBy(point => point.x).ThenBy(point => point.z).ThenBy(point => point.y).ToArray();
            roster.SupplySchedule = DevelopmentSupplySchedule.Start(mapPreview, points, roster.Environment,
                ResolveDevelopmentItem, supplies.pickupDistance);

            void TryAddFixed(ItemDefinition definition, Vector3 requested, int floor, int quantity)
            {
                if (!DevelopmentFixedItem(definition) || quantity < 1 ||
                    !placement.TryResolve(requested, floor, out var point) || !occupied.Add(point)) return;
                stations.Add(point);
                roster.FixedSupplies.Add(SupplyCrate.CreateBundle(point, definition, quantity, supplies.pickupDistance, SupplySource.Fixed));
            }
        }

        internal static bool DevelopmentFixedItem(ItemDefinition definition) =>
            UnitInventory.IsDevelopmentConsumable(definition) || DevelopmentSupportKit(definition) || DevelopmentLightItem(definition) ||
            definition?.Effect is ItemEffect.Backpack or ItemEffect.EnergyPack or ItemEffect.Medical or ItemEffect.NightVision or ItemEffect.Communications;

        internal static bool DevelopmentStorageItem(ItemDefinition definition) =>
            DevelopmentFixedItem(definition) || DevelopmentSupplySchedule.IsLooseRequestPart(definition) ||
                DevelopmentSupplySchedule.IsCatalogSupplyRecord(definition);

        internal static bool CanDropDevelopmentItem(ItemDefinition definition) =>
            DevelopmentStorageItem(definition) && !DevelopmentLightItem(definition);

        internal bool DropDevelopmentItem(int slot, int quantity, System.Guid expectedItem)
        {
            var member = DevelopmentSkillMember;
            if (DevelopmentTrainingPaused || developmentPanel?.InvestmentOpen == true || member == null ||
                (uint)slot >= UnitInventory.GeneralSlots || !CanHandleDevelopmentInventory(selection.Selected[0]))
                return false;

            var inventory = member.Inventory;
            var item = inventory.At(slot);
            if (inventory.IsUsing || item?.InstanceId != expectedItem || !CanDropDevelopmentItem(item.Definition) ||
                quantity <= 0 || quantity > inventory.Quantity(slot))
                return false;

            var unit = selection.Selected[0];
            var origin = unit.transform.position;
            if (!DevelopmentPointInMap(origin) || !unit.Navigation.TrySpawnPosition(origin, .35f, out var point) ||
                !DevelopmentPointInMap(point) || !SameDevelopmentInventoryFloor(origin, point))
                return false;

            var items = inventory.Drop(slot, quantity);
            if (items == null) return false;
            trainingRoster.DroppedGear.Add(new SupplyCrate(point, items, settings.supplies.pickupDistance, SupplySource.Dropped));
            return true;
        }

        internal bool CanSortDevelopmentInventory =>
            DevelopmentTrainingActive && !DevelopmentTrainingPaused && developmentPanel?.InvestmentOpen != true &&
            DevelopmentSkillMember is { } member && CanHandleDevelopmentInventory(selection.Selected[0]) &&
            !member.Inventory.IsUsing && !trainingRoster.InstallationOrders.ContainsKey(member.Member.Id);

        internal bool SortDevelopmentInventory() =>
            CanSortDevelopmentInventory && DevelopmentSkillMember.Inventory.SortGeneral(CanDropDevelopmentItem);

        internal static bool IsDevelopmentArmor(ItemDefinition definition) => definition?.Kind == ItemKind.Armor &&
            (definition.Id == InventoryCatalog.StartingArmorId || DevelopmentSupplySchedule.Allows(definition));

        internal bool DropDevelopmentArmor()
        {
            var member = DevelopmentSkillMember;
            if (DevelopmentTrainingPaused || member == null || !CanHandleDevelopmentInventory(selection.Selected[0])) return false;
            var point = selection.Selected[0].transform.position;
            if (DevelopmentSupplyFloors?.TryResolveAreaFloor(point, out _) != true) return false;
            if (!IsDevelopmentArmor(member.Inventory.At(UnitInventory.ArmorSlot)?.Definition)) return false;
            var armor = member.Inventory.Unequip(UnitInventory.ArmorSlot);
            if (armor == null) return false;
            trainingRoster.DroppedGear.Add(new SupplyCrate(point, armor, settings.supplies.pickupDistance, SupplySource.Dropped));
            return true;
        }

        internal SupplyActionResult UseDevelopmentItem(int slot)
        {
            if (DevelopmentTrainingPaused || DevelopmentSkillMember is not { Health: > 0 } member)
                return SupplyActionResult.SelectOneLivingMember;
            if (member.DevelopmentActionLocked) return SupplyActionResult.ActionBlocked;
            if (member.Inventory.DevelopmentManualItemPending || member.RevivalTarget.HasValue || member.PendingRadioSlot.HasValue ||
                trainingRoster.InstallationOrders.ContainsKey(member.Member.Id)) return SupplyActionResult.Treating;
            var result = member.BeginDevelopmentItem(slot);
            if (result is SupplyActionResult.Treating or SupplyActionResult.ItemApplied)
                ClearDevelopmentPointAim();
            return result;
        }

        internal bool CanCopyDevelopmentRecovery(DevelopmentRosterMember source, DevelopmentRosterMember target) =>
            !DevelopmentTrainingPaused && source != null && source == DevelopmentSkillMember &&
            target != null && source != target && source.Member.RoleId == target.Member.RoleId &&
            CanHandleDevelopmentInventory(selection.Selected[0]) &&
            CanHandleDevelopmentInventory(trainingUnits.Find(unit => unit.DeploymentMember == target.Member));

        internal bool CopyDevelopmentRecovery(DevelopmentRosterMember source, DevelopmentRosterMember target)
        {
            if (!CanCopyDevelopmentRecovery(source, target)) return false;
            target.CopyDevelopmentRecoveryOptions(source.RecoveryOptions);
            return true;
        }

        internal void AdvanceDevelopmentRecoveryItems()
        {
            if (!DevelopmentTrainingActive || DevelopmentTrainingPaused) return;
            foreach (var unit in trainingUnits)
            {
                if (!CanHandleDevelopmentInventory(unit)) continue;
                var member = trainingRoster.StateFor(unit.DeploymentMember);
                var navigation = unit.Navigation;
                bool reached = !navigation.HasDestination || navigation.PathFinished(out bool arrived) && arrived;
                bool busy = member.RevivalTarget.HasValue || member.PendingRadioSlot.HasValue ||
                    member.Logistics?.SupplyPending == true || trainingRoster.InstallationOrders.ContainsKey(member.Member.Id) ||
                    trainingRoster.InstallationCharging.ContainsKey(member.Member.Id) ||
                    member == DevelopmentSkillMember && !DevelopmentMapOrdersAvailable;
                member.AdvanceDevelopmentAutomaticRecovery(reached && !busy);
            }
        }

        internal bool CancelDevelopmentItem() => DevelopmentSkillMember?.CancelDevelopmentItem() == true;

        internal void CancelSelectedDevelopmentItems()
        {
            foreach (var unit in selection.Selected) CancelDevelopmentItems(unit);
        }

        private void CancelDevelopmentItems(SquadUnit unit)
        {
            if (trainingRoster == null || unit.DeploymentMember == null) return;
            var member = unit.DeploymentMember;
            var state = trainingRoster.StateFor(member);
            state?.CancelDevelopmentItem();
            state?.CancelRevival();
            state?.CancelRadioPreparation();
            trainingRoster.InstallationOrders.Remove(member.Id);
            trainingRoster.InstallationCharging.Remove(member.Id);
        }

        internal bool CanTakeDevelopmentMovementFrame => !DevelopmentTrainingPaused &&
            DevelopmentSkillMember is { Health: > 0, DevelopmentActionLocked: false, Inventory: { IsUsing: false } } &&
            !DevelopmentMovementFrameExists();

        private bool DevelopmentMovementFrameExists()
        {
            const string id = EquipmentContent.LightFrameId;
            return trainingRoster.Formation.Members.Any(member => trainingRoster.StateFor(member).Inventory.Count(id) > 0) ||
                DevelopmentLocker.Count(id) > 0 ||
                DevelopmentInstallations.Any(site => site.Storage is { } storage && storage.Count(id) > 0) ||
                DevelopmentDroppedGear.Any(crate => crate.MarkerItem?.Definition.Id == id);
        }

        internal bool TakeDevelopmentMovementFrame() => CanTakeDevelopmentMovementFrame &&
            DevelopmentSkillMember.Inventory.TryStore(new ItemInstance(InventoryCatalog.FindPickup(EquipmentContent.LightFrameId)));

        internal bool ToggleDevelopmentMovementFrame(int slot, System.Guid expected) =>
            !DevelopmentTrainingPaused && DevelopmentSkillMember is { Health: > 0, DevelopmentActionLocked: false } member &&
            member.ToggleMovementPracticeFrame(slot, expected);

        internal bool CanShareDevelopmentItem(int slot, int recipientId)
        {
            var selected = DevelopmentSkillMember;
            if (selected == null || DevelopmentTrainingPaused) return false;
            var source = selection.Selected[0];
            var recipient = trainingUnits.Find(unit => unit.DeploymentMember.Id == recipientId);
            if (!CanHandleDevelopmentInventory(source) || !CanHandleDevelopmentInventory(recipient) ||
                !source.Inventory.CanTransferTo(recipient.Inventory, slot, 1)) return false;

            var item = source.Inventory.At(slot)?.Definition;
            bool armor = slot == UnitInventory.ArmorSlot && IsDevelopmentArmor(item);
            if (!armor && !DevelopmentStorageItem(item)) return false;

            var origin = source.transform.position;
            var target = recipient.transform.position;
            return UnitInventory.InTransferRange(origin, target) && SameDevelopmentInventoryFloor(origin, target) &&
                (!Encounter.NeedsSupportTransferPath(slot, item) || source.Navigation.CanReachDirectly(target));
        }

        internal bool ShareDevelopmentItem(int slot, int recipientId) =>
            CanShareDevelopmentItem(slot, recipientId) &&
            DevelopmentSkillMember.Inventory.TransferTo(trainingUnits.Find(unit =>
                unit.DeploymentMember.Id == recipientId).Inventory, slot, 1);

        internal bool MoveDevelopmentLockerItem(int slot, bool deposit)
        {
            if (!DevelopmentLockerAvailable) return false;
            var pack = DevelopmentSkillMember.Inventory;
            var source = deposit ? pack : DevelopmentLocker;
            var target = deposit ? DevelopmentLocker : pack;
            return DevelopmentStorageItem(source.At(slot)?.Definition) && source.TransferStorageItem(target, slot);
        }

        private bool CanHandleDevelopmentInventory(SquadUnit unit) =>
            unit != null && unit.isActiveAndEnabled && !unit.HasExtracted && unit.Inventory?.HasEquipmentSlots == true &&
            trainingRoster.StateFor(unit.DeploymentMember) is { Health: > 0, PracticeInactive: false, DevelopmentActionLocked: false };

        private bool SameDevelopmentInventoryFloor(Vector3 a, Vector3 b) =>
            DevelopmentSupplyFloors is { } floors && floors.TryResolveAreaFloor(a, out int first) &&
            floors.TryResolveAreaFloor(b, out int second) && first == second;
    }
}
