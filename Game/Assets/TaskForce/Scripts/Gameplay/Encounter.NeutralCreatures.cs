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
            TryDesign(definition, out var design) && habitat == design.Habitat &&
            (habitat == MonsterHabitat.Air ? heightOffset > 0f : heightOffset < 0f) &&
            ValidPoint(anchor) && (moving ? ValidDestination(destination) && !anchor.Equals(destination) : destination.Equals(Vector3.zero));

        internal Vector3 PositionAt(Vector3 point) => point + Vector3.up * heightOffset;

        internal bool ValidPoint(Vector3 point) => CheckpointNumber.Vector(point) && CheckpointNumber.Vector(PositionAt(point));

        internal bool ValidDestination(Vector3 point) => ValidPoint(point) && float.IsFinite((point - anchor).sqrMagnitude);

        internal bool Fits(Rect bounds) => bounds.Contains(MapRoute.Flat(anchor)) &&
            (!moving || bounds.Contains(MapRoute.Flat(destination)));

        internal static bool TryDesign(string definition, out Map01MonsterDesign design)
        {
            design = Map01MonsterDesignCatalog.Find(definition);
            return design != null && (design.Habitat is MonsterHabitat.Air or MonsterHabitat.Underground) &&
                design.MovementStat is > 0;
        }
    }

    internal sealed class NeutralCreature
    {
        private NeutralCreatureCheckpoint state;
        private readonly float speed;

        internal Transform Transform { get; }
        internal NeutralCreatureCheckpoint Snapshot => state;
        internal string Id => state.id;

        internal NeutralCreature(Transform parent, NeutralCreatureCheckpoint saved, Map01MonsterDesign design)
        {
            state = saved;
            speed = design.MovementStat.Value * Map01Layout.MetersPerSecondPerStat;
            Transform = new GameObject(design.DisplayName).transform;
            Transform.SetParent(parent, false);
            Transform.position = state.PositionAt(state.anchor);
        }

        internal void MoveTo(Vector3 point)
        {
            state.moving = !state.anchor.Equals(point);
            state.destination = state.moving ? point : Vector3.zero;
        }

        internal void Advance(float delta)
        {
            if (!state.moving) return;
            state.anchor = Vector3.MoveTowards(state.anchor, state.destination, speed * delta);
            Transform.position = state.PositionAt(state.anchor);
            if (state.anchor.Equals(state.destination)) MoveTo(state.anchor);
        }
    }

    public sealed partial class Encounter
    {
        private readonly Dictionary<string, NeutralCreature> neutralCreatures = new(StringComparer.Ordinal);
        internal IReadOnlyDictionary<string, NeutralCreature> NeutralCreatures => neutralCreatures;

        internal NeutralCreature SpawnNeutralCreature(string definition, Vector3 anchor, float heightOffset)
        {
            if (!CoreMatch || MatchEnded || supportMap == null ||
                !NeutralCreatureCheckpoint.TryDesign(definition, out var design)) return null;
            var state = new NeutralCreatureCheckpoint
            {
                id = Guid.NewGuid().ToString("N"), definition = definition, habitat = design.Habitat,
                anchor = anchor, heightOffset = heightOffset
            };
            return state.Valid && state.Fits(supportMap.Bounds) ? CreateNeutralCreature(state, design) : null;
        }

        internal bool MoveNeutralCreature(string id, Vector3 point)
        {
            if (MatchEnded || supportMap == null || id == null || !neutralCreatures.TryGetValue(id, out var creature) ||
                !creature.Snapshot.ValidDestination(point) || !supportMap.Bounds.Contains(MapRoute.Flat(point))) return false;
            creature.MoveTo(point);
            return true;
        }

        internal bool RemoveNeutralCreature(string id)
        {
            if (id == null || !neutralCreatures.Remove(id, out var creature)) return false;
            creature.Transform.gameObject.SetActive(false);
            Destroy(creature.Transform.gameObject);
            return true;
        }

        private void AdvanceNeutralCreatures(float delta)
        {
            foreach (var creature in neutralCreatures.Values) creature.Advance(delta);
        }

        private NeutralCreature CreateNeutralCreature(NeutralCreatureCheckpoint state, Map01MonsterDesign design)
        {
            var creature = new NeutralCreature(transform, state, design);
            neutralCreatures.Add(state.id, creature);
            return creature;
        }
    }
}
