using System;
using System.Collections.Generic;

namespace TaskForce.Rts
{
    internal sealed class CreatureLifetimes
    {
        private readonly Dictionary<Guid, (int Grade, MonsterSpawnSource Source)> active = new();
        internal int ActiveHiveSummons { get; private set; }

        internal bool Contains(Guid id) => active.ContainsKey(id);

        internal bool TryRegister(Guid id, int grade, double health, MonsterSpawnSource source)
        {
            if (id == Guid.Empty || grade is < 1 or > 4 || !CheckpointNumber.Time(health) || health <= 0 ||
                (source == MonsterSpawnSource.HiveSummon && grade != 2) || !active.TryAdd(id, (grade, source))) return false;

            if (source == MonsterSpawnSource.HiveSummon) ActiveHiveSummons++;
            return true;
        }

        internal bool Remove(Guid id, SurvivalWaveRun waves, RoamingRun roaming = null)
        {
            if (!active.Remove(id, out var life)) return false;
            if (life.Source == MonsterSpawnSource.Wave) waves?.RecordDefeat(life.Grade);
            if (life.Source == MonsterSpawnSource.Roaming) roaming?.RecordDefeat();
            if (life.Source == MonsterSpawnSource.HiveSummon) ActiveHiveSummons--;
            return true;
        }
    }
}
