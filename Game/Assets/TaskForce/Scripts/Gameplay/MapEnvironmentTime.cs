using System;

namespace TaskForce.Rts
{
    internal sealed class MapEnvironmentTime
    {
        private const int WorldSeedSalt = 0x3a6d19, WeatherSeedSalt = 0x48cbe6;
        private readonly int weatherSeed;
        private readonly WindCycle wind;
        internal WorldClock World { get; set; }
        internal WeatherCycle Weather { get; set; }

        internal MapEnvironmentTime(int seed, WeatherSettings settings, Map01Layout.Region[] regions, double regionalWarningSeconds,
            bool permanentNight = false, WeatherDifficulty? difficulty = null,
            int windIntervalSeconds = WindCycle.IntervalSeconds, int worldDaySeconds = WorldClock.CycleSeconds,
            WeatherState? savedWeather = null, DaylightSchedule daylightSchedule = default,
            ExplorationVisionTuning explorationVision = default)
        {
            weatherSeed = seed ^ WeatherSeedSalt;
            World = new WorldClock(new Random(seed ^ WorldSeedSalt), permanentNight, worldDaySeconds,
                daylightSchedule, explorationVision);
            Weather = new WeatherCycle(settings, weatherSeed, regions, regionalWarningSeconds, difficulty,
                savedWeather is { plannedIntervalSeconds: >= 300 } plan ? plan.plannedIntervalSeconds : null,
                savedWeather?.plannedWeights,
                savedWeather.HasValue ? savedWeather.Value.plannedEffects ?? WeatherEffectTuning.Defaults() : null);
            wind = new WindCycle(seed, windIntervalSeconds);
        }

        internal static float MovementAdjustment(float weather, float headwind, float resistance)
        {
            float penaltyFactor = 1 - UnityEngine.Mathf.Clamp01(resistance);
            return (weather < 0 ? weather * penaltyFactor : weather) - headwind * penaltyFactor;
        }

        internal WindState WindAt(double elapsed) => wind.At(elapsed);
        internal double WindRemaining(double elapsed) => wind.Remaining(elapsed);

        internal bool TryPreview(WorldTimeState savedWorld, WeatherState savedWeather, out WorldClock world, out WeatherCycle weather)
        {
            world = null;
            weather = null;
            if (savedWeather.seed != weatherSeed) return false;
            var worldPreview = World.PreviewCopy();
            var weatherPreview = Weather.PreviewCopy();
            if (!worldPreview.TryRestore(savedWorld) || !weatherPreview.TryRestore(savedWeather)) return false;
            world = worldPreview;
            weather = weatherPreview;
            return true;
        }
    }
}
