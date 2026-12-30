using System;
using UnityEngine;

namespace TaskForce.Rts
{
    // QA16 uses the map's ordinary environment rules without creating an encounter.
    internal sealed class DevelopmentEnvironment
    {
        private const int WorldSeedSalt = 0x3a6d19, WeatherSeedSalt = 0x48cbe6;
        private static readonly VisionSettings TrainingVision = new()
        {
            groundFloorRange = MatchCoreRules.GroundVision,
            extraRangePerFloor = MatchCoreRules.VisionPerFloor
        };
        private readonly int seed;
        private readonly WindCycle wind;
        private SilenceAuraMarker silence;
        internal bool HasSilenceMarker => silence.active;
        internal bool SuppressesNewSkillsAt(Vector3 point) => silence.Covers(point);

        internal void SetSilenceMarker(Vector3? center) =>
            silence = center is Vector3 point ? new SilenceAuraMarker { active = true, center = point } : default;
        internal WorldClock World { get; }
        internal WeatherCycle Weather { get; }
        internal double Elapsed => Weather.Snapshot.elapsed;
        internal WindState Wind => wind.At(Elapsed);
        internal double WindRemaining => WindCycle.SecondsUntilChange(Elapsed);

        internal DevelopmentEnvironment(Map01Layout map, int seed, bool permanentNight)
        {
            this.seed = seed;
            World = new WorldClock(new System.Random(seed ^ WorldSeedSalt), permanentNight);
            Weather = new WeatherCycle(map.weather, seed ^ WeatherSeedSalt, map.regions,
                map.regionalWeather.warningSeconds);
            wind = new WindCycle(seed);
        }

        internal double ResourceStep(double seconds)
        {
            var weather = Weather.Active;
            if (weather.Kind is WeatherKind.Snow or WeatherKind.Thunderstorm)
                return Math.Min(seconds, Math.Min(1, weather.Remaining));
            return Math.Min(seconds, Weather.ToNextRoll);
        }

        internal (double HealthLoss, double EnergyLoss) Advance(double seconds)
        {
            World.Advance(seconds);
            return Weather.Advance(seconds);
        }

        internal float ExplorationRange(int floor, float nightSightBonus = 0, float leaderSightBonus = 0) =>
            Mathf.Max(0, TrainingVision.ExplorationRangeAtFloor(floor, World) + Weather.Sight + leaderSightBonus +
                (World.IsNight ? nightSightBonus : 0));

        internal float WalkSpeed(float baseSpeed, Vector3 heading)
        {
            float scale = Map01Layout.MetersPerSecondPerStat;
            return Mathf.Max(0, baseSpeed + (Weather.Movement - Wind.MovementPenalty(heading)) * scale);
        }

        internal DevelopmentEnvironmentCheckpoint Capture() => new()
        {
            Seed = seed, World = World.Snapshot, Weather = Weather.Snapshot, Silence = silence
        };

        internal static DevelopmentEnvironment Restore(Map01Layout map, DevelopmentEnvironmentCheckpoint saved)
        {
            if (saved == null || map == null || saved.Weather.ended ||
                saved.Weather.seed != (saved.Seed ^ WeatherSeedSalt) || !saved.Silence.Valid ||
                (saved.Silence.active && !map.Bounds.Contains(MapRoute.Flat(saved.Silence.center)))) return null;
            var environment = new DevelopmentEnvironment(map, saved.Seed, saved.World.permanentNight)
            {
                silence = saved.Silence
            };
            return environment.World.TryRestore(saved.World) && environment.Weather.TryRestore(saved.Weather)
                ? environment : null;
        }
    }

    [Serializable]
    internal sealed class DevelopmentEnvironmentCheckpoint
    {
        internal int Seed;
        internal WorldTimeState World;
        internal WeatherState Weather;
        // Earlier version 18 files omit this field. The default marker is inactive.
        [System.Runtime.Serialization.OptionalField]
        internal SilenceAuraMarker Silence;
    }
}
