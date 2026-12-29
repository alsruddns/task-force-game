using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UI;
using Object = UnityEngine.Object;

namespace TaskForce.Rts.Tests
{
    public sealed class Map01EnvironmentPartTests
    {
        private const string WallId = "e2b63151ed96408a879329e777b307f5";
        private const string DoorId = "daee74a28a76419ab34e61ec2ac8a0a4";
        private static readonly Vector3 Origin = new(-1050, 36, -1200);

        [UnityTest]
        public IEnumerator StateSwapRemovesOnlyThatPartsNavigationAndSightBlockers()
        {
            yield return SceneManager.LoadSceneAsync("Map01");
            yield return null;
            var wall = MakePart(WallId, EnvironmentPartKind.Wall, Origin);
            var door = MakePart(DoorId, EnvironmentPartKind.Door, Origin + Vector3.forward * 6);
            var sight = new SightOcclusion();
            var settings = NavMesh.GetSettingsByIndex(0);
            var source = new NavMeshBuildSource
            {
                shape = NavMeshBuildSourceShape.Box,
                size = new Vector3(24, 1, 18),
                transform = Matrix4x4.Translate(Origin - Vector3.up * .5f)
            };
            var data = NavMeshBuilder.BuildNavMeshData(settings, new List<NavMeshBuildSource> { source },
                new Bounds(Origin, new Vector3(26, 8, 20)), Vector3.zero, Quaternion.identity);
            Assert.That(data, Is.Not.Null);
            var nav = NavMesh.AddNavMeshData(data);
            try
            {
                Vector3 start = Origin + Vector3.left * 6, end = Origin + Vector3.right * 6;
                var filter = new NavMeshQueryFilter { agentTypeID = settings.agentTypeID, areaMask = NavMesh.AllAreas };
                Physics.SyncTransforms();
                Assert.That(sight.Blocks(start, end), Is.True);
                yield return WaitFor(() => NavMesh.Raycast(start, end, out _, filter), "authored obstacle carves the route");
                Assert.That(wall.State, Is.EqualTo(EnvironmentPartState.Intact));
                Assert.That(wall.TrySetDurability(-1), Is.False);
                var intact = wall.intact;
                var damaged = wall.damaged;
                int changes = 0;
                wall.StateChanged += _ => changes++;
                Assert.That(wall.TrySetDurability(2), Is.True);
                Assert.That(wall.TrySetDurability(2), Is.False);
                Assert.That(wall.State, Is.EqualTo(EnvironmentPartState.Damaged));
                Assert.That(intact.activeSelf, Is.False);
                Assert.That(damaged.activeSelf, Is.True);
                Physics.SyncTransforms();
                Assert.That(sight.Blocks(start, end), Is.False);
                Assert.That(sight.Blocks(start + Vector3.forward * 6, end + Vector3.forward * 6), Is.True);
                yield return WaitFor(() => !NavMesh.Raycast(start, end, out _, filter), "disabled obstacle opens the route");
                Assert.That(door.Durability, Is.EqualTo(5));
                Assert.That(wall.TrySetDurability(0), Is.True);
                Assert.That(wall.State, Is.EqualTo(EnvironmentPartState.Removed));
                Assert.That(damaged.activeSelf, Is.False);
                Assert.That(changes, Is.EqualTo(2));
            }
            finally
            {
                nav.Remove();
                Object.DestroyImmediate(data);
                Object.DestroyImmediate(wall.gameObject);
                Object.DestroyImmediate(door.gameObject);
            }
        }

