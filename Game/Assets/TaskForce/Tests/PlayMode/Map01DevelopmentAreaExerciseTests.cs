using System.Collections;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace TaskForce.Rts.Tests
{
    public sealed class Map01DevelopmentAreaExerciseTests
    {
        [UnityTest]
        public IEnumerator SelectedMarkersReceivePhaseAndTimedStormWithoutLeavingTraining()
        {
            yield return SceneManager.LoadSceneAsync("Map01");
            yield return null;
            var command = Object.FindFirstObjectByType<UnitCommand>();
            var normal = command.GetComponent<FormationPanel>();
            if (normal != null) Object.Destroy(normal);
            yield return null;

            var panel = command.OpenDevelopmentRoster();
            Assert.That(panel.Roster.Add("infiltration-specialist"), Is.EqualTo(FormationIssue.None));
            var scout = panel.Roster.Selected;
            Assert.That(scout.Invest(GrowthSkill.W), Is.EqualTo(InvestmentResult.Applied));
            Assert.That(panel.Roster.Add("advanced-weapons-specialist"), Is.EqualTo(FormationIssue.None));
            var specialist = panel.Roster.Selected;
            specialist.Progression.AwardExperience(3000);
            Assert.That(specialist.Invest(GrowthSkill.R), Is.EqualTo(InvestmentResult.Applied));
            Assert.That(panel.TryStartTraining(), Is.True);

            command.SelectDevelopmentMember(scout.Member);
            var origin = command.DevelopmentTrainingUnits[0].transform.position;
            Register(command, origin);
            Register(command, origin);
            Register(command, origin);
            var phase = command.DevelopmentBioMarkers[0];
            var storm = command.DevelopmentBioMarkers[1];
            var untouched = command.DevelopmentBioMarkers[2];
            Assert.That(command.BeginDevelopmentSupport(GrowthSkill.W), Is.True);
            Assert.That(command.ConfirmDevelopmentSupport(origin), Is.False);
            Assert.That(scout.Energy, Is.EqualTo(scout.MaximumEnergy));
            Assert.That(command.CancelDevelopmentSupport(), Is.True);

            Assert.That(command.SelectDevelopmentBioMarker(phase.Id, true), Is.True);
            Assert.That(command.ReadDevelopmentSkillInput(false, false, GrowthSkill.W), Is.True);
            Assert.That(command.ConfirmDevelopmentSupport(origin + Vector3.forward * 301), Is.False);
            Assert.That(command.ConfirmDevelopmentSupport(origin), Is.True);
            Assert.That(command.ConfirmDevelopmentSupport(origin), Is.False);
            Assert.That(phase.Health, Is.EqualTo(4000));
            Assert.That(phase.ActionLockRemaining, Is.EqualTo(2));
            Assert.That(scout.Energy, Is.EqualTo(scout.MaximumEnergy - 40));
            Assert.That(scout.ReadSkill(GrowthSkill.W).Cooldown, Is.EqualTo(30));
            Assert.That(storm.Health, Is.EqualTo(5000));

            command.SelectDevelopmentMember(specialist.Member);
            Assert.That(command.SelectDevelopmentBioMarker(phase.Id, false), Is.True);
            Assert.That(command.SelectDevelopmentBioMarker(storm.Id, true), Is.True);
            yield return null;
            Assert.That(command.ReadDevelopmentSkillInput(false, false, GrowthSkill.R), Is.True);
            Assert.That(command.ConfirmDevelopmentSupport(origin), Is.True);
            Assert.That(specialist.Energy, Is.EqualTo(specialist.MaximumEnergy - 100));
            Assert.That(specialist.ReadSkill(GrowthSkill.R).Cooldown, Is.EqualTo(180));
            Assert.That(storm.Health, Is.EqualTo(5000));
            panel.Roster.Advance(1.25);
            Assert.That(storm.Health, Is.EqualTo(3000));
            Assert.That(storm.StormTicksLeft, Is.EqualTo(2));
            Assert.That(phase.ActionLockRemaining, Is.GreaterThan(0));
            Assert.That(panel.SaveSessionCheckpoint(), Is.True);

            Time.timeScale = 0;
            yield return null;
            Assert.That(storm.Health, Is.EqualTo(3000));
            Time.timeScale = 1;
            panel.Roster.Advance(2);
            Assert.That(storm.Health, Is.Zero);
            Assert.That(panel.LoadSessionCheckpoint(), Is.True);
            storm = command.DevelopmentBioMarkers[1];
            Assert.That(storm.Health, Is.EqualTo(3000));
            Assert.That(storm.StormTicksLeft, Is.EqualTo(2));
            Assert.That(command.DevelopmentBioMarkers[0].ActionLockRemaining, Is.GreaterThan(0));
            Assert.That(command.DevelopmentSkillMember.ReadSkill(GrowthSkill.R).Cooldown, Is.GreaterThan(177));
            panel.Roster.Advance(.74);
            Assert.That(storm.Health, Is.EqualTo(3000));
            panel.Roster.Advance(.02);
            Assert.That(storm.Health, Is.EqualTo(1000));
            Assert.That(command.DevelopmentBioMarkers[0].ActionLockRemaining, Is.Zero);
            panel.Roster.Advance(1);
            Assert.That(storm.Health, Is.Zero);
            Assert.That(storm.StormRemaining, Is.Zero);
            Assert.That(command.DevelopmentBioMarkers[2].Id, Is.EqualTo(untouched.Id));
            Assert.That(command.DevelopmentBioMarkers[2].Health, Is.EqualTo(5000));
            Assert.That(command.ActiveEncounter, Is.Null);

            Object.Destroy(panel);
            yield return null;
        }

        private static void Register(UnitCommand command, Vector3 point)
        {
            Assert.That(command.BeginDevelopmentBioMarker(1), Is.True);
            Assert.That(command.ConfirmDevelopmentBioMarker(point), Is.True);
        }
    }
}
