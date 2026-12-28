using NUnit.Framework;
using UnityEngine;

namespace TaskForce.Rts.Tests
{
    public sealed class RegionalWeatherTests
    {
        private static readonly Map01Layout.Region[] District = { new("center", 0, 0) };

        private static WeatherCycle Fixed(WeatherKind kind, int level) => new(new WeatherSettings
            { options = new WeatherOptions { fixedKind = kind, fixedLevel = level } }, 123, District);

        [Test]
        public void FirstAndScheduledWarningsLeadByTenSecondsAndEffectsExpire()
        {
            var clock = Fixed(WeatherKind.Earthquake, 3);
            Assert.That(clock.Warning.Remaining, Is.EqualTo(10));
            Assert.That(clock.Active.Kind, Is.EqualTo(WeatherKind.None));
            clock.Advance(9.5);
            double active = 0;
            clock.Advance(1, (value, seconds) => active += seconds);
            Assert.That(active, Is.EqualTo(.5));
            Assert.That(clock.Active.Remaining, Is.EqualTo(179.5));
            clock.Advance(179.5, (value, seconds) => active += seconds);
            Assert.That(active, Is.EqualTo(180));
            Assert.That(clock.Active.Kind, Is.EqualTo(WeatherKind.None));
            clock.Advance(399);
            Assert.That(clock.Warning.Kind, Is.EqualTo(WeatherKind.None));
            clock.Advance(1);
            Assert.That(clock.Warning.Remaining, Is.EqualTo(10));
            var upcoming = clock.Warning;
            clock.Advance(10);
            Assert.That(clock.Active.RegionId, Is.EqualTo(upcoming.RegionId));
            Assert.That(clock.Active.PathSeed, Is.EqualTo(upcoming.PathSeed));
            Assert.That(clock.Active.Remaining, Is.EqualTo(180));
            Assert.That(clock.Warning.Kind, Is.EqualTo(WeatherKind.None));
        }

        [TestCase(1)]
        [TestCase(2)]
        [TestCase(3)]
        [TestCase(4)]
        public void TornadoRouteRestoresDeterministicallyAndStaysInsideRegion(int level)
        {
            var map = new Rect(-100, -100, 200, 200);
            var runtime = new RegionalWeather(new(), map, District);
            var clock = Fixed(WeatherKind.Tornado, level);
            clock.Advance(10);
            var active = clock.Active;
            runtime.Sample(active, 0);
            var origin = runtime.Positions[0];
            runtime.Sample(active, .01);
            Assert.That(Vector2.Distance(origin, runtime.Positions[0]), Is.EqualTo(.30).Within(.001));
            Assert.That(runtime.ActiveCount, Is.EqualTo(level));

            var restored = new RegionalWeather(new(), map, District);
            for (int time = 1; time <= 180; time++)
            {
                runtime.Sample(active, time);
                restored.Sample(active, time);
                for (int i = 0; i < level; i++)
                {
                    Assert.That(map.Contains(runtime.Positions[i]), Is.True);
                    Assert.That(restored.Positions[i], Is.EqualTo(runtime.Positions[i]));
                }
            }
        }

        [Test]
        public void OverlappingTornadoesCountOnceAndOnlyWhileInRange()
        {
            var runtime = new RegionalWeather(new RegionalWeatherSettings { regionWidth = 31 },
                new Rect(-100, -100, 200, 200), District);
            var clock = Fixed(WeatherKind.Tornado, 4);
            clock.Advance(10);
            runtime.Sample(clock.Active, 0);
            Assert.That(runtime.TryBounds("center", out var bounds), Is.True);
            Assert.That(runtime.ContactDamage(Vector2.zero, bounds, .5), Is.EqualTo(50));
            Assert.That(runtime.ContactDamage(new Vector2(20, 0), bounds, .5), Is.Zero);
            Assert.That(runtime.EarthquakeDamage(4, .5), Is.EqualTo(100));
        }
    }
}
