using System.Collections;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using Object = UnityEngine.Object;

namespace TaskForce.Rts.Tests
{
    public sealed class Map01Qa21TankSupportTests
    {
        [UnityTest]
        public IEnumerator SeparateOwnersKeepTheirTrainingSupportResourcesAndRepairAcrossResume()
        {
            yield return SceneManager.LoadSceneAsync("Map01");
            yield return null;
            var command = Object.FindFirstObjectByType<UnitCommand>();
            Object.Destroy(command.GetComponent<FormationPanel>());
            yield return null;

            var panel = command.OpenDevelopmentRoster(expandedRoster: true);
            try
            {
                Assert.That(panel.Roster.Add("tank-crew"), Is.EqualTo(FormationIssue.None));
                Assert.That(panel.Roster.Add("tank-crew"), Is.EqualTo(FormationIssue.None));
                Assert.That(panel.TryStartTraining(), Is.True);
                var roster = panel.Roster;
                var units = command.DevelopmentTrainingUnits;
                var first = roster.StateFor(units[0].DeploymentMember);
                var second = roster.StateFor(units[1].DeploymentMember);
                var pad = Map01Probe.CampfirePad;
                Assert.That(Map01Probe.InstallationResumeFixture.WarpForPlacement(units[0], pad, Vector3.back), Is.True);
                Assert.That(Map01Probe.InstallationResumeFixture.WarpForPlacement(units[1], pad + Vector3.right * 20, Vector3.back), Is.True);

                foreach (var member in new[] { first, second })
                {
                    member.Progression.AwardExperience(100000);
                    Assert.That(member.Invest(GrowthSkill.W), Is.EqualTo(InvestmentResult.Applied));
                    Assert.That(member.Invest(GrowthSkill.E), Is.EqualTo(InvestmentResult.Applied));
                    Assert.That(member.Invest(GrowthSkill.Q), Is.EqualTo(InvestmentResult.Inactive));
                    Assert.That(member.Invest(GrowthSkill.R), Is.EqualTo(InvestmentResult.Inactive));
                }
                for (int rank = 0; rank < 4; rank++)
                    Assert.That(first.Invest(GrowthSkill.Training), Is.EqualTo(InvestmentResult.Applied));

                command.SelectDevelopmentMember(first.Member, focusCamera: false);
                var firstBefore = first.Energy;
                Assert.That(command.UseDevelopmentTankSupport(GrowthSkill.E), Is.EqualTo(SkillResult.InvalidTarget));
                Assert.That(first.Energy, Is.EqualTo(firstBefore));
                Assert.That(command.ReadDevelopmentSkillInput(false, false, GrowthSkill.W), Is.True);
                Assert.That(first.Energy, Is.EqualTo(firstBefore - 80));

                var firstSite = first.TrainingTankSupport;
                Assert.That(firstSite.Health, Is.EqualTo(2500));
                Assert.That(firstSite.Energy, Is.EqualTo(300));
                Assert.That(first.ReadSkill(GrowthSkill.W).Cooldown, Is.Zero);
                Assert.That(command.UseDevelopmentTankSupport(GrowthSkill.W), Is.EqualTo(SkillResult.Blocked));
                Assert.That(command.UseDevelopmentTankSupport(GrowthSkill.E), Is.EqualTo(SkillResult.NoBenefit));
                Assert.That(first.Energy, Is.EqualTo(firstBefore - 80));

                command.SelectDevelopmentMember(second.Member, focusCamera: false);
                var secondBefore = second.Energy;
                Assert.That(command.UseDevelopmentTankSupport(GrowthSkill.W), Is.EqualTo(SkillResult.Applied));
                Assert.That(second.Energy, Is.EqualTo(secondBefore - 80));
                var secondId = second.TrainingTankSupport.EntityId;
                Assert.That(firstSite.EntityId, Is.Not.EqualTo(secondId));

                command.SelectDevelopmentMember(first.Member, focusCamera: false);
                Assert.That(command.PrepareDevelopmentTankSupportFixture(), Is.True);
                Assert.That(firstSite.TransferEnergy(20), Is.EqualTo(20));
                yield return null;
                var startHp = firstSite.Health;
                var startMana = firstSite.Energy;
                var repairBefore = first.Energy;
                Assert.That(command.ReadDevelopmentSkillInput(false, false, GrowthSkill.E), Is.True);
                Assert.That(first.Energy, Is.EqualTo(repairBefore - 60));
                Assert.That(first.ReadSkill(GrowthSkill.E).Cooldown, Is.EqualTo(75));
                roster.Advance(2);
                Assert.That(firstSite.Health, Is.EqualTo(startHp + 124).Within(0.001));
                Assert.That(firstSite.Energy, Is.EqualTo(startMana + 2).Within(0.001));
                Assert.That(second.TrainingTankSupport.Health, Is.EqualTo(2500));
                Assert.That(first.ReadSkill(GrowthSkill.W).Cooldown, Is.Zero);

                Assert.That(panel.SaveSessionCheckpoint(), Is.True);
                Assert.That(panel.LoadSessionCheckpoint(), Is.True);
                roster = panel.Roster;
                first = command.DevelopmentSkillMember;
                var restored = first.TrainingTankSupport;
                Assert.That(restored.EntityId, Is.EqualTo(firstSite.EntityId));
                Assert.That(restored.TrainingTankRepairRemaining(roster.Clock), Is.EqualTo(3).Within(0.001));
                Assert.That(restored.Energy, Is.EqualTo(startMana + 2).Within(0.001));
                roster.Advance(3);
                Assert.That(restored.Health, Is.EqualTo(startHp + 310).Within(0.001));
                Assert.That(restored.TrainingTankRepairRemaining(roster.Clock), Is.Zero);
                Assert.That(first.ReadSkill(GrowthSkill.E).Cooldown, Is.EqualTo(70).Within(0.001));

                Assert.That(command.RemoveDevelopmentTankSupport(), Is.True);
                Assert.That(first.TrainingTankSupport, Is.Null);
                Assert.That(first.ReadSkill(GrowthSkill.W).Cooldown, Is.EqualTo(150).Within(0.001));
                Assert.That(command.DevelopmentInstallations.Single().EntityId, Is.EqualTo(secondId));
                Assert.That(panel.SaveSessionCheckpoint(), Is.True);
                Assert.That(panel.LoadSessionCheckpoint(), Is.True);
                Assert.That(command.DevelopmentSkillMember.ReadSkill(GrowthSkill.W).Cooldown, Is.EqualTo(150).Within(0.001));
                Assert.That(command.DevelopmentInstallations.Single().EntityId, Is.EqualTo(secondId));

                var remainingSite = command.DevelopmentInstallations.Single();
                remainingSite.Heal(2499);
                Assert.That(remainingSite.Health, Is.EqualTo(2500));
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
