using System;
using UnityEngine;

namespace TaskForce.Rts
{
    internal enum EnvironmentPartKind { Wall, Door, Window, Roof }
    internal enum EnvironmentPartState { Intact, Damaged, Removed }

    [Serializable]
    internal sealed class EnvironmentPartCheckpoint
    {
        public string id;
        public EnvironmentPartKind kind;
        public int maximum, damagedAt, durability;

        internal bool Valid => ValidDefinition(id, kind, maximum, damagedAt) && durability >= 0 && durability <= maximum;

        internal static bool ValidDefinition(string id, EnvironmentPartKind kind, int maximum, int damagedAt) =>
            Guid.TryParseExact(id, "N", out var key) && key != Guid.Empty &&
            Enum.IsDefined(typeof(EnvironmentPartKind), kind) && maximum > 0 &&
            damagedAt > 0 && damagedAt < maximum;
    }

    // Each visual root may hold its own authored colliders, sight markers and carving obstacles.
    [DisallowMultipleComponent]
    public sealed class EnvironmentPart : MonoBehaviour
    {
        [SerializeField] internal string partId;
        [SerializeField] internal EnvironmentPartKind kind;
        [SerializeField] internal int maximumDurability, damagedAt;
        [SerializeField] internal GameObject intact, damaged;
        internal int Durability { get; private set; }
        internal EnvironmentPartState State => Durability <= 0 ? EnvironmentPartState.Removed :
            Durability <= damagedAt ? EnvironmentPartState.Damaged : EnvironmentPartState.Intact;
        internal event Action<EnvironmentPart> StateChanged;

        internal bool ValidDefinition => UsableRoots &&
            EnvironmentPartCheckpoint.ValidDefinition(partId, kind, maximumDurability, damagedAt);
        private bool UsableRoots => intact != null && damaged != null && intact != damaged &&
            intact.transform != transform && damaged.transform != transform &&
            intact.transform.IsChildOf(transform) && damaged.transform.IsChildOf(transform) &&
            !intact.transform.IsChildOf(damaged.transform) && !damaged.transform.IsChildOf(intact.transform);

        private void Awake()
        {
            if (ValidDefinition) ResetToAuthored();
        }

        internal bool TrySetDurability(int value)
        {
            if (!ValidDefinition || value < 0 || value > maximumDurability || value == Durability) return false;
            Apply(value);
            StateChanged?.Invoke(this);
            return true;
        }

        internal EnvironmentPartCheckpoint Capture() => Capture(Durability);
        private EnvironmentPartCheckpoint Capture(int value) => new()
        {
            id = partId, kind = kind, maximum = maximumDurability, damagedAt = damagedAt, durability = value
        };

        internal bool Accepts(EnvironmentPartCheckpoint saved) => saved?.Valid == true &&
            saved.id == partId && saved.kind == kind && saved.maximum == maximumDurability && saved.damagedAt == damagedAt;

        internal void Restore(EnvironmentPartCheckpoint saved) => Apply(saved.durability);
        internal void ResetToAuthored() => Apply(maximumDurability);

        private void Apply(int value)
        {
            Durability = value;
            var state = State;
            if (state != EnvironmentPartState.Intact) intact.SetActive(false);
            if (state != EnvironmentPartState.Damaged) damaged.SetActive(false);
            if (state == EnvironmentPartState.Intact) intact.SetActive(true);
            else if (state == EnvironmentPartState.Damaged) damaged.SetActive(true);
        }
    }
}