        [UnityTest]
        public IEnumerator PlayerSaveContinueRestoresIndependentPartsAndRejectsUnknownIds()
        {
            float beforeScale = Time.timeScale;
            string folder = Path.Combine(Path.GetTempPath(), "TaskForce-EnvironmentParts-" + Guid.NewGuid().ToString("N"));
            try
            {
                yield return SceneManager.LoadSceneAsync("Map01");
                yield return null;
                var wall = MakePart(WallId, EnvironmentPartKind.Wall, Origin);
                var door = MakePart(DoorId, EnvironmentPartKind.Door, Origin + Vector3.forward * 6);
                var command = Object.FindFirstObjectByType<UnitCommand>();
                command.UseIsolatedSaves(folder);
                var profile = new TraitProfile();
                Assert.That(Map01Probe.DeployRosterForProbe(command, profile, 1), Is.True);
                var encounter = command.ActiveEncounter;
                var roaming = encounter.Roaming;
                for (int batch = 0; batch < 300 && roaming.Skipped < roaming.Planned; batch++)
                    roaming.Advance(.00001, _ => RoamingBlock.Terrain);
                Assert.That(roaming.Created, Is.Zero);
                yield return null;

                Assert.That(wall.TrySetDurability(2), Is.True);
                Assert.That(door.TrySetDurability(0), Is.True);
                Assert.That(encounter.CaptureCheckpoint(out var sample), Is.EqualTo(CheckpointStatus.Ok));
                var rows = sample.entities.environmentParts;
                Assert.That(rows.Where(row => row.id == WallId || row.id == DoorId).Select(row => row.durability), Is.EquivalentTo(new[] { 2, 0 }));
                sample.entities.environmentParts = null;
                Assert.That(encounter.PreviewCheckpoint(sample, out _), Is.EqualTo(CheckpointStatus.Ok), "pre-part save");
                sample.entities.environmentParts = rows;
                string previous = rows[0].id;
                rows[0].id = rows[1].id;
                Assert.That(sample.Validate(), Is.EqualTo(CheckpointStatus.Corrupt));
                rows[0].id = "e2b63151ed96408a879329e777b307f6";
                Assert.That(encounter.PreviewCheckpoint(sample, out _), Is.EqualTo(CheckpointStatus.Corrupt));
                Assert.That(wall.State, Is.EqualTo(EnvironmentPartState.Damaged));
                Assert.That(door.State, Is.EqualTo(EnvironmentPartState.Removed));
                rows[0].id = previous;

                string run = encounter.RunId;
                Click("Pause Match");
                Click("Save and End Match Session");
                GameObject.Find("Match Slot Name").GetComponent<InputField>().text = "Environment state";
                Click("Confirm Match Save");
                yield return null;
                yield return null;

                wall = MakePart(WallId, EnvironmentPartKind.Wall, Origin);
                door = MakePart(DoorId, EnvironmentPartKind.Door, Origin + Vector3.forward * 6);
                command = Object.FindFirstObjectByType<UnitCommand>();
                command.UseIsolatedSaves(folder);
                command.GetComponent<FormationPanel>().UseTraitProfile(profile);
                Assert.That(wall.State, Is.EqualTo(EnvironmentPartState.Intact));
                Assert.That(door.State, Is.EqualTo(EnvironmentPartState.Intact));
                int changes = 0;
                wall.StateChanged += _ => changes++;
                door.StateChanged += _ => changes++;
                yield return null;
                Click("Match Save Browser");
                Click("Continue Slot 0");
                yield return null;
                Assert.That(command.ActiveEncounter.RunId, Is.EqualTo(run));
                Assert.That(wall.State, Is.EqualTo(EnvironmentPartState.Damaged));
                Assert.That(wall.damaged.activeSelf, Is.True);
                Assert.That(door.State, Is.EqualTo(EnvironmentPartState.Removed));
                Assert.That(door.intact.activeSelf || door.damaged.activeSelf, Is.False);
                Assert.That(changes, Is.Zero);
            }
            finally
            {
                Time.timeScale = beforeScale;
                if (Directory.Exists(folder))
                {
                    foreach (var directory in Directory.GetDirectories(folder))
                    {
                        foreach (var file in Directory.GetFiles(directory)) File.Delete(file);
                        Directory.Delete(directory);
                    }
                    Directory.Delete(folder);
                }
            }
        }

