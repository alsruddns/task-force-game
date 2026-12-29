using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace TaskForce.Rts
{
    public sealed partial class Encounter
    {
        private readonly Dictionary<string, EnvironmentPart> sceneParts = new(StringComparer.OrdinalIgnoreCase);
        private bool validEnvironmentParts = true;

        private void ReadEnvironmentParts()
        {
            foreach (var part in FindObjectsByType<EnvironmentPart>(FindObjectsInactive.Exclude, FindObjectsSortMode.None))
            {
                if (part.gameObject.scene != gameObject.scene) continue;
                if (!part.ValidDefinition || !sceneParts.TryAdd(part.partId, part))
                {
                    validEnvironmentParts = false;
                    Debug.LogWarning("Map environment part has an invalid definition or duplicate stable ID.", part);
                }
            }
        }

        internal bool HasPassage(EnvironmentPart part) => part != null && part.kind == EnvironmentPartKind.PassageDoor &&
            part.isActiveAndEnabled && sceneParts.TryGetValue(part.partId, out var registered) && registered == part;

        internal EnvironmentPartCheckpoint[] CaptureEnvironmentParts() => sceneParts.Count == 0 ? null :
            sceneParts.OrderBy(pair => pair.Key, StringComparer.Ordinal).Select(pair => pair.Value.Capture()).ToArray();

        private bool MatchesEnvironmentParts(EnvironmentPartCheckpoint[] saved)
        {
            if (!validEnvironmentParts) return false;
            if (saved == null) return true; // Saves made before environment part states had no changes.
            return saved.Length == sceneParts.Count && saved.All(row =>
                sceneParts.TryGetValue(row.id, out var part) && part != null && part.Accepts(row));
        }

        internal void ApplyEnvironmentParts(EnvironmentPartCheckpoint[] saved)
        {
            if (sceneParts.Count == 0 || !validEnvironmentParts) return;
            if (saved == null)
            {
                foreach (var part in sceneParts.Values) part.ResetToAuthored();
            }
            else
            {
                foreach (var row in saved) sceneParts[row.id].Restore(row);
            }
            Physics.SyncTransforms();
        }
    }
}