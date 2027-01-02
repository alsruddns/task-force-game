using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.AI;

namespace TaskForce.Rts
{
    [Serializable]
    internal sealed class RepairCompanionCheckpoint
    {
        public string id, owner, installation;
        public Vector3 position;
        public double health, energy;

        internal bool Valid => CheckpointNumber.Vector(position) &&
            double.IsFinite(health) && health > 0 && health <= RepairCompanion.MaximumHealth &&
            RepairCompanion.ValidEnergy(energy);
    }

    internal sealed class RepairCompanion : MonoBehaviour
    {
        internal const double MaximumHealth = 200, MaximumEnergy = 250;
        private const float RepairRadius = 30;
        private const double HealthPerSecond = 30, EnergyPerSecond = 1, IdleEnergyPerSecond = 1.5;

        internal string Id { get; private set; }
        internal SquadUnit Owner { get; private set; }
        internal double Health { get; private set; }
        internal double Energy { get; private set; }
        internal InstalledStructure Installation { get; private set; }
        private Encounter encounter;
        private Vector3[] path;
        private int nextCorner;
        private Vector3 targetAtPlan;
        internal bool Approaching => path != null;
        internal (double Health, double Energy) ResourceFlow =>
            CanTargetRepair(Installation) && AtContact(Installation)
                ? (HealthPerSecond, -EnergyPerSecond)
                : (0, Energy < MaximumEnergy ? IdleEnergyPerSecond : 0);

        internal static bool ValidEnergy(double energy) => double.IsFinite(energy) && energy >= 0 && energy <= MaximumEnergy;

        internal void Initialize(Encounter encounter, RepairCompanionCheckpoint state, SquadUnit owner, InstalledStructure installation)
        {
            this.encounter = encounter;
            Id = state.id;
            Owner = owner;
            Health = state.health;
            Energy = state.energy;
            if (installation != null) SetRepairTarget(installation);
        }

        private bool CanTargetRepair(InstalledStructure installation) => installation != null && installation.Active &&
            Energy > 0 && installation.Health < installation.MaximumHealth &&
            encounter.SameSupportFloor(transform.position, installation.transform.position) &&
            (installation.transform.position - transform.position).sqrMagnitude <= RepairRadius * RepairRadius;

        private bool AtContact(InstalledStructure installation) =>
            encounter.CanWorkAtInstallation(transform.position, installation.transform.position,
                installation.Kind, installation.transform.eulerAngles.y);

        internal bool SetRepairTarget(InstalledStructure installation)
        {
            if (!CanTargetRepair(installation)) return false;
            if (!AtContact(installation))
            {
                if (!TryPlanApproach(installation)) return false;
            }
            else path = null;
            Installation = installation;
            return true;
        }

        internal void StopRepair()
        {
            Installation = null;
            path = null;
        }

        private NavMeshQueryFilter WalkingFilter
        {
            get
            {
                var template = Owner.Navigation.Agent;
                return new NavMeshQueryFilter { agentTypeID = template.agentTypeID, areaMask = template.areaMask };
            }
        }

        private bool TryPlanApproach(InstalledStructure target)
        {
            var floors = encounter.PlacementFloors;
            if (floors == null) return false;
            var filter = WalkingFilter;
            Vector3 origin = transform.position;
            Vector3 center = target.transform.position;
            float yaw = target.transform.eulerAngles.y;
            if (!NavMesh.SamplePosition(origin, out var from, .5f, filter) || !floors.AllowsMoveSnap(origin, from.position))
                return false;

            var solution = new NavMeshPath();
            foreach (var point in encounter.InstallationApproaches(origin, center, target.Kind, yaw))
            {
                if (!NavMesh.SamplePosition(point, out var end, .5f, filter) ||
                    !floors.AllowsMoveSnap(point, end.position) ||
                    !encounter.CanWorkAtInstallation(end.position, center, target.Kind, yaw) ||
                    !NavMesh.CalculatePath(from.position, end.position, filter, solution) ||
                    solution.status != NavMeshPathStatus.PathComplete) continue;

                path = solution.corners;
                nextCorner = 0;
                targetAtPlan = center;
                return true;
            }
            return false;
        }

