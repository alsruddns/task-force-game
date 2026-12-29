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
    public sealed class Map01BuildingPlacementTests
    {
        private Scene fixture;
        private GameObject root;
        private Transform building;
        private Map01Layout layout;

        [SetUp]
        public void CreateFixture()
        {
            layout = AssetDatabase.LoadAssetAtPath<Map01Layout>(Map01NavigationBaker.LayoutPath);
            fixture = EditorSceneManager.NewPreviewScene();
            root = new GameObject(Map01SceneAuthoring.OverviewName);
            SceneManager.MoveGameObjectToScene(root, fixture);
            var group = new GameObject("city-hospital | schematic").transform;
            group.SetParent(root.transform, false);
            building = GameObject.CreatePrimitive(PrimitiveType.Cube).transform;
            building.name = "Massing 1";
            building.SetParent(group, false);
            building.localScale = new Vector3(58, 12, 49);
            building.position = new Vector3(630, 6, 15);
            Object.DestroyImmediate(building.GetComponent<Collider>());
        }

        [TearDown]
        public void CloseFixture()
        {
            if (building != null) Undo.ClearUndo(building);
            if (fixture.IsValid()) EditorSceneManager.ClosePreviewScene(fixture);
        }

        [Test]
        public void SnappedDraftAppliesInOneUndoAndPreservesHeightScaleAndOtherObjects()
        {
            var neighbor = new GameObject("Neighbor").transform;
            neighbor.SetParent(building.parent, false);
            neighbor.position = new Vector3(710, 6, 15);
            var originalPosition = building.position;
            var originalScale = building.localScale;
            var draft = Map01BuildingPlacement.For(building);
            Assert.That(draft, Is.Not.Null);
            draft.Location = new Vector2(-132, 47);
            draft.Yaw = 29;
            draft.Snap();
            Assert.That(draft.Location, Is.EqualTo(new Vector2(-130, 45)));
            Assert.That(draft.Yaw, Is.EqualTo(30));
            Assert.That(building.position, Is.EqualTo(originalPosition));

            Undo.IncrementCurrentGroup();
            Assert.That(draft.Apply(layout.Bounds), Is.True);
            Assert.That(fixture.isDirty, Is.True);
            Assert.That(building.position, Is.EqualTo(new Vector3(-130, 6, 45)));
            Assert.That(building.eulerAngles.y, Is.EqualTo(30).Within(.01));
            Assert.That(building.localScale, Is.EqualTo(originalScale));
            Assert.That(neighbor.position, Is.EqualTo(new Vector3(710, 6, 15)));

            Undo.PerformUndo();
            Assert.That(building.position, Is.EqualTo(originalPosition));
            Assert.That(building.rotation, Is.EqualTo(Quaternion.identity));
            Undo.PerformRedo();
            Assert.That(building.position, Is.EqualTo(new Vector3(-130, 6, 45)));
            Assert.That(building.eulerAngles.y, Is.EqualTo(30).Within(.01));
        }

        [Test]
        public void FullRotatedFootprintMustFitAndInvalidOrStaleDraftsCannotApply()
        {
            var draft = Map01BuildingPlacement.For(building);
            var original = building.position;
            draft.Location = new Vector2(1470, 0);
            draft.Yaw = 0;
            Assert.That(draft.Issue(layout.Bounds), Is.Null);
            draft.Yaw = 45;
            Assert.That(draft.Issue(layout.Bounds), Does.Contain("footprint"));
            Assert.That(draft.Apply(layout.Bounds), Is.False);
            draft.Yaw = float.NaN;
            Assert.That(draft.Issue(layout.Bounds), Does.Contain("finite"));
            Assert.That(building.position, Is.EqualTo(original));

            building.parent.position += Vector3.right;
            var updated = building.position;
            draft.Yaw = 0;
            Assert.That(draft.Apply(layout.Bounds), Is.False);
            Assert.That(draft.Issue(layout.Bounds), Does.Contain("changed"));
            Assert.That(building.position, Is.EqualTo(updated));
        }

        [Test]
        public void GroundCheckComparesCurrentAndProposedFootprintsWithoutChangingSceneOrLayout()
        {
            var ground = ScriptableObject.CreateInstance<Map01Layout>();
            try
            {
                ground.mainRiver = ground.riverBranch = Array.Empty<Vector2>();
                ground.terrainZones = new[]
                {
                    new Map01Layout.TerrainZone { floor = 1, bounds = new Rect(-130, 20, 30, 50) },
                    new Map01Layout.TerrainZone { floor = 2, bounds = new Rect(600, -30, 60, 90) }
                };
                var originalPosition = building.position;
                var originalRotation = building.rotation;
                bool wasDirty = fixture.isDirty;
                string before = JsonUtility.ToJson(ground);

                var draft = Map01BuildingPlacement.For(building);
                draft.Location = new Vector2(-130, 45);
                Assert.That(draft.Issue(ground.Bounds), Is.Null);
                Assert.That(draft.SampleGround(ground, proposed: false), Is.EqualTo((9, 0, 0)));
                Assert.That(draft.SampleGround(ground, proposed: true), Is.EqualTo((3, 6, 0)));
                Assert.That(building.position, Is.EqualTo(originalPosition));
                Assert.That(building.rotation, Is.EqualTo(originalRotation));
                Assert.That(fixture.isDirty, Is.EqualTo(wasDirty));
                Assert.That(JsonUtility.ToJson(ground), Is.EqualTo(before));
            }
            finally { Object.DestroyImmediate(ground); }
        }

        [Test]
        public void GroundCheckRotatesSamplePointsWithTheDraft()
        {
            var ground = ScriptableObject.CreateInstance<Map01Layout>();
            try
            {
                ground.mainRiver = ground.riverBranch = Array.Empty<Vector2>();
                ground.terrainZones = new[]
                {
                    new Map01Layout.TerrainZone { floor = 1, bounds = new Rect(629, 0, 2, 1) }
                };

                var draft = Map01BuildingPlacement.For(building);
                Assert.That(draft.SampleGround(ground, proposed: false), Is.EqualTo((9, 0, 0)));
                draft.Yaw = 90;
                Assert.That(draft.SampleGround(ground, proposed: true), Is.EqualTo((8, 1, 0)));
            }
            finally { Object.DestroyImmediate(ground); }
        }

        [Test]
        public void SceneGeometryWithCollidersOrOutsideTheSchematicHierarchyIsIneligible()
        {
            building.gameObject.AddComponent<BoxCollider>();
            Assert.That(Map01BuildingPlacement.For(building), Is.Null);
            building.SetParent(root.transform);
            Assert.That(Map01BuildingPlacement.For(building), Is.Null);
        }

        [Test]
        public void HospitalAccessAuditChecksTheAuthoredDoorAndExteriorGround()
        {
            string path = Map01NavigationBaker.ScenePath;
            var scene = SceneManager.GetSceneByPath(path);
            bool opened = !scene.isLoaded;
            if (opened) scene = EditorSceneManager.OpenScene(path, OpenSceneMode.Additive);
            try
            {
                var overview = scene.GetRootGameObjects().Single(go => go.name == Map01SceneAuthoring.OverviewName);
                var hospital = overview.transform.Find("city-hospital | schematic");
                var draft = Map01BuildingPlacement.For(hospital.Find("Massing 2"));
                var settings = Map01PlacementAudit.SceneSettings(path);
                bool dirty = scene.isDirty;
                var origin = draft.Target.position;
                string result = draft.DescribeAuthoredAccess(layout, settings.supplies);
                Assert.That(result, Does.Contain("1/1 active, uniquely identified passage doors"));
                var clinicDoor = hospital.Find("Civilian Clinic/Clinic Passage").GetComponent<EnvironmentPart>();
                Assert.That(clinicDoor.ValidDefinition, Is.True);
                Assert.That(clinicDoor.CanDefaultFromLegacy, Is.False);
                StringAssert.IsMatch(@"Exterior supply aid, floor 1, .*: reachable\.", result);
                StringAssert.IsMatch(@"Exterior supply field-infirmary, floor 1, .*: reachable\.", result);

                draft.Location += Vector2.right * 5;
                Assert.That(draft.DescribeAuthoredAccess(layout, settings.supplies), Does.Contain("draft has no baked navigation"));
                Assert.That(draft.Target.position, Is.EqualTo(origin));
                Assert.That(scene.isDirty, Is.EqualTo(dirty));
                Debug.Log("TFCORE40A: " + result);
            }
            finally { if (opened) EditorSceneManager.CloseScene(scene, true); }
        }

        [Test]
        public void LogisticsAuditFindsTheWarehouseDoorAndExteriorFixedStorage()
        {
            string path = Map01NavigationBaker.ScenePath;
            var scene = SceneManager.GetSceneByPath(path);
            bool opened = !scene.isLoaded;
            if (opened) scene = EditorSceneManager.OpenScene(path, OpenSceneMode.Additive);
            try
            {
                var overview = scene.GetRootGameObjects().Single(go => go.name == Map01SceneAuthoring.OverviewName);
                var logistics = overview.transform.Find("industry-logistics | schematic");
                var warehouse = logistics.Find("Logistics Warehouse");
                Assert.That(warehouse.position, Is.EqualTo(new Vector3(-238, 0, -1000)));
                Assert.That(logistics.Find("Massing 1"), Is.Null);
                var door = warehouse.Find("Warehouse Passage").GetComponent<EnvironmentPart>();
                Assert.That(door.ValidDefinition && door.CanDefaultFromLegacy, Is.True);
                var ids = overview.GetComponentsInChildren<EnvironmentPart>().Select(part => part.partId).ToArray();
                Assert.That(ids, Has.Length.EqualTo(2));
                Assert.That(ids.Distinct().Count(), Is.EqualTo(ids.Length));

                var state = door.Capture();
                state.id = state.id.ToUpperInvariant();
                Assert.That(door.Accepts(state), Is.True);
                state.id = ids.Single(id => id != door.partId);
                Assert.That(door.Accepts(state), Is.False);

                var draft = Map01BuildingPlacement.For(logistics.Find("Massing 2"));
                string result = draft.DescribeAuthoredAccess(layout, Map01PlacementAudit.SceneSettings(path).supplies);
                Assert.That(result, Does.Contain("1/1 active, uniquely identified passage doors"));
                StringAssert.IsMatch(@"Exterior supply supply-storage, floor 1, .*: reachable\.", result);
            }
            finally { if (opened) EditorSceneManager.CloseScene(scene, true); }
        }

        [Test]
        public void ExistingMap01SchematicObjectsAreRecognizedWithoutEditingThem()
        {
            string path = Map01NavigationBaker.ScenePath;
            var scene = SceneManager.GetSceneByPath(path);
            bool opened = !scene.isLoaded;
            if (opened) scene = EditorSceneManager.OpenScene(path, OpenSceneMode.Additive);
            try
            {
                var overview = scene.GetRootGameObjects().Single(go => go.name == Map01SceneAuthoring.OverviewName);
                var eligible = overview.GetComponentsInChildren<MeshFilter>(true)
                    .Select(filter => Map01BuildingPlacement.For(filter.transform)).Where(draft => draft != null).ToArray();
                Assert.That(eligible.Length, Is.EqualTo(16));
                Assert.That(eligible.All(draft => !draft.HasChanges), Is.True);
            }
            finally { if (opened) EditorSceneManager.CloseScene(scene, true); }
        }
    }
}
