using System;
using System.Collections.Generic;
using UnityEngine;

namespace TaskForce.Rts
{
    public sealed partial class Encounter
    {
        internal const float HiveSummonRadius = 30;
        private const int HivePlacementAttemptsPerSlot = 20;

        private void ArmHiveSummon(Combatant owner, double now)
        {
            if (IsActiveHiveMother(owner) && !owner.HiveSummonDueAt.HasValue)
                owner.HiveSummonDueAt = now + owner.Monster.SummonInterval;
        }

        // Position, identity and the deadline are already saved on the owner. A due plan can be
        // rebuilt from them without consuming wave RNG or committing any unapproved creature types.
        internal bool TryPlanHiveSummonPositions(Combatant owner, double now, out Vector3[] positions)
        {
            positions = Array.Empty<Vector3>();
            if (!HiveSummonIsDue(owner, now)) return false;

            var center = owner.transform.position;
            var random = new CheckpointRandom(owner.WorldEntityId.GetHashCode());
            var unique = new HashSet<Vector3>();
            var result = new Vector3[owner.Monster.SummonCount];
            int count = 0;
            for (int attempt = 0; attempt < result.Length * HivePlacementAttemptsPerSlot && count < result.Length; attempt++)
            {
                float angle = (float)(random.NextDouble() * 2 * Math.PI);
                float distance = HiveSummonRadius * Mathf.Sqrt((float)random.NextDouble());
                var point = center + new Vector3(Mathf.Cos(angle) * distance, 0, Mathf.Sin(angle) * distance);
                if (TryResolveHiveSummonPoint(center, point, out var resolved) && unique.Add(resolved))
                    result[count++] = resolved;
            }
            if (count != result.Length) return false;
            positions = result;
            return true;
        }

        private bool HiveSummonIsDue(Combatant owner, double now) =>
            IsActiveHiveMother(owner) && CheckpointNumber.Time(now) &&
            owner.HiveSummonDueAt is double due && now >= due;

        private bool TryResolveHiveSummonPoint(Vector3 center, Vector3 point, out Vector3 resolved)
        {
            resolved = default;
            const float radiusSquared = HiveSummonRadius * HiveSummonRadius;
            return (point - center).sqrMagnitude <= radiusSquared &&
                supportMap.Bounds.Contains(MapRoute.Flat(point)) && TryResolveSpawnPoint(point, out resolved) &&
                supportMap.Bounds.Contains(MapRoute.Flat(resolved)) && (resolved - center).sqrMagnitude <= radiusSquared;
        }

        internal bool TryFulfillHiveSummon(Combatant owner, double now, IReadOnlyList<string> definitionIds)
        {
            if (!HiveSummonIsDue(owner, now) || !owner.CanSpendMonsterMana ||
                definitionIds?.Count != owner.Monster.SummonCount) return false;

            // A caller must supply the full approved roster before any locations reach the factory.
            var definitions = new MonsterDefinition[definitionIds.Count];
            for (int i = 0; i < definitions.Length; i++)
            {
                var definition = MonsterCatalog.Live.Find(definitionIds[i]);
                if (definition is not { CanSpawn: true, Grade: 2 }) return false;
                definitions[i] = definition;
            }
            if (!TryPlanHiveSummonPositions(owner, now, out var positions)) return false;

            RearmSilenceBeforePopulationGrowth();
            for (int i = 0; i < definitions.Length; i++)
            {
                var child = SpawnResolved(positions[i], monster: definitions[i]);
                child.HiveSummonOwnerId = owner.WorldEntityId;
                CreatureLives.TryRegister(child.WorldEntityId, child.MonsterGrade, child.CurrentHealth, MonsterSpawnSource.HiveSummon);
            }
            owner.TrySpendMonsterMana();
            owner.HiveSummonDueAt = now + owner.Monster.SummonInterval;
            return true;
        }

        private bool IsActiveHiveMother(Combatant owner) =>
            !MatchEnded && supportMap != null && owner != null && owner.Alive && owner.SpawnWave > 0 &&
            owner.Monster?.SummonCount > 0 && CreatureLives.Contains(owner.WorldEntityId);
    }
}
