using System.Collections.Generic;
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
        private Map01PlacementDraft draft;
        private List<Map01PlacementIssue> placementIssues;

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

            if (selected >= 0 && selected < Count(data))
                EditorGUILayout.LabelField("Selected in Scene", Label(data, selected));
            using (new EditorGUILayout.HorizontalScope())
            {
                if (GUILayout.Button("Validate data")) issues = Map01Audit.CheckLayout(data);
                if (GUILayout.Button("Save base layout"))
                {
                    issues = Map01Audit.CheckLayout(data);
                    if (issues.Count == 0) AssetDatabase.SaveAssetIfDirty(data);
                }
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
                if (GUILayout.Button("Edit supplies and mission points"))
                {
                    layer = Layer.FixedSupplies;
                    selected = -1;
                    SceneView.RepaintAll();
                }
            }
            EditorGUILayout.HelpBox("Select a marker in Scene view, then drag it or edit its Inspector fields. " +
                "Bake after navigation changes. Sight and placement flags are editor metadata.", MessageType.Info);

            if (layer is Layer.FixedSupplies or Layer.SideObjectives) DrawPlacementDraft(data);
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
