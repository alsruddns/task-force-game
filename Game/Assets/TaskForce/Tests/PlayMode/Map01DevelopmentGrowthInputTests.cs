using System.Collections;
using NUnit.Framework;
using UnityEngine;

using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace TaskForce.Rts.Tests
{
    public sealed class Map01DevelopmentGrowthInputTests
    {
        [UnityTest]
        public IEnumerator PauseClosesSkillInvestmentAndResumeDoesNotSpendPointsOnRegularInput()
        {
            yield return SceneManager.LoadSceneAsync("Map01");
            yield return null;
            var command = Object.FindFirstObjectByType<UnitCommand>();
            var normal = command.GetComponent<FormationPanel>();
            if (normal != null) Object.Destroy(normal);
            yield return null;

            var panel = command.OpenDevelopmentRoster();
            try
            {
                Assert.That(panel.Roster.Add(DevelopmentRoleCatalog.LogisticsRoleId), Is.EqualTo(FormationIssue.None));
                Assert.That(panel.TryStartTraining(), Is.True);
                var member = command.DevelopmentSkillMember;
                long points = member.Progression.SkillPoints;
                Assert.That(points, Is.GreaterThan(0));
                Assert.That(command.ReadDevelopmentSkillInput(true, false, null), Is.True);
                Assert.That(panel.InvestmentOpen, Is.True);

                command.SetDevelopmentTrainingPaused(true);
                Assert.That(panel.InvestmentOpen, Is.False);
                Assert.That(command.ReadDevelopmentSkillInput(false, false, GrowthSkill.Q), Is.False);
                command.SetDevelopmentTrainingPaused(false);
                yield return null;

                Assert.That(command.ReadDevelopmentSkillInput(false, false, GrowthSkill.Q), Is.True);
                Assert.That(member.Progression.SkillPoints, Is.EqualTo(points));
                Assert.That(member.Progression.SkillRank(GrowthSkill.Q), Is.Zero);

                yield return null;
                Assert.That(command.ReadDevelopmentSkillInput(true, false, null), Is.True);
                Assert.That(panel.InvestmentOpen, Is.True);
                yield return null;
                Assert.That(command.ReadDevelopmentSkillInput(false, false, GrowthSkill.Q), Is.True);
                Assert.That(member.Progression.SkillPoints, Is.EqualTo(points - 1));
                Assert.That(member.Progression.SkillRank(GrowthSkill.Q), Is.EqualTo(1));
            }
            finally
            {
                command.EndDevelopmentTraining();
                Object.Destroy(panel);
            }
        }

        [UnityTest]
        public IEnumerator EnteredTrainingXpAndInvestmentsStayWithTheSelectedMember()
        {
            yield return SceneManager.LoadSceneAsync("Map01");
            yield return null;
            var command = Object.FindFirstObjectByType<UnitCommand>();
            var normal = command.GetComponent<FormationPanel>();
            if (normal != null) Object.Destroy(normal);
            yield return null;

            var panel = command.OpenDevelopmentRoster();
            Assert.That(panel.Roster.Roles.Count, Is.EqualTo(16));
            Assert.That(panel.Roster.Add(DevelopmentRoleCatalog.LogisticsRoleId), Is.EqualTo(FormationIssue.None));
            var logistics = panel.Roster.Selected;
            Assert.That(panel.Roster.Add("pyro-specialist"), Is.EqualTo(FormationIssue.None));
            var pyro = panel.Roster.Selected;
            Assert.That(panel.TryStartTraining(), Is.True);

            command.SelectDevelopmentMember(logistics.Member);
            Assert.That(panel.TryGrantTrainingExperience(""), Is.False);
            Assert.That(panel.TryGrantTrainingExperience("-1"), Is.False);
            Assert.That(panel.TryGrantTrainingExperience("1e5"), Is.False);
            Assert.That(panel.TryGrantTrainingExperience("100000.25"), Is.True);
            Assert.That(panel.TryGrantTrainingExperience("100000.25"), Is.False);
            Assert.That(logistics.Progression.Level, Is.EqualTo(20));
            Assert.That(logistics.Progression.TotalEarnedExperience, Is.EqualTo(100000.25m));
            Assert.That(logistics.Progression.PostCapExperience, Is.GreaterThan(0));
            Assert.That(logistics.Progression.SkillPoints, Is.EqualTo(20));
            Assert.That(logistics.Progression.AttributePoints, Is.EqualTo(20));
            Assert.That(pyro.Progression.Level, Is.EqualTo(1));


            try
            {

                yield return null;
                PressInvestment();
                Assert.That(panel.InvestmentOpen, Is.True);
                foreach (var key in new[] { GrowthSkill.Q, GrowthSkill.W, GrowthSkill.E, GrowthSkill.R, GrowthSkill.Training })
                {
                    yield return null;
                    Press(key);
                    Assert.That(command.ReadDevelopmentSkillInput(false, false, key), Is.True);
                }
                foreach (var skill in new[] { GrowthSkill.Q, GrowthSkill.W, GrowthSkill.E, GrowthSkill.R, GrowthSkill.Training })
                    Assert.That(logistics.Progression.SkillRank(skill), Is.EqualTo(1), skill.ToString());
                Assert.That(logistics.Progression.SkillPoints, Is.EqualTo(15));

                for (int i = 1; i <= 4; i++)
                {
                    yield return null;
                    Press(GrowthSkill.Q);
                }
                Assert.That(logistics.Progression.SkillRank(GrowthSkill.Q), Is.EqualTo(4));
                Assert.That(logistics.Progression.SkillPoints, Is.EqualTo(12));

                yield return null;
                Assert.That(panel.InvestTrainingAttribute(GrowthAttribute.Health, 0), Is.EqualTo(InvestmentResult.Applied));
                Assert.That(panel.InvestTrainingAttribute(GrowthAttribute.Health, 1), Is.EqualTo(InvestmentResult.Inactive));
                Assert.That(logistics.Progression.AttributePoints, Is.EqualTo(19));
                Assert.That(logistics.MaximumHealth, Is.EqualTo(325));

                command.SelectDevelopmentMember(pyro.Member);
                Assert.That(panel.InvestmentOpen, Is.False);
                yield return null;
                PressInvestment();
                yield return null;
                Press(GrowthSkill.R);
                Assert.That(pyro.Progression.SkillRank(GrowthSkill.R), Is.Zero);
                Assert.That(pyro.Progression.SkillPoints, Is.EqualTo(1));
                yield return null;
                Press(GrowthSkill.Q);
                Assert.That(pyro.Progression.SkillRank(GrowthSkill.Q), Is.EqualTo(1));
                Assert.That(pyro.Progression.SkillPoints, Is.Zero);
                Assert.That(panel.InvestmentOpen, Is.False);

                yield return null;
                Assert.That(panel.TryGrantTrainingExperience("2.5"), Is.True);
                Assert.That(panel.SaveSessionCheckpoint(), Is.True);
                yield return null;
                Assert.That(panel.TryGrantTrainingExperience("500"), Is.True);
                Assert.That(panel.LoadSessionCheckpoint(), Is.True);
                pyro = command.DevelopmentSkillMember;
                command.SelectDevelopmentMember(command.DevelopmentTrainingUnits[0].DeploymentMember);
                logistics = command.DevelopmentSkillMember;
                Assert.That(pyro.Progression.TotalEarnedExperience, Is.EqualTo(2.5m));
                Assert.That(pyro.Progression.SkillRank(GrowthSkill.Q), Is.EqualTo(1));
                Assert.That(logistics.Progression.Level, Is.EqualTo(20));
                Assert.That(logistics.Progression.TotalEarnedExperience, Is.EqualTo(100000.25m));
                Assert.That(logistics.Progression.SkillRank(GrowthSkill.Q), Is.EqualTo(4));
                Assert.That(logistics.Progression.SkillPoints, Is.EqualTo(12));
                Assert.That(logistics.Progression.AttributePoints, Is.EqualTo(19));
                Assert.That(command.ActiveEncounter, Is.Null);

                void PressInvestment() => Assert.That(command.ReadDevelopmentSkillInput(true, false, null), Is.True);
                void Press(GrowthSkill slot) => Assert.That(command.ReadDevelopmentSkillInput(false, false, slot), Is.True);
            }
            finally
            {

                Object.Destroy(panel);
            }
            yield return null;
        }
    }
}
