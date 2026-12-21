using System.Collections;
using System.Linq;
using NUnit.Framework;
using TaskForce.Rts;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UI;

namespace TaskForce.Tests.PlayMode
{
    public sealed class RtsPrototypeTests
    {
        private Camera view;
        private RtsCameraController cameraController;
        private UnitSelection selection;
        private UnitCommand command;
        private Mouse mouse;
        private Keyboard keyboard;
        private InputSettings.BackgroundBehavior originalBackground;
        private InputSettings.EditorInputBehaviorInPlayMode originalEditorBehavior;
        private bool originalRunInBackground;

        [UnitySetUp]
        public IEnumerator LoadPrototype()
        {
            originalBackground = InputSystem.settings.backgroundBehavior;
            originalEditorBehavior = InputSystem.settings.editorInputBehaviorInPlayMode;
            originalRunInBackground = Application.runInBackground;
            Application.runInBackground = true;
            InputSystem.settings.backgroundBehavior = InputSettings.BackgroundBehavior.IgnoreFocus;
            InputSystem.settings.editorInputBehaviorInPlayMode = InputSettings.EditorInputBehaviorInPlayMode.AllDeviceInputAlwaysGoesToGameView;
            yield return SceneManager.LoadSceneAsync("Phase1Rts", LoadSceneMode.Single);
            yield return null;
            cameraController = Object.FindFirstObjectByType<RtsCameraController>();
            view = cameraController.ViewCamera;
            selection = Object.FindFirstObjectByType<UnitSelection>();
            command = Object.FindFirstObjectByType<UnitCommand>();
            GameObject.Find("Use default squad").GetComponent<Button>().onClick.Invoke();
            yield return null;
            Assert.That(selection.Units.Count, Is.EqualTo(4));
            Assert.That(selection.Units.All(unit => unit.Navigation.IsReady), Is.True);

            mouse = InputSystem.AddDevice<Mouse>();
            keyboard = InputSystem.AddDevice<Keyboard>();
            InputSystem.QueueStateEvent(mouse, new MouseState { position = new Vector2(Screen.width * 0.5f, Screen.height * 0.5f) });
            InputSystem.QueueStateEvent(keyboard, new KeyboardState());
            Canvas.ForceUpdateCanvases();
            yield return null;
        }

        [UnityTearDown]
        public IEnumerator RemoveVirtualDevices()
        {
            if (mouse != null && mouse.added)
                InputSystem.RemoveDevice(mouse);
            if (keyboard != null && keyboard.added)
                InputSystem.RemoveDevice(keyboard);
            InputSystem.settings.backgroundBehavior = originalBackground;
            InputSystem.settings.editorInputBehaviorInPlayMode = originalEditorBehavior;
            Application.runInBackground = originalRunInBackground;
            yield return null;
        }

        [UnityTest]
        public IEnumerator ClickShiftDragBlankAndUiFollowSelectionRules()
        {
            SquadUnit first = selection.Units[0];
            SquadUnit second = selection.Units[1];
            yield return Click(view.WorldToScreenPoint(first.SelectionPoint), MouseButton.Left);
            Assert.That(selection.Selected, Has.Count.EqualTo(1));
            Assert.That(selection.Selected[0], Is.SameAs(first));
            Assert.That(first.GetComponent<SelectionIndicator>().IsVisible, Is.True);

            InputSystem.QueueStateEvent(keyboard, new KeyboardState(Key.LeftShift));
            yield return null;
            yield return Click(view.WorldToScreenPoint(second.SelectionPoint), MouseButton.Left);
            Assert.That(selection.Selected, Has.Count.EqualTo(2));
            yield return Click(view.WorldToScreenPoint(first.SelectionPoint), MouseButton.Left);
            Assert.That(selection.Selected, Has.Count.EqualTo(1));
            Assert.That(selection.Selected[0], Is.SameAs(second));
            Assert.That(first.GetComponent<SelectionIndicator>().IsVisible, Is.False);
            InputSystem.QueueStateEvent(keyboard, new KeyboardState());
            yield return null;

            Button reset = Object.FindObjectsByType<Button>(FindObjectsSortMode.None)
                .Single(button => button.name == "Reset Camera");
            Vector2 ui = RectTransformUtility.WorldToScreenPoint(null, reset.transform.position);
            yield return Click(ui, MouseButton.Left);
            Assert.That(selection.Selected, Has.Count.EqualTo(1), "A HUD click should preserve the selection.");
            yield return Click(ui, MouseButton.Right);
            Assert.That(command.LastResult.MovedCount, Is.Zero);

            Vector2 min = new(float.MaxValue, float.MaxValue);
            Vector2 max = new(float.MinValue, float.MinValue);
            foreach (SquadUnit unit in selection.Units)
            {
                Vector2 point = view.WorldToScreenPoint(unit.SelectionPoint);
                min = Vector2.Min(min, point);
                max = Vector2.Max(max, point);
            }
            min -= Vector2.one * 9f;
            max += Vector2.one * 9f;
            yield return SetMouse(max, MouseButton.Left);
            yield return SetMouse(min, MouseButton.Left);
            Assert.That(Object.FindFirstObjectByType<SelectionBox>().IsVisible, Is.True);
            yield return SetMouse(min);
            Assert.That(selection.Selected, Has.Count.EqualTo(4));
            Assert.That(selection.Selected.All(unit => unit.GetComponent<SelectionIndicator>().IsVisible), Is.True);
            Assert.That(Object.FindFirstObjectByType<SelectionBox>().IsVisible, Is.False);

            Vector2 blank = view.WorldToScreenPoint(new Vector3(0f, 0f, -14f));
            yield return Click(blank, MouseButton.Left);
            Assert.That(selection.Selected, Is.Empty);
        }

