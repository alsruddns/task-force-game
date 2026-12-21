using System;
using NUnit.Framework;
using TaskForce.Rts;
using UnityEngine;

namespace TaskForce.Tests.EditMode
{
    public sealed class UnitProgressionTests
    {
        private static UnitProgression CreateProgress() => new(new ProgressionSettings
        {
            steps = new[]
            {
                new ProgressionSettings.LevelStep { requiredXp = 10, skillPoints = 1, attributePoints = 2 },
                new ProgressionSettings.LevelStep { requiredXp = 15, skillPoints = 3, attributePoints = 4 }
            }
        });

        [Test]
        public void ExactBoundaryAndMultipleLevelsPreserveRemainderAndSeparateBalances()
        {
            var first = CreateProgress();
            var second = CreateProgress();
            first.AwardExperience(9);
            Assert.That(first.Level, Is.EqualTo(1));
            first.AwardExperience(1);
            Assert.That(first.Level, Is.EqualTo(2));
            Assert.That(first.Experience, Is.Zero);
            first.AwardExperience(33);
            Assert.That(first.Level, Is.EqualTo(4));
            Assert.That(first.Experience, Is.EqualTo(3));
            Assert.That(first.SkillPoints, Is.EqualTo(7));
            Assert.That(first.AttributePoints, Is.EqualTo(10));
            Assert.That(second.Level, Is.EqualTo(1));
            Assert.That(second.Experience + second.SkillPoints + second.AttributePoints, Is.Zero);
        }

        [TestCase(0, 1, 2)]
        [TestCase(-1, 1, 2)]
        [TestCase(10, -1, 2)]
        [TestCase(10, 1, -2)]
        public void RejectsInvalidSteps(int xp, int sp, int ap)
        {
            var settings = new ProgressionSettings
            {
                steps = new[] { new ProgressionSettings.LevelStep { requiredXp = xp, skillPoints = sp, attributePoints = ap } }
            };
            Assert.Throws<ArgumentException>(() => new UnitProgression(settings));
        }

        [Test]
        public void RejectsInvalidRewards()
        {
            Assert.Throws<ArgumentException>(() => new UnitProgression(new ProgressionSettings()));
            Assert.Throws<ArgumentOutOfRangeException>(() => CreateProgress().AwardExperience(0));
            Assert.Throws<ArgumentOutOfRangeException>(() => new ExperienceSharing(float.NaN));
            var combat = new CombatSettings();
            combat.infected.experienceReward = -1;
            Assert.Throws<InvalidOperationException>(combat.Validate);
        }

        [Test]
        public void EachLifeCanOnlyBeClaimedOnce()
        {
            var reward = new DefeatReward();
            Assert.That(reward.TryClaim(1), Is.False);
            reward.BeginLife(1);
            Assert.That(reward.TryClaim(1), Is.True);
            Assert.That(reward.TryClaim(1), Is.False);
            reward.BeginLife(2);
            Assert.That(reward.TryClaim(1), Is.False);
            Assert.That(reward.TryClaim(2), Is.True);
            Assert.That(reward.TryClaim(2), Is.False);
        }

        [Test]
        public void EligibilityIncludesBoundaryAndRequiresLivingMembers()
        {
            var sharing = new ExperienceSharing(50);
            Assert.That(sharing.IsEligible(true, new Vector3(30, 0, 40), Vector3.zero), Is.True);
            Assert.That(sharing.IsEligible(true, new Vector3(30, 0, 40.01f), Vector3.zero), Is.False);
            Assert.That(sharing.IsEligible(false, Vector3.zero, Vector3.zero), Is.False);
        }

        [Test]
        public void SharesConserveTotalAndRemainderRotatesAcrossRecipients()
        {
            var sharing = new ExperienceSharing(50);
            var first = CreateProgress();
            var second = CreateProgress();
            sharing.Distribute(5, Array.Empty<UnitProgression>());
            sharing.Distribute(5, new[] { first, second });
            Assert.That(first.Experience, Is.EqualTo(3));
            Assert.That(second.Experience, Is.EqualTo(2));
            sharing.Distribute(5, new[] { first, second });
            Assert.That(first.Experience, Is.EqualTo(5));
            Assert.That(second.Experience, Is.EqualTo(5));
            sharing.Distribute(3, new[] { second });
            Assert.That(second.Experience, Is.EqualTo(8));
        }
    }
}
