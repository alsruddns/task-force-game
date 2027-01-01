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

        internal SurvivalWaveSettings Copy()
        {
            var copy = (SurvivalWaveSettings)MemberwiseClone();
            copy.waves = (WaveGradeCounts[])waves.Clone();
            copy.airReplacements = airReplacements == null ? Array.Empty<WaveGradeCounts>() :
                (WaveGradeCounts[])airReplacements.Clone();
            return copy;
        }

        internal bool Matches(SurvivalWaveSettings other) => other != null && other.waves != null &&
            (id, intervalSeconds, spreadSeconds, spawnsPerFrame) ==
            (other.id, other.intervalSeconds, other.spreadSeconds, other.spawnsPerFrame) &&
            waves.SequenceEqual(other.waves) &&
            airReplacements.SequenceEqual(other.airReplacements ?? Array.Empty<WaveGradeCounts>());
    }

    [Serializable]
    internal struct SurvivalWaveState
    {
        internal const int CurrentVersion = 1;
        public int version, seed, nextRow, issued;
        public double elapsed;
        public bool stopped, uniformLevelOne, uniformLevelTwo, uniformLevelThree, uniformLevelFour;
        public string scheduleId;
        public bool compositionPreview, liveAirEnabled, extendedLiveAirEnabled, liveUndergroundEnabled;
        public WaveGradeCounts generated, defeated;
        public bool hasSettings;
        public SurvivalWaveSettings settings;
    }

    internal sealed class SurvivalWaveRun
    {
        internal const int CandidateCount = 20;
        private const int RegularPointCount = 5;
        private const int LevelFourLimitPerId = 2;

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
            internal bool CanDispatchToFactory => Monster != null && Monster.Grade == Grade && Monster.CanSpawnRegularWave;

            internal bool TryGetNeutralPlacement(Rect bounds, out NeutralCreaturePlacement placement)
            {
                placement = default;
                if (Monster == null || Monster.Grade != Grade ||
                    Monster.Habitat is not (MonsterHabitat.Air or MonsterHabitat.Underground)) return false;

                var candidate = new NeutralCreaturePlacement { definitionId = Monster.Id, position = Point.Position };
                if (!candidate.TryResolve(bounds, out var design) || design.Habitat != Monster.Habitat) return false;
                placement = candidate;
                return true;
            }
        }

        private static readonly HashSet<long> AirWaveSeconds = new() { 15 * 60, 25 * 60, 35 * 60, 45 * 60 };
        private const int UndergroundStartSeconds = 25 * 60;

        private readonly string id;
        private readonly bool compositionPreview;
        private readonly int interval, budget;
        private readonly double spread;
        private sealed class LevelFourPlan
        {
            internal readonly MonsterDefinition[][] Candidates;
            internal readonly WaveGradeCounts[] Rows, Prefixes;

            internal LevelFourPlan(int count)
            {
                Candidates = new MonsterDefinition[count][];
                Rows = new WaveGradeCounts[count];
                Prefixes = new WaveGradeCounts[count + 1];
            }
        }

        private readonly WaveGradeCounts[] rows, prefixes;
        private readonly SurvivalWaveSettings matchSettings;
        private readonly LevelFourPlan groundLevelFour, airLevelFour, directLevelFour;
        private readonly SpawnPoint[] candidates;
        private readonly MonsterDefinition[][] groundByGrade;
        private readonly MonsterDefinition[][] legacyGroundByGrade, airByGrade;
        private System.Random uniformGroundChoice;
        private int uniformChoiceGrade;
        private MonsterDefinition retryGroundChoice;
        private int[] monsterOffsets = new int[4];
        private int[] levelFourChoices;
        private SpawnPoint[] selected;
        private SurvivalWaveState state;

        internal SurvivalWaveRun(SurvivalWaveSettings settings, int seed, SpawnPoint[] points, MonsterCatalog catalog,
            bool enableLiveAir = false, bool enableExtendedLiveAir = false, bool enableLiveUnderground = false)
            : this(settings, seed, points, catalog, compositionPreview: false, enableLiveAir, enableExtendedLiveAir, enableLiveUnderground) { }

        // The preview can include definitions that do not yet have a regular creature factory.
        internal static SurvivalWaveRun CreateCompositionPreview(SurvivalWaveSettings settings, int seed,
            SpawnPoint[] points, MonsterCatalog catalog) => new(settings, seed, points, catalog, compositionPreview: true);

        private SurvivalWaveRun(SurvivalWaveSettings settings, int seed, SpawnPoint[] points,
            MonsterCatalog catalog, bool compositionPreview, bool enableLiveAir = false, bool enableExtendedLiveAir = false,
            bool enableLiveUnderground = false)
        {
            this.compositionPreview = compositionPreview;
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
            matchSettings = settings.Copy();
            rows = matchSettings.waves;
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

            // Share the factory gate for all live habitats. Only the preview can use unready non-ground definitions.
            var eligible = catalog.Definitions.Where(value => value.CanSpawnRegularWave ||
                (compositionPreview && value.Habitat != MonsterHabitat.Ground)).ToArray();
            groundByGrade = Enumerable.Range(1, 4).Select(grade => eligible
                .Where(value => value.Grade == grade && value.Habitat == MonsterHabitat.Ground)
                .OrderBy(value => value.Id, StringComparer.Ordinal).ToArray()).ToArray();
            airByGrade = Enumerable.Range(1, 3).Select(grade => eligible
                .Where(value => value.Grade == grade && value.Habitat == MonsterHabitat.Air)
                .OrderBy(value => value.Id, StringComparer.Ordinal).ToArray()).ToArray();
            var wyvern = Array.Find(eligible, value => value.Id == "storm-wyvern");
            var worm = Array.Find(eligible, value => value.Id == "abyss-worm");
            groundLevelFour = BuildLevelFourPlan(null, null);
            airLevelFour = BuildLevelFourPlan(wyvern, null);
            directLevelFour = BuildLevelFourPlan(wyvern, worm);

            levelFourChoices = new int[directLevelFour.Candidates.Max(pool => pool.Length)];
            for (int grade = 1; grade <= 3; grade++)
                if (groundLevelFour.Prefixes[^1].Get(grade) > 0 && groundByGrade[grade - 1].Length == 0)
                    throw new ArgumentException($"No eligible ground definitions for grade {grade}.");

            legacyGroundByGrade = groundByGrade.Select(grade => grade.Where(value => !value.ExcludedFromLegacyPools).ToArray()).ToArray();
            state = new SurvivalWaveState
            {
                version = SurvivalWaveState.CurrentVersion, scheduleId = id, seed = seed, compositionPreview = compositionPreview,
                liveAirEnabled = enableLiveAir || enableExtendedLiveAir || enableLiveUnderground,
                extendedLiveAirEnabled = enableExtendedLiveAir || enableLiveUnderground,
                liveUndergroundEnabled = enableLiveUnderground,
                uniformLevelOne = true, uniformLevelTwo = true, uniformLevelThree = true, uniformLevelFour = true
            };
        }

        internal SurvivalWaveRun PreviewCopy()
        {
            var copy = (SurvivalWaveRun)MemberwiseClone();
            copy.monsterOffsets = (int[])monsterOffsets.Clone();
            copy.levelFourChoices = new int[levelFourChoices.Length];
            copy.selected = null;
            copy.uniformGroundChoice = null;
            copy.retryGroundChoice = null;
            return copy;
        }

        internal SurvivalWaveSettings SettingsSnapshot() => matchSettings.Copy();
        internal SurvivalWaveState Snapshot
        {
            get
            {
                var saved = state;
                saved.hasSettings = true;
                saved.settings = SettingsSnapshot();
                return saved;
            }
        }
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

        private static WaveGradeCounts CapLevelFour(WaveGradeCounts row, int candidateCount)
        {
            int levelFour = (int)Math.Min(row.level4, (long)candidateCount * LevelFourLimitPerId);
            return new WaveGradeCounts(row.level1, row.level2, row.level3 + row.level4 - levelFour, levelFour);
        }

        private LevelFourPlan BuildLevelFourPlan(MonsterDefinition wyvern, MonsterDefinition worm)
        {
            var plan = new LevelFourPlan(rows.Length);
            for (int i = 0; i < rows.Length; i++)
            {
                var candidates = groundByGrade[3].AsEnumerable();
                if (rows[i].level4 > 0)
                {
                    if (IsAirSubstitutionWave(i + 1) && wyvern is { Grade: 4, Habitat: MonsterHabitat.Air })
                        candidates = candidates.Append(wyvern);
                    if (IsUndergroundWave(i + 1) && worm is { Grade: 4, Habitat: MonsterHabitat.Underground })
                        candidates = candidates.Append(worm);
                }
                var pool = plan.Candidates[i] = candidates.OrderBy(value => value.Id, StringComparer.Ordinal).ToArray();
                plan.Rows[i] = CapLevelFour(rows[i], pool.Length);
                plan.Prefixes[i + 1] = plan.Prefixes[i].Add(plan.Rows[i]);
            }
            return plan;
        }

        // Existing games retain the candidate pools recorded when they began.
        private LevelFourPlan LevelFourFor(SurvivalWaveState value) => compositionPreview || value.liveUndergroundEnabled
            ? directLevelFour : value.extendedLiveAirEnabled ? airLevelFour : groundLevelFour;
        private WaveGradeCounts[] RowsFor(SurvivalWaveState value) =>
            value.uniformLevelFour ? LevelFourFor(value).Rows : rows;
        private WaveGradeCounts[] PrefixesFor(SurvivalWaveState value) =>
            value.uniformLevelFour ? LevelFourFor(value).Prefixes : prefixes;
        private WaveGradeCounts[] ActiveRows => RowsFor(state);
        private WaveGradeCounts[] ActivePrefixes => PrefixesFor(state);
        internal WaveGradeCounts Planned => ActivePrefixes[Wave];
        internal WaveGradeCounts Generated => state.generated;
        internal WaveGradeCounts Defeated => state.defeated;
        internal WaveGradeCounts Active => Generated.Subtract(Defeated);

        internal bool IsAirSubstitutionWave(int wave) => wave > 0 && wave < rows.Length &&
            AirWaveSeconds.Contains((long)wave * interval);

        internal bool IsUndergroundWave(int wave) => wave > 0 && wave < rows.Length &&
            rows[wave - 1].level4 > 0 && (long)wave * interval >= UndergroundStartSeconds;

        internal bool AllowsDirectWaveCreature(SurvivalWaveState saved, int wave, MonsterDefinition creature) =>
            creature.CanSpawnDirectWave && (creature.Habitat == MonsterHabitat.Underground
                ? saved.liveUndergroundEnabled && IsUndergroundWave(wave)
                : IsAirSubstitutionWave(wave) && saved.liveAirEnabled && (saved.extendedLiveAirEnabled || creature.Grade == 1));

        internal bool CanIssueDirectWaveCreature(int wave, MonsterDefinition creature) =>
            !Stopped && wave == state.nextRow + 1 && wave <= Wave && AllowsDirectWaveCreature(state, wave, creature);

        internal void Stop() => state.stopped = true;

        internal bool TryRestore(SurvivalWaveState saved)
        {
            var savedRows = RowsFor(saved);
            var savedPrefixes = PrefixesFor(saved);
            if (saved.version != SurvivalWaveState.CurrentVersion || saved.scheduleId != id ||
                (saved.hasSettings && !matchSettings.Matches(saved.settings)) ||
                saved.compositionPreview != compositionPreview ||
                (saved.extendedLiveAirEnabled && !saved.liveAirEnabled) ||
                (saved.liveUndergroundEnabled && !saved.extendedLiveAirEnabled) ||
                (!saved.uniformLevelOne && legacyGroundByGrade[0].Length == 0) ||
                (!saved.uniformLevelTwo && prefixes[^1].level2 > 0 && legacyGroundByGrade[1].Length == 0) ||
                (!saved.uniformLevelThree && savedPrefixes[^1].level3 > 0 && legacyGroundByGrade[2].Length == 0) ||
                (!saved.uniformLevelFour && savedPrefixes[^1].level4 > 0 && legacyGroundByGrade[3].Length == 0) ||
                !double.IsFinite(saved.elapsed) || saved.elapsed < 0 || saved.elapsed > LastSpawnAt ||
                saved.nextRow < 0 || saved.nextRow > rows.Length || saved.issued < 0 ||
                saved.nextRow > (int)(saved.elapsed / interval)) return false;
            if (saved.nextRow == rows.Length ? saved.issued != 0 : saved.issued >= rows[saved.nextRow].Total ||
                (saved.issued > 0 && saved.issued > DueCount(saved.nextRow, saved.elapsed))) return false;

            if (saved.nextRow > 0 && saved.elapsed < saved.nextRow * (double)interval +
                (rows[saved.nextRow - 1].Total > 1 ? spread : 0)) return false;

            var expected = savedPrefixes[saved.nextRow];
            if (saved.issued > 0) expected = expected.Add(savedRows[saved.nextRow].Prefix(saved.issued));
            if (!expected.Equals(saved.generated) || !saved.defeated.Valid ||
                !saved.generated.Subtract(saved.defeated).Valid) return false;
            state = saved;
            state.settings = null;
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
                var row = ActiveRows[state.nextRow];
                if (state.issued >= DueCount(state.nextRow, state.elapsed)) return;
                if (selected == null) PrepareWave(wave);

                int ordinal = state.issued;
                int grade = GradeForSlot(row, ordinal);
                var monster = ChooseMonster(wave, grade, ordinal);
                var request = new SpawnRequest(wave, grade, selected[ordinal % selected.Length], monster);
                if (!spawn(request)) return;
                retryGroundChoice = null;
                state.issued++;
                state.generated = ActivePrefixes[state.nextRow].Add(row.Prefix(state.issued));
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

        private MonsterDefinition ChooseMonster(int wave, int grade, int ordinal)
        {
            bool uniform = grade switch
            {
                1 => state.uniformLevelOne,
                2 => state.uniformLevelTwo,
                3 => state.uniformLevelThree,
                4 => state.uniformLevelFour,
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
                int salt = grade switch { 1 => 0x4527d1, 2 => 0x62cab9, 3 => 0x41ad65, _ => 0x5c19e3 };
                uniformGroundChoice = new System.Random(unchecked(state.seed ^ (wave * 0x2ae582d) ^ salt));
                var row = ActiveRows[wave - 1];
                int firstOrdinal = grade switch { 1 => 0, 2 => row.level1, 3 => row.level1 + row.level2, _ => row.Total - row.level4 };
                for (int i = firstOrdinal; i < ordinal; i++)
                    NextUniformIndex(grade, CandidatesFor(wave, grade, i).Length);
            }
            var candidates = CandidatesFor(wave, grade, ordinal);
            return retryGroundChoice ??= candidates[NextUniformIndex(grade, candidates.Length)];
        }

        internal static int AirReplacementCount(int count) => (int)((3L * count + 5) / 10);

        private MonsterDefinition[] CandidatesFor(int wave, int grade, int ordinal)
        {
            if (grade == 4) return LevelFourFor(state).Candidates[wave - 1];
            var air = airByGrade[grade - 1];
            if ((!compositionPreview && (!state.liveAirEnabled || (grade > 1 && !state.extendedLiveAirEnabled))) ||
                air.Length == 0 || !IsAirSubstitutionWave(wave))
                return groundByGrade[grade - 1];

            // Keep the replacement share based on the original grade budget, including when LV4 falls back to LV3.
            var original = rows[wave - 1];
            int gradeEnd = grade switch { 1 => original.level1, 2 => original.level1 + original.level2, _ => original.Total - original.level4 };
            return ordinal >= gradeEnd - AirReplacementCount(original.Get(grade)) && ordinal < gradeEnd
                ? air : groundByGrade[grade - 1];
        }

        private int NextUniformIndex(int grade, int count)
        {
            if (grade != 4) return uniformGroundChoice.Next(count);
            int eligible = 0;
            for (int i = 0; i < count; i++)
                if (levelFourChoices[i] < LevelFourLimitPerId) eligible++;

            int remaining = uniformGroundChoice.Next(eligible);
            for (int i = 0; i < count; i++)
            {
                if (levelFourChoices[i] >= LevelFourLimitPerId || remaining-- > 0) continue;
                levelFourChoices[i]++;
                return i;
            }

            throw new InvalidOperationException("The level-four wave exceeded its eligible budget.");
        }

        // The caller has already restored and validated the wave clock and issued count.
        internal bool ValidSavedSpawnPoints(SurvivalWaveState saved, IEnumerable<MonsterCheckpoint> monsters)
        {
            var availableByWave = new Dictionary<int, Dictionary<(string Point, int Grade), int>>();
            var liveBosses = new Dictionary<(int Wave, string Definition), int>();
            var savedRows = RowsFor(saved);
            foreach (var monster in monsters)
            {
                if (monster.source != MonsterSpawnSource.Wave) continue;
                int wave = monster.wave;
                if (wave <= 0 || wave > rows.Length || wave > saved.nextRow + (saved.issued > 0 ? 1 : 0) ||
                    string.IsNullOrEmpty(monster.spawnPoint)) return false;

                if (!availableByWave.TryGetValue(wave, out var available))
                {
                    var points = SelectWavePoints(wave, WaveRandom(saved.seed, wave));
                    int issued = wave <= saved.nextRow ? savedRows[wave - 1].Total : saved.issued;
                    var row = savedRows[wave - 1];
                    available = new Dictionary<(string, int), int>();
                    for (int ordinal = 0; ordinal < issued; ordinal++)
                    {
                        var slot = (points[ordinal % points.Length].Id, GradeForSlot(row, ordinal));
                        available.TryGetValue(slot, out int count);
                        available[slot] = count + 1;
                    }
                    availableByWave.Add(wave, available);
                }

                var key = (monster.spawnPoint, monster.grade);
                if (!available.TryGetValue(key, out int remaining) || remaining == 0) return false;
                available[key] = remaining - 1;

                // Legacy saves predate the limit. Count live bosses only, as defeated bosses have no entity row.
                if (!saved.uniformLevelFour || monster.grade != 4) continue;
                var boss = (wave, monster.definition);
                liveBosses.TryGetValue(boss, out int copies);
                if (copies >= LevelFourLimitPerId) return false;
                liveBosses[boss] = copies + 1;
            }
            return true;
        }

        private static int GradeForSlot(WaveGradeCounts row, int ordinal)
        {
            if (ordinal < row.level1) return 1;
            if (ordinal < row.level1 + row.level2) return 2;
            return ordinal < row.Total - row.level4 ? 3 : 4;
        }

        private static System.Random WaveRandom(int seed, int wave) =>
            new(unchecked(seed ^ (wave * 0x2ae582d)));

        private SpawnPoint[] SelectWavePoints(int wave, System.Random rng)
        {
            var shuffled = (SpawnPoint[])candidates.Clone();
            if (wave == rows.Length) return shuffled;
            WaveSchedule.ShufflePrefix(shuffled, RegularPointCount, rng);
            return shuffled.Take(RegularPointCount).ToArray();
        }

        private void PrepareWave(int wave)
        {
            var rng = WaveRandom(state.seed, wave);
            selected = SelectWavePoints(wave, rng);
            for (int i = 0; i < monsterOffsets.Length; i++)
            {
                int candidatesInGrade = legacyGroundByGrade[i].Length;
                monsterOffsets[i] = candidatesInGrade == 0 ? 0 : rng.Next(candidatesInGrade);
            }

            retryGroundChoice = null;
            uniformChoiceGrade = 0;
            Array.Clear(levelFourChoices, 0, levelFourChoices.Length);
        }
    }
}