        [UnityTest]
        public IEnumerator PassageDoorClosesSafelyAndContinuesThroughPlayerMenu()
        {
            const string passageId = "d80f9d7f5a424996a395d6432f9ccfb7";
            var start = Origin + Vector3.left * 6;
            var end = Origin + Vector3.right * 6;
            var profile = new TraitProfile();
            float beforeScale = Time.timeScale;
            string folder = Path.Combine(Path.GetTempPath(), "TaskForce-Passage-" + Guid.NewGuid().ToString("N"));
            NavMeshData data = null;
            NavMeshDataInstance nav = default;
            GameObject occupant = null;
            try
            {
                yield return SceneManager.LoadSceneAsync("Map01");
                yield return null;
                var command = Object.FindFirstObjectByType<UnitCommand>();
                command.UseIsolatedSaves(folder);
                var authored = Object.FindObjectsByType<EnvironmentPart>(FindObjectsInactive.Include, FindObjectsSortMode.None);
                Assert.That(authored, Has.Length.EqualTo(2));
                var required = authored.Single(part => !part.CanDefaultFromLegacy);
                var door = MakePart(passageId, EnvironmentPartKind.PassageDoor, Origin);
                var settings = NavMesh.GetSettingsByIndex(0);
                var filter = new NavMeshQueryFilter { agentTypeID = settings.agentTypeID, areaMask = NavMesh.AllAreas };
                data = NavMeshBuilder.BuildNavMeshData(settings, new List<NavMeshBuildSource>
                {
                    new()
                    {
                        shape = NavMeshBuildSourceShape.Box, size = new Vector3(24, 1, 3),
                        transform = Matrix4x4.Translate(Origin - Vector3.up * .5f)
                    }
                }, new Bounds(Origin, new Vector3(26, 8, 6)), Vector3.zero, Quaternion.identity);
                Assert.That(data, Is.Not.Null);
                nav = NavMesh.AddNavMeshData(data);
                Assert.That(Map01Probe.DeployRosterForProbe(command, profile, 1), Is.True);
                var encounter = command.ActiveEncounter;
                var roaming = encounter.Roaming;
                for (int batch = 0; batch < 300 && roaming.Skipped < roaming.Planned; batch++)
                    roaming.Advance(.00001, _ => RoamingBlock.Terrain);
                yield return null;

                Assert.That(door.State, Is.EqualTo(EnvironmentPartState.Open));
                Assert.That(door.damaged.activeInHierarchy && !door.intact.activeInHierarchy, Is.True);
                Assert.That(NavMesh.SamplePosition(start, out _, .3f, filter), Is.True);
                Assert.That(NavMesh.SamplePosition(end, out _, .3f, filter), Is.True);
                yield return WaitFor(() => !NavMesh.Raycast(start, end, out _, filter), "passage starts open");

                occupant = new GameObject("Passage occupancy fixture");
                occupant.transform.position = Origin;
                occupant.AddComponent<CapsuleCollider>().center = Vector3.up;
                occupant.AddComponent<NavMeshAgent>();
                Assert.That(door.TrySetPassageClosed(true), Is.False);
                Object.DestroyImmediate(occupant);
                occupant = null;

                Assert.That(door.TrySetPassageClosed(true), Is.True);
                Assert.That(door.TrySetPassageClosed(true), Is.False);
                Assert.That(door.State, Is.EqualTo(EnvironmentPartState.Closed));
                Assert.That(door.intact.activeInHierarchy && !door.damaged.activeInHierarchy, Is.True);
                yield return WaitFor(() => NavMesh.Raycast(start, end, out _, filter), "closed door blocks direct passage");
                var path = new NavMeshPath();
                NavMesh.CalculatePath(start, end, filter, path);
                Assert.That(path.status, Is.Not.EqualTo(NavMeshPathStatus.PathComplete));

                Assert.That(encounter.CaptureCheckpoint(out var sample), Is.EqualTo(CheckpointStatus.Ok));
                var savedParts = sample.entities.environmentParts;
                var fixtureState = savedParts.Single(row => row.id == passageId);
                Assert.That(fixtureState.passageClosed, Is.True);
                sample.entities.environmentParts = new[] { fixtureState, fixtureState };
                Assert.That(sample.Validate(), Is.EqualTo(CheckpointStatus.Corrupt));
                sample.entities.environmentParts = savedParts.Where(row => row.id != required.partId).ToArray();
                Assert.That(encounter.PreviewCheckpoint(sample, out _), Is.EqualTo(CheckpointStatus.Corrupt));
                sample.entities.environmentParts = null;
                Assert.That(encounter.PreviewCheckpoint(sample, out _), Is.EqualTo(CheckpointStatus.Ok));

                string run = encounter.RunId;
                Click("Pause Match");
                Click("Save and End Match Session");
                GameObject.Find("Match Slot Name").GetComponent<InputField>().text = "Decorative passage";
                Click("Confirm Match Save");
                yield return null;
                yield return null;

                door = MakePart(passageId, EnvironmentPartKind.PassageDoor, Origin);
                Assert.That(door.PassageClosed, Is.False);
                command = Object.FindFirstObjectByType<UnitCommand>();
                command.UseIsolatedSaves(folder);
                command.GetComponent<FormationPanel>().UseTraitProfile(profile);
                yield return null;
                Click("Match Save Browser");
                Click("Continue Slot 0");
                Assert.That(command.ActiveEncounter.RunId, Is.EqualTo(run));
                Assert.That(door.PassageClosed && door.intact.activeInHierarchy, Is.True);
                Assert.That(command.ActiveEncounter.CaptureCheckpoint(out var resumed), Is.EqualTo(CheckpointStatus.Ok));
                Assert.That(resumed.entities.environmentParts.Any(row => row.id == passageId && row.passageClosed), Is.True);
                yield return WaitFor(() => NavMesh.Raycast(start, end, out _, filter), "restored closed door blocks passage");
                Assert.That(door.TrySetPassageClosed(false), Is.True);
                yield return WaitFor(() => !NavMesh.Raycast(start, end, out _, filter), "reopened door clears passage");
                Assert.That(NavMesh.CalculatePath(start, end, filter, path), Is.True);
                Assert.That(path.status, Is.EqualTo(NavMeshPathStatus.PathComplete));
            }
            finally
            {
                Time.timeScale = beforeScale;
                if (occupant != null) Object.DestroyImmediate(occupant);
                if (nav.valid) nav.Remove();
                if (data != null) Object.DestroyImmediate(data);
                if (Directory.Exists(folder))
                {
                    foreach (string directory in Directory.GetDirectories(folder))
                    {
                        foreach (string file in Directory.GetFiles(directory)) File.Delete(file);
                        Directory.Delete(directory);
                    }
                    Directory.Delete(folder);
                }
            }
        }

