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
    public struct WeatherEffectTuning
    {
        [Min(1)] public int durationSeconds;
        public float sight, move;
        [Min(0)] public float healthLossPerSecond, energyLossPerSecond;

        internal bool Valid(int interval) => durationSeconds > 0 && durationSeconds <= interval &&
            float.IsFinite(sight) && float.IsFinite(move) && CheckpointNumber.Time(healthLossPerSecond) &&
            CheckpointNumber.Time(energyLossPerSecond);

        internal static WeatherEffectTuning[] Defaults() => new WeatherEffectTuning[]
        {
            new() { durationSeconds = 300, sight = 100 },
            new() { durationSeconds = 300, sight = -50 },
            new() { durationSeconds = 300, move = -.1f, healthLossPerSecond = .5f },
            new() { durationSeconds = 180, energyLossPerSecond = 1 },
            new() { durationSeconds = 180 }, new() { durationSeconds = 180 }, new() { durationSeconds = 180 }
        };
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
        [Tooltip("Clear, Fog, Snow, Thunderstorm, Tornado, Earthquake, Gust.")]
        public WeatherEffectTuning[] effects = WeatherEffectTuning.Defaults();

        internal const int KindCount = (int)WeatherKind.Gust;
        internal const int DifficultyCount = (int)WeatherDifficulty.Impossible + 1;

        internal int[] CopyValidatedWeights()
        {
            var rows = new[] { easy, normal, hard, hell, impossible };
            if (rows.Any(row => row?.Length != KindCount))
                throw new ArgumentException("Each weather weight row must have seven entries.");
            var weights = rows.SelectMany(row => row).ToArray();
            if (!ValidWeights(weights))
                throw new ArgumentException("Each weather weight row must total 100 and contain only values from 0 to 100.");
            return weights;
        }

        internal static bool ValidEffects(WeatherEffectTuning[] values, int interval) =>
            values?.Length == KindCount && values.All(value => value.Valid(interval));

        internal static bool ValidWeights(int[] weights)
        {
            if (weights?.Length != KindCount * DifficultyCount) return false;
            for (int difficulty = 0; difficulty < DifficultyCount; difficulty++)
            {
                int total = 0;
                for (int kind = 0; kind < KindCount; kind++)
                {
                    int weight = weights[difficulty * KindCount + kind];
                    if ((uint)weight > 100) return false;
                    total += weight;
                }
                if (total != 100) return false;
            }
            return true;
        }
    }

    [Serializable]
    internal struct WeatherPlan
    {
        public WeatherKind kind;
        public int level;
        public string regionId;
        public int pathSeed;
    }

    [Serializable]
    internal struct WeatherState
    {
        internal const int CurrentVersion = 2;
        public int version;
        public int seed;
        public double elapsed;
        public WeatherOptions options;
        public bool ended;
        public int noticeInterval;
        public double noticeStartedAt;
        public bool hasPlans;
        public int plannedInterval, plannedSeed, plannedIntervalSeconds;
        public WeatherOptions plannedOptions;
        public WeatherPlan currentPlan, nextPlan;
        public int[] plannedWeights;
        [System.Runtime.Serialization.OptionalField] public WeatherEffectTuning[] plannedEffects;
        internal bool ValidEffectSnapshot => plannedEffects == null || WeatherSettings.ValidEffects(plannedEffects, plannedIntervalSeconds);
        internal bool HasWeightSnapshot => plannedWeights is { Length: > 0 };
        internal bool ValidWeightSnapshot => !HasWeightSnapshot || WeatherSettings.ValidWeights(plannedWeights);
    }

    internal sealed class WeatherCycle
    {
        private const int ForecastLeadSeconds = 60;
        private const int CurrentMessageSeconds = 8;

        internal enum RadioMessageKind { None, Current, Forecast }

        internal readonly struct RadioMessage
        {
            internal readonly RadioMessageKind Kind;
            internal readonly int Interval;
            internal readonly WeatherEvent Weather;
            internal RadioMessage(RadioMessageKind kind, int interval, WeatherEvent weather)
            {
                Kind = kind;
                Interval = interval;
                Weather = weather;
            }
        }

        internal readonly struct WeatherEvent
        {
            internal readonly WeatherKind Kind;
            internal readonly int Level;
            internal readonly string RegionId;
            internal readonly double Remaining;
            internal readonly double Age;
            internal readonly int PathSeed;
            internal readonly WeatherEffectTuning Effect;

            internal WeatherEvent(WeatherKind kind, int level, string regionId, double remaining, double age, int pathSeed,
                WeatherEffectTuning effect = default)
            {
                Kind = kind;
                Level = level;
                RegionId = regionId;
                Remaining = remaining;
                Age = age;
                PathSeed = pathSeed;
                Effect = effect;
            }
        }

        private readonly int interval;
        private int[] weights;
        private WeatherEffectTuning[] effects;
        private readonly string[] regions;
        private WeatherState state;
        private int intervalIndex;
        private WeatherPlan selected, next;
        private readonly double warningSeconds;

        internal WeatherCycle(WeatherSettings settings, int seed, Map01Layout.Region[] regions, double warningSeconds = 10,
            WeatherDifficulty? difficulty = null, int? savedInterval = null, int[] savedWeights = null,
            WeatherEffectTuning[] savedEffects = null)
        {
            var options = settings?.options ?? default;
            options.difficulty = difficulty ?? options.difficulty;
            interval = savedInterval ?? settings?.intervalSeconds ?? 0;
            if (settings == null || interval < 300 || !options.IsValid ||
                !double.IsFinite(warningSeconds) || warningSeconds < 0 || warningSeconds > interval - 180)
                throw new ArgumentException("Invalid weather settings.");
            this.warningSeconds = warningSeconds;
            if (savedWeights is { Length: > 0 })
            {
                if (!WeatherSettings.ValidWeights(savedWeights)) throw new ArgumentException("Invalid saved weather weights.");
                weights = (int[])savedWeights.Clone();
            }
            else weights = settings.CopyValidatedWeights();
            this.regions = (regions ?? Array.Empty<Map01Layout.Region>()).Select(region => region.id)
                .Where(id => !string.IsNullOrWhiteSpace(id)).Distinct(StringComparer.Ordinal).ToArray();
            var startingEffects = savedEffects ?? settings.effects ?? WeatherEffectTuning.Defaults();
            if (!TryRestore(new WeatherState { version = WeatherState.CurrentVersion, seed = seed, options = options,
                plannedIntervalSeconds = interval, plannedEffects = startingEffects }))
                throw new ArgumentException("Invalid weather effects. Supply seven valid entries within the weather interval.");
        }

        internal static bool IsRanked(WeatherKind kind) => kind is WeatherKind.Tornado or WeatherKind.Earthquake or WeatherKind.Gust;
        private double IntervalStart => (double)intervalIndex * interval;
        internal static bool IsRegional(WeatherKind kind) => kind is WeatherKind.Tornado or WeatherKind.Earthquake;
        private WeatherEffectTuning EffectFor(WeatherKind kind) => kind == WeatherKind.None ? default : effects[(int)kind - 1];
        private double End => IntervalStart + EffectFor(selected.kind).durationSeconds;
        private double NextStart => IntervalStart + interval;
        internal double Elapsed => state.elapsed;
        internal double ToNextRoll => NextStart - state.elapsed;

        internal (double Until, double NextInterval) SnowWindow(double elapsed)
        {
            int index = (int)(elapsed / interval);
            double start = (double)index * interval;
            var plan = index == intervalIndex ? selected : index == intervalIndex + 1 ? next : Choose(index);
            double until = !state.ended && plan.kind == WeatherKind.Snow ? start + EffectFor(plan.kind).durationSeconds : start;
            return (until, start + interval);
        }
        internal WeatherKind ActiveKind => state.elapsed < End ? selected.kind : WeatherKind.None;
        internal WeatherEvent Active => ActiveKind == WeatherKind.None ? default :
            new(selected.kind, selected.level, selected.regionId, End - state.elapsed, state.elapsed - IntervalStart,
                selected.pathSeed, EffectFor(selected.kind));
        private WeatherEvent Upcoming => new(next.kind, next.level, next.regionId, ToNextRoll, 0, next.pathSeed, EffectFor(next.kind));
        internal WeatherEvent Warning => !state.ended && ToNextRoll <= warningSeconds &&
            IsRegional(next.kind) && next.regionId != null ? Upcoming : default;

        internal RadioMessage Radio
        {
            get
            {
                if (state.ended) return default;
                if (ToNextRoll <= ForecastLeadSeconds)
                    return new(RadioMessageKind.Forecast, intervalIndex + 1, Upcoming);
                bool initial = intervalIndex == 0 && state.elapsed < CurrentMessageSeconds;
                bool skippedForecast = intervalIndex > 0 && state.noticeInterval == intervalIndex &&
                    state.elapsed < state.noticeStartedAt + CurrentMessageSeconds;
                return ActiveKind != WeatherKind.None && (initial || skippedForecast)
                    ? new(RadioMessageKind.Current, intervalIndex, Active) : default;
            }
        }
        internal float Sight => EffectFor(ActiveKind).sight;
        internal float Movement => EffectFor(ActiveKind).move;
        internal double Accuracy => ActiveKind == WeatherKind.Thunderstorm ? -.20 : 0;
        internal static GameDamageClassification DamageClassification(WeatherKind kind) => kind switch
        {
            WeatherKind.Snow or WeatherKind.Tornado or WeatherKind.Earthquake =>
                new(GameDamageType.Environmental, GameDamageSource.Environment, GameDamageApplication.Sustained, GameDamageShape.Area),
            _ => new(GameDamageType.None, GameDamageSource.Environment)
        };

        internal int[] CopyWeights() => (int[])weights.Clone();

        internal WeatherCycle PreviewCopy() => (WeatherCycle)MemberwiseClone();
        internal WeatherState Snapshot
        {
            get
            {
                var snapshot = state;
                snapshot.hasPlans = true;
                snapshot.plannedInterval = intervalIndex;
                snapshot.plannedIntervalSeconds = interval;
                snapshot.plannedSeed = state.seed;
                snapshot.plannedOptions = state.options;
                snapshot.currentPlan = selected;
                snapshot.nextPlan = next;
                snapshot.plannedWeights = CopyWeights();
                snapshot.plannedEffects = (WeatherEffectTuning[])effects.Clone();
                return snapshot;
            }
        }

        internal void EndMatch() => state.ended = true;

        internal bool TryRestore(WeatherState saved)
        {
            if (saved.version is not (1 or WeatherState.CurrentVersion) || !saved.options.IsValid ||
                !saved.ValidWeightSnapshot || (saved.plannedEffects != null && !WeatherSettings.ValidEffects(saved.plannedEffects, interval)) ||
                !double.IsFinite(saved.elapsed) || saved.elapsed < 0 ||
                saved.elapsed >= (double)int.MaxValue * interval) return false;

            int restoredInterval = (int)(saved.elapsed / interval);
            bool hasMatchingPlans = saved.version == WeatherState.CurrentVersion && saved.hasPlans &&
                saved.plannedInterval == restoredInterval && saved.plannedSeed == saved.seed &&
                saved.plannedOptions.Equals(saved.options);
            if (hasMatchingPlans && (saved.plannedIntervalSeconds != interval ||
                !ValidPlan(saved.currentPlan, saved.options) || !ValidPlan(saved.nextPlan, saved.options))) return false;
            if (saved.version == 1 || saved.noticeInterval != restoredInterval || !double.IsFinite(saved.noticeStartedAt) ||
                saved.noticeStartedAt < (double)restoredInterval * interval || saved.noticeStartedAt > saved.elapsed)
            {
                saved.noticeInterval = 0;
                saved.noticeStartedAt = 0;
            }

            if (saved.HasWeightSnapshot) weights = (int[])saved.plannedWeights.Clone();
            saved.version = WeatherState.CurrentVersion;
            state = saved;
            state.plannedWeights = null;
            state.plannedEffects = null;
            effects = saved.plannedEffects == null ? WeatherEffectTuning.Defaults() : (WeatherEffectTuning[])saved.plannedEffects.Clone();
            intervalIndex = restoredInterval;
            selected = hasMatchingPlans ? saved.currentPlan : Choose(restoredInterval);
            next = hasMatchingPlans ? saved.nextPlan : Choose(restoredInterval + 1);
            if (string.IsNullOrEmpty(selected.regionId)) selected.regionId = null;
            if (string.IsNullOrEmpty(next.regionId)) next.regionId = null;
            return true;
        }

        private bool ValidPlan(WeatherPlan plan, WeatherOptions options)
        {
            if (plan.kind is <= WeatherKind.None or > WeatherKind.Gust ||
                (IsRanked(plan.kind) ? plan.level is < 1 or > 4 : plan.level != 0) ||
                plan.pathSeed < 0 || (options.fixedKind != WeatherKind.None &&
                    (options.fixedKind != plan.kind || options.fixedLevel != plan.level))) return false;
            return IsRegional(plan.kind) && regions.Length > 0
                ? Array.IndexOf(regions, plan.regionId) >= 0 : plan.regionId == null || plan.regionId.Length == 0;
        }

        internal (double HealthLoss, double EnergyLoss) Advance(double delta, Action<WeatherEvent, double> applyRegional = null)
        {
            double target = state.elapsed + delta;
            if (state.ended || !double.IsFinite(target) || target <= state.elapsed || target >= (double)int.MaxValue * interval)
                return default;
            int destination = (int)(target / interval);
            bool skippedForecast = destination > intervalIndex &&
                state.elapsed < (double)destination * interval - ForecastLeadSeconds;
            double health = 0, energy = 0;
            while (state.elapsed < target)
            {
                double segmentEnd = Math.Min(target, NextStart);
                double activeUntil = Math.Min(segmentEnd, End);
                double activeSeconds = Math.Max(0, activeUntil - state.elapsed);
                var effect = EffectFor(selected.kind);
                health += activeSeconds * effect.healthLossPerSecond;
                energy += activeSeconds * effect.energyLossPerSecond;
                if (activeSeconds > 0 && IsRegional(selected.kind) && selected.regionId != null)
                    applyRegional?.Invoke(new(selected.kind, selected.level, selected.regionId, End - activeUntil,
                        activeUntil - IntervalStart, selected.pathSeed, effect), activeSeconds);
                state.elapsed = segmentEnd;
                if (state.elapsed == NextStart)
                {
                    intervalIndex++;
                    selected = next;
                    next = Choose(intervalIndex + 1);
                }
            }
            if (skippedForecast && ActiveKind != WeatherKind.None)
            {
                state.noticeInterval = intervalIndex;
                state.noticeStartedAt = state.elapsed;
            }
            return (health, energy);
        }

        private WeatherPlan Choose(int index)
        {
            var random = new System.Random(unchecked(state.seed ^ (0x2492c81 * index)));
            var options = state.options;
            var kind = options.fixedKind != WeatherKind.None ? options.fixedKind : Roll(options.difficulty, random.Next(100));
            int level = IsRanked(kind) ? (options.fixedKind != WeatherKind.None ? options.fixedLevel : random.Next(1, 5)) : 0;
            string regionId = IsRegional(kind) && regions.Length > 0 ? regions[random.Next(regions.Length)] : null;
            return new WeatherPlan { kind = kind, level = level, regionId = regionId, pathSeed = random.Next() };
        }

        internal WeatherKind Roll(WeatherDifficulty difficulty, int value)
        {
            if (value is < 0 or >= 100) throw new ArgumentOutOfRangeException(nameof(value));
            int offset = (int)difficulty * WeatherSettings.KindCount;
            for (int i = 0; i < WeatherSettings.KindCount; i++)
            {
                int weight = weights[offset + i];
                if (value < weight) return (WeatherKind)(i + 1);
                value -= weight;
            }
            throw new InvalidOperationException("Invalid weather weight total.");
        }
    }
}
