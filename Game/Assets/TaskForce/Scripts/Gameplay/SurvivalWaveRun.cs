using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace TaskForce.Rts
{
    [Serializable]
    public struct WaveGradeCounts : IEquatable<WaveGradeCounts>
    {
        public int level1, level2, level3, level4;

        public WaveGradeCounts(int one, int two, int three, int four)
        {
            level1 = one;
            level2 = two;
            level3 = three;
            level4 = four;
        }

        internal int Total => level1 + level2 + level3 + level4;
        internal bool Valid => level1 >= 0 && level2 >= 0 && level3 >= 0 && level4 >= 0 &&
            (long)level1 + level2 + level3 + level4 <= int.MaxValue;
        internal int Get(int grade) => grade switch { 1 => level1, 2 => level2, 3 => level3, 4 => level4, _ => 0 };
        internal WaveGradeCounts Add(WaveGradeCounts other) =>
            new(level1 + other.level1, level2 + other.level2, level3 + other.level3, level4 + other.level4);
        internal WaveGradeCounts Subtract(WaveGradeCounts other) =>
            new(level1 - other.level1, level2 - other.level2, level3 - other.level3, level4 - other.level4);
        internal WaveGradeCounts Prefix(int amount)
        {
            int one = Math.Min(amount, level1);
            int two = Math.Min(amount - one, level2);
            int three = Math.Min(amount - one - two, level3);
            return new(one, two, three, amount - one - two - three);
        }

        public bool Equals(WaveGradeCounts other) =>
            (level1, level2, level3, level4) == (other.level1, other.level2, other.level3, other.level4);
        public override bool Equals(object obj) => obj is WaveGradeCounts other && Equals(other);
        public override int GetHashCode() => HashCode.Combine(level1, level2, level3, level4);
    }

    [Serializable]
    public sealed class SurvivalWaveSettings
    {
        public string id = "map01-survival";
        [Min(1)] public int intervalSeconds = 300;
        [Min(.01f)] public float spreadSeconds = 75;
        [Min(1)] public int spawnsPerFrame = 32;
        public WaveGradeCounts[] waves = Array.Empty<WaveGradeCounts>();
        // Per-wave grade budgets for future air substitutions within the existing totals.
        public WaveGradeCounts[] airReplacements = Array.Empty<WaveGradeCounts>();
    }

    [Serializable]
    internal struct SurvivalWaveState
    {
        internal const int CurrentVersion = 1;
        public int version, seed, nextRow, issued;
        public double elapsed;
        public bool stopped, uniformLevelOne, uniformLevelTwo, uniformLevelThree;
        public string scheduleId;
        public WaveGradeCounts generated, defeated;
    }

    internal sealed class SurvivalWaveRun
    {
        internal const int CandidateCount = 20;
        private const int RegularPointCount = 5;

        internal readonly struct SpawnPoint
        {
            internal readonly string Id;
            internal readonly Vector3 Position;
            internal SpawnPoint(string id, Vector3 position) { Id = id; Position = position; }
        }

        internal readonly struct SpawnRequest
        {
            internal readonly int Wave, Grade;
            internal readonly SpawnPoint Point;
            internal readonly MonsterDefinition Monster;

            internal SpawnRequest(int wave, int grade, SpawnPoint point, MonsterDefinition monster)
            {
                Wave = wave;
                Grade = grade;
                Point = point;
                Monster = monster;
            }
        }

        private readonly string id;
        private readonly int interval, budget;
        private readonly double spread;
        private readonly WaveGradeCounts[] rows, prefixes;
        private readonly SpawnPoint[] candidates;
        private readonly MonsterDefinition[][] groundByGrade;
        private readonly MonsterDefinition[][] legacyGroundByGrade;
        private System.Random uniformGroundChoice;
        private int uniformChoiceGrade;
        private MonsterDefinition retryGroundChoice;
        private int[] monsterOffsets = new int[4];
        private SpawnPoint[] selected;
        private SurvivalWaveState state;

        internal SurvivalWaveRun(SurvivalWaveSettings settings, int seed, SpawnPoint[] points, MonsterCatalog catalog)
        {
            if (settings == null || string.IsNullOrWhiteSpace(settings.id) || settings.intervalSeconds <= 0 ||
                !float.IsFinite(settings.spreadSeconds) || settings.spreadSeconds <= 0 ||
                settings.spreadSeconds >= settings.intervalSeconds || settings.spawnsPerFrame <= 0 ||
                settings.waves == null || settings.waves.Length < 2)
                throw new ArgumentException("Invalid survival wave settings.");
            if (points == null || points.Length != CandidateCount || points.Select(point => point.Id).Distinct().Count() != CandidateCount ||
                points.Select(point => point.Position).Distinct().Count() != CandidateCount)
                throw new ArgumentException("Survival requires twenty unique spawn candidates.");

            if (settings.airReplacements != null && settings.airReplacements.Length > 0 &&
                (settings.airReplacements.Length != settings.waves.Length ||
                    settings.airReplacements.Any(counts => !counts.Valid || counts.Total != 0)))
                throw new ArgumentException("Air replacements require validated aerial combat definitions.");

            id = settings.id;
            interval = settings.intervalSeconds;
            spread = settings.spreadSeconds;
            budget = settings.spawnsPerFrame;
            rows = (WaveGradeCounts[])settings.waves.Clone();
            candidates = (SpawnPoint[])points.Clone();
            prefixes = new WaveGradeCounts[rows.Length + 1];
            for (int i = 0; i < rows.Length; i++)
            {
                var row = rows[i];
                if (!row.Valid || row.Total <= 0 || (long)prefixes[i].Total + row.Total > int.MaxValue)
                    throw new ArgumentException("Invalid grade counts for survival waves.");
                prefixes[i + 1] = prefixes[i].Add(row);
            }
            if (rows[^1].level1 != rows[^1].Total || rows[^1].Total < CandidateCount)
                throw new ArgumentException("The final wave must cover all points with grade-one monsters.");

            groundByGrade = Enumerable.Range(1, 4).Select(grade => catalog.Definitions
                .Where(value => value.Grade == grade && value.CanSpawn && value.Habitat == MonsterHabitat.Ground)
                .OrderBy(value => value.Id, StringComparer.Ordinal).ToArray()).ToArray();
            for (int grade = 1; grade <= 4; grade++)
                if (prefixes[^1].Get(grade) > 0 && groundByGrade[grade - 1].Length == 0)
                    throw new ArgumentException($"No eligible ground definitions for grade {grade}.");

            legacyGroundByGrade = groundByGrade.Select(grade => grade.Where(value => !value.RegularWaveOnly).ToArray()).ToArray();
            state = new SurvivalWaveState
            {
                version = SurvivalWaveState.CurrentVersion, scheduleId = id, seed = seed,
                uniformLevelOne = true, uniformLevelTwo = true, uniformLevelThree = true
            };
        }

        internal SurvivalWaveRun PreviewCopy()
        {
            var copy = (SurvivalWaveRun)MemberwiseClone();
            copy.monsterOffsets = (int[])monsterOffsets.Clone();
            copy.selected = null;
            copy.uniformGroundChoice = null;
            copy.retryGroundChoice = null;
            return copy;
        }

        internal SurvivalWaveState Snapshot => state;
        internal bool Complete => state.nextRow == rows.Length;
        internal bool Spawning => state.nextRow < Wave;
        internal bool Stopped => state.stopped;
        internal int Wave => Math.Min(rows.Length, (int)(state.elapsed / interval));
        internal int WaveCount => rows.Length;
        internal double? SecondsUntilNext => Wave == rows.Length ? null : (Wave + 1d) * interval - state.elapsed;
        // A stable projection of the saved wave clock. No notification is replayed on restore.
        internal (int Wave, int Seconds, bool Final)? Notice =>
            !Stopped && SecondsUntilNext is double remaining && remaining > 0 && remaining <= 30
                ? (Wave + 1, (int)Math.Ceiling(remaining), Wave + 1 == WaveCount)
                : null;

        internal WaveGradeCounts Planned => prefixes[Wave];
        internal WaveGradeCounts Generated => state.generated;
        internal WaveGradeCounts Defeated => state.defeated;
        internal WaveGradeCounts Active => Generated.Subtract(Defeated);

        internal void Stop() => state.stopped = true;

        internal bool TryRestore(SurvivalWaveState saved)
        {
            if (saved.version != SurvivalWaveState.CurrentVersion || saved.scheduleId != id ||
                (!saved.uniformLevelOne && legacyGroundByGrade[0].Length == 0) ||
                (!saved.uniformLevelTwo && prefixes[^1].level2 > 0 && legacyGroundByGrade[1].Length == 0) ||
                (!saved.uniformLevelThree && prefixes[^1].level3 > 0 && legacyGroundByGrade[2].Length == 0) ||
                !double.IsFinite(saved.elapsed) || saved.elapsed < 0 || saved.elapsed > LastSpawnAt ||
                saved.nextRow < 0 || saved.nextRow > rows.Length || saved.issued < 0 ||
                saved.nextRow > (int)(saved.elapsed / interval)) return false;
            if (saved.nextRow == rows.Length ? saved.issued != 0 : saved.issued >= rows[saved.nextRow].Total ||
                (saved.issued > 0 && saved.issued > DueCount(saved.nextRow, saved.elapsed))) return false;

            if (saved.nextRow > 0 && saved.elapsed < saved.nextRow * (double)interval +
                (rows[saved.nextRow - 1].Total > 1 ? spread : 0)) return false;

            var expected = prefixes[saved.nextRow];
            if (saved.issued > 0) expected = expected.Add(rows[saved.nextRow].Prefix(saved.issued));
            if (!expected.Equals(saved.generated) || !saved.defeated.Valid ||
                !saved.generated.Subtract(saved.defeated).Valid) return false;
            state = saved;
            selected = null;
            return true;
        }

        private double LastSpawnAt => (double)rows.Length * interval + spread;

        internal void Advance(double delta, Func<SpawnRequest, bool> spawn)
        {
            if (Complete || Stopped || !double.IsFinite(delta) || delta <= 0) return;
            state.elapsed = Math.Min(LastSpawnAt, state.elapsed + delta);
            for (int i = 0; i < budget && !Complete; i++)
            {
                int wave = state.nextRow + 1;
                var row = rows[state.nextRow];
                if (state.issued >= DueCount(state.nextRow, state.elapsed)) return;
                if (selected == null) PrepareWave(wave);

                int ordinal = state.issued;
                int grade = ordinal < row.level1 ? 1 : ordinal < row.level1 + row.level2 ? 2 :
                    ordinal < row.Total - row.level4 ? 3 : 4;
                var monster = ChooseGroundMonster(wave, grade, ordinal);
                var request = new SpawnRequest(wave, grade, selected[ordinal % selected.Length], monster);
                if (!spawn(request)) return;
                retryGroundChoice = null;
                state.issued++;
                state.generated = prefixes[state.nextRow].Add(row.Prefix(state.issued));
                if (state.issued == row.Total)
                {
                    state.nextRow++;
                    state.issued = 0;
                    selected = null;
                }
            }
        }

        private int DueCount(int row, double elapsed)
        {
            double age = elapsed - (row + 1d) * interval;
            // Slot zero is due at the wave boundary. The last slot is due at the end of the spread.
            return age < 0 ? 0 : 1 + (int)Math.Floor((rows[row].Total - 1) * Math.Clamp(age / spread, 0, 1));
        }

        internal void RecordDefeat(int grade)
        {
            if (Active.Get(grade) <= 0) return;
            state.defeated = state.defeated.Add(new WaveGradeCounts(grade == 1 ? 1 : 0, grade == 2 ? 1 : 0,
                grade == 3 ? 1 : 0, grade == 4 ? 1 : 0));
        }

        private MonsterDefinition ChooseGroundMonster(int wave, int grade, int ordinal)
        {
            var candidates = groundByGrade[grade - 1];
            bool uniform = grade switch
            {
                1 => state.uniformLevelOne,
                2 => state.uniformLevelTwo,
                3 => state.uniformLevelThree,
                _ => false
            };
            if (!uniform)
            {
                var legacy = legacyGroundByGrade[grade - 1];
                return legacy[(int)(((long)ordinal + monsterOffsets[grade - 1]) % legacy.Length)];
            }

            if (uniformChoiceGrade != grade)
            {
                // Each grade has its own stream so adding another pool does not change earlier draws or spawn points.
                uniformChoiceGrade = grade;
                int salt = grade switch { 1 => 0x4527d1, 2 => 0x62cab9, _ => 0x41ad65 };
                uniformGroundChoice = new System.Random(unchecked(state.seed ^ (wave * 0x2ae582d) ^ salt));
                var row = rows[wave - 1];
                int firstOrdinal = grade switch { 1 => 0, 2 => row.level1, _ => row.level1 + row.level2 };
                for (int i = firstOrdinal; i < ordinal; i++) uniformGroundChoice.Next(candidates.Length);
            }
            return retryGroundChoice ??= candidates[uniformGroundChoice.Next(candidates.Length)];
        }

        private void PrepareWave(int wave)
        {
            var rng = new System.Random(unchecked(state.seed ^ (wave * 0x2ae582d)));
            var shuffled = (SpawnPoint[])candidates.Clone();
            int count = wave == rows.Length ? shuffled.Length : RegularPointCount;
            if (wave != rows.Length) WaveSchedule.ShufflePrefix(shuffled, count, rng);
            selected = shuffled.Take(count).ToArray();
            for (int i = 0; i < monsterOffsets.Length; i++)
            {
                int candidatesInGrade = legacyGroundByGrade[i].Length;
                monsterOffsets[i] = candidatesInGrade == 0 ? 0 : rng.Next(candidatesInGrade);
            }

            retryGroundChoice = null;
            uniformChoiceGrade = 0;
        }
    }
}
