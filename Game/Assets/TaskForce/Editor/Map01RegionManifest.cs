using System;
using System.Collections.Generic;
using System.IO;
using System.Runtime.Serialization;
using UnityEditor;
using UnityEngine;

namespace TaskForce.Rts.Editor
{
    public static class Map01RegionManifest
    {
        internal const int RegionCount = 7;
        [Serializable, DataContract]
        internal sealed class Manifest
        {
            [DataMember(IsRequired = true)] public int schemaVersion = 1;
            [DataMember(IsRequired = true)] public string mapId = "map01";
            [DataMember(IsRequired = true)] public int unityUnitsPerMeter = 1;
            [DataMember(IsRequired = true)] public int sectorsPerAxis = Map01Layout.SectorsPerSide;
            [DataMember(IsRequired = true)] public int sectorSizeMeters = Map01Layout.SectorSize;
            [DataMember(IsRequired = true)] public XzBounds mapBoundsXZ;
            [DataMember(IsRequired = true)] public RegionAnchor[] regions;
        }

        [Serializable, DataContract]
        internal struct XzBounds
        {
            [DataMember(IsRequired = true)] public float minX;
            [DataMember(IsRequired = true)] public float minZ;
            [DataMember(IsRequired = true)] public float maxX;
            [DataMember(IsRequired = true)] public float maxZ;

            internal bool Contains(float x, float z) => x >= minX && x <= maxX && z >= minZ && z <= maxZ;

            internal bool FitsInside(XzBounds map) =>
                minX < maxX && minZ < maxZ && map.Contains(minX, minZ) && map.Contains(maxX, maxZ);

            internal bool Matches(XzBounds other) =>
                minX == other.minX && minZ == other.minZ && maxX == other.maxX && maxZ == other.maxZ;

            internal XzBounds(Rect bounds)
            {
                minX = bounds.xMin;
                minZ = bounds.yMin;
                maxX = bounds.xMax;
                maxZ = bounds.yMax;
            }
        }

        [Serializable, DataContract]
        internal struct RegionAnchor
        {
            [DataMember(IsRequired = true)] public string id;
            [DataMember(EmitDefaultValue = false)] public string label;
            [DataMember(EmitDefaultValue = false)] public int floorCount;
            [DataMember(IsRequired = true)] public float centerX;
            [DataMember(IsRequired = true)] public float centerZ;
            [DataMember(IsRequired = true)] public int containingSectorColumn;
            [DataMember(IsRequired = true)] public int containingSectorRow;
            [DataMember(IsRequired = true)] public XzBounds containingSectorBoundsXZ;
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
            if (layout == null || layout.regions?.Length != RegionCount)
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
                    label = region.id.Replace('-', ' '),
                    floorCount = region.floors,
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

        internal static int SectorIndex(float offset) =>
            Mathf.Min(Map01Layout.SectorsPerSide - 1, Mathf.FloorToInt(offset / Map01Layout.SectorSize));
    }
}