        [UnityTest]
        public IEnumerator HudKeepsTheCenterClearAndUpdatesSingleAndMultipleSelections()
        {
            var objective = GameObject.Find("Control Panel").GetComponent<RectTransform>();
            var squad = GameObject.Find("Squad HUD").GetComponent<RectTransform>();
            var tools = GameObject.Find("Camera and Training Tools").GetComponent<RectTransform>();
            var take = GameObject.Find("Take Treatment Button").GetComponent<Button>();
            var supplies = GameObject.Find("Selected Treatment Status").GetComponent<Text>();
            var summary = GameObject.Find("Selected Unit Summary").GetComponent<Text>();
            var selected = GameObject.Find("Selected").GetComponent<Text>();
            Assert.That(selected.text, Does.Contain("Selected 0"));
            Assert.That(summary.text, Is.Empty);
            Assert.That(take.interactable, Is.False);

            var first = selection.Units[0];
            selection.SelectSingle(first, false);
            Assert.That(summary.text, Does.Contain(first.name).And.Contain("Lv 1"));
            Assert.That(supplies.text, Does.Contain("HP").And.Contain("Treatment"));
            Assert.That(take.interactable, Is.True);
            Assert.That(GameObject.Find("Unit Details"), Is.Null);

            var toggle = GameObject.Find("Unit Details Button").GetComponent<RectTransform>();
            Canvas.ForceUpdateCanvases();
            yield return Click(RectTransformUtility.WorldToScreenPoint(null, toggle.TransformPoint(toggle.rect.center)),
                MouseButton.Left);
            Assert.That(GameObject.Find("Selected Unit Progression"), Is.Not.Null);
            Assert.That(GameObject.Find("Selected Unit Stance"), Is.Not.Null);
            Assert.That(selection.Selected[0], Is.SameAs(first));

            var center = new Vector2(Screen.width * .5f, Screen.height * .5f);
            foreach (var panel in new[] { objective, squad, tools })
            {
                Assert.That(RectTransformUtility.RectangleContainsScreenPoint(panel, center), Is.False);
                var corners = new Vector3[4];
                panel.GetWorldCorners(corners);
                foreach (var corner in corners)
                {
                    Vector2 point = RectTransformUtility.WorldToScreenPoint(null, corner);
                    Assert.That(point.x, Is.InRange(0f, Screen.width));
                    Assert.That(point.y, Is.InRange(0f, Screen.height));
                }
            }

            var quickButton = (RectTransform)take.transform;
            Vector3 buttonCenter = quickButton.TransformPoint(quickButton.rect.center);
            yield return Click(RectTransformUtility.WorldToScreenPoint(null, buttonCenter), MouseButton.Right);
            Assert.That(first.Navigation.HasDestination, Is.False, "A right-click over the bottom HUD cannot move a unit.");

            selection.SelectSingle(selection.Units[1], true);
            yield return null;
            Assert.That(selected.text, Does.Contain("Selected 2"));
            Assert.That(summary.text, Is.Empty);
            Assert.That(supplies.text, Is.Empty);
            Assert.That(GameObject.Find("Selected Unit Progression"), Is.Null);
            Assert.That(take.interactable, Is.False);
        }

        [UnityTest]
        public IEnumerator CombatOrdersDeathAndReuse()
        {
            var squad = selection.Units[0];
            selection.SelectSingle(squad, false);
            var actor = squad.GetComponent<Combatant>();
            var encounter = command.GetComponent<Encounter>();
            var enemy = encounter.Spawn(squad.transform.position + Vector3.right * 3);
            yield return null;
            Assert.That(enemy.Target, Is.Not.Null);
            Assert.That(enemy.Requests, Is.Positive);
            var focus = cameraController.Focus;
            InputSystem.QueueStateEvent(keyboard, new KeyboardState(Key.A, Key.W, Key.D));
            yield return null;
            yield return Click(view.WorldToScreenPoint(enemy.transform.position + Vector3.up), MouseButton.Left);
            Assert.That(actor.Target, Is.EqualTo(enemy));
            Assert.That(enemy.Health, Is.LessThan(encounter.Config.infected.health));
            InputSystem.QueueStateEvent(keyboard, new KeyboardState(Key.S));
            yield return null;
            Assert.That(actor.Current, Is.EqualTo(Order.Stop));
            Assert.That(actor.Target, Is.Null);
            InputSystem.QueueStateEvent(keyboard, new KeyboardState(Key.H));
            yield return null;
            Assert.That(actor.Current, Is.EqualTo(Order.Hold));
            Assert.That(cameraController.Focus, Is.EqualTo(focus));
            Assert.That(squad.Navigation.Agent.hasPath, Is.False);
            enemy.Damage(int.MaxValue);
            var reused = encounter.Spawn(new Vector3(15, 0, 0));
            Assert.That(reused, Is.SameAs(enemy));
            Assert.That(reused.Health, Is.EqualTo(encounter.Config.infected.health));
            Assert.That(reused.Target, Is.Null);
            Assert.That(reused.GetComponent<NavMeshAgent>().hasPath, Is.False);
            actor.Damage(int.MaxValue);
            Assert.That(selection.Selected, Is.Empty);
        }

