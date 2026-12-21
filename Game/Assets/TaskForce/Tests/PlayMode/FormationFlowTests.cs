using System.Collections;
using NUnit.Framework;
using TaskForce.Rts;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UI;

namespace TaskForce.Tests.PlayMode
{
    public sealed class FormationFlowTests
    {
        [UnityTest]
        public IEnumerator MenuBlocksWorldInputAndDeploysTheSelectedRosterIntoCombat()
        {
            var backgroundBehavior = InputSystem.settings.backgroundBehavior;
            var editorBehavior = InputSystem.settings.editorInputBehaviorInPlayMode;
            InputSystem.settings.backgroundBehavior = InputSettings.BackgroundBehavior.IgnoreFocus;
            InputSystem.settings.editorInputBehaviorInPlayMode =
                InputSettings.EditorInputBehaviorInPlayMode.AllDeviceInputAlwaysGoesToGameView;
            var keyboard = InputSystem.AddDevice<Keyboard>();
            var mouse = InputSystem.AddDevice<Mouse>();
            try
            {
                yield return SceneManager.LoadSceneAsync("Phase1Rts");
                yield return null;
                var command = Object.FindFirstObjectByType<UnitCommand>();
                var selection = Object.FindFirstObjectByType<UnitSelection>();
                var camera = Object.FindFirstObjectByType<RtsCameraController>();
                var start = FindButton("Start combat");
                Assert.That(start.interactable, Is.False);
                Assert.That(command.GetComponent<Encounter>(), Is.Null);
                Canvas.ForceUpdateCanvases();
                var backdrop = GameObject.Find("Backdrop").GetComponent<RectTransform>();
                Assert.That(RectTransformUtility.RectangleContainsScreenPoint(backdrop, new Vector2(1, 1)), Is.True);

                var field = GameObject.Find("Team Name").GetComponent<InputField>();
                field.Select();
                field.ActivateInputField();
                yield return null;
                var focus = camera.Focus;
                Vector2 unitScreenPoint = camera.ViewCamera.WorldToScreenPoint(selection.Units[0].SelectionPoint);
                InputSystem.QueueStateEvent(keyboard, new KeyboardState(Key.UpArrow, Key.H));
                InputSystem.QueueStateEvent(mouse, new MouseState { position = unitScreenPoint }.WithButton(MouseButton.Left));
                yield return null;
                InputSystem.QueueStateEvent(keyboard, new KeyboardState());
                InputSystem.QueueStateEvent(mouse, new MouseState { position = unitScreenPoint });
                yield return null;
                Assert.That(camera.Focus, Is.EqualTo(focus));
                Assert.That(selection.Selected, Is.Empty);

                field.text = "Checkpoint";
                FindButton("Add Rifleman (3 max)").onClick.Invoke();
                FindButton("Add Medic (2 max)").onClick.Invoke();
                FindButton("Leader 2").onClick.Invoke();
                Assert.That(start.interactable, Is.True);
                FindButton("Remove 2").onClick.Invoke();
                Assert.That(start.interactable, Is.False);
                FindButton("Add Medic (2 max)").onClick.Invoke();
                FindButton("Leader 2").onClick.Invoke();
                start.onClick.Invoke();
                yield return null;

                Assert.That(command.TeamName, Is.EqualTo("Checkpoint"));
                Assert.That(selection.Units, Has.Count.EqualTo(2));
                Assert.That(selection.Units[0].DisplayRank, Is.EqualTo(Rank.Enlisted));
                var leader = selection.Units[1];
                Assert.That(leader.IsLeader, Is.True);
                Assert.That(leader.DeploymentMember.RoleId, Is.EqualTo("medic"));
                Assert.That(leader.DeploymentMember.BaseRank, Is.EqualTo(Rank.Unspecified));
                Assert.That(leader.DisplayRank, Is.EqualTo(Rank.Officer));
                Assert.That(leader.Navigation.IsReady, Is.True);

                selection.SelectSingle(leader, false);
                Assert.That(command.MoveSelected(new Vector3(-15, 0, -6)).Status, Is.EqualTo(MoveCommandStatus.Success));
                var enemy = command.GetComponent<Encounter>().Spawn(leader.transform.position + Vector3.right * 2);
                command.Issue(Order.Attack, enemy);
                yield return null;
                Assert.That(enemy.Health, Is.LessThan(enemy.Maximum));
            }
            finally
            {
                InputSystem.RemoveDevice(keyboard);
                InputSystem.RemoveDevice(mouse);
                InputSystem.settings.backgroundBehavior = backgroundBehavior;
                InputSystem.settings.editorInputBehaviorInPlayMode = editorBehavior;
            }
        }

        private static Button FindButton(string name) => GameObject.Find(name).GetComponent<Button>();
    }
}
