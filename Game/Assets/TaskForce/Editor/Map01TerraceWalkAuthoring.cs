using System;
using Unity.AI.Navigation;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.AI;
using Object = UnityEngine.Object;

namespace TaskForce.Rts.Editor
{
    public static class Map01TerraceWalkAuthoring
    {
        private const string AssetPath = Map01NavigationBaker.Root + "/Data/Map01TerraceRamps.asset";
        private const string GroupName = "Forward base | Open terraces";

        public static void Probe() => Generate(save: false);

        [MenuItem("Task Force/Map01/Connect forward base terraces")]
        public static void Apply()
        {
            if (!Application.isBatchMode && !EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            Generate(save: true);
        }

        private static void Generate(bool save)
        {
            var scene = EditorSceneManager.OpenScene(Map01NavigationBaker.ScenePath);
            var layout = AssetDatabase.LoadAssetAtPath<Map01Layout>(Map01NavigationBaker.LayoutPath);
            var surface = Object.FindFirstObjectByType<NavMeshSurface>();
            var parent = surface.transform;
            if (parent.Find(GroupName) != null)
                throw new InvalidOperationException("The forward base already has terrace connections.");

            var first = Mass(1);
            var second = Mass(2);
            var third = Mass(3);
            Bounds footprint = first.bounds;
            float level = layout.floorHeight;
            float middle = footprint.center.x;
            float laneWidth = 2 * level;
            float west = middle - 2 * laneWidth;
            float south = footprint.min.z;
            float bend = footprint.center.z + level;
            float north = bend + 1.5f * level;
            float upperEnd = third.bounds.min.z + level;
            float topDeckSouth = second.bounds.min.z + .5f * level;
            if (layout.regions[0].id != "forward-base" || layout.regions[0].floors != 3 ||
                !Mathf.Approximately(footprint.min.y, 0) || !Mathf.Approximately(footprint.max.y, level) ||
                !Mathf.Approximately(second.bounds.max.y, 2 * level) || !Mathf.Approximately(third.bounds.min.y, 2 * level) ||
                west <= third.bounds.min.x || middle >= third.bounds.max.x ||
                north >= third.bounds.max.z || topDeckSouth >= upperEnd || upperEnd >= bend ||
                !(footprint.Contains(new Vector3(west, 0, south)) && footprint.Contains(new Vector3(middle, 0, north))))
                throw new InvalidOperationException("The existing footprint and elevations do not leave space for the open switchback.");

            var group = new GameObject(GroupName).transform;
            group.SetParent(parent, false);
            var material = first.GetComponent<Renderer>().sharedMaterial;
            var ghost = AssetDatabase.LoadAssetAtPath<Material>(
                Map01NavigationBaker.Root + "/Art/Prototype/Map01 Upper Floor Ghost.mat");
            int ground = LayerMask.NameToLayer("Ground");
            CutCourt(first, 2);
            CutCourt(second, 3);
            CutCourt(third, 4);

            var lowerRamp = Ramp("Forward base | Ground to terrace 2", west, west + laneWidth, south, bend, 0, 1);
            var upperRamp = Ramp("Forward base | Terrace 2 to terrace 3", west + laneWidth, middle, bend, upperEnd, level, 2);
            const float seam = .15f;
            Block("Forward base | Terrace 2 turn", west, middle, bend - seam, north, 0, level, 2, ground);
            Block("Forward base | Terrace 3 landing", west + laneWidth, middle, topDeckSouth, upperEnd + seam,
                level, 2 * level, 3, ground);

            Physics.SyncTransforms();
            var original = surface.navMeshData;
            surface.BuildNavMesh();
            var baked = surface.navMeshData;
            if (baked == null || baked == original)
                throw new InvalidOperationException("The NavMesh did not rebuild.");

            Vector3 entry = new(west + laneWidth / 2, 0, south - 3);
            Vector3 turn = new(west + laneWidth, level, bend + level * .6f);
            Vector3 landing = new(middle - laneWidth / 2, 2 * level, (topDeckSouth + upperEnd) / 2);
            Verify(entry, turn);
            Verify(turn, landing);
            Verify(landing, entry);
            Debug.Log($"Terrace court X {west} to {middle}, Z {south} to {north}, lane {laneWidth}m. " +
                $"Northbound rise Z {south} to {bend}; southbound rise Z {bend} to {upperEnd}. " +
                $"Entry {entry}; turn {turn}; upper landing {landing}.");

            if (!save) return;
            if (AssetDatabase.LoadMainAssetAtPath(AssetPath) != null)
                throw new InvalidOperationException("The ramp asset already exists.");
            AssetDatabase.CreateAsset(lowerRamp, AssetPath);
            AssetDatabase.AddObjectToAsset(upperRamp, AssetPath);
            surface.RemoveData();
            EditorUtility.CopySerialized(baked, original);
            EditorUtility.SetDirty(original);
            surface.navMeshData = original;
            surface.AddData();
            Object.DestroyImmediate(baked);
            EditorSceneManager.MarkSceneDirty(scene);
            if (!EditorSceneManager.SaveScene(scene)) throw new InvalidOperationException("Could not save the terrace scene.");
            AssetDatabase.SaveAssets();

            BoxCollider Mass(int floor) => parent.Find($"Forward base | Floor {floor} massing").GetComponent<BoxCollider>();

            void CutCourt(BoxCollider originalMass, int floor)
            {
                Bounds bounds = originalMass.bounds;
                Transform east = originalMass.transform;
                PlaceBox(east, middle, bounds.max.x, bounds.min.z, bounds.max.z, bounds.min.y, bounds.max.y);
                Block($"Forward base | Floor {floor - 1} west return", bounds.min.x, west, bounds.min.z, bounds.max.z,
                    bounds.min.y, bounds.max.y, floor, east.gameObject.layer);
                Block($"Forward base | Floor {floor - 1} north return", west, middle, north, bounds.max.z,
                    bounds.min.y, bounds.max.y, floor, east.gameObject.layer);
            }

            void Block(string label, float xMin, float xMax, float zMin, float zMax, float yMin, float yMax,
                int floor, int layer)
            {
                var piece = GameObject.CreatePrimitive(PrimitiveType.Cube);
                piece.transform.SetParent(group, false);
                piece.name = label;
                piece.layer = layer;
                piece.GetComponent<Renderer>().sharedMaterial = material;
                PlaceBox(piece.transform, xMin, xMax, zMin, zMax, yMin, yMax);
                Tag(piece, floor, false);
            }

            Mesh Ramp(string label, float left, float right, float start, float end, float bottom, int floor)
            {
                var ramp = new GameObject(label, typeof(MeshFilter), typeof(MeshRenderer), typeof(MeshCollider));
                ramp.transform.SetParent(group, false);
                ramp.transform.position = new Vector3(left, bottom, start);
                ramp.layer = ground;
                float width = right - left;
                float run = end - start;
                var mesh = new Mesh { name = label };
                mesh.vertices = new[] { Vector3.zero, new Vector3(width, 0, 0),
                    new Vector3(0, 0, run), new Vector3(width, 0, run),
                    new Vector3(0, level, run), new Vector3(width, level, run) };
                int[] triangles = { 0, 4, 5, 0, 5, 1, 0, 2, 4, 1, 5, 3, 2, 3, 5, 2, 5, 4, 0, 1, 3, 0, 3, 2 };
                if (run < 0)
                    for (int i = 0; i < triangles.Length; i += 3)
                        (triangles[i + 1], triangles[i + 2]) = (triangles[i + 2], triangles[i + 1]);
                mesh.triangles = triangles;
                mesh.RecalculateNormals();
                mesh.RecalculateBounds();
                ramp.GetComponent<MeshFilter>().sharedMesh = mesh;
                ramp.GetComponent<MeshRenderer>().sharedMaterial = material;
                ramp.GetComponent<MeshCollider>().sharedMesh = mesh;
                Tag(ramp, floor, true);
                return mesh;
            }

            void Tag(GameObject piece, int floor, bool transition)
            {
                var tag = new SerializedObject(piece.AddComponent<MapFloorSurface>());
                tag.FindProperty("floor").intValue = floor;
                tag.FindProperty("transition").boolValue = transition;
                tag.FindProperty("exposure").enumValueIndex = (int)(floor == 4 ? MapExposure.Rooftop : MapExposure.Outdoor);
                tag.FindProperty("transparentMaterial").objectReferenceValue = ghost;
                tag.ApplyModifiedPropertiesWithoutUndo();
            }
        }

        private static void PlaceBox(Transform box, float xMin, float xMax, float zMin, float zMax, float yMin, float yMax)
        {
            box.position = new Vector3((xMin + xMax) / 2, (yMin + yMax) / 2, (zMin + zMax) / 2);
            box.localScale = new Vector3(xMax - xMin, yMax - yMin, zMax - zMin);
        }

        private static void Verify(Vector3 from, Vector3 to)
        {
            var path = new NavMeshPath();
            bool hasStart = NavMesh.SamplePosition(from, out var start, .75f, NavMesh.AllAreas);
            bool hasEnd = NavMesh.SamplePosition(to, out var end, .75f, NavMesh.AllAreas);
            if (!hasStart || !hasEnd || !NavMesh.CalculatePath(start.position, end.position, NavMesh.AllAreas, path) ||
                path.status != NavMeshPathStatus.PathComplete)
                throw new InvalidOperationException($"Terrace {from} ({hasStart}) to {to} ({hasEnd}): " +
                    $"{path.status}; corners {string.Join(", ", path.corners)}.");
            Debug.Log($"Terrace PathComplete: {string.Join(" -> ", path.corners)}");
        }
    }
}
