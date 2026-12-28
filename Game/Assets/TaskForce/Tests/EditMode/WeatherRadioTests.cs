using NUnit.Framework;
using UnityEngine;

namespace TaskForce.Rts.Tests
{
    public sealed class WeatherRadioTests
    {
        private static readonly Map01Layout.Region[] Regions = { new("forward-base", 0, 0), new("port", 30, 0) };

        private static WeatherCycle Fixed(WeatherKind kind, int level = 0) => new(new WeatherSettings
            { options = new WeatherOptions { fixedKind = kind, fixedLevel = level } }, 123, Regions);

        [TestCase(WeatherKind.Fog, 0)]
        [TestCase(WeatherKind.Tornado, 3)]
        [TestCase(WeatherKind.Earthquake, 4)]
        public void StartingWeatherIsImmediateAndScheduledWarningIdentifiesTheSameEvent(WeatherKind kind, int level)
        {
            var cycle = Fixed(kind, level);
            Assert.That(cycle.Active.Kind, Is.EqualTo(kind));
            Assert.That(cycle.Radio.Kind, Is.EqualTo(WeatherCycle.RadioMessageKind.Current));
            Assert.That(cycle.Radio.Interval, Is.Zero);
            Assert.That(cycle.Warning.Kind, Is.EqualTo(WeatherKind.None));
            cycle.Advance(8);
            Assert.That(cycle.Radio.Kind, Is.EqualTo(WeatherCycle.RadioMessageKind.None));
            cycle.Advance(531);
            Assert.That(cycle.Radio.Kind, Is.EqualTo(WeatherCycle.RadioMessageKind.None));
            cycle.Advance(1);
            var forecast = cycle.Radio;
            Assert.That(forecast.Kind, Is.EqualTo(WeatherCycle.RadioMessageKind.Forecast));
            Assert.That(forecast.Weather.Remaining, Is.EqualTo(60));
            Assert.That(cycle.Warning.Kind, Is.EqualTo(WeatherKind.None));
            cycle.Advance(50);
            Assert.That(cycle.Radio.Interval, Is.EqualTo(forecast.Interval));
            if (WeatherCycle.IsRegional(kind))
                Assert.That(cycle.Warning.RegionId, Is.EqualTo(forecast.Weather.RegionId));
            cycle.Advance(10);
            AssertSameWeather(cycle.Active, forecast.Weather);
            Assert.That(cycle.Radio.Kind, Is.EqualTo(WeatherCycle.RadioMessageKind.None));
            cycle.Advance(cycle.Active.Remaining);
            Assert.That(cycle.Active.Kind, Is.EqualTo(WeatherKind.None));
        }

        [Test]
        public void SavedForecastIsAuthoritativeAndRestoresItsCurrentDisplayWithoutReplay()
        {
            var original = new WeatherCycle(new WeatherSettings { normal = new[] { 0, 0, 0, 0, 0, 100, 0 } }, 212, Regions);
            original.Advance(550);
            var forecast = original.Radio;
            var saved = JsonUtility.FromJson<WeatherState>(JsonUtility.ToJson(original.Snapshot));
            var restored = new WeatherCycle(new WeatherSettings { normal = new[] { 100, 0, 0, 0, 0, 0, 0 } }, 11, Regions);
            Assert.That(restored.TryRestore(saved), Is.True);
            AssertSameWeather(restored.Radio.Weather, forecast.Weather);
            Assert.That(restored.Radio.Interval, Is.EqualTo(forecast.Interval));
            Assert.That(restored.Radio.Weather.Remaining, Is.EqualTo(50));
            restored.Advance(0);
            Assert.That(restored.Radio.Weather.Remaining, Is.EqualTo(50));
            restored.Advance(50);
            AssertSameWeather(restored.Active, forecast.Weather);
            Assert.That(restored.Radio.Kind, Is.EqualTo(WeatherCycle.RadioMessageKind.None));
            restored.Advance(540);
            Assert.That(restored.Radio.Weather.Kind, Is.EqualTo(WeatherKind.Clear));
        }

        [Test]
        public void TimeSkipShowsOnlyTheCurrentWeatherAndEndingClearsTheRadio()
        {
            var cycle = Fixed(WeatherKind.Fog);
            cycle.Advance(1205);
            Assert.That(cycle.Radio.Kind, Is.EqualTo(WeatherCycle.RadioMessageKind.Current));
            Assert.That(cycle.Radio.Interval, Is.EqualTo(2));
            Assert.That(cycle.Radio.Weather.Kind, Is.EqualTo(WeatherKind.Fog));
            var restored = Fixed(WeatherKind.Clear);
            Assert.That(restored.TryRestore(cycle.Snapshot), Is.True);
            Assert.That(restored.Radio.Interval, Is.EqualTo(2));
            restored.Advance(8);
            Assert.That(restored.Radio.Kind, Is.EqualTo(WeatherCycle.RadioMessageKind.None));
            restored.Advance(527);
            Assert.That(restored.Radio.Kind, Is.EqualTo(WeatherCycle.RadioMessageKind.Forecast));
            restored.EndMatch();
            restored.Advance(600);
            Assert.That(restored.Snapshot.elapsed, Is.EqualTo(1740));
            Assert.That(restored.Radio.Kind, Is.EqualTo(WeatherCycle.RadioMessageKind.None));
            Assert.That(restored.Warning.Kind, Is.EqualTo(WeatherKind.None));
        }

        [Test]
        public void RadioHasDistinctEnglishAndKoreanCurrentAndForecastText()
        {
            var cycle = Fixed(WeatherKind.Fog);
            Assert.That(PrototypeHud.FormatWeatherRadio(cycle.Radio, false), Is.EqualTo("Radio · Current battlefield weather: Fog."));
            Assert.That(PrototypeHud.FormatWeatherRadio(cycle.Radio, true), Is.EqualTo("통신 · 현재 전장 기상은 안개입니다."));
            cycle.Advance(540);
            Assert.That(PrototypeHud.FormatWeatherRadio(cycle.Radio, false), Is.EqualTo("Radio · Fog expected in 60s. Prepare."));
            Assert.That(PrototypeHud.FormatWeatherRadio(cycle.Radio, true), Is.EqualTo("통신 · 60초 후 안개 발생 예상. 대비하라."));
        }

        private static void AssertSameWeather(WeatherCycle.WeatherEvent observed, WeatherCycle.WeatherEvent forecast)
        {
            Assert.That((observed.Kind, observed.Level, observed.RegionId, observed.PathSeed),
                Is.EqualTo((forecast.Kind, forecast.Level, forecast.RegionId, forecast.PathSeed)));
        }
    }
}
