using UnityEngine;

namespace TaskForce.Rts
{
    public sealed partial class UnitCommand
    {
        private const string SandboxStorageId = "supply-storage";
        private Encounter.InstallationOrder sandboxStorageOrder;
        private MapFloorRules ownedSandboxFloors;
        internal MapFloorRules SandboxPlacementFloors => FloorRules ?? ownedSandboxFloors;
        internal InstalledStructure SandboxStorage { get; private set; }
        internal bool SandboxStorageAiming { get; private set; }
        internal bool SandboxStorageWorking => sandboxStorageOrder != null;
        internal bool SandboxHasStorageItem => SandboxMember?.Inventory?.Count(SandboxStorageId) > 0;
        internal bool SandboxCanRetrieveStorage => SandboxStorage?.Recoverable == true && CanReachSandboxStorage();

        internal void GrantSandboxStorage()
        {
            if (!AcceptsSandboxInput || SandboxStorage != null || SandboxHasStorageItem || SandboxStorageWorking) return;
            var definition = EquipmentContent.Find(SandboxStorageId);
            if (definition?.Installation != InstallationKind.SupplyStorage) return;
            ReportSandboxSupply(SandboxMember.Inventory.TryStore(new ItemInstance(definition))
                ? "SandboxStorageGranted" : "InventoryFull");
        }

        internal void AimSandboxStorage()
        {
            if (!AcceptsSandboxInput || SandboxStorage != null || !SandboxHasStorageItem || SandboxStorageWorking ||
                SandboxMember.Inventory.IsUsing) return;
            SandboxStorageAiming = true;
            ReportSandboxSupply("SandboxStorageChoosePoint");
        }

        internal void ConfirmSandboxStorage(Vector3? point)
        {
            if (!AcceptsSandboxInput || !SandboxStorageAiming) return;
            var inventory = SandboxMember.Inventory;
            double now = Time.timeAsDouble;
            if (point is not Vector3 position || inventory.IsUsing || !CanPlaceSandboxStorage(position, now))
            {
                ReportSandboxSupply("SandboxStorageInvalidPoint");
                return;
            }

            for (int slot = 0; slot < inventory.Capacity; slot++)
            {
                var item = inventory.At(slot);
                if (item?.Definition.Id != SandboxStorageId) continue;
                SandboxStorageAiming = false;
                SandboxMember.Navigation.Stop();
                sandboxStorageOrder = Encounter.InstallationOrder.Place(slot, item, position, 0, now);
                ReportSandboxSupply("InventoryInstalling");
                return;
            }
            CancelSandboxStorageWork();
        }

        internal void BeginSandboxStorageRecovery()
        {
            if (!AcceptsSandboxInput || SandboxStorageWorking || SandboxMember.Inventory.IsUsing) return;
            if (!SandboxCanRetrieveStorage)
            {
                ReportSandboxSupply(SandboxStorage?.Storage?.StorageEmpty == false
                    ? "SandboxStorageNotEmpty" : "SandboxStorageBlocked");
                return;
            }
            SandboxMember.Navigation.Stop();
            sandboxStorageOrder = Encounter.InstallationOrder.Recover(SandboxStorage, Time.timeAsDouble);
            ReportSandboxSupply("InstallationRecovering");
        }

        internal void TransferSandboxStorage(bool deposit)
        {
            if (!AcceptsSandboxInput || SandboxStorageWorking) return;
            if (!CanReachSandboxStorage())
            {
                ReportSandboxSupply("SandboxStorageBlocked");
                return;
            }
            var bag = SandboxMember.Inventory;
            var container = SandboxStorage.Storage;
            var source = deposit ? bag : container;
            var destination = deposit ? container : bag;
            for (int slot = 0; slot < source.Capacity; slot++)
            {
                if (source.At(slot) == null) continue;
                if (!source.TransferStorageItem(destination, slot)) continue;
                ReportSandboxSupply("SandboxStorageTransferred");
                return;
            }
            ReportSandboxSupply("SandboxStorageTransferUnavailable");
        }

        internal bool CancelSandboxStorageWork()
        {
            if (!SandboxStorageAiming && !SandboxStorageWorking) return false;
            SandboxStorageAiming = false;
            sandboxStorageOrder = null;
            ReportSandboxSupply("SandboxStorageCancelled");
            return true;
        }

        private void AdvanceSandboxStorage(double now)
        {
            var order = sandboxStorageOrder;
            if (order == null || now < order.EndsAt) return;
            sandboxStorageOrder = null;
            bool placed = order.Action == Encounter.InstallationAction.Place;
            var inventory = SandboxMember.Inventory;
            bool completed = placed
                ? CanPlaceSandboxStorage(order.Point, now) &&
                    inventory.TryPlaceSandboxStorage(order.Slot, order.Item, item => CreateSandboxStorage(item, order.Point, now))
                : order.Target == SandboxStorage && SandboxCanRetrieveStorage && order.Target.TryRecoverTo(inventory);
            ReportSandboxSupply(completed ? placed ? "SandboxStoragePlaced" : "SandboxStorageRecovered" : "SandboxStorageBlocked");
        }

        private bool CanPlaceSandboxStorage(Vector3 point, double now) => SandboxStorage == null &&
            Encounter.CanPlaceInstallationAt(SandboxPlacementFloors, SandboxMember.transform.position, point, now);

        private bool CanReachSandboxStorage()
        {
            var floors = SandboxPlacementFloors;
            if (SandboxStorage?.Active != true || SandboxMember == null || floors == null) return false;
            Vector3 origin = SandboxMember.transform.position;
            Vector3 target = SandboxStorage.transform.position;
            return floors.FloorAt(origin) == floors.FloorAt(target) &&
                (target - origin).sqrMagnitude <= UnitInventory.TransferDistance * UnitInventory.TransferDistance;
        }

        private bool CreateSandboxStorage(ItemInstance item, Vector3 point, double now)
        {
            var floors = SandboxPlacementFloors;
            if (floors.ReservePlacement(point, now, double.PositiveInfinity, out var footprint) != MapPlacementResult.Placed)
                return false;
            var root = new GameObject("Sandbox Supply Storage");
            root.transform.SetParent(transform, false);
            root.transform.position = point;
            var body = GameObject.CreatePrimitive(PrimitiveType.Cube);
            body.transform.SetParent(root.transform, false);
            body.transform.localPosition = Vector3.up * .5f;
            float width = floors.PlacementWidth * .65f;
            body.transform.localScale = new Vector3(width, 1, width);
            body.GetComponent<BoxCollider>().enabled = false;
            SandboxStorage = root.AddComponent<InstalledStructure>();
            SandboxStorage.Initialize(null, InstallationKind.SupplyStorage, SandboxMember, item, item.Definition.Magnitude,
                _ =>
                {
                    floors.ReleasePlacement(footprint);
                    SandboxStorage = null;
                });
            return true;
        }

        private void InitializeSandboxStorage()
        {
            if (FloorRules != null) return;
            ownedSandboxFloors = gameObject.AddComponent<MapFloorRules>();
            ownedSandboxFloors.BindLayout(mapPreview, selection);
        }

        private void ResetSandboxStorage()
        {
            SandboxStorageAiming = false;
            sandboxStorageOrder = null;
            if (SandboxStorage != null) SandboxStorage.Remove();
        }

        private void ClearSandboxStorage()
        {
            ResetSandboxStorage();
            if (ownedSandboxFloors == null) return;
            ownedSandboxFloors.enabled = false;
            Destroy(ownedSandboxFloors);
            ownedSandboxFloors = null;
        }
    }
}
