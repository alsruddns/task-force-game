using System;
using Unity.AI.Navigation;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using Object = UnityEngine.Object;

namespace TaskForce.Rts.Editor
{
    public static class Map01TerraceAuthoring
    {
        [MenuItem("Task Force/Map01/Tag forward base terrace surfaces")]
        public static void Author()
        {
            if (!Application.isBatchMode && !EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            var scene = EditorSceneManager.OpenScene(Map01NavigationBaker.ScenePath);
            var layout = AssetDatabase.LoadAssetAtPath<Map01Layout>(Map01NavigationBaker.LayoutPath);
            var root = Object.FindFirstObjectByType<NavMeshSurface>().transform;
            var first = Mass(1);
            var second = Mass(2);
            var third = Mass(3);
            if (layout.regions[0].id != "forward-base" || layout.regions[0].floors != 3 ||
                !IsInsetTier(first.bounds, second.bounds, layout.floorHeight) ||
                !IsInsetTier(second.bounds, third.bounds, layout.floorHeight))
                throw new InvalidOperationException("Map01 forward base must keep its three existing inset tiers.");

            string assetRoot = Map01NavigationBaker.Root;
            var ghost = AssetDatabase.LoadAssetAtPath<Material>(assetRoot + "/Art/Prototype/Map01 Upper Floor Ghost.mat");
            // Each walkable ledge is the top face of the mass below it. The highest roof is only an occluder.
            Tag(first.gameObject, 2, MapExposure.Outdoor, walkable: true);
            Tag(second.gameObject, 3, MapExposure.Outdoor, walkable: true);
            Tag(third.gameObject, 4, MapExposure.Rooftop, walkable: false);

            var command = Object.FindFirstObjectByType<UnitCommand>();
            var rules = command.GetComponent<MapFloorRules>();
            if (rules == null) rules = command.gameObject.AddComponent<MapFloorRules>();
            var serialized = new SerializedObject(rules);
            serialized.FindProperty("layout").objectReferenceValue = layout;
            serialized.FindProperty("selection").objectReferenceValue = Object.FindFirstObjectByType<UnitSelection>();
            serialized.FindProperty("placementMarker").objectReferenceValue = null;
            serialized.ApplyModifiedPropertiesWithoutUndo();

            EditorSceneManager.MarkSceneDirty(scene);
            if (!EditorSceneManager.SaveScene(scene))
                throw new InvalidOperationException("Could not save the Map01 terrace tags.");

            BoxCollider Mass(int floor) => root.Find($"Forward base | Floor {floor} massing").GetComponent<BoxCollider>();

            void Tag(GameObject obj, int floor, MapExposure exposure, bool walkable)
            {
                if (walkable) obj.layer = LayerMask.NameToLayer("Ground");
                if (!obj.TryGetComponent<MapFloorSurface>(out var surface)) surface = obj.AddComponent<MapFloorSurface>();
                var tag = new SerializedObject(surface);
                tag.FindProperty("floor").intValue = floor;
                tag.FindProperty("exposure").enumValueIndex = (int)exposure;
                tag.FindProperty("transparentMaterial").objectReferenceValue = ghost;
                tag.ApplyModifiedPropertiesWithoutUndo();
            }
        }

        private static bool IsInsetTier(Bounds lower, Bounds upper, float floorHeight) =>
            Mathf.Approximately(lower.size.y, floorHeight) &&
            Mathf.Approximately(lower.max.y, upper.min.y) &&
            upper.min.x > lower.min.x && upper.max.x < lower.max.x &&
            upper.min.z > lower.min.z && upper.max.z < lower.max.z;
    }
}
