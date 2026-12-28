using System;
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;

namespace TaskForce.Rts.Editor
{
    public static class Map01RegionManifest
    {
        [Serializable]
        internal sealed class Manifest
        {
            public int schemaVersion = 1;
            public string mapId = "map01";
            public int unityUnitsPerMeter = 1;
            public int sectorsPerAxis = Map01Layout.SectorsPerSide;
            public int sectorSizeMeters = Map01Layout.SectorSize;
            public XzBounds mapBoundsXZ;
            public RegionAnchor[] regions;
        }

        [Serializable]
        internal struct XzBounds
        {
            public float minX, minZ, maxX, maxZ;

            internal XzBounds(Rect bounds)
            {
                minX = bounds.xMin;
                minZ = bounds.yMin;
                maxX = bounds.xMax;
                maxZ = bounds.yMax;
            }
        }

        [Serializable]
        internal struct RegionAnchor
        {
            public string id;
            public float centerX, centerZ;
            public int containingSectorColumn, containingSectorRow;
            public XzBounds containingSectorBoundsXZ;
        }

        public static void ExportBatch()
        {
            var layout = AssetDatabase.LoadAssetAtPath<Map01Layout>(Map01NavigationBaker.LayoutPath);
            var directory = Directory.CreateDirectory("Logs");
            var path = Path.Combine(directory.FullName, $"Map01RegionManifest-{DateTime.UtcNow:yyyyMMdd-HHmmss-fff}.json");
            Write(path, layout);
            Debug.Log("Map01 region placement manifest: " + path);
        }

        internal static void Write(string path, Map01Layout layout)
        {
            string json = JsonUtility.ToJson(Create(layout), prettyPrint: true);
            using var file = new StreamWriter(new FileStream(path, FileMode.CreateNew, FileAccess.Write));
            file.WriteLine(json);
        }

        internal static Manifest Create(Map01Layout layout)
        {
            if (layout == null || layout.regions?.Length != 7)
                throw new InvalidDataException("Map01 must have seven region anchors.");

            var bounds = layout.Bounds;
            var ids = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            var rows = new RegionAnchor[layout.regions.Length];
            for (int i = 0; i < rows.Length; i++)
            {
                var region = layout.regions[i];
                if (string.IsNullOrWhiteSpace(region.id) || region.id != region.id.Trim() || !ids.Add(region.id))
                    throw new InvalidDataException($"Region {i + 1} has a missing, padded or duplicate ID.");

                var center = region.center;
                if (!(center.x >= bounds.xMin && center.x <= bounds.xMax &&
                    center.y >= bounds.yMin && center.y <= bounds.yMax))
                    throw new InvalidDataException($"Region '{region.id}' has a center outside Map01.");

                int column = SectorIndex(center.x - bounds.xMin);
                int row = SectorIndex(center.y - bounds.yMin);
                rows[i] = new RegionAnchor
                {
                    id = region.id,
                    centerX = center.x,
                    centerZ = center.y,
                    containingSectorColumn = column,
                    containingSectorRow = row,
                    containingSectorBoundsXZ = new XzBounds(layout.Sector(column, row))
                };
            }

            Array.Sort(rows, (left, right) => StringComparer.Ordinal.Compare(left.id, right.id));
            return new Manifest { mapBoundsXZ = new XzBounds(bounds), regions = rows };
        }

        private static int SectorIndex(float offset) =>
            Mathf.Min(Map01Layout.SectorsPerSide - 1, Mathf.FloorToInt(offset / Map01Layout.SectorSize));
    }
}
