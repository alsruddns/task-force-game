using System;
using System.Collections.Generic;
using UnityEngine;

namespace TaskForce.Rts
{
    public sealed partial class Encounter
    {
        internal bool TryArmHiveSummon(Combatant owner, double now, double firstDelay)
        {
            // The first deadline is supplied by the encounter policy once it is approved.
            if (!IsActiveHiveMother(owner) || owner.HiveSummonDueAt.HasValue || !CheckpointNumber.Time(firstDelay) ||
                !CheckpointNumber.Time(now + firstDelay)) return false;

            owner.HiveSummonDueAt = now + firstDelay;
            return true;
        }

        internal bool TryFulfillHiveSummon(Combatant owner, double now, IReadOnlyList<(string Definition, Vector3 Point)> placement)
        {
            if (!IsActiveHiveMother(owner) || !CheckpointNumber.Time(now) ||
                owner.HiveSummonDueAt is not double due || now < due ||
                placement?.Count != owner.Monster.SummonCount) return false;

            // Validate the entire supplied plan before it enters the ordinary factory.
            var batch = new (MonsterDefinition Definition, Vector3 Point)[placement.Count];
            for (int i = 0; i < batch.Length; i++)
            {
                var entry = placement[i];
                var definition = MonsterCatalog.Live.Find(entry.Definition);
                if (definition is not { CanSpawn: true, Grade: 2 } ||
                    !supportMap.Bounds.Contains(MapRoute.Flat(entry.Point)) ||
                    !TryResolveSpawnPoint(entry.Point, out var resolved) ||
                    !supportMap.Bounds.Contains(MapRoute.Flat(resolved))) return false;

                batch[i] = (definition, resolved);
            }

            // Every entry has passed SpawnResolved's ground definition gate and map placement checks.
            foreach (var entry in batch)
            {
                var child = SpawnResolved(entry.Point, monster: entry.Definition);
                child.HiveSummonOwnerId = owner.WorldEntityId;
                CreatureLives.TryRegister(child.WorldEntityId, child.MonsterGrade, child.CurrentHealth, MonsterSpawnSource.HiveSummon);
            }
            owner.HiveSummonDueAt = now + owner.Monster.SummonInterval;
            return true;
        }

        private bool IsActiveHiveMother(Combatant owner) =>
            !MatchEnded && supportMap != null && owner != null && owner.Alive && owner.SpawnWave > 0 &&
            owner.Monster?.SummonCount > 0 && CreatureLives.Contains(owner.WorldEntityId);
    }
}
