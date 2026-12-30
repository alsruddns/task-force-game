using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace TaskForce.Rts
{
    // The in-memory training session borrows only authored modular parts from its own scene.
    internal sealed class DevelopmentEnvironmentPartSession
    {
        private readonly Dictionary<string, EnvironmentPart> parts;
        private readonly EnvironmentPartCheckpoint[] baseline;
        internal IReadOnlyList<EnvironmentPart> Parts { get; }

        internal DevelopmentEnvironmentPartSession(Scene scene)
        {
            Parts = UnityEngine.Object.FindObjectsByType<EnvironmentPart>(FindObjectsInactive.Exclude, FindObjectsSortMode.None)
                .Where(part => part.gameObject.scene == scene && part.isActiveAndEnabled && !string.IsNullOrEmpty(part.partId))
                .GroupBy(part => part.partId, StringComparer.OrdinalIgnoreCase)
                .Where(group => group.Count() == 1)
                .Select(group => group.First())
                .Where(part => part.kind != EnvironmentPartKind.PassageDoor && part.ValidDefinition)
                .OrderBy(part => part.partId, StringComparer.OrdinalIgnoreCase)
                .ToArray();
            parts = Parts.ToDictionary(part => part.partId, StringComparer.OrdinalIgnoreCase);
            baseline = Capture();
        }

        internal EnvironmentPartCheckpoint[] Capture() => Parts.Select(part => part.Capture()).ToArray();

        internal bool TrySetState(string id, EnvironmentPartState state)
        {
            if (string.IsNullOrEmpty(id) || !parts.TryGetValue(id, out var part) ||
                part == null || !part.isActiveAndEnabled) return false;
            int durability = state switch
            {
                EnvironmentPartState.Intact => part.maximumDurability,
                EnvironmentPartState.Damaged => part.damagedAt,
                EnvironmentPartState.Removed => 0,
                _ => -1
            };
            if (!part.TrySetDurability(durability)) return false;
            Physics.SyncTransforms();
            return true;
        }

        internal bool Matches(EnvironmentPartCheckpoint[] saved)
        {
            if (saved == null || saved.Length != parts.Count) return false;
            var seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            foreach (var row in saved)
                if (row == null || string.IsNullOrEmpty(row.id) || !seen.Add(row.id) ||
                    !parts.TryGetValue(row.id, out var part) || part == null || !part.isActiveAndEnabled || !part.ValidDefinition || !part.Accepts(row))
                    return false;
            return true;
        }

        internal bool Restore(EnvironmentPartCheckpoint[] saved)
        {
            if (!Matches(saved)) return false;
            foreach (var row in saved) parts[row.id].Restore(row);
            if (saved.Length > 0) Physics.SyncTransforms();
            return true;
        }

        internal void ReturnToBaseline()
        {
            foreach (var row in baseline)
            {
                var part = parts[row.id];
                if (part != null && part.ValidDefinition && part.Accepts(row)) part.Restore(row);
            }
            if (baseline.Length > 0) Physics.SyncTransforms();
        }
    }

    public sealed partial class UnitCommand
    {
        private DevelopmentEnvironmentPartSession developmentEnvironmentParts;

        internal IReadOnlyList<EnvironmentPart> DevelopmentEnvironmentParts =>
            developmentEnvironmentParts?.Parts ?? Array.Empty<EnvironmentPart>();

        internal bool SetDevelopmentEnvironmentPartState(string id, EnvironmentPartState state) =>
            DevelopmentTrainingActive && !DevelopmentTrainingPaused &&
            developmentEnvironmentParts.TrySetState(id, state);
    }
}
