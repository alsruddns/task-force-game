using System.Collections;
using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UI;

namespace TaskForce.Rts.Tests
{
    public sealed class Map01MovementPickupTests
    {
        private UnitCommand command;
        private UnitSelection selection;

        [UnitySetUp]
        public IEnumerator Deploy()
        {
            yield return SceneManager.LoadSceneAsync("Map01Floors");
            yield return null;
            GameObject.Find("Use default squad").GetComponent<Button>().onClick.Invoke();
            yield return null;
            command = Object.FindFirstObjectByType<UnitCommand>();
            selection = Object.FindFirstObjectByType<UnitSelection>();
        }

        [UnityTest]
        public IEnumerator MovementCalibrationResolvesBakedHeightWithoutMovingTheAuthoredMarkers()
        {
            AssertCalibration();
            yield return SceneManager.LoadSceneAsync("Map01");
            yield return null;
            GameObject.Find("Use default squad").GetComponent<Button>().onClick.Invoke();
            yield return null;
            selection = Object.FindFirstObjectByType<UnitSelection>();
            AssertCalibration();

            void AssertCalibration()
            {
                var layout = Resources.FindObjectsOfTypeAll<Map01Layout>()[0];
                var navigation = selection.Units[0].Navigation;
                Assert.That(Map01Probe.TryCalibrationGround(navigation, layout.timingStart, out var start), Is.True);
                Assert.That(Map01Probe.TryCalibrationGround(navigation, layout.timingEnd, out var end), Is.True);
                Assert.That((MapRoute.Flat(start) - MapRoute.Flat(layout.timingStart)).magnitude, Is.LessThanOrEqualTo(.2f));
                Assert.That((MapRoute.Flat(end) - MapRoute.Flat(layout.timingEnd)).magnitude, Is.LessThanOrEqualTo(.2f));
                Assert.That(Vector2.Distance(MapRoute.Flat(start), MapRoute.Flat(end)), Is.EqualTo(300).Within(.4f));
                Assert.That(Map01Probe.TryCalibrationGround(navigation, Vector3.right * 1600, out var invalid), Is.False);
                Assert.That(invalid, Is.EqualTo(Vector3.zero));
            }
        }

        [UnityTest]
        public IEnumerator FirstMovementStepUsesCurrentSpeedAndGroupRetainsDistinctRoutes()
        {
            // Match the existing Map01 calibration step and keep the native
            // velocity assertion independent of the batch runner frame rate.
            float previousCaptureDelta = Time.captureDeltaTime;
            Time.captureDeltaTime = 1f / 60;
            try
            {
                yield return null;
                var first = selection.Units[0];
                var second = selection.Units[1];
                Vector3 start = new(-1050, 0, -1200);
                Assert.That(first.Navigation.Agent.Warp(start), Is.True);
                Assert.That(second.Navigation.Agent.Warp(start + Vector3.right * 8), Is.True);
                selection.SelectSingle(first, false);
                command.ToggleSprintSelected();
                Assert.That(command.MoveSelected(start + Vector3.forward * 50).Status, Is.EqualTo(MoveCommandStatus.Success));
                // The timing lane is straight, but the current match wind may oppose it.
                float sprintSpeed = (30 - WindLoss(Vector3.forward)) * 1.5f;
                Assert.That(first.Navigation.Agent.speed, Is.EqualTo(sprintSpeed).Within(.01));
                yield return FirstMovement(first);
                Assert.That(first.Navigation.Agent.velocity.magnitude, Is.EqualTo(sprintSpeed).Within(.1));
                command.Issue(Order.Stop);
                var stopped = first.transform.position;
                yield return null;
                Assert.That(Vector3.Distance(stopped, first.transform.position), Is.LessThan(.03f));
                Assert.That(first.Navigation.Agent.velocity.sqrMagnitude, Is.Zero.Within(.001));
                command.ToggleSprintSelected();

                selection.SelectSingle(second, true);
                var result = command.MoveSelected(start + Vector3.forward * 70);
                Assert.That(result.Status, Is.EqualTo(MoveCommandStatus.Success));
                Assert.That(result.MovedCount, Is.EqualTo(2));
                Assert.That(Vector3.Distance(first.Navigation.Destination, second.Navigation.Destination), Is.GreaterThan(1.3));
                yield return FirstMovement(first);
                Assert.That(first.Navigation.Agent.velocity.magnitude, Is.GreaterThan(29.5 - WindLoss(Heading(first))));
                Assert.That(second.Navigation.Agent.velocity.magnitude, Is.GreaterThan(29.5 - WindLoss(Heading(second))));
                command.Issue(Order.Stop);
                Assert.That(second.Navigation.HasDestination, Is.False);
            }
            finally { Time.captureDeltaTime = previousCaptureDelta; }

            float WindLoss(Vector3 heading) =>
                (command.ActiveEncounter.Wind?.MovementPenalty(heading) ?? 0) * Map01Layout.MetersPerSecondPerStat;

            static Vector3 Heading(SquadUnit unit) => unit.Navigation.Agent.steeringTarget - unit.transform.position;
        }

