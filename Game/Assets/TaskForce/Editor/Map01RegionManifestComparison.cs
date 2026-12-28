using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using UnityEngine;
using static TaskForce.Rts.Editor.Map01RegionManifest;

namespace TaskForce.Rts.Editor
{
    internal static class Map01RegionManifestComparison
    {
        internal static (bool Valid, string Report) CompareFiles(string beforePath, string afterPath)
        {
            var errors = new List<string>();
            var before = ReadForComparison(beforePath, "Before", errors);
            var after = ReadForComparison(afterPath, "After", errors);
            if (errors.Count > 0) return (false, string.Join("\n", errors));

            var report = new StringBuilder()
                .AppendLine("Map01 region placement comparison")
                .AppendLine($"Before: {Path.GetFileName(beforePath)}")
                .AppendLine($"After: {Path.GetFileName(afterPath)}");
            var oldRows = before.regions.ToDictionary(row => row.id, StringComparer.Ordinal);
            var newRows = after.regions.ToDictionary(row => row.id, StringComparer.Ordinal);
            int changes = 0;
            foreach (string id in oldRows.Keys.Union(newRows.Keys, StringComparer.Ordinal).OrderBy(id => id, StringComparer.Ordinal))
            {
                if (!oldRows.TryGetValue(id, out var oldRow))
                    report.AppendLine($"Added {id}: {Label(newRows[id])} at {Center(newRows[id])}.");
                else if (!newRows.TryGetValue(id, out var newRow))
                    report.AppendLine($"Removed {id}: {Label(oldRow)} at {Center(oldRow)}.");
                else
                {
                    var details = new List<string>();
                    if (oldRow.centerX != newRow.centerX || oldRow.centerZ != newRow.centerZ)
                        details.Add($"moved from {Center(oldRow)} to {Center(newRow)}");
                    if (oldRow.containingSectorColumn != newRow.containingSectorColumn ||
                        oldRow.containingSectorRow != newRow.containingSectorRow)
                        details.Add($"sector {Sector(oldRow)} to {Sector(newRow)}");
                    if (oldRow.floorCount != newRow.floorCount)
                        details.Add($"floor count {Floors(oldRow)} to {Floors(newRow)}");
                    if (Label(oldRow) != Label(newRow))
                        details.Add($"label '{Label(oldRow)}' to '{Label(newRow)}'");
                    if (details.Count == 0) continue;
                    report.AppendLine($"Changed {id}: {string.Join("; ", details)}.");
                }
                changes++;
            }

            report.Append(changes == 0 ? "No region differences." : $"Regions with differences: {changes}.");
            return (true, report.ToString());
        }

        private static Manifest ReadForComparison(string path, string side, List<string> errors)
        {
            if (!Map01RegionManifestValidation.TryRead(path, out var manifest, out string error))
            {
                errors.Add($"{side} ({Path.GetFileName(path)}): {error}");
                return null;
            }

            float half = Map01Layout.Width * .5f;
            var map = new XzBounds(new Rect(-half, -half, Map01Layout.Width, Map01Layout.Width));
            var issues = Map01RegionManifestValidation.CheckHeader(manifest, new Manifest());
            if (!manifest.mapBoundsXZ.Matches(map)) issues.Add("Map bounds must be the 3,000 m Map01 bounds.");
            var rows = manifest.regions ?? Array.Empty<RegionAnchor>();
            if (rows.Length != RegionCount) issues.Add($"Expected {RegionCount} region anchors, found {rows.Length}.");

            var seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            foreach (var row in rows)
            {
                if (string.IsNullOrWhiteSpace(row.id) || row.id != row.id.Trim())
                    issues.Add("A region anchor has a missing or padded ID.");
                else if (!seen.Add(row.id))
                    issues.Add($"Duplicate region ID '{row.id}'.");
                if (row.floorCount < 0) issues.Add($"Region '{row.id}' has an invalid floor count.");
                if (!map.Contains(row.centerX, row.centerZ))
                {
                    issues.Add($"Region '{row.id}' center is outside Map01.");
                    continue;
                }

                int column = SectorIndex(row.centerX - map.minX);
                int sectorRow = SectorIndex(row.centerZ - map.minZ);
                const int size = Map01Layout.SectorSize;
                var sector = new XzBounds(new Rect(map.minX + column * size, map.minZ + sectorRow * size, size, size));
                if (row.containingSectorColumn != column || row.containingSectorRow != sectorRow ||
                    !row.containingSectorBoundsXZ.Matches(sector))
                    issues.Add($"Region '{row.id}' containing sector does not match its center.");
            }

            errors.AddRange(issues.Select(issue => $"{side} ({Path.GetFileName(path)}): {issue}"));
            return manifest;
        }

        private static string Label(RegionAnchor row) =>
            string.IsNullOrWhiteSpace(row.label) ? row.id.Replace('-', ' ') : row.label;

        private static string Sector(RegionAnchor row) =>
            $"{row.containingSectorColumn + 1}-{row.containingSectorRow + 1}";

        private static string Floors(RegionAnchor row) => row.floorCount == 0 ? "unrecorded" : row.floorCount.ToString();

        private static string Center(RegionAnchor row) =>
            FormattableString.Invariant($"(X {row.centerX:R}, Z {row.centerZ:R}) m");
    }
}
