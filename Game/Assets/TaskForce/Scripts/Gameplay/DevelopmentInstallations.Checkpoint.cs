using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace TaskForce.Rts
{
    [Serializable]
    internal sealed class DevelopmentInstallationSnapshot
    {
        internal int Owner;
        internal InstallationCheckpoint Site;
    }

    [Serializable]
    internal sealed class DevelopmentInstallationOrderSnapshot
    {
        internal int Owner, Slot;
        internal Guid Item, Target;
        internal Vector3 Point;
        internal float Yaw;
        internal double Remaining;
        [System.Runtime.Serialization.OptionalField] internal bool Repair;
    }

    internal sealed partial class DevelopmentRoster
    {
        internal (DevelopmentInstallationSnapshot Snapshot, ItemInstance Item, UnitInventory Storage)[] InstallationRestore;
        internal DevelopmentInstallationOrderSnapshot[] InstallationOrderRestore;
        internal FacilityRetrievalPolicy FacilityRetrieval { get; set; }

        internal DevelopmentInstallationSnapshot[] CaptureInstallations(Func<Vector3, int> floor) =>
            Installations.Select(site =>
            {
                int owner = site.Owner.DeploymentMember.Id;
                var snapshot = site.CaptureInstallation(Clock, floor(site.transform.position));
                snapshot.owner = owner.ToString(System.Globalization.CultureInfo.InvariantCulture);
                snapshot.charging = InstallationCharging.Where(entry => entry.Value == site)
                    .Select(entry => entry.Key.ToString(System.Globalization.CultureInfo.InvariantCulture)).ToArray();
                return new DevelopmentInstallationSnapshot { Owner = owner, Site = snapshot };
            }).ToArray();

        internal DevelopmentInstallationOrderSnapshot[] CaptureInstallationOrders(IReadOnlyList<SquadUnit> units) =>
            InstallationOrders.Where(entry => KeepInstallationOrder(entry.Key, entry.Value, units))
                .Select(entry => new DevelopmentInstallationOrderSnapshot
                {
                    Owner = entry.Key, Slot = entry.Value.Slot, Point = entry.Value.Point, Yaw = entry.Value.Yaw,
                    Item = entry.Value.Item?.InstanceId ?? Guid.Empty, Target = entry.Value.Target?.EntityId ?? Guid.Empty,
                    Remaining = CheckpointNumber.Remaining(entry.Value.EndsAt, Clock),
                    Repair = entry.Value.Action == Encounter.InstallationAction.Repair
                }).ToArray();

        private bool KeepInstallationOrder(int owner, Encounter.InstallationOrder order, IReadOnlyList<SquadUnit> units)
        {
            if (order.Action == Encounter.InstallationAction.Repair)
                return order.Target is { Active: true } target && target.Health < target.MaximumHealth && states[owner].Energy > 0;
            if (order.Action == Encounter.InstallationAction.Recover) return order.Target?.Recoverable == true;
            if (order.Action != Encounter.InstallationAction.Place || !Encounter.IsLandSupportKit(order.Item?.Definition.Installation))
                return true;
            return units.Any(unit => unit.DeploymentMember.Id == owner && !unit.HasExtracted &&
                Encounter.CanContinueSupportKitPlacement(unit.Inventory, unit.transform.position, order));
        }

        private bool PrepareInstallationRestore(DevelopmentTrainingCheckpoint saved, Func<string, ItemDefinition> resolve,
            Func<Vector3, bool> validPoint, Map01Layout map, HashSet<Guid> ids)
        {
            if (saved.Installations == null || saved.InstallationOrders == null) return false;
            InstallationRestore = new (DevelopmentInstallationSnapshot, ItemInstance, UnitInventory)[saved.Installations.Length];
            var owners = new HashSet<int>();
            var barricadeCounts = new Dictionary<int, int>();
            var signals = new HashSet<int>();
            var tanks = new HashSet<int>();
            for (int i = 0; i < saved.Installations.Length; i++)
            {
                var row = saved.Installations[i];
                var site = row?.Site;
                var definition = site?.item == null ? null : resolve(site.item.definition);
                if (site == null || !states.TryGetValue(row.Owner, out var ownerState) ||
                    !MapFloorRules.TryResolveAreaFloor(map, site.position, out int floor) || floor != site.floor ||
                    !UniqueId(site.id, ids) || site.baseMaximum != site.maximum || site.recoveryPlanned) return false;
                if (site.kind == InstallationKind.ReconRadar)
                {
                    var rules = ownerState.Design?.Signal;
                    int learned = ownerState.Progression.SkillRank(GrowthSkill.W);
                    if (rules == null || learned == 0 || site.owner != row.Owner.ToString(System.Globalization.CultureInfo.InvariantCulture) ||
                        !site.ValidTrainingSignal(rules) || !signals.Add(row.Owner) ||
                        !rules.radius.Take(learned).Contains(site.revealRadius)) return false;
                    InstallationRestore[i] = (row, null, null);
                    continue;
                }
                if (site.kind == InstallationKind.TrainingTankSupport)
                {
                    if (site.tankWalkingPosition || !string.IsNullOrEmpty(site.occupant)) return false;
                    var rules = ownerState.Design?.TankSupport;
                    if (rules == null || ownerState.Progression.SkillRank(GrowthSkill.W) == 0 || ownerState.TankSummonCooldown > 0 ||
                        site.owner != row.Owner.ToString(System.Globalization.CultureInfo.InvariantCulture) ||
                        !site.ValidTrainingTankSupport(rules, ownerState.Progression.SkillRank(GrowthSkill.E)) || !tanks.Add(row.Owner)) return false;
                    InstallationRestore[i] = (row, null, null);
                    continue;
                }
                if (!site.Valid) return false;
                if (!site.usesItem)
                {
                    barricadeCounts.TryGetValue(row.Owner, out int count);
                    if (site.item != null || site.kind != InstallationKind.Barricade || count >= Encounter.BarricadeLimit ||
                        !ownerState.ValidBuiltBarricadeHealth(site.maximum)) return false;
                    barricadeCounts[row.Owner] = count + 1;
                    InstallationRestore[i] = (row, null, null);
                    continue;
                }
                if (!UnitCommand.DevelopmentSupportKit(definition) || site.kind != definition.Installation ||
                    (!site.resources.Present && site.maximum != definition.Magnitude)) return false;
                var item = ItemInstance.FromCheckpoint(site.item, resolve, ids, 0, 0);
                if (item == null) return false;
                var storage = site.kind == InstallationKind.SupplyStorage ? UnitInventory.RestoreStorage(site.storage,
                    id =>
                    {
                        var stored = resolve(id);
                        return UnitCommand.DevelopmentStorageItem(stored) ? stored : null;
                    }, ids, 0) : null;
                if (site.kind == InstallationKind.SupplyStorage && storage == null) return false;
                foreach (string id in site.charging)
                {
                    if (!int.TryParse(id, out int owner) || !owners.Add(owner) || !states.TryGetValue(owner, out var state) ||
                        !state.CanExerciseRecovery || state.Health <= 0 || state.Inventory.IsUsing || site.energy <= 0) return false;
                }
                InstallationRestore[i] = (row, item, storage);
            }

            foreach (var order in saved.InstallationOrders)
            {
                if (order == null || !owners.Add(order.Owner) || !states.TryGetValue(order.Owner, out var state) ||
                    state.Health <= 0 || state.Inventory.IsUsing || !CheckpointNumber.Time(order.Remaining)) return false;
                if (order.Repair && (order.Target == Guid.Empty ||
                    state.Member.RoleId != ClassSkills.Engineer || !ClassSkills.InstallationRepair.TryRank(state.Progression, out _) ||
                    order.Remaining != 0 || state.Energy <= 0)) return false;
                if (order.Target != Guid.Empty)
                {
                    var target = Array.Find(saved.Installations, row => row.Site.id == order.Target.ToString("N"));
                    if (order.Item != Guid.Empty || target == null ||
                        (!order.Repair && !FacilityRetrieval.For(target.Site.kind).AllowsRemaining(order.Remaining))) return false;
                }
                else
                {
                    if (!validPoint(order.Point) || !float.IsFinite(order.Yaw)) return false;
                    if (UnitCommand.IsTrainingSignalSlot(order.Slot))
                    {
                        var rules = state.Design?.Signal;
                        int rank = -order.Slot - GrowthInvestment.Limit;
                        if (rules == null || order.Item != Guid.Empty || signals.Contains(order.Owner) ||
                            rank > state.Progression.SkillRank(GrowthSkill.W) || order.Remaining > rules.preparation) return false;
                        continue;
                    }
                    if (order.Slot < 0)
                    {
                        barricadeCounts.TryGetValue(order.Owner, out int count);
                        if (order.Item != Guid.Empty || count >= Encounter.BarricadeLimit ||
                            !state.ValidPendingBarricade(order.Slot, order.Remaining)) return false;
                        continue;
                    }
                    if ((uint)order.Slot >= state.Inventory.Capacity) return false;
                    var reserved = state.Inventory.At(order.Slot);
                    if (!UnitCommand.DevelopmentSupportKit(reserved?.Definition) || reserved.InstanceId != order.Item ||
                        order.Remaining > reserved.Definition.Duration) return false;
                    var origin = Array.Find(saved.Members, member => member.Id == order.Owner).Position;
                    if (!MapFloorRules.TryResolveAreaFloor(map, origin, out int ownerFloor) ||
                        !MapFloorRules.TryResolveAreaFloor(map, order.Point, out int targetFloor) ||
                        ownerFloor != targetFloor) return false;
                }
            }

            InstallationOrderRestore = saved.InstallationOrders;
            return true;
        }
    }

    public sealed partial class UnitCommand
    {
        private bool ApplyDevelopmentInstallations()
        {
            var roster = trainingRoster;
            foreach (var (row, item, storage) in roster.InstallationRestore)
            {
                var owner = trainingUnits.Find(unit => unit.DeploymentMember.Id == row.Owner);
                if (!CreateDevelopmentInstallation(owner, item, row.Site.position, row.Site.yaw, row.Site, storage)) return false;
                foreach (string id in row.Site.charging)
                    roster.InstallationCharging.Add(int.Parse(id, System.Globalization.CultureInfo.InvariantCulture), roster.Installations[^1]);
            }
            foreach (var row in roster.InstallationOrderRestore)
            {
                var owner = trainingUnits.Find(unit => unit.DeploymentMember.Id == row.Owner);
                var order = row.Slot < 0 && row.Target == Guid.Empty
                    ? IsTrainingSignalSlot(row.Slot) ? TrainingSignalOrder(row.Slot, row.Point, row.Yaw, roster.Clock + row.Remaining)
                        : DevelopmentBarricadeOrder(row.Slot, row.Point, row.Yaw, roster.Clock + row.Remaining)
                    : row.Target == Guid.Empty
                        ? Encounter.InstallationOrder.Place(row.Slot, owner.Inventory.At(row.Slot), row.Point, row.Yaw, roster.Clock)
                        : Encounter.InstallationOrder.Recover(roster.Installations.Find(site => site.EntityId == row.Target), roster.Clock);
                if (row.Repair) order.Action = Encounter.InstallationAction.Repair;
                else if (order.Action == Encounter.InstallationAction.Recover && !order.Target.Recoverable) continue;
                order.EndsAt = roster.Clock + row.Remaining;
                roster.InstallationOrders.Add(row.Owner, order);
            }
            roster.InstallationRestore = null;
            roster.InstallationOrderRestore = null;
            return true;
        }
    }
}