        [UnityTest]
        public IEnumerator ActualRightClickAndEscapeWorkOnlyForActiveMember()
        {
            var first = selection.Units[0];
            var second = selection.Units[1];
            selection.SelectSingle(first, false);
            selection.SelectSingle(second, true);
            command.CycleActiveSkillUnit();
            Assert.That(command.ActiveSkillUnit, Is.SameAs(second));

            Vector3 point = new(-1050, 0, -1190);
            var crate = AddCrate(point);
            Assert.That(second.Navigation.Agent.Warp(point + Vector3.back * 10), Is.True);
            Vector2 pointer = Focus(point + Vector3.up * .5f);
            Canvas.ForceUpdateCanvases();
            Assert.That(command.ActiveEncounter.PickSupply(Camera.main, pointer), Is.SameAs(crate));

            var background = InputSystem.settings.backgroundBehavior;
            var editor = InputSystem.settings.editorInputBehaviorInPlayMode;
            InputSystem.settings.backgroundBehavior = InputSettings.BackgroundBehavior.IgnoreFocus;
            InputSystem.settings.editorInputBehaviorInPlayMode = InputSettings.EditorInputBehaviorInPlayMode.AllDeviceInputAlwaysGoesToGameView;
            var mouse = InputSystem.AddDevice<Mouse>();
            var key = InputSystem.AddDevice<Keyboard>();
            try
            {
                InputSystem.QueueStateEvent(mouse, new MouseState { position = pointer });
                InputSystem.QueueStateEvent(key, new KeyboardState());
                yield return null;
                InputSystem.QueueStateEvent(mouse, new MouseState { position = pointer }.WithButton(MouseButton.Right));
                yield return null;
                Assert.That(second.SkillOrders.Pending, Is.EqualTo(1));
                Assert.That(first.Navigation.HasDestination, Is.False);
                Assert.That(crate.IsEmpty, Is.False);
                InputSystem.QueueStateEvent(mouse, new MouseState { position = pointer });
                var input = command.GetComponent<RtsInputController>();
                var menu = command.GetComponent<FormationPanel>();
                float runningScale = Time.timeScale;
                InputSystem.QueueStateEvent(key, new KeyboardState(Key.Escape));
                yield return null;
                Assert.That(key.escapeKey.wasPressedThisFrame, Is.True);
                Assert.That(Keyboard.current, Is.SameAs(key));
                if (!Application.isFocused)
                {
                    // The hidden player loop rejects keyboard shortcuts. Verify that guard before
                    // supplying focused dispatch for the same input edge through the normal router.
                    Assert.That(second.SkillOrders.Pending, Is.EqualTo(1));
                    Assert.That(input.ReadControlShortcuts(menu, key, focused: false), Is.False);
                    Assert.That(second.SkillOrders.Pending, Is.EqualTo(1));
                    Assert.That(input.ReadControlShortcuts(menu, key, focused: true), Is.True);
                }
                Assert.That(second.SkillOrders.Pending, Is.Zero);
                Assert.That(menu.SaveMenuOpen, Is.False);
                Assert.That(Time.timeScale, Is.EqualTo(runningScale));
                Assert.That(second.Navigation.HasDestination, Is.False);
                Assert.That(crate.IsEmpty, Is.False);
                InputSystem.QueueStateEvent(key, new KeyboardState());
                yield return null;

                InputSystem.QueueStateEvent(mouse, new MouseState { position = pointer }.WithButton(MouseButton.Right));
                yield return null;
                InputSystem.QueueStateEvent(mouse, new MouseState { position = pointer });
                yield return Finish(second);
                Assert.That(crate.IsEmpty, Is.True);
                Assert.That(second.Inventory.Count("pickup-fixture"), Is.EqualTo(1));
                Assert.That(first.Inventory.Count("pickup-fixture"), Is.Zero);
                Assert.That(crate.InRange(second.transform.position), Is.True);
            }
            finally
            {
                InputSystem.RemoveDevice(mouse);
                InputSystem.RemoveDevice(key);
                InputSystem.settings.backgroundBehavior = background;
                InputSystem.settings.editorInputBehaviorInPlayMode = editor;
            }
        }

