using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using Object = UnityEngine.Object;

namespace TaskForce.Rts.Tests
{
    public sealed class Map01DevelopmentEnvironmentPartTests
    {
        private const string WallId = "00aaa1bd9383435eb0f6d2b486222916";
        private const string WindowId = "00bbb90e2920470b804ba8be8e731243";
        private static readonly Vector3 Origin = new(-1050, 36, -1200);

        [UnityTest]
        public IEnumerator AuthoredTrainingPassagesPreserveVisibilityAndLegacyOpenDefaults()
        {
            yield return SceneManager.LoadSceneAsync("Map01");
            yield return null;
            var command = Object.FindFirstObjectByType<UnitCommand>();
            var normal = command.GetComponent<FormationPanel>();
            if (normal != null) Object.Destroy(normal);
            yield return null;
            var panel = command.OpenDevelopmentRoster();

            try
            {
                Assert.That(panel.Roster.Add(DevelopmentRoleCatalog.LogisticsRoleId), Is.EqualTo(FormationIssue.None));
                Assert.That(panel.TryStartTraining(), Is.True);
                var doors = command.DevelopmentEnvironmentParts.Where(part => part.kind == EnvironmentPartKind.PassageDoor).ToArray();
                Assert.That(doors, Has.Length.EqualTo(2));
                var clinic = doors.Single(door => door.partId == "363eb983e1874f45b892318b49dd057a");
                var warehouse = doors.Single(door => door != clinic);
                Assert.That(MapRoute.TryGround(MapRoute.Flat(clinic.transform.position + Vector3.back * 4), out var outside), Is.True);
                Assert.That(MapRoute.TryGround(MapRoute.Flat(clinic.transform.position + Vector3.forward * 8), out var inside), Is.True);
                Assert.That(command.DevelopmentTrainingUnits[0].Navigation.Agent.Warp(outside), Is.True);
                Assert.That(command.DevelopmentExplorationBlocked(outside, inside), Is.False);
                Assert.That(command.SetDevelopmentEnvironmentPartState(clinic.partId, EnvironmentPartState.Closed), Is.True);
                Assert.That(command.DevelopmentExplorationBlocked(outside, inside), Is.True);
                yield return WaitFor(() => !command.DevelopmentTrainingUnits[0].Navigation.TryPlan(inside, new NavMeshPath()));

                Assert.That(panel.SaveSessionCheckpoint(), Is.True);
                Assert.That(command.SetDevelopmentEnvironmentPartState(clinic.partId, EnvironmentPartState.Open), Is.True);
                Assert.That(command.SetDevelopmentEnvironmentPartState(warehouse.partId, EnvironmentPartState.Closed), Is.True);
                Assert.That(panel.LoadSessionCheckpoint(), Is.True);
                Assert.That(clinic.PassageClosed, Is.True);
                Assert.That(warehouse.PassageClosed, Is.False);
                Assert.That(command.DevelopmentExplorationBlocked(outside, inside), Is.True);

                var legacy = command.CaptureDevelopmentCheckpoint();
                legacy.EnvironmentParts = legacy.EnvironmentParts.Where(row => row.kind != EnvironmentPartKind.PassageDoor).ToArray();
                Assert.That(command.CanResumeDevelopmentCheckpoint(legacy), Is.False, "A current checkpoint cannot omit either door.");
                legacy.IncludesPassageStates = false;
                Assert.That(command.RestoreDevelopmentCheckpoint(legacy), Is.Not.Null);
                Assert.That(doors.All(door => !door.PassageClosed), Is.True);
                Assert.That(command.DevelopmentExplorationBlocked(outside, inside), Is.False);
                yield return WaitFor(() => command.DevelopmentTrainingUnits[0].Navigation.TryPlan(inside, new NavMeshPath()));
            }
            finally
            {
                command.EndDevelopmentTraining();
                Object.Destroy(panel);
            }
        }