        [UnityTest]
        public IEnumerator ProneActionRespectsUiFocusAndAppliesLiveRangeBoundaries()
        {
            foreach (var actor in Object.FindObjectsByType<Combatant>(FindObjectsSortMode.None))
                if (actor.Enemy) actor.gameObject.SetActive(false);

            var squad = selection.Units[0];
            var rifleman = squad.GetComponent<Combatant>();
            Vector3 origin = new(-15, 0, -21);
            Assert.That(squad.Navigation.Agent.Warp(origin), Is.True);
            selection.SelectSingle(squad, false);
            GameObject.Find("Unit Details Button").GetComponent<Button>().onClick.Invoke();
            var hud = GameObject.Find("Selected Unit Stance").GetComponent<Text>();
            Assert.That(hud.text, Does.Contain("Standing").And.Contain("Range 25"));

            var eventSystem = UnityEngine.EventSystems.EventSystem.current;
            eventSystem.SetSelectedGameObject(GameObject.Find("Reset Camera"));
            Assert.That(eventSystem.currentSelectedGameObject, Is.Not.Null);
            yield return PressProne();
            Assert.That(rifleman.IsProne, Is.False);
            eventSystem.SetSelectedGameObject(null);

            var encounter = command.GetComponent<Encounter>();
            var enemy = encounter.Spawn(origin + Vector3.right * 25.125f);
            enemy.SetOrder(Order.Stop);
            var enemyAgent = enemy.GetComponent<NavMeshAgent>();
            command.Issue(Order.Hold);
            yield return null;
            yield return null;
            Assert.That(enemy.Health, Is.EqualTo(enemy.Maximum));

            // A separate spotter isolates weapon range from vision.
            Assert.That(selection.Units[1].Navigation.Agent.Warp(new Vector3(11, 0, -19)), Is.True);
            Assert.That(enemyAgent.Warp(origin + Vector3.right * 25), Is.True);
            yield return new WaitForSeconds(.25f);
            Assert.That(enemy.Health, Is.EqualTo(enemy.Maximum - encounter.Config.soldier.damage));

            yield return PressProne();
            Assert.That(rifleman.IsProne, Is.True);
            Assert.That(selection.Units[1].GetComponent<Combatant>().IsProne, Is.False);
            Assert.That(hud.text, Does.Contain("Prone").And.Contain("Range 30"));
            Assert.That(enemyAgent.Warp(origin + Vector3.right * 30), Is.True);
            yield return new WaitForSeconds(encounter.Config.soldier.interval + .1f);
            int healthAfterProneAttack = enemy.Health;
            Assert.That(healthAfterProneAttack, Is.LessThan(enemy.Maximum - encounter.Config.soldier.damage));

            Assert.That(enemyAgent.Warp(origin + Vector3.right * 30.125f), Is.True);
            yield return new WaitForSeconds(encounter.Config.soldier.interval + .1f);
            Assert.That(enemy.Health, Is.EqualTo(healthAfterProneAttack));

            yield return PressProne();
            Assert.That(rifleman.IsProne, Is.False);
            Assert.That(hud.text, Does.Contain("Standing").And.Contain("Range 25"));
            Assert.That(enemyAgent.Warp(origin + Vector3.right * 27), Is.True);
            yield return new WaitForSeconds(encounter.Config.soldier.interval + .1f);
            Assert.That(enemy.Health, Is.EqualTo(healthAfterProneAttack));
        }

        [UnityTest]
        public IEnumerator SprintDrainsOnlyWhileRunningAndFallsBackToWalkingUntilToggled()
        {
            foreach (var actor in Object.FindObjectsByType<Combatant>(FindObjectsSortMode.None))
                if (actor.Enemy) actor.gameObject.SetActive(false);

            var unit = selection.Units[0];
            var movement = unit.Navigation;
            Assert.That(movement.Agent.Warp(new Vector3(-20, 0, -19)), Is.True);
            selection.SelectSingle(unit, false);
            float walkSpeed = movement.Agent.speed;

            yield return PressKey(Key.T);
            yield return new WaitForSeconds(.15f);
            Assert.That(movement.SprintRequested, Is.True);
            Assert.That(movement.SprintPercent, Is.EqualTo(100));
            Assert.That(movement.Agent.speed, Is.EqualTo(walkSpeed));

            command.MoveSelected(new Vector3(18, 0, -19));
            yield return new WaitForSeconds(.4f);
            Assert.That(movement.IsSprinting, Is.True);
            Assert.That(movement.Agent.speed, Is.GreaterThan(walkSpeed));
            Assert.That(movement.SprintPercent, Is.LessThan(100));
            var hud = GameObject.Find("Selected Unit Sprint").GetComponent<Text>();
            Assert.That(hud.text, Does.Contain("Sprinting").And.Contain($"Stamina {movement.SprintPercent}%"));

            float timeout = Time.time + 4f;
            while (movement.SprintRequested && Time.time < timeout)
                yield return null;
            Assert.That(movement.SprintRequested, Is.False);
            Assert.That(movement.SprintPercent, Is.Zero);
            Assert.That(movement.Agent.hasPath, Is.True, "Exhaustion must preserve the active movement order.");
            Assert.That(movement.Agent.speed, Is.EqualTo(walkSpeed));

            yield return new WaitForSeconds(.3f);
            Assert.That(movement.SprintPercent, Is.GreaterThan(0));
            Assert.That(movement.Agent.velocity.sqrMagnitude, Is.GreaterThan(0f));
            Assert.That(movement.SprintRequested, Is.False);
            int walkingStamina = movement.SprintPercent;

            command.Issue(Order.Stop);
            yield return new WaitForSeconds(.3f);
            Assert.That(movement.SprintPercent, Is.GreaterThan(walkingStamina));
            Assert.That(movement.Agent.hasPath, Is.False);
        }

