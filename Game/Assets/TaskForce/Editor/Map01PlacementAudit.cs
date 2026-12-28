using System;
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace TaskForce.Rts.Editor
{
    internal readonly struct Map01PlacementIssue
    {
        internal readonly bool Error;
        internal readonly string Message;
        internal Map01PlacementIssue(bool error, string message) { Error = error; Message = message; }
    }

    public static class Map01PlacementAudit
    {
        internal static RtsPrototypeSettings SceneSettings(string scenePath) =>
            AssetDatabase.LoadAssetAtPath<RtsPrototypeSettings>(scenePath == Map01FloorAuthoring.ScenePath
                ? Map01FloorAuthoring.SettingsPath : Map01NavigationBaker.Root + "/Data/Map01Settings.asset");

        [MenuItem("Task Force/Map01/Validate fixed placements")]
        public static void Run()
        {
            var active = SceneManager.GetActiveScene();
            if (Application.isBatchMode && !Map01NavigationBaker.IsMapScene(active.path))
                active = EditorSceneManager.OpenScene(Map01NavigationBaker.ScenePath);

            var layout = AssetDatabase.LoadAssetAtPath<Map01Layout>(Map01NavigationBaker.LayoutPath);
            var settings = SceneSettings(active.path);
            if (layout == null || settings?.supplies == null)
                throw new InvalidOperationException("Map01 layout or supplies asset is missing.");
            var data = Map01PlacementData.Load(layout, settings.supplies);
            var issues = Check(layout, settings.supplies, data, Map01NavigationBaker.IsMapScene(active.path));
            foreach (var issue in issues)
            {
                if (issue.Error) Debug.LogError(issue.Message);
                else Debug.LogWarning(issue.Message);
            }
            if (issues.Any(issue => issue.Error))
                throw new InvalidOperationException("Map01 placement validation failed.");
            Debug.Log($"TFCORE14C: {data.SupplyCount} fixed supply points and {data.objectivePoints.Length} objectives passed.");
        }

        internal static List<Map01PlacementIssue> Check(Map01Layout layout, SupplySettings supplies,
            Map01PlacementData draft, bool hasScene)
        {
            var issues = new List<Map01PlacementIssue>();
            if (layout == null || supplies?.IsValid != true || draft == null)
            {
                issues.Add(new Map01PlacementIssue(true, "Map layout or valid supply definitions are missing."));
                return issues;
            }
            if (!hasScene) Error("Open the matching Map01 scene to validate ground and baked NavMesh before applying.");

            if (hasScene) Physics.SyncTransforms();
            var navigation = hasScene ? new MapSupplyPlacement(layout) : null;
            var regions = layout.regions ?? Array.Empty<Map01Layout.Region>();
            var authoredPositions = new Dictionary<(int Floor, Vector3 Position), string>();
            var resolvedPositions = new Dictionary<(int Floor, Vector3 Position), string>();
            long generators = 0;

            for (int i = 0; i < draft.SupplyCount; i++)
            {
                var row = draft.SupplyAt(i);
                string label = $"Fixed supply #{i + 1} ({row.Item ?? "missing ID"})";
                var configured = new SupplySettings.EquipmentPlacement
                { equipmentId = row.Item, quantity = row.Quantity, position = row.Point, floor = row.Floor };
                var definition = MapSupplyPlacement.FixedItem(supplies, configured);
                if (definition == null)
                    Error($"{label}: unknown item ID, invalid floor, or unsupported quantity {row.Quantity}.");
                else if (definition.Installation == InstallationKind.Generator) generators += row.Quantity;
                CheckPoint(label, row.Point, row.Floor, row.Region, inferRegion: true);
            }
            int generatorLimit = (layout.farming ?? new FarmPolicy()).generatorLimit;
            if (generators > generatorLimit)
                Error($"Fixed generators total {generators}, above the existing match limit {generatorLimit}.");

            var ids = new HashSet<string>(StringComparer.Ordinal);
            foreach (var row in draft.objectivePoints)
            {
                string label = $"Side objective '{row.id}'";
                if (!SurvivalObjectiveRules.IsPlayable(row.id)) Error($"{label}: unknown or unsupported mission ID.");
                else if (!ids.Add(row.id)) Error($"{label}: duplicate mission ID.");
                CheckPoint(label, row.position, row.floor, row.region, inferRegion: false);
            }
            foreach (var id in new[] { SurvivalObjectiveRules.Rescue, SurvivalObjectiveRules.Research })
                if (!ids.Contains(id)) Error($"Mission '{id}' has no configured point.");
            return issues;

            void Error(string message) => issues.Add(new Map01PlacementIssue(true, message));

            void CheckPoint(string label, Vector3 point, int floor, string regionId, bool inferRegion)
            {
                if (!CheckpointNumber.Vector(point) || !layout.Bounds.Contains(MapRoute.Flat(point)))
                {
                    Error($"{label}: position {point} is outside the map or is not finite.");
                    return;
                }
                string chosen = inferRegion && string.IsNullOrEmpty(regionId) ? InferredRegion(layout, point) : regionId;
                var region = regions.FirstOrDefault(candidate => !string.IsNullOrEmpty(chosen) && candidate.id == chosen);
                if (string.IsNullOrEmpty(region.id))
                    Error($"{label}: region '{chosen ?? "(none)"}' is missing or invalid.");
                else if (!InRegion(layout, region, point))
                    Error($"{label}: position {point} is outside region '{region.id}'.");
                if (floor < 1 || (!string.IsNullOrEmpty(region.id) && floor > region.floors))
                    Error($"{label}: floor {floor} is not available in region '{region.id}'.");

                CheckOverlap(authoredPositions, "authored", label, floor, point);
                if (navigation == null || floor < 1) return;
                var reason = navigation.Resolve(point, floor, out var resolved);
                if (reason != RoamingBlock.None)
                    Error($"{label} at {point}: {PlacementReason(reason)}");
                else
                {
                    CheckOverlap(resolvedPositions, "navigation-snapped", label, floor, resolved);
                    if ((resolved - point).sqrMagnitude > .25f)
                        issues.Add(new Map01PlacementIssue(false, $"{label} at {point}: snaps to {resolved}; review the marker position."));
                }
            }

            void CheckOverlap(Dictionary<(int, Vector3), string> positions, string kind, string label, int floor, Vector3 position)
            {
                if (positions.TryGetValue((floor, position), out string other))
                    Error($"{label}: duplicate {kind} position {position} with {other} on floor {floor}.");
                else positions.Add((floor, position), label);
            }
        }

        internal static string InferredRegion(Map01Layout layout, Vector3 point) =>
            (layout.regions ?? Array.Empty<Map01Layout.Region>()).Where(region => InRegion(layout, region, point))
                .OrderBy(region => (region.center - MapRoute.Flat(point)).sqrMagnitude)
                .ThenBy(region => region.id, StringComparer.Ordinal)
                .Select(region => region.id).FirstOrDefault();

        private static bool InRegion(Map01Layout layout, Map01Layout.Region region, Vector3 point)
        {
            var delta = MapRoute.Flat(point) - region.center;
            float half = layout.farmingRegionRadius;
            return float.IsFinite(half) && half > 0 && Mathf.Abs(delta.x) <= half && Mathf.Abs(delta.y) <= half;
        }

        private static string PlacementReason(RoamingBlock reason) => reason switch
        {
            RoamingBlock.Collision => "obstructed by scene geometry.",
            RoamingBlock.Unreachable => "no complete baked NavMesh route from the formation start.",
            _ => "invalid ground, floor, or NavMesh surface."
        };
    }
}
