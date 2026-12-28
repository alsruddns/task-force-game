using System;
using NUnit.Framework;

namespace TaskForce.Rts.Tests
{
    public sealed class CheckpointRandomTests
    {
        [Test]
        public void MixedRollsKeepSeedCompatibilityAndResumeExactly()
        {
            const int seed = 3103;
            var original = new Random(seed);
            var tracked = new CheckpointRandom(seed);
            for (int i = 0; i < 61; i++)
            {
                Assert.That(tracked.Next(100), Is.EqualTo(original.Next(100)));
                Assert.That(tracked.NextDouble(), Is.EqualTo(original.NextDouble()));
                Assert.That(tracked.Next(1, 13), Is.EqualTo(original.Next(1, 13)));
            }
            var restored = CheckpointRandom.FromCheckpoint(tracked.Snapshot);
            for (int i = 0; i < 30; i++)
            {
                Assert.That(restored.NextDouble(), Is.EqualTo(original.NextDouble()));
                Assert.That(restored.Next(5), Is.EqualTo(original.Next(5)));
            }
            Assert.That(CheckpointRandom.FromCheckpoint(new RandomCheckpoint { draws = -1 }), Is.Null);
        }
    }
}
