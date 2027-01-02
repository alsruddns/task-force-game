using UnityEngine;

namespace TaskForce.Rts
{
    public sealed partial class UnitCommand
    {
        internal static readonly InstallationKind[] SandboxInstallationKinds =
        {
            InstallationKind.SupplyStorage, InstallationKind.RestSite, InstallationKind.FieldInfirmary, InstallationKind.Campfire,
            InstallationKind.Light, InstallationKind.Generator
        };

        private static ItemDefinition SandboxInstallationDefinition(InstallationKind kind) => kind switch
        {
            InstallationKind.SupplyStorage => EquipmentContent.Find("supply-storage"),
            InstallationKind.RestSite => EquipmentContent.Find("rest-site"),
            InstallationKind.FieldInfirmary => EquipmentContent.Find("field-infirmary"),
            InstallationKind.Campfire => EquipmentContent.Find("campfire"),
            InstallationKind.Light => EquipmentContent.Find("placed-light"),
            InstallationKind.Generator => EquipmentContent.Find("generator"),
            _ => null
        };

        internal InstallationKind SandboxInstallationChoice { get; private set; } = InstallationKind.SupplyStorage;
        private Encounter.InstallationOrder sandboxInstallationOrder;
        private MapFloorRules ownedSandboxFloors;
        private Light sandboxLightPreview;
        internal event System.Action SandboxInstallationResourceChanged;
        internal bool SandboxGeneratorCharging { get; private set; }
        internal MapFloorRules SandboxPlacementFloors => FloorRules ?? ownedSandboxFloors;
        internal InstalledStructure SandboxInstallation { get; private set; }
        internal bool SandboxInstallationAiming { get; private set; }
        internal bool SandboxInstallationWorking => sandboxInstallationOrder != null;
        internal bool SandboxHasInstallationItem => SandboxMember?.Inventory?.Count(SandboxInstallationDefinition(SandboxInstallationChoice).Id) > 0;
        internal bool SandboxCanGrantInstallationKit
        {
            get
            {
                var definition = SandboxInstallationDefinition(SandboxInstallationChoice);
                return SandboxMember?.Inventory?.Count(definition.Id) < definition.StackLimit;
            }
        }
        internal bool SandboxCanRetrieveInstallation => SandboxInstallation?.Recoverable == true &&
            CanReachSandboxInstallation() && SandboxInstallation.HasSupportRecoverySpace(SandboxMember.Inventory);

        internal void SelectSandboxInstallation(InstallationKind kind)
        {
            if (!AcceptsSandboxInput || SandboxInstallation != null || SandboxInstallationAiming || SandboxInstallationWorking ||
                SandboxMember.Inventory.IsUsing || SandboxInstallationDefinition(kind) == null) return;
            SandboxInstallationChoice = kind;
            ReportSandboxSupply("SandboxSupplyChoose");
        }

        internal void GrantSandboxInstallation()
        {
            if (!AcceptsSandboxInput || SandboxInstallation != null || !SandboxCanGrantInstallationKit || SandboxInstallationWorking ||
                SandboxInstallationAiming || SandboxMember.Inventory.IsUsing) return;
            var definition = SandboxInstallationDefinition(SandboxInstallationChoice);
            if (definition?.Installation != SandboxInstallationChoice) return;
            ReportSandboxSupply(SandboxMember.Inventory.TryStore(new ItemInstance(definition))
                ? "SandboxStorageGranted" : "InventoryFull");
        }

        internal void AimSandboxInstallation()
        {
            if (!AcceptsSandboxInput || SandboxInstallation != null || !SandboxHasInstallationItem || SandboxInstallationWorking ||
                SandboxMonsterPreviewAiming || SandboxMember.Inventory.IsUsing) return;
            SandboxInstallationAiming = true;
            ReportSandboxSupply("SandboxStorageChoosePoint");
        }

        internal void ConfirmSandboxInstallation(Vector3? point)
        {
            if (!AcceptsSandboxInput || !SandboxInstallationAiming) return;
            var inventory = SandboxMember.Inventory;
            double now = Time.timeAsDouble;
            if (point is not Vector3 position || inventory.IsUsing || !CanPlaceSandboxInstallation(position, now))
            {
                ReportSandboxSupply("SandboxStorageInvalidPoint");
                return;
            }

            string definitionId = SandboxInstallationDefinition(SandboxInstallationChoice).Id;
            for (int slot = 0; slot < inventory.Capacity; slot++)
            {
                var item = inventory.At(slot);
                if (item?.Definition.Id != definitionId) continue;
                SandboxInstallationAiming = false;
                SandboxMember.Navigation.Stop();
                sandboxInstallationOrder = Encounter.InstallationOrder.Place(slot, item, position, 0, now);
                ReportSandboxSupply("InventoryInstalling");
                return;
            }
            CancelSandboxInstallationWork();
        }

