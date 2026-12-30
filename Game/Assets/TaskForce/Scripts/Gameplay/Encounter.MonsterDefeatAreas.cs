using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace TaskForce.Rts
{
    [Serializable]
    internal sealed class MonsterDefeatFieldCheckpoint
    {
        public string sourceId, definition;
        public Vector3 position;
        public int floor;
        public double remaining;

        internal bool Valid
        {
            get
            {
                var effect = Map01MonsterDesignCatalog.Find(definition)?.DefeatEffect ?? default;
                return floor > 0 && CheckpointNumber.Vector(position) && CheckpointNumber.Time(remaining) &&
                    remaining > 0 && remaining <= effect.Duration;
            }
        }
    }

    internal readonly struct MonsterDefeatArea
    {
        internal readonly Guid SourceId;
        internal readonly string Definition;
        internal readonly Vector3 Position;
        internal readonly int Floor;
        internal readonly MonsterDefeatEffect Effect;
        internal readonly double ExpiresAt;

        internal MonsterDefeatArea(Guid sourceId, string definition, Vector3 position, int floor,
            MonsterDefeatEffect effect, double expiresAt)
        {
            SourceId = sourceId;
            Definition = definition;
            Position = position;
            Floor = floor;
            Effect = effect;
            ExpiresAt = expiresAt;
        }

        internal bool Covers(Vector3 point) =>
            (MapRoute.Flat(point) - MapRoute.Flat(Position)).sqrMagnitude <= Effect.Radius * Effect.Radius;

        internal MonsterDefeatFieldCheckpoint Capture(double now) => new()
        {
            sourceId = SourceId.ToString("N"), definition = Definition, position = Position, floor = Floor,
            remaining = Math.Min(Effect.Duration, CheckpointNumber.Remaining(ExpiresAt, now))
        };
    }

    public sealed partial class Encounter
    {
        private readonly List<MonsterDefeatArea> monsterDefeatFields = new();
        internal IReadOnlyList<MonsterDefeatArea> MonsterDefeatFields => monsterDefeatFields;
        internal event Action<MonsterDefeatArea> MonsterDefeatPulse;

        // The defeat claim has already been consumed for this creature generation.
        private void ResolveMonsterDefeatArea(Combatant creature, double now)
        {
            if (creature.Monster == null || creature.Monster.DefeatEffect.Radius <= 0 || supportMap == null) return;

            var point = creature.transform.position;
            int floor = CheckpointFloor(point);
            if (!CheckpointPoint(point, floor)) return;

            var effect = creature.Monster.DefeatEffect;
            var area = new MonsterDefeatArea(creature.WorldEntityId, creature.Monster.Id, point, floor, effect, now + effect.Duration);
            // Recipient eligibility and field overlap are pending. Record only the approved geometric effect.
            if (effect.Duration > 0) monsterDefeatFields.Add(area);
            else MonsterDefeatPulse?.Invoke(area);
        }

        internal void ExpireMonsterDefeatFields(double now)
        {
            if (monsterDefeatFields.Count > 0) monsterDefeatFields.RemoveAll(field => field.ExpiresAt <= now);
        }

        private MonsterDefeatFieldCheckpoint[] CaptureMonsterDefeatFields(double now) =>
            monsterDefeatFields.Count == 0 ? null :
            monsterDefeatFields.Where(field => field.ExpiresAt > now).Select(field => field.Capture(now)).ToArray();

        private void RestoreMonsterDefeatFields(MonsterDefeatFieldCheckpoint[] saved, double now)
        {
            // World preview has validated IDs, the definition, geometry and remaining duration.
            monsterDefeatFields.Clear();
            if (saved == null) return;
            foreach (var row in saved)
                monsterDefeatFields.Add(new MonsterDefeatArea(Guid.ParseExact(row.sourceId, "N"), row.definition,
                    row.position, row.floor, Map01MonsterDesignCatalog.Find(row.definition).DefeatEffect, now + row.remaining));
        }
    }
}
