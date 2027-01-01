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
        public void MapSprintBandsWarningAndExhaustionUseGameTime()
        {
            var tuning = RunStaminaTuning.Default;
            Assert.That(tuning.Valid, Is.True);
            Assert.That(tuning.At(90).speedBonus, Is.EqualTo(.35f));
            Assert.That(tuning.At(80).drain, Is.EqualTo(8));
            Assert.That(tuning.At(70).drain, Is.EqualTo(12));
            Assert.That(tuning.At(50).speedBonus, Is.EqualTo(.20f));
            Assert.That(tuning.At(49).speedBonus, Is.EqualTo(.10f));
            Assert.That(tuning.RecoveryAt(49), Is.EqualTo(5));
            Assert.That(tuning.RecoveryAt(50), Is.EqualTo(8));
            Assert.That(tuning.RecoveryAt(80), Is.EqualTo(10));

            var state = new RunStaminaState();
            Assert.That(state.Run(100, 1, tuning, 1), Is.EqualTo(95));
            Assert.That(state.Run(16, 1, tuning, 1), Is.EqualTo(1));
            Assert.That(state.warningRemaining, Is.EqualTo(.5f));
            Assert.That(state.Run(1, 0, tuning, 1), Is.EqualTo(1));
            Assert.That(state.Run(1, .25f, tuning, 1), Is.EqualTo(1));
            Assert.That(state.Walk(.1f), Is.EqualTo(.1f));
            Assert.That(state.warningRemaining, Is.Zero);
            Assert.That(state.exhaustedRemaining, Is.Zero);
            Assert.That(state.warningUsed, Is.True);
            state.Rearm(49, tuning);
            Assert.That(state.warningUsed, Is.True);
            state.Rearm(50, tuning);
            Assert.That(state.Run(16, 1.5f, tuning, 1), Is.Zero);
            Assert.That(state.exhaustedRemaining, Is.EqualTo(5));
            Assert.That(state.Walk(4), Is.Zero);
            Assert.That(state.Walk(2), Is.EqualTo(1));
            Assert.That(state.exhaustedRemaining, Is.Zero);
            Assert.That(state.Valid, Is.True);
        }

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