        [UnityTest]
        public IEnumerator SprintInputRespectsFocusProneAndPerUnitSelection()
        {
            var first = selection.Units[0];
            var second = selection.Units[1];
            var rifleman = first.GetComponent<Combatant>();
            var hud = GameObject.Find("Selected Unit Sprint").GetComponent<Text>();
            selection.SelectSingle(first, false);
            var eventSystem = UnityEngine.EventSystems.EventSystem.current;
            eventSystem.SetSelectedGameObject(GameObject.Find("Reset Camera"));
            yield return PressKey(Key.T);
            Assert.That(first.Navigation.SprintRequested, Is.False);
            eventSystem.SetSelectedGameObject(null);

            yield return PressKey(Key.T);
            Assert.That(hud.text, Does.Contain("Sprint ready"));
            selection.SelectSingle(second, false);
            yield return null;
            Assert.That(hud.text, Does.Contain("Walking"));
            Assert.That(second.Navigation.SprintRequested, Is.False);

            selection.SelectSingle(first, true);
            yield return PressKey(Key.T);
            Assert.That(first.Navigation.SprintRequested, Is.False);
            Assert.That(second.Navigation.SprintRequested, Is.True);
            Assert.That(hud.text, Is.Empty);

            selection.SelectSingle(first, false);
            yield return PressKey(Key.T);
            yield return PressProne();
            Assert.That(rifleman.IsProne, Is.True);
            Assert.That(rifleman.AttackRange, Is.EqualTo(30));
            Assert.That(first.Navigation.SprintRequested, Is.False);
            yield return PressKey(Key.T);
            Assert.That(first.Navigation.SprintRequested, Is.False);

            rifleman.Damage(int.MaxValue);
            yield return null;
            Assert.That(hud.text, Is.Empty);
        }

        [UnityTest]
        public IEnumerator SharedVisionGatesDirectTargetingAndDamage()
        {
            foreach (var actor in Object.FindObjectsByType<Combatant>(FindObjectsSortMode.None))
                if (actor.Enemy) actor.gameObject.SetActive(false);
            var encounter = command.GetComponent<Encounter>();
            var shooter = selection.Units[0];
            var observer = selection.Units[1];
            var rifleman = shooter.GetComponent<Combatant>();
            Assert.That(shooter.Navigation.Agent.Warp(new Vector3(-21, 0, -19)), Is.True);
            for (int index = 1; index < selection.Units.Count; index++)
                Assert.That(selection.Units[index].Navigation.Agent.Warp(new Vector3(-24, 0, -19 + index)), Is.True);

            var enemy = encounter.Spawn(new Vector3(1, 0, -19));
            enemy.SetOrder(Order.Stop);
            selection.SelectSingle(shooter, false);
            Vector3 screen = view.WorldToScreenPoint(enemy.transform.position + Vector3.up);
            Assert.That(screen.z, Is.Positive);
            Assert.That(new Rect(0, 0, Screen.width, Screen.height).Contains(screen), Is.True);
            Physics.SyncTransforms();
            Assert.That(Physics.Raycast(view.ScreenPointToRay(screen), out var hit), Is.True);
            Assert.That(hit.collider.GetComponentInParent<Combatant>(), Is.SameAs(enemy));
            Assert.That(encounter.IsSpotted(enemy), Is.False);
            yield return TargetEnemyAt(screen);
            Assert.That(rifleman.Target, Is.Null);
            Assert.That(enemy.Health, Is.EqualTo(enemy.Maximum));

            Assert.That(observer.Navigation.Agent.Warp(new Vector3(0, 0, -18)), Is.True);
            Assert.That(encounter.IsSpotted(enemy), Is.True);
            yield return TargetEnemyAt(screen);
            Assert.That(rifleman.Target, Is.SameAs(enemy));
            Assert.That(enemy.Health, Is.LessThan(enemy.Maximum));

            int healthAfterFirstShot = enemy.Health;
            observer.gameObject.SetActive(false);
            Assert.That(encounter.IsSpotted(enemy), Is.False);
            yield return new WaitForSeconds(encounter.Config.soldier.interval + .1f);
            Assert.That(enemy.Health, Is.EqualTo(healthAfterFirstShot));
            Assert.That(rifleman.Target, Is.Null);

            observer.gameObject.SetActive(true);
            var enemyAgent = enemy.GetComponent<NavMeshAgent>();
            Assert.That(enemyAgent.Warp(new Vector3(6, 0, -19)), Is.True);
            Assert.That(encounter.IsSpotted(enemy), Is.True);
            command.Issue(Order.Attack, enemy);
            Assert.That(rifleman.Target, Is.Null, "A spotter does not extend weapon range.");

            observer.GetComponent<Combatant>().Damage(int.MaxValue);
            Assert.That(encounter.IsSpotted(enemy), Is.False);
            yield return null;
        }

