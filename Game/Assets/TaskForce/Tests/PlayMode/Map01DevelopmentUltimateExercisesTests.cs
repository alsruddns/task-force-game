using System.Collections;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace TaskForce.Rts.Tests
{
    public sealed class Map01DevelopmentUltimateExercisesTests
    {
        [UnityTest]
        public IEnumerator NeutralMarkersPreserveBurnChargesAndTimedLossAcrossCheckpoint()
        {
            yield return SceneManager.LoadSceneAsync("Map01");
            yield return null;
            var command = Object.FindFirstObjectByType<UnitCommand>();
            var normal = command.GetComponent<FormationPanel>();
            if (normal != null) Object.Destroy(normal);
            yield return null;

            var panel = command.OpenDevelopmentRoster();
            Assert.That(panel.Roster.Add("pyro-specialist"), Is.EqualTo(FormationIssue.None));
            var pyro = panel.Roster.Selected;
            pyro.Progression.AwardExperience(3000);
            Assert.That(pyro.Invest(GrowthSkill.R), Is.EqualTo(InvestmentResult.Applied));
            Assert.That(pyro.ReadSkill(GrowthSkill.R).Block, Is.EqualTo(SkillResult.Locked));
            Assert.That(pyro.Invest(GrowthSkill.Q), Is.EqualTo(InvestmentResult.Applied));

            Assert.That(panel.Roster.Add("infiltration-specialist"), Is.EqualTo(FormationIssue.None));
            var infiltration = panel.Roster.Selected;
            infiltration.Progression.AwardExperience(3000);
            Assert.That(infiltration.Invest(GrowthSkill.R), Is.EqualTo(InvestmentResult.Applied));
            Assert.That(infiltration.Invest(GrowthSkill.W), Is.EqualTo(InvestmentResult.Applied));
            Assert.That(panel.TryStartTraining(), Is.True);

            command.SelectDevelopmentMember(pyro.Member);
            var unit = command.DevelopmentTrainingUnits[0].transform;
            var forward = Vector3.ProjectOnPlane(unit.forward, Vector3.up).normalized;
            var front = Register(command, unit.position + forward * .25f);
            var behind = Register(command, unit.position - forward * .25f);
            Assert.That(command.UseDevelopmentPyroExercise(), Is.EqualTo(SkillResult.NoBenefit));
            Assert.That(pyro.PyroExerciseCharges, Is.EqualTo(2));
            Assert.That(command.SelectDevelopmentBioMarker(front.Id, true), Is.True);
            Assert.That(command.SelectDevelopmentBioMarker(behind.Id, true), Is.True);
            Assert.That(command.ReadDevelopmentSkillInput(false, false, GrowthSkill.R), Is.True);
            Assert.That(front.Health, Is.EqualTo(4000));
            Assert.That(front.BurnStatus.Stacks, Is.EqualTo(9));
            Assert.That(behind.Health, Is.EqualTo(5000));
            Assert.That(command.UseDevelopmentPyroExercise(), Is.EqualTo(SkillResult.Applied));
            Assert.That(command.UseDevelopmentPyroExercise(), Is.EqualTo(SkillResult.Cooldown));
            Assert.That(front.Health, Is.EqualTo(3000));
            Assert.That(front.BurnStatus.Stacks, Is.EqualTo(9));
            Assert.That(pyro.Energy, Is.EqualTo(pyro.MaximumEnergy - 120));
            Assert.That(command.SelectDevelopmentBioMarker(front.Id, false), Is.True);
            Assert.That(command.SelectDevelopmentBioMarker(behind.Id, false), Is.True);

            command.SelectDevelopmentMember(infiltration.Member);
            var origin = command.DevelopmentTrainingUnits[1].transform.position;
            var sustained = Register(command, origin, sustained: true);
            Assert.That(command.SelectDevelopmentBioMarker(sustained.Id, true), Is.True);
            Assert.That(command.BeginDevelopmentSupport(GrowthSkill.R), Is.True);
            Assert.That(command.ConfirmDevelopmentSupport(origin + Vector3.forward * 601), Is.False);
            Assert.That(command.CancelDevelopmentSupport(), Is.True);
            Assert.That(infiltration.Energy, Is.EqualTo(infiltration.MaximumEnergy));
            yield return null;
            Assert.That(command.ReadDevelopmentSkillInput(false, false, GrowthSkill.R), Is.True);
            Assert.That(command.ConfirmDevelopmentSupport(origin), Is.True);
            Assert.That(command.ConfirmDevelopmentSupport(origin), Is.False);
            Assert.That(sustained.Health, Is.EqualTo(sustained.MaximumHealth - 5000));
            Assert.That(sustained.StormTicksLeft, Is.EqualTo(5));
            Assert.That(infiltration.Energy, Is.EqualTo(infiltration.MaximumEnergy - 120));
            Assert.That(infiltration.ReadSkill(GrowthSkill.R).Cooldown, Is.EqualTo(300));
            Assert.That(infiltration.ReadSkill(GrowthSkill.W).Block, Is.EqualTo(SkillResult.None));
            panel.Roster.Advance(1.25);
            Assert.That(sustained.Health, Is.EqualTo(sustained.MaximumHealth - 6000));
            Assert.That(front.Health, Is.EqualTo(2820));
            Assert.That(panel.SaveSessionCheckpoint(), Is.True);

            try
            {
                Time.timeScale = 0;
                yield return null;
                Assert.That(sustained.StormTicksLeft, Is.EqualTo(4));
                Assert.That(front.Health, Is.EqualTo(2820));
            }
            finally { Time.timeScale = 1; }

            panel.Roster.Advance(4);
            Assert.That(sustained.Health, Is.EqualTo(sustained.MaximumHealth - 10000));
            Assert.That(panel.LoadSessionCheckpoint(), Is.True);
            front = command.DevelopmentBioMarkers[0];
            sustained = command.DevelopmentBioMarkers[2];
            Assert.That(command.DevelopmentBioMarkerSelected(sustained.Id), Is.True);
            Assert.That(sustained.StormTicksLeft, Is.EqualTo(4));
            Assert.That(front.Health, Is.EqualTo(2820));
            Assert.That(front.BurnStatus.Stacks, Is.EqualTo(9));
            panel.Roster.Advance(4);
            Assert.That(sustained.Health, Is.EqualTo(sustained.MaximumHealth - 10000));
            Assert.That(sustained.StormRemaining, Is.Zero);
            Assert.That(front.Health, Is.EqualTo(2100));
            command.SelectDevelopmentMember(command.DevelopmentTrainingUnits[0].DeploymentMember);
            pyro = command.DevelopmentSkillMember;
            Assert.That(pyro.PyroExerciseCharges, Is.Zero);
            panel.Roster.Advance(pyro.PyroExerciseRemaining + .01);
            Assert.That(pyro.PyroExerciseCharges, Is.EqualTo(1));
            Assert.That(front.BurnStatus.Stacks, Is.Zero);
            panel.Roster.Advance(60);
            Assert.That(pyro.PyroExerciseCharges, Is.EqualTo(2));
            Assert.That(command.ActiveEncounter, Is.Null);

            Object.Destroy(panel);
            yield return null;
        }

        private static DevelopmentBioMarker Register(UnitCommand command, Vector3 point, bool sustained = false)
        {
            Assert.That(command.BeginDevelopmentBioMarker(1, sustained), Is.True);
            Assert.That(command.ConfirmDevelopmentBioMarker(point), Is.True);
            return command.DevelopmentBioMarkers[command.DevelopmentBioMarkers.Count - 1];
        }
    }
}
