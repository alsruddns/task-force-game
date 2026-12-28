using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Runtime.Serialization;
using System.Runtime.Serialization.Json;
using UnityEditor;
using UnityEngine;

namespace TaskForce.Rts.Editor
{
    public static class Map01RegionManifestValidation
    {
        public static void ValidateBatch()
        {
            var args = Environment.GetCommandLineArgs();
            int index = Array.IndexOf(args, "-tfRegionManifest");
            if (index < 0 || index + 1 == args.Length || !Path.IsPathFullyQualified(args[index + 1]))
                throw new ArgumentException("Pass -tfRegionManifest with an absolute JSON path.");

            var path = args[index + 1];
            var layout = AssetDatabase.LoadAssetAtPath<Map01Layout>(Map01NavigationBaker.LayoutPath);
            var issues = CheckFile(path, layout);
            if (issues.Count > 0) throw new InvalidDataException(string.Join("\n", issues));
            Debug.Log("Map01 region manifest matches the saved layout: " + path);
        }

        internal static List<string> CheckFile(string path, Map01Layout layout)
        {
            Map01RegionManifest.Manifest expected;
            try { expected = Map01RegionManifest.Create(layout); }
            catch (InvalidDataException error) { return new() { "Current layout: " + error.Message }; }
            return TryRead(path, out var candidate, out string issue) ? Compare(candidate, expected) : new() { issue };
        }

        internal static bool TryRead(string path, out Map01RegionManifest.Manifest candidate, out string issue)
        {
            candidate = null;
            try
            {
                using var file = File.OpenRead(path);
                var serializer = new DataContractJsonSerializer(typeof(Map01RegionManifest.Manifest));
                candidate = (Map01RegionManifest.Manifest)serializer.ReadObject(file);
            }
            catch (SerializationException error)
            {
                issue = "Invalid manifest JSON: " + error.Message;
                return false;
            }
            catch (Exception error) when (error is IOException or UnauthorizedAccessException)
            {
                issue = "Cannot read manifest: " + error.Message;
                return false;
            }

            issue = candidate == null ? "Manifest is missing its root object." : null;
            return candidate != null;
        }

        internal static List<string> CheckHeader(Map01RegionManifest.Manifest candidate, Map01RegionManifest.Manifest expected)
        {
            var issues = new List<string>();
            if (candidate.schemaVersion != expected.schemaVersion)
                issues.Add($"Unsupported manifest schema {candidate.schemaVersion}; expected {expected.schemaVersion}.");
            if (candidate.mapId != expected.mapId)
                issues.Add($"Map ID must be '{expected.mapId}'.");
            if (candidate.unityUnitsPerMeter != expected.unityUnitsPerMeter)
                issues.Add($"Units must be {expected.unityUnitsPerMeter} Unity unit per meter.");
            if (candidate.sectorsPerAxis != expected.sectorsPerAxis || candidate.sectorSizeMeters != expected.sectorSizeMeters)
                issues.Add($"Expected a {expected.sectorsPerAxis} × {expected.sectorsPerAxis} grid of {expected.sectorSizeMeters} m sectors.");
            return issues;
        }

        private static List<string> Compare(Map01RegionManifest.Manifest candidate, Map01RegionManifest.Manifest expected)
        {
            var issues = CheckHeader(candidate, expected);
            if (!candidate.mapBoundsXZ.Matches(expected.mapBoundsXZ))
                issues.Add("Map bounds differ from the current layout.");

            var rows = candidate.regions ?? Array.Empty<Map01RegionManifest.RegionAnchor>();
            if (rows.Length != expected.regions.Length)
                issues.Add($"Expected {expected.regions.Length} region anchors, found {rows.Length}.");

            var seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            var remaining = expected.regions.ToDictionary(row => row.id, StringComparer.Ordinal);
            foreach (var row in rows)
            {
                if (string.IsNullOrWhiteSpace(row.id))
                {
                    issues.Add("A region anchor has no ID.");
                    continue;
                }
                if (!seen.Add(row.id))
                {
                    issues.Add($"Duplicate region ID '{row.id}'.");
                    continue;
                }
                if (!remaining.Remove(row.id, out var reference))
                {
                    issues.Add($"Unknown region ID '{row.id}'.");
                    continue;
                }

                if (!expected.mapBoundsXZ.Contains(row.centerX, row.centerZ))
                    issues.Add($"Region '{row.id}' center is outside Map01.");
                else if (row.centerX != reference.centerX || row.centerZ != reference.centerZ)
                    issues.Add($"Region '{row.id}' center differs from the current layout.");

                if (!row.containingSectorBoundsXZ.FitsInside(expected.mapBoundsXZ))
                    issues.Add($"Region '{row.id}' containing sector bounds are invalid or outside Map01.");
                else if (!row.containingSectorBoundsXZ.Matches(reference.containingSectorBoundsXZ) ||
                    row.containingSectorColumn != reference.containingSectorColumn || row.containingSectorRow != reference.containingSectorRow)
                    issues.Add($"Region '{row.id}' containing sector differs from the current layout.");
            }
            foreach (var id in remaining.Keys) issues.Add($"Missing region ID '{id}'.");
            return issues;
        }
    }
}
