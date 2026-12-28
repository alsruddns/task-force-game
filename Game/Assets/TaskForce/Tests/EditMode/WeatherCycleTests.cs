using System;
using System.Linq;
using NUnit.Framework;
using UnityEngine;

namespace TaskForce.Rts.Tests
{
    public sealed class WeatherCycleTests
    {
        [TestCase(WeatherDifficulty.Easy, 80, 10, 2, 2, 2, 2, 2)]
        [TestCase(WeatherDifficulty.Normal, 65, 10, 5, 5, 5, 5, 5)]
        [TestCase(WeatherDifficulty.Hard, 50, 20, 5, 5, 5, 5, 10)]
        [TestCase(WeatherDifficulty.Hell, 15, 25, 15, 15, 10, 10, 10)]
        [TestCase(WeatherDifficulty.Impossible, 5, 15, 15, 15, 20, 15, 15)]
        public void EveryWeightedBucketMatchesGdd(WeatherDifficulty difficulty, params int[] counts)
        {
            var clock = new WeatherCycle(new WeatherSettings(), 0, null);
            var actual = new int[7];
            foreach (int roll in Enumerable.Range(0, 100)) actual[(int)clock.Roll(difficulty, roll) - 1]++;
            Assert.That(actual, Is.EqualTo(counts));
        }

        [Test]
        public void FixedSnowExpiresAndDoesNotDrainInTheGap()
        {
            var settings = new WeatherSettings { options = new WeatherOptions
                { difficulty = WeatherDifficulty.Impossible, fixedKind = WeatherKind.Snow } };
            var clock = new WeatherCycle(settings, 19, null);
            Assert.That(clock.Active.Kind, Is.EqualTo(WeatherKind.Snow));
            Assert.That(clock.Movement, Is.EqualTo(-.1f));
            Assert.That(clock.Advance(299), Is.EqualTo((149.5d, 0d)));
            Assert.That(clock.Advance(1), Is.EqualTo((.5d, 0d)));
            Assert.That(clock.Active.Kind, Is.EqualTo(WeatherKind.None));
            Assert.That(clock.Movement, Is.Zero);
            Assert.That(clock.Advance(300), Is.EqualTo((0d, 0d)));
            Assert.That(clock.Active.Kind, Is.EqualTo(WeatherKind.Snow));
            Assert.That(clock.Active.Remaining, Is.EqualTo(300));
        }

        [Test]
        public void RankedEventsAndRestorePreserveTheNextDeterministicRoll()
        {
            var settings = new WeatherSettings { normal = new[] { 0, 0, 0, 0, 40, 30, 30 } };
            var regions = new[] { new Map01Layout.Region("port", 0, 0), new Map01Layout.Region("research", 1, 0) };
            var first = new WeatherCycle(settings, 112, regions);
            var second = new WeatherCycle(settings, 112, regions);
            first.Advance(10);
            second.Advance(10);
            var seen = new System.Collections.Generic.HashSet<WeatherKind>();
            for (int i = 0; i < 10; i++)
            {
                Assert.That(first.Active, Is.EqualTo(second.Active));
                Assert.That(first.Active.Level, Is.InRange(1, 4));
                if (first.Active.Kind != WeatherKind.Gust)
                    Assert.That(first.Active.RegionId, Is.EqualTo("port").Or.EqualTo("research"));
                else Assert.That(first.Active.RegionId, Is.Null);
                seen.Add(first.Active.Kind);
                first.Advance(600);
                second.Advance(600);
            }
            Assert.That(seen.Count, Is.EqualTo(3));
            first.Advance(169);
            var saved = JsonUtility.FromJson<WeatherState>(JsonUtility.ToJson(first.Snapshot));
            var restored = new WeatherCycle(settings, 53, regions);
            Assert.That(restored.TryRestore(saved), Is.True);
            Assert.That(restored.Active, Is.EqualTo(first.Active));
            first.Advance(421);
            restored.Advance(421);
            Assert.That(restored.Active, Is.EqualTo(first.Active));
            Assert.That(restored.TryRestore(default), Is.False);
            Assert.Throws<ArgumentException>(() => new WeatherCycle(new WeatherSettings { hell = new int[7] }, 1, regions));
            Assert.Throws<ArgumentException>(() => new WeatherCycle(new WeatherSettings { options = new WeatherOptions
                { fixedKind = WeatherKind.Tornado, fixedLevel = 0 } }, 1, regions));
        }

        [Test]
        public void ThunderstormCountsOnlyActiveSecondsAcrossMultipleIntervals()
        {
            var settings = new WeatherSettings { options = new WeatherOptions { fixedKind = WeatherKind.Thunderstorm } };
            var clock = new WeatherCycle(settings, 9, null);
            Assert.That(clock.Advance(780), Is.EqualTo((0d, 360d)));
            Assert.That(clock.Accuracy, Is.Zero);
            Assert.That(clock.ToNextRoll, Is.EqualTo(420));
            Assert.That(clock.Advance(420), Is.EqualTo((0d, 0d)));
            Assert.That(clock.Accuracy, Is.EqualTo(-.20));
        }
    }
}
