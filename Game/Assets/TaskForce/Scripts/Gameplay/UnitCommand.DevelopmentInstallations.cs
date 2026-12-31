using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace TaskForce.Rts
{
    public sealed partial class UnitCommand
    {
        private (int Owner, int Slot, ItemInstance Item)? installationAim;
        internal IReadOnlyList<InstalledStructure> DevelopmentInstallations =>
            trainingRoster?.Installations as IReadOnlyList<InstalledStructure> ?? Array.Empty<InstalledStructure>();
        internal bool DevelopmentInstallationAiming => installationAim.HasValue &&
            installationAim.Value.Owner == DevelopmentSkillMember?.Member.Id;
        internal bool DevelopmentInventoryLightAiming => DevelopmentInstallationAiming && DevelopmentLightItem(installationAim.Value.Item?.Definition);
        internal (bool Recovering, double Remaining)? DevelopmentInstallationProgress
        {
            get
            {
                var member = DevelopmentSkillMember;
                if (member == null || !trainingRoster.InstallationOrders.TryGetValue(member.Member.Id, out var order))
                    return null;
                return (order.Action == Encounter.InstallationAction.Recover, CheckpointNumber.Remaining(order.EndsAt, trainingRoster.Clock));
            }
        }

        internal static bool DevelopmentSupportKit(ItemDefinition item) =>
            item?.Installation is InstallationKind.RestSite or InstallationKind.FieldInfirmary or InstallationKind.SupplyStorage
                or InstallationKind.Light or InstallationKind.Generator or InstallationKind.Campfire or InstallationKind.Barricade;

        internal static bool DevelopmentLightItem(ItemDefinition item) =>
            item?.Effect is ItemEffect.Flare or ItemEffect.FlareTool;

        internal bool AimDevelopmentInstallation(int slot)
        {
            var member = DevelopmentSkillMember;
            if (DevelopmentTrainingPaused || member is not { Health: > 0, DevelopmentActionLocked: false } || member.Inventory.DevelopmentManualItemPending ||
                (uint)slot >= member.Inventory.Capacity ||
                trainingRoster.InstallationOrders.ContainsKey(member.Member.Id)) return false;
            var item = member.Inventory.At(slot);
            if (!DevelopmentSupportKit(item?.Definition) && !DevelopmentLightItem(item?.Definition)) return false;
            ClearDevelopmentPointAim();
            member.Inventory.CancelAutomaticRecovery();
            installationAim = (member.Member.Id, slot, item);
            return true;
        }

        internal bool ConfirmDevelopmentInstallation(Vector3 point, float yaw = 0)
        {
            if (DevelopmentTrainingPaused || !DevelopmentInstallationAiming) return false;
            var (owner, slot, item) = installationAim.Value;
            var unit = selection.Selected[0];
            double now = trainingRoster.Clock;
            if (unit.Inventory.IsUsing || unit.HasExtracted || trainingRoster.InstallationOrders.ContainsKey(owner) ||
                !float.IsFinite(yaw)) return false;
            if (item == null) return IsTrainingSignalSlot(slot)
                ? PrepareDevelopmentTrainingSignal(unit, point, yaw, now) : PrepareDevelopmentBarricade(unit, point, yaw, now);
            if (unit.Inventory.At(slot) != item) return false;
            if (DevelopmentLightItem(item.Definition))
            {
                if (!PlaceDevelopmentLightArea(unit, slot, item, point, now)) return false;
                installationAim = null;
                InspectLatestDevelopmentReveal();
                return true;
            }
            if (!CanPlaceDevelopmentInstallation(unit, point, now, item.Definition.Installation, yaw)) return false;
            installationAim = null;
            unit.Navigation.Stop();
            trainingRoster.InstallationCharging.Remove(owner);
            trainingRoster.InstallationOrders.Add(owner, Encounter.InstallationOrder.Place(slot, item, point, yaw, now));
            return true;
        }

        private bool CanPlaceDevelopmentInstallation(SquadUnit unit, Vector3 point, double now, InstallationKind? kind = null, float yaw = 0)
        {
            var floors = DevelopmentSupplyFloors;
            var origin = unit.transform.position;
            if (!Encounter.IsLandSupportKit(kind)) return Encounter.CanPlaceInstallationAt(floors, origin, point, now, kind, yaw);
            return floors != null && Encounter.WithinInstallationPlacementReach(origin, point) &&
                floors.TryResolveAreaFloor(origin, out int originFloor) && floors.TryResolveAreaFloor(point, out int floor) &&
                originFloor == floor && floors.CheckTrainingLandSupportPlacement(point, now) == MapPlacementResult.Placed;
        }

        internal bool CancelDevelopmentInstallation()
        {
            if (DevelopmentInstallationAiming)
            {
                installationAim = null;
                return true;
            }
            return DevelopmentSkillMember is { } member &&
                (trainingRoster.InstallationOrders.Remove(member.Member.Id) | trainingRoster.InstallationCharging.Remove(member.Member.Id));
        }

        internal bool CanInteractDevelopmentInstallation(InstalledStructure site)
        {
            var member = DevelopmentSkillMember;
            return !DevelopmentTrainingPaused && member is { Health: > 0, DevelopmentActionLocked: false } && !member.Inventory.IsUsing &&
                !trainingRoster.InstallationOrders.ContainsKey(member.Member.Id) &&
                CanReachDevelopmentInstallation(selection.Selected[0], site);
        }

        private bool CanReachDevelopmentInstallation(SquadUnit unit, InstalledStructure site)
        {
            if (site == null || !site.Active || !trainingRoster.Installations.Contains(site)) return false;
            var point = site.transform.position;
            var origin = unit.transform.position;
            return UnitInventory.InTransferRange(origin, point) && SameDevelopmentInventoryFloor(origin, point) &&
                (site.Kind == InstallationKind.Barricade ||
                    unit.Navigation.TrySpawnPosition(point, .3f, out var contact) && SameDevelopmentInventoryFloor(point, contact) &&
                    unit.Navigation.CanReachDirectly(contact));
        }

        internal bool BeginDevelopmentInstallationRecovery(InstalledStructure site)
        {
            if (!CanInteractDevelopmentInstallation(site) || !site.Recoverable || IsDevelopmentSkillBarricade(site) ||
                !site.HasSupportRecoverySpace(DevelopmentSkillMember.Inventory)) return false;
            ClearDevelopmentPointAim();
            selection.Selected[0].Navigation.Stop();
            int owner = DevelopmentSkillMember.Member.Id;
            trainingRoster.InstallationCharging.Remove(owner);
            trainingRoster.InstallationOrders.Add(owner, Encounter.InstallationOrder.Recover(site, trainingRoster.Clock));
            return true;
        }

        internal bool TransferDevelopmentInstallationStorage(InstalledStructure site, int slot, bool deposit)
        {
            if (site?.Storage == null || !CanInteractDevelopmentInstallation(site)) return false;
            var pack = DevelopmentSkillMember.Inventory;
            var source = deposit ? pack : site.Storage;
            return DevelopmentStorageItem(source.At(slot)?.Definition) &&
                source.TransferStorageItem(deposit ? site.Storage : pack, slot);
        }

        internal bool DevelopmentInstallationRepairing => DevelopmentSkillMember is { } state &&
            trainingRoster.InstallationOrders.TryGetValue(state.Member.Id, out var order) &&
            order.Action == Encounter.InstallationAction.Repair;

        internal bool CanBeginDevelopmentRepair(InstalledStructure site) =>
            DevelopmentSkillMember is { Member: { RoleId: ClassSkills.Engineer } } member &&
            ClassSkills.InstallationRepair.TryRank(member.Progression, out _) && !member.NewSkillsSuppressed &&
            member.Energy > 0 && CanInteractDevelopmentInstallation(site) && site.Health < site.MaximumHealth;

        internal bool BeginDevelopmentRepair(InstalledStructure site)
        {
            if (!CanBeginDevelopmentRepair(site)) return false;
            ClearDevelopmentPointAim();
            selection.Selected[0].Navigation.Stop();
            int owner = DevelopmentSkillMember.Member.Id;
            trainingRoster.InstallationCharging.Remove(owner);
            trainingRoster.InstallationOrders.Add(owner, new Encounter.InstallationOrder
            {
                Action = Encounter.InstallationAction.Repair, Target = site
            });
            return true;
        }

        internal bool PrepareDevelopmentRepairFixture(InstalledStructure site)
        {
            return DevelopmentSkillMember?.Member.RoleId == ClassSkills.Engineer &&
                CanInteractDevelopmentInstallation(site) && site.SetDevelopmentRepairFixture();
        }

        internal void AdvanceDevelopmentInstallations(double seconds = 0)
        {
            if (!DevelopmentTrainingActive || DevelopmentTrainingPaused || trainingRoster.InstallationOrders.Count == 0) return;
            double now = trainingRoster.Clock;
            foreach (var unit in trainingUnits)
            {
                int owner = unit.DeploymentMember.Id;
                if (!trainingRoster.InstallationOrders.TryGetValue(owner, out var order)) continue;
                var state = trainingRoster.StateFor(unit.DeploymentMember);
                bool eligible = !unit.HasExtracted && state.Health > 0 && !state.DevelopmentActionLocked &&
                    !unit.Navigation.HasDestination && !unit.Inventory.IsUsing;
                if (order.Action == Encounter.InstallationAction.Repair)
                {
                    if (!eligible || !CanReachDevelopmentInstallation(unit, order.Target) ||
                        !state.AdvanceDevelopmentRepair(order.Target, seconds))
                        trainingRoster.InstallationOrders.Remove(owner);
                    continue;
                }
                if (eligible && order.Action == Encounter.InstallationAction.Place &&
                    Encounter.IsLandSupportKit(order.Item?.Definition.Installation))
                    eligible = Encounter.CanContinueSupportKitPlacement(unit.Inventory, unit.transform.position, order);
                if (eligible && order.Action == Encounter.InstallationAction.Recover)
                    eligible = order.Target?.Recoverable == true;
                if (eligible && now < order.EndsAt) continue;
                trainingRoster.InstallationOrders.Remove(owner);
                if (!eligible) continue;
                if (order.Action == Encounter.InstallationAction.Place)
                {
                    if (order.Item == null)
                    {
                        if (IsTrainingSignalSlot(order.Slot)) CompleteDevelopmentTrainingSignal(state, unit, order, now);
                        else CompleteDevelopmentBarricade(state, unit, order, now);
                    }
                    else if (CanPlaceDevelopmentInstallation(unit, order.Point, now, order.Item.Definition.Installation, order.Yaw))
                        unit.Inventory.TryPlaceDevelopmentSupport(order.Slot, order.Item,
                            item => CreateDevelopmentInstallation(unit, item, order.Point, order.Yaw));
                }
                else if (CanReachDevelopmentInstallation(unit, order.Target))
                    order.Target.TryRecoverTo(unit.Inventory);
            }
        }

        private bool CreateDevelopmentInstallation(SquadUnit owner, ItemInstance item, Vector3 point, float yaw,
            InstallationCheckpoint restored = null, UnitInventory storage = null, double barricadeHealth = 0, float signalRadius = 0,
            bool tankSupport = false)
        {
            var floors = DevelopmentSupplyFloors;
            bool signal = signalRadius > 0 || restored?.kind == InstallationKind.ReconRadar;
            var ownerState = trainingRoster.StateFor(owner.DeploymentMember);
            var rules = signal ? ownerState.Design.Signal : null;
            var tankRules = tankSupport || restored?.kind == InstallationKind.TrainingTankSupport ? ownerState.Design.TankSupport : null;
            var kind = tankRules != null ? InstallationKind.TrainingTankSupport : signal ? InstallationKind.ReconRadar : item?.Definition.Installation ?? InstallationKind.Barricade;
            bool barricade = kind == InstallationKind.Barricade;
            double expiresAt = kind == InstallationKind.Campfire
                ? trainingRoster.Clock + (restored?.remaining ?? EquipmentContent.CampfireLifetime)
                : signal ? trainingRoster.Clock + (restored?.remaining ?? rules.duration) : double.PositiveInfinity;
            if (floors == null || (restored != null && (!floors.TryResolveAreaFloor(point, out int floor) || floor != restored.floor)) ||
                floors.ReservePlacement(point, trainingRoster.Clock, expiresAt, out var footprint,
                    barricade: barricade, yaw: yaw, restoring: barricade && restored != null,
                    trainingLandSupport: signal || tankRules != null || Encounter.IsLandSupportKit(kind)) != MapPlacementResult.Placed)
                return false;
            var root = new GameObject("QA16 " + (item?.Definition.LabelKey ?? (tankRules != null ? "Qa21TankSupportObject" : signal ? "Qa21TrainingSignal" : ClassSkills.EngineerBarricade.LabelKey)));
            root.transform.SetParent(transform, false);
            root.transform.SetPositionAndRotation(point, Quaternion.Euler(0, yaw, 0));
            if (barricade) AttachDevelopmentBarricadeBody(root, floors.PlacementWidth);
            var site = root.AddComponent<InstalledStructure>();
            var roster = trainingRoster;
            site.Initialize(null, kind, owner, item, restored?.baseMaximum ?? (tankRules != null ? tankRules.health : signal ? rules.health : item == null ? barricadeHealth : item.Definition.Magnitude), value =>
            {
                floors.ReleasePlacement(footprint);
                roster.Installations.Remove(value);
                roster.RemoveInstallationCharging(value);
                if (tankRules != null) ownerState.ReleaseTrainingTankSupport(value);
                OnDevelopmentInstallationRemoved(roster, value);
            }, storage, roster.FacilityRetrieval);
            if (signal) site.SetReveal(restored?.revealRadius ?? signalRadius, expiresAt);
            else site.SetExpiry(expiresAt, restored?.resources.Present == true ? restored.resources.lifetime :
                kind == InstallationKind.Campfire ? EquipmentContent.CampfireLifetime : 0);
            if (tankRules != null)
            {
                site.InitializeTrainingTankSupport(tankRules, roster.Clock, restored);
                ownerState.TrainingTankSupport = site;
            }
            if (restored != null) site.RestoreInstallation(restored);
            roster.Installations.Add(site);
            return true;
        }

        private void StopDevelopmentInstallations()
        {
            installationAim = null;
            trainingRoster.InstallationOrders.Clear();
            trainingRoster.InstallationCharging.Clear();
            trainingRoster.InstallationContactFloor = null;
            while (trainingRoster.Installations.Count > 0)
                trainingRoster.Installations[^1].Remove();
        }
    }

    internal sealed partial class DevelopmentRoster
    {
        internal List<InstalledStructure> Installations { get; } = new();
        internal Dictionary<int, Encounter.InstallationOrder> InstallationOrders { get; } = new();

        internal float InstallationRecoveryAt(InstallationKind kind, Vector3 point)
        {
            var (radius, rate) = FacilityRecoverySettings.Read(Environment?.Map, kind);
            foreach (var site in Installations)
                if (site.Kind == kind && site.Active && (site.transform.position - point).sqrMagnitude <= radius * radius)
                    return rate;
            return 0;
        }
    }

    internal sealed partial class DevelopmentRosterMember
    {
        internal bool AdvanceDevelopmentRepair(InstalledStructure site, double seconds)
        {
            if (site.Health >= site.MaximumHealth || Energy <= 0) return false;
            double duration = Encounter.InstallationRepairDuration(site, Energy, seconds);
            if (duration > 0)
            {
                RestoreDevelopmentEnergy(-duration);
                site.Heal(Encounter.InstallationRepairHealthPerSecond * duration);
            }
            return site.Health < site.MaximumHealth && Energy > 0;
        }

        internal void ApplySupportInstallationRecovery(DevelopmentRoster roster, double seconds, bool snow)
        {
            if (navigation == null || Health <= 0 || roster.Installations.Count == 0) return;
            var point = navigation.transform.position;
            double healthRate = roster.InstallationRecoveryAt(InstallationKind.FieldInfirmary, point);
            if (snow) healthRate += roster.InstallationRecoveryAt(InstallationKind.Campfire, point);
            RestoreDevelopmentHealth(healthRate * seconds);
            if (!navigation.IsSprinting)
                navigation.RestoreStamina(roster.InstallationRecoveryAt(InstallationKind.RestSite, point) * (float)seconds);
        }
    }
}
