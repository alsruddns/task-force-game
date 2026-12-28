using NUnit.Framework;

namespace TaskForce.Rts.Tests
{
    public sealed class MissionDialogueTests
    {
        [Test]
        public void PriorityWaitsForSystemWarningsDeduplicatesAndKeepsChronologicalOrder()
        {
            var queue = new MissionSubtitles();
            queue.AddImportant("start", "Leader");
            queue.AddImportant("start", "Leader");
            queue.AddImportant("rescue", "Leader");
            queue.ObserveSelection("a", ClassSkills.Radio, "Alex", "Radio Operator", 0, true);
            Assert.That(queue.Advance(0, true, true, true), Is.Null);
            Assert.That(queue.Advance(60, true, true, true), Is.Null);
            Assert.That(queue.Advance(60, false, true, true)?.Key, Is.EqualTo("start"));
            Assert.That(queue.Advance(61, true, true, true), Is.Null);
            Assert.That(queue.Advance(65, false, true, true)?.Key, Is.EqualTo("start"));
            Assert.That(queue.Advance(69, false, true, true)?.Key, Is.EqualTo("rescue"));
            Assert.That(queue.Advance(74, false, true, true), Is.Null);
        }

        [Test]
        public void OrdinarySpeechDoesNotQueueAndWasNotReplayedWhenToggledBackOn()
        {
            var queue = new MissionSubtitles();
            queue.ObserveSelection("radio", ClassSkills.Radio, "Alex", "Radio", 0, true);
            Assert.That(queue.Advance(0, false, true, true)?.Key, Is.EqualTo("DialogueRadioSelected"));
            queue.ObserveSelection("sniper", ClassSkills.Sniper, "Raven", "Sniper", 1, true);
            Assert.That(queue.Advance(1, false, false, true), Is.Null);
            queue.ObserveSelection("sniper", ClassSkills.Sniper, "Raven", "Sniper", 4, true);
            Assert.That(queue.Advance(4, false, true, true), Is.Null);
            queue.ObserveSelection("radio", ClassSkills.Radio, "Alex", "Radio", 5, true);
            Assert.That(queue.Advance(5, false, true, true), Is.Null, "Same line twice.");
            queue.ObserveSelection("sniper", ClassSkills.Sniper, "Raven", "Sniper", 7, true);
            Assert.That(queue.Advance(7, false, true, true)?.Key, Is.EqualTo("DialogueSniperSelected"));
            queue.AddImportant("critical", "Leader");
            Assert.That(queue.Advance(7, false, true, true)?.Key, Is.EqualTo("critical"));
            Assert.That(queue.Advance(8, false, true, false), Is.Null);
        }

        [Test]
        public void ResultAndCardUseApprovedTextOnlyWhenTheLeaderReturned()
        {
            var member = new MatchMemberRecord { id = 1, state = EvacuationMemberState.Extracted, leader = true };
            var match = new SurvivalMatchRecord { members = new[] { member }, outcome = EvacuationOutcome.All };
            Assert.That(MissionDialogue.ResultLine(match), Is.EqualTo("DialogueAllReturned"));
            Assert.That(OperationReturnCardText.Describe(match, member, null), Does.Contain(UiText.Get("DialogueAllReturned")));
            Assert.That(OperationReturnCardText.Describe(match, member, null, showDialogue: false),
                Does.Not.Contain(UiText.Get("DialogueAllReturned")));
            match.outcome = EvacuationOutcome.Partial;
            Assert.That(MissionDialogue.ResultLine(match), Is.EqualTo("DialoguePartial"));
            member.state = EvacuationMemberState.Missing;
            Assert.That(OperationReturnCardText.Describe(match, member, null), Does.Not.Contain(UiText.Get("DialoguePartial")));
            match.members[0] = member;
            Assert.That(MissionDialogue.ResultLine(match), Is.Null);
            Assert.That(UiText.Format("DialogueRadioSelected", true), Is.EqualTo("통신 보안! 통신 상태 양호하다고 알림."));
            Assert.That(UiText.English("DialogueSniperSelected"), Is.EqualTo("Target confirmed."));
        }
    }
}
