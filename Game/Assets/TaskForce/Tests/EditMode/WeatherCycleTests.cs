using System;
using System.Linq;
using NUnit.Framework;
using UnityEngine;

namespace TaskForce.Rts.Tests
{
    public sealed class WeatherCycleTests
    {
        [Test]
        public void ActiveWeatherStatusShowsTheSharedResourceDrain()
        {
            var settings = new WeatherSettings { options = new WeatherOptions { fixedKind = WeatherKind.Thunderstorm } };
            var cycle = new WeatherCycle(settings, 12, null);
            Assert.That(PrototypeHud.FormatActiveWeatherStatus(cycle.Active, false), Does.Contain("MP −1/s"));
            Assert.That(PrototypeHud.FormatActiveWeatherStatus(cycle.Active, true), Does.Contain("MP 초당 −1"));
            Assert.That(cycle.Advance(1).EnergyLoss, Is.EqualTo(1));

            settings.options.fixedKind = WeatherKind.Snow;
            var snow = new WeatherCycle(settings, 12, null);
            string snowStatus = PrototypeHud.FormatActiveWeatherStatus(snow.Active, false);
            Assert.That(snowStatus, Does.Contain("HP −0.5/s"));
            Assert.That(snowStatus, Does.Not.Contain("MP"));
            Assert.That(snow.Advance(1).HealthLoss, Is.EqualTo(.5));

            settings.options.fixedKind = WeatherKind.Clear;
            var clear = new WeatherCycle(settings, 12, null);
            string clearStatus = PrototypeHud.FormatActiveWeatherStatus(clear.Active, false);
            Assert.That(clearStatus, Does.Not.Contain("HP").And.Not.Contain("MP"));
        }

        [TestCase(0, "Normal", 0f)]
        [TestCase(14, "Normal", 0f)]
        [TestCase(15, "Advisory", .05f)]
        [TestCase(21, "Advisory", .05f)]
        [TestCase(22, "Warning", .1f)]
        [TestCase(30, "Warning", .1f)]
        [TestCase(31, "Storm", .15f)]
        [TestCase(40, "Storm", .15f)]
        [TestCase(41, "Extreme", .2f)]
        [TestCase(55, "Extreme", .2f)]
        public void WindTiersAndCardinalMovementMatchThresholds(int speed, string tier, float penalty)
        {
            var headings = new[] { Vector3.forward, Vector3.right, Vector3.back, Vector3.left };
            for (int i = 0; i < headings.Length; i++)
            {
                var state = new WindState { direction = (WindDirection)i, speed = speed };
                Assert.That(state.Tier.ToString(), Is.EqualTo(tier));
                var incoming = headings[i];
                Assert.That(state.IncomingDirection, Is.EqualTo(incoming));
                Assert.That(state.HeadwindWalkPenalty, Is.EqualTo(penalty).Within(.0001));
                Assert.That(state.MovementPenalty(incoming), Is.EqualTo(penalty).Within(.0001));
                Assert.That(state.MovementPenalty(-incoming), Is.Zero);
                var across = headings[(i + 1) % headings.Length];
                Assert.That(state.MovementPenalty(across), Is.Zero);
                Assert.That(state.MovementPenalty(incoming + across), Is.Zero);
                Assert.That(state.MovementPenalty(Vector3.zero), Is.Zero);
            }
        }

        [TestCase(0, 180)]
        [TestCase(179.75, .25)]
        [TestCase(180, 180)]
        [TestCase(359.25, .75)]
        [TestCase(360, 180)]
        public void WindCountdownUsesTheSameBoundaryAsSampling(double elapsed, double remaining)
        {
            Assert.That(WindCycle.SecondsUntilChange(elapsed), Is.EqualTo(remaining));
        }

        [Test]
        public void WindBoundariesAreDeterministicAndDoNotShareTheWeatherStream()
        {
            var wind = new WindCycle(651);
            var otherWind = new WindCycle(651);
            var weather = new WeatherCycle(new WeatherSettings(), 651, null);
            var untouchedWeather = new WeatherCycle(new WeatherSettings(), 651, null);

            foreach (int interval in Enumerable.Range(0, 20))
            {
                double start = interval * 180;
                var state = wind.At(start);
                Assert.That(state.interval, Is.EqualTo(interval));
                Assert.That(state.speed, Is.InRange(0, 55));
                Assert.That((int)state.direction, Is.InRange(0, 3));
                Assert.That(wind.At(start + 179.999).Matches(state), Is.True);
                Assert.That(otherWind.At(start).Matches(state), Is.True);
                weather.Advance(180);
                untouchedWeather.Advance(180);
                Assert.That(weather.ActiveKind, Is.EqualTo(untouchedWeather.ActiveKind));
                Assert.That(weather.Snapshot.plannedInterval, Is.EqualTo(untouchedWeather.Snapshot.plannedInterval));
            }
            Assert.That(wind.At(180).Matches(new WindCycle(651).At(180)), Is.True);
        }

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
