using System.Collections;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using Object = UnityEngine.Object;

namespace TaskForce.Rts.Tests
{
    public sealed class Map01Qa21UavSupportTests
    {
        [UnityTest]
        public IEnumerator StationarySupportPreservesSightAuraAndExpiryCooldownAcrossResume()
        {
            yield return SceneManager.LoadSceneAsync("Map01");
            yield return null;
            var command = Object.FindFirstObjectByType<UnitCommand>();
            Object.Destroy(command.GetComponent<FormationPanel>());
            yield return null;

            var panel = command.OpenDevelopmentRoster(expandedRoster: true);
            try
            {
                Assert.That(panel.Roster.Add("uav-operator"), Is.EqualTo(FormationIssue.None));
                Assert.That(panel.Roster.Add("uav-operator"), Is.EqualTo(FormationIssue.None));
                Assert.That(panel.Roster.Add("electronic-warfare-specialist"), Is.EqualTo(FormationIssue.None));
                Assert.That(panel.TryStartTraining(), Is.True);
                var roster = panel.Roster;
                var units = command.DevelopmentTrainingUnits;
                var first = roster.StateFor(units[0].DeploymentMember);
                var second = roster.StateFor(units[1].DeploymentMember);
                var ally = roster.StateFor(units[2].DeploymentMember);
                var pad = Map01Probe.CampfirePad;
                for (int index = 0; index < units.Count; index++)
                    Assert.That(Map01Probe.InstallationResumeFixture.WarpForPlacement(units[index],
                        pad + Vector3.right * (index * 4), Vector3.back), Is.True);
                int firstId = first.Member.Id, secondId = second.Member.Id, allyId = ally.Member.Id;

                command.SelectDevelopmentMember(first.Member, focusCamera: false);
                Assert.That(command.UseDevelopmentUavSupport(), Is.EqualTo(SkillResult.Locked));
                first.Progression.AwardExperience(100000);
                second.Progression.AwardExperience(100000);
                for (int rank = 0; rank < 4; rank++)
                {
                    Assert.That(first.Invest(GrowthSkill.Q), Is.EqualTo(InvestmentResult.Applied));
                    Assert.That(first.Invest(GrowthSkill.W), Is.EqualTo(InvestmentResult.Applied));
                    Assert.That(first.Invest(GrowthSkill.Training), Is.EqualTo(InvestmentResult.Applied));
                    if (rank < 3) Assert.That(second.Invest(GrowthSkill.Training), Is.EqualTo(InvestmentResult.Applied));
                }
                Assert.That(second.Invest(GrowthSkill.W), Is.EqualTo(InvestmentResult.Applied));
                Assert.That(first.Invest(GrowthSkill.R), Is.EqualTo(InvestmentResult.Inactive));

                var firstCenter = units[0].transform.position;
                double firstBefore = first.Energy;
                Assert.That(command.ReadDevelopmentSkillInput(false, false, GrowthSkill.W), Is.True);
                Assert.That(first.Energy, Is.EqualTo(firstBefore - 60));
                var firstSurvey = command.DevelopmentUavSurveys().Single();
                Assert.That(firstSurvey.Center, Is.EqualTo(firstCenter));
                Assert.That(firstSurvey.Radius, Is.EqualTo(300));
                Assert.That(firstSurvey.ExpiresAt - roster.Clock, Is.EqualTo(180));
                Assert.That(first.ReadSkill(GrowthSkill.W).Cooldown, Is.Zero);
                Assert.That(command.UseDevelopmentUavSupport(), Is.EqualTo(SkillResult.Blocked));
                Assert.That(first.Energy, Is.EqualTo(firstBefore - 60));
                Assert.That(command.HasDevelopmentReveal(firstCenter + Vector3.right * 299), Is.True);
                Assert.That(command.HasDevelopmentReveal(firstCenter + Vector3.right * 301), Is.False);
                Assert.That(command.DevelopmentUavRecovery(first), Is.Zero);

                command.SelectDevelopmentMember(second.Member, focusCamera: false);
                Assert.That(command.UseDevelopmentUavSupport(), Is.EqualTo(SkillResult.Applied));
                var secondSurvey = command.DevelopmentUavSurveys().Single(area => area.Id != firstSurvey.Id);
                Assert.That(secondSurvey.Radius, Is.EqualTo(150));
                Assert.That(secondSurvey.ExpiresAt - roster.Clock, Is.EqualTo(120));
                Assert.That(command.DevelopmentUavRecovery(ally), Is.EqualTo(0.5));
                Assert.That(command.DevelopmentUavRecovery(first), Is.EqualTo(0.5));

                ally.ApplyWeatherExposure(0, 20);
                double energy = ally.Energy;
                roster.Advance(2);
                Assert.That(ally.Energy, Is.EqualTo(energy + 2).Within(0.001));

                Assert.That(panel.SaveSessionCheckpoint(), Is.True);
                Assert.That(panel.LoadSessionCheckpoint(), Is.True);
                roster = panel.Roster;
                first = roster.StateFor(roster.Formation.Members.Single(member => member.Id == firstId));
                second = roster.StateFor(roster.Formation.Members.Single(member => member.Id == secondId));
                ally = roster.StateFor(roster.Formation.Members.Single(member => member.Id == allyId));
                var restored = command.DevelopmentUavSurveys().Single(area => area.Id == firstSurvey.Id);
                Assert.That(restored.Center, Is.EqualTo(firstCenter));
                Assert.That(restored.ExpiresAt - roster.Clock, Is.EqualTo(178).Within(0.001));
                Assert.That(command.DevelopmentUavRecovery(ally), Is.EqualTo(0.5));

                roster.Advance(118);
                Assert.That(command.DevelopmentUavSurveys().Single().Id, Is.EqualTo(firstSurvey.Id));
                Assert.That(second.ReadSkill(GrowthSkill.W).Cooldown, Is.EqualTo(150).Within(0.001));
                Assert.That(first.ReadSkill(GrowthSkill.W).Cooldown, Is.Zero);
                Assert.That(command.DevelopmentUavRecovery(ally), Is.EqualTo(0.5));
                roster.Advance(60);
                Assert.That(command.DevelopmentUavSurveys(), Is.Empty);
                Assert.That(command.HasDevelopmentReveal(firstCenter + Vector3.right * 299), Is.False);
                Assert.That(command.DevelopmentUavRecovery(ally), Is.Zero);
                Assert.That(first.ReadSkill(GrowthSkill.W).Cooldown, Is.EqualTo(120).Within(0.001));
                Assert.That(second.ReadSkill(GrowthSkill.W).Cooldown, Is.EqualTo(90).Within(0.001));

                Assert.That(panel.SaveSessionCheckpoint(), Is.True);
                Assert.That(panel.LoadSessionCheckpoint(), Is.True);
                roster = panel.Roster;
                first = roster.StateFor(roster.Formation.Members.Single(member => member.Id == firstId));
                Assert.That(first.ReadSkill(GrowthSkill.W).Cooldown, Is.EqualTo(120).Within(0.001));
            }
            finally
            {
                command.EndDevelopmentTraining();
                Object.Destroy(panel);
                Time.timeScale = 1;
            }
        }
    }
}
