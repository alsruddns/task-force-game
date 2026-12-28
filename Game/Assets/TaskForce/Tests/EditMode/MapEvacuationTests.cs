using NUnit.Framework;
using UnityEngine;

namespace TaskForce.Rts.Tests
{
    public sealed class MapEvacuationTests
    {
        [Test]
        public void ProductionBoundariesRevealArriveAndClose()
        {
            Vector3 boat = new(30, 0, 10);
            var run = new MapEvacuation(new MapEvacuationSettings(), boat, "rescue-01");
            run.Advance(2699);
            Assert.That(run.Phase, Is.EqualTo(EvacuationPhase.Hidden));
            Assert.That(run.VisibleSite, Is.Null);
            Assert.That(run.SecondsLeft, Is.EqualTo(1));
            run.Advance(1);
            Assert.That(run.VisibleSite, Is.EqualTo(boat));
            Assert.That(run.VisibleSiteId, Is.EqualTo("rescue-01"));
            Assert.That(run.CanBoard, Is.False);
            run.Advance(299);
            Assert.That(run.CanBoard, Is.False);
            run.Advance(0);
            Assert.That(run.Elapsed, Is.EqualTo(2999));
            run.Advance(1);
            Assert.That(run.CanBoard, Is.True);
            Assert.That(run.SecondsLeft, Is.EqualTo(300));
            Assert.That(run.Advance(900), Is.EqualTo(300));
            Assert.That(run.DeadlineReached, Is.True);
            Assert.That(run.CanBoard, Is.False);
        }

        [TestCase(2, "All")]
        [TestCase(1, "Partial")]
        [TestCase(0, "Failed")]
        public void DeadlineRecordsExactlyOneImmutableResult(int extracted, string outcome)
        {
            var run = new MapEvacuation(new MapEvacuationSettings(), null, null);
            run.Advance(3000);
            Assert.That(run.CanBoard, Is.False);
            var roster = new[] {
                Member(extracted >= 1 ? EvacuationMemberState.Extracted : EvacuationMemberState.Missing),
                Member(extracted == 2 ? EvacuationMemberState.Extracted : EvacuationMemberState.Dead)
            };
            Assert.That(run.TryFinish(true, roster), Is.False);
            run.Advance(500);
            Assert.That(run.TryFinish(true, roster), Is.True);
            var result = run.Result;
            Assert.That(result.Outcome, Is.EqualTo(System.Enum.Parse<EvacuationOutcome>(outcome)));
            Assert.That(result.Extracted, Is.EqualTo(extracted));
            Assert.That(result.Elapsed, Is.EqualTo(3300));
            roster[0] = default;
            Assert.That(result.Members[0].Experience, Is.EqualTo(2.5m));
            Assert.That(run.Advance(120), Is.Zero);
            Assert.That(run.TryFinish(false, roster), Is.False);
            Assert.That(run.Result, Is.SameAs(result));
        }

        [Test]
        public void SquadWipeCanFinishBeforeReveal()
        {
            var run = new MapEvacuation(new MapEvacuationSettings(), Vector3.zero, "rescue-01");
            Assert.That(run.TryFinish(false, new[] { Member(EvacuationMemberState.Dead) }), Is.True);
            Assert.That(run.Result.Outcome, Is.EqualTo(EvacuationOutcome.Failed));
            Assert.That(run.Result.Dead, Is.EqualTo(1));
            Assert.That(run.VisibleSite, Is.Null);
        }

        private static EvacuationMemberResult Member(EvacuationMemberState state) =>
            new(1, "rifleman", "Rifleman", state, 3, 2.5m, 0);
    }
}
