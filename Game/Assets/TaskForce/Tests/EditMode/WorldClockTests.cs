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
        public void MatchAndTrainingUseTheSameEnvironmentClockAndCheckpointInputs()
        {
            var map = ScriptableObject.CreateInstance<Map01Layout>();
            try
            {
                const int seed = 3103;
                map.weather.options.fixedKind = WeatherKind.Clear;
                var match = new MapEnvironmentTime(seed, map.weather, map.regions, map.regionalWeather.warningSeconds,
                    difficulty: WeatherDifficulty.Normal);
                var training = new DevelopmentEnvironment(map, seed, permanentNight: false);
                Assert.That(match.World.MinuteOfDay, Is.EqualTo(training.World.MinuteOfDay));
                Assert.That(training.Weather.Radio.Kind, Is.EqualTo(WeatherCycle.RadioMessageKind.Current));
                Assert.That(PrototypeHud.FormatWeatherRadio(match.Weather.Radio, true),
                    Is.EqualTo(DevelopmentRosterPanel.FormatTrainingWeatherNotice(training, true)));

                Assert.That(training.World.TryRestore(WorldTimeState.At(WorldClock.AtHour(21))), Is.True);
                Assert.That(training.ExplorationRange(1), Is.EqualTo(150 + training.Weather.Sight).Within(.001));
                var permanent = new DevelopmentEnvironment(map, seed, permanentNight: true);
                Assert.That(permanent.ExplorationRange(1), Is.EqualTo(100 + permanent.Weather.Sight));
                Assert.That(PrototypeHud.FormatWorldTime(permanent.World, true), Does.Contain("영구 야간"));

                training.Advance(539.75);
                Assert.That(training.Weather.Radio.Kind, Is.EqualTo(WeatherCycle.RadioMessageKind.None));
                Assert.That(training.WindRemaining, Is.EqualTo(.25));
                training.Advance(.25);
                var checkpoint = training.Capture();
                Assert.That(training.Weather.Radio.Kind, Is.EqualTo(WeatherCycle.RadioMessageKind.Forecast));
                Assert.That(training.Weather.Radio.Weather.Remaining, Is.EqualTo(60));
                Assert.That(training.Wind.interval, Is.EqualTo(3));
                Assert.That(training.WindRemaining, Is.EqualTo(180));
                Assert.That(match.TryPreview(checkpoint.World, checkpoint.Weather, out var world, out var weather), Is.True);
                var restored = DevelopmentEnvironment.Restore(map, checkpoint);
                Assert.That(restored, Is.Not.Null);
                Assert.That(PrototypeHud.FormatWorldTime(world, false),
                    Is.EqualTo(PrototypeHud.FormatWorldTime(restored.World, false)));
                Assert.That(PrototypeHud.FormatWindStatus(match.WindAt(checkpoint.Weather.elapsed), false),
                    Is.EqualTo(PrototypeHud.FormatWindStatus(restored.Wind, false)));
                Assert.That(weather.Radio.Interval, Is.EqualTo(restored.Weather.Radio.Interval));
                Assert.That(restored.WalkSpeed(30, restored.Wind.IncomingDirection),
                    Is.EqualTo(30 - restored.Wind.HeadwindWalkPenalty * Map01Layout.MetersPerSecondPerStat).Within(.001));
                restored.Advance(60);
                Assert.That(restored.Weather.Active.Kind, Is.EqualTo(weather.Radio.Weather.Kind));
                Assert.That(restored.Weather.Radio.Kind, Is.EqualTo(WeatherCycle.RadioMessageKind.None));

                checkpoint.Weather.seed++;
                Assert.That(match.TryPreview(checkpoint.World, checkpoint.Weather, out _, out _), Is.False);
                Assert.That(DevelopmentEnvironment.Restore(map, checkpoint), Is.Null);
                Assert.That(match.Weather.Snapshot.elapsed, Is.Zero);
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(map);
            }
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

        [TestCase(0, 100, true)]
        [TestCase(3, 150, true)]
        [TestCase(5.5, 191.6666667, true)]
        [TestCase(6, 200, false)]
        [TestCase(12, 200, false)]
        [TestCase(17.5, 200, false)]
        [TestCase(18, 200, true)]
        [TestCase(21, 150, true)]
        public void ExplorationRangeUsesWorldTimeAndPreservesTheFloorBonus(double hour, double expected, bool night)
        {
            var clock = ClockAt(hour);
            var vision = MatchCoreRules.ForMapVision(new VisionSettings());
            Assert.That(clock.IsNight, Is.EqualTo(night));
            Assert.That(vision.ExplorationRangeAtFloor(1, clock), Is.EqualTo(expected).Within(.001));
            Assert.That(vision.ExplorationRangeAtFloor(3, clock), Is.EqualTo(expected + 100).Within(.001));
            if (hour == 17.5) Assert.That(clock.Daylight, Is.LessThan(1));
            if (hour == 5.5) Assert.That(clock.Daylight, Is.GreaterThan(0).And.LessThan(1));
        }

        [Test]
        public void ExplorationRemainsContinuousAtMidnightAndKeepsThePermanentNightValue()
        {
            var clock = ClockAt(0);
            var vision = MatchCoreRules.ForMapVision(new VisionSettings());
            Assert.That(clock.TryRestore(WorldTimeState.At(899.875)), Is.True);
            float before = vision.ExplorationRangeAtFloor(1, clock);
            clock.Advance(.125);
            Assert.That(clock.MinuteOfDay, Is.Zero);
            Assert.That(vision.ExplorationRangeAtFloor(1, clock), Is.EqualTo(100));
            clock.Advance(.125);
            Assert.That(vision.ExplorationRangeAtFloor(1, clock), Is.EqualTo(before).Within(.001));

            Assert.That(clock.TryRestore(WorldTimeState.At(0, permanentNight: true)), Is.True);
            Assert.That(vision.ExplorationRangeAtFloor(1, clock), Is.EqualTo(100));
            clock.Advance(450);
            Assert.That(clock.IsNight, Is.True);
            Assert.That(clock.Daylight, Is.Zero);
            Assert.That(vision.ExplorationRangeAtFloor(1, clock), Is.EqualTo(100));
            Assert.That(vision.ExplorationRangeAtFloor(3, clock), Is.EqualTo(200));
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