        [UnityTest]
        public IEnumerator PickupRejectsFullUnreachableAndReplacedContentsAndNewMovementCancels()
        {
            var first = selection.Units[0];
            var second = selection.Units[1];
            selection.SelectSingle(first, false);
            Vector3 point = new(-1050, 0, -1190);
            Assert.That(first.Navigation.Agent.Warp(point + Vector3.back * 10), Is.True);
            Assert.That(second.Navigation.Agent.Warp(point + Vector3.right), Is.True);
            var startingArmor = first.Inventory.At(UnitInventory.ArmorSlot);
            var original = AddCrate(point, new ItemInstance(InventoryCatalog.Light));
            var notifications = new List<SupplyActionResult>();
            void RecordPickup(SupplyActionResult result, SquadUnit _) => notifications.Add(result);
            command.TargetedSupplyChanged += RecordPickup;
            try
            {
                command.PickupSupply(original, false);
                Assert.That(notifications[^1], Is.EqualTo(SupplyActionResult.ApproachingPickup));
                Assert.That(command.ActiveEncounter.TakeTargetedSupply(second, original, original.Revision), Is.EqualTo(SupplyActionResult.Collected));
                Assert.That(original.IsEmpty, Is.False, "The previous armor remains in the same crate.");
                yield return Finish(first);
                Assert.That(notifications[^1], Is.EqualTo(SupplyActionResult.EmptyCrate));
                Assert.That(first.Inventory.At(UnitInventory.ArmorSlot), Is.SameAs(startingArmor));
                Assert.That(original.Revision, Is.EqualTo(1));

                var crate = AddCrate(point + Vector3.forward * 2);
                command.PickupSupply(crate, false);
                Assert.That(notifications[^1], Is.EqualTo(SupplyActionResult.ApproachingPickup));
                Assert.That(command.MoveSelected(point + Vector3.back * 20).Status, Is.EqualTo(MoveCommandStatus.Success));
                Assert.That(notifications[^1], Is.EqualTo(SupplyActionResult.PickupCancelled));
                yield return null;
                Assert.That(crate.IsEmpty, Is.False);

                Assert.That(first.Navigation.Agent.Warp(crate.Position + Vector3.left), Is.True);
                for (int i = 0; i < 5; i++)
                    Assert.That(first.Inventory.TryStore(new TreatmentDefinition { id = $"occupied-{i}", healthRestored = 1 }), Is.True);
                command.PickupSupply(crate, false);
                Assert.That(notifications[^1], Is.EqualTo(SupplyActionResult.InventoryFull));
                Assert.That(crate.Revision, Is.Zero);

                var unreachable = AddCrate(new Vector3(4000, 0, 4000));
                command.PickupSupply(unreachable, false);
                Assert.That(notifications[^1], Is.EqualTo(SupplyActionResult.PickupUnreachable));
                Assert.That(unreachable.IsEmpty, Is.False);
            }
            finally { command.TargetedSupplyChanged -= RecordPickup; }
        }

