using System;
using System.Collections.Generic;
using System.Linq;
using Unity.AI.Navigation;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.SceneManagement;
using Object = UnityEngine.Object;

namespace TaskForce.Rts.Editor
{
    public static class Map01NavigationBaker
    {
        internal const string Root = "Assets/TaskForce";
        internal const string ScenePath = Root + "/Scenes/Map01.unity";
        internal const string LayoutPath = Root + "/Data/Map01Layout.asset";
        private const string MeshPath = Root + "/Data/Map01SectorColliders.asset";
        private const string NavigationPath = Root + "/Data/Map01WorldNavMesh.asset";
        private const string LayeredNavigationPath = Root + "/Data/Map01LayeredNavMesh.asset";

        internal static bool IsMapScene(string path) => path == ScenePath || path == Map01FloorAuthoring.ScenePath;
        private const string GeneratedRoot = "Map01 Generated Nav Ground";
        private const int Cell = 5;

        public static void BuildWindows() => Map01SceneAuthoring.BuildPreview("Builds/TFMAP01B/TaskForce.exe");

        [MenuItem("Task Force/Map01/Bake world navigation")]
        public static void Bake()
        {
            Scene scene = SceneManager.GetActiveScene();
            if (!IsMapScene(scene.path))
            {
                if (!Application.isBatchMode && !EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
                scene = EditorSceneManager.OpenScene(ScenePath);
            }

            var layout = AssetDatabase.LoadAssetAtPath<Map01Layout>(LayoutPath);
            var errors = Map01Audit.CheckLayout(layout);
            if (errors.Count != 0) throw new InvalidOperationException(string.Join("\n", errors));
            AssetDatabase.SaveAssetIfDirty(layout);

            var surface = Object.FindFirstObjectByType<NavMeshSurface>();
            if (surface == null) throw new InvalidOperationException("Map01 NavMeshSurface is missing.");
            var previousFloor = surface.transform.Find("Walkable ground").GetComponent<BoxCollider>();
            previousFloor.enabled = false;

            var generated = GameObject.Find(GeneratedRoot);
            if (generated == null) generated = new GameObject(GeneratedRoot);
            generated.transform.SetParent(surface.transform, false);
            var meshAssets = AssetDatabase.LoadAllAssetsAtPath(MeshPath).OfType<Mesh>().ToDictionary(m => m.name);
            var bridges = layout.internalBridges.Concat(layout.outerBridges).ToArray();
            for (var row = 0; row < Map01Layout.SectorsPerSide; row++)
            for (var column = 0; column < Map01Layout.SectorsPerSide; column++)
            {
                string name = $"Sector {column + 1}-{row + 1}";
                var sector = generated.transform.Find(name);
                if (sector == null)
                {
                    sector = new GameObject(name).transform;
                    sector.SetParent(generated.transform, false);
                    sector.gameObject.layer = LayerMask.NameToLayer("Ground");
                    sector.gameObject.AddComponent<MeshCollider>();
                }

                Mesh mesh = MakeWalkableMesh(layout, bridges, layout.Sector(column, row), name);
                if (meshAssets.TryGetValue(name, out var persisted))
                {
                    EditorUtility.CopySerialized(mesh, persisted);
                    EditorUtility.SetDirty(persisted);
                    Object.DestroyImmediate(mesh);
                    mesh = persisted;
                }
                else if (row == 0 && column == 0 && meshAssets.Count == 0) AssetDatabase.CreateAsset(mesh, MeshPath);
                else AssetDatabase.AddObjectToAsset(mesh, MeshPath);

                var collider = sector.GetComponent<MeshCollider>();
                collider.sharedMesh = null;
                if (mesh.vertexCount > 0) collider.sharedMesh = mesh;
            }

            surface.collectObjects = CollectObjects.Children;
            surface.overrideVoxelSize = true;
            surface.voxelSize = .5f;
            surface.minRegionArea = 4f;
            surface.BuildNavMesh();
            var baked = surface.navMeshData;
            if (baked == null)
                throw new InvalidOperationException("Map01 world navigation did not bake.");

            bool layered = scene.path == Map01FloorAuthoring.ScenePath;
            string navigationPath = layered ? LayeredNavigationPath : NavigationPath;
            var existing = AssetDatabase.LoadAssetAtPath<NavMeshData>(navigationPath);
            if (existing == null) AssetDatabase.CreateAsset(baked, navigationPath);
            else
            {
                surface.RemoveData();
                EditorUtility.CopySerialized(baked, existing);
                EditorUtility.SetDirty(existing);
                surface.navMeshData = existing;
                surface.AddData();
                Object.DestroyImmediate(baked);
            }

            // Keep the initial camera composition, but allow the established pan control to reach the whole map.
            var settings = AssetDatabase.LoadAssetAtPath<RtsPrototypeSettings>(
                layered ? Map01FloorAuthoring.SettingsPath : Root + "/Data/Map01Settings.asset");
            settings.CameraSettings.minFocus = layout.Bounds.min;
            settings.CameraSettings.maxFocus = layout.Bounds.max;
            EditorUtility.SetDirty(settings);
            var roster = new SerializedObject(Object.FindFirstObjectByType<UnitSelection>()).FindProperty("initialUnits");
            for (int i = 0; i < roster.arraySize; i++)
            {
                var unit = (SquadUnit)roster.GetArrayElementAtIndex(i).objectReferenceValue;
                unit.transform.position = layout.formationStart + new Vector3((i % 2 - .5f) * 6, 0, i / 2 * 6);
                PrefabUtility.RecordPrefabInstancePropertyModifications(unit.transform);
            }

            EditorSceneManager.MarkSceneDirty(scene);
            if (!EditorSceneManager.SaveScene(scene)) throw new InvalidOperationException("Could not save Map01.");
            AssetDatabase.SaveAssets();
            Map01Audit.Export(layout);
        }

        private static Mesh MakeWalkableMesh(Map01Layout data, Map01Layout.Crossing[] bridges, Rect bounds, string name)
        {
            var vertices = new List<Vector3>();
            var triangles = new List<int>();
            for (float z = bounds.yMin; z < bounds.yMax; z += Cell)
            {
                float? start = null;
                for (float x = bounds.xMin; x <= bounds.xMax; x += Cell)
                {
                    bool walkable = x < bounds.xMax && IsWalkable(data, bridges, new Vector2(x + Cell * .5f, z + Cell * .5f));
                    if (walkable) start ??= x;
                    else if (start is float west)
                    {
                        int first = vertices.Count;
                        vertices.Add(new Vector3(west, 0, z));
                        vertices.Add(new Vector3(west, 0, z + Cell));
                        vertices.Add(new Vector3(x, 0, z + Cell));
                        vertices.Add(new Vector3(x, 0, z));
                        triangles.AddRange(new[] { first, first + 1, first + 2, first, first + 2, first + 3 });
                        start = null;
                    }
                }
            }

            var mesh = new Mesh { name = name };
            mesh.SetVertices(vertices);
            mesh.SetTriangles(triangles, 0);
            return mesh;
        }

        private static bool IsWalkable(Map01Layout data, Map01Layout.Crossing[] bridges, Vector2 point)
        {
            foreach (var zone in data.terrainZones)
                if (zone.floor == 1 && !zone.walkable && zone.bounds.Contains(point)) return false;

            if (!NearPolyline(data.mainRiver, point, Map01Layout.MainRiverWidth * .5f) &&
                !NearPolyline(data.riverBranch, point, Map01Layout.BranchRiverWidth * .5f))
                return true;

            foreach (var bridge in bridges)
                if (NearSegment(bridge.from, bridge.to, point, Map01Layout.BridgeWidth * .5f)) return true;
            return false;
        }

        private static bool NearPolyline(Vector2[] line, Vector2 point, float radius)
        {
            for (int i = 1; i < line.Length; i++)
                if (NearSegment(line[i - 1], line[i], point, radius)) return true;
            return false;
        }

        private static bool NearSegment(Vector2 a, Vector2 b, Vector2 point, float radius)
        {
            Vector2 direction = b - a;
            float t = Mathf.Clamp01(Vector2.Dot(point - a, direction) / direction.sqrMagnitude);
            return (point - (a + t * direction)).sqrMagnitude < radius * radius;
        }
    }
}
