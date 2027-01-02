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
        internal const string ForwardBaseSitePath = Map01NavigationBaker.Root + "/Data/Map01ForwardBaseTerraceSite.asset";

        [MenuItem("Task Force/Map01/Probe selected terrace site")]
        public static void Probe() => GenerateSelected(save: false);

        [MenuItem("Task Force/Map01/Connect selected terrace site")]
        public static void Apply() => GenerateSelected(save: true);

        private static void GenerateSelected(bool save)
        {
            if (!Application.isBatchMode && !EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            var site = Selection.activeObject as Map01TerraceSite ??
                AssetDatabase.LoadAssetAtPath<Map01TerraceSite>(ForwardBaseSitePath);
            if (site == null) throw new InvalidOperationException("Select an authored Map01 terrace site asset.");
            foreach (string guid in AssetDatabase.FindAssets("t:Map01TerraceSite"))
            {
                var other = AssetDatabase.LoadAssetAtPath<Map01TerraceSite>(AssetDatabase.GUIDToAssetPath(guid));
                if (other != null && other != site && other.siteId == site.siteId)
                    throw new InvalidOperationException($"Duplicate Map01 terrace site ID: {site.siteId}.");
            }

            var scene = EditorSceneManager.OpenScene(Map01NavigationBaker.ScenePath);
            var layout = AssetDatabase.LoadAssetAtPath<Map01Layout>(Map01NavigationBaker.LayoutPath);
            bool saved = false;
            try
            {
                GenerateInOpenScene(layout, site, save);
                saved = save;
            }
            finally
            {
                // Discard temporary geometry after a probe or an unsuccessful application.
                if (!saved) EditorSceneManager.OpenScene(scene.path);
            }
        }

        internal static void GenerateInOpenScene(Map01Layout layout, Map01TerraceSite site, bool save = false)
        {
            var scene = UnityEngine.SceneManagement.SceneManager.GetActiveScene();
            site.ValidateIdentity(layout);
            var surface = Object.FindFirstObjectByType<NavMeshSurface>();
            if (surface == null || surface.gameObject.scene != scene)
                throw new InvalidOperationException("Open a Map01 scene with its navigation surface.");
            var parent = surface.transform;
            if (parent.Find(site.GroupName) != null || AssetDatabase.LoadMainAssetAtPath(site.RampAssetPath) != null)
                throw new InvalidOperationException($"Terrace site {site.siteId} already has authored scene geometry or a ramp asset.");

            var first = Mass(0);
            var second = Mass(1);
            var third = Mass(2);
            var court = site.Resolve(first.bounds, second.bounds, third.bounds, layout.floorHeight);
            float level = court.Step;
            string prefix = site.sceneLabel + " | ";
            var group = new GameObject(site.GroupName).transform;
            group.SetParent(parent, false);
            var material = first.GetComponent<Renderer>().sharedMaterial;
            var ghost = AssetDatabase.LoadAssetAtPath<Material>(
                Map01NavigationBaker.Root + "/Art/Prototype/Map01 Upper Floor Ghost.mat");
            int ground = LayerMask.NameToLayer("Ground");
            CutCourt(first, 2);
            CutCourt(second, 3);
            CutCourt(third, 4);

            var lowerRamp = Ramp(prefix + "Ground to terrace 2",
                court.West, court.Middle, court.South, court.Bend, court.BaseY, 1);
            var upperRamp = Ramp(prefix + "Terrace 2 to terrace 3",
                court.Middle, court.East, court.Bend, court.UpperEnd, court.BaseY + level, 2);
            const float seam = .15f;
            Block(prefix + "Terrace 2 turn", court.West, court.East, court.Bend - seam, court.North,
                court.BaseY, court.BaseY + level, 2, ground);
            Block(prefix + "Terrace 3 landing", court.Middle, court.East, court.DeckSouth, court.UpperEnd + seam,
                court.BaseY + level, court.BaseY + 2 * level, 3, ground);

            Physics.SyncTransforms();
            var original = surface.navMeshData;
            surface.BuildNavMesh();
            var baked = surface.navMeshData;
            if (baked == null || baked == original)
                throw new InvalidOperationException("The NavMesh did not rebuild.");

            Verify(court.GroundEntry, court.Turn);
            Verify(court.Turn, court.Landing);
            Verify(court.Landing, court.GroundEntry);
            Debug.Log($"Terrace {site.siteId}: X {court.West} to {court.East}, Z {court.South} to {court.North}, " +
                $"lane {court.LaneWidth}m. Entry {court.GroundEntry}; turn {court.Turn}; landing {court.Landing}.");

            if (!save) return;
            AssetDatabase.CreateAsset(lowerRamp, site.RampAssetPath);
            AssetDatabase.AddObjectToAsset(upperRamp, site.RampAssetPath);
            surface.RemoveData();
            EditorUtility.CopySerialized(baked, original);
            EditorUtility.SetDirty(original);
            surface.navMeshData = original;
            surface.AddData();
            Object.DestroyImmediate(baked);
            EditorSceneManager.MarkSceneDirty(scene);
            if (!EditorSceneManager.SaveScene(scene)) throw new InvalidOperationException("Could not save the terrace scene.");
            AssetDatabase.SaveAssets();

            BoxCollider Mass(int index)
            {
                var body = parent.Find(site.massingPaths[index]);
                if (body == null || !body.TryGetComponent<BoxCollider>(out var collider) ||
                    !collider.enabled || !body.gameObject.activeInHierarchy ||
                    collider.center != Vector3.zero || collider.size != Vector3.one ||
                    (body.parent.lossyScale - Vector3.one).sqrMagnitude > .0001f ||
                    Quaternion.Angle(body.rotation, Quaternion.identity) > .01f)
                    throw new InvalidOperationException($"Terrace site {site.siteId} needs an active axis-aligned massing collider at {site.massingPaths[index]}.");
                return collider;
            }

            void CutCourt(BoxCollider originalMass, int floor)
            {
                Bounds bounds = originalMass.bounds;
                Transform east = originalMass.transform;
                east.gameObject.layer = floor == 4 ? LayerMask.NameToLayer("Obstacle") : ground;
                Tag(east.gameObject, floor, false);
                PlaceBox(east, court.East, bounds.max.x, bounds.min.z, bounds.max.z, bounds.min.y, bounds.max.y);
                Block(prefix + $"Floor {floor - 1} west return", bounds.min.x, court.West, bounds.min.z, bounds.max.z,
                    bounds.min.y, bounds.max.y, floor, east.gameObject.layer);
                Block(prefix + $"Floor {floor - 1} north return", court.West, court.East, court.North, bounds.max.z,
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
                var tag = new SerializedObject(piece.GetComponent<MapFloorSurface>() ?? piece.AddComponent<MapFloorSurface>());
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
