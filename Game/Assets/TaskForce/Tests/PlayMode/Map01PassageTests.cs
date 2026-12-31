using System.Collections;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UI;

namespace TaskForce.Rts.Tests
{
    public sealed class Map01PassageTests
    {
        [UnityTest]
        public IEnumerator ClinicDoorUpdatesSharedShadeWithoutWaitingForTheSamplingInterval()
        {
            const string clinicId = "363eb983e1874f45b892318b49dd057a";
            yield return SceneManager.LoadSceneAsync("Map01");
            yield return null;
            var command = Object.FindFirstObjectByType<UnitCommand>();
            Assert.That(Map01Probe.DeployRosterForProbe(command, new TraitProfile(), 1), Is.True);
            yield return null;
            var encounter = command.ActiveEncounter;
            var door = Object.FindObjectsByType<EnvironmentPart>(FindObjectsSortMode.None)
                .Single(part => part.partId == clinicId);
            var unit = command.SquadMembers.Single();
            command.GetComponent<UnitSelection>().SelectSingle(unit, false);

            var bounds = encounter.ExplorationShadeBounds;
            var texture = encounter.ReadExplorationShade();
            int size = texture.width;
            Vector3 threshold = door.transform.position;
            var interior = MapRoute.Flat(threshold + Vector3.forward * 32);
            var sample = (interior - bounds.min) / bounds.size * size;
            int x = Mathf.FloorToInt(sample.x);
            int y = Mathf.FloorToInt(sample.y);
            var target = Encounter.GroundExplorationSamplePoint(bounds, size, x, y);
            Vector3 approach = threshold - (target - threshold).normalized * 4;
            Assert.That(MapRoute.TryGround(MapRoute.Flat(approach), out approach), Is.True);
            Assert.That(unit.Navigation.Agent.Warp(approach), Is.True);

            yield return new WaitForSecondsRealtime(Mathf.Max(.2f, command.MinimapLayout.explorationShadeRefreshSeconds) + .1f);
            Assert.That(encounter.CanExploreMapPoint(target), Is.True);
            Assert.That(encounter.ReadExplorationShade().GetPixel(x, y).a, Is.Zero);
            Assert.That(GameObject.Find("Minimap exploration shade").GetComponent<RawImage>().texture, Is.SameAs(texture));
            var camera = command.GetComponent<RtsInputController>().CameraController.ViewCamera;
            Assert.That(camera.GetComponent<Map01ExplorationCamera>().Encounter, Is.SameAs(encounter));

            Assert.That(command.TogglePassageDoor(door), Is.EqualTo("PassageClosed"));
            Assert.That(encounter.CanExploreMapPoint(target), Is.False);
            Assert.That(encounter.ReadExplorationShade().GetPixel(x, y).a, Is.GreaterThan(0));
            var closed = encounter.CaptureEnvironmentParts();

            Assert.That(command.TogglePassageDoor(door), Is.EqualTo("PassageOpened"));
            Assert.That(encounter.ReadExplorationShade().GetPixel(x, y).a, Is.Zero);
            encounter.ApplyEnvironmentParts(closed);
            Assert.That(encounter.ReadExplorationShade().GetPixel(x, y).a, Is.GreaterThan(0));
        }

        [UnityTest]
        public IEnumerator ShiftClickAtAnnexPassageEdgeKeepsFourReachableDistinctDestinations()
        {
            yield return SceneManager.LoadSceneAsync("Map01Floors");
            yield return null;
            GameObject.Find("Use default squad").GetComponent<Button>().onClick.Invoke();
            yield return null;
            var command = Object.FindFirstObjectByType<UnitCommand>();
            var selection = command.GetComponent<UnitSelection>();
            var units = command.SquadMembers.ToArray();
            Assert.That(units.Length, Is.EqualTo(4));
            selection.Clear();
            foreach (var unit in units) selection.SelectSingle(unit, true);
            command.FloorRules.CycleFloor();
            command.FloorRules.CycleFloor();
            Assert.That(command.FloorRules.DisplayedFloor, Is.EqualTo(2));
            Vector3 edge = new(-1067.8f, 5, -1197);
            var camera = Camera.main;
            camera.transform.SetPositionAndRotation(edge + Vector3.up * 120, Quaternion.Euler(90, 0, 0));
            Vector2 pointer = camera.WorldToScreenPoint(edge);

            var background = InputSystem.settings.backgroundBehavior;
            var editor = InputSystem.settings.editorInputBehaviorInPlayMode;
            InputSystem.settings.backgroundBehavior = InputSettings.BackgroundBehavior.IgnoreFocus;
            InputSystem.settings.editorInputBehaviorInPlayMode = InputSettings.EditorInputBehaviorInPlayMode.AllDeviceInputAlwaysGoesToGameView;
            var mouse = InputSystem.AddDevice<Mouse>();
            var key = InputSystem.AddDevice<Keyboard>();
            try
            {
                InputSystem.QueueStateEvent(mouse, new MouseState { position = pointer });
                InputSystem.QueueStateEvent(key, new KeyboardState(Key.LeftShift));
                yield return null;
                InputSystem.QueueStateEvent(mouse, new MouseState { position = pointer }.WithButton(MouseButton.Right));
                yield return null;
                InputSystem.QueueStateEvent(mouse, new MouseState { position = pointer });
                InputSystem.QueueStateEvent(key, new KeyboardState());
                yield return null;
                var moving = units.Where(unit => unit.Navigation.HasDestination).ToArray();
                Assert.That(moving.Length, Is.EqualTo(4), string.Join(", ", units.Select(
                    unit => unit.SkillOrders.Result + "/" + unit.SkillOrders.LastFailure)));
                var destinations = moving.Select(unit => unit.Navigation.Destination).ToArray();
                var pending = units.Select(unit => unit.SkillOrders.Pending).ToArray();
                command.QueueSelectedMove(new Vector3(1512, 0, 0));
                Assert.That(command.LastResult.Status, Is.EqualTo(MoveCommandStatus.InvalidDestination));
                Assert.That(units.Select(unit => unit.SkillOrders.Pending), Is.EqualTo(pending));
                Assert.That(destinations.All(point => command.FloorRules.FloorAt(point) == 2), Is.True);
                for (int i = 0; i < units.Length; i++)
                    Assert.That(FormationLayout.IsSeparated(destinations[i], destinations.Take(i).ToArray(), 1.35f), Is.True);

                double deadline = Time.timeAsDouble + 16;
                while (units.Any(unit => Vector3.Distance(unit.transform.position, unit.Navigation.Destination) > .65f &&
                           unit.Navigation.HasDestination) && Time.timeAsDouble < deadline)
                    yield return null;
                for (int i = 0; i < units.Length; i++)
                    Assert.That(Vector3.Distance(units[i].transform.position, destinations[i]), Is.LessThanOrEqualTo(.65f),
                        "Unit " + i + " must walk both the ramp and the passage.");
                Assert.That(units.All(unit => command.FloorRules.FloorAt(unit.transform.position) == 2), Is.True);
            }
            finally
            {
                InputSystem.RemoveDevice(mouse);
                InputSystem.RemoveDevice(key);
                InputSystem.settings.backgroundBehavior = background;
                InputSystem.settings.editorInputBehaviorInPlayMode = editor;
            }
        }
    }
}
