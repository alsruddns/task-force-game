using System;
using System.Linq;
using NUnit.Framework;
using TaskForce.Rts.Editor;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using Object = UnityEngine.Object;

namespace TaskForce.Rts.Tests
{
    public sealed class Map01PlacementAuthoringTests
    {
        private Scene priorScene, openedScene;
        private bool openedForTest;
        private Map01Layout layout;
        private RtsPrototypeSettings settings;

        [OneTimeSetUp]
        public void LoadAuthoredScene()
        {
            priorScene = SceneManager.GetActiveScene();
            openedScene = SceneManager.GetSceneByPath(Map01NavigationBaker.ScenePath);
            openedForTest = !openedScene.isLoaded;
            if (openedForTest) openedScene = EditorSceneManager.OpenScene(Map01NavigationBaker.ScenePath, OpenSceneMode.Additive);
            SceneManager.SetActiveScene(openedScene);
            layout = AssetDatabase.LoadAssetAtPath<Map01Layout>(Map01NavigationBaker.LayoutPath);
            settings = Map01PlacementAudit.SceneSettings(Map01NavigationBaker.ScenePath);
        }

        [OneTimeTearDown]
        public void RestoreScene()
        {
            if (priorScene.IsValid() && priorScene.isLoaded) SceneManager.SetActiveScene(priorScene);
            if (!openedForTest || !openedScene.isLoaded) return;
            if (SceneManager.sceneCount == 1)
                EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Additive);
            EditorSceneManager.CloseScene(openedScene, true);
        }

        [Test]
        public void AuthoredMapHasReachableFixedPointsAndBothApprovedMissions()
        {
            var baseData = Map01PlacementData.Load(layout, settings.supplies);
            Assert.That(Map01PlacementAudit.Check(layout, settings.supplies, baseData, true)
                .Select(issue => issue.Message), Is.Empty);
            Assert.That(baseData.SupplyCount, Is.EqualTo(16));
            Assert.That(baseData.equipment.Where(item => !string.IsNullOrEmpty(item.region))
                .Select(item => (item.region, item.equipmentId, item.quantity)), Is.EquivalentTo(new[]
                {
                    ("forward-base", "aid", 1), ("research", "cure", 2), ("research", "energy", 2),
                    ("city-hospital", "aid", 2), ("city-hospital", "field-infirmary", 1),
                    ("industry-logistics", "supply-storage", 1), ("forest-checkpoint", "campfire", 1),
                    ("forest-checkpoint", "placed-light", 1), ("port", "stamina", 2)
                }));
            Assert.That(baseData.objectivePoints.Select(point => point.id),
                Is.EquivalentTo(new[] { SurvivalObjectiveRules.Rescue, SurvivalObjectiveRules.Research }));
            Assert.That(Map01PlacementAudit.InferredRegion(layout, baseData.SupplyAt(0).Point), Is.EqualTo("forward-base"));
            Assert.That(layout.wavePoints.Length, Is.EqualTo(20));
            Assert.That(layout.rescueCandidates.Length, Is.EqualTo(5));
        }

        [Test]
        public void PlacementDraftRejectsRegionReferencesThatTheLiveObjectiveReaderCannotResolve()
        {
            var copy = Object.Instantiate(layout);
            var copySettings = Object.Instantiate(settings);
            var draft = ScriptableObject.CreateInstance<Map01PlacementDraft>();
            try
            {
                var rescue = copy.objectivePoints.Single(point => point.id == SurvivalObjectiveRules.Rescue);
                var region = copy.regions.Single(row => row.id == rescue.region);
                copy.regions = copy.regions.Append(region).ToArray();
                string original = Map01PlacementData.Load(copy, copySettings.supplies).Encode();
                draft.Reload(copy, copySettings);
                int index = Array.FindIndex(draft.placements.objectivePoints, point => point.id == rescue.id);
                draft.placements.objectivePoints[index].position += Vector3.right;

                var live = SurvivalObjectives.FromMap(copy, seed: 42);
                Assert.That(live.Sites.Any(site => site.Id == rescue.id), Is.False);
                Assert.That(live.Sites.Any(site => site.Id == SurvivalObjectiveRules.Research), Is.True);

                Assert.That(draft.Apply(copy, copySettings, hasScene: true, out var issues), Is.False);
                Assert.That(issues.Any(issue => issue.Error && issue.Message.Contains(rescue.id) &&
                    issue.Message.Contains(rescue.region)), Is.True);
                Assert.That(issues.Any(issue => issue.Error && issue.Message.StartsWith("Fixed supply") &&
                    issue.Message.Contains(rescue.region)), Is.True);
                Assert.That(Map01PlacementData.Load(copy, copySettings.supplies).Encode(), Is.EqualTo(original));
            }
            finally
            {
                Object.DestroyImmediate(draft);
                Object.DestroyImmediate(copySettings);
                Object.DestroyImmediate(copy);
            }
        }

