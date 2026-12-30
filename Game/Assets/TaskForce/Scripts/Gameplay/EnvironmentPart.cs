using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.AI;

namespace TaskForce.Rts
{
    internal enum EnvironmentPartKind { Wall, Door, Window, Roof, PassageDoor }
    internal enum EnvironmentPartState { Intact, Damaged, Removed, Open, Closed }

    [Serializable]
    internal sealed class EnvironmentPartCheckpoint
    {
        public string id;
        public EnvironmentPartKind kind;
        public int maximum, damagedAt, durability;
        public bool passageClosed;

        internal bool Valid => ValidDefinition(id, kind, maximum, damagedAt) &&
            (kind == EnvironmentPartKind.PassageDoor ? durability == 0 :
                !passageClosed && durability >= 0 && durability <= maximum);

        internal static bool Matches(EnvironmentPartCheckpoint[] saved, IReadOnlyDictionary<string, EnvironmentPart> parts,
            Func<EnvironmentPart, bool> canDefault)
        {
            var seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            foreach (var row in saved)
                if (row == null || string.IsNullOrEmpty(row.id) || !seen.Add(row.id) ||
                    !parts.TryGetValue(row.id, out var part) || part == null || !part.Accepts(row)) return false;
            foreach (var pair in parts)
                if (!seen.Contains(pair.Key) && !canDefault(pair.Value)) return false;
            return true;
        }

        internal static void Apply(EnvironmentPartCheckpoint[] saved, IReadOnlyDictionary<string, EnvironmentPart> parts)
        {
            var restored = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            foreach (var row in saved ?? Array.Empty<EnvironmentPartCheckpoint>())
            {
                parts[row.id].Restore(row);
                restored.Add(row.id);
            }
            foreach (var pair in parts)
                if (!restored.Contains(pair.Key)) pair.Value.ResetToAuthored();
            if (parts.Count > 0) Physics.SyncTransforms();
        }

        internal static bool ValidDefinition(string id, EnvironmentPartKind kind, int maximum, int damagedAt) =>
            Guid.TryParseExact(id, "N", out var key) && key != Guid.Empty &&
            Enum.IsDefined(typeof(EnvironmentPartKind), kind) &&
            (kind == EnvironmentPartKind.PassageDoor ? maximum == 0 && damagedAt == 0 :
                maximum > 0 && damagedAt > 0 && damagedAt < maximum);
    }

    // Each visual root may hold its own authored colliders, sight markers and carving obstacles.
    [DisallowMultipleComponent]
    public sealed class EnvironmentPart : MonoBehaviour
    {
        [SerializeField] internal string partId;
        [SerializeField] internal EnvironmentPartKind kind;
        [SerializeField] internal int maximumDurability, damagedAt;
        [Tooltip("For a passage door, use the closed and open roots respectively.")]
        [SerializeField] internal GameObject intact, damaged;
        [SerializeField] internal BoxCollider passageBlocker;
        [Tooltip("Only for a new passage absent from older saves. Missing state uses the authored open default.")]
        [SerializeField] internal bool allowLegacyDefault;
        internal bool CanDefaultFromLegacy => IsPassage && allowLegacyDefault;
        internal int Durability { get; private set; }
        internal bool PassageClosed { get; private set; }
        private bool IsPassage => kind == EnvironmentPartKind.PassageDoor;
        internal EnvironmentPartState State => IsPassage
            ? (PassageClosed ? EnvironmentPartState.Closed : EnvironmentPartState.Open)
            : Durability <= 0 ? EnvironmentPartState.Removed :
                Durability <= damagedAt ? EnvironmentPartState.Damaged : EnvironmentPartState.Intact;
        internal event Action<EnvironmentPart> StateChanged;

        internal bool ValidDefinition => UsableRoots &&
            EnvironmentPartCheckpoint.ValidDefinition(partId, kind, maximumDurability, damagedAt) &&
            (!IsPassage || (passageBlocker != null && passageBlocker.enabled && !passageBlocker.isTrigger &&
                passageBlocker.transform.IsChildOf(intact.transform)));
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
            if (IsPassage || !ValidDefinition || value < 0 || value > maximumDurability || value == Durability) return false;
            Apply(value, false);
            StateChanged?.Invoke(this);
            return true;
        }

        internal bool TrySetPassageClosed(bool closed)
        {
            if (!IsPassage || !ValidDefinition || closed == PassageClosed || (closed && PassageOccupied())) return false;
            Apply(0, closed);
            Physics.SyncTransforms();
            StateChanged?.Invoke(this);
            return true;
        }

        internal bool BlocksExploration(Ray ray, float distance) =>
            IsPassage && PassageClosed && isActiveAndEnabled && passageBlocker != null && passageBlocker.enabled &&
            passageBlocker.gameObject.activeInHierarchy && passageBlocker.Raycast(ray, out _, distance);

        private bool PassageOccupied()
        {
            var body = passageBlocker.transform;
            var scale = body.lossyScale;
            scale = new Vector3(Mathf.Abs(scale.x), Mathf.Abs(scale.y), Mathf.Abs(scale.z));
            Physics.SyncTransforms();
            var hits = Physics.OverlapBox(body.TransformPoint(passageBlocker.center),
                Vector3.Scale(passageBlocker.size * .5f, scale), body.rotation, Physics.AllLayers,
                QueryTriggerInteraction.Collide);
            foreach (var hit in hits)
                if (hit.GetComponentInParent<NavMeshAgent>() is { isActiveAndEnabled: true }) return true;
            return false;
        }

        internal EnvironmentPartCheckpoint Capture() => new()
        {
            id = partId, kind = kind, maximum = maximumDurability, damagedAt = damagedAt,
            durability = Durability, passageClosed = PassageClosed
        };

        internal bool Accepts(EnvironmentPartCheckpoint saved) => saved?.Valid == true &&
            string.Equals(saved.id, partId, StringComparison.OrdinalIgnoreCase) && saved.kind == kind &&
            saved.maximum == maximumDurability && saved.damagedAt == damagedAt;

        internal void Restore(EnvironmentPartCheckpoint saved) => Apply(saved.durability, saved.passageClosed);
        internal void ResetToAuthored() => Apply(maximumDurability, false);

        private void Apply(int value, bool closed)
        {
            Durability = value;
            PassageClosed = closed;
            var state = State;
            bool showIntact = state is EnvironmentPartState.Intact or EnvironmentPartState.Closed;
            bool showDamaged = state is EnvironmentPartState.Damaged or EnvironmentPartState.Open;
            if (!showIntact) intact.SetActive(false);
            if (!showDamaged) damaged.SetActive(false);
            if (showIntact) intact.SetActive(true);
            else if (showDamaged) damaged.SetActive(true);
        }
    }
}