        [UnityTest]
        public IEnumerator ConfiguredFloorsExtendVisionOnTheSameTestLane()
        {
            var encounter = command.GetComponent<Encounter>();
            var observer = selection.Units[0];
            Assert.That(observer.Navigation.Agent.Warp(new Vector3(-24, 0, -21)), Is.True);
            for (int index = 1; index < selection.Units.Count; index++)
                selection.Units[index].gameObject.SetActive(false);
            var enemy = encounter.Spawn(new Vector3(-4, 0, -21));
            enemy.SetOrder(Order.Stop);
            var agent = enemy.GetComponent<NavMeshAgent>();
            for (int floor = 1; floor <= 3; floor++)
            {
                observer.SetSightFloor(floor);
                float distance = 20 + (floor - 1) * 5;
                Assert.That(agent.Warp(observer.transform.position + Vector3.right * distance), Is.True);
                Assert.That(encounter.IsSpotted(enemy), Is.True, $"Floor {floor} boundary");
                Assert.That(agent.Warp(observer.transform.position + Vector3.right * (distance + .125f)), Is.True);
                Assert.That(encounter.IsSpotted(enemy), Is.False, $"Past floor {floor} boundary");
            }

            Assert.That(agent.Warp(observer.transform.position + Vector3.right * 10), Is.True);
            selection.Unregister(observer);
            Assert.That(encounter.IsSpotted(enemy), Is.False, "Removed squad members no longer share vision.");
            yield return null;
        }

        [UnityTest]
        public IEnumerator TestFlareButtonRevealsGroundAndExpiryStopsDirectFire()
        {
            foreach (var actor in Object.FindObjectsByType<Combatant>(FindObjectsSortMode.None))
                if (actor.Enemy) actor.gameObject.SetActive(false);

            var encounter = command.GetComponent<Encounter>();
            var shooter = selection.Units[0];
            var rifleman = shooter.GetComponent<Combatant>();
            Assert.That(shooter.Navigation.Agent.Warp(new Vector3(-21, 0, -19)), Is.True);
            for (int index = 1; index < selection.Units.Count; index++)
                Assert.That(selection.Units[index].Navigation.Agent.Warp(new Vector3(-24, 0, -19 + index)), Is.True);
            var enemy = encounter.Spawn(new Vector3(1, 0, -19));
            enemy.SetOrder(Order.Stop);
            selection.SelectSingle(shooter, false);
            Assert.That(encounter.IsSpotted(enemy), Is.False);
            var button = GameObject.Find("Test Flare Button").GetComponent<Button>();
            var buttonScreen = RectTransformUtility.WorldToScreenPoint(null,
                ((RectTransform)button.transform).TransformPoint(((RectTransform)button.transform).rect.center));

            yield return Click(buttonScreen, MouseButton.Left);
            Assert.That(button.GetComponentInChildren<Text>().text, Does.Contain("Click ground"));
            Assert.That(encounter.FlareVision.Areas, Is.Empty);
            Vector3 ground = new(2, 0, -21);
            Vector2 groundScreen = view.WorldToScreenPoint(ground);
            Assert.That(new Rect(0, 0, Screen.width, Screen.height).Contains(groundScreen), Is.True);
            yield return Click(groundScreen, MouseButton.Left);
            Assert.That(encounter.FlareVision.Areas, Has.Count.EqualTo(1));
            Assert.That(Vector3.Distance(encounter.FlareVision.Areas[0].Center, ground), Is.LessThan(.1f));
            Assert.That(selection.Selected[0], Is.SameAs(shooter));
            Assert.That(encounter.IsSpotted(enemy), Is.True);

            var outsideWeaponRange = encounter.Spawn(new Vector3(6, 0, -19));
            outsideWeaponRange.SetOrder(Order.Stop);
            Assert.That(encounter.IsSpotted(outsideWeaponRange), Is.True);
            command.Issue(Order.Attack, outsideWeaponRange);
            Assert.That(rifleman.Target, Is.Null);
            yield return TargetEnemyAt(view.WorldToScreenPoint(enemy.transform.position + Vector3.up));
            Assert.That(rifleman.Target, Is.SameAs(enemy));
            Assert.That(enemy.Health, Is.LessThan(enemy.Maximum));

            // Advance to actual expiry with the target alive so stopping is attributable to vision.
            rifleman.SetOrder(Order.Stop);
            double expires = encounter.FlareVision.Areas[0].ExpiresAt;
            while (Time.timeAsDouble < expires - .25)
                yield return null;
            command.Issue(Order.Attack, enemy);
            Assert.That(rifleman.Target, Is.SameAs(enemy));
            yield return null;
            int beforeExpiry = enemy.Health;
            Assert.That(enemy.Alive, Is.True);
            yield return new WaitForSeconds(1f);
            Assert.That(encounter.IsSpotted(enemy), Is.False);
            Assert.That(rifleman.Target, Is.Null);
            Assert.That(enemy.Health, Is.EqualTo(beforeExpiry));
            Assert.That(encounter.FlareVision.Areas, Is.Empty);
        }

        [UnityTest]
        public IEnumerator AlliedVisionSurvivesExpiryAndSceneReloadClearsFlareSources()
        {
            var encounter = command.GetComponent<Encounter>();
            var enemy = encounter.Spawn(selection.Units[0].transform.position + Vector3.right * 2);
            enemy.SetOrder(Order.Stop);
            var settings = encounter.VisionSettings.testFlare;
            float previousDuration = settings.durationSeconds;
            try
            {
                settings.durationSeconds = .15f;
                encounter.AddTestFlare(enemy.transform.position);
            }
            finally
            {
                settings.durationSeconds = previousDuration;
            }
            yield return new WaitForSeconds(.4f);
            Assert.That(encounter.FlareVision.Areas, Is.Empty);
            Assert.That(encounter.IsSpotted(enemy), Is.True);

            encounter.AddTestFlare(enemy.transform.position);
            Assert.That(encounter.FlareVision.Areas, Has.Count.EqualTo(1));
            yield return SceneManager.LoadSceneAsync("Phase1Rts");
            yield return null;
            var newCommand = Object.FindFirstObjectByType<UnitCommand>();
            GameObject.Find("Use default squad").GetComponent<Button>().onClick.Invoke();
            yield return null;
            Assert.That(encounter == null, Is.True);
            Assert.That(newCommand.GetComponent<Encounter>().FlareVision.Areas, Is.Empty);
        }

