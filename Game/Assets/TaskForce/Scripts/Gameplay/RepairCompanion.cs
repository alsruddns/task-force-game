using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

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
        private const double HealthPerSecond = 30, EnergyPerSecond = 1;

        internal string Id { get; private set; }
        internal SquadUnit Owner { get; private set; }
        internal double Health { get; private set; }
        internal double Energy { get; private set; }
        internal InstalledStructure Installation { get; private set; }

        internal static bool ValidEnergy(double energy) => double.IsFinite(energy) && energy >= 0 && energy <= MaximumEnergy;

        internal void Initialize(RepairCompanionCheckpoint state, SquadUnit owner, InstalledStructure installation)
        {
            Id = state.id;
            Owner = owner;
            Health = state.health;
            Energy = state.energy;
            Installation = installation;
        }

        internal bool SetRepairTarget(InstalledStructure installation)
        {
            if (!CanRepair(installation)) return false;
            Installation = installation;
            return true;
        }

        internal void StopRepair() => Installation = null;

        private bool CanRepair(InstalledStructure installation) => installation != null && installation.Active &&
            Energy > 0 && installation.Health < installation.MaximumHealth &&
            (installation.transform.position - transform.position).sqrMagnitude <= RepairRadius * RepairRadius;

        internal void Advance(float seconds)
        {
            if (!CanRepair(Installation))
            {
                StopRepair();
                return;
            }

            double duration = Math.Min(seconds, Math.Min(Energy / EnergyPerSecond,
                (Installation.MaximumHealth - Installation.Health) / HealthPerSecond));
            Installation.Heal(HealthPerSecond * duration);
            Energy -= EnergyPerSecond * duration;
            if (!CanRepair(Installation)) StopRepair();
        }

        internal RepairCompanionCheckpoint Capture() => new()
        {
            id = Id, owner = Owner.UnitId, position = transform.position, health = Health, energy = Energy,
            installation = CanRepair(Installation) ? Installation.EntityId.ToString("N") : null
        };
    }

    public sealed partial class Encounter
    {
        internal const int RepairCompanionRoleLimit = 2;
        private readonly Dictionary<string, RepairCompanion> repairCompanions = new(StringComparer.Ordinal);
        internal IReadOnlyDictionary<string, RepairCompanion> RepairCompanions => repairCompanions;

        internal RepairCompanion RegisterRepairCompanion(SquadUnit owner, Vector3 position, double energy)
        {
            if (!CoreMatch || MatchEnded || owner == null || !squad.Contains(owner) ||
                !owner.TryGetComponent<Combatant>(out var actor) || !actor.CanUseSkill ||
                actor.ClassRole != ClassSkills.Engineer || supportMap == null ||
                !supportMap.Bounds.Contains(MapRoute.Flat(position))) return null;
            int limit = Math.Min(RepairCompanionRoleLimit, owner.Progression.SkillRank(GrowthSkill.R));
            if (repairCompanions.Values.Count(unit => unit.Owner == owner) >= limit) return null;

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
            var root = new GameObject("Repair Companion");
            root.transform.SetParent(transform, false);
            root.transform.position = state.position;
            var companion = root.AddComponent<RepairCompanion>();
            companion.Initialize(state, owner, installation);
            repairCompanions.Add(state.id, companion);
            return companion;
        }

        internal bool BeginCompanionRepair(RepairCompanion companion, InstalledStructure installation) =>
            !MatchEnded && companion != null && repairCompanions.TryGetValue(companion.Id, out var registered) &&
            registered == companion && installations.Contains(installation) && companion.SetRepairTarget(installation);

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
