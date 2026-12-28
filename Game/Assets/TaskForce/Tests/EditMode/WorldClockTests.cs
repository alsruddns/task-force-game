using NUnit.Framework;
using UnityEngine;

namespace TaskForce.Rts.Tests
{
    public sealed class WorldClockTests
    {
        [Test]
        public void SeedReproducesTheInitialTimeAndCycleWrapsAtBothBoundaries()
        {
            var settings = new WorldTimeSettings();
            var clock = new WorldClock(settings, new System.Random(3103));
            var replay = new WorldClock(settings, new System.Random(3103));
            var other = new WorldClock(settings, new System.Random(3104));
            Assert.That(clock.Snapshot.cycleSeconds, Is.InRange(0d, 599.999999d));
            Assert.That(replay.Snapshot.cycleSeconds, Is.EqualTo(clock.Snapshot.cycleSeconds));
            Assert.That(other.Snapshot.cycleSeconds, Is.Not.EqualTo(clock.Snapshot.cycleSeconds));

            Assert.That(clock.TryRestore(new WorldTimeState(179.75)), Is.True);
            Assert.That(clock.IsNight, Is.False);
            Assert.That(clock.SecondsToTransition, Is.EqualTo(.25));
            clock.Advance(.25);
            Assert.That(clock.IsNight, Is.True);
            Assert.That(clock.SecondsToTransition, Is.EqualTo(420));
            clock.Advance(1020);
            Assert.That(clock.Snapshot.cycleSeconds, Is.Zero);
            Assert.That(clock.IsNight, Is.False);
            Assert.That(clock.SecondsToTransition, Is.EqualTo(180));
        }

        [Test]
        public void SnapshotRestoresThePhaseAndPermanentNightAndRejectsInvalidVersions()
        {
            var clock = new WorldClock(new WorldTimeSettings(), new System.Random(17), permanentNight: true);
            Assert.That(clock.TryRestore(new WorldTimeState(30, true)), Is.True);
            var saved = JsonUtility.FromJson<WorldTimeState>(JsonUtility.ToJson(clock.Snapshot));
            var restored = new WorldClock(new WorldTimeSettings(), new System.Random(29));
            Assert.That(restored.TryRestore(saved), Is.True);
            Assert.That(restored.IsNight, Is.True);
            Assert.That(restored.SecondsToTransition, Is.Null);
            restored.Advance(30);
            Assert.That(restored.Snapshot.cycleSeconds, Is.EqualTo(60));
            restored.Advance(0);
            Assert.That(restored.Snapshot.cycleSeconds, Is.EqualTo(60));
            Assert.That(restored.TryRestore(default), Is.False);
            Assert.That(restored.TryRestore(new WorldTimeState(double.NaN)), Is.False);
            Assert.That(restored.TryRestore(new WorldTimeState(600)), Is.False);
            Assert.That(restored.Snapshot.cycleSeconds, Is.EqualTo(60));
        }
    }
}
