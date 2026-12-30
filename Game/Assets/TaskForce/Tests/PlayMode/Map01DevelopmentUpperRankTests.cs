using System.Collections;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace TaskForce.Rts.Tests
{
    public sealed class Map01DevelopmentUpperRankTests
    {
        [UnityTest]
        public IEnumerator HudUsesTheAppliedUpperRankSupportValues()
        {
            yield return SceneManager.LoadSceneAsync("Map01");
            yield return null;
            var command = Object.FindFirstObjectByType<UnitCommand>();
            var normal = command.GetComponent<FormationPanel>();
            if (normal != null) Object.Destroy(normal);
            yield return null;

            var panel = command.OpenDevelopmentRoster();
            var pyro = Add("pyro-specialist");
            var bio = Add("bio-enhanced-operative");
            var marksman = Add("designated-marksman");
            var supply = Add(DevelopmentRoleCatalog.LogisticsRoleId);
            var energy = Add("advanced-weapons-specialist");
            var infiltration = Add("infiltration-specialist");
            try
            {
                Assert.That(panel.TryStartTraining(), Is.True);
                SetRank(bio, GrowthSkill.Training, 3);
                SetRank(supply, GrowthSkill.Training, 4);
                var shields = new[] { 700, 900, 1200 };
                var reduction = new[] { 60, 70, 70 };
                var critical = new[] { 15, 20, 25 };
                var recoveryBonus = new[] { .75, 1, 1.5 };
                for (int rank = 2; rank <= 4; rank++)
                {
                    int index = rank - 2;
                    SetRank(pyro, GrowthSkill.W, rank);
                    SetRank(bio, GrowthSkill.Q, rank);
                    SetRank(bio, GrowthSkill.W, rank);
                    SetRank(bio, GrowthSkill.E, rank);
                    SetRank(marksman, GrowthSkill.E, rank);
                    SetRank(marksman, GrowthSkill.R, rank);
                    SetRank(supply, GrowthSkill.W, rank);
                    SetRank(supply, GrowthSkill.E, rank);
                    SetRank(supply, GrowthSkill.R, rank);
                    SetRank(energy, GrowthSkill.Q, rank);
                    SetRank(infiltration, GrowthSkill.Q, rank);

                    Assert.That(panel.DescribeTrainingRank(pyro, GrowthSkill.W), Does.Contain("MP 90").And
                        .Contain("CD 90s").And.Contain(shields[index].ToString()));
                    double pyroMp = pyro.Energy;
                    Assert.That(pyro.UseSkill(GrowthSkill.W), Is.EqualTo(SkillResult.Applied));
                    Assert.That(pyro.Energy, Is.EqualTo(pyroMp - 90));
                    Assert.That(pyro.ReadSkill(GrowthSkill.W).Cooldown, Is.EqualTo(90));
                    pyro.Advance(7.99);
                    Assert.That(pyro.Shield, Is.EqualTo(shields[index]));
                    pyro.Advance(.02);
                    Assert.That(pyro.Shield, Is.Zero);
                    pyro.Advance(240);

                    int total = (rank + 1) * 120;
                    Assert.That(panel.DescribeTrainingRank(bio, GrowthSkill.W), Does.Contain($"+{total}"));
                    Assert.That(panel.DescribeTrainingRank(bio, GrowthSkill.E), Does.Contain($"{reduction[index]}%"));
                    bio.ApplyWeatherExposure(350, 0);
                    double health = bio.Health;
                    Assert.That(bio.UseSkill(GrowthSkill.W), Is.EqualTo(SkillResult.Applied));
                    Assert.That(bio.ReadSkill(GrowthSkill.W).Cooldown, Is.EqualTo(120));
                    Assert.That(bio.UseSkill(GrowthSkill.E), Is.EqualTo(SkillResult.Applied));
                    Assert.That(bio.Move, Is.EqualTo(1.55f).Within(.001));
                    double mp = bio.Energy;
                    bio.Advance(.5);
                    Assert.That(bio.Health, Is.EqualTo(health + (total / 3d + bio.HealthRecovery.Value) * .5).Within(.001));
                    Assert.That(bio.HealthTrainingBonus, Is.EqualTo(recoveryBonus[index]));
                    Assert.That(bio.Energy, Is.EqualTo(mp - .25).Within(.001));
                    Assert.That(bio.UseSkill(GrowthSkill.E), Is.EqualTo(SkillResult.Applied));
                    bio.Advance(600);

                    Assert.That(panel.DescribeTrainingRank(marksman, GrowthSkill.E), Does.Contain($"+{rank * 50}m")
                        .And.Contain($"+{critical[index]}%"));
                    Assert.That(panel.DescribeTrainingRank(marksman, GrowthSkill.R), Does.Contain("r 60m")
                        .And.Contain($"+{critical[index]}"));
                    Assert.That(marksman.UseSkill(GrowthSkill.E), Is.EqualTo(SkillResult.Applied));
                    Assert.That(marksman.UseSkill(GrowthSkill.R), Is.EqualTo(SkillResult.Applied));
                    Assert.That(marksman.FocusRange, Is.EqualTo(rank * 50));
                    Assert.That(marksman.AuraAt(Vector3.zero, Vector3.right * 60), Is.EqualTo(critical[index] / 100d));
                    marksman.Advance(15);
                    Assert.That(marksman.AuraAt(Vector3.zero, Vector3.zero), Is.Zero);
                    Assert.That(marksman.FocusRange, Is.Zero);
                    marksman.Advance(240);

                    foreach (var slot in new[] { GrowthSkill.W, GrowthSkill.E, GrowthSkill.R })
                    {
                        int seconds = (slot == GrowthSkill.R ? 255 : 153) - (rank - 1) * 17;
                        Assert.That(panel.DescribeTrainingRank(supply, slot), Does.Contain($"CD {seconds}s").And.Contain("5s"));
                        Assert.That(supply.SkillPreview(slot).Value.Cooldown, Is.EqualTo(seconds).Within(.001));
                    }
                    Assert.That(supply.Logistics.TryScheduleSupply(GrowthSkill.R, Vector3.zero, Vector3.zero, supply.Clock,
                        point => point, new System.Random(0), "gear.backpack"), Is.True);
                    supply.Advance(5);
                    Assert.That(supply.Logistics.AdvanceSupply(supply.Clock, (_, items) =>
                        items.Count == 1 && items[0].Id == "gear.backpack"), Is.True);
                    Assert.That(supply.ReadSkill(GrowthSkill.R).Cooldown, Is.EqualTo(255 - (rank - 1) * 17).Within(.001));
                    supply.Advance(300);

                    Assert.That(energy.EnergyTrainingBonus, Is.EqualTo(rank * .5));
                    Assert.That(infiltration.MovementTrainingBonus, Is.EqualTo(rank * .05f).Within(.001));
                    Assert.That(panel.DescribeTrainingRank(energy, GrowthSkill.Q), Does.Contain("/s"));
                    Assert.That(panel.DescribeTrainingRank(infiltration, GrowthSkill.Q), Is.Not.Empty);
                }
            }
            finally { Object.Destroy(panel); }
            yield return null;

            DevelopmentRosterMember Add(string role)
            {
                Assert.That(panel.Roster.Add(role), Is.EqualTo(FormationIssue.None));
                var member = panel.Roster.Selected;
                member.Progression.AwardExperience(100000);
                return member;
            }

            static void SetRank(DevelopmentRosterMember member, GrowthSkill slot, int rank)
            {
                while (member.Progression.SkillRank(slot) < rank)
                    Assert.That(member.Invest(slot), Is.EqualTo(InvestmentResult.Applied));
            }
        }
    }
}
