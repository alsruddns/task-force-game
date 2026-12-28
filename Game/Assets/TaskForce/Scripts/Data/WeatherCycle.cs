using System;
using System.Linq;
using UnityEngine;

namespace TaskForce.Rts
{
    public enum WeatherDifficulty { Easy, Normal, Hard, Hell, Impossible }
    public enum WeatherKind { None, Clear, Fog, Snow, Thunderstorm, Tornado, Earthquake, Gust }

    [Serializable]
    public struct WeatherOptions
    {
        public WeatherDifficulty difficulty;
        public WeatherKind fixedKind;
        [Range(0, 4)] public int fixedLevel;

        internal bool IsValid => Enum.IsDefined(typeof(WeatherDifficulty), difficulty) &&
            Enum.IsDefined(typeof(WeatherKind), fixedKind) &&
            (WeatherCycle.IsRanked(fixedKind) ? fixedLevel >= 1 && fixedLevel <= 4 : fixedLevel == 0);
    }

    [Serializable]
    public sealed class WeatherSettings
    {
        [Min(300)] public int intervalSeconds = 600;
        public WeatherOptions options = new() { difficulty = WeatherDifficulty.Normal };
        public int[] easy = { 80, 10, 2, 2, 2, 2, 2 };
        public int[] normal = { 65, 10, 5, 5, 5, 5, 5 };
        public int[] hard = { 50, 20, 5, 5, 5, 5, 10 };
        public int[] hell = { 15, 25, 15, 15, 10, 10, 10 };
        public int[] impossible = { 5, 15, 15, 15, 20, 15, 15 };

        internal int[][] CopyValidatedWeights() =>
            new[] { easy, normal, hard, hell, impossible }.Select(row =>
            {
                if (row == null || row.Length != (int)WeatherKind.Gust ||
                    row.Any(weight => weight is < 0 or > 100) || row.Sum() != 100)
                    throw new ArgumentException("Each weather weight row must have seven entries totaling 100.");
                return (int[])row.Clone();
            }).ToArray();
    }

    [Serializable]
    internal struct WeatherState
    {
        internal const int CurrentVersion = 1;
        public int version;
        public int seed;
        public double elapsed;
        public WeatherOptions options;
    }

    internal sealed class WeatherCycle
    {
        internal readonly struct WeatherEvent
        {
            internal readonly WeatherKind Kind;
            internal readonly int Level;
            internal readonly string RegionId;
            internal readonly double Remaining;

            internal WeatherEvent(WeatherKind kind, int level, string regionId, double remaining)
            {
                Kind = kind;
                Level = level;
                RegionId = regionId;
                Remaining = remaining;
            }
        }

        private readonly struct WeatherRule
        {
            internal readonly int Duration;
            internal readonly float Sight, Move;
            internal readonly double Accuracy, HealthLoss, EnergyLoss;

            internal WeatherRule(int duration, float sight = 0, float move = 0, double accuracy = 0,
                double healthLoss = 0, double energyLoss = 0)
            {
                Duration = duration;
                Sight = sight;
                Move = move;
                Accuracy = accuracy;
                HealthLoss = healthLoss;
                EnergyLoss = energyLoss;
            }
        }

        private static readonly WeatherRule[] Rules =
        {
            default,
            new(300, sight: 100),
            new(300, sight: -50),
            new(300, move: -.1f, healthLoss: .5),
            new(180, accuracy: -.20, energyLoss: 1),
            new(180), new(180), new(180)
        };

        private readonly int interval;
        private readonly int[][] weights;
        private readonly string[] regions;
        private WeatherState state;
        private int intervalIndex;
        private WeatherKind kind;
        private int level;
        private string regionId;

        internal WeatherCycle(WeatherSettings settings, int seed, Map01Layout.Region[] regions)
        {
            if (settings == null || settings.intervalSeconds < 300 || !settings.options.IsValid)
                throw new ArgumentException("Invalid weather settings.");
            interval = settings.intervalSeconds;
            weights = settings.CopyValidatedWeights();
            this.regions = (regions ?? Array.Empty<Map01Layout.Region>()).Select(region => region.id)
                .Where(id => !string.IsNullOrWhiteSpace(id)).Distinct(StringComparer.Ordinal).ToArray();
            TryRestore(new WeatherState { version = WeatherState.CurrentVersion, seed = seed, options = settings.options });
        }

        internal static bool IsRanked(WeatherKind kind) => kind is WeatherKind.Tornado or WeatherKind.Earthquake or WeatherKind.Gust;
        private double IntervalStart => (double)intervalIndex * interval;
        private double End => IntervalStart + Rules[(int)kind].Duration;
        private double NextStart => IntervalStart + interval;
        internal double ToNextRoll => NextStart - state.elapsed;
        internal WeatherKind ActiveKind => state.elapsed < End ? kind : WeatherKind.None;
        internal WeatherEvent Active => ActiveKind == WeatherKind.None ? default : new(kind, level, regionId, End - state.elapsed);
        internal float Sight => Rules[(int)ActiveKind].Sight;
        internal float Movement => Rules[(int)ActiveKind].Move;
        internal double Accuracy => Rules[(int)ActiveKind].Accuracy;
        internal WeatherState Snapshot => state;

        internal bool TryRestore(WeatherState saved)
        {
            if (saved.version != WeatherState.CurrentVersion || !saved.options.IsValid || !double.IsFinite(saved.elapsed) ||
                saved.elapsed < 0 || saved.elapsed >= (double)int.MaxValue * interval) return false;
            state = saved;
            SelectInterval((int)(state.elapsed / interval));
            return true;
        }

        internal (double HealthLoss, double EnergyLoss) Advance(double delta)
        {
            double target = state.elapsed + delta;
            if (!double.IsFinite(target) || target <= state.elapsed || target >= (double)int.MaxValue * interval)
                return default;
            double health = 0, energy = 0;
            while (state.elapsed < target)
            {
                double segmentEnd = Math.Min(target, NextStart);
                double activeSeconds = Math.Max(0, Math.Min(segmentEnd, End) - state.elapsed);
                var rule = Rules[(int)kind];
                health += activeSeconds * rule.HealthLoss;
                energy += activeSeconds * rule.EnergyLoss;
                state.elapsed = segmentEnd;
                if (state.elapsed == NextStart) SelectInterval(intervalIndex + 1);
            }
            return (health, energy);
        }

        private void SelectInterval(int index)
        {
            intervalIndex = index;
            var random = new System.Random(unchecked(state.seed ^ (0x2492c81 * index)));
            var options = state.options;
            kind = options.fixedKind != WeatherKind.None ? options.fixedKind : Roll(options.difficulty, random.Next(100));
            level = IsRanked(kind) ? (options.fixedKind != WeatherKind.None ? options.fixedLevel : random.Next(1, 5)) : 0;
            regionId = (kind is WeatherKind.Tornado or WeatherKind.Earthquake) && regions.Length > 0
                ? regions[random.Next(regions.Length)] : null;
        }

        internal WeatherKind Roll(WeatherDifficulty difficulty, int value)
        {
            if (value is < 0 or >= 100) throw new ArgumentOutOfRangeException(nameof(value));
            var row = weights[(int)difficulty];
            for (int i = 0; i < row.Length; i++)
            {
                if (value < row[i]) return (WeatherKind)(i + 1);
                value -= row[i];
            }
            throw new InvalidOperationException("Invalid weather weight total.");
        }
    }
}