        [UnityTest]
        public IEnumerator PassagePointerMoveReachesDestinationAfterContinue()
        {
            const string passageId = "d80f9d7f5a424996a395d6432f9ccfb7";
            Vector3 start = Origin + Vector3.left * 18, end = Origin + Vector3.right * 18;
            Vector3 floorSize = new(48, 1, 3);
            Vector3 floorCenter = Origin - Vector3.up * .5f;
            string folder = Path.Combine(Path.GetTempPath(), "TaskForce-PassageMove-" + Guid.NewGuid().ToString("N"));
            var profile = new TraitProfile();
            float previousDelta = Time.captureDeltaTime, previousScale = Time.timeScale;
            NavMeshData data = null;
            NavMeshDataInstance nav = default;
            try
            {
                yield return SceneManager.LoadSceneAsync("Map01");
                yield return null;
                Time.captureDeltaTime = 1f / 120;

                var command = Object.FindFirstObjectByType<UnitCommand>();
                command.UseIsolatedSaves(folder);
                var door = MakePart(passageId, EnvironmentPartKind.PassageDoor, Origin);
                CreateFloor();
                var settings = NavMesh.GetSettingsByIndex(0);
                var filter = new NavMeshQueryFilter { agentTypeID = settings.agentTypeID, areaMask = NavMesh.AllAreas };
                var source = new NavMeshBuildSource
                {
                    shape = NavMeshBuildSourceShape.Box, size = floorSize, transform = Matrix4x4.Translate(floorCenter)
                };
                data = NavMeshBuilder.BuildNavMeshData(settings, new List<NavMeshBuildSource> { source },
                    new Bounds(Origin, new Vector3(50, 8, 6)), Vector3.zero, Quaternion.identity);
                Assert.That(data, Is.Not.Null);
                nav = NavMesh.AddNavMeshData(data);

                Assert.That(Map01Probe.DeployRosterForProbe(command, profile, 1), Is.True);
                var encounter = command.ActiveEncounter;
                // Keep unrelated projected supply markers out of the temporary pointer fixture.
                ((List<SupplyCrate>)encounter.SupplyCrates).Clear();
                var roaming = encounter.Roaming;
                for (int batch = 0; batch < 300 && roaming.Skipped < roaming.Planned; batch++)
                    roaming.Advance(.00001, _ => RoamingBlock.Terrain);
                var selection = Object.FindFirstObjectByType<UnitSelection>();
                var unit = selection.Units.Single();
                yield return WaitFor(() => NavMesh.SamplePosition(start, out _, .3f, filter) &&
                    NavMesh.SamplePosition(end, out _, .3f, filter) && !NavMesh.Raycast(start, end, out _, filter),
                    "both endpoints and the open corridor are ready");
                Assert.That(unit.Navigation.Agent.Warp(start), Is.True);
                selection.SelectSingle(unit, false);
                string unitId = unit.UnitId;

                Assert.That(door.TrySetPassageClosed(true), Is.True);
                var closedPath = new NavMeshPath();
                yield return WaitFor(() => NavMesh.Raycast(start, end, out _, filter) &&
                    !unit.Navigation.TryPlan(end, closedPath), "closed carving also blocks a complete agent route");
                IssuePointerMove(command);
                Assert.That(command.LastResult.Status, Is.EqualTo(MoveCommandStatus.NoCompletePath));
                Assert.That(unit.Navigation.HasDestination, Is.False);
                Assert.That(Vector3.Distance(unit.transform.position, start), Is.LessThan(.5f));

                Assert.That(command.MoveSelected(start + Vector3.right * 6).Status, Is.EqualTo(MoveCommandStatus.Success));
                var priorDestination = unit.Navigation.Destination;
                command.QueueSelectedMove(start + Vector3.right * 10);
                Assert.That(unit.SkillOrders.Pending, Is.EqualTo(1));
                IssuePointerMove(command);
                Assert.That(command.LastResult.Status, Is.EqualTo(MoveCommandStatus.NoCompletePath));
                Assert.That(GameObject.Find("Status").GetComponent<Text>().text, Is.EqualTo(UiText.Get("NoRoute")));
                Assert.That(unit.Navigation.HasDestination, Is.True);
                Assert.That(unit.Navigation.Destination, Is.EqualTo(priorDestination));
                Assert.That(unit.SkillOrders.Pending, Is.EqualTo(1));
                Assert.That(command.CancelSelectedQueuedMoves(), Is.True);
                Assert.That(unit.Navigation.HasDestination, Is.False);

                Assert.That(door.TrySetPassageClosed(false), Is.True);
                yield return WaitFor(() => !NavMesh.Raycast(start, end, out _, filter), "open carving is ready");
                IssuePointerMove(command);
                Assert.That(command.LastResult.Status, Is.EqualTo(MoveCommandStatus.Success));
                Assert.That(unit.Navigation.HasDestination, Is.True);
                var orderedDestination = unit.Navigation.Destination;
                Assert.That(Vector3.Distance(orderedDestination, end), Is.LessThan(.5f));
                yield return WaitFor(() => unit.transform.position.x > start.x + .5f, "starts moving after the pointer command");
                Assert.That(unit.transform.position.x, Is.LessThan(Origin.x - 1));
                Assert.That(encounter.CaptureCheckpoint(out var moving), Is.EqualTo(CheckpointStatus.Ok));
                Assert.That(moving.squad.members.Single().hasDestination, Is.True);

                string runId = encounter.RunId;
                Click("Pause Match");
                Click("Save and End Match Session");
                GameObject.Find("Match Slot Name").GetComponent<InputField>().text = "Moving through passage";
                Click("Confirm Match Save");
                yield return null;
                yield return null;

                door = MakePart(passageId, EnvironmentPartKind.PassageDoor, Origin);
                CreateFloor();
                command = Object.FindFirstObjectByType<UnitCommand>();
                command.UseIsolatedSaves(folder);
                command.GetComponent<FormationPanel>().UseTraitProfile(profile);
                yield return null;
                yield return WaitFor(() => !NavMesh.Raycast(start, end, out _, filter), "reloaded corridor is ready");
                Click("Match Save Browser");
                Click("Continue Slot 0");
                Assert.That(command.ActiveEncounter, Is.Not.Null);
                Assert.That(command.ActiveEncounter.RunId, Is.EqualTo(runId));
                Assert.That(door.PassageClosed, Is.False);
                var restored = Object.FindFirstObjectByType<UnitSelection>().Units.Single();
                Assert.That(restored.UnitId, Is.EqualTo(unitId));
                Assert.That(restored.transform.position.x, Is.LessThan(Origin.x - 1));
                Assert.That(restored.Navigation.HasDestination, Is.True);
                Assert.That(restored.Navigation.Destination, Is.EqualTo(orderedDestination));
                Assert.That(command.SkippedCheckpointOrders, Is.Empty);
                yield return WaitFor(() => Vector3.Distance(restored.transform.position, orderedDestination) <=
                    restored.Navigation.Agent.stoppingDistance + .25f, "arrives after Continue with no additional move");
                Assert.That(restored.transform.position.x, Is.GreaterThan(Origin.x + 1));
            }
            finally
            {
                Time.captureDeltaTime = previousDelta;
                Time.timeScale = previousScale;
                if (nav.valid) nav.Remove();
                if (data != null) Object.DestroyImmediate(data);
                if (Directory.Exists(folder))
                {
                    foreach (string directory in Directory.GetDirectories(folder))
                    {
                        foreach (string file in Directory.GetFiles(directory)) File.Delete(file);
                        Directory.Delete(directory);
                    }
                    Directory.Delete(folder);
                }
            }

            void CreateFloor()
            {
                var floor = GameObject.CreatePrimitive(PrimitiveType.Cube);
                floor.name = "Passage move test floor";
                floor.layer = LayerMask.NameToLayer("Ground");
                floor.transform.position = floorCenter;
                floor.transform.localScale = floorSize;
                Physics.SyncTransforms();
            }

            void IssuePointerMove(UnitCommand command)
            {
                var camera = Camera.main;
                camera.transform.SetPositionAndRotation(end + Vector3.up * 120, Quaternion.Euler(90, 0, 0));
                Vector2 pointer = camera.WorldToScreenPoint(end);
                Canvas.ForceUpdateCanvases();
                command.GetComponent<RtsInputController>().IssueWorldMove(pointer);
            }
        }

