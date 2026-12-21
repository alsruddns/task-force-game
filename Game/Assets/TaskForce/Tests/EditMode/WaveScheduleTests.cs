using NUnit.Framework;
using TaskForce.Rts;

namespace TaskForce.Tests.EditMode
{
    public sealed class WaveScheduleTests
    {
        [Test]
        public void WavesUseFixedDeadlines()
        {
            var schedule = new WaveSchedule(100, 5);
            Assert.That(schedule.Number, Is.Zero);
            Assert.That(schedule.SecondsUntilNext(100), Is.EqualTo(5));
            Assert.That(schedule.TryAdvance(104.99), Is.False);
            Assert.That(schedule.TryAdvance(105.2), Is.True);
            Assert.That(schedule.Number, Is.EqualTo(1));
            Assert.That(schedule.TryAdvance(109.99), Is.False);
            Assert.That(schedule.TryAdvance(110), Is.True);
            Assert.That(schedule.Number, Is.EqualTo(2));
            Assert.That(schedule.SecondsUntilNext(110), Is.EqualTo(5));
        }

        [Test]
        public void DelayedTickKeepsTheOriginalCadence()
        {
            var schedule = new WaveSchedule(0, 5);
            Assert.That(schedule.TryAdvance(11), Is.True);
            Assert.That(schedule.SecondsUntilNext(11), Is.Zero);
            Assert.That(schedule.TryAdvance(11), Is.True);
            Assert.That(schedule.TryAdvance(11), Is.False);
            Assert.That(schedule.SecondsUntilNext(11), Is.EqualTo(4));
        }

        [TestCase(0, 1)]
        [TestCase(-1, 1)]
        [TestCase(1, 0)]
        public void InvalidConfigurationCannotStart(float interval, int count)
        {
            var settings = new WaveSettings { intervalSeconds = interval, pointsPerWave = count };
            Assert.That(settings.IsValid, Is.False);
        }
    }
}