        private void WalkTowardRepair(float seconds)
        {
            if ((path == null || (targetAtPlan - Installation.transform.position).sqrMagnitude > .01f) &&
                !TryPlanApproach(Installation))
            {
                StopRepair();
                return;
            }

            // This marker walks using the owner's ordinary walking speed; it has no separate movement tuning.
            float remaining = Owner.Navigation.WalkSpeed * seconds;
            var filter = WalkingFilter;
            while (remaining > 0 && nextCorner < path.Length)
            {
                var from = transform.position;
                var target = path[nextCorner];
                var next = Vector3.MoveTowards(from, target, remaining);
                if (!encounter.SameSupportFloor(next, Installation.transform.position) ||
                    NavMesh.Raycast(from, next, out _, filter))
                {
                    StopRepair();
                    return;
                }
                float distance = Vector3.Distance(from, next);
                if (distance == 0 && next != target) break;
                transform.position = next;
                remaining -= distance;
                if (next == target) nextCorner++;
            }
            if (AtContact(Installation)) path = null;
            else if (nextCorner >= path.Length) StopRepair();
        }

        internal void Advance(float seconds)
        {
            double repairSeconds = 0;
            if (CanTargetRepair(Installation))
            {
                if (AtContact(Installation))
                {
                    path = null;
                    repairSeconds = Math.Min(seconds, Math.Min(Energy / EnergyPerSecond,
                        (Installation.MaximumHealth - Installation.Health) / HealthPerSecond));
                    Installation.Heal(HealthPerSecond * repairSeconds);
                    Energy -= EnergyPerSecond * repairSeconds;
                }
                else WalkTowardRepair(seconds);
            }
            if (!CanTargetRepair(Installation)) StopRepair();
            Energy = Math.Min(MaximumEnergy, Energy + IdleEnergyPerSecond * (seconds - repairSeconds));
        }

        internal RepairCompanionCheckpoint Capture() => new()
        {
            id = Id, owner = Owner.UnitId, position = transform.position, health = Health, energy = Energy,
            installation = CanTargetRepair(Installation) ? Installation.EntityId.ToString("N") : null
        };
    }

    public sealed partial class Encounter
    {
        internal const int SupportCompanionRoleLimit = 2;
        private readonly Dictionary<string, RepairCompanion> repairCompanions = new(StringComparer.Ordinal);
        internal IReadOnlyDictionary<string, RepairCompanion> RepairCompanions => repairCompanions;

        internal RepairCompanion RegisterRepairCompanion(SquadUnit owner, Vector3 position, double energy)
        {
            int ownedRepairs = repairCompanions.Values.Count(unit => unit.Owner == owner);
            if (!CanRegisterSupportCompanion(owner, position, ownedRepairs)) return null;

            // Energy is supplied by the caller. Registering a world object does not initialize an R skill charge.
            var state = new RepairCompanionCheckpoint
            {
                id = Guid.NewGuid().ToString("N"), position = position,
                health = RepairCompanion.MaximumHealth, energy = energy
            };
            return state.Valid ? CreateRepairCompanion(state, owner, null) : null;
        }

        private RepairCompanion CreateRepairCompanion(RepairCompanionCheckpoint state, SquadUnit owner,
            InstalledStructure installation)
        {
            var root = CreateSupportCompanionRoot("Repair Companion", state.position, PrimitiveType.Sphere);
            var companion = root.AddComponent<RepairCompanion>();
            companion.Initialize(this, state, owner, installation);
            repairCompanions.Add(state.id, companion);
            return companion;
        }

        internal bool BeginCompanionRepair(RepairCompanion companion, InstalledStructure installation) =>
            !MatchEnded && companion != null && repairCompanions.TryGetValue(companion.Id, out var registered) &&
            registered == companion && IsAlliedRepairTarget(installation) &&
            IsRegisteredRepairTarget(installation) && companion.SetRepairTarget(installation);

        internal bool RemoveRepairCompanion(string id)
        {
            if (id == null || !repairCompanions.Remove(id, out var companion)) return false;
            companion.StopRepair();
            companion.gameObject.SetActive(false);
            Destroy(companion.gameObject);
            return true;
        }

    }
}
