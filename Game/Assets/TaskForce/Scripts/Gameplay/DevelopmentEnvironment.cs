using System;
using UnityEngine;

namespace TaskForce.Rts
{
    // QA16 uses the map's ordinary environment rules without creating an encounter.
    internal sealed class DevelopmentEnvironment
    {
        private static readonly VisionSettings TrainingVision = MatchCoreRules.ForMapVision(new VisionSettings());
        private readonly int seed;
        private readonly MapEnvironmentTime time;
        private SilenceAuraMarker silence;
        internal bool HasSilenceMarker => silence.active;
        internal bool SuppressesNewSkillsAt(Vector3 point) => silence.Covers(point);

        internal void SetSilenceMarker(Vector3? center) =>
            silence = center is Vector3 point ? new SilenceAuraMarker { active = true, center = point } : default;
        internal Map01Layout Map { get; }
        internal WorldClock World => time.World;
        internal WeatherCycle Weather => time.Weather;
        internal double Elapsed => Weather.Snapshot.elapsed;
        internal WindState Wind => time.WindAt(Elapsed);
        internal double WindRemaining => time.WindRemaining(Elapsed);

        internal DevelopmentEnvironment(Map01Layout map, int seed, bool permanentNight, int? windIntervalSeconds = null,
            WeatherState? savedWeather = null)
        {
            this.seed = seed;
            Map = map;
            time = new MapEnvironmentTime(seed, map.weather, map.regions, map.regionalWeather.warningSeconds, permanentNight,
                windIntervalSeconds: windIntervalSeconds ?? map.WindPeriod, worldDaySeconds: map.WorldDayPeriod,
                daylightSchedule: map.daylightSchedule, savedWeather: savedWeather, explorationVision: map.ExplorationVision);
        }

        internal double ResourceStep(double seconds)
        {
            var weather = Weather.Active;
            if (weather.Effect.healthLossPerSecond > 0 || weather.Effect.energyLossPerSecond > 0)
                return Math.Min(seconds, Math.Min(1, weather.Remaining));
            return Math.Min(seconds, Weather.ToNextRoll);
        }

        internal (double HealthLoss, double EnergyLoss) Advance(double seconds)
        {
            World.Advance(seconds);
            return Weather.Advance(seconds);
        }

        internal float ExplorationRange(int floor, float nightSightBonus = 0, float leaderSightBonus = 0, float? daySight = null) =>
            Mathf.Max(0, TrainingVision.ExplorationRangeAtFloor(floor, World) + Weather.Sight + leaderSightBonus +
                (World.IsNight ? nightSightBonus : (daySight ?? TrainingVision.groundFloorRange) - TrainingVision.groundFloorRange));

        internal float WalkSpeed(float baseSpeed, Vector3 heading, float resistance = 0)
        {
            float adjustment = MapEnvironmentTime.MovementAdjustment(Weather.Movement, Wind.MovementPenalty(heading), resistance);
            return Mathf.Max(0, baseSpeed + adjustment * Map01Layout.MetersPerSecondPerStat);
        }

        internal DevelopmentEnvironmentCheckpoint Capture() => new()
        {
            Seed = seed, World = World.Snapshot, Weather = Weather.Snapshot, Wind = Wind, Silence = silence
        };

        internal static DevelopmentEnvironment Restore(Map01Layout map, DevelopmentEnvironmentCheckpoint saved)
        {
            if (saved == null || map == null || saved.Weather.ended || !saved.Wind.ValidFor(saved.Seed, saved.Weather.elapsed) ||
                !saved.Silence.Valid ||
                (saved.Silence.active && !map.Bounds.Contains(MapRoute.Flat(saved.Silence.center)))) return null;
            var environment = new DevelopmentEnvironment(map, saved.Seed, saved.World.permanentNight,
                saved.Wind.IntervalSeconds, saved.Weather)
            {
                silence = saved.Silence
            };
            if (!environment.time.TryPreview(saved.World, saved.Weather, out var world, out var weather)) return null;
            environment.time.World = world;
            environment.time.Weather = weather;
            return environment;
        }
    }

    [Serializable]
    internal sealed class DevelopmentEnvironmentCheckpoint
    {
        internal int Seed;
        internal WorldTimeState World;
        internal WeatherState Weather;
        [System.Runtime.Serialization.OptionalField] internal WindState Wind;
        // Earlier version 18 files omit this field. The default marker is inactive.
        [System.Runtime.Serialization.OptionalField]
        internal SilenceAuraMarker Silence;
    }
}
