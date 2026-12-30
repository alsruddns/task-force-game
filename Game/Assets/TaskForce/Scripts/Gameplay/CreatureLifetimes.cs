using System;
using System.Collections.Generic;

namespace TaskForce.Rts
{
    internal sealed class CreatureLifetimes
    {
        private readonly Dictionary<Guid, (int Grade, bool InWave)> active = new();

        internal bool Contains(Guid id) => active.ContainsKey(id);

        internal bool TryRegister(Guid id, int grade, double health, MonsterSpawnSource source) =>
            id != Guid.Empty && grade is >= 1 and <= 4 && CheckpointNumber.Time(health) && health > 0 &&
            active.TryAdd(id, (grade, source == MonsterSpawnSource.Wave));

        internal bool Remove(Guid id, SurvivalWaveRun waves)
        {
            if (!active.Remove(id, out var life)) return false;
            if (life.InWave) waves?.RecordDefeat(life.Grade);
            return true;
        }
    }
}
