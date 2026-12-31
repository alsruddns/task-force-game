using System.Collections;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using Object = UnityEngine.Object;

namespace TaskForce.Rts.Tests
{
    public sealed class Map01Qa21SourceTrainingTests
    {
        [UnityTest]
        public IEnumerator FiveSourceRolesUseCommonSelfAidAndRestoreTheirOwnCooldowns()
        {
            yield return SceneManager.LoadSceneAsync("Map01");
            yield return null;
            var command = Object.FindFirstObjectByType<UnitCommand>();
            var normal = command.GetComponent<FormationPanel>();
            if (normal != null) Object.Destroy(normal);
            yield return null;

            var panel = command.OpenDevelopmentRoster(expandedRoster: true);
            try
            {
                var roleIds = new[]
                {
                    "mortar-specialist", "grenadier", "electronic-warfare-specialist", "uav-operator", "tank-crew"
                };
                foreach (var id in roleIds) Assert.That(panel.Roster.Add(id), Is.EqualTo(FormationIssue.None));
                var medic = panel.Roster.Selected;
                Assert.That(panel.Roster.SetDevelopmentTrait(medic, 0, CommonTrait.FieldMedic), Is.True);
                Assert.That(panel.TryStartTraining(), Is.True);

                var members = panel.Roster.Formation.Members.Select(panel.Roster.StateFor).ToArray();
                foreach (var member in members)
                {
                    command.SelectDevelopmentMember(member.Member, focusCamera: false);
                    Assert.That(command.DevelopmentSkillMember, Is.SameAs(member));
                    Assert.That(member.ReadSkill(GrowthSkill.Training).Block, Is.EqualTo(SkillResult.Locked));

                    yield return null;
                    Assert.That(command.ReadDevelopmentSkillInput(true, false, null), Is.True);
                    Assert.That(panel.InvestmentOpen, Is.True);
                    yield return null;
                    Assert.That(command.ReadDevelopmentSkillInput(false, false, GrowthSkill.Training), Is.True);
                    Assert.That(member.Progression.SkillRank(GrowthSkill.Training), Is.EqualTo(1));
                    Assert.That(member.Progression.SkillPoints, Is.Zero);
                    Assert.That(panel.InvestmentOpen, Is.False);

                    yield return null;
                    bool fieldMedic = member == medic;
                    if (fieldMedic)
                    {
                        member.ApplyDevelopmentFall(80, 100, () => 0);
                        Assert.That(member.DevelopmentFallInjuryRemaining, Is.GreaterThan(0));
                        Assert.That(command.ApplyDevelopmentInjury(Injury.AdvancedInfection), Is.True);
                    }
                    else member.ApplyWeatherExposure(80, 0);
                    Assert.That(command.ApplyDevelopmentInjury(Injury.Bleeding), Is.True);
                    Assert.That(command.ApplyDevelopmentInjury(Injury.Minor), Is.True);
                    double hp = member.Health, mp = member.Energy;
                    var other = members.First(candidate => candidate != member);
                    double otherHp = other.Health;
                    Assert.That(command.ReadDevelopmentSkillInput(false, false, GrowthSkill.Training), Is.True);

                    Assert.That(member.Health, Is.EqualTo(hp + (fieldMedic ? 50 : 25)));
                    Assert.That(other.Health, Is.EqualTo(otherHp));
                    Assert.That(member.Energy, Is.EqualTo(mp - 20));
                    Assert.That(member.DevelopmentInjuryRemaining(Injury.Bleeding), Is.Zero);
                    Assert.That(member.DevelopmentInjuryRemaining(Injury.Minor), Is.Zero);
                    if (fieldMedic)
                    {
                        Assert.That(member.DevelopmentFallInjuryRemaining, Is.Zero);
                        Assert.That(member.DevelopmentInjuryRemaining(Injury.AdvancedInfection), Is.GreaterThan(0));
                    }
                    Assert.That(member.ReadSkill(GrowthSkill.Training).Cooldown, Is.EqualTo(30));
                    Assert.That(member.UseSkill(GrowthSkill.Training), Is.EqualTo(SkillResult.Cooldown));
                }

                var electronic = members.Single(member => member.Member.RoleId == "electronic-warfare-specialist");
                electronic.Progression.AwardExperience(3000);
                command.SelectDevelopmentMember(electronic.Member, focusCamera: false);
                yield return null;
                Assert.That(command.ReadDevelopmentSkillInput(true, false, null), Is.True);
                yield return null;
                Assert.That(command.ReadDevelopmentSkillInput(false, false, GrowthSkill.Training), Is.True);
                Assert.That(electronic.Progression.SkillRank(GrowthSkill.Training), Is.EqualTo(2));
                Assert.That(electronic.EnergyRecovery, Is.EqualTo(1));
                double energyBeforeRecovery = electronic.Energy;
                electronic.Advance(1);
                Assert.That(electronic.Energy, Is.EqualTo(energyBeforeRecovery + 1).Within(0.001));
                Assert.That(electronic.CheckSkillInvestment(GrowthSkill.Training), Is.EqualTo(InvestmentResult.Inactive));
                Assert.That(electronic.CheckSkillInvestment(GrowthSkill.Q), Is.EqualTo(InvestmentResult.Inactive));

                foreach (var member in members.Where(state => state.Member.RoleId is "mortar-specialist" or "grenadier"))
                {
                    member.Progression.AwardExperience(3000);
                    Assert.That(member.Invest(GrowthSkill.Training), Is.EqualTo(InvestmentResult.Inactive));
                    Assert.That(member.Design.TrainingBonus.rank, Is.EqualTo(3));
                    Assert.That(member.Design.TrainingBonus.stamina, Is.EqualTo(20));
                    Assert.That(member.Design.TrainingBonus.move, Is.EqualTo(0.1f));
                    Assert.That(member.StaminaCapacity, Is.EqualTo(100));
                }

                var saved = command.CaptureDevelopmentCheckpoint();
                var restored = command.RestoreDevelopmentCheckpoint(
                    DevelopmentTrainingStore.Decode(DevelopmentTrainingStore.Encode(saved)));
                Assert.That(restored, Is.Not.Null);
                foreach (var row in saved.Members)
                {
                    var state = restored.StateFor(restored.Formation.Members.Single(member => member.Id == row.Id));
                    Assert.That(state.ReadSkill(GrowthSkill.Training).Cooldown,
                        Is.EqualTo(row.LegacySupport.SelfAidRemaining).Within(0.001));
                    Assert.That(state.UseSkill(GrowthSkill.Training), Is.EqualTo(SkillResult.Cooldown));
                    Assert.That(state.Progression.SkillRank(GrowthSkill.Training),
                        Is.EqualTo(state.Member.RoleId == electronic.Member.RoleId ? 2 : 1));
                }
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
