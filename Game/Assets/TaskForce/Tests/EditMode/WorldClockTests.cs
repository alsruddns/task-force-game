using System;
using NUnit.Framework;
using UnityEngine;

namespace TaskForce.Rts.Tests
{
    public sealed class WorldClockTests
    {
        private static WorldClock ClockAt(double hour, bool permanentNight = false)
        {
            var clock = new WorldClock(new System.Random(3103), permanentNight);
            Assert.That(clock.TryRestore(WorldTimeState.At(WorldClock.AtHour(hour), permanentNight)), Is.True);
            return clock;
        }

        [Test]
        public void SeedReproducesInitialTimeAndMidnightWrapsIn900Seconds()
        {
            var clock = new WorldClock(new System.Random(3103));
            var replay = new WorldClock(new System.Random(3103));
            var other = new WorldClock(new System.Random(3104));
            Assert.That(clock.Snapshot.cycleSeconds, Is.GreaterThanOrEqualTo(0).And.LessThan(900));
            Assert.That(replay.Snapshot.cycleSeconds, Is.EqualTo(clock.Snapshot.cycleSeconds));
            Assert.That(other.Snapshot.cycleSeconds, Is.Not.EqualTo(clock.Snapshot.cycleSeconds));

            Assert.That(clock.TryRestore(WorldTimeState.At(899.875)), Is.True);
            Assert.That(clock.MinuteOfDay, Is.EqualTo(23 * 60 + 59));
            clock.Advance(.125);
            Assert.That(clock.MinuteOfDay, Is.Zero);
            Assert.That(clock.IsNight, Is.True);
            clock.Advance(900);
            Assert.That(clock.Snapshot.cycleSeconds, Is.Zero);
        }

        [Test]
        public void DayAndNightEachLast450Seconds()
        {
            var clock = ClockAt(6);
            Assert.That(clock.IsNight, Is.False);
            Assert.That(clock.MinuteOfDay, Is.EqualTo(360));
            clock.Advance(449.875);
            Assert.That(clock.IsNight, Is.False);
            clock.Advance(.125);
            Assert.That(clock.IsNight, Is.True);
            Assert.That(clock.MinuteOfDay, Is.EqualTo(1080));
            clock.Advance(450);
            Assert.That(clock.IsNight, Is.False);
            Assert.That(clock.MinuteOfDay, Is.EqualTo(360));
        }

        [Test]
        public void SunriseAndSunsetEachInterpolateOver75Seconds()
        {
            CheckInterval(5, 0, 1);
            CheckInterval(17, 1, 0);
            Assert.That(ClockAt(12).Daylight, Is.EqualTo(1));
            Assert.That(ClockAt(1).Daylight, Is.Zero);

            static void CheckInterval(int hour, float start, float end)
            {
                var clock = ClockAt(hour);
                Assert.That(clock.Daylight, Is.EqualTo(start));
                clock.Advance(18.75);
                Assert.That(clock.Daylight, Is.EqualTo(start + (end - start) * .15625f));
                clock.Advance(18.75);
                Assert.That(clock.Daylight, Is.EqualTo(.5f));
                clock.Advance(37.5);
                Assert.That(clock.Daylight, Is.EqualTo(end));
            }
        }

        [TestCase(0, 6, false)]
        [TestCase(90, 12, false)]
        [TestCase(180, 18, true)]
        [TestCase(285, 21, true)]
        [TestCase(390, 0, true)]
        [TestCase(495, 3, true)]
        public void LegacyOffsetMigratesOnceInsideTheOriginalPhase(double legacy, double hour, bool night)
        {
            var clock = ClockAt(0);
            var old = new WorldTimeState(legacy);
            Assert.That(clock.TryRestore(old), Is.True);
            Assert.That(old.version, Is.EqualTo(WorldTimeState.LegacyVersion));
            Assert.That(clock.IsNight, Is.EqualTo(night));
            Assert.That(clock.Snapshot.cycleSeconds, Is.EqualTo(WorldClock.AtHour(hour)));
            var saved = JsonUtility.FromJson<WorldTimeState>(JsonUtility.ToJson(clock.Snapshot));
            Assert.That(saved.version, Is.EqualTo(WorldTimeState.CurrentVersion));
            Assert.That(clock.TryRestore(saved), Is.True);
            Assert.That(clock.Snapshot.cycleSeconds, Is.EqualTo(WorldClock.AtHour(hour)));
        }

        [Test]
        public void PermanentNightSurvivesMigrationAndInvalidStatesDoNotReplaceTheClock()
        {
            var clock = ClockAt(0);
            Assert.That(clock.TryRestore(new WorldTimeState(90, true)), Is.True);
            Assert.That(clock.IsNight, Is.True);
            Assert.That(clock.Daylight, Is.Zero);
            clock.Advance(900);
            clock.Advance(0);
            Assert.That(clock.Snapshot.cycleSeconds, Is.EqualTo(450));
            Assert.That(clock.TryRestore(default), Is.False);
            Assert.That(clock.TryRestore(WorldTimeState.At(double.NaN)), Is.False);
            Assert.That(clock.TryRestore(new WorldTimeState(600)), Is.False);
            Assert.That(clock.TryRestore(WorldTimeState.At(900)), Is.False);
            Assert.That(clock.Snapshot.cycleSeconds, Is.EqualTo(450));

            Assert.That(clock.TryRestore(new WorldTimeState(BitConverter.Int64BitsToDouble(BitConverter.DoubleToInt64Bits(180) - 1))), Is.True);
            Assert.That(clock.IsNight, Is.False);
            Assert.That(clock.TryRestore(new WorldTimeState(BitConverter.Int64BitsToDouble(BitConverter.DoubleToInt64Bits(600) - 1))), Is.True);
            Assert.That(clock.IsNight, Is.True);
        }
    }
}
