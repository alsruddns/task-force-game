using System;
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace TaskForce.Rts.Editor
{
    [CustomEditor(typeof(Map01Layout))]
    internal sealed class Map01LayoutInspector : UnityEditor.Editor
    {
        private enum Layer { Sectors, Regions, Start, Waves, Rescue, SideObjectives, FixedSupplies, Terrain }
        private Layer layer;
        private int selected = -1;
        private List<string> issues;
        private readonly Dictionary<int, int> terrainIssueRows = new();
        private Map01PlacementDraft draft;
        private Map01TerrainBoundsDraft terrainDraft;
        private List<Map01PlacementIssue> placementIssues;

        public override void OnInspectorGUI()
        {
            var data = (Map01Layout)target;
            var chosen = (Layer)EditorGUILayout.EnumPopup("Scene overlay", layer);
            if (chosen != layer)
            {
                layer = chosen;
                selected = -1;
                terrainDraft = null;
                SceneView.RepaintAll();
            }

            if (selected >= 0 && selected < Count(data))
                EditorGUILayout.LabelField("Selected in Scene", Label(data, selected));
            using (new EditorGUILayout.HorizontalScope())
            {
                if (GUILayout.Button("Validate data")) ValidateLayout();
                if (GUILayout.Button("Save base layout"))
                {
                    ValidateLayout();
                    if (issues.Count == 0) AssetDatabase.SaveAssetIfDirty(data);
                }
            }
            if (issues != null)
            {
                if (issues.Count == 0) EditorGUILayout.HelpBox("Layout data passed. Bake and audit to check real connectivity.", MessageType.Info);
                for (int i = 0; i < issues.Count; i++)
                {
                    EditorGUILayout.HelpBox(issues[i], MessageType.Error);
                    if (!terrainIssueRows.TryGetValue(i, out int zone)) continue;
                    using (new EditorGUI.DisabledScope(HasOtherTerrainDraft(zone)))
                        if (GUILayout.Button(new GUIContent($"Select terrain zone #{zone + 1}",
                            "Apply or reset another terrain draft before changing zones.")))
                        {
                            SelectTerrainIssue(i);
                            GUIUtility.ExitGUI();
                        }
                }
            }

            using (new EditorGUI.DisabledScope(!Map01NavigationBaker.IsMapScene(SceneManager.GetActiveScene().path)))
            {
                if (GUILayout.Button("Bake world navigation and audit")) Map01NavigationBaker.Bake();
                if (GUILayout.Button("Audit current NavMesh"))
                {
                    terrainIssueRows.Clear();
                    issues = Map01Audit.Export(data);
                }
                if (GUILayout.Button("Edit supplies and mission points"))
                {
                    layer = Layer.FixedSupplies;
                    selected = -1;
                    SceneView.RepaintAll();
                }
            }
            EditorGUILayout.HelpBox("Select a marker in Scene view, then drag it or edit its Inspector fields. " +
                "Bake after navigation changes. Sight and placement flags are editor metadata.", MessageType.Info);

            if (layer == Layer.Regions)
            {
                if (GUILayout.Button("Export region placement JSON")) ExportRegionManifest(data);
                if (GUILayout.Button("Validate region placement JSON (read-only)")) ValidateRegionManifest(data);
                if (GUILayout.Button("Compare two region exports (read-only)")) CompareRegionExports();
            }
            if (layer == Layer.Terrain) DrawTerrainBounds(data);
            if (DraftLayer) DrawPlacementDraft(data);
            EditorGUI.BeginChangeCheck();
            serializedObject.Update();
            DrawPropertiesExcluding(serializedObject, "m_Script", "objectivePoints");
            serializedObject.ApplyModifiedProperties();
            if (EditorGUI.EndChangeCheck())
            {
                issues = null;
                placementIssues = null;
                SceneView.RepaintAll();
            }
        }

        internal IReadOnlyList<string> ValidateLayout() =>
            issues = Map01Audit.CheckLayout((Map01Layout)target, terrainIssueRows: terrainIssueRows);

        internal Map01TerrainBoundsDraft SelectTerrainIssue(int issueIndex)
        {
            if (issues == null || !terrainIssueRows.TryGetValue(issueIndex, out int zone) || HasOtherTerrainDraft(zone))
                return null;

            // An Undo or an edit from another Inspector can invalidate the reported row.
            string message = issues[issueIndex];
            ValidateLayout();
            if (!terrainIssueRows.TryGetValue(issueIndex, out int currentZone) || currentZone != zone || issues[issueIndex] != message)
                return null;

            layer = Layer.Terrain;
            selected = zone;
            var layout = (Map01Layout)target;
            if (terrainDraft == null || terrainDraft.Index != zone || (!terrainDraft.HasChanges && !terrainDraft.Matches(layout)))
                terrainDraft = new Map01TerrainBoundsDraft(layout, zone);
            SceneView.RepaintAll();
            Repaint();
            return terrainDraft;
        }

        private bool HasOtherTerrainDraft(int zone) => terrainDraft is { HasChanges: true } && terrainDraft.Index != zone;

        private static void ExportRegionManifest(Map01Layout data)
        {
            const string title = "Export Map01 region placement";
            if (EditorUtility.IsDirty(data))
            {
                EditorUtility.DisplayDialog(title, "Save the base layout before exporting its region coordinates.", "OK");
                return;
            }

            string path = EditorUtility.SaveFilePanel(title, "", "Map01RegionManifest", "json");
            if (string.IsNullOrEmpty(path)) return;
            try
            {
                Map01RegionManifest.Write(path, data);
                Debug.Log("Map01 region placement manifest: " + path);
            }
            catch (Exception error) when (error is IOException or UnauthorizedAccessException or InvalidDataException)
            {
                EditorUtility.DisplayDialog(title, error.Message, "OK");
            }
        }

        private static void CompareRegionExports()
        {
            const string title = "Compare Map01 region exports";
            string before = EditorUtility.OpenFilePanel("Select the earlier Map01 region export", "", "json");
            if (string.IsNullOrEmpty(before)) return;
            string after = EditorUtility.OpenFilePanel("Select the later Map01 region export", Path.GetDirectoryName(before), "json");
            if (string.IsNullOrEmpty(after)) return;

            var result = Map01RegionManifestComparison.CompareFiles(before, after);
            if (result.Valid) Debug.Log(result.Report);
            else Debug.LogWarning(result.Report);
            EditorUtility.DisplayDialog(title, result.Valid ? "Comparison ready in the Unity Console." :
                "Comparison rejected. See the Unity Console for file errors.", "OK");
        }

        private static void ValidateRegionManifest(Map01Layout data)
        {
            const string title = "Validate Map01 region placement";
            if (EditorUtility.IsDirty(data))
            {
                EditorUtility.DisplayDialog(title, "Save or discard layout edits before comparing a manifest.", "OK");
                return;
            }

            string path = EditorUtility.OpenFilePanel(title, "", "json");
            if (string.IsNullOrEmpty(path)) return;
            var validationIssues = Map01RegionManifestValidation.CheckFile(path, data);
            EditorUtility.DisplayDialog(title, validationIssues.Count == 0
                ? "The manifest matches the saved Map01 layout."
                : string.Join("\n", validationIssues), "OK");
        }

        private void DrawTerrainBounds(Map01Layout data)
        {
            if (selected >= data.terrainZones.Length)
            {
                selected = -1;
                terrainDraft = null;
            }
            var labels = new string[data.terrainZones.Length + 1];
            labels[0] = "Select a terrain zone";
            for (int index = 0; index < data.terrainZones.Length; index++) labels[index + 1] = Label(data, index);

            int picked = EditorGUILayout.Popup("Terrain zone", selected + 1, labels) - 1;
            if (picked != selected)
            {
                selected = picked;
                terrainDraft = null;
                SceneView.RepaintAll();
            }
            if (selected < 0 || selected >= data.terrainZones.Length) return;
            if (terrainDraft?.Index != selected || (!terrainDraft.HasChanges && !terrainDraft.Matches(data)))
                terrainDraft = new Map01TerrainBoundsDraft(data, selected);

            EditorGUILayout.LabelField("Zone ID", data.terrainZones[selected].id);
            EditorGUI.BeginChangeCheck();
            terrainDraft.Minimum = EditorGUILayout.Vector2Field("Minimum X / Z (m)", terrainDraft.Minimum);
            terrainDraft.Maximum = EditorGUILayout.Vector2Field("Maximum X / Z (m)", terrainDraft.Maximum);
            if (EditorGUI.EndChangeCheck()) SceneView.RepaintAll();

            using (new EditorGUILayout.HorizontalScope())
            {
                if (GUILayout.Button("Snap draft to 5 m grid"))
                {
                    terrainDraft.SnapToGrid();
                    SceneView.RepaintAll();
                }
                if (GUILayout.Button("Reset bounds draft"))
                {
                    terrainDraft = new Map01TerrainBoundsDraft(data, selected);
                    SceneView.RepaintAll();
                }
            }

            var proposed = terrainDraft.Proposed;
            string issue = terrainDraft.Issue(data);
            if (issue != null) EditorGUILayout.HelpBox(issue, MessageType.Warning);
            else EditorGUILayout.LabelField("Draft area", $"{proposed.width:0.##} × {proposed.height:0.##} m · {proposed.width * proposed.height:0.##} m²");

            using (new EditorGUI.DisabledScope(issue != null || !terrainDraft.HasChanges))
                if (GUILayout.Button("Apply terrain bounds"))
                {
                    terrainIssueRows.Clear();
                    if (terrainDraft.Apply(data, out issues))
                    {
                        terrainDraft = new Map01TerrainBoundsDraft(data, selected);
                        issues = null;
                        SceneView.RepaintAll();
                    }
                    Repaint();
                }
        }

        private bool DraftLayer => layer is Layer.FixedSupplies or Layer.SideObjectives;

        private void DrawPlacementDraft(Map01Layout data)
        {
            string scene = SceneManager.GetActiveScene().path;
            if (AssetDatabase.GetAssetPath(data) != Map01NavigationBaker.LayoutPath ||
                !Map01NavigationBaker.IsMapScene(scene))
            {
                EditorGUILayout.HelpBox("Select the Map01 layout asset with Map01 or Map01Floors active. Placement drafts stay separate from the asset until applied.", MessageType.Warning);
                return;
            }

            var settings = Map01PlacementAudit.SceneSettings(scene);
            if (settings?.supplies == null)
            {
                EditorGUILayout.HelpBox("The active scene's supply settings could not be loaded.", MessageType.Error);
                return;
            }

            if (draft == null)
            {
                draft = CreateInstance<Map01PlacementDraft>();
                draft.hideFlags = HideFlags.HideAndDontSave;
                draft.Reload(data, settings);
                placementIssues = Map01PlacementAudit.Check(data, settings.supplies, draft.placements, true);
            }
            if (draft.Source != settings)
            {
                EditorGUILayout.HelpBox("This draft belongs to another Map01 scene. Reload to edit the active scene's placements.", MessageType.Warning);
                if (GUILayout.Button("Reload draft for active scene")) ReloadPlacementDraft(data, settings);
                return;
            }

            EditorGUILayout.HelpBox("Draft changes stay in this Inspector until applied. Drag markers in the Scene view or edit the fields below. " +
                "An empty item region is inferred from the existing map region areas. Two mission IDs are supported. The random spawn rules are separate.", MessageType.Info);
            EditorGUILayout.LabelField("Allowed regions", string.Join(", ", System.Array.ConvertAll(data.regions, region => region.id)), EditorStyles.wordWrappedLabel);
            var editable = new SerializedObject(draft);
            var placements = editable.FindProperty("placements");
            if (layer == Layer.SideObjectives)
                EditorGUILayout.PropertyField(placements.FindPropertyRelative("objectivePoints"), true);
            else
            {
                EditorGUILayout.PropertyField(placements.FindPropertyRelative("cratePositions"), new GUIContent("Treatment points (floor 1)"), true);
                EditorGUILayout.PropertyField(placements.FindPropertyRelative("cureCratePositions"), new GUIContent("Infection cure points (floor 1)"), true);
                EditorGUILayout.PropertyField(placements.FindPropertyRelative("equipment"), new GUIContent("Items by region, quantity and floor"), true);
            }
            if (editable.ApplyModifiedProperties())
            {
                placementIssues = null;
                SceneView.RepaintAll();
            }

            using (new EditorGUILayout.HorizontalScope())
            {
                if (GUILayout.Button("Validate draft"))
                    placementIssues = Map01PlacementAudit.Check(data, settings.supplies, draft.placements, true);
                if (GUILayout.Button("Reload draft from assets")) ReloadPlacementDraft(data, settings);
                using (new EditorGUI.DisabledScope(!draft.HasChanges))
                    if (GUILayout.Button("Validate, apply and save") && draft.Apply(data, settings, true, out placementIssues))
                    {
                        AssetDatabase.SaveAssetIfDirty(data);
                        AssetDatabase.SaveAssetIfDirty(settings);
                    }
            }

            if (placementIssues == null) return;
            if (placementIssues.Count == 0)
                EditorGUILayout.HelpBox("Fixed supplies and mission points passed validation.", MessageType.Info);
            foreach (var issue in placementIssues)
                EditorGUILayout.HelpBox(issue.Message, issue.Error ? MessageType.Error : MessageType.Warning);
        }

        private void ReloadPlacementDraft(Map01Layout data, RtsPrototypeSettings settings)
        {
            Undo.RecordObject(draft, "Reload Map01 placement draft");
            draft.Reload(data, settings);
            selected = -1;
            placementIssues = Map01PlacementAudit.Check(data, settings.supplies, draft.placements, true);
            SceneView.RepaintAll();
        }

        private void OnEnable() => SceneView.duringSceneGui += DrawScene;

        private void OnDisable()
        {
            SceneView.duringSceneGui -= DrawScene;
            if (draft != null) DestroyImmediate(draft);
        }

        private void DrawScene(SceneView view)
        {
            if (target is not Map01Layout data || !Map01NavigationBaker.IsMapScene(SceneManager.GetActiveScene().path)) return;
            if (DraftLayer && (draft == null || draft.Source != Map01PlacementAudit.SceneSettings(SceneManager.GetActiveScene().path))) return;
            if (selected >= Count(data)) selected = -1;
            Handles.color = new Color(.35f, .9f, .95f);
            Handles.DrawWireCube(At(data.Bounds.center), new Vector3(data.Bounds.width, 0, data.Bounds.height));

            for (int i = 0; i < Count(data); i++)
            {
                var p = MarkerPosition(data, i);
                if (!CheckpointNumber.Vector(p)) continue;
                Handles.color = selected == i ? Color.yellow : Color.cyan;
                if (layer == Layer.Sectors)
                {
                    var sector = data.Sector(i % Map01Layout.SectorsPerSide, i / Map01Layout.SectorsPerSide);
                    Handles.DrawWireCube(p, new Vector3(sector.width, 0, sector.height));
                }
                if (layer == Layer.Terrain)
                {
                    var zone = data.terrainZones[i];
                    Handles.color = selected == i ? Color.yellow : zone.walkable ? Color.green : Color.red;
                    Handles.DrawWireCube(p, new Vector3(zone.bounds.width, 0, zone.bounds.height));
                }
                float handleSize = HandleUtility.GetHandleSize(p) * .12f;
                if (Handles.Button(p, Quaternion.identity, handleSize, handleSize, Handles.DotHandleCap))
                {
                    if (selected != i) terrainDraft = null;
                    selected = i;
                    Repaint();
                }

                Handles.Label(p + Vector3.up * 2, Label(data, i));
            }

            if (selected < 0 || layer == Layer.Sectors) return;
            if (layer == Layer.Terrain && terrainDraft?.Index == selected && terrainDraft.HasChanges)
            {
                if (terrainDraft.Issue(data) == null)
                {
                    var proposed = terrainDraft.Proposed;
                    Handles.color = Color.cyan;
                    Handles.DrawWireCube(At(proposed.center) + Vector3.up * .05f, new Vector3(proposed.width, 0, proposed.height));
                    Handles.Label(At(proposed.center) + Vector3.up * 4, "Terrain bounds draft");
                }
                return;
            }
            Vector3 previous = MarkerPosition(data, selected);
            if (!CheckpointNumber.Vector(previous)) return;
            EditorGUI.BeginChangeCheck();
            Vector3 moved = Handles.PositionHandle(previous, Quaternion.identity);
            if (!EditorGUI.EndChangeCheck()) return;
            if (DraftLayer)
            {
                Undo.RecordObject(draft, "Move Map01 draft marker");
                if (layer == Layer.SideObjectives) draft.placements.objectivePoints[selected].position = moved;
                else draft.placements.MoveSupply(selected, moved);
                placementIssues = null;
            }
            else
            {
                Undo.RecordObject(data, "Move Map01 layout marker");
                SetPosition(data, selected, MapRoute.Flat(moved));
                EditorUtility.SetDirty(data);
                issues = null;
            }
            Repaint();
        }

        private int Count(Map01Layout data) => layer switch
        {
            Layer.Sectors => Map01Layout.SectorsPerSide * Map01Layout.SectorsPerSide,
            Layer.Regions => data.regions.Length,
            Layer.Start => 1,
            Layer.Waves => data.wavePoints.Length,
            Layer.Rescue => data.rescueCandidates.Length,
            Layer.SideObjectives => draft?.placements.objectivePoints.Length ?? 0,
            Layer.FixedSupplies => draft?.placements.SupplyCount ?? 0,
            _ => data.terrainZones.Length
        };

        private string Label(Map01Layout data, int i) => layer switch
        {
            Layer.Sectors => $"Sector {i % Map01Layout.SectorsPerSide + 1}-{i / Map01Layout.SectorsPerSide + 1}",
            Layer.Regions => $"{data.regions[i].id} ({data.regions[i].floors} floors)",
            Layer.Start => "Formation start",
            Layer.Waves => Map01Layout.WaveId(i),
            Layer.Rescue => Map01Layout.RescueId(i),
            Layer.SideObjectives => $"{draft.placements.objectivePoints[i].id} ({draft.placements.objectivePoints[i].region})",
            Layer.FixedSupplies => FixedLabel(data, i),
            _ => $"{data.terrainZones[i].id} (floor {data.terrainZones[i].floor})"
        };

        private Vector2 Position(Map01Layout data, int i) => layer switch
        {
            Layer.Sectors => data.Sector(i % Map01Layout.SectorsPerSide, i / Map01Layout.SectorsPerSide).center,
            Layer.Regions => data.regions[i].center,
            Layer.Start => MapRoute.Flat(data.formationStart),
            Layer.Waves => data.wavePoints[i],
            Layer.Rescue => data.rescueCandidates[i],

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

        private Vector3 MarkerPosition(Map01Layout data, int i) => layer switch
        {
            Layer.SideObjectives => draft.placements.objectivePoints[i].position,
            Layer.FixedSupplies => draft.placements.SupplyAt(i).Point,
            _ => At(Position(data, i))
        };

        private string FixedLabel(Map01Layout data, int index)
        {
            var row = draft.placements.SupplyAt(index);
            string region = string.IsNullOrEmpty(row.Region) ? Map01PlacementAudit.InferredRegion(data, row.Point) : row.Region;
            return $"{row.Item} ×{row.Quantity} · {region ?? "No region"} · floor {row.Floor}";
        }

        private static Vector3 At(Vector2 point) => new(point.x, .1f, point.y);
    }
}
