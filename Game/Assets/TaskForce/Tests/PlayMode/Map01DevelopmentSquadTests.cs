using System.Collections;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace TaskForce.Rts.Tests
{
    public sealed class Map01DevelopmentSquadTests
    {
        [UnityTest]
        public IEnumerator EightMembersKeepIndependentMovementAndRestorePausedSelection()
        {
            yield return SceneManager.LoadSceneAsync("Map01");
            yield return null;
            var command = Object.FindFirstObjectByType<UnitCommand>();
            var normal = command.GetComponent<FormationPanel>();
            if (normal != null) Object.Destroy(normal);
            yield return null;

            var selection = command.GetComponent<UnitSelection>();
            var original = selection.Units[0];
            int originalCount = selection.Units.Count;
            var originalPosition = original.transform.position;
            float originalSpeed = original.Navigation.WalkSpeed;
            float originalStamina = original.Navigation.StaminaCapacity * .5f;
            original.Navigation.RestoreMovementState(new SquadMemberCheckpoint { stamina = originalStamina }, 0);
            var panel = command.OpenDevelopmentRoster();
            var roles = DevelopmentRoleCatalog.Roles.Select(role => role.Id).Append(MatchCoreRules.DefaultRoleId).ToArray();
            Assert.That(roles, Has.Length.EqualTo(8));
            foreach (var role in roles)
                Assert.That(panel.Roster.Add(role), Is.EqualTo(FormationIssue.None), role);
            Assert.That(panel.TryStartTraining(), Is.True);

            var squad = command.DevelopmentTrainingUnits.ToArray();
            Assert.That(squad.Select(unit => unit.DeploymentMember.RoleId), Is.EqualTo(roles));
            Assert.That(squad.Select(unit => unit.UnitId).Distinct().Count(), Is.EqualTo(8));
            Assert.That(squad.Select(unit => unit.transform.position).Distinct().Count(), Is.EqualTo(8));
            foreach (var unit in squad)
            {
                Assert.That(unit.Navigation.IsReady, Is.True, unit.UnitId);
                Assert.That(unit.Navigation.CheckpointStamina, Is.EqualTo(unit.Navigation.StaminaCapacity), unit.UnitId);
                Assert.That(unit.Inventory, Is.SameAs(panel.Roster.StateFor(unit.DeploymentMember).Inventory));
            }
            Assert.That(command.ActiveEncounter, Is.Null);
            Assert.That(command.PlayerSaves, Is.Null);

            var runner = squad[^1];
            panel.SelectRosterMember(runner.DeploymentMember);
            Assert.That(selection.Selected, Is.EqualTo(new[] { runner }));
            Assert.That(panel.Roster.Selected.Member, Is.SameAs(runner.DeploymentMember));
            var camera = Object.FindFirstObjectByType<RtsCameraController>();
            Assert.That(Vector2.Distance(camera.Focus, MapRoute.Flat(runner.transform.position)), Is.LessThan(.1f));

            selection.SelectSingle(squad[0], toggle: true);
            Assert.That(selection.Selected, Is.EqualTo(new[] { runner, squad[0] }));
            panel.SelectRosterMember(runner.DeploymentMember);
            command.ToggleDevelopmentSprint();
            command.SelectDevelopmentSquad();
            Assert.That(selection.Selected, Is.EqualTo(squad));

            var origin = squad.Select(unit => unit.transform.position).ToArray();
            Assert.That(command.MoveSelected(originalPosition + Vector3.forward * 30).MovedCount, Is.EqualTo(8));
            var destinations = squad.Select(unit => unit.Navigation.Destination).ToArray();
            Assert.That(destinations.Distinct().Count(), Is.EqualTo(8));
            float deadline = Time.unscaledTime + 4;
            while (Time.unscaledTime < deadline && squad.Where((unit, index) =>
                Vector3.Distance(unit.transform.position, origin[index]) < .1f).Any())
                yield return null;
            for (int i = 0; i < squad.Length; i++)
                Assert.That(Vector3.Distance(squad[i].transform.position, origin[i]), Is.GreaterThanOrEqualTo(.1f), roles[i]);
            Assert.That(runner.Navigation.CheckpointStamina, Is.LessThan(runner.Navigation.StaminaCapacity));
            Assert.That(squad[0].Navigation.CheckpointStamina, Is.EqualTo(squad[0].Navigation.StaminaCapacity));

            command.SetDevelopmentTrainingPaused(true);
            var positions = squad.Select(unit => unit.transform.position).ToArray();
            float stamina = runner.Navigation.CheckpointStamina;
            Assert.That(command.MoveSelected(originalPosition).MovedCount, Is.Zero);
            Assert.That(panel.SaveSessionCheckpoint(), Is.True);
            yield return null;
            Assert.That(squad.Select(unit => unit.transform.position), Is.EqualTo(positions));
            Assert.That(runner.Navigation.CheckpointStamina, Is.EqualTo(stamina));

            Assert.That(panel.LoadSessionCheckpoint(), Is.True);
            Assert.That(command.DevelopmentTrainingPaused, Is.True);
            squad = command.DevelopmentTrainingUnits.ToArray();
            Assert.That(selection.Selected, Is.EqualTo(squad));
            Assert.That(squad.Select(unit => unit.Navigation.Destination), Is.EqualTo(destinations));
            for (int i = 0; i < squad.Length; i++)
                Assert.That(Vector3.Distance(squad[i].transform.position, positions[i]), Is.LessThan(.35f), roles[i]);
            Assert.That(squad[^1].Navigation.CheckpointStamina, Is.EqualTo(stamina).Within(.001f));
            Assert.That(squad[^1].Navigation.SprintRequested, Is.True);
            Assert.That(Vector2.Distance(camera.Focus, MapRoute.Flat(squad[0].transform.position)), Is.LessThan(.1f));

            command.EndDevelopmentTraining();
            Assert.That(selection.Units.Count, Is.EqualTo(originalCount));
            Assert.That(Vector3.Distance(original.transform.position, originalPosition), Is.LessThan(.01f));
            Assert.That(original.Navigation.CheckpointStamina, Is.EqualTo(originalStamina));
            Assert.That(original.Navigation.WalkSpeed, Is.EqualTo(originalSpeed));
            Object.Destroy(panel);
            yield return null;
        }
    }
}
