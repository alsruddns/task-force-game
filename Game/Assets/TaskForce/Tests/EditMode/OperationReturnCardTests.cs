using System;
using NUnit.Framework;

namespace TaskForce.Rts.Tests
{
    public sealed class OperationReturnCardTests
    {
        [TestCase(EvacuationOutcome.All, EvacuationMemberState.Extracted, "ReturnCardAll")]
        [TestCase(EvacuationOutcome.Partial, EvacuationMemberState.Extracted, "ReturnCardExtracted")]
        [TestCase(EvacuationOutcome.Partial, EvacuationMemberState.Dead, "ReturnCardDead")]
        [TestCase(EvacuationOutcome.Partial, EvacuationMemberState.Missing, "ReturnCardMissing")]
        [TestCase(EvacuationOutcome.Failed, EvacuationMemberState.Dead, "ReturnCardDead")]
        [TestCase(EvacuationOutcome.Failed, EvacuationMemberState.Missing, "ReturnCardMissing")]
        public void PersonalStatusAndTeamOutcomeSelectTheCorrectLocalizedNote(
            object outcome, object member, string expected)
        {
            string key = OperationReturnCardText.NoteKey((EvacuationOutcome)outcome, (EvacuationMemberState)member);
            Assert.That(key, Is.EqualTo(expected));
            Assert.That(UiText.English(key), Is.Not.EqualTo(key));
            Assert.That(UiText.Format(key, true), Is.Not.EqualTo(UiText.English(key)));
        }

        [Test]
        public void DuplicateNamesWithDistinctIdsAndLegacyRecordsUseTheirOwnData()
        {
            var match = new SurvivalMatchRecord
            {
                endedUtcTicks = new DateTime(2026, 12, 26, 12, 0, 0, DateTimeKind.Utc).Ticks,
                elapsedMilliseconds = 300000, difficulty = WeatherDifficulty.Hard, outcome = EvacuationOutcome.Partial
            };
            var first = new MatchMemberRecord { id = 1, unitId = "persistent-1", name = "Claire", role = "medic", level = 8,
                state = EvacuationMemberState.Extracted };
            var second = new MatchMemberRecord { id = 2, unitId = "persistent-2", name = "Claire", role = "medic", level = 2,
                state = EvacuationMemberState.Missing };
            var stats = new MemberMatchStats { id = 1, aliveSeconds = 129, allyHp = 2400 };
            string card = OperationReturnCardText.Describe(match, first, stats);
            Assert.That(card, Does.Contain("persistent-1").And.Contain("2:09").And.Contain("2,400"));
            Assert.That(card, Does.Contain(UiText.Get("DifficultyHard")));
            Assert.That(card, Does.Contain(new DateTime(match.endedUtcTicks, DateTimeKind.Utc).ToLocalTime().ToString("yyyy-MM-dd HH:mm")));
            string other = OperationReturnCardText.Describe(match, second, stats);
            Assert.That(other, Does.Contain("persistent-2").And.Contain(UiText.Get("ReturnCardLevel", 2)));
            Assert.That(other, Does.Not.Contain("2,400"));
            second.unitId = null;
            string legacy = OperationReturnCardText.Describe(match, second, null);
            Assert.That(legacy, Does.Contain(UiText.Get("ReturnCardLegacyId", 2)).And.Contain(UiText.Get("ReturnCardLevel", 2)));
        }
    }
}
