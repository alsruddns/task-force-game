using System.Collections;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace TaskForce.Rts.Tests
{
    public sealed class Map01DevelopmentTrainingTests
    {
        [UnityTest]
        public IEnumerator Qa16UsesMapSpawnMovementAndTheSameRosterInstances()
        {
            yield return SceneManager.LoadSceneAsync("Map01");
            yield return null;
            var command = Object.FindFirstObjectByType<UnitCommand>();
            var normal = command.GetComponent<FormationPanel>();
            if (normal != null) Object.Destroy(normal);
            yield return null;

            var initial = command.SquadMembers.Count;
            var panel = command.OpenDevelopmentRoster();
            var roster = panel.Roster;
            Assert.That(roster.Add("bio-enhanced-operative"), Is.EqualTo(FormationIssue.None));
            var bio = roster.Selected;
            bio.Progression.AwardExperience(100);
            Assert.That(bio.Invest(GrowthSkill.Q), Is.EqualTo(InvestmentResult.Applied));
            Assert.That(roster.Add(DevelopmentRoleCatalog.LogisticsRoleId), Is.EqualTo(FormationIssue.None));
            Assert.That(panel.TryStartTraining(), Is.True);
            Assert.That(command.SquadMembers.Count, Is.EqualTo(2));

            var unit = command.DevelopmentTrainingUnits[0];
            Assert.That(unit.Navigation.IsReady, Is.True);
            Assert.That(unit.GetComponent<Combatant>(), Is.Null);
            Assert.That(command.ActiveEncounter, Is.Null);
            Assert.That(command.AcceptsWorldInput, Is.False);
            Assert.That(command.PlayerSaves, Is.Null);
            Assert.That(unit.Progression, Is.SameAs(bio.Progression));
            Assert.That(unit.Inventory, Is.SameAs(bio.Inventory));
            Assert.That(bio.Health, Is.EqualTo(400));
            Assert.That(unit.Navigation.StaminaCapacity, Is.EqualTo(bio.StaminaCapacity));

            command.SelectDevelopmentMember(bio.Member);
            Assert.That(roster.Selected, Is.SameAs(bio));
            var select = command.GetComponent<UnitSelection>();
            Assert.That(select.Selected[0], Is.SameAs(unit));
            var camera = Object.FindFirstObjectByType<RtsCameraController>();
            Assert.That(Vector2.Distance(camera.Focus, MapRoute.Flat(unit.transform.position)), Is.LessThan(.1f));
            var origin = unit.transform.position;
            Assert.That(unit.Navigation.TrySpawnPosition(origin + Vector3.forward * 10, 5, out var destination), Is.True);
            Assert.That(command.MoveSelected(destination).MovedCount, Is.EqualTo(1));
            command.ToggleDevelopmentSprint();
            float deadline = Time.unscaledTime + 3;
            while (Time.unscaledTime < deadline && Vector3.Distance(unit.transform.position, origin) < 1)
                yield return null;
            Assert.That(Vector3.Distance(unit.transform.position, origin), Is.GreaterThanOrEqualTo(1));

            Assert.That(bio.Stamina, Is.LessThan(bio.StaminaCapacity));

            command.EndDevelopmentTraining();
            Assert.That(command.DevelopmentTrainingActive, Is.False);
            Assert.That(command.SquadMembers.Count, Is.EqualTo(initial));
            Assert.That(bio.Progression.SkillRank(GrowthSkill.Q), Is.EqualTo(1));
            Object.Destroy(panel);
            yield return null;
        }
    }
}
