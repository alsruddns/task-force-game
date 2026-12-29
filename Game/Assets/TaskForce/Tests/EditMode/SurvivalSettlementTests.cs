using System;
using System.Linq;
using NUnit.Framework;

namespace TaskForce.Rts.Tests
{
    public sealed class SurvivalSettlementTests
    {
        [TestCase(WeatherDifficulty.Easy, 224)]
        [TestCase(WeatherDifficulty.Normal, 280)]
        [TestCase(WeatherDifficulty.Hard, 350)]
        [TestCase(WeatherDifficulty.Hell, 420)]
        [TestCase(WeatherDifficulty.Impossible, 560)]
        public void ApprovedFullExtractionAndDifficultyRewards(WeatherDifficulty difficulty, int xp)
        {
            var run = Record(difficulty, 8, 8, 3000000);
            var result = SurvivalRewards.Calculate(run, 0);
            Assert.That(SurvivalRewards.Experience(result.earned), Is.EqualTo(xp));
            Assert.That(SurvivalRewards.Experience(result.time), Is.EqualTo(100m));
            Assert.That(SurvivalRewards.Experience(result.boarding), Is.EqualTo(80m));
            Assert.That(SurvivalRewards.Experience(result.bonus), Is.EqualTo(100m));
        }

        [Test]
        public void PartialAndFailedRewardsCarryFractionsThroughReloadAndPurchases()
        {
            var profile = new TraitProfile(100);
            var partial = Record(WeatherDifficulty.Easy, 4, 2, 3300000);
            Assert.That(SurvivalRewards.Experience(profile.Settle(partial).earned), Is.EqualTo(144));
            var lost = Record(WeatherDifficulty.Hard, 4, 0, 15000);
            Assert.That(SurvivalRewards.Experience(profile.Settle(lost).earned), Is.EqualTo(.625m));
            Assert.That(profile.TryPurchase(CommonTrait.ResourceRecovery), Is.True);
            profile = TraitProfile.Decode(profile.Encode());
            Assert.That(profile.ExactExperience, Is.EqualTo(144.625m));
            Assert.That(profile.IsUnlocked(CommonTrait.ResourceRecovery), Is.True);
            Assert.That(profile.MatchFromNewest(1).match.runId, Is.EqualTo(partial.runId));
            Assert.That(profile.MatchFromNewest(0).match.runId, Is.EqualTo(lost.runId));
            Assert.That(profile.Settle(lost), Is.SameAs(profile.MatchFromNewest(0)));
            Assert.That(profile.ExactExperience, Is.EqualTo(144.625m));
            Assert.That(profile.MatchHistoryCount, Is.EqualTo(2));
        }

        [Test]
        public void OnlyFullHardAndHellClearUnlockNextDifficultyAndHellRosterTraits()
        {
            var profile = new TraitProfile();
            profile.Settle(Record(WeatherDifficulty.Hard, 3, 1, 3300000));
            Assert.That(profile.Settle(Record(WeatherDifficulty.Hell, 3, 3, 3000000)), Is.Null);
            profile.Settle(Record(WeatherDifficulty.Hard, 3, 3, 120000));
            Assert.That(profile.DifficultyUnlocked(WeatherDifficulty.Hell), Is.False);
            Assert.That(profile.IsUnlocked(CommonTrait.CombatInstinct), Is.False);
            var hard = profile.Settle(Record(WeatherDifficulty.Hard, 3, 3, 3000000));
            Assert.That(hard.newDifficulties, Is.EqualTo(new[] { WeatherDifficulty.Hell }));
            profile.Settle(Record(WeatherDifficulty.Hell, 3, 1, 3300000));
            Assert.That(profile.IsUnlocked(CommonTrait.CombatInstinct), Is.False);
            Assert.That(profile.DifficultyUnlocked(WeatherDifficulty.Impossible), Is.False);
            var hell = profile.Settle(Record(WeatherDifficulty.Hell, 3, 3, 3000000));
            Assert.That(hell.newTraits, Is.EquivalentTo(new[] { "rifle-combat-instinct", "medic-healing-charges" }));
            Assert.That(hell.newDifficulties, Is.EqualTo(new[] { WeatherDifficulty.Impossible }));
            profile = TraitProfile.Decode(profile.Encode());
            Assert.That(profile.DifficultyUnlocked(WeatherDifficulty.Hell), Is.True);
            Assert.That(profile.DifficultyUnlocked(WeatherDifficulty.Impossible), Is.True);
            Assert.That(profile.IsUnlocked(CommonTrait.HealingCharges), Is.True);
            Assert.That(profile.IsUnlocked(CommonTrait.EfficientRadar), Is.False);
        }