        [UnityTest]
        public IEnumerator MarkerRespectsSharedVisionRadarAndDisplayedFloor()
        {
            yield return SceneManager.LoadSceneAsync("Map01Floors");
            yield return null;
            GameObject.Find("Team Name").GetComponent<InputField>().text = "Radar pickup";
            GameObject.Find("Add Scout (4 max)").GetComponent<Button>().onClick.Invoke();
            GameObject.Find("Leader 1").GetComponent<Button>().onClick.Invoke();
            GameObject.Find("Start combat").GetComponent<Button>().onClick.Invoke();
            yield return null;
            command = Object.FindFirstObjectByType<UnitCommand>();
            selection = Object.FindFirstObjectByType<UnitSelection>();
            var scout = selection.Units[0];
            selection.SelectSingle(scout, false);
            Vector3 ground = new(-1090, 0, -1165);
            var upper = AddCrate(ground + Vector3.up * 5);
            Vector2 upperPointer = Focus(upper.Position + Vector3.up * .5f);
            command.ActiveEncounter.AddTestFlare(upper.Position);
            Assert.That(command.ActiveEncounter.CanSquadSee(upper.Position), Is.True);
            Assert.That(command.ActiveEncounter.PickSupply(Camera.main, upperPointer), Is.Null);
            command.FloorRules.CycleFloor();
            command.FloorRules.CycleFloor();
            Assert.That(command.FloorRules.DisplayedFloor, Is.EqualTo(2));
            Assert.That(command.ActiveEncounter.PickSupply(Camera.main, upperPointer), Is.SameAs(upper));

            var weather = command.ActiveEncounter.Weather.Snapshot;
            weather.hasPlans = false;
            weather.options.fixedKind = WeatherKind.Fog;
            Assert.That(command.ActiveEncounter.RestoreWeather(weather), Is.True);
            Assert.That(scout.Navigation.Agent.Warp(new Vector3(-1050, 0, -1255)), Is.True);
            var hidden = AddCrate(new Vector3(-1050, 0, -1490), new ItemInstance(EquipmentContent.Find("gear.medical")));
            Vector2 hiddenPointer = Focus(hidden.Position + Vector3.up * .5f);
            Assert.That(command.ActiveEncounter.CanSquadSee(hidden.Position), Is.False);
            Assert.That(command.ActiveEncounter.PickSupply(Camera.main, hiddenPointer), Is.Null);
            Assert.That(scout.Progression.InvestSkill(GrowthSkill.E, 0), Is.EqualTo(InvestmentResult.Applied));
            Assert.That(command.UseSkill(scout, ClassSkills.ItemRadar, default, false), Is.EqualTo(SkillResult.Applied));
            Assert.That(command.ActiveEncounter.PickSupply(Camera.main, hiddenPointer), Is.SameAs(hidden));
            var visibleProps = new List<SupportPropVisual>();
            command.ActiveEncounter.ReadWorldSupportProps(visibleProps);
            Assert.That(visibleProps.Exists(prop => prop.WorldEntityId == hidden.EntityId), Is.False,
                "Radar-only pickups keep their generic marker without a specific prop binding.");

            var camera = Camera.main;
            camera.transform.position += Vector3.right * 1000;
            Assert.That(command.ActiveEncounter.PickSupply(camera, hiddenPointer), Is.Not.SameAs(hidden));
            camera.pixelRect = new Rect(12, 16, Screen.width * .75f, Screen.height * .75f);
            hiddenPointer = Focus(hidden.Position + Vector3.up * .5f);
            Assert.That(command.ActiveEncounter.PickSupply(camera, hiddenPointer), Is.SameAs(hidden));
            yield return null;
        }

        private SupplyCrate AddCrate(Vector3 point, ItemInstance equipment = null)
        {
            var crate = equipment != null ? new SupplyCrate(point, equipment, 3.5f) :
                new SupplyCrate(point, new TreatmentDefinition { id = "pickup-fixture", healthRestored = 10 }, 3.5f);
            ((List<SupplyCrate>)command.ActiveEncounter.SupplyCrates).Insert(0, crate);
            return crate;
        }

        private static Vector2 Focus(Vector3 point)
        {
            var camera = Camera.main;
            camera.transform.SetPositionAndRotation(point + Vector3.up * 120, Quaternion.Euler(90, 0, 0));
            return camera.WorldToScreenPoint(point);
        }

        private static IEnumerator FirstMovement(SquadUnit unit)
        {
            Vector3 start = unit.transform.position;
            for (int frame = 0; frame < 8; frame++)
            {
                yield return null;
                if ((unit.transform.position - start).sqrMagnitude > .001f) yield break;
            }
            Assert.Fail("The accepted movement command did not move within the measured frames.");
        }

        private static IEnumerator Finish(SquadUnit unit)
        {
            for (float deadline = Time.time + 6; unit.SkillOrders.Pending > 0 && Time.time < deadline;) yield return null;
            Assert.That(unit.SkillOrders.Pending, Is.Zero);
        }
    }
}
