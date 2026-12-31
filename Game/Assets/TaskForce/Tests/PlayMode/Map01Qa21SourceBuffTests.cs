using System.Collections;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using Object = UnityEngine.Object;

namespace TaskForce.Rts.Tests
{
    public sealed class Map01Qa21SourceBuffTests
    {
        [UnityTest]
        public IEnumerator SourceRoleBuffsPreserveTheirPracticeStateThroughPauseAndResume()
        {
            yield return SceneManager.LoadSceneAsync("Map01");
            yield return null;
            var command = Object.FindFirstObjectByType<UnitCommand>();
            Object.Destroy(command.GetComponent<FormationPanel>());
            yield return null;

            var panel = command.OpenDevelopmentRoster(expandedRoster: true);
            try
            {
                Assert.That(panel.Roster.Add("mortar-specialist"), Is.EqualTo(FormationIssue.None));
                var mortar = panel.Roster.Selected;
                Assert.That(panel.Roster.SetDevelopmentTrait(mortar, 0, CommonTrait.EnergyCycle), Is.True);
                Assert.That(panel.Roster.SetDevelopmentTrait(mortar, 1, CommonTrait.CoolJudgment), Is.True);
                Assert.That(panel.Roster.Add("grenadier"), Is.EqualTo(FormationIssue.None));
                var grenadier = panel.Roster.Selected;
                Assert.That(panel.TryStartTraining(), Is.True);
                int mortarId = mortar.Member.Id, grenadierId = grenadier.Member.Id;

                command.SelectDevelopmentMember(mortar.Member, focusCamera: false);
                Assert.That(command.UseDevelopmentSourceBuff(), Is.EqualTo(SkillResult.Locked));
                mortar.Progression.AwardExperience(100000);
                grenadier.Progression.AwardExperience(100000);
                for (int rank = 0; rank < 4; rank++)
                    Assert.That(mortar.Invest(GrowthSkill.E), Is.EqualTo(InvestmentResult.Applied));
                for (int rank = 0; rank < 2; rank++)
                    Assert.That(grenadier.Invest(GrowthSkill.E), Is.EqualTo(InvestmentResult.Applied));
                foreach (var member in new[] { mortar, grenadier })
                {
                    Assert.That(member.ReadSkill(GrowthSkill.W).Block, Is.EqualTo(SkillResult.Unsupported));
                    Assert.That(member.ReadSkill(GrowthSkill.R).Block, Is.EqualTo(SkillResult.Unsupported));
                    Assert.That(member.Invest(GrowthSkill.Training), Is.EqualTo(InvestmentResult.Applied));
                    Assert.That(member.Invest(GrowthSkill.Training), Is.EqualTo(InvestmentResult.Inactive));
                }

                double mortarBefore = mortar.Energy;
                Assert.That(command.ChangeDevelopmentPracticeTimers(GrowthSkill.W), Is.True);
                Assert.That(command.ChangeDevelopmentPracticeTimers(null), Is.True);
                Assert.That(command.UseDevelopmentSourceBuff(), Is.EqualTo(SkillResult.NoBenefit));
                Assert.That(mortar.Energy, Is.EqualTo(mortarBefore));
                Assert.That(mortar.ReadSkill(GrowthSkill.E).Cooldown, Is.Zero);
                Assert.That(mortar.DevelopmentSkillEnergyCost(GrowthSkill.E), Is.EqualTo(20));

                Assert.That(command.ChangeDevelopmentPracticeTimers(GrowthSkill.W), Is.True);
                Assert.That(command.ChangeDevelopmentPracticeTimers(GrowthSkill.R), Is.True);
                Assert.That(command.ReadDevelopmentSkillInput(false, false, GrowthSkill.E), Is.True);
                Assert.That(mortar.SourceBuffPercent, Is.EqualTo(50));
                Assert.That(mortar.Energy, Is.EqualTo(mortarBefore - 20));
                Assert.That(mortar.ReadSkill(GrowthSkill.E).Cooldown, Is.EqualTo(81));
                Assert.That(command.UseDevelopmentSourceBuff(), Is.EqualTo(SkillResult.Cooldown));

                command.SelectDevelopmentMember(grenadier.Member, focusCamera: false);
                double grenadierBefore = grenadier.Energy;
                Assert.That(command.ChangeDevelopmentPracticeTimers(GrowthSkill.W), Is.False);
                Assert.That(command.UseDevelopmentSourceBuff(), Is.EqualTo(SkillResult.Applied));
                Assert.That(grenadier.SourceBuffPercent, Is.EqualTo(30));
                Assert.That(grenadier.Energy, Is.EqualTo(grenadierBefore - 40));
                Assert.That(grenadier.ReadSkill(GrowthSkill.E).Cooldown, Is.EqualTo(60));

                panel.Roster.Advance(5);
                command.SetDevelopmentTrainingPaused(true);
                Assert.That(command.UseDevelopmentSourceBuff(), Is.EqualTo(SkillResult.Blocked));
                yield return null;
                Assert.That(grenadier.SourceBuffRemaining, Is.EqualTo(10).Within(0.001));
                Assert.That(mortar.PracticeTimerW, Is.EqualTo(52.5).Within(0.001));
                command.SetDevelopmentTrainingPaused(false);
                Assert.That(panel.SaveSessionCheckpoint(), Is.True);
                Assert.That(panel.LoadSessionCheckpoint(), Is.True);
                var roster = panel.Roster;
                mortar = roster.StateFor(roster.Formation.Members.Single(member => member.Id == mortarId));
                grenadier = roster.StateFor(roster.Formation.Members.Single(member => member.Id == grenadierId));
                Assert.That(mortar.PracticeTimerR, Is.EqualTo(172.5).Within(0.001));
                Assert.That(mortar.SourceBuffRemaining, Is.EqualTo(15).Within(0.001));
                Assert.That(grenadier.SourceBuffPercent, Is.EqualTo(30));
                Assert.That(grenadier.ReadSkill(GrowthSkill.E).Cooldown, Is.EqualTo(55).Within(0.001));

                roster.Advance(10);
                Assert.That(grenadier.SourceBuffPercent, Is.Zero);
                Assert.That(mortar.SourceBuffPercent, Is.EqualTo(50));
                roster.Advance(6);
                Assert.That(mortar.SourceBuffPercent, Is.Zero);
                Assert.That(mortar.PracticeTimerW, Is.EqualTo(29).Within(0.001));
                Assert.That(mortar.PracticeTimerR, Is.EqualTo(149).Within(0.001));
                Assert.That(mortar.ReadSkill(GrowthSkill.E).Cooldown, Is.EqualTo(60).Within(0.001));
                roster.Advance(200);
                Assert.That(mortar.PracticeTimerW, Is.Zero);
                Assert.That(mortar.PracticeTimerR, Is.Zero);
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
