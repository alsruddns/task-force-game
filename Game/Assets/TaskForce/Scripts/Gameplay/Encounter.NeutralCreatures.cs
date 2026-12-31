using System;
using System.Collections.Generic;
using UnityEngine;

namespace TaskForce.Rts
{
    [Serializable]
    internal struct NeutralCreatureCheckpoint
    {
        public string id, definition;
        public MonsterHabitat habitat;
        public Vector3 anchor, destination;
        public float heightOffset;
        public bool moving;

        internal bool Valid => Guid.TryParseExact(id, "N", out var instance) && instance != Guid.Empty &&
            TryDefinition(definition, out var entry) && habitat == entry.Habitat &&
            (habitat == MonsterHabitat.Air ? heightOffset > 0f : heightOffset < 0f) &&
            ValidPoint(anchor) && (moving ? ValidDestination(destination) && !anchor.Equals(destination) : destination.Equals(Vector3.zero));

        internal Vector3 PositionAt(Vector3 point) => point + Vector3.up * heightOffset;

        internal bool ValidPoint(Vector3 point) => CheckpointNumber.Vector(point) && CheckpointNumber.Vector(PositionAt(point));

        internal bool ValidDestination(Vector3 point) => ValidPoint(point) && float.IsFinite((point - anchor).sqrMagnitude);

        internal bool Fits(Rect bounds) => bounds.Contains(MapRoute.Flat(anchor)) &&
            (!moving || bounds.Contains(MapRoute.Flat(destination)));

        internal static bool TryDefinition(string definition, out MonsterDefinition entry)
        {
            entry = MonsterCatalog.Live.Find(definition);
            return entry != null && (entry.Habitat is MonsterHabitat.Air or MonsterHabitat.Underground) &&
                entry.MovementStat > 0;
        }
    }

    public sealed partial class Encounter
    {
        private readonly Dictionary<string, CreatureNavigation> neutralCreatures = new(StringComparer.Ordinal);
        private readonly List<CreatureNavigation> movingNeutralCreatures = new();
        internal IReadOnlyDictionary<string, CreatureNavigation> NeutralCreatures => neutralCreatures;
        internal int MovingNeutralCreatureCount => movingNeutralCreatures.Count;

        internal CreatureNavigation SpawnNeutralCreature(string definition, Vector3 anchor, float heightOffset)
        {
            if (!CoreMatch || MatchEnded || supportMap == null ||
                !NeutralCreatureCheckpoint.TryDefinition(definition, out var entry)) return null;
            var state = new NeutralCreatureCheckpoint
            {
                id = Guid.NewGuid().ToString("N"), definition = definition, habitat = entry.Habitat,
                anchor = anchor, heightOffset = heightOffset
            };
            return state.Valid && state.Fits(supportMap.Bounds)
                ? CreateDirectCreature(MonsterCheckpoint.FromDirectMovement(state, entry, entry.Health, entry.Health), entry)
                : null;
        }

        internal bool MoveNeutralCreature(string id, Vector3 point)
        {
            if (MatchEnded || id == null || !neutralCreatures.TryGetValue(id, out var creature)) return false;
            bool wasMoving = creature.HasDestination;
            if ((wasMoving ? creature.Destination : creature.Snapshot.anchor).Equals(point)) return true;

            // Direct neutral routes commit only after the existing destination validation succeeds.
            if (!creature.SetDestination(point)) return false;
            if (!wasMoving && creature.HasDestination) movingNeutralCreatures.Add(creature);
            else if (wasMoving && !creature.HasDestination) movingNeutralCreatures.Remove(creature);
            return true;
        }

        internal bool RemoveNeutralCreature(string id)
        {
            if (!Guid.TryParseExact(id, "N", out var identity) ||
                !neutralCreatures.TryGetValue(id, out var creature) || !CreatureLives.Remove(identity, SurvivalWaves))
                return false;
            neutralCreatures.Remove(id);
            if (creature.HasDestination) movingNeutralCreatures.Remove(creature);
            creature.gameObject.SetActive(false);
            Destroy(creature.gameObject);
            return true;
        }

        internal void AdvanceNeutralCreatures(float delta)
        {
            // Each neutral follows its own fixed destination. A completed route can be removed without preserving queue order.
            for (int index = movingNeutralCreatures.Count - 1; index >= 0; index--)
            {
                var creature = movingNeutralCreatures[index];
                creature.Advance(delta);
                if (creature.HasDestination) continue;
                int last = movingNeutralCreatures.Count - 1;
                movingNeutralCreatures[index] = movingNeutralCreatures[last];
                movingNeutralCreatures.RemoveAt(last);
            }
        }

        private CreatureNavigation CreateDirectCreature(MonsterCheckpoint state, MonsterDefinition entry)
        {
            if (!CreatureLives.TryRegister(Guid.ParseExact(state.id, "N"), state.grade, state.health, state.source))
                return null;

            var movement = CreateCreatureRoot(entry.Id);
            movement.BindDirect(state, supportMap.Bounds, entry);
            neutralCreatures.Add(state.id, movement);
            if (movement.HasDestination) movingNeutralCreatures.Add(movement);
            movement.gameObject.SetActive(true);
            return movement;
        }
    }
}
