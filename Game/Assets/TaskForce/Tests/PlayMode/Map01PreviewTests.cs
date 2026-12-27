using System;
using System.Collections;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UI;
using Object = UnityEngine.Object;

namespace TaskForce.Rts.Tests
{
    public sealed class Map01PreviewTests
    {
        [UnityTest]
        public IEnumerator MapDataAndNavMeshSupportPickingAndMovingThroughTheGate()
        {
            var oldBackground = InputSystem.settings.backgroundBehavior;
            var oldEditor = InputSystem.settings.editorInputBehaviorInPlayMode;
            InputSystem.settings.backgroundBehavior = InputSettings.BackgroundBehavior.IgnoreFocus;
            InputSystem.settings.editorInputBehaviorInPlayMode =
                InputSettings.EditorInputBehaviorInPlayMode.AllDeviceInputAlwaysGoesToGameView;
            Mouse mouse = InputSystem.AddDevice<Mouse>();
            try
            {
                yield return SceneManager.LoadSceneAsync("Map01");
                yield return null;
                var layout = Resources.FindObjectsOfTypeAll<Map01Layout>().Single();
                Assert.That(Map01Layout.Width, Is.EqualTo(3000));
                Assert.That(layout.Sector(5, 5).max, Is.EqualTo(new Vector2(1500, 1500)));
                Assert.That(layout.Sector(0, 0).min, Is.EqualTo(new Vector2(-1500, -1500)));
                Assert.That(layout.regions.Select(r => r.id).Distinct().Count(), Is.EqualTo(7));
                Assert.That(layout.regions[0].floors, Is.EqualTo(3));
                Assert.That(layout.internalBridges, Has.Length.EqualTo(3));
                Assert.That(layout.outerBridges, Has.Length.EqualTo(2));
                Assert.That(layout.wavePoints.Distinct().Count(), Is.EqualTo(20));
                Assert.That(layout.rescueCandidates.Distinct().Count(), Is.EqualTo(5));
                Assert.That(layout.rescueCandidates.Intersect(layout.wavePoints), Is.Empty);

                GameObject.Find("Use default squad").GetComponent<Button>().onClick.Invoke();
                yield return null;
                var selection = Object.FindFirstObjectByType<UnitSelection>();
                var command = Object.FindFirstObjectByType<UnitCommand>();
                var camera = Object.FindFirstObjectByType<RtsCameraController>();
                var unit = selection.Units[0];
                Assert.That(selection.Units.All(ally => ally.Navigation.IsReady), Is.True);
                Assert.That(command.ActiveEncounter.Actors.Any(actor => actor.Enemy), Is.False);
                Assert.That(command.StartWaveDemo(), Is.False);
                Assert.That(unit.Navigation.Agent.speed, Is.EqualTo(30));
                Assert.That(camera.ZoomSize, Is.GreaterThan(100));
                Assert.That(camera.Pitch, Is.EqualTo(60));

                var path = new NavMeshPath();
                Assert.That(NavMesh.CalculatePath(layout.timingStart, layout.timingEnd, NavMesh.AllAreas, path), Is.True);
                Assert.That(path.status, Is.EqualTo(NavMeshPathStatus.PathComplete));
                float length = 0;
                for (int i = 1; i < path.corners.Length; i++)
                    length += Vector3.Distance(path.corners[i - 1], path.corners[i]);
                float straightDistance = Vector3.Distance(layout.timingStart, layout.timingEnd);
                Assert.That(straightDistance, Is.EqualTo(300).Within(.01f));
                Assert.That(MapRoute.TryGround(MapRoute.Flat(layout.timingStart), out var timingFrom), Is.True);
                Assert.That(MapRoute.TryGround(MapRoute.Flat(layout.timingEnd), out var timingTo), Is.True);
                Assert.That(NavMesh.Raycast(timingFrom, timingTo, out _, NavMesh.AllAreas), Is.False,
                    "The calibration centerline must be clear even when the baked path has tile-corner overhead.");
                Assert.That(length, Is.InRange(straightDistance - .3f, straightDistance * 1.02f));
                Assert.That(straightDistance / unit.Navigation.Agent.speed, Is.EqualTo(10).Within(.01f));
                Debug.Log(FormattableString.Invariant($"MAP01B calibration: {straightDistance:0.0} m centerline; {length:0.00} m path."));

                yield return Click(mouse, camera.ViewCamera.WorldToScreenPoint(unit.SelectionPoint), MouseButton.Left);
                Assert.That(selection.Selected, Is.EqualTo(new[] { unit }));
                yield return Click(mouse, camera.ViewCamera.WorldToScreenPoint(layout.timingEnd), MouseButton.Right);
                Assert.That(command.LastResult.Status, Is.EqualTo(MoveCommandStatus.Success));
                Assert.That(unit.Navigation.Destination.z, Is.GreaterThan(layout.gate.z));
                float until = Time.time + 14;
                while (unit.transform.position.z < layout.gate.z + 4 && Time.time < until)
                    yield return null;
                Assert.That(unit.transform.position.z, Is.GreaterThanOrEqualTo(layout.gate.z + 4));
            }
            finally
            {
                InputSystem.RemoveDevice(mouse);
                InputSystem.settings.backgroundBehavior = oldBackground;
                InputSystem.settings.editorInputBehaviorInPlayMode = oldEditor;
            }
        }

        private static IEnumerator Click(Mouse mouse, Vector2 screen, MouseButton button)
        {
            InputSystem.QueueStateEvent(mouse, new MouseState { position = screen }.WithButton(button));
            yield return null;
            InputSystem.QueueStateEvent(mouse, new MouseState { position = screen });
            yield return null;
        }
    }
}
