using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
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
    public sealed class Map01GeneralJumpLinkTests
    {
        [UnityTest]
        public IEnumerator LinkedOneFloorDropPreservesCooldownAcrossContinue() => VerifyJump(2, sameFloor: false, resume: true);

        [UnityTest]
        public IEnumerator LinkedTwoFloorDropAppliesDirectHpThroughTheInputPath() => VerifyJump(3, sameFloor: false, resume: false);

        [UnityTest]
        public IEnumerator Map01GroundAllowsSameFloorJumpWithoutAnAuthoredLink() => VerifyJump(1, sameFloor: true, resume: true);

        [UnityTest]
        public IEnumerator TaggedSecondFloorAllowsSameFloorJumpWithoutAnAuthoredLink() => VerifyJump(2, sameFloor: true, resume: false);

        private static IEnumerator VerifyJump(int floor, bool sameFloor, bool resume)
        {
            var behavior = InputSystem.settings.backgroundBehavior;
            var editorBehavior = InputSystem.settings.editorInputBehaviorInPlayMode;
            float scale = Time.timeScale;
            string folder = Path.Combine(Path.GetTempPath(), "TaskForce-JumpLink-" + Guid.NewGuid().ToString("N"));
            Keyboard keyboard = null;
            Mouse mouse = null;
            NavMeshData data = null;
            NavMeshDataInstance nav = default;
            GameObject fixture = null;
            try
            {
                InputSystem.settings.backgroundBehavior = InputSettings.BackgroundBehavior.IgnoreFocus;
                InputSystem.settings.editorInputBehaviorInPlayMode = InputSettings.EditorInputBehaviorInPlayMode.AllDeviceInputAlwaysGoesToGameView;
                yield return SceneManager.LoadSceneAsync("Map01");
                yield return null;
                var command = Object.FindFirstObjectByType<UnitCommand>();
                command.UseIsolatedSaves(folder);
                var profile = new TraitProfile();
                Assert.That(Map01Probe.DeployRosterForProbe(command, profile, 1), Is.True);
                var roaming = command.ActiveEncounter.Roaming;
                for (int batch = 0; batch < 300 && roaming.Skipped < roaming.Planned; batch++)
                    roaming.Advance(.00001, _ => RoamingBlock.Terrain);
                Assert.That(roaming.Created, Is.Zero);
                yield return null;

                var unit = command.SquadMembers[0];
                var actor = command.ActiveEncounter.SquadCombatants[0];
                var floors = command.ActiveEncounter.PlacementFloors;
                var camera = command.GetComponent<RtsInputController>().CameraController;
                camera.FocusMapPoint(unit.transform.position);
                Vector3 ground = unit.transform.position;
                Vector3 sideways = camera.ViewCamera.transform.right;
                Vector3 landing = ground + (sameFloor && floor == 2 ? Vector3.up * 3 : Vector3.zero);
                Vector3 departure = ground - sideways * 7 + (floor > 1 ? Vector3.up * 3 : Vector3.zero);
                if (sameFloor && floor == 1)
                {
                    var layout = Resources.FindObjectsOfTypeAll<Map01Layout>()[0];
                    Vector3 direction = (layout.timingEnd - layout.timingStart).normalized;
                    Assert.That(Map01Probe.TryCalibrationGround(unit.Navigation, layout.timingStart, out departure), Is.True);
                    Assert.That(Map01Probe.TryCalibrationGround(unit.Navigation, layout.timingStart + direction * 5,
                        out landing), Is.True);
                    camera.FocusMapPoint(landing);
                    camera.ViewCamera.transform.SetPositionAndRotation(landing + Vector3.up * 120, Quaternion.Euler(90, 0, 0));
                }
                fixture = new GameObject("Jump test geometry");
                GeneralJumpLink link = null;
                Vector3 clicked = landing;
                if (floor > 1)
                {
                    Vector3 top = sameFloor ? (departure + landing) * .5f : departure;
                    var upper = Surface(fixture.transform, top, floor, sameFloor ? new Vector3(14, 1, 14) : new Vector3(5, 1, 5));
                    if (!sameFloor)
                    {
                        clicked += Vector3.up * .025f;
                        link = fixture.AddComponent<GeneralJumpLink>();
                        link.departureSurface = upper;
                        link.landingSurface = Surface(fixture.transform, clicked, 1, new Vector3(3, .02f, 3));
                        link.departure = Endpoint(fixture.transform, departure);
                        link.landing = Endpoint(fixture.transform, clicked);
                    }
                    var source = new NavMeshBuildSource
                    {
                        shape = NavMeshBuildSourceShape.Box,
                        size = upper.GetComponent<BoxCollider>().size,
                        transform = upper.transform.localToWorldMatrix
                    };
                    data = NavMeshBuilder.BuildNavMeshData(NavMesh.GetSettingsByID(unit.Navigation.Agent.agentTypeID),
                        new List<NavMeshBuildSource> { source }, new Bounds(top, new Vector3(20, 8, 20)),
                        Vector3.zero, Quaternion.identity);
                    Assert.That(data, Is.Not.Null);
                    nav = NavMesh.AddNavMeshData(data);
                }
                Physics.SyncTransforms();
                Assert.That(unit.Navigation.TrySpawnPosition(departure, .2f, out var takeoff), Is.True);
                Assert.That(unit.Navigation.Agent.Warp(takeoff), Is.True);
                command.GetComponent<UnitSelection>().SelectSingle(unit, false);
                EventSystemClear();
                keyboard = InputSystem.AddDevice<Keyboard>();
                mouse = InputSystem.AddDevice<Mouse>();
                mouse.MakeCurrent();
                Vector2 cursor = camera.ViewCamera.WorldToScreenPoint(clicked);
                InputSystem.QueueStateEvent(mouse, new MouseState { position = cursor });
                yield return null;
                var input = command.GetComponent<RtsInputController>();

                double hp = actor.CurrentHealth;
                double shield = actor.Shield;
                float stamina = unit.Navigation.CheckpointStamina;
                if (!sameFloor)
                {
                    yield return F();
                    yield return MouseClick(MouseButton.Left);
                    Assert.That(unit.transform.position.y, Is.EqualTo(takeoff.y).Within(.2), "No authored connection.");
                    floors.generalJumpLinks = new[] { link };
                    Assert.That(link.TryGetConnection(out _), Is.True);
                }
                Assert.That(GeneralJumpLink.WithinRange(Vector3.zero, Vector3.right * 9), Is.True);
                Assert.That(GeneralJumpLink.WithinRange(Vector3.zero, Vector3.right * 9.01f), Is.False);
                Assert.That(floors.TryGeneralJump(unit, landing + Vector3.right * 9, Time.timeAsDouble), Is.False);
                var obstruction = new GameObject("Test blocked jump corridor") { layer = LayerMask.NameToLayer("Obstacle") };
                obstruction.transform.SetParent(fixture.transform);
                obstruction.transform.position = (departure + new Vector3(landing.x, departure.y, landing.z)) * .5f + Vector3.up;
                obstruction.AddComponent<BoxCollider>().size = new Vector3(2, 2, 2);
                Physics.SyncTransforms();
                yield return F();
                yield return MouseClick(MouseButton.Left);
                Assert.That(Vector3.Distance(unit.transform.position, takeoff), Is.LessThan(.2f), "Blocked corridor.");
                Assert.That(unit.Navigation.GeneralJumpReady(Time.timeAsDouble), Is.True);
                Assert.That(JumpStatus(), Is.EqualTo(UiText.Get("JumpLandingUnavailable")));
                Object.DestroyImmediate(obstruction);
                Physics.SyncTransforms();
                if (link != null)
                {
                    (link.departureSurface, link.landingSurface) = (link.landingSurface, link.departureSurface);
                    Assert.That(link.TryGetConnection(out _), Is.False);
                    (link.departureSurface, link.landingSurface) = (link.landingSurface, link.departureSurface);
                }
                else if (floor == 2)
                {
                    Assert.That(unit.Navigation.Agent.Warp(ground), Is.True);
                    Assert.That(floors.TryGeneralJump(unit, landing, Time.timeAsDouble), Is.False, "Untagged ground cannot jump up to floor 2.");
                    Assert.That(unit.Navigation.Agent.Warp(takeoff), Is.True);
                }

                yield return F();
                yield return MouseClick(MouseButton.Right);
                Assert.That(input.PreparingJump, Is.False);
                Assert.That(Vector3.Distance(unit.transform.position, takeoff), Is.LessThan(.2f), "Right click cancels.");
                yield return F();
                yield return MouseClick(MouseButton.Left);
                Assert.That(input.PreparingJump, Is.False);
                Assert.That(Vector3.Distance(unit.transform.position, landing), Is.LessThan(.2f));
                Assert.That(actor.CurrentHealth, Is.EqualTo(hp - (!sameFloor && floor == 3 ? 100 : 0)).Within(.5));
                if (sameFloor) Assert.That(actor.HasInjury(Injury.LegFracture), Is.False);
                Assert.That(actor.Shield, Is.EqualTo(shield));
                Assert.That(unit.Navigation.CheckpointStamina, Is.EqualTo(stamina));
                Assert.That(unit.Navigation.GeneralJumpRemaining(Time.timeAsDouble), Is.InRange(2.3, 2.5));
                Assert.That(JumpStatus(), Is.EqualTo(UiText.Get("JumpCompleted")));

                if (!resume) yield break;
                Assert.That(unit.Navigation.Agent.Warp(takeoff), Is.True);
                yield return F();
                yield return MouseClick(MouseButton.Left);
                Assert.That(Vector3.Distance(unit.transform.position, takeoff), Is.LessThan(.2f), "Cooldown rejects another jump.");
                Assert.That(JumpStatus(), Is.EqualTo(UiText.Get("JumpNotReady")));
                Assert.That(unit.Navigation.Agent.Warp(landing), Is.True);
                string run = command.ActiveEncounter.RunId;
                Click("Pause Match");
                Click("Save and End Match Session");
                GameObject.Find("Match Slot Name").GetComponent<InputField>().text = "Jump cooldown";
                Click("Confirm Match Save");
                yield return null;
                yield return null;

                command = Object.FindFirstObjectByType<UnitCommand>();
                command.UseIsolatedSaves(folder);
                command.GetComponent<FormationPanel>().UseTraitProfile(profile);
                yield return null;
                Click("Match Save Browser");
                Click("Continue Slot 0");
                yield return null;
                yield return null;
                Assert.That(command.ActiveEncounter.RunId, Is.EqualTo(run));
                var restored = command.SquadMembers[0];
                double now = Time.timeAsDouble;
                double remaining = restored.Navigation.GeneralJumpRemaining(now);
                Assert.That(remaining, Is.InRange(.1, 2.5));
                Assert.That(restored.Navigation.GeneralJumpReady(now), Is.False);
                Assert.That(restored.Navigation.GeneralJumpReady(now + 2.5), Is.True);
                Assert.That(Vector3.Distance(restored.transform.position, landing), Is.LessThan(.2f));
            }
            finally
            {
                if (mouse != null) InputSystem.RemoveDevice(mouse);
                if (keyboard != null) InputSystem.RemoveDevice(keyboard);
                if (nav.valid) nav.Remove();
                if (data != null) Object.DestroyImmediate(data);
                if (fixture != null) Object.DestroyImmediate(fixture);
                InputSystem.settings.backgroundBehavior = behavior;
                InputSystem.settings.editorInputBehaviorInPlayMode = editorBehavior;
                Time.timeScale = scale;
                if (Directory.Exists(folder))
                {
                    foreach (var dir in Directory.GetDirectories(folder))
                    {
                        foreach (var path in Directory.GetFiles(dir)) File.Delete(path);
                        Directory.Delete(dir);
                    }
                    Directory.Delete(folder);
                }
            }

            static string JumpStatus() => GameObject.Find("Status").GetComponent<Text>().text;

            IEnumerator F()
            {
                keyboard.MakeCurrent();
                InputSystem.QueueStateEvent(keyboard, new KeyboardState(Key.F));
                yield return null;
                yield return null;
                Assert.That(Object.FindFirstObjectByType<RtsInputController>().PreparingJump, Is.True);
                InputSystem.QueueStateEvent(keyboard, new KeyboardState());
                yield return null;
            }

            IEnumerator MouseClick(MouseButton button)
            {
                InputSystem.QueueStateEvent(mouse, new MouseState { position = mouse.position.ReadValue() }.WithButton(button));
                yield return null;
                yield return null;
                InputSystem.QueueStateEvent(mouse, new MouseState { position = mouse.position.ReadValue() });
                yield return null;
            }
        }

        private static MapFloorSurface Surface(Transform parent, Vector3 point, int floor, Vector3 size)
        {
            var go = new GameObject("Test floor " + floor) { layer = LayerMask.NameToLayer("Ground") };
            go.transform.SetParent(parent);
            go.transform.position = point - Vector3.up * (size.y * .5f);
            go.AddComponent<BoxCollider>().size = size;
            var surface = go.AddComponent<MapFloorSurface>();
            JsonUtility.FromJsonOverwrite("{\"floor\":" + floor + "}", surface);
            return surface;
        }

        private static Transform Endpoint(Transform parent, Vector3 point)
        {
            var endpoint = new GameObject("Test endpoint").transform;
            endpoint.SetParent(parent);
            endpoint.position = point;
            return endpoint;
        }

        private static void EventSystemClear() =>
            UnityEngine.EventSystems.EventSystem.current?.SetSelectedGameObject(null);

        private static void Click(string name)
        {
            var button = GameObject.Find(name)?.GetComponent<Button>();
            Assert.That(button != null && button.interactable, Is.True, name);
            button.onClick.Invoke();
        }
    }
}