        internal void BeginSandboxInstallationRecovery()
        {
            if (!AcceptsSandboxInput || SandboxInstallationWorking || SandboxMember.Inventory.IsUsing) return;
            if (!SandboxCanRetrieveInstallation)
            {
                ReportSandboxSupply(SandboxInstallation?.Storage?.StorageEmpty == false
                    ? "SandboxStorageNotEmpty" : "SandboxStorageBlocked");
                return;
            }
            SandboxMember.Navigation.Stop();
            SandboxGeneratorCharging = false;
            sandboxInstallationOrder = Encounter.InstallationOrder.Recover(SandboxInstallation, Time.timeAsDouble);
            ReportSandboxSupply("InstallationRecovering");
        }

        internal void TransferSandboxStorage(bool deposit)
        {
            if (!AcceptsSandboxInput || SandboxInstallationWorking || SandboxInstallation?.Storage == null) return;
            if (!CanReachSandboxInstallation())
            {
                ReportSandboxSupply("SandboxStorageBlocked");
                return;
            }
            var bag = SandboxMember.Inventory;
            var container = SandboxInstallation.Storage;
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

        internal bool SandboxCanToggleLight => AcceptsSandboxInput && !SandboxInstallationWorking &&
            SandboxMember.Inventory is { IsUsing: false } &&
            SandboxInstallation is { Kind: InstallationKind.Light, Active: true } light &&
            (light.LightOn || light.Energy > 0);

        internal void ToggleSandboxLight()
        {
            if (!SandboxCanToggleLight) return;
            SandboxInstallation.ToggleLight();
            RefreshSandboxLightPreview();
        }

        private void RefreshSandboxLightPreview()
        {
            if (sandboxLightPreview != null) sandboxLightPreview.enabled = SandboxInstallation.LightOn;
            SandboxInstallationResourceChanged?.Invoke();
        }

        internal void ToggleSandboxGeneratorCharging()
        {
            if (!AcceptsSandboxInput || SandboxInstallationWorking || SandboxMember.Inventory.IsUsing ||
                SandboxInstallation is not { Kind: InstallationKind.Generator, Active: true } generator) return;
            if (SandboxGeneratorCharging)
            {
                CancelSandboxInstallationWork();
                return;
            }

            if (!CanReachSandboxInstallation() || generator.Energy <= 0 || SandboxRecovery.Energy >= SandboxRecoveryMaximum.Energy)
            {
                ReportSandboxSupply("SandboxGeneratorUnavailable");
                return;
            }

            SandboxMember.Navigation.Stop();
            SandboxGeneratorCharging = true;
            ReportSandboxSupply("InstallationCharging");
        }

        internal bool CancelSandboxInstallationWork()
        {
            if (!SandboxInstallationAiming && !SandboxInstallationWorking && !SandboxGeneratorCharging) return false;
            SandboxGeneratorCharging = false;
            SandboxInstallationAiming = false;
            sandboxInstallationOrder = null;
            ReportSandboxSupply("SandboxStorageCancelled");
            return true;
        }

        internal void AdvanceSandboxInstallations(double now, float seconds)
        {
            if (SandboxInstallation is { Active: true } installation && installation.ExpiresAt <= now)
            {
                installation.Remove();
                ReportSandboxSupply("SandboxCampfireExpired");
            }
            AdvanceSandboxInstallationState(seconds);
            CompleteSandboxInstallationOrder(now);
        }

        private void CompleteSandboxInstallationOrder(double now)
        {
            var order = sandboxInstallationOrder;
            if (order == null || now < order.EndsAt) return;
            sandboxInstallationOrder = null;
            bool placed = order.Action == Encounter.InstallationAction.Place;
            var inventory = SandboxMember.Inventory;
            bool completed = placed
                ? CanPlaceSandboxInstallation(order.Point, now) &&
                    inventory.TryPlaceSandboxInstallation(order.Slot, order.Item, item => CreateSandboxInstallation(item, order.Point, now))
                : order.Target == SandboxInstallation && SandboxCanRetrieveInstallation && order.Target.TryRecoverTo(inventory);
            ReportSandboxSupply(completed ? placed ? "SandboxStoragePlaced" : "SandboxStorageRecovered" : "SandboxStorageBlocked");
        }

        private void AdvanceSandboxInstallationState(float seconds)
        {
            var value = SandboxInstallation;
            if (value?.Active != true || seconds <= 0) return;
            if (value.Kind == InstallationKind.Light)
            {
                int previousEnergy = Mathf.CeilToInt((float)value.Energy);
                bool previousState = value.LightOn;
                value.Advance(seconds);
                if (previousState != value.LightOn || previousEnergy != Mathf.CeilToInt((float)value.Energy))
                    RefreshSandboxLightPreview();
                return;
            }
            if (value.Kind == InstallationKind.Generator)
            {
                AdvanceSandboxGenerator(value, seconds);
                return;
            }
            value.Advance(seconds);
            var (radius, rate) = value.RecoveryArea;
            if (rate <= 0 || (value.Kind == InstallationKind.Campfire && SandboxWeather != WeatherKind.Snow) ||
                (value.transform.position - SandboxMember.transform.position).sqrMagnitude > radius * radius) return;
            var maximum = SandboxRecoveryMaximum;
            var next = SandboxRecovery;
            if (value.Kind == InstallationKind.RestSite) next.Stamina = System.Math.Min(maximum.Stamina, next.Stamina + rate * seconds);
            if (value.Kind is InstallationKind.FieldInfirmary or InstallationKind.Campfire) next.Health = System.Math.Min(maximum.Health, next.Health + rate * seconds);
            if (next == SandboxRecovery) return;
            SandboxRecovery = next;
            SandboxRecoveryChanged?.Invoke();
        }

        private void AdvanceSandboxGenerator(InstalledStructure generator, float seconds)
        {
            int oldEnergy = Mathf.CeilToInt((float)generator.Energy);
            generator.Advance(seconds);
            if (SandboxGeneratorCharging)
            {
                var next = SandboxRecovery;
                double remaining = SandboxRecoveryMaximum.Energy - next.Energy;
                if (!CanReachSandboxInstallation() || SandboxMember.Inventory.IsUsing)
                {
                    CancelSandboxInstallationWork();
                }
                else
                {
                    double transferred = generator.TransferEnergy(System.Math.Min(remaining, generator.GeneratorChargeShare(seconds, 1)));
                    if (transferred > 0)
                    {
                        next.Energy += transferred;
                        SandboxRecovery = next;
                        SandboxRecoveryChanged?.Invoke();
                    }
                    if (remaining <= transferred || generator.Energy <= 0)
                    {
                        SandboxGeneratorCharging = false;
                        ReportSandboxSupply("SandboxSupplyChoose");
                    }
                }
            }
            if (oldEnergy != Mathf.CeilToInt((float)generator.Energy)) SandboxInstallationResourceChanged?.Invoke();
        }

        private bool CanPlaceSandboxInstallation(Vector3 point, double now) => SandboxInstallation == null &&
            Encounter.CanPlaceInstallationAt(SandboxPlacementFloors, SandboxMember.transform.position, point, now);

        private bool CanReachSandboxInstallation()
        {
            var floors = SandboxPlacementFloors;
            if (SandboxInstallation?.Active != true || SandboxMember == null || floors == null) return false;
            Vector3 origin = SandboxMember.transform.position;
            Vector3 target = SandboxInstallation.transform.position;
            return floors.FloorAt(origin) == floors.FloorAt(target) &&
                (target - origin).sqrMagnitude <= UnitInventory.TransferDistance * UnitInventory.TransferDistance;
        }

        private bool CreateSandboxInstallation(ItemInstance item, Vector3 point, double now)
        {
            var floors = SandboxPlacementFloors;
            var kind = item.Definition.Installation.Value;
            double expiresAt = kind == InstallationKind.Campfire ? now + EquipmentContent.CampfireLifetime : double.PositiveInfinity;
            if (floors.ReservePlacement(point, now, expiresAt, out var footprint) != MapPlacementResult.Placed)
                return false;
            var root = new GameObject("Sandbox " + kind);
            root.transform.SetParent(transform, false);
            root.transform.position = point;
            var body = GameObject.CreatePrimitive(PrimitiveType.Cube);
            body.transform.SetParent(root.transform, false);
            body.transform.localPosition = Vector3.up * .5f;
            float width = floors.PlacementWidth * .65f;
            body.transform.localScale = new Vector3(width, 1, width);
            body.GetComponent<BoxCollider>().enabled = false;
            SandboxInstallation = root.AddComponent<InstalledStructure>();
            SandboxInstallation.Initialize(null, kind, SandboxMember, item, item.InstallationMaximum ?? item.Definition.Magnitude,
                _ =>
                {
                    floors.ReleasePlacement(footprint);
                    SandboxInstallation = null;
                    sandboxLightPreview = null;
                }, retrieval: FacilityRetrievalPolicy.Read(mapPreview), recoveryMap: mapPreview);
            SandboxInstallation.SetExpiry(expiresAt, kind == InstallationKind.Campfire ? EquipmentContent.CampfireLifetime : 0);
            if (kind == InstallationKind.Light)
            {
                var preview = new GameObject("Sandbox Field Light Preview");
                preview.transform.SetParent(root.transform, false);
                preview.transform.localPosition = Vector3.up * 1.2f;
                sandboxLightPreview = preview.AddComponent<Light>();
                sandboxLightPreview.type = LightType.Point;
                sandboxLightPreview.shadows = LightShadows.None;
                sandboxLightPreview.enabled = false;
            }
            return true;
        }

        private void InitializeSandboxInstallation()
        {
            if (FloorRules != null) return;
            ownedSandboxFloors = gameObject.AddComponent<MapFloorRules>();
            ownedSandboxFloors.BindLayout(mapPreview, selection);
        }

        private void ResetSandboxInstallation()
        {
            SandboxInstallationAiming = false;
            sandboxInstallationOrder = null;
            SandboxInstallationChoice = InstallationKind.SupplyStorage;
            SandboxGeneratorCharging = false;
            if (SandboxInstallation != null) SandboxInstallation.Remove();
        }

        private void ClearSandboxInstallation()
        {
            ResetSandboxInstallation();
            if (ownedSandboxFloors == null) return;
            ownedSandboxFloors.enabled = false;
            Destroy(ownedSandboxFloors);
            ownedSandboxFloors = null;
        }
    }
}
