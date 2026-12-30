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

        internal DevelopmentInstallationOrderSnapshot[] CaptureInstallationOrders() =>
            InstallationOrders.Select(entry => new DevelopmentInstallationOrderSnapshot
            {
                Owner = entry.Key, Slot = entry.Value.Slot, Point = entry.Value.Point, Yaw = entry.Value.Yaw,
                Item = entry.Value.Item?.InstanceId ?? Guid.Empty, Target = entry.Value.Target?.EntityId ?? Guid.Empty,
                Remaining = CheckpointNumber.Remaining(entry.Value.EndsAt, Clock),
                Repair = entry.Value.Action == Encounter.InstallationAction.Repair
            }).ToArray();

        private bool PrepareInstallationRestore(DevelopmentTrainingCheckpoint saved, Func<string, ItemDefinition> resolve,
            Func<Vector3, bool> validPoint, HashSet<Guid> ids)
        {
            if (saved.Installations == null || saved.InstallationOrders == null) return false;
            InstallationRestore = new (DevelopmentInstallationSnapshot, ItemInstance, UnitInventory)[saved.Installations.Length];
            var owners = new HashSet<int>();
            for (int i = 0; i < saved.Installations.Length; i++)
            {
                var row = saved.Installations[i];
                var site = row?.Site;
                var definition = site?.item == null ? null : resolve(site.item.definition);
                if (site?.Valid != true || !states.ContainsKey(row.Owner) || !validPoint(site.position) ||
                    !UniqueId(site.id, ids) || !UnitCommand.DevelopmentSupportKit(definition) ||
                    site.kind != definition.Installation || site.maximum != definition.Magnitude ||
                    site.baseMaximum != site.maximum || !site.usesItem || site.recoveryPlanned) return false;
                var item = ItemInstance.FromCheckpoint(site.item, resolve, ids, 0, 0);
                if (item == null) return false;
                var storage = site.kind == InstallationKind.SupplyStorage ? UnitInventory.RestoreStorage(site.storage,
                    id =>
                    {
                        var stored = resolve(id);
                        return UnitCommand.DevelopmentFixedItem(stored) ? stored : null;
                    }, ids, 0) : null;
                if (site.kind == InstallationKind.SupplyStorage && storage == null) return false;
                foreach (string id in site.charging)
                {
                    if (!int.TryParse(id, out int owner) || !owners.Add(owner) || !states.TryGetValue(owner, out var state) ||
                        !state.CanExerciseRecovery || state.Health <= 0 || state.Inventory.IsUsing || site.energy <= 0) return false;
                }
                InstallationRestore[i] = (row, item, storage);
            }

            var repaired = new HashSet<Guid>();
            foreach (var order in saved.InstallationOrders)
            {
                if (order == null || !owners.Add(order.Owner) || !states.TryGetValue(order.Owner, out var state) ||
                    state.Health <= 0 || state.Inventory.IsUsing || !CheckpointNumber.Time(order.Remaining)) return false;
                if (order.Repair && (order.Target == Guid.Empty || !repaired.Add(order.Target) ||
                    state.Member.RoleId != ClassSkills.Engineer || !ClassSkills.InstallationRepair.TryRank(state.Progression, out _) ||
                    order.Remaining != 0 || state.Energy <= 0)) return false;
                if (order.Target != Guid.Empty)
                {
                    if (order.Item != Guid.Empty || order.Remaining > Encounter.InstallationRecoverySeconds ||
                        !saved.Installations.Any(row => row.Site.id == order.Target.ToString("N"))) return false;
                }
                else
                {
                    if ((uint)order.Slot >= state.Inventory.Capacity || !validPoint(order.Point) || !float.IsFinite(order.Yaw)) return false;
                    var reserved = state.Inventory.At(order.Slot);
                    if (!UnitCommand.DevelopmentSupportKit(reserved?.Definition) || reserved.InstanceId != order.Item ||
                        order.Remaining > reserved.Definition.Duration) return false;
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
                var order = row.Target == Guid.Empty
                    ? Encounter.InstallationOrder.Place(row.Slot, owner.Inventory.At(row.Slot), row.Point, row.Yaw, roster.Clock)
                    : Encounter.InstallationOrder.Recover(roster.Installations.Find(site => site.EntityId == row.Target), roster.Clock);
                if (row.Repair) order.Action = Encounter.InstallationAction.Repair;
                order.EndsAt = roster.Clock + row.Remaining;
                roster.InstallationOrders.Add(row.Owner, order);
            }
            roster.InstallationRestore = null;
            roster.InstallationOrderRestore = null;
            return true;
        }
    }
}
