using System;
using NUnit.Framework;
using TaskForce.Rts.Editor;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using Object = UnityEngine.Object;

namespace TaskForce.Rts.Tests.EditMode
{
    public sealed class Map01TerraceSiteTests
    {
        [Test]
        public void AuthoredSiteRejectsInvalidRegionsAndBakesADifferentCourtWithoutSavingTheScene()
        {
            var setup = EditorSceneManager.GetSceneManagerSetup();
            for (int i = 0; i < SceneManager.sceneCount; i++)
                if (SceneManager.GetSceneAt(i).isDirty) Assert.Ignore("Save the open scene before running the map authoring test.");

            var site = ScriptableObject.CreateInstance<Map01TerraceSite>();
            try
            {
                EditorSceneManager.OpenScene(Map01NavigationBaker.ScenePath);
                var layout = AssetDatabase.LoadAssetAtPath<Map01Layout>(Map01NavigationBaker.LayoutPath);
                var approved = AssetDatabase.LoadAssetAtPath<Map01TerraceSite>(Map01TerraceWalkAuthoring.ForwardBaseSitePath);
                Assert.That(approved, Is.Not.Null);
                approved.ValidateIdentity(layout);
                Assert.That(approved.siteId, Is.EqualTo("forward-base"));

                var navRoot = GameObject.Find("Playable | Forward base and yard").transform;
                var source = new GameObject("Terrace authoring test masses").transform;
                source.SetParent(navRoot, false);
                var center = new Vector3(-1220, 0, -1155);
                CreateMass("Lower", new Vector3(56, 5, 48), 0);
                CreateMass("Middle", new Vector3(54, 5, 44), 5);
                CreateMass("Upper", new Vector3(52, 5, 40), 10);
                Physics.SyncTransforms();
                site.siteId = "temporary-test-court";
                site.regionId = "military";
                site.sceneLabel = "Temporary terrace";
                site.rampAssetName = "TemporaryTerraceRamps";
                site.massingPaths = new[] { source.name + "/Lower", source.name + "/Middle", source.name + "/Upper" };
                site.approvedFootprint = new Rect(-1248, -1179, 56, 48);
                site.laneWidth = 8;
                site.courtCenterOffsetX = 2;
                site.turnFromCenterZ = 4;
                site.turnDepth = 7;
                site.upperRunInset = 5;
                site.upperLandingInset = 2;

                Assert.That(() => Map01TerraceWalkAuthoring.GenerateInOpenScene(layout, site),
                    Throws.InvalidOperationException.With.Message.Contains("three authored floors"));
                site.regionId = approved.regionId;
                site.approvedFootprint.width -= 1;
                Assert.That(() => Map01TerraceWalkAuthoring.GenerateInOpenScene(layout, site),
                    Throws.InvalidOperationException.With.Message.Contains("approved footprint"));
                site.approvedFootprint.width += 1;
                Assert.That(navRoot.Find(site.GroupName), Is.Null);

                Map01TerraceWalkAuthoring.GenerateInOpenScene(layout, site);
                var court = navRoot.Find(site.GroupName);
                Assert.That(court, Is.Not.Null);
                var ramp = court.Find(site.sceneLabel + " | Ground to terrace 2").GetComponent<MeshCollider>();
                Assert.That(ramp.bounds.size.x, Is.EqualTo(8).Within(.01f));
                Assert.That(ramp.bounds.min.x, Is.EqualTo(-1234).Within(.01f));
                Assert.That(ramp.bounds.min.z, Is.EqualTo(-1179).Within(.01f));
                Assert.That(court.Find(site.sceneLabel + " | Terrace 2 turn").GetComponent<MapFloorSurface>().LogicalFloorTag, Is.EqualTo(2));
                Assert.That(court.Find(site.sceneLabel + " | Terrace 3 landing").GetComponent<MapFloorSurface>().LogicalFloorTag, Is.EqualTo(3));
                Assert.That(AssetDatabase.LoadMainAssetAtPath(site.RampAssetPath), Is.Null);

                void CreateMass(string label, Vector3 size, float baseY)
                {
                    var piece = GameObject.CreatePrimitive(PrimitiveType.Cube);
                    piece.transform.SetParent(source, false);
                    piece.name = label;
                    piece.layer = LayerMask.NameToLayer("Obstacle");
                    piece.transform.position = center + Vector3.up * (baseY + size.y / 2);
                    piece.transform.localScale = size;
                }
            }
            finally
            {
                Object.DestroyImmediate(site);
                if (setup.Length == 0 || Array.Exists(setup, scene => string.IsNullOrEmpty(scene.path)))
                    EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
                else EditorSceneManager.RestoreSceneManagerSetup(setup);
            }
        }
    }
}
