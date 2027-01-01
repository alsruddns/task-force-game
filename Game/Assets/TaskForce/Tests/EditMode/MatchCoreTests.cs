using System.Linq;
using NUnit.Framework;
using UnityEngine;

namespace TaskForce.Rts.Tests
{
    public sealed class MatchCoreTests
    {
        [TestCase("rifleman", 300, 200, 30)]
        [TestCase("medic", 280, 250, 30)]
        [TestCase("scout", 260, 220, 32)]
        [TestCase("radio-operator", 280, 280, 30)]
        [TestCase("machine-gunner", 350, 180, 28)]
        [TestCase("javelin", 320, 250, 28)]
        [TestCase("engineer", 320, 250, 29)]
        [TestCase("riot-control", 330, 200, 31)]
        [TestCase("sniper", 250, 200, 29)]
        public void RoleMatchesGdd(string id, int hp, int mp, float speed)
        {
            var stats = MatchCoreRules.ForRole(id);
            Assert.That(stats.Health, Is.EqualTo(hp));
            Assert.That(stats.Energy, Is.EqualTo(mp));
            Assert.That(stats.WalkSpeed, Is.EqualTo(speed).Within(.001f));
        }

        [TestCase(1, .10f)]
        [TestCase(2, .15f)]
        [TestCase(3, .20f)]
        [TestCase(4, .25f)]
        public void RiotSuppressionAndMachineFirepowerFollowSkillRank(int rank, float riot)
        {
            Assert.That(ClassSkills.SuppressionFraction(ClassSkills.MachineGunner, rank), Is.Zero);
            Assert.That(ClassSkills.Marksmanship(ClassSkills.MachineGunner, rank), Is.EqualTo(ClassSkills.Marksmanship(ClassSkills.Rifleman, rank)));
            Assert.That(ClassSkills.SuppressionFraction(ClassSkills.Riot, rank), Is.EqualTo(riot).Within(.0001));
            Assert.That(ClassSkills.SuppressionFraction(ClassSkills.Rifleman, rank), Is.Zero);
            var build = MatchCoreRules.NewProgression();
            build.AwardExperience(100000);
            for (int i = 0; i < rank; i++) Assert.That(build.InvestSkill(GrowthSkill.E, i), Is.EqualTo(InvestmentResult.Applied));
            Assert.That(ClassSkills.Firepower.TryRank(build, out var firepower), Is.True);
            Assert.That(firepower.AttackBonus, Is.EqualTo(.1f * rank).Within(.0001));
            Assert.That(firepower.Energy, Is.EqualTo(40));
            Assert.That(firepower.Cooldown, Is.EqualTo(60));
            Assert.That(firepower.Duration, Is.EqualTo(10));
        }

        [TestCase(1, 2)]
        [TestCase(2, 2)]
        [TestCase(3, 1)]
        [TestCase(4, .5)]
        public void SuppressionKeepsApprovedMonsterGradeDuration(int grade, double seconds) =>
            Assert.That(ClassSkills.SuppressionDuration(grade), Is.EqualTo(seconds));

        [Test]
        public void ExactRadiusAndEligibility()
        {
            var sharing = new ExperienceSharing(MatchCoreRules.SharingRadius);
            Assert.That(sharing.IsEligible(true, Vector3.right * 300, Vector3.zero), Is.True);
            Assert.That(sharing.IsEligible(true, Vector3.right * 300.01f, Vector3.zero), Is.False);
            Assert.That(sharing.IsEligible(false, Vector3.zero, Vector3.zero), Is.False);
            Assert.That(sharing.IsEligible(true, Vector3.zero, Vector3.zero, extracted: true), Is.False);
            Assert.DoesNotThrow(() => sharing.DistributeMatch(.5m, new UnitProgression[0]));
        }

        [TestCase(1, 100)] [TestCase(2, 95)] [TestCase(3, 90)] [TestCase(4, 85)]
        [TestCase(5, 80)] [TestCase(6, 75)] [TestCase(7, 70)] [TestCase(8, 65)] [TestCase(9, 65)]
        public void FractionalRewardsPerMember(int count, int percent)
        {
            var sharing = new ExperienceSharing(MatchCoreRules.SharingRadius);
            var roster = Enumerable.Range(0, count).Select(_ => MatchCoreRules.NewProgression()).ToArray();
            var awards = new[] { 1.5m, 5m, 20m, 50m };
            for (int grade = 1; grade <= 4; grade++)
            {
                decimal reward = MatchCoreRules.Reward(grade);
                Assert.That(reward, Is.EqualTo(awards[grade - 1]));
                sharing.DistributeMatch(reward, roster);
            }

            Assert.That(roster.All(member => member.Experience == 76.5m * percent / 100m), Is.True);
        }

        [Test]
        public void GrowthCarriesFractionAndCapsLevelAndPoints()
        {
            var member = MatchCoreRules.NewProgression();
            Assert.That(member.SkillPoints, Is.EqualTo(1));
            Assert.That(member.AttributePoints, Is.EqualTo(1));
            member.AwardExperience(99.975m);
            Assert.That(member.Level, Is.EqualTo(1));
            member.AwardExperience(150.5m);
            Assert.That(member.Level, Is.EqualTo(3));
            Assert.That(member.Experience, Is.EqualTo(.475m));
            Assert.That(member.NextLevelExperience, Is.EqualTo(200));
            member.AwardExperience(100000m);
            Assert.That(member.Level, Is.EqualTo(20));
            Assert.That(member.SkillPoints, Is.EqualTo(20));
            Assert.That(member.AttributePoints, Is.EqualTo(20));
            Assert.That(member.Experience, Is.Zero);
            Assert.That(member.NextLevelExperience, Is.Zero);
            decimal overflow = member.PostCapExperience;
            var growing = MatchCoreRules.NewProgression();
            var sharing = new ExperienceSharing(300);
            sharing.DistributeMatch(.5m, new[] { member, growing });
            Assert.That(growing.Experience, Is.EqualTo(.5m));
            Assert.That(member.PostCapExperience, Is.EqualTo(overflow + .5m));
            sharing.DistributeMatch(.5m, new[] { member });
            Assert.That(member.PostCapExperience, Is.EqualTo(overflow + 1m));
        }
    }
}