        [UnityTest]
        public IEnumerator TrainingPartControlsRestoreIndependentMapPassageAndLeaveTheSceneBaseline()
        {
            float timeScale = Time.timeScale;
            NavMeshData data = null;
            NavMeshDataInstance nav = default;
            EnvironmentPart wall = null, window = null;
            DevelopmentRosterPanel panel = null;
            try
            {
                yield return SceneManager.LoadSceneAsync("Map01");
                yield return null;
                wall = MakePart(WallId, EnvironmentPartKind.Wall, Origin);
                window = MakePart(WindowId, EnvironmentPartKind.Window, Origin + Vector3.forward * 6);
                var settings = NavMesh.GetSettingsByIndex(0);
                var floor = new NavMeshBuildSource
                {
                    shape = NavMeshBuildSourceShape.Box,
                    size = new Vector3(24, 1, 18),
                    transform = Matrix4x4.Translate(Origin - Vector3.up * .5f)
                };
                data = NavMeshBuilder.BuildNavMeshData(settings, new List<NavMeshBuildSource> { floor },
                    new Bounds(Origin, new Vector3(26, 8, 20)), Vector3.zero, Quaternion.identity);
                Assert.That(data, Is.Not.Null);
                nav = NavMesh.AddNavMeshData(data);

                var command = Object.FindFirstObjectByType<UnitCommand>();
                var normal = command.GetComponent<FormationPanel>();
                if (normal != null) Object.Destroy(normal);
                yield return null;
                Assert.That(command.SetDevelopmentEnvironmentPartState(WallId, EnvironmentPartState.Damaged), Is.False);
                panel = command.OpenDevelopmentRoster();
                Assert.That(panel.Roster.Add(DevelopmentRoleCatalog.LogisticsRoleId), Is.EqualTo(FormationIssue.None));
                Assert.That(panel.TryStartTraining(), Is.True);
                Assert.That(command.DevelopmentEnvironmentParts.Where(part => part.kind != EnvironmentPartKind.PassageDoor)
                    .Select(part => part.partId), Is.EqualTo(new[] { WallId, WindowId }));
                Assert.That(command.SetDevelopmentEnvironmentPartState(WallId, EnvironmentPartState.Closed), Is.False);

                Vector3 start = Origin + Vector3.left * 6;
                Vector3 end = Origin + Vector3.right * 6;
                var filter = new NavMeshQueryFilter { agentTypeID = settings.agentTypeID, areaMask = NavMesh.AllAreas };
                var sight = new SightOcclusion();
                yield return WaitFor(() => NavMesh.SamplePosition(start, out _, .3f, filter) &&
                    NavMesh.SamplePosition(end, out _, .3f, filter) && NavMesh.Raycast(start, end, out _, filter));
                Assert.That(sight.Blocks(start, end), Is.True);
                Assert.That(command.SetDevelopmentEnvironmentPartState(WallId, EnvironmentPartState.Damaged), Is.True);
                Assert.That(wall.Durability, Is.EqualTo(wall.damagedAt));
                Assert.That(wall.damaged.activeInHierarchy, Is.True);
                Assert.That(sight.Blocks(start, end), Is.False);
                Assert.That(sight.Blocks(start + Vector3.forward * 6, end + Vector3.forward * 6), Is.True);
                yield return WaitFor(() => !NavMesh.Raycast(start, end, out _, filter));
                Assert.That(panel.SaveSessionCheckpoint(), Is.True);

                Assert.That(command.SetDevelopmentEnvironmentPartState(WallId, EnvironmentPartState.Intact), Is.True);
                Assert.That(command.SetDevelopmentEnvironmentPartState(WindowId, EnvironmentPartState.Removed), Is.True);
                var invalid = command.CaptureDevelopmentCheckpoint();
                invalid.EnvironmentParts[1].id = WallId;
                Assert.That(command.RestoreDevelopmentCheckpoint(invalid), Is.Null);
                Assert.That(wall.State, Is.EqualTo(EnvironmentPartState.Intact));
                Assert.That(window.State, Is.EqualTo(EnvironmentPartState.Removed));

                command.SetDevelopmentTrainingPaused(true);
                Assert.That(command.SetDevelopmentEnvironmentPartState(WallId, EnvironmentPartState.Removed), Is.False);
                Assert.That(panel.LoadSessionCheckpoint(), Is.True);
                Assert.That(wall.State, Is.EqualTo(EnvironmentPartState.Damaged));
                Assert.That(window.State, Is.EqualTo(EnvironmentPartState.Intact));
                Assert.That(sight.Blocks(start, end), Is.False);
                yield return WaitFor(() => !NavMesh.Raycast(start, end, out _, filter));
                Assert.That(command.ActiveEncounter, Is.Null);

                command.EndDevelopmentTraining();
                Assert.That(wall.State, Is.EqualTo(EnvironmentPartState.Intact));
                Assert.That(window.State, Is.EqualTo(EnvironmentPartState.Intact));
                Assert.That(sight.Blocks(start, end), Is.True);
                yield return WaitFor(() => NavMesh.Raycast(start, end, out _, filter));

                Assert.That(panel.LoadSessionCheckpoint(), Is.True);
                Assert.That(wall.State, Is.EqualTo(EnvironmentPartState.Damaged));
                Assert.That(window.State, Is.EqualTo(EnvironmentPartState.Intact));
            }
            finally
            {
                if (panel != null) Object.DestroyImmediate(panel);
                if (nav.valid) nav.Remove();
                if (data != null) Object.DestroyImmediate(data);
                if (wall != null) Object.DestroyImmediate(wall.gameObject);
                if (window != null) Object.DestroyImmediate(window.gameObject);
                Time.timeScale = timeScale;
            }
        }

        private static EnvironmentPart MakePart(string id, EnvironmentPartKind kind, Vector3 point)
        {
            var root = new GameObject(kind + " training fixture");
            root.SetActive(false);
            root.transform.position = point;
            var part = root.AddComponent<EnvironmentPart>();
            part.partId = id;
            part.kind = kind;
            part.maximumDurability = 5;
            part.damagedAt = 2;
            part.intact = GameObject.CreatePrimitive(PrimitiveType.Cube);
            part.intact.layer = LayerMask.NameToLayer("Obstacle");
            part.intact.transform.SetParent(root.transform, false);
            part.intact.transform.localPosition = Vector3.up;
            part.intact.transform.localScale = Vector3.one * 2;
            part.intact.AddComponent<SightOccluder>();
            var obstacle = part.intact.AddComponent<NavMeshObstacle>();
            obstacle.shape = NavMeshObstacleShape.Box;
            obstacle.size = Vector3.one;
            obstacle.carving = true;
            obstacle.carveOnlyStationary = false;
            part.damaged = new GameObject("Damaged fixture");
            part.damaged.transform.SetParent(root.transform, false);
            root.SetActive(true);
            return part;
        }

        private static IEnumerator WaitFor(Func<bool> ready)
        {
            double deadline = Time.realtimeSinceStartupAsDouble + 3;
            while (!ready() && Time.realtimeSinceStartupAsDouble < deadline) yield return null;
            Assert.That(ready(), Is.True, "Expected the fixture navigation state to settle.");
        }
    }
}
