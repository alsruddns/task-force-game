using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.SceneManagement;

namespace TaskForce.Rts.Editor
{
    public static class Map01Audit
    {
        private const float WindowToArrival = 300;
        private const float WindowToClose = 600;

        internal static string TerrainBoundsIssue(Rect zone, Rect map)
        {
            if (!(zone.width > 0 && zone.height > 0)) return "Terrain bounds must have positive width and depth.";
            if (!(zone.xMin >= map.xMin && zone.yMin >= map.yMin && zone.xMax <= map.xMax && zone.yMax <= map.yMax))
                return "Terrain bounds are outside the map.";
            return null;
        }

        internal static List<string> CheckLayout(Map01Layout data, int editedTerrain = -1, Rect proposedTerrain = default,
            Dictionary<int, int> terrainIssueRows = null)
        {
            terrainIssueRows?.Clear();
            var errors = new List<string>();
            if (data == null)
            {
                errors.Add("Map01Layout asset is missing.");
                return errors;
            }

            if (!data.matchGrowth.attributeGrowth.CanRestore)
                errors.Add("Match AP attribute bonuses must be finite and nonnegative.");
            if (!data.matchGrowth.Valid)
                errors.Add("Match growth needs 19 positive XP steps, nonnegative point grants, and four ordered R unlock levels from 1 to 20.");
            if (!data.matchExperienceSharing.Valid)
                errors.Add("Match XP sharing needs a positive finite radius and eight percentage values between 1 and 100.");

            var names = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            var candidates = new HashSet<Vector2>();
            Count(data.regions, 7, "regions");
            Count(data.wavePoints, 20, "wave candidates");
            Count(data.rescueCandidates, 5, "rescue candidates");
            Count(data.internalBridges, 3, "internal bridges");
            Count(data.outerBridges, 2, "outer bridges");

            if (!float.IsFinite(data.WalkMetersPerSecond) || data.WalkMetersPerSecond <= 0)
                errors.Add("Movement stat must produce a positive finite speed.");
            if (!float.IsFinite(data.floorHeight) || data.floorHeight <= 0 ||
                !float.IsFinite(data.previewPlacementWidth) || data.previewPlacementWidth <= 0)
                errors.Add("Floor height and preview placement footprint must be positive and finite.");
            if (!(data.ringRoadInset >= 15 && data.ringRoadInset < Map01Layout.Width * .5f))
                errors.Add("Ring-road inset lies outside the map.");
            if (!data.playableBounds.Contains(MapRoute.Flat(data.formationStart)))
                errors.Add($"Formation start {data.formationStart} is outside the forward-base preview bounds.");
            CheckPoint("formation-start", MapRoute.Flat(data.formationStart));
            CheckPoint("gate", MapRoute.Flat(data.gate));
            CheckPoint("timing-start", MapRoute.Flat(data.timingStart));
            CheckPoint("timing-end", MapRoute.Flat(data.timingEnd));
            CheckRiver(data.mainRiver, "main river");
            CheckRiver(data.riverBranch, "river branch");

            foreach (var region in data.regions)
            {
                CheckName(region.id, region.center);
                CheckPoint(region.id, region.center);
                if (region.floors < 1) errors.Add($"{region.id} {region.center}: floor count must be at least one.");
            }
            foreach (var bridge in data.internalBridges.Concat(data.outerBridges))
            {
                CheckName(bridge.id, bridge.from);
                CheckPoint(bridge.id + " start", bridge.from);
                CheckPoint(bridge.id + " end", bridge.to);
                if (bridge.from == bridge.to) errors.Add($"{bridge.id} {bridge.from}: crossing has zero length.");
            }
            for (int index = 0; index < data.terrainZones.Length; index++)
            {
                var zone = data.terrainZones[index];
                var bounds = index == editedTerrain ? proposedTerrain : zone.bounds;
                int firstIssue = errors.Count;
                CheckName(zone.id, bounds.center);
                if (TerrainBoundsIssue(bounds, data.Bounds) is { } issue) errors.Add($"{zone.id} {bounds.center}: {issue}");
                if (zone.floor < 1) errors.Add($"{zone.id} {bounds.center}: positive floor required.");
                if (terrainIssueRows != null)
                    for (int issueIndex = firstIssue; issueIndex < errors.Count; issueIndex++)
                        terrainIssueRows.Add(issueIndex, index);
            }
            for (int i = 0; i < data.wavePoints.Length; i++) Candidate(Map01Layout.WaveId(i), data.wavePoints[i]);
            for (int i = 0; i < data.rescueCandidates.Length; i++) Candidate(Map01Layout.RescueId(i), data.rescueCandidates[i]);
            return errors;

            void Count<T>(T[] values, int expected, string label)
            {
                if (values.Length != expected) errors.Add($"Expected {expected} {label}, found {values.Length}.");
            }
            void CheckPoint(string id, Vector2 point)
            {
                var bounds = data.Bounds;
                if (!(point.x >= bounds.xMin && point.x <= bounds.xMax && point.y >= bounds.yMin && point.y <= bounds.yMax))
                    errors.Add($"{id} {point}: outside map bounds.");
            }
            void CheckName(string id, Vector2 point)
            {
                if (string.IsNullOrWhiteSpace(id)) errors.Add($"{point}: required ID missing.");
                else if (!names.Add(id.Trim())) errors.Add($"{id} {point}: duplicate ID.");
            }
            void Candidate(string id, Vector2 point)
            {
                CheckName(id, point);
                CheckPoint(id, point);
                if (!candidates.Add(point)) errors.Add($"{id} {point}: duplicate candidate position.");
            }
            void CheckRiver(Vector2[] line, string id)
            {
                if (line.Length < 2) errors.Add($"{id}: at least two vertices required.");
                for (int i = 0; i < line.Length; i++)
                {
                    CheckPoint(id + " vertex " + (i + 1), line[i]);
                    if (i > 0 && line[i] == line[i - 1]) errors.Add($"{id} {line[i]}: repeated river vertex.");
                }
            }
        }

