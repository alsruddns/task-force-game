using System;
using System.Collections.Generic;
using UnityEngine;

namespace TaskForce.Rts
{
    [Serializable]
    public sealed class RegionalWeatherSettings
    {
        [Min(1)] public float regionWidth = Map01Layout.SectorSize;
        [Min(0)] public float warningSeconds = 10;
        [Min(0.01f)] public float tornadoMoveStat = 3;
        [Min(0.01f)] public float tornadoRadius = 15;
        [Min(0)] public float tornadoDamage = 100;
        [Min(0)] public float earthquakeDamagePerLevel = 50;

        internal bool Valid => float.IsFinite(regionWidth) && regionWidth > tornadoRadius * 2 &&
            float.IsFinite(warningSeconds) && warningSeconds >= 0 &&
            float.IsFinite(tornadoMoveStat) && tornadoMoveStat > 0 &&
            float.IsFinite(tornadoRadius) && tornadoRadius > 0 &&
            float.IsFinite(tornadoDamage) && tornadoDamage >= 0 &&
            float.IsFinite(earthquakeDamagePerLevel) && earthquakeDamagePerLevel >= 0;
    }

    internal sealed class RegionalWeather
    {
        private const int MaxLevel = 4;
        private const float SampleSeconds = .05f;
        private readonly RegionalWeatherSettings settings;
        private readonly Dictionary<string, Rect> regions = new(StringComparer.Ordinal);
        private readonly Path[] paths = new Path[MaxLevel];
        private readonly Vector2[] positions = new Vector2[MaxLevel];
        private string sampledRegion;
        private int sampledSeed, activeCount;
        internal IReadOnlyList<Vector2> Positions => positions;
        internal int ActiveCount => activeCount;
        internal Rect MapBounds { get; }

        internal RegionalWeather(RegionalWeatherSettings settings, Rect mapBounds, Map01Layout.Region[] mapRegions)
        {
            if (settings == null || !settings.Valid) throw new ArgumentException("Invalid regional weather settings.");
            this.settings = settings;
            MapBounds = mapBounds;
            var half = Vector2.one * (settings.regionWidth * .5f);
            foreach (var region in mapRegions)
            {
                if (string.IsNullOrWhiteSpace(region.id) || !mapBounds.Contains(region.center)) continue;
                Vector2 min = Vector2.Max(mapBounds.min, region.center - half);
                Vector2 max = Vector2.Min(mapBounds.max, region.center + half);
                if (max.x - min.x <= settings.tornadoRadius * 2 || max.y - min.y <= settings.tornadoRadius * 2) continue;
                regions.TryAdd(region.id, Rect.MinMaxRect(min.x, min.y, max.x, max.y));
            }
        }

        internal bool TryBounds(string id, out Rect bounds)
        {
            bounds = default;
            return id != null && regions.TryGetValue(id, out bounds);
        }

        internal double EarthquakeDamage(int level, double seconds) => settings.earthquakeDamagePerLevel * level * seconds;

        internal void Sample(WeatherCycle.WeatherEvent weather, double age)
        {
            if (weather.Kind != WeatherKind.Tornado || !TryBounds(weather.RegionId, out var bounds))
            {
                activeCount = 0;
                return;
            }
            activeCount = weather.Level;
            if (sampledRegion != weather.RegionId || sampledSeed != weather.PathSeed)
            {
                sampledRegion = weather.RegionId;
                sampledSeed = weather.PathSeed;
                Array.Clear(paths, 0, paths.Length);
            }
            float margin = settings.tornadoRadius;
            var patrol = Rect.MinMaxRect(bounds.xMin + margin, bounds.yMin + margin,
                bounds.xMax - margin, bounds.yMax - margin);
            for (int i = 0; i < activeCount; i++)
            {
                paths[i] ??= new Path(patrol, settings.tornadoMoveStat * Map01Layout.MetersPerSecondPerStat,
                    new System.Random(unchecked(sampledSeed ^ (i * 0x14f21a3))));
                positions[i] = paths[i].At(age);
            }
        }

        internal double ContactDamage(Vector2 point, Rect bounds, double seconds) =>
            IsTouching(point, bounds) ? settings.tornadoDamage * seconds : 0;

        private bool IsTouching(Vector2 point, Rect bounds)
        {
            if (!bounds.Contains(point)) return false;
            float threshold = settings.tornadoRadius * settings.tornadoRadius;
            for (int i = 0; i < activeCount; i++)
                if ((positions[i] - point).sqrMagnitude <= threshold) return true;
            return false;
        }

        internal double SampleStep(double remaining) => Math.Min(remaining, SampleSeconds);

        private sealed class Path
        {
            private readonly Rect bounds;
            private readonly float speed;
            private readonly System.Random random;
            private readonly List<(Vector2 Point, double Time)> route = new();

            internal Path(Rect bounds, float speed, System.Random random)
            {
                this.bounds = bounds;
                this.speed = speed;
                this.random = random;
                route.Add((NextPoint(), 0));
            }

            internal Vector2 At(double age)
            {
                while (route.Count < 2 || route[^1].Time < age)
                {
                    var prior = route[^1];
                    var point = NextPoint();
                    route.Add((point, prior.Time + Math.Max(.0001, Vector2.Distance(prior.Point, point) / speed)));
                }

                int low = 1;
                int high = route.Count - 1;
                while (low < high)
                {
                    int middle = (low + high) / 2;
                    if (route[middle].Time < age) low = middle + 1;
                    else high = middle;
                }
                var from = route[low - 1];
                var to = route[low];
                return Vector2.Lerp(from.Point, to.Point, (float)((age - from.Time) / (to.Time - from.Time)));
            }

            private Vector2 NextPoint() => new(
                (float)(bounds.xMin + random.NextDouble() * bounds.width),
                (float)(bounds.yMin + random.NextDouble() * bounds.height));
        }
    }
}