        private static EnvironmentPart MakePart(string id, EnvironmentPartKind kind, Vector3 position)
        {
            var root = new GameObject(kind + " fixture");
            root.SetActive(false);
            root.transform.position = position;
            var part = root.AddComponent<EnvironmentPart>();
            part.partId = id;
            part.kind = kind;
            part.maximumDurability = kind == EnvironmentPartKind.PassageDoor ? 0 : 5;
            part.damagedAt = kind == EnvironmentPartKind.PassageDoor ? 0 : 2;
            part.intact = GameObject.CreatePrimitive(PrimitiveType.Cube);
            part.intact.name = "Intact";
            part.intact.layer = LayerMask.NameToLayer("Obstacle");
            part.intact.transform.SetParent(root.transform, false);
            part.intact.transform.localPosition = Vector3.up;
            part.intact.transform.localScale = new Vector3(2, 2, 2);
            part.intact.AddComponent<SightOccluder>();
            var obstacle = part.intact.AddComponent<NavMeshObstacle>();
            obstacle.shape = NavMeshObstacleShape.Box;
            obstacle.size = Vector3.one;
            obstacle.carving = true;
            obstacle.carveOnlyStationary = false;
            if (kind == EnvironmentPartKind.PassageDoor)
            {
                part.intact.name = "Closed panel";
                part.intact.transform.localScale = new Vector3(.6f, 2, 4);
                part.passageBlocker = part.intact.GetComponent<BoxCollider>();
            }
            part.damaged = GameObject.CreatePrimitive(PrimitiveType.Cube);
            part.damaged.name = kind == EnvironmentPartKind.PassageDoor ? "Parked open panel" : "Damaged visual";
            part.damaged.transform.SetParent(root.transform, false);
            part.damaged.transform.localScale = new Vector3(2, .3f, 2);
            Object.DestroyImmediate(part.damaged.GetComponent<Collider>());
            if (kind == EnvironmentPartKind.PassageDoor)
                part.damaged.transform.localPosition = new Vector3(0, 1, 2.8f);
            root.SetActive(true);
            Assert.That(part.ValidDefinition, Is.True);
            return part;
        }

        private static IEnumerator WaitFor(Func<bool> condition, string message)
        {
            double deadline = Time.realtimeSinceStartupAsDouble + 2;
            while (!condition() && Time.realtimeSinceStartupAsDouble < deadline) yield return null;
            Assert.That(condition(), Is.True, message);
        }

        private static void Click(string name)
        {
            var button = GameObject.Find(name)?.GetComponent<Button>();
            Assert.That(button != null && button.interactable, Is.True, name);
            button.onClick.Invoke();
        }
    }
}