        [UnityTest]
        public IEnumerator MarkedBuildingBlocksOnlyIndividualSight()
        {
            var encounter = command.GetComponent<Encounter>();
            Assert.That(GameObject.Find("Central barricade").GetComponent<SightOccluder>(), Is.Not.Null);
            Assert.That(GameObject.Find("North warehouse").GetComponent<SightOccluder>(), Is.Not.Null);
            Assert.That(GameObject.Find("East warehouse").GetComponent<SightOccluder>(), Is.Not.Null);
            Assert.That(GameObject.Find("South storage").GetComponent<SightOccluder>(), Is.Null);
            var shooter = selection.Units[0];
            var ally = selection.Units[1];
            var rifleman = shooter.GetComponent<Combatant>();
            foreach (var actor in Object.FindObjectsByType<Combatant>(FindObjectsSortMode.None))
                if (actor.Enemy) actor.gameObject.SetActive(false);
            for (int index = 1; index < selection.Units.Count; index++)
                selection.Units[index].gameObject.SetActive(false);

            Vector3 west = new(-8, 0, -5.8f);
            Vector3 east = new(6, 0, -5.8f);
            Assert.That(shooter.Navigation.Agent.Warp(west), Is.True);
            var enemy = encounter.Spawn(east);
            enemy.SetOrder(Order.Stop);
            selection.SelectSingle(shooter, false);
            Assert.That(encounter.IsSpotted(enemy), Is.False);
            command.Issue(Order.Attack, enemy);
            Assert.That(rifleman.Target, Is.Null);
            Assert.That(enemy.Health, Is.EqualTo(enemy.Maximum));

            Assert.That(shooter.Navigation.Agent.Warp(new Vector3(-4, 0, -12)), Is.True);
            Assert.That(encounter.IsSpotted(enemy), Is.True, "The route beside the building reveals the enemy.");
            Assert.That(shooter.Navigation.Agent.Warp(west), Is.True);
            Assert.That(encounter.IsSpotted(enemy), Is.False);

            ally.transform.position = new Vector3(8, 0, -5.8f);
            ally.gameObject.SetActive(true);
            Assert.That(encounter.IsSpotted(enemy), Is.True);
            command.Issue(Order.Attack, enemy);
            yield return null;
            yield return null;
            Assert.That(enemy.Health, Is.LessThan(enemy.Maximum), "Shared sight permits direct fire across the building.");
            int allySpottedHealth = enemy.Health;

            ally.GetComponent<Combatant>().Damage(int.MaxValue);
            Assert.That(encounter.IsSpotted(enemy), Is.False);
            yield return new WaitForSeconds(encounter.Config.soldier.interval + .1f);
            Assert.That(enemy.Health, Is.EqualTo(allySpottedHealth));
            Assert.That(rifleman.Target, Is.Null);

            var flare = encounter.VisionSettings.testFlare;
            float previousDuration = flare.durationSeconds;
            try
            {
                flare.durationSeconds = .25f;
                encounter.AddTestFlare(east);
            }
            finally
            {
                flare.durationSeconds = previousDuration;
            }

            Assert.That(encounter.IsSpotted(enemy), Is.True);
            command.Issue(Order.Hold);
            yield return null;
            yield return null;
            Assert.That(enemy.Health, Is.LessThan(allySpottedHealth), "A flare also permits H fire across the building.");
            int flareSpottedHealth = enemy.Health;
            yield return new WaitForSeconds(encounter.Config.soldier.interval + .15f);
            Assert.That(encounter.IsSpotted(enemy), Is.False);
            Assert.That(enemy.Health, Is.EqualTo(flareSpottedHealth));

            Vector3 outOfRange = new(21, 0, -5.8f);
            Assert.That(enemy.GetComponent<NavMeshAgent>().Warp(outOfRange), Is.True);
            encounter.AddTestFlare(outOfRange);
            Assert.That(encounter.IsSpotted(enemy), Is.True);
            command.Issue(Order.Stop);
            command.Issue(Order.Attack, enemy);
            Assert.That(rifleman.Target, Is.Null);
            Assert.That(enemy.Health, Is.EqualTo(flareSpottedHealth));
        }

        private IEnumerator TargetEnemyAt(Vector2 screen)
        {
            InputSystem.QueueStateEvent(mouse, new MouseState { position = screen });
            InputSystem.QueueStateEvent(keyboard, new KeyboardState(Key.A));
            yield return null;
            yield return Click(screen, MouseButton.Left);
            InputSystem.QueueStateEvent(keyboard, new KeyboardState());
            yield return null;
        }

        private IEnumerator PressProne() => PressKey(Key.C);

        private IEnumerator PressKey(Key key)
        {
            InputSystem.QueueStateEvent(keyboard, new KeyboardState(key));
            yield return null;
            InputSystem.QueueStateEvent(keyboard, new KeyboardState());
            yield return null;
        }

        [UnityTest]
        public IEnumerator HoldTradesDamageWithoutChasing()
        {
            var unit = selection.Units[0];
            var actor = unit.GetComponent<Combatant>();
            var enemy = command.GetComponent<Encounter>().Spawn(unit.transform.position + Vector3.right * 1.3f);
            selection.SelectSingle(unit, false);
            command.Issue(Order.Hold);
            yield return null;
            yield return null;
            Assert.That(actor.Health, Is.LessThan(actor.Maximum));
            Assert.That(enemy.Health, Is.LessThan(enemy.Maximum));
            Assert.That(unit.Navigation.Agent.hasPath, Is.False);
            command.Issue(Order.Stop);
            Assert.That(actor.Target, Is.Null);
        }

        [UnityTest]
        public IEnumerator CameraWheelAndZoomKeysAreIndependentAndClamp()
        {
            float initialZoom = cameraController.ZoomSize;
            float initialPitch = cameraController.Pitch;
            Vector2 center = new(Screen.width * 0.5f, Screen.height * 0.5f);
            yield return ScrollCamera(center, 120f);
            yield return new WaitForSecondsRealtime(.15f);
            float tilted = cameraController.Pitch;
            Assert.That(tilted, Is.GreaterThan(initialPitch));
            Assert.That(cameraController.ZoomSize, Is.EqualTo(initialZoom));

            yield return PressKey(Key.Equals);
            yield return new WaitForSecondsRealtime(.15f);
            Assert.That(cameraController.ZoomSize, Is.LessThan(initialZoom));
            Assert.That(cameraController.Pitch, Is.EqualTo(tilted));
            yield return PressKey(Key.Minus);
            yield return new WaitForSecondsRealtime(.15f);
            Assert.That(cameraController.ZoomSize, Is.EqualTo(initialZoom));
            yield return PressKey(Key.NumpadPlus);
            yield return new WaitForSecondsRealtime(.15f);
            Assert.That(cameraController.ZoomSize, Is.LessThan(initialZoom));
            yield return PressKey(Key.NumpadMinus);
            yield return new WaitForSecondsRealtime(.15f);
            Assert.That(cameraController.ZoomSize, Is.EqualTo(initialZoom));
            Assert.That(cameraController.Pitch, Is.EqualTo(tilted));

            for (int i = 0; i < 40; i++)
            {
                cameraController.Tilt(120);
                cameraController.Zoom(1);
            }
            yield return new WaitForSecondsRealtime(.7f);
            Assert.That(cameraController.Pitch, Is.EqualTo(90));
            Assert.That(cameraController.ZoomSize, Is.EqualTo(10));
            for (int i = 0; i < 40; i++)
            {
                cameraController.Tilt(-120);
                cameraController.Zoom(-1);
            }
            yield return new WaitForSecondsRealtime(.95f);
            Assert.That(cameraController.Pitch, Is.EqualTo(50));
            Assert.That(cameraController.ZoomSize, Is.EqualTo(32));
            cameraController.ResetCamera();
            Assert.That(cameraController.Pitch, Is.EqualTo(initialPitch));
            Assert.That(cameraController.ZoomSize, Is.EqualTo(initialZoom));
        }

        [UnityTest]
        public IEnumerator CameraInputRespectsUiHoverAndTextFocus()
        {
            float pitch = cameraController.Pitch;
            float zoom = cameraController.ZoomSize;
            Vector2 focus = cameraController.Focus;
            var reset = GameObject.Find("Reset Camera").transform;
            Vector2 ui = RectTransformUtility.WorldToScreenPoint(null, reset.position);
            yield return ScrollCamera(ui, 120f);
            yield return PressKey(Key.Equals);
            yield return new WaitForSecondsRealtime(.15f);
            Assert.That(cameraController.Pitch, Is.EqualTo(pitch));
            Assert.That(cameraController.ZoomSize, Is.EqualTo(zoom));

            var textEntry = new GameObject("Camera test text entry", typeof(RectTransform), typeof(InputField));
            textEntry.transform.SetParent(reset.parent, false);
            var field = textEntry.GetComponent<InputField>();
            field.navigation = new Navigation { mode = Navigation.Mode.None };
            var text = new GameObject("Text", typeof(RectTransform), typeof(Text));
            text.transform.SetParent(textEntry.transform, false);
            field.textComponent = text.GetComponent<Text>();
            field.textComponent.font = reset.GetComponentInChildren<Text>().font;
            var eventSystem = UnityEngine.EventSystems.EventSystem.current;
            eventSystem.SetSelectedGameObject(textEntry);
            field.ActivateInputField();
            yield return null;
            yield return null;
            Assert.That(field.isFocused, Is.True);
            Vector2 center = new(Screen.width * .5f, Screen.height * .5f);
            yield return ScrollCamera(center, 120f);
            yield return PressKey(Key.NumpadMinus);
            yield return PressKey(Key.UpArrow);
            yield return new WaitForSecondsRealtime(.15f);
            Assert.That(cameraController.Pitch, Is.EqualTo(pitch));
            Assert.That(cameraController.ZoomSize, Is.EqualTo(zoom));
            Assert.That(cameraController.Focus, Is.EqualTo(focus));
            eventSystem.SetSelectedGameObject(null);
            Object.Destroy(textEntry);
        }

        [UnityTest]
        public IEnumerator TopDownKeepsArrowPanClickDragAndMoveUsable()
        {
            for (int i = 0; i < 20; i++) cameraController.Tilt(120);
            yield return new WaitForSecondsRealtime(.45f);
            Assert.That(cameraController.Pitch, Is.EqualTo(90));
            Assert.That(Vector3.Dot(view.transform.forward, Vector3.down), Is.EqualTo(1).Within(.0001f));

            Vector2 focus = cameraController.Focus;
            yield return PressKey(Key.UpArrow);
            Assert.That(Vector2.Distance(focus, cameraController.Focus), Is.GreaterThan(.001f));
            cameraController.Pan(Vector2.one, 100f);
            Vector2 boundary = cameraController.Focus;
            cameraController.Pan(Vector2.one, 100f);
            Assert.That(cameraController.Focus, Is.EqualTo(boundary));
            cameraController.ResetCamera();
            for (int i = 0; i < 20; i++) cameraController.Tilt(120);
            yield return new WaitForSecondsRealtime(.45f);

            var first = selection.Units[0];
            yield return Click(view.WorldToScreenPoint(first.SelectionPoint), MouseButton.Left);
            Assert.That(selection.Selected, Has.Count.EqualTo(1));
            Assert.That(selection.Selected[0], Is.SameAs(first));

            Vector2 min = new(float.MaxValue, float.MaxValue);
            Vector2 max = new(float.MinValue, float.MinValue);
            foreach (var unit in selection.Units)
            {
                Vector2 point = view.WorldToScreenPoint(unit.SelectionPoint);
                min = Vector2.Min(min, point);
                max = Vector2.Max(max, point);
            }
            yield return SetMouse(min - Vector2.one * 8f, MouseButton.Left);
            yield return SetMouse(max + Vector2.one * 8f, MouseButton.Left);
            yield return SetMouse(max + Vector2.one * 8f);
            Assert.That(selection.Selected, Has.Count.EqualTo(4));

            yield return Click(view.WorldToScreenPoint(new Vector3(12f, 0f, 0f)), MouseButton.Right);
            Assert.That(command.LastResult.MovedCount, Is.EqualTo(4));
        }

        private IEnumerator ScrollCamera(Vector2 pointerPosition, float delta)
        {
            InputSystem.QueueStateEvent(mouse, new MouseState
            {
                position = pointerPosition,
                scroll = new Vector2(0f, delta)
            });
            yield return null;
            yield return SetMouse(pointerPosition);
        }

        [UnityTest]
        public IEnumerator RightClickMovesTheSquadAroundObstacleAndRejectsBlockedGround()
        {
            Rect screen = new(0, 0, Screen.width, Screen.height);
            selection.SelectRectangle(view, screen, false);
            Assert.That(selection.Selected, Has.Count.EqualTo(4));

            Vector3 target = new(12f, 0f, 0f);
            yield return Click(view.WorldToScreenPoint(target), MouseButton.Right);
            Assert.That(command.LastResult.Status, Is.EqualTo(MoveCommandStatus.Success));
            Assert.That(command.LastResult.MovedCount, Is.EqualTo(4));
            UnitNavigation[] navigations = selection.Selected.Select(unit => unit.Navigation).ToArray();
            Vector3[] destinations = navigations.Select(navigation => navigation.Destination).ToArray();
            Assert.That(navigations.Any(navigation => navigation.Agent.path.corners.Length >= 3), Is.True,
                "At least one route should turn around the central barricade.");
            for (int i = 0; i < destinations.Length; i++)
                for (int j = 0; j < i; j++)
                    Assert.That(Vector3.Distance(destinations[i], destinations[j]), Is.GreaterThanOrEqualTo(1.34f));

            yield return Click(view.WorldToScreenPoint(new Vector3(0f, 5f, 0f)), MouseButton.Right);
            Assert.That(command.LastResult.Status, Is.EqualTo(MoveCommandStatus.InvalidDestination));
            Assert.That(command.MoveSelected(new Vector3(1000f, 0f, 1000f)).Status,
                Is.EqualTo(MoveCommandStatus.InvalidDestination));
            for (int i = 0; i < destinations.Length; i++)
                Assert.That(navigations[i].Destination, Is.EqualTo(destinations[i]));

            float deadline = Time.realtimeSinceStartup + 18f;
            while (Time.realtimeSinceStartup < deadline &&
                   navigations.Any(navigation => Vector3.Distance(navigation.transform.position, navigation.Destination) > 0.7f))
                yield return null;

            for (int i = 0; i < navigations.Length; i++)
            {
                Assert.That(navigations[i].transform.position.x, Is.GreaterThan(8f));
                Assert.That(Vector3.Distance(navigations[i].transform.position, destinations[i]), Is.LessThan(0.7f),
                    $"{navigations[i].name} did not reach its assigned slot.");
                for (int j = 0; j < i; j++)
                    Assert.That(Vector3.Distance(navigations[i].transform.position, navigations[j].transform.position),
                        Is.GreaterThan(0.85f));
            }
        }

        [UnityTest]
        public IEnumerator DisabledUnitIsRemovedFromSelectionImmediately()
        {
            SquadUnit unit = selection.Units[0];
            selection.SelectSingle(unit, false);
            Assert.That(selection.Selected, Has.Count.EqualTo(1));
            unit.gameObject.SetActive(false);
            Assert.That(selection.Selected, Is.Empty);
            Assert.That(unit.IsSelected, Is.False);
            yield return null;
        }

        private IEnumerator Click(Vector2 position, MouseButton button)
        {
            yield return SetMouse(position, button);
            yield return SetMouse(position);
        }

        private IEnumerator SetMouse(Vector2 position, MouseButton? pressed = null)
        {
            MouseState state = new() { position = position };
            if (pressed.HasValue)
                state = state.WithButton(pressed.Value);
            InputSystem.QueueStateEvent(mouse, state);
            yield return null;
            yield return null;
        }
    }
}
