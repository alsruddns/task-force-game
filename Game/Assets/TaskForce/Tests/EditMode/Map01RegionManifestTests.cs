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
        private string output, comparison;

        [SetUp]
        public void UseCopyOfAuthoredLayout()
        {
            layout = Object.Instantiate(AssetDatabase.LoadAssetAtPath<Map01Layout>(Map01NavigationBaker.LayoutPath));
            output = Path.Combine(Path.GetTempPath(), $"tf-region-manifest-{Guid.NewGuid():N}.json");
            comparison = Path.Combine(Path.GetTempPath(), $"tf-region-review-{Guid.NewGuid():N}.json");
        }

        [TearDown]
        public void CleanFixture()
        {
            Object.DestroyImmediate(layout);
            File.Delete(output);
            File.Delete(comparison);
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

        [Test]
        public void ExportedManifestValidatesInAnyRowOrderWithoutChangingEitherInput()
        {
            string originalLayout = JsonUtility.ToJson(layout);
            var candidate = Map01RegionManifest.Create(layout);
            Array.Reverse(candidate.regions);
            string json = JsonUtility.ToJson(candidate, true);
            File.WriteAllText(output, json);

            Assert.That(Map01RegionManifestValidation.CheckFile(output, layout), Is.Empty);
            Assert.That(File.ReadAllText(output), Is.EqualTo(json));
            Assert.That(JsonUtility.ToJson(layout), Is.EqualTo(originalLayout));
        }

        [Test]
        public void ComparisonIgnoresRowOrderAndReadsBothExportsWithoutChangingThem()
        {
            string originalLayout = JsonUtility.ToJson(layout);
            Map01RegionManifest.Write(output, layout);
            var reordered = Map01RegionManifest.Create(layout);
            Array.Reverse(reordered.regions);
            string reorderedJson = JsonUtility.ToJson(reordered);
            File.WriteAllText(comparison, reorderedJson);
            string originalJson = File.ReadAllText(output);

            var result = Map01RegionManifestComparison.CompareFiles(output, comparison);
            Assert.That(result.Valid, Is.True, result.Report);
            Assert.That(result.Report, Does.EndWith("No region differences."));
            Assert.That(File.ReadAllText(output), Is.EqualTo(originalJson));
            Assert.That(File.ReadAllText(comparison), Is.EqualTo(reorderedJson));
            Assert.That(JsonUtility.ToJson(layout), Is.EqualTo(originalLayout));
        }

        [Test]
        public void ComparisonReportsAddedRemovedMovedSizeAndLabelByStableId()
        {
            Map01RegionManifest.Write(output, layout);
            string moved = layout.regions[0].id;
            string removed = layout.regions[6].id;
            layout.regions[0].center.x += 600;
            layout.regions[0].floors++;
            layout.regions[6].id = "review-region";
            var edited = Map01RegionManifest.Create(layout);
            int index = Array.FindIndex(edited.regions, row => row.id == moved);
            edited.regions[index].label = "Review label";
            File.WriteAllText(comparison, JsonUtility.ToJson(edited));

            var result = Map01RegionManifestComparison.CompareFiles(output, comparison);
            Assert.That(result.Valid, Is.True, result.Report);
            Assert.That(result.Report, Does.Contain("Added review-region:").And.Contain($"Removed {removed}:")
                .And.Contain($"Changed {moved}: moved from").And.Contain("sector 1-1 to 3-1")
                .And.Contain("floor count 3 to 4").And.Contain("label 'forward base' to 'Review label'"));
            Assert.That(result.Report, Does.EndWith("Regions with differences: 3."));
        }

        [Test]
        public void ComparisonAcceptsEarlierExportsWithoutDescriptiveFields()
        {
            Map01RegionManifest.Write(output, layout);
            string current = JsonUtility.ToJson(Map01RegionManifest.Create(layout));
            string previous = System.Text.RegularExpressions.Regex.Replace(current, @",""label"":""[^""]*"",""floorCount"":\d+", "");
            Assert.That(previous, Does.Not.Contain("floorCount"));
            File.WriteAllText(comparison, previous);

            var result = Map01RegionManifestComparison.CompareFiles(comparison, output);
            Assert.That(result.Valid, Is.True, result.Report);
            Assert.That(result.Report, Does.Contain("floor count unrecorded to").And.Not.Contain("label '"));
            Assert.That(Map01RegionManifestValidation.CheckFile(comparison, layout), Is.Empty);
        }

        [TestCase("schema", "Unsupported manifest schema")]
        [TestCase("units", "Units must be 1")]
        [TestCase("duplicate", "Duplicate region ID")]
        [TestCase("sector", "containing sector does not match")]
        [TestCase("json", "Invalid manifest JSON")]
        public void ComparisonRejectsInvalidInputsOnEitherSide(string defect, string expected)
        {
            Map01RegionManifest.Write(output, layout);
            var invalid = Map01RegionManifest.Create(layout);
            switch (defect)
            {
                case "schema": invalid.schemaVersion = 99; break;
                case "units": invalid.unityUnitsPerMeter = 100; break;
                case "duplicate": invalid.regions[1].id = invalid.regions[0].id.ToUpperInvariant(); break;
                case "sector": invalid.regions[0].containingSectorRow++; break;
            }
            string json = defect == "json" ? "{broken" : JsonUtility.ToJson(invalid);
            File.WriteAllText(comparison, json);

            var left = Map01RegionManifestComparison.CompareFiles(comparison, output);
            var right = Map01RegionManifestComparison.CompareFiles(output, comparison);
            Assert.That(left.Valid || right.Valid, Is.False);
            Assert.That(left.Report, Does.StartWith("Before (").And.Contain(expected));
            Assert.That(right.Report, Does.StartWith("After (").And.Contain(expected));
            Assert.That(File.ReadAllText(comparison), Is.EqualTo(json));
        }

        [Test]
        public void ReportsAnOldOrRescaledManifestWithoutReplacingLayoutData()
        {
            string originalLayout = JsonUtility.ToJson(layout);
            var candidate = Map01RegionManifest.Create(layout);
            candidate.schemaVersion = 0;
            candidate.unityUnitsPerMeter = 10;
            candidate.sectorSizeMeters = 50;
            candidate.mapBoundsXZ.maxX = 150;
            candidate.regions[0].centerX /= 10;
            candidate.regions[0].containingSectorRow = 0;
            string id = candidate.regions[0].id;
            File.WriteAllText(output, JsonUtility.ToJson(candidate));

            var issues = Map01RegionManifestValidation.CheckFile(output, layout);
            Assert.That(issues, Does.Contain("Unsupported manifest schema 0; expected 1."));
            Assert.That(issues, Does.Contain("Units must be 1 Unity unit per meter."));
            Assert.That(issues, Has.Some.Contains("500 m sectors"));
            Assert.That(issues, Does.Contain("Map bounds differ from the current layout."));
            Assert.That(issues, Has.Some.Contains($"Region '{id}' center differs"));
            Assert.That(issues, Has.Some.Contains($"Region '{id}' containing sector differs"));
            Assert.That(JsonUtility.ToJson(layout), Is.EqualTo(originalLayout));
        }

        [Test]
        public void ReportsUnknownDuplicateMissingAndOutOfBoundsRegionData()
        {
            var candidate = Map01RegionManifest.Create(layout);
            string missing = candidate.regions[0].id;
            string duplicate = candidate.regions[1].id;
            string outside = candidate.regions[2].id;
            candidate.regions[0].id = "unregistered-region";
            candidate.regions[2].centerX = 1501;
            candidate.regions[2].containingSectorBoundsXZ.maxZ = 1501;
            Array.Resize(ref candidate.regions, 8);
            candidate.regions[7] = candidate.regions[1];
            File.WriteAllText(output, JsonUtility.ToJson(candidate));

            var issues = Map01RegionManifestValidation.CheckFile(output, layout);
            Assert.That(issues, Does.Contain("Unknown region ID 'unregistered-region'."));
            Assert.That(issues, Does.Contain($"Duplicate region ID '{duplicate}'."));
            Assert.That(issues, Does.Contain($"Missing region ID '{missing}'."));
            Assert.That(issues, Does.Contain($"Region '{outside}' center is outside Map01."));
            Assert.That(issues, Does.Contain($"Region '{outside}' containing sector bounds are invalid or outside Map01."));
        }

        [TestCase("{}")]
        [TestCase("{broken")]
        [TestCase("[]")]
        public void RejectsMissingSchemaFieldsAndMalformedJson(string json)
        {
            File.WriteAllText(output, json);
            Assert.That(Map01RegionManifestValidation.CheckFile(output, layout), Has.Some.StartsWith("Invalid manifest JSON:"));
        }

        [Test]
        public void RejectsOmittedSectorZeroInsteadOfTreatingItAsAValidNumber()
        {
            var candidate = Map01RegionManifest.Create(layout);
            string json = JsonUtility.ToJson(candidate).Replace("\"containingSectorColumn\":0,", "");
            Assert.That(json, Is.Not.EqualTo(JsonUtility.ToJson(candidate)));
            File.WriteAllText(output, json);

            Assert.That(Map01RegionManifestValidation.CheckFile(output, layout), Has.Some.Contains("containingSectorColumn"));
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
