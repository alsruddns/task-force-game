using System;
using System.IO;
using System.Linq;
using NUnit.Framework;
using TaskForce.Rts.Editor;
using UnityEditor;
using UnityEngine;
using Object = UnityEngine.Object;

namespace TaskForce.Rts.Tests
{
    public sealed class Map01RegionManifestTests
    {
        private Map01Layout layout;
        private string output;

        [SetUp]
        public void UseCopyOfAuthoredLayout()
        {
            layout = Object.Instantiate(AssetDatabase.LoadAssetAtPath<Map01Layout>(Map01NavigationBaker.LayoutPath));
            output = Path.Combine(Path.GetTempPath(), $"tf-region-manifest-{Guid.NewGuid():N}.json");
        }

        [TearDown]
        public void CleanFixture()
        {
            Object.DestroyImmediate(layout);
            File.Delete(output);
        }

        [Test]
        public void ExportsTheAuthoredAnchorsDeterministicallyWithoutEditingTheLayout()
        {
            string original = JsonUtility.ToJson(layout);
            Map01RegionManifest.Write(output, layout);
            string json = File.ReadAllText(output);
            var manifest = JsonUtility.FromJson<Map01RegionManifest.Manifest>(json);

            Assert.That(manifest.schemaVersion, Is.EqualTo(1));
            Assert.That(manifest.mapId, Is.EqualTo("map01"));
            Assert.That(manifest.unityUnitsPerMeter, Is.EqualTo(1));
            Assert.That(manifest.sectorsPerAxis, Is.EqualTo(6));
            Assert.That(manifest.sectorSizeMeters, Is.EqualTo(500));
            Assert.That(manifest.mapBoundsXZ.maxX - manifest.mapBoundsXZ.minX, Is.EqualTo(3000));
            Assert.That(manifest.mapBoundsXZ.maxZ - manifest.mapBoundsXZ.minZ, Is.EqualTo(3000));
            Assert.That(manifest.regions.Length, Is.EqualTo(7));
            foreach (var region in layout.regions)
            {
                var row = manifest.regions.Single(anchor => anchor.id == region.id);
                Assert.That(row.centerX, Is.EqualTo(region.center.x));
                Assert.That(row.centerZ, Is.EqualTo(region.center.y));
                var sector = layout.Sector(row.containingSectorColumn, row.containingSectorRow);
                Assert.That(sector.Contains(region.center), Is.True, row.id);
                Assert.That(row.containingSectorBoundsXZ.minX, Is.EqualTo(sector.xMin));
                Assert.That(row.containingSectorBoundsXZ.minZ, Is.EqualTo(sector.yMin));
                Assert.That(row.containingSectorBoundsXZ.maxX, Is.EqualTo(sector.xMax));
                Assert.That(row.containingSectorBoundsXZ.maxZ, Is.EqualTo(sector.yMax));
            }
            Assert.That(JsonUtility.ToJson(layout), Is.EqualTo(original));

            Array.Reverse(layout.regions);
            Assert.That(JsonUtility.ToJson(Map01RegionManifest.Create(layout), true), Is.EqualTo(json.TrimEnd()));
            Assert.Throws<IOException>(() => Map01RegionManifest.Write(output, layout));
            Assert.That(File.ReadAllText(output), Is.EqualTo(json));
        }

        [TestCase(-1500, -1000, 0, 1)]
        [TestCase(1500, 1500, 5, 5)]
        public void MapsOnGridAndOuterEdgesToAnExistingSector(float x, float z, int column, int row)
        {
            layout.regions[0].center = new Vector2(x, z);
            var manifest = Map01RegionManifest.Create(layout);
            var anchor = manifest.regions.Single(value => value.id == layout.regions[0].id);
            Assert.That(anchor.containingSectorColumn, Is.EqualTo(column));
            Assert.That(anchor.containingSectorRow, Is.EqualTo(row));
        }

        [TestCase("")]
        [TestCase(" forward-base ")]
        [TestCase("MILITARY")]
        public void RejectsInvalidIdsWithoutCreatingAnExport(string badId)
        {
            layout.regions[0].id = badId;
            Assert.Throws<InvalidDataException>(() => Map01RegionManifest.Write(output, layout));
            Assert.That(File.Exists(output), Is.False);
        }

        [TestCase(float.NaN)]
        [TestCase(1501)]
        public void RejectsInvalidCoordinatesWithoutCreatingAnExport(float x)
        {
            layout.regions[0].center.x = x;
            Assert.Throws<InvalidDataException>(() => Map01RegionManifest.Write(output, layout));
            Assert.That(File.Exists(output), Is.False);
        }

        [Test]
        public void RejectsIncompleteRegionTables()
        {
            Array.Resize(ref layout.regions, 6);
            Assert.Throws<InvalidDataException>(() => Map01RegionManifest.Write(output, layout));
            Assert.That(File.Exists(output), Is.False);
        }
    }
}
