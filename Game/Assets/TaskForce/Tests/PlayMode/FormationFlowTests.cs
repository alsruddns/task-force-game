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
                Assert.That(selection.Units[0].GetComponent<Combatant>().AttackRange, Is.EqualTo(25));
                Assert.That(leader.GetComponent<Combatant>().AttackRange, Is.EqualTo(7));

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

        [UnityTest]
        public IEnumerator NearbyLivingMembersShareEachEnemyLifeAndFarMembersReceiveNothing()
        {
            yield return SceneManager.LoadSceneAsync("Phase1Rts");
            yield return null;
            GameObject.Find("Team Name").GetComponent<InputField>().text = "Growth";
            FindButton("Add Rifleman (3 max)").onClick.Invoke();
            FindButton("Add Medic (2 max)").onClick.Invoke();
            FindButton("Leader 1").onClick.Invoke();
            FindButton("Start combat").onClick.Invoke();
            yield return null;

            var command = Object.FindFirstObjectByType<UnitCommand>();
            var selection = Object.FindFirstObjectByType<UnitSelection>();
            var encounter = command.GetComponent<Encounter>();
            var rifle = selection.Units[0];
            var medic = selection.Units[1];
            var origin = rifle.transform.position + Vector3.right * 2;
            int reward = encounter.Config.infected.experienceReward;

            selection.SelectSingle(rifle, false);
            var enemy = encounter.Spawn(origin);
            command.Issue(Order.Attack, enemy);
            float deadline = Time.realtimeSinceStartup + 6;
            while (enemy.Alive && Time.realtimeSinceStartup < deadline)
                yield return null;
            Assert.That(enemy.Alive, Is.False, "The attack order should defeat the infected.");
            Assert.That(rifle.Progression.Experience + medic.Progression.Experience, Is.EqualTo(reward));
            Assert.That(medic.Progression.Experience, Is.Positive, "An ally who did not attack still shares XP.");
            var summary = GameObject.Find("Selected Unit Summary").GetComponent<Text>();
            Assert.That(summary.text, Does.Contain(rifle.DeploymentMember.RoleLabel).And.Contain($"Lv {rifle.Progression.Level}"));
            FindButton("Unit Details Button").onClick.Invoke();
            var hud = GameObject.Find("Selected Unit Progression").GetComponent<Text>();
            Assert.That(hud.text, Does.Contain(rifle.name).And.Contain($"XP {rifle.Progression.Experience}/"));
            selection.SelectSingle(medic, false);
            Assert.That(hud.text, Does.Contain(medic.name).And.Contain($"XP {medic.Progression.Experience}/"));

            int medicXp = medic.Progression.Experience;
            Assert.That(medic.Navigation.Agent.Warp(new Vector3(27, 0, -20)), Is.True);
            Assert.That(rifle.Navigation.Agent.Warp(new Vector3(-27, 0, -20)), Is.True);
            var reused = encounter.Spawn(new Vector3(-25, 0, -20));
            Assert.That(reused, Is.SameAs(enemy));
            // Extend weapon range only for this test so an out-of-radius ally can deliver the killing hit.
            var stats = encounter.Config.soldier;
            float previousRange = stats.range;
            int previousDamage = stats.damage;
            try
            {
                stats.range = 60;
                stats.damage = int.MaxValue;
                command.Issue(Order.Attack, reused);
                deadline = Time.realtimeSinceStartup + 3;
                while (reused.Alive && Time.realtimeSinceStartup < deadline)
                    yield return null;
                Assert.That(reused.Alive, Is.False, "The distant medic should defeat the pooled enemy.");
            }
            finally
            {
                stats.range = previousRange;
                stats.damage = previousDamage;
            }
            int rifleXp = rifle.Progression.Experience;
            Assert.That(rifleXp, Is.EqualTo(reward - medicXp + reward));
            Assert.That(medic.Progression.Experience, Is.EqualTo(medicXp));
            reused.Damage(int.MaxValue);
            Assert.That(rifle.Progression.Experience, Is.EqualTo(rifleXp));

            rifle.GetComponent<Combatant>().Damage(int.MaxValue);
            var unclaimed = encounter.Spawn(new Vector3(-25, 0, -20));
            Assert.That(unclaimed, Is.SameAs(enemy));
            unclaimed.Damage(int.MaxValue);
            Assert.That(rifle.Progression.Experience, Is.EqualTo(rifleXp));
            Assert.That(medic.Progression.Experience, Is.EqualTo(medicXp));
        }

        private static Button FindButton(string name) => GameObject.Find(name).GetComponent<Button>();
    }
}
