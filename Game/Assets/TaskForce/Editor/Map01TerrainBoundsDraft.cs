using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

namespace TaskForce.Rts.Editor
{
    internal sealed class Map01TerrainBoundsDraft
    {
        internal const float GridMeters = 5;
        private readonly string zoneId;
        private readonly Rect original;

        internal int Index { get; }
        internal Vector2 Minimum { get; set; }
        internal Vector2 Maximum { get; set; }
        internal Rect Proposed => Rect.MinMaxRect(Minimum.x, Minimum.y, Maximum.x, Maximum.y);
        internal bool HasChanges => !Minimum.Equals(original.min) || !Maximum.Equals(original.max);

        internal Map01TerrainBoundsDraft(Map01Layout layout, int index)
        {
            Index = index;
            var zone = layout.terrainZones[index];
            zoneId = zone.id;
            original = zone.bounds;
            Minimum = original.min;
            Maximum = original.max;
        }

        internal bool Matches(Map01Layout layout) => Index < layout.terrainZones.Length &&
            layout.terrainZones[Index].id == zoneId && layout.terrainZones[Index].bounds.Equals(original);

        internal void SnapToGrid()
        {
            Minimum = Snap(Minimum);
            Maximum = Snap(Maximum);
        }

        private static Vector2 Snap(Vector2 corner) => new(
            Mathf.Round(corner.x / GridMeters) * GridMeters,
            Mathf.Round(corner.y / GridMeters) * GridMeters);

        internal string Issue(Map01Layout layout) => Matches(layout)
            ? Map01Audit.TerrainBoundsIssue(Proposed, layout.Bounds)
            : "The selected zone changed. Reset the draft before applying.";

        internal bool Apply(Map01Layout layout, out List<string> issues)
        {
            if (Issue(layout) is { } issue)
            {
                issues = new List<string> { issue };
                return false;
            }

            var proposed = Proposed;
            issues = Map01Audit.CheckLayout(layout, Index, proposed);
            if (issues.Count != 0) return false;
            if (!HasChanges) return true;

            Undo.RegisterCompleteObjectUndo(layout, "Resize Map01 terrain zone");
            var zone = layout.terrainZones[Index];
            zone.bounds = proposed;
            layout.terrainZones[Index] = zone;
            EditorUtility.SetDirty(layout);
            return true;
        }
    }
}
