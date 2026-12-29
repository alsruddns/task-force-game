using System;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace TaskForce.Rts.Editor
{
    internal sealed class Map01BuildingPlacementWindow : EditorWindow
    {
        private Map01BuildingPlacement draft;
        private Map01Layout layout;
        private string accessReport;

        [MenuItem("Task Force/Map01/Place schematic building")]
        private static void Open() => GetWindow<Map01BuildingPlacementWindow>("Map01 Building");

        private void OnEnable()
        {
            layout = AssetDatabase.LoadAssetAtPath<Map01Layout>(Map01NavigationBaker.LayoutPath);
            SceneView.duringSceneGui += DrawPreview;
            UseTarget(Selection.activeGameObject);
        }

        private void OnDisable()
        {
            SceneView.duringSceneGui -= DrawPreview;
            SceneView.RepaintAll();
        }

        private void UseTarget(GameObject candidate)
        {
            accessReport = null;
            draft = candidate != null && Map01NavigationBaker.IsMapScene(candidate.scene.path)
                ? Map01BuildingPlacement.For(candidate.transform) : null;
            SceneView.RepaintAll();
        }

        private void OnGUI()
        {
            var selected = draft != null && draft.Target != null ? draft.Target.gameObject : null;
            EditorGUI.BeginChangeCheck();
            var picked = (GameObject)EditorGUILayout.ObjectField("Building", selected, typeof(GameObject), true);
            if (EditorGUI.EndChangeCheck()) UseTarget(picked);
            if (GUILayout.Button("Use selected scene object")) UseTarget(Selection.activeGameObject);
            if (draft == null || draft.Target == null)
            {
                EditorGUILayout.HelpBox("Select one Massing object under a Map01 schematic group.", MessageType.Info);
                return;
            }
            if (layout == null)
            {
                EditorGUILayout.HelpBox("The Map01 layout asset could not be loaded.", MessageType.Error);
                return;
            }

            EditorGUI.BeginChangeCheck();
            draft.Location = EditorGUILayout.Vector2Field("Position X / Z (m)", draft.Location);
            draft.Yaw = EditorGUILayout.FloatField("Heading (°)", draft.Yaw);
            if (EditorGUI.EndChangeCheck())
            {
                accessReport = null;
                SceneView.RepaintAll();
            }

            using (new EditorGUILayout.HorizontalScope())
            {
                if (GUILayout.Button("Snap to 5 m / 15°"))
                {
                    draft.Snap();
                    SceneView.RepaintAll();
                }
                if (GUILayout.Button("Reset draft")) UseTarget(selected);
            }
            if (draft == null) return;

            string issue = draft.Issue(layout.Bounds);
            if (issue != null) EditorGUILayout.HelpBox(issue, MessageType.Warning);
            else
            {
                DrawGroundCheck();
                DrawAccessCheck();
            }
            using (new EditorGUI.DisabledScope(issue != null || !draft.HasChanges))
                if (GUILayout.Button("Apply building placement") && draft.Apply(layout.Bounds))
                    UseTarget(selected);
        }

        private void DrawGroundCheck()
        {
            var current = draft.SampleGround(layout, proposed: false);
            var proposed = draft.HasChanges ? draft.SampleGround(layout, proposed: true) : current;
            EditorGUILayout.Space();
            EditorGUILayout.LabelField("Ground samples", "Current → Draft", EditorStyles.boldLabel);
            EditorGUILayout.LabelField("Walkable", $"{current.Walkable} → {proposed.Walkable}");
            EditorGUILayout.LabelField("Non-walkable", $"{current.NonWalkable} → {proposed.NonWalkable}");
            if (current.Outside != 0 || proposed.Outside != 0)
                EditorGUILayout.LabelField("Outside map", $"{current.Outside} → {proposed.Outside}");

            if (proposed.Walkable != 0)
                EditorGUILayout.HelpBox("The draft covers authored walkable ground at one or more sample points.", MessageType.Warning);
            EditorGUILayout.HelpBox("Nine points under each footprint. Authored terrain only; run the baked route audit for navigation.", MessageType.Info);
        }

        private void DrawAccessCheck()
        {
            if (GUILayout.Button("Check authored building access"))
            {
                var settings = Map01PlacementAudit.SceneSettings(draft.Target.gameObject.scene.path);
                accessReport = draft.DescribeAuthoredAccess(layout, settings?.supplies);
            }
            if (accessReport != null) EditorGUILayout.HelpBox(accessReport, MessageType.Info);
        }

        private void DrawPreview(SceneView view)
        {
            if (layout == null || draft == null || !draft.HasChanges || draft.Issue(layout.Bounds) != null) return;
            using (new Handles.DrawingScope(Color.cyan, draft.Matrix))
                Handles.DrawWireCube(draft.MeshBounds.center, draft.MeshBounds.size);
        }
    }

    internal sealed class Map01BuildingPlacement
    {
        private const string SchematicSuffix = " | schematic";
        private readonly Transform parent;
        private readonly Mesh mesh;
        private readonly Matrix4x4 originalMatrix;
        private readonly Vector3 originalPosition, originalScale;
        private readonly Quaternion originalRotation;
        private readonly float originalYaw;

        internal Transform Target { get; }
        internal Bounds MeshBounds => mesh.bounds;
        internal Vector2 Location { get; set; }
        internal float Yaw { get; set; }
        private Vector3 Position => new(Location.x, originalPosition.y, Location.y);
        private Quaternion Rotation => Quaternion.AngleAxis(Mathf.DeltaAngle(originalYaw, Yaw), Vector3.up) * originalRotation;
        internal bool HasChanges => !Location.Equals(MapRoute.Flat(originalPosition)) || Mathf.DeltaAngle(originalYaw, Yaw) != 0;
        internal Matrix4x4 Matrix => parent.localToWorldMatrix * Matrix4x4.TRS(
            parent.InverseTransformPoint(Position), Quaternion.Inverse(parent.rotation) * Rotation, originalScale);

        private Map01BuildingPlacement(Transform target, Mesh mesh)
        {
            Target = target;
            this.mesh = mesh;
            parent = target.parent;
            originalMatrix = target.localToWorldMatrix;
            originalPosition = target.position;
            originalRotation = target.rotation;
            originalScale = target.localScale;
            originalYaw = Yaw = target.eulerAngles.y;
            Location = MapRoute.Flat(originalPosition);
        }

        internal static Map01BuildingPlacement For(Transform target) =>
            EligibleMesh(target) is { } eligible ? new Map01BuildingPlacement(target, eligible) : null;

        private static Mesh EligibleMesh(Transform target)
        {
            if (target == null || EditorUtility.IsPersistent(target) || target.childCount != 0 ||
                !target.name.StartsWith("Massing ", StringComparison.Ordinal) ||
                target.parent is not Transform group || group == null || !group.name.EndsWith(SchematicSuffix, StringComparison.Ordinal) ||
                group.parent is not Transform overview || overview == null || overview.parent != null ||
                overview.name != Map01SceneAuthoring.OverviewName || target.GetComponents<Component>().Length != 3 ||
                !target.TryGetComponent<MeshRenderer>(out _) || !target.TryGetComponent<MeshFilter>(out var filter))
                return null;
            return filter.sharedMesh;
        }

        internal void Snap()
        {
            Location = new Vector2(Snap(Location.x, 5), Snap(Location.y, 5));
            Yaw = Snap(Yaw, 15);

            static float Snap(float value, float step) => Mathf.Round(value / step) * step;
        }

        internal string Issue(Rect map)
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode ||
                Target == null || mesh == null || EligibleMesh(Target) != mesh || Target.parent != parent ||
                !Target.localToWorldMatrix.Equals(originalMatrix))
                return "The building changed or is no longer eligible. Reset the draft in Edit Mode.";
            if (!float.IsFinite(Location.x) || !float.IsFinite(Location.y) || !float.IsFinite(Yaw))
                return "Position and heading must be finite.";

            var matrix = Matrix;
            var bounds = MeshBounds;
            for (int corner = 0; corner < 8; corner++)
            {
                var point = matrix.MultiplyPoint3x4(new Vector3(
                    (corner & 1) == 0 ? bounds.min.x : bounds.max.x,
                    (corner & 2) == 0 ? bounds.min.y : bounds.max.y,
                    (corner & 4) == 0 ? bounds.min.z : bounds.max.z));
                if (!(point.x >= map.xMin && point.x <= map.xMax && point.z >= map.yMin && point.z <= map.yMax))
                    return "The rotated building footprint extends outside the map.";
            }
            return null;
        }

        internal (int Walkable, int NonWalkable, int Outside) SampleGround(Map01Layout layout, bool proposed)
        {
            var bounds = MeshBounds;
            var matrix = proposed ? Matrix : originalMatrix;
            var footprint = Rect.MinMaxRect(bounds.min.x, bounds.min.z, bounds.max.x, bounds.max.z);
            int walkable = 0, nonWalkable = 0, outside = 0;
            var map = layout.Bounds;
            foreach (var local in MapRoute.SectorSamples(footprint))
            {
                var point = MapRoute.Flat(matrix.MultiplyPoint3x4(new Vector3(local.x, bounds.min.y, local.y)));
                if (!map.Contains(point)) outside++;
                else if (layout.GroundTraversable(point)) walkable++;
                else nonWalkable++;
            }
            return (walkable, nonWalkable, outside);
        }

        internal string DescribeAuthoredAccess(Map01Layout layout, SupplySettings supplies)
        {
            if (layout == null || Target == null || !Map01NavigationBaker.IsMapScene(Target.gameObject.scene.path))
                return "Open the authored Map01 scene to check building access.";
            if (HasChanges)
                return "The draft has no baked navigation. Reset the draft to check the current layout.";

            string regionId = parent.name[..^SchematicSuffix.Length];
            if (layout.regions == null || !layout.regions.Any(region => region.id == regionId))
                return $"No registered region matches '{regionId}'.";

            var parts = Target.gameObject.scene.GetRootGameObjects()
                .SelectMany(root => root.GetComponentsInChildren<EnvironmentPart>(true)).ToArray();
            var localDoors = parent.GetComponentsInChildren<EnvironmentPart>(true)
                .Where(part => part.kind == EnvironmentPartKind.PassageDoor).ToArray();
            int usableDoors = localDoors.Count(door => door.isActiveAndEnabled && door.ValidDefinition &&
                parts.Count(part => string.Equals(part.partId, door.partId, StringComparison.OrdinalIgnoreCase)) == 1);

            string report = $"{regionId}: {usableDoors}/{localDoors.Length} active, uniquely identified passage doors in this schematic group.";
            if (localDoors.Length == 0)
                report += "\nNo passage door is registered in this schematic group. The points below describe exterior ground access.";
            if (supplies == null)
                return report + "\nRegistered supply points unavailable.";

            Physics.SyncTransforms();
            var placement = new MapSupplyPlacement(layout);
            foreach (var anchor in supplies.equipment ?? Array.Empty<SupplySettings.EquipmentPlacement>())
            {
                if (anchor?.region != regionId) continue;
                string state = placement.TryResolve(anchor.position, anchor.floor, out _) ? "reachable" : "blocked or missing ground";
                report += $"\nExterior supply {anchor.equipmentId}, floor {anchor.floor}, {anchor.position}: {state}.";
            }
            return report;
        }

        internal bool Apply(Rect map)
        {
            if (Issue(map) != null) return false;
            if (!HasChanges) return true;
            Undo.RegisterCompleteObjectUndo(Target, "Place Map01 schematic building");
            Target.SetPositionAndRotation(Position, Rotation);
            PrefabUtility.RecordPrefabInstancePropertyModifications(Target);
            EditorSceneManager.MarkSceneDirty(Target.gameObject.scene);
            return true;
        }
    }
}
