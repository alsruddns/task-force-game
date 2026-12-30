using System.Collections;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace TaskForce.Rts.Tests
{
    public sealed class Map01DevelopmentResourceExerciseTests
    {
        [UnityTest]
        public IEnumerator NeutralResourceExerciseUsesChargesAndRestoresTheRunningTimer()
        {
            yield return SceneManager.LoadSceneAsync("Map01");
            yield return null;
            var command = Object.FindFirstObjectByType<UnitCommand>();
            var normal = command.GetComponent<FormationPanel>();
            if (normal != null) Object.Destroy(normal);
            yield return null;

            var panel = command.OpenDevelopmentRoster();
            Assert.That(panel.Roster.Add(DevelopmentRoleCatalog.LogisticsRoleId), Is.EqualTo(FormationIssue.None));
            var other = panel.Roster.Selected;
            Assert.That(panel.Roster.Add(DevelopmentDemolition.RoleId), Is.EqualTo(FormationIssue.None));
            var member = panel.Roster.Selected;
            int id = member.Member.Id;
            member.Progression.AwardExperience(100000);
            Assert.That(member.Invest(GrowthSkill.W), Is.EqualTo(InvestmentResult.Applied));
            Assert.That(panel.TryStartTraining(), Is.True);

            command.SelectDevelopmentMember(other.Member);
            Assert.That(other.ResourceExerciseStatus, Is.Null);
            Assert.That(panel.UseTrainingResourceExercise(), Is.EqualTo(SkillResult.Unsupported));
            yield return null;

            command.SelectDevelopmentMember(member.Member);
            double health = member.Health;
            var initial = member.ResourceExerciseStatus.Value;
            Assert.That((initial.Charges, initial.Maximum, initial.EnergyCost, initial.Recharge),
                Is.EqualTo((2, 2, 40, 60d)));
            Assert.That(member.UseSkill(GrowthSkill.W), Is.EqualTo(SkillResult.Unsupported));
            double energy = member.Energy;
            Assert.That(panel.UseTrainingResourceExercise(), Is.EqualTo(SkillResult.Applied));
            Assert.That(panel.UseTrainingResourceExercise(), Is.EqualTo(SkillResult.Blocked));
            Assert.That(member.Energy, Is.EqualTo(energy - 40));
            Assert.That(member.Health, Is.EqualTo(health));
            Assert.That(member.ResourceExerciseStatus.Value.Remaining, Is.EqualTo(60).Within(.001));
            yield return null;

            Assert.That(panel.UseTrainingResourceExercise(), Is.EqualTo(SkillResult.Applied));
            Assert.That(member.ResourceExerciseStatus.Value.Charges, Is.Zero);
            Assert.That(member.ResourceExerciseStatus.Value.Block, Is.EqualTo(SkillResult.Cooldown));
            Assert.That(member.Invest(GrowthSkill.Training), Is.EqualTo(InvestmentResult.Applied));
            Assert.That(member.Invest(GrowthSkill.Training), Is.EqualTo(InvestmentResult.Applied));
            var pending = member.ResourceExerciseStatus.Value;
            Assert.That(pending.Recharge, Is.EqualTo(45));
            Assert.That(pending.Remaining, Is.GreaterThan(45));

            command.SetDevelopmentTrainingPaused(true);
            Assert.That(panel.SaveSessionCheckpoint(), Is.True);
            energy = member.Energy;
            yield return null;
            Assert.That(panel.UseTrainingResourceExercise(), Is.EqualTo(SkillResult.Blocked));
            Assert.That(panel.LoadSessionCheckpoint(), Is.True);
            member = panel.Roster.StateFor(panel.Roster.Formation.Members.Single(row => row.Id == id));
            Assert.That(command.DevelopmentTrainingPaused, Is.True);
            Assert.That(member.ResourceExerciseStatus.Value, Is.EqualTo(pending));
            Assert.That(member.Energy, Is.EqualTo(energy));

            command.SetDevelopmentTrainingPaused(false);
            panel.Roster.Advance(pending.Remaining - .25);
            Assert.That(member.ResourceExerciseStatus.Value.Charges, Is.Zero);
            panel.Roster.Advance(.2501);
            Assert.That(member.ResourceExerciseStatus.Value.Charges, Is.EqualTo(1));
            Assert.That(member.ResourceExerciseStatus.Value.Remaining, Is.EqualTo(45).Within(.001));
            member.ApplyWeatherExposure(0, member.Energy);
            Assert.That(panel.UseTrainingResourceExercise(), Is.EqualTo(SkillResult.Energy));
            Assert.That(member.ResourceExerciseStatus.Value.Charges, Is.EqualTo(1));
            Assert.That(member.Energy, Is.Zero);
            Assert.That(member.Health, Is.EqualTo(health));
            Assert.That(command.ActiveEncounter, Is.Null);

            Object.Destroy(panel);
            yield return null;
        }
    }
}