        [MenuItem("Task Force/Map01/Audit baked routes")]
        public static void Run()
        {
            if (!Map01NavigationBaker.IsMapScene(SceneManager.GetActiveScene().path))
            {
                if (!Application.isBatchMode && !EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
                EditorSceneManager.OpenScene(Map01NavigationBaker.ScenePath);
            }
            Export(AssetDatabase.LoadAssetAtPath<Map01Layout>(Map01NavigationBaker.LayoutPath));
        }

        internal static List<string> Export(Map01Layout data)
        {
            var errors = CheckLayout(data);
            if (errors.Count != 0) throw new InvalidOperationException(string.Join("\n", errors));

            var result = new StringBuilder();
            result.AppendLine("| Region | Rescue | NavMesh | m | Travel s | Arrive from 45:00 | Slack to 50:00 s | Slack to 55:00 s | Slack if leaving at 50:00 s |");
            result.AppendLine("| --- | --- | --- | ---: | ---: | ---: | ---: | ---: | ---: |");
            int passed = 0;
            foreach (var region in data.regions)
            for (int i = 0; i < data.rescueCandidates.Length; i++)
            {
                string id = Map01Layout.RescueId(i);
                Vector2 end = data.rescueCandidates[i];
                if (!MapRoute.TryMeasure(region.center, end, out float distance, out string reason))
                {
                    errors.Add($"{region.id} {region.center} → {id} {end}: {reason}");
                    result.AppendLine($"| {region.id} | {id} | {reason} | — | — | — | — | — | — |");
                    continue;
                }

                passed++;
                float seconds = distance / data.WalkMetersPerSecond;
                int arrival = 45 * 60 + Mathf.CeilToInt(seconds);
                result.AppendLine(FormattableString.Invariant(
                    $"| {region.id} | {id} | Complete | {distance:0.0} | {seconds:0.0} | {arrival / 60:00}:{arrival % 60:00} | {WindowToArrival - seconds:0.0} | {WindowToClose - seconds:0.0} | {WindowToArrival - seconds:0.0} |"));
            }

            var start = MapRoute.Flat(data.formationStart);
            for (int i = 0; i < data.wavePoints.Length; i++)
                if (!MapRoute.TryMeasure(start, data.wavePoints[i], out _, out string reason))
                    errors.Add($"{Map01Layout.WaveId(i)} {data.wavePoints[i]}: {reason}");
            CheckStraight(MapRoute.Flat(data.timingStart), MapRoute.Flat(data.timingEnd), "calibration lane");
            foreach (var bridge in data.internalBridges.Concat(data.outerBridges))
                CheckStraight(bridge.from, bridge.to, bridge.id);
            float e = data.Bounds.xMax - data.ringRoadInset;
            var ring = new[] { new Vector2(-e, -e), new Vector2(-e, e), new Vector2(e, e), new Vector2(e, -e) };
            for (int i = 0; i < ring.Length; i++)
                CheckStraight(ring[i], ring[(i + 1) % ring.Length], $"ring road leg {i + 1}");
            for (int row = 0; row < Map01Layout.SectorsPerSide; row++)
            for (int column = 0; column < Map01Layout.SectorsPerSide; column++)
            {
                var rect = data.Sector(column, row);
                bool connected = MapRoute.SectorSamples(rect).Any(point => MapRoute.TryMeasure(start, point, out _, out _));
                if (!connected) errors.Add($"Sector {column + 1}-{row + 1} {rect.center}: none of the nine samples connect.");
            }
            CheckBoundary(new Vector2(1505, 0));
            CheckBoundary(new Vector2(-1505, 0));
            CheckBoundary(new Vector2(0, 1505));
            CheckBoundary(new Vector2(0, -1505));

            result.AppendLine();
            result.AppendLine($"Complete routes: {passed}/{data.regions.Length * data.rescueCandidates.Length}. Issues: {errors.Count}.");
            foreach (var issue in errors)
            {
                result.AppendLine("- " + issue);
                Debug.LogError(issue);
            }
            Directory.CreateDirectory("Logs");
            string reportPath = SceneManager.GetActiveScene().path == Map01FloorAuthoring.ScenePath
                ? "Logs/MAP01C-Routes.md" : "Logs/MAP01B-Routes.md";
            File.WriteAllText(reportPath, result.ToString());
            Debug.Log($"MAP01B: {passed} complete rescue routes; {errors.Count} issues. See {reportPath}.");
            return errors;

            void CheckStraight(Vector2 from, Vector2 to, string id)
            {
                if (!MapRoute.TryGround(from, out var a) || !MapRoute.TryGround(to, out var b))
                    errors.Add($"{id} {from} → {to}: bank/road endpoint outside NavMesh.");
                else if (NavMesh.Raycast(a, b, out var hit, NavMesh.AllAreas))
                    errors.Add($"{id} {from} → {to}: straight corridor blocked at {hit.position}.");
            }
            void CheckBoundary(Vector2 point)
            {
                if (MapRoute.TryGround(point, out _)) errors.Add($"Boundary {point}: baked NavMesh extends beyond map.");
            }
        }


    }
}