        [Test]
        public void ValidationExplainsInvalidCatalogQuantityRegionFloorAndDuplicateMissionId()
        {
            var data = Map01PlacementData.Load(layout, settings.supplies).Copy();
            data.equipment[0].quantity = 2;
            data.equipment[1].equipmentId = "missing-item";
            data.equipment[2].region = "research";
            data.equipment[3].floor = 8;
            data.objectivePoints[1].id = data.objectivePoints[0].id;
            data.objectivePoints[1].region = "unknown-region";
            string[] errors = Map01PlacementAudit.Check(layout, settings.supplies, data, true)
                .Where(issue => issue.Error).Select(issue => issue.Message).ToArray();
            Assert.That(errors.Any(message => message.Contains("unsupported quantity 2")), Is.True);
            Assert.That(errors.Any(message => message.Contains("missing-item") && message.Contains("unknown item ID")), Is.True);
            Assert.That(errors.Any(message => message.Contains("outside region 'research'")), Is.True);
            Assert.That(errors.Any(message => message.Contains("floor 8 is not available")), Is.True);
            Assert.That(errors.Any(message => message.Contains("duplicate mission ID")), Is.True);
            Assert.That(errors.Any(message => message.Contains("unknown-region")), Is.True);
        }

        [Test]
        public void BoundaryWaterObstructionsAndCrossKindPositionCollisionsAreDetected()
        {
            var data = Map01PlacementData.Load(layout, settings.supplies).Copy();
            data.equipment[0].position = new Vector3(1600, 0, 0);
            data.equipment[1].position = new Vector3(-1000, 0, 180);
            data.equipment[2].position = new Vector3(-1133, 0, -1079);
            data.objectivePoints[0].position = data.cratePositions[0];
            data.objectivePoints[0].region = "forward-base";
            string[] errors = Map01PlacementAudit.Check(layout, settings.supplies, data, true)
                .Where(issue => issue.Error).Select(issue => issue.Message).ToArray();
            Assert.That(errors.Any(message => message.Contains("outside the map")), Is.True);
            Assert.That(errors.Any(message => message.Contains("Fixed supply #4") && message.Contains("ground")), Is.True);
            Assert.That(errors.Any(message => message.Contains("Fixed supply #5") &&
                (message.Contains("geometry") || message.Contains("ground") || message.Contains("route"))), Is.True);
            Assert.That(errors.Any(message => message.Contains("duplicate authored position") && message.Contains("Fixed supply #1")), Is.True);
        }

        [Test]
        public void InvalidOrStaleDraftDoesNotMutateAssetsAndValidDraftSurvivesSaveReload()
        {
            string suffix = Guid.NewGuid().ToString("N");
            string layoutPath = "Assets/TF14C-Layout-" + suffix + ".asset";
            string settingsPath = "Assets/TF14C-Supplies-" + suffix + ".asset";
            var copyLayout = Object.Instantiate(layout);
            var copySettings = Object.Instantiate(settings);
            var draft = ScriptableObject.CreateInstance<Map01PlacementDraft>();
            try
            {
                AssetDatabase.CreateAsset(copyLayout, layoutPath);
                AssetDatabase.CreateAsset(copySettings, settingsPath);
                string original = Map01PlacementData.Load(copyLayout, copySettings.supplies).Encode();
                draft.Reload(copyLayout, copySettings);
                draft.placements.equipment[^1].quantity = 0;
                Assert.That(draft.Apply(copyLayout, copySettings, true, out _), Is.False);
                Assert.That(Map01PlacementData.Load(copyLayout, copySettings.supplies).Encode(), Is.EqualTo(original));

                draft.Reload(copyLayout, copySettings);
                var edit = draft.placements.equipment[^1];
                edit.region = "forward-base";
                edit.quantity = 19;
                edit.position += Vector3.back;
                draft.placements.objectivePoints[1].position += Vector3.right;
                Assert.That(draft.Apply(copyLayout, copySettings, false, out _), Is.False);
                int originalQuantity = copySettings.supplies.equipment[^1].quantity;
                copySettings.supplies.equipment[^1].quantity = 18;
                Assert.That(draft.Apply(copyLayout, copySettings, true, out var issues), Is.False);
                Assert.That(issues.Any(issue => issue.Message.Contains("after loading")), Is.True);
                copySettings.supplies.equipment[^1].quantity = originalQuantity;
                Undo.IncrementCurrentGroup();
                Assert.That(draft.Apply(copyLayout, copySettings, true, out issues), Is.True,
                    string.Join("\n", issues.Select(issue => issue.Message)));
                Assert.That(copySettings.supplies.equipment[^1].quantity, Is.EqualTo(19));
                Undo.FlushUndoRecordObjects();
                Undo.PerformUndo();
                Assert.That(Map01PlacementData.Load(copyLayout, copySettings.supplies).Encode(), Is.EqualTo(original));
                Assert.That(draft.HasChanges, Is.True);
                Assert.That(draft.Apply(copyLayout, copySettings, true, out _), Is.True);
                AssetDatabase.SaveAssetIfDirty(copyLayout);
                AssetDatabase.SaveAssetIfDirty(copySettings);
                string applied = Map01PlacementData.Load(copyLayout, copySettings.supplies).Encode();
                AssetDatabase.ImportAsset(layoutPath, ImportAssetOptions.ForceUpdate);
                AssetDatabase.ImportAsset(settingsPath, ImportAssetOptions.ForceUpdate);
                draft.Reload(AssetDatabase.LoadAssetAtPath<Map01Layout>(layoutPath),
                    AssetDatabase.LoadAssetAtPath<RtsPrototypeSettings>(settingsPath));
                Assert.That(draft.placements.Encode(), Is.EqualTo(applied));
                Assert.That(draft.HasChanges, Is.False);
                Assert.That(Map01PlacementData.Load(layout, settings.supplies).Encode(), Is.EqualTo(original));
            }
            finally
            {
                Object.DestroyImmediate(draft);
                AssetDatabase.DeleteAsset(layoutPath);
                AssetDatabase.DeleteAsset(settingsPath);
            }
        }
    }
}
