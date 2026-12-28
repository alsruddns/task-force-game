using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace TaskForce.Rts.Editor
{
    [CustomEditor(typeof(Map01Layout))]
    internal sealed class Map01LayoutInspector : UnityEditor.Editor
    {
        private enum Layer { Sectors, Regions, Start, Waves, Rescue, SideObjectives, Terrain }
        private Layer layer;
        private int selected = -1;
        private List<string> issues;

        public override void OnInspectorGUI()
        {
            var data = (Map01Layout)target;
            var chosen = (Layer)EditorGUILayout.EnumPopup("Scene overlay", layer);
            if (chosen != layer)
            {
                layer = chosen;
                selected = -1;
                SceneView.RepaintAll();
            }

            if (selected >= 0) EditorGUILayout.LabelField("Selected in Scene", Label(data, selected));
            using (new EditorGUILayout.HorizontalScope())
            {
                if (GUILayout.Button("Validate data")) issues = Map01Audit.CheckLayout(data);
                if (GUILayout.Button("Save layout")) AssetDatabase.SaveAssetIfDirty(data);
            }
            if (issues != null)
            {
                if (issues.Count == 0) EditorGUILayout.HelpBox("Layout data passed. Bake and audit to check real connectivity.", MessageType.Info);
                foreach (string issue in issues) EditorGUILayout.HelpBox(issue, MessageType.Error);
            }

            using (new EditorGUI.DisabledScope(!Map01NavigationBaker.IsMapScene(SceneManager.GetActiveScene().path)))
            {
                if (GUILayout.Button("Bake world navigation and audit")) Map01NavigationBaker.Bake();
                if (GUILayout.Button("Audit current NavMesh")) issues = Map01Audit.Export(data);
                if (GUILayout.Button("Validate fixed supplies")) issues = CheckFixedSupplies(data, CurrentMapSettings());
                if (GUILayout.Button("Validate side objectives")) issues = CheckObjectives(data);
                if (GUILayout.Button("Edit fixed supply data")) Selection.activeObject = CurrentMapSettings();
            }
            EditorGUILayout.HelpBox("Select a marker in Scene view, then drag it or edit its Inspector fields. " +
                "Bake after navigation changes. Sight and placement flags are editor metadata.", MessageType.Info);

            if (DrawDefaultInspector())
            {
                issues = null;
                SceneView.RepaintAll();
            }
        }

        private static RtsPrototypeSettings CurrentMapSettings()
        {
            string scene = SceneManager.GetActiveScene().path;
            string name = scene.EndsWith("Map01Floors.unity", System.StringComparison.Ordinal)
                ? "Map01FloorSettings" : "Map01Settings";
            return AssetDatabase.LoadAssetAtPath<RtsPrototypeSettings>(Map01NavigationBaker.Root + "/Data/" + name + ".asset");
        }

        private static List<string> CheckObjectives(Map01Layout layout)
        {
            var issues = new List<string>();
            var validation = new MapSupplyPlacement(layout);
            var positions = new HashSet<Vector3>();
            foreach (var point in layout.objectivePoints ?? System.Array.Empty<Map01Layout.ObjectivePoint>())
            {
                if (!MapSupplyPlacement.CanConfigureObjectivePoint(layout, point) || !validation.TryResolve(point.position, point.floor, out var position))
                    issues.Add($"Side objective {point.id} in {point.region}: invalid definition, floor, terrain or route.");
                else if (!positions.Add(position))
                    issues.Add($"Side objective {point.id}: duplicate position {position}.");
            }
            return issues;
        }

        private static List<string> CheckFixedSupplies(Map01Layout layout, RtsPrototypeSettings settings)
        {
            var issues = new List<string>();
            var supplies = settings != null ? settings.supplies : null;
            if (supplies == null)
            {
                issues.Add("Map supply settings are missing.");
                return issues;
            }
            var validation = new MapSupplyPlacement(layout);
            var points = new HashSet<Vector3>();
            foreach (var point in supplies.cratePositions ?? System.Array.Empty<Vector3>())
                Check("Treatment", point, 1);
            foreach (var point in supplies.cureCratePositions ?? System.Array.Empty<Vector3>())
                Check("Infection cure", point, 1);
            foreach (var item in supplies.equipment ?? System.Array.Empty<SupplySettings.EquipmentPlacement>())
            {
                if (!MapSupplyPlacement.CanConfigureFixedItem(supplies, item))
                    issues.Add($"Invalid fixed item ID, quantity or floor: {item?.equipmentId}");
                else Check(item.equipmentId, item.position, item.floor);
            }
            return issues;

            void Check(string label, Vector3 point, int floor)
            {
                if (!validation.TryResolve(point, floor, out var position))
                    issues.Add($"{label} at {point}: terrain, floor or route is unavailable.");
                else if (!points.Add(position))
                    issues.Add($"{label} at {point}: duplicate fixed supply position.");
            }
        }

        private void OnEnable() => SceneView.duringSceneGui += DrawScene;
        private void OnDisable() => SceneView.duringSceneGui -= DrawScene;

        private void DrawScene(SceneView view)
        {
            if (target is not Map01Layout data || !Map01NavigationBaker.IsMapScene(SceneManager.GetActiveScene().path)) return;
            if (selected >= Count(data)) selected = -1;
            Handles.color = new Color(.35f, .9f, .95f);
            Handles.DrawWireCube(At(data.Bounds.center), new Vector3(data.Bounds.width, 0, data.Bounds.height));

            for (int i = 0; i < Count(data); i++)
            {
                var p = MarkerPosition(data, i);
                Handles.color = selected == i ? Color.yellow : Color.cyan;
                if (layer == Layer.Sectors)
                {
                    var sector = data.Sector(i % Map01Layout.SectorsPerSide, i / Map01Layout.SectorsPerSide);
                    Handles.DrawWireCube(p, new Vector3(sector.width, 0, sector.height));
                }
                if (layer == Layer.Terrain)
                {
                    var zone = data.terrainZones[i];
                    Handles.color = zone.walkable ? Color.green : Color.red;
                    Handles.DrawWireCube(p, new Vector3(zone.bounds.width, 0, zone.bounds.height));
                }
                float handleSize = HandleUtility.GetHandleSize(p) * .12f;
                if (Handles.Button(p, Quaternion.identity, handleSize, handleSize, Handles.DotHandleCap))
                {
                    selected = i;
                    Repaint();
                }

                Handles.Label(p + Vector3.up * 2, Label(data, i));
            }

            if (selected < 0 || layer == Layer.Sectors) return;
            Vector3 previous = MarkerPosition(data, selected);
            EditorGUI.BeginChangeCheck();
            Vector3 moved = Handles.PositionHandle(previous, Quaternion.identity);
            if (!EditorGUI.EndChangeCheck()) return;
            Undo.RecordObject(data, "Move Map01 layout marker");
            if (layer == Layer.SideObjectives) data.objectivePoints[selected].position = moved;
            else SetPosition(data, selected, MapRoute.Flat(moved));
            EditorUtility.SetDirty(data);
            issues = null;
            Repaint();
        }

        private int Count(Map01Layout data) => layer switch
        {
            Layer.Sectors => Map01Layout.SectorsPerSide * Map01Layout.SectorsPerSide,
            Layer.Regions => data.regions.Length,
            Layer.Start => 1,
            Layer.Waves => data.wavePoints.Length,
            Layer.Rescue => data.rescueCandidates.Length,
            Layer.SideObjectives => data.objectivePoints?.Length ?? 0,
            _ => data.terrainZones.Length
        };

        private string Label(Map01Layout data, int i) => layer switch
        {
            Layer.Sectors => $"Sector {i % Map01Layout.SectorsPerSide + 1}-{i / Map01Layout.SectorsPerSide + 1}",
            Layer.Regions => $"{data.regions[i].id} ({data.regions[i].floors} floors)",
            Layer.Start => "Formation start",
            Layer.Waves => Map01Layout.WaveId(i),
            Layer.Rescue => Map01Layout.RescueId(i),
            Layer.SideObjectives => $"{data.objectivePoints[i].id} ({data.objectivePoints[i].region})",
            _ => $"{data.terrainZones[i].id} (floor {data.terrainZones[i].floor})"
        };

        private Vector2 Position(Map01Layout data, int i) => layer switch
        {
            Layer.Sectors => data.Sector(i % Map01Layout.SectorsPerSide, i / Map01Layout.SectorsPerSide).center,
            Layer.Regions => data.regions[i].center,
            Layer.Start => MapRoute.Flat(data.formationStart),
            Layer.Waves => data.wavePoints[i],
            Layer.Rescue => data.rescueCandidates[i],
            Layer.SideObjectives => MapRoute.Flat(data.objectivePoints[i].position),
            _ => data.terrainZones[i].bounds.center
        };

        private void SetPosition(Map01Layout data, int i, Vector2 point)
        {
            switch (layer)
            {
                case Layer.Regions: data.regions[i].center = point; break;
                case Layer.Start: data.formationStart = new Vector3(point.x, data.formationStart.y, point.y); break;
                case Layer.Waves: data.wavePoints[i] = point; break;
                case Layer.Rescue: data.rescueCandidates[i] = point; break;
                case Layer.Terrain:
                    var zone = data.terrainZones[i];
                    zone.bounds.center = point;
                    data.terrainZones[i] = zone;
                    break;
            }
        }

        private Vector3 MarkerPosition(Map01Layout data, int i) => layer == Layer.SideObjectives
            ? data.objectivePoints[i].position : At(Position(data, i));

        private static Vector3 At(Vector2 point) => new(point.x, .1f, point.y);
    }
}
