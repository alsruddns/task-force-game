using System;
using NUnit.Framework;

namespace TaskForce.Rts.Tests
{
    public sealed class AccountProfileTests
    {
        [Test]
        public void SettledResultsStaySeparatedByDifficultyAndAreNotCountedTwice()
        {
            var profile = new TraitProfile();
            var full = Record(WeatherDifficulty.Hard, EvacuationOutcome.All);
            profile.Settle(full);
            profile.Settle(full);
            profile.Settle(Record(WeatherDifficulty.Hard, EvacuationOutcome.Partial));
            profile.Settle(Record(WeatherDifficulty.Normal, EvacuationOutcome.Failed));
            profile = TraitProfile.Decode(profile.Encode());
            string stored = profile.Encode();
            Assert.That(profile.MatchHistoryCount, Is.EqualTo(3));
            var summaries = profile.Map01DifficultyResults();
            var hard = summaries[(int)WeatherDifficulty.Hard];
            var normal = summaries[(int)WeatherDifficulty.Normal];
            Assert.That((hard.All, hard.Partial, hard.Failed), Is.EqualTo((1, 1, 0)));
            Assert.That((normal.All, normal.Partial, normal.Failed), Is.EqualTo((0, 0, 1)));
            Assert.That(summaries[(int)WeatherDifficulty.Hell].All, Is.Zero);
            Assert.That(profile.DifficultyUnlocked(WeatherDifficulty.Hell), Is.True);
            Assert.That(profile.Settle(full), Is.SameAs(profile.MatchFromNewest(2)));
            Assert.That(profile.Encode(), Is.EqualTo(stored));
        }

        [Test]
        public void LegacyProfilesKeepTheirBalanceWithoutInventingAnyMatchResults()
        {
            var profile = TraitProfile.Decode("{\"version\":1,\"experience\":123,\"unlocked\":[\"last-stand\"]}");
            Assert.That(profile.ExactExperience, Is.EqualTo(123m));
            Assert.That(profile.IsUnlocked(CommonTrait.LastStand), Is.True);
            Assert.That(profile.MatchHistoryCount, Is.Zero);
            foreach (var row in profile.Map01DifficultyResults())
                Assert.That((row.All, row.Partial, row.Failed), Is.EqualTo((0, 0, 0)));
        }

        [Test]
        public void LocalizedVersionAndBalanceNotesIdentifyDevelopmentBuildAndRecordedValues()
        {
            Assert.That(UiText.English("AccountDevelopmentVersion", "0.1.0"), Is.EqualTo("Development build 0.1.0"));
            Assert.That(UiText.Format("AccountDevelopmentVersion", true, "0.1.0"), Is.EqualTo("개발 빌드 0.1.0"));
            Assert.That(UiText.English("UpdatesMedicHealing"), Does.Contain("60/90/120/150").And.Contain("150/200/250/300"));
            Assert.That(UiText.Format("UpdatesMedicHealing", true), Does.Contain("60/90/120/150").And.Contain("150/200/250/300"));
        }

        private static SurvivalMatchRecord Record(WeatherDifficulty difficulty, EvacuationOutcome outcome) => new()
        {
            runId = Guid.NewGuid().ToString("N"), difficulty = difficulty, elapsedMilliseconds = 3000000,
            finalWave = 10, endedUtcTicks = DateTime.UtcNow.Ticks, outcome = outcome,
            members = new[]
            {
                new MatchMemberRecord { id = 1, role = "rifleman", level = 5,
                    state = outcome == EvacuationOutcome.Failed ? EvacuationMemberState.Missing : EvacuationMemberState.Extracted },
                new MatchMemberRecord { id = 2, role = "medic", level = 5,
                    state = outcome == EvacuationOutcome.All ? EvacuationMemberState.Extracted : EvacuationMemberState.Missing }
            }
        };
    }
}