        [Test]
        public void VersionOneMigratesAndInvalidResultCannotMutateBalance()
        {
            var profile = TraitProfile.Decode("{\"version\":1,\"experience\":123,\"unlocked\":[\"last-stand\"]}");
            Assert.That(profile.ExactExperience, Is.EqualTo(123m));
            Assert.That(profile.IsUnlocked(CommonTrait.LastStand), Is.True);
            Assert.That(profile.MatchHistoryCount, Is.Zero);
            var bad = Record(WeatherDifficulty.Normal, 4, 4, 3000000);
            bad.outcome = EvacuationOutcome.Partial;
            Assert.That(profile.Settle(bad), Is.Null);
            Assert.That(profile.Experience, Is.EqualTo(123));
            Assert.That(TraitProfile.Decode("{\"version\":2,\"experience\":123,\"unlocked\":[],\"fractionalExperience\":600000}"), Is.Null);
        }

        [Test]
        public void SettlementBreakdownHasBothLanguages()
        {
            Assert.That(UiText.Format("SettlementAccount", false, 280, 11, 291), Is.EqualTo("Earned 280 XP · Balance 11 → 291 XP"));
            Assert.That(UiText.Format("SettlementAccount", true, 280, 11, 291), Is.EqualTo("획득 280 XP · 잔액 11 → 291 XP"));
        }

        [Test]
        public void ComparisonDistinguishesVersionMetadataAndDoesNotTreatLegacyStatsAsZero()
        {
            var left = Record(WeatherDifficulty.Normal, 1, 1, 3000000);
            var right = Record(WeatherDifficulty.Normal, 8, 1, 3300000);
            left.gameVersion = right.gameVersion = "0.1.0";
            Assert.That(MatchComparison.Conditions(left, right), Is.EqualTo(MatchComparisonStatus.UnknownVersion));
            Assert.That(MatchComparison.AllyHealing(right), Is.Null);
            Assert.That(MatchComparison.Column(right, "B"), Does.Contain("1/8").And.Contain(UiText.Get("CompareUnknown")));
            left.balanceVersion = right.balanceVersion = SurvivalMatchRecord.CurrentBalanceVersion;
            Assert.That(MatchComparison.Conditions(left, right), Is.EqualTo(MatchComparisonStatus.Comparable));
            right.balanceVersion = "earlier";
            Assert.That(MatchComparison.Conditions(left, right), Is.EqualTo(MatchComparisonStatus.DifferentVersion));
            right.map = "fixture-map";
            Assert.That(MatchComparison.Conditions(left, right), Is.EqualTo(MatchComparisonStatus.DifferentConditions));
            right.map = left.map;
            right.mode = "fixture-mode";
            Assert.That(MatchComparison.Conditions(left, right), Is.EqualTo(MatchComparisonStatus.DifferentConditions));
            Assert.That(MatchComparison.Conditions(left, left), Is.EqualTo(MatchComparisonStatus.SameRecord));
            Assert.That(UiText.Format("CompareTitle", true), Is.EqualTo("경기 비교"));
            Assert.That(UiText.English("CompareTitle"), Is.EqualTo("Compare matches"));
        }

        private static SurvivalMatchRecord Record(WeatherDifficulty difficulty, int count, int extracted, long elapsed) => new()
        {
            runId = Guid.NewGuid().ToString("N"), difficulty = difficulty, elapsedMilliseconds = elapsed,
            endedUtcTicks = DateTime.UtcNow.Ticks, finalWave = 10,
            outcome = extracted == 0 ? EvacuationOutcome.Failed : extracted == count ? EvacuationOutcome.All : EvacuationOutcome.Partial,
            members = Enumerable.Range(1, count).Select(index => new MatchMemberRecord
            {
                id = index, role = index == 2 ? "medic" : "rifleman", label = "Member", level = 5,
                state = index <= extracted ? EvacuationMemberState.Extracted : EvacuationMemberState.Missing
            }).ToArray()
        };
    }
}
