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
        internal Func<Ray, float, bool> PassageBlocker { get; }

        internal DevelopmentEnvironmentPartSession(Scene scene)
        {
            Parts = UnityEngine.Object.FindObjectsByType<EnvironmentPart>(FindObjectsInactive.Exclude, FindObjectsSortMode.None)
                .Where(part => part.gameObject.scene == scene && part.isActiveAndEnabled && !string.IsNullOrEmpty(part.partId))
                .GroupBy(part => part.partId, StringComparer.OrdinalIgnoreCase)
                .Where(group => group.Count() == 1)
                .Select(group => group.First())
                .Where(part => part.ValidDefinition)
                .OrderBy(part => part.partId, StringComparer.OrdinalIgnoreCase)
                .ToArray();
            parts = Parts.ToDictionary(part => part.partId, StringComparer.OrdinalIgnoreCase);
            baseline = Capture();
            PassageBlocker = BlocksPassageExploration;
        }

        internal EnvironmentPartCheckpoint[] Capture() => Parts.Select(part => part.Capture()).ToArray();

        internal bool TrySetState(string id, EnvironmentPartState state)
        {
            if (string.IsNullOrEmpty(id) || !parts.TryGetValue(id, out var part) ||
                part == null || !part.isActiveAndEnabled) return false;
            if (part.kind == EnvironmentPartKind.PassageDoor)
                return state is EnvironmentPartState.Open or EnvironmentPartState.Closed &&
                    part.TrySetPassageClosed(state == EnvironmentPartState.Closed);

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

        private bool BlocksPassageExploration(Ray ray, float distance)
        {
            foreach (var part in Parts)
                if (part != null && part.BlocksExploration(ray, distance)) return true;
            return false;
        }

        internal bool Matches(EnvironmentPartCheckpoint[] saved, bool includesPassages) =>
            saved != null && Parts.All(part => part != null && part.isActiveAndEnabled && part.ValidDefinition) &&
            (includesPassages || saved.All(row => row?.kind != EnvironmentPartKind.PassageDoor)) &&
            EnvironmentPartCheckpoint.Matches(saved, parts, part => !includesPassages && part.kind == EnvironmentPartKind.PassageDoor);

        internal bool Restore(EnvironmentPartCheckpoint[] saved, bool includesPassages)
        {
            if (!Matches(saved, includesPassages)) return false;
            EnvironmentPartCheckpoint.Apply(saved, parts);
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
