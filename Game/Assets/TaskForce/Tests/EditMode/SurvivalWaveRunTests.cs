using System;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace TaskForce.Rts.Tests
{
    public sealed class SurvivalWaveRunTests
    {
        private static SurvivalWaveSettings Settings => AssetDatabase.LoadAssetAtPath<Map01Layout>(
            "Assets/TaskForce/Data/Map01Layout.asset").survivalWaves;
        private static SurvivalWaveRun.SpawnPoint[] Points() => Enumerable.Range(0, 20)
            .Select(i => new SurvivalWaveRun.SpawnPoint(Map01Layout.WaveId(i), new Vector3(i, 0, 0))).ToArray();

        [Test]
        public void SavedSpawnPointsRespectTheSeededSelectionAndIssuedCountPerPoint()
        {
            var settings = new SurvivalWaveSettings
            {
                intervalSeconds = 60, spreadSeconds = 15, spawnsPerFrame = 64,
                waves = new[] { new WaveGradeCounts(7, 0, 0, 0), new WaveGradeCounts(20, 0, 0, 0) }
            };
            var points = Points();
            var run = new SurvivalWaveRun(settings, 318, points, MonsterCatalog.Live);
            var records = new List<MonsterCheckpoint>();
            run.Advance(60, RecordSpawn);
            var first = run.Snapshot;
            var preview = new SurvivalWaveRun(settings, 17, points, MonsterCatalog.Live);
            Assert.That(preview.TryRestore(first), Is.True);
            Assert.That(preview.ValidSavedSpawnPoints(first, records), Is.True);
            Assert.That(preview.ValidSavedSpawnPoints(first, records.Append(Row(1, records[0].spawnPoint))), Is.False);

            run.Advance(15, RecordSpawn);
            var regular = run.Snapshot;
            var selected = records.Select(row => row.spawnPoint).ToHashSet();
            var unselected = points.First(point => !selected.Contains(point.Id));
            Assert.That(selected.Count, Is.EqualTo(5));
            Assert.That(preview.TryRestore(regular), Is.True);
            Assert.That(preview.ValidSavedSpawnPoints(regular, records.Skip(1)), Is.True, "Removed creatures leave room in a saved wave.");
            Assert.That(preview.ValidSavedSpawnPoints(regular, records.Skip(1).Append(Row(1, unselected.Id))), Is.False);

            run.Advance(60, RecordSpawn);
            var final = run.Snapshot;
            Assert.That(preview.TryRestore(final), Is.True);
            Assert.That(records.Where(row => row.wave == 2).Select(row => row.spawnPoint).Distinct().Count(), Is.EqualTo(20));
            Assert.That(preview.ValidSavedSpawnPoints(final, records), Is.True);
            Assert.That(preview.ValidSavedSpawnPoints(final, records.Append(Row(2, unselected.Id))), Is.False);

            bool RecordSpawn(SurvivalWaveRun.SpawnRequest request)
            {
                records.Add(Row(request.Wave, request.Point.Id));
                return true;
            }

            static MonsterCheckpoint Row(int wave, string point) =>
                new() { source = MonsterSpawnSource.Wave, wave = wave, spawnPoint = point, grade = 1 };
        }

        [Test]
        public void PartialWaveResumeRejectsWrongGradeSlotsAndDuplicateBosses()
        {
            var settings = new SurvivalWaveSettings
            {
                waves = new[] { new WaveGradeCounts(1, 1, 0, 15), new WaveGradeCounts(20, 0, 0, 0) }
            };
            var catalog = MonsterCatalog.Live;
            var points = Points();
            var run = new SurvivalWaveRun(settings, 318, points, catalog);
            var alive = new List<MonsterCheckpoint>();
            run.Advance(settings.intervalSeconds + settings.spreadSeconds, request =>
            {
                if (alive.Count == 10) return false;
                alive.Add(new MonsterCheckpoint
                {
                    id = Guid.NewGuid().ToString("N"), definition = request.Monster.Id,
                    source = MonsterSpawnSource.Wave, grade = request.Grade, wave = request.Wave,
                    spawnPoint = request.Point.Id
                });
                return true;
            });

            var saved = JsonUtility.FromJson<SurvivalWaveState>(JsonUtility.ToJson(run.Snapshot));
            var restored = new SurvivalWaveRun(settings, 99, points, catalog);
            Assert.That(restored.TryRestore(saved), Is.True);
            Assert.That(restored.ValidSavedSpawnPoints(saved, alive), Is.True);
            Assert.That(alive.Select(row => row.id).Distinct().Count(), Is.EqualTo(restored.Active.Total));

            (alive[0].spawnPoint, alive[1].spawnPoint) = (alive[1].spawnPoint, alive[0].spawnPoint);
            Assert.That(restored.ValidSavedSpawnPoints(saved, alive), Is.False);
            (alive[0].spawnPoint, alive[1].spawnPoint) = (alive[1].spawnPoint, alive[0].spawnPoint);

            var bosses = alive.Where(row => row.grade == 4).ToArray();
            Assert.That(bosses.Length, Is.GreaterThanOrEqualTo(3));
            string repeated = bosses[0].definition;
            foreach (var boss in bosses.Take(3)) boss.definition = repeated;
            Assert.That(restored.ValidSavedSpawnPoints(saved, alive), Is.False);

            var issued = restored.Generated;
            var pending = new List<(int Grade, string Point, string Id)>();
            restored.Advance(.01, request =>
            {
                pending.Add((request.Grade, request.Point.Id, request.Monster.Id));
                return true;
            });
            var uninterrupted = new List<(int Grade, string Point, string Id)>();
            run.Advance(.01, request =>
            {
                uninterrupted.Add((request.Grade, request.Point.Id, request.Monster.Id));
                return true;
            });
            Assert.That(pending, Is.EqualTo(uninterrupted));
            Assert.That(pending.Count, Is.EqualTo(restored.Generated.Total - issued.Total));
            Assert.That(restored.Active, Is.EqualTo(run.Active));
            Assert.That(restored.Active.level3, Is.GreaterThan(0), "Excess LV4 slots still fall back to LV3.");
        }

        [Test]
        public void CreatureLifetimesRestoreWaveMembershipAndAccountForRemovalOnce()
        {
            var catalog = MonsterCatalog.Live;
            var schedule = Settings;
            var run = new SurvivalWaveRun(schedule, 318, Points(), catalog);
            var initial = new CreatureLifetimes();
            var rows = new List<(Guid Id, MonsterDefinition Definition)>();
            run.Advance(375, request =>
            {
                var id = Guid.NewGuid();
                if (!initial.TryRegister(id, request.Grade, request.Monster.Health, MonsterSpawnSource.Wave))
                    return false;
                rows.Add((id, request.Monster));
                return true;
            });
            Assert.That(run.Active.Total, Is.EqualTo(rows.Count).And.GreaterThan(1));

            var restored = new SurvivalWaveRun(schedule, 0, Points(), catalog);
            Assert.That(restored.TryRestore(JsonUtility.FromJson<SurvivalWaveState>(JsonUtility.ToJson(run.Snapshot))), Is.True);
            var lives = new CreatureLifetimes();
            foreach (var row in rows)
                Assert.That(lives.TryRegister(row.Id, row.Definition.Grade, row.Definition.Health, MonsterSpawnSource.Wave), Is.True);
            var first = rows[0];
            Assert.That(lives.TryRegister(first.Id, first.Definition.Grade, first.Definition.Health, MonsterSpawnSource.Wave), Is.False);
            Assert.That(lives.TryRegister(Guid.Empty, 1, 1, MonsterSpawnSource.Wave), Is.False);
            Assert.That(lives.TryRegister(Guid.NewGuid(), 1, 0, MonsterSpawnSource.Wave), Is.False);

            foreach (string id in new[] { "infected-crow", "abyss-worm" })
            {
                var definition = catalog.Find(id);
                var identity = Guid.NewGuid();
                Assert.That(lives.TryRegister(identity, definition.Grade, definition.Health, MonsterSpawnSource.IndependentDirect), Is.True);
                Assert.That(lives.Contains(identity), Is.True);
                Assert.That(lives.Remove(identity, restored), Is.True);
                Assert.That(lives.Remove(identity, restored), Is.False);
            }
            Assert.That(restored.Active.Total, Is.EqualTo(rows.Count));
            Assert.That(restored.Defeated.Total, Is.Zero);
            Assert.That(lives.Remove(first.Id, restored), Is.True);
            Assert.That(lives.Remove(first.Id, restored), Is.False);
            Assert.That(restored.Defeated.Get(first.Definition.Grade), Is.EqualTo(1));
            Assert.That(restored.Active.Total, Is.EqualTo(rows.Count - 1));
            Assert.That(restored.Generated.Total, Is.EqualTo(rows.Count));
        }

        [Test]
        public void ApprovedRowsAndAllTwentyFinalPointsHoldAcrossSimulatedSquadSizes()
        {
            var expected = new WaveGradeCounts[]
            {
                new(300, 0, 3, 1),
                new(400, 105, 5, 2),
                new(500, 100, 7, 3),
                new(600, 150, 9, 4),
                new(700, 180, 11, 5),
                new(800, 220, 13, 6),
                new(900, 250, 15, 7),
                new(1000, 300, 17, 8),
                new(1200, 350, 19, 9),
                new(2500, 0, 0, 0),
            };
            var settings = Settings;
            Assert.That(settings.intervalSeconds, Is.EqualTo(300));
            Assert.That(settings.waves, Is.EqualTo(expected));
            for (int squadSize = 1; squadSize <= 8; squadSize++)
            {
                var run = new SurvivalWaveRun(settings, 320, Points(), MonsterCatalog.Live);
                var points = new HashSet<string>();
                int[] touched = new int[squadSize];
                var total = new WaveGradeCounts();
                for (int row = 0; row < expected.Length; row++)
                {
                    points.Clear();
                    int[] grades = new int[4];
                    var levelFourById = new Dictionary<string, int>();
                    bool Sink(SurvivalWaveRun.SpawnRequest request)
                    {
                        Assert.That(request.Wave, Is.EqualTo(row + 1));
                        Assert.That(request.Monster.Habitat, Is.EqualTo(MonsterHabitat.Ground));
                        Assert.That(request.Monster.Grade, Is.EqualTo(request.Grade));
                        points.Add(request.Point.Id);
                        touched[request.Wave % touched.Length]++;
                        grades[request.Grade - 1]++;
                        if (request.Grade == 4)
                        {
                            levelFourById.TryGetValue(request.Monster.Id, out int count);
                            levelFourById[request.Monster.Id] = count + 1;
                        }
                        return true;
                    }

                    double boundary = (row + 1d) * 300;
                    run.Advance(boundary - .01 - run.Snapshot.elapsed, Sink);
                    Assert.That(run.Generated, Is.EqualTo(total));
                    run.Advance(boundary - run.Snapshot.elapsed, Sink);
                    Assert.That(points.Count, Is.EqualTo(1));
                    run.Advance(settings.spreadSeconds, Sink);
                    total = total.Add(expected[row]);
                    int frames = 0;
                    while (run.Generated.Total < total.Total && frames++ < 128) run.Advance(.01, Sink);
                    Assert.That(new WaveGradeCounts(grades[0], grades[1], grades[2], grades[3]), Is.EqualTo(expected[row]));
                    Assert.That(points.Count, Is.EqualTo(row == expected.Length - 1 ? 20 : 5));
                    Assert.That(levelFourById.Values, Is.All.LessThanOrEqualTo(2));
                    Assert.That(run.Active, Is.EqualTo(total));
                }
                Assert.That(touched.Sum(), Is.EqualTo(total.Total));
                Assert.That(run.Complete, Is.True);
                Assert.That(run.SecondsUntilNext, Is.Null);
            }
        }

        [Test]
        public void ExpandedLevelOnePoolSamplesIndependentlyAndPreservesLegacyScheduling()
        {
            var settings = Settings;
            var catalog = MonsterCatalog.Live;
            var current = new SurvivalWaveRun(settings, 320, Points(), catalog);
            var legacy = new SurvivalWaveRun(settings, 320, Points(), catalog);
            var oldSave = legacy.Snapshot;
            oldSave.uniformLevelOne = false;
            Assert.That(legacy.TryRestore(oldSave), Is.True);

            var scheduled = FirstWave(current);
            var original = FirstWave(legacy);
            var levelOne = scheduled.Where(row => row.Grade == 1).Select(row => row.Monster.Id).ToArray();
            var legacyLevelOne = original.Where(row => row.Grade == 1).Select(row => row.Monster.Id).ToArray();
            Assert.That(levelOne.Length, Is.EqualTo(300));
            Assert.That(levelOne.Distinct(), Is.EquivalentTo(new[] {
                "infected-sprinter", "infected-standard", "infected-hulking", "infected-dog", "infected-boar",
                "infected-water-deer", "infected-rat-cluster"
            }));
            Assert.That(levelOne.Skip(1).Where((id, index) => id == levelOne[index]), Is.Not.Empty);
            Assert.That(legacyLevelOne.Distinct().Count(), Is.EqualTo(5));
            Assert.That(legacyLevelOne.Skip(5), Is.EqualTo(legacyLevelOne.Take(295)));
            Assert.That(scheduled.Select(row => row.Point.Id), Is.EqualTo(original.Select(row => row.Point.Id)));
            Assert.That(scheduled.Where(row => row.Grade > 1).Select(row => row.Monster.Id),
                Is.EqualTo(original.Where(row => row.Grade > 1).Select(row => row.Monster.Id)));

            List<SurvivalWaveRun.SpawnRequest> FirstWave(SurvivalWaveRun run)
            {
                var requests = new List<SurvivalWaveRun.SpawnRequest>();
                run.Advance(settings.intervalSeconds + settings.spreadSeconds, Add);
                for (int frames = 0; frames < 128 && requests.Count < settings.waves[0].Total; frames++)
                    run.Advance(.01, Add);
                Assert.That(requests.Count, Is.EqualTo(settings.waves[0].Total));
                return requests;

                bool Add(SurvivalWaveRun.SpawnRequest request)
                {
                    requests.Add(request);
                    return true;
                }
            }
        }

        [TestCase(false)]
        [TestCase(true)]
        public void LevelTwoPoolResumesTheSameOrdinalUnderNewAndPreviousRules(bool previousRules)
        {
            var settings = Settings;
            var catalog = MonsterCatalog.Live;
            var run = new SurvivalWaveRun(settings, 320, Points(), catalog);
            if (previousRules)
            {
                var oldSave = run.Snapshot;
                oldSave.uniformLevelTwo = false;
                Assert.That(run.TryRestore(oldSave), Is.True);
            }

            var issued = new List<string>();
            run.Advance(2d * settings.intervalSeconds + settings.spreadSeconds, RecordUntilRetry);
            int preparationFrames = 0;
            while (issued.Count < 3 && preparationFrames++ < 128) run.Advance(.01, RecordUntilRetry);
            Assert.That(issued.Count, Is.EqualTo(3));
            var saved = JsonUtility.FromJson<SurvivalWaveState>(JsonUtility.ToJson(run.Snapshot));
            Assert.That(saved.uniformLevelOne, Is.True);
            Assert.That(saved.uniformLevelTwo, Is.EqualTo(!previousRules));

            var restored = new SurvivalWaveRun(settings, 999, Points(), catalog);
            Assert.That(restored.TryRestore(saved), Is.True);
            var expected = ReadRestOfSecondWave(run);
            var replay = ReadRestOfSecondWave(restored);
            Assert.That(replay, Is.EqualTo(expected));
            issued.AddRange(replay.Where(row => row.Grade == 2).Select(row => row.Definition));
            Assert.That(issued.Count, Is.EqualTo(settings.waves[1].level2));

            var original = new[] { "infected-enhanced", "mutant-hound", "infected-armored", "infected-toxic" };
            var additions = new[] { "infected-soldier-burst", "infected-soldier-ranged", "contaminated-mutant" };
            Assert.That(issued.Distinct(), Is.EquivalentTo(previousRules ? original : original.Concat(additions)));
            if (previousRules)
                Assert.That(issued.Skip(4), Is.EqualTo(issued.Take(issued.Count - 4)));
            else
                Assert.That(issued.Skip(1).Where((id, index) => id == issued[index]), Is.Not.Empty);

            bool RecordUntilRetry(SurvivalWaveRun.SpawnRequest request)
            {
                if (request.Grade != 2) return true;
                if (issued.Count == 3) return false;
                issued.Add(request.Monster.Id);
                return true;
            }

            List<(int Grade, string Point, string Definition)> ReadRestOfSecondWave(SurvivalWaveRun source)
            {
                var list = new List<(int, string, string)>();
                int total = settings.waves[0].Total + settings.waves[1].Total;
                for (int frames = 0; frames < 128 && source.Generated.Total < total; frames++)
                    source.Advance(.01, request =>
                    {
                        list.Add((request.Grade, request.Point.Id, request.Monster.Id));
                        return true;
                    });
                Assert.That(source.Generated.Total, Is.EqualTo(total));
                return list;
            }
        }

        [TestCase(false)]
        [TestCase(true)]
        public void LevelThreePoolPreservesPendingDrawAndTotalsAcrossRestore(bool previousRules)
        {
            var settings = Settings;
            var catalog = MonsterCatalog.Live;
            var run = new SurvivalWaveRun(settings, 320, Points(), catalog);
            if (previousRules)
            {
                // Snapshots written before the LV3 rollout have no uniformLevelThree field.
                var oldSave = run.Snapshot;
                oldSave.uniformLevelThree = false;
                Assert.That(run.TryRestore(oldSave), Is.True);
            }

            string first = null;
            string pending = null;
            run.Advance(settings.intervalSeconds + settings.spreadSeconds, AcceptFirstLevelThree);
            for (int frames = 0; pending == null && frames < 64; frames++)
                run.Advance(.01, AcceptFirstLevelThree);
            Assert.That(first, Is.Not.Null);
            Assert.That(pending, Is.Not.Null);

            var saved = JsonUtility.FromJson<SurvivalWaveState>(JsonUtility.ToJson(run.Snapshot));
            Assert.That(saved.uniformLevelOne && saved.uniformLevelTwo, Is.True);
            Assert.That(saved.uniformLevelThree, Is.EqualTo(!previousRules));
            var restored = new SurvivalWaveRun(settings, 99, Points(), catalog);
            Assert.That(restored.TryRestore(saved), Is.True);

            var remaining = ReadRemaining(run);
            var replay = ReadRemaining(restored);
            Assert.That(replay, Is.EqualTo(remaining));
            Assert.That(replay[0].Definition, Is.EqualTo(pending));
            var levelThree = replay.Where(row => row.Grade == 3).Select(row => row.Definition).Prepend(first).ToArray();
            var legacy = new[] { "experiment-giant", "hunter", "carrier" };
            var added = new[] { "brute", "reaper", "creeper" };
            Assert.That(levelThree.Distinct(), Is.EquivalentTo(previousRules ? legacy : legacy.Concat(added)));
            if (!previousRules)
                Assert.That(levelThree.Skip(1).Where((id, index) => id == levelThree[index]), Is.Not.Empty);

            bool AcceptFirstLevelThree(SurvivalWaveRun.SpawnRequest request)
            {
                if (request.Grade != 3) return true;
                if (first == null)
                {
                    first = request.Monster.Id;
                    return true;
                }
                pending = request.Monster.Id;
                return false;
            }

            List<(int Wave, int Grade, string Point, string Definition)> ReadRemaining(SurvivalWaveRun source)
            {
                var list = new List<(int, int, string, string)>();
                source.Advance(settings.waves.Length * (double)settings.intervalSeconds, Record);
                for (int frames = 0; !source.Complete && frames < 1024; frames++)
                    source.Advance(.01, Record);
                Assert.That(source.Complete, Is.True);
                Assert.That(source.Generated, Is.EqualTo(settings.waves.Aggregate(default(WaveGradeCounts),
                    (total, counts) => total.Add(counts))));
                return list;

                bool Record(SurvivalWaveRun.SpawnRequest request)
                {
                    list.Add((request.Wave, request.Grade, request.Point.Id, request.Monster.Id));
                    return true;
                }
            }
        }

        [TestCase(false)]
        [TestCase(true)]
        public void LevelFourCapAndFallbackPreserveTotalsAndPendingDrawAfterRestore(bool previousRules)
        {
            var settings = new SurvivalWaveSettings { waves = new WaveGradeCounts[] { new(8, 0, 2, 15), new(20, 0, 0, 0) } };
            var catalog = MonsterCatalog.Live;
            var run = new SurvivalWaveRun(settings, 320, Points(), catalog);
            if (previousRules)
            {
                var json = JsonUtility.ToJson(run.Snapshot).Replace(",\"uniformLevelFour\":true", "");
                var legacy = JsonUtility.FromJson<SurvivalWaveState>(json);
                Assert.That(legacy.uniformLevelFour, Is.False);
                Assert.That(run.TryRestore(legacy), Is.True);
            }

            var first = new List<(int Grade, string Point, string Id)>();
            (int Grade, string Point, string Id) pending = default;
            run.Advance(settings.intervalSeconds + settings.spreadSeconds, request =>
            {
                if (first.Count(row => row.Grade == 4) < 4)
                {
                    first.Add(Key(request));
                    return true;
                }
                pending = Key(request);
                return false;
            });
            Assert.That(pending.Grade, Is.EqualTo(4));

            var restored = new SurvivalWaveRun(settings, 123, Points(), catalog);
            Assert.That(restored.TryRestore(JsonUtility.FromJson<SurvivalWaveState>(JsonUtility.ToJson(run.Snapshot))), Is.True);
            var preview = run.PreviewCopy();
            var expectedCounts = previousRules ? new WaveGradeCounts(8, 0, 2, 15) : new WaveGradeCounts(8, 0, 5, 12);
            var remaining = FinishWave(run);
            Assert.That(remaining[0], Is.EqualTo(pending));
            Assert.That(FinishWave(restored), Is.EqualTo(remaining));
            Assert.That(FinishWave(preview), Is.EqualTo(remaining));

            var ids = first.Concat(remaining).Where(row => row.Grade == 4).Select(row => row.Id).ToArray();
            var legacyIds = new[] { "titan", "alpha-predator", "hive-mother" };
            if (previousRules)
            {
                Assert.That(ids.Distinct(), Is.EquivalentTo(legacyIds));
                Assert.That(ids.Skip(3), Is.EqualTo(ids.Take(ids.Length - 3)));
            }
            else
            {
                var allIds = legacyIds.Concat(new[] { "colossus", "leviathan", "mentalis" });
                Assert.That(ids.Distinct(), Is.EquivalentTo(allIds));
                Assert.That(ids.GroupBy(id => id).Select(group => group.Count()), Is.All.EqualTo(2));
            }

            List<(int Grade, string Point, string Id)> FinishWave(SurvivalWaveRun source)
            {
                var list = new List<(int, string, string)>();
                source.Advance(.01, request =>
                {
                    list.Add(Key(request));
                    return true;
                });
                Assert.That(source.Generated, Is.EqualTo(expectedCounts));
                Assert.That(source.Planned.Total, Is.EqualTo(25));
                return list;
            }

            static (int Grade, string Point, string Id) Key(SurvivalWaveRun.SpawnRequest request) =>
                (request.Grade, request.Point.Id, request.Monster.Id);
        }

        [TestCase(0, 0)]
        [TestCase(7, 2)]
        [TestCase(15, 5)]
        [TestCase(25, 8)]
        public void AirCompositionUsesHalfUp(int count, int air) =>
            Assert.That(SurvivalWaveRun.AirReplacementCount(count), Is.EqualTo(air));

        [Test]
        public void MixedHabitatsUseApprovedWaveBoundariesAndStayOutOfLiveDispatch()
        {
            var settings = new SurvivalWaveSettings
            {
                waves = Enumerable.Repeat(new WaveGradeCounts(15, 7, 0, 17), 9)
                    .Append(new WaveGradeCounts(20, 0, 0, 0)).ToArray()
            };
            var catalog = MonsterCatalog.Live;
            var plan = SurvivalWaveRun.CreateCompositionPreview(settings, 121, Points(), catalog);
            var live = new SurvivalWaveRun(settings, 121, Points(), catalog);
            Assert.That(live.TryRestore(plan.Snapshot), Is.False);
            Assert.That(plan.TryRestore(live.Snapshot), Is.False);
            for (int wave = 1; wave <= 10; wave++)
            {
                var previewRows = ReadWave(plan, wave);
                var liveRows = ReadWave(live, wave);
                bool airWave = wave is 3 or 5 or 7 or 9;
                Assert.That(previewRows.Count(request => request.Grade == 1 && request.Monster.Habitat == MonsterHabitat.Air),
                    Is.EqualTo(airWave ? 5 : 0));
                Assert.That(previewRows.Count(request => request.Grade == 2 && request.Monster.Habitat == MonsterHabitat.Air),
                    Is.EqualTo(airWave ? 2 : 0));
                Assert.That(previewRows.Count(request => request.Grade == 3 && request.Monster.Habitat == MonsterHabitat.Air), Is.Zero);
                var levelFour = previewRows.Where(request => request.Grade == 4).Select(request => request.Monster.Id).ToArray();
                Assert.That(levelFour.Count(value => value == "storm-wyvern"), Is.EqualTo(airWave ? 2 : 0));
                Assert.That(levelFour.Count(value => value == "abyss-worm"), Is.EqualTo(wave is >= 5 and < 10 ? 2 : 0));
                Assert.That(levelFour.GroupBy(value => value).Select(group => group.Count()), Is.All.EqualTo(2));
                Assert.That(previewRows.Count(request => request.Grade == 3), Is.EqualTo(settings.waves[wave - 1].level4 - levelFour.Length));
                Assert.That(previewRows.Select(request => request.Point.Id), Is.EqualTo(liveRows.Select(request => request.Point.Id)));
                Assert.That(liveRows.All(request => request.Monster.Habitat == MonsterHabitat.Ground &&
                    request.CanDispatchToFactory), Is.True);
                Assert.That(previewRows.Where(request => request.Monster.Habitat != MonsterHabitat.Ground)
                    .All(request => request.CanDispatchToFactory), Is.True);
                Assert.That(liveRows.Count, Is.EqualTo(settings.waves[wave - 1].Total));
            }
        }

        [Test]
        public void CompositionPreviewRestoresAirSlotAndUsesSameGradeGroundWhenAirIsUnavailable()
        {
            var settings = new SurvivalWaveSettings
            {
                intervalSeconds = 900,
                waves = new WaveGradeCounts[] { new(15, 7, 7, 6), new(20, 0, 0, 0) }
            };
            var catalog = MonsterCatalog.Live;
            var plan = SurvivalWaveRun.CreateCompositionPreview(settings, 123, Points(), catalog);
            SurvivalWaveRun.SpawnRequest pending = default;
            plan.Advance(975, request =>
            {
                if (request.Monster.Habitat != MonsterHabitat.Air) return true;
                pending = request;
                return false;
            });
            Assert.That(pending.Monster.Id, Is.EqualTo("infected-crow"));
            Assert.That(plan.Generated.Total, Is.EqualTo(10));
            var restored = SurvivalWaveRun.CreateCompositionPreview(settings, 999, Points(), catalog);
            Assert.That(restored.TryRestore(JsonUtility.FromJson<SurvivalWaveState>(JsonUtility.ToJson(plan.Snapshot))), Is.True);
            var sourceRest = ReadWave(plan, 1);
            var restoredRest = ReadWave(restored, 1);
            Assert.That(restoredRest.Select(RowKey), Is.EqualTo(sourceRest.Select(RowKey)));
            Assert.That(restoredRest.First().Monster.Id, Is.EqualTo(pending.Monster.Id));
            Assert.That(restoredRest.Count(request => request.Monster.Id == "flying-experiment"), Is.EqualTo(2));

            var grades = Enumerable.Range(1, 4).Select(level => new MonsterCatalogAsset.Grade
                { level = level, attackInterval = 1, criticalDamagePercent = 100 }).ToArray();
            var entries = grades.Select(grade => new MonsterCatalogAsset.Entry
            {
                id = "ground-fixture-" + grade.level, grade = grade.level, health = 1,
                movementStat = 1, attackMin = 1, attackMax = 1
            }).ToArray();
            var groundOnly = new MonsterCatalog(grades, entries);
            var noAir = SurvivalWaveRun.CreateCompositionPreview(settings, 123, Points(), groundOnly);
            var fallback = ReadWave(noAir, 1, interval: 900);
            Assert.That(fallback.Count(request => request.Grade == 1), Is.EqualTo(15));
            Assert.That(fallback.Count(request => request.Grade == 2), Is.EqualTo(7));
            Assert.That(fallback.Count(request => request.Grade == 3), Is.EqualTo(11));
            Assert.That(fallback.Count(request => request.Grade == 4), Is.EqualTo(2));
            Assert.That(fallback.All(request => request.Monster.Habitat == MonsterHabitat.Ground), Is.True);

            static (int Grade, string Id, string Point) RowKey(SurvivalWaveRun.SpawnRequest row) =>
                (row.Grade, row.Monster.Id, row.Point.Id);
        }

        private static List<SurvivalWaveRun.SpawnRequest> ReadWave(SurvivalWaveRun run, int wave, int interval = 300)
        {
            var requests = new List<SurvivalWaveRun.SpawnRequest>();
            double elapsed = wave * (double)interval + 75;
            run.Advance(Math.Max(.01, elapsed - run.Snapshot.elapsed), Record);
            for (int i = 0; run.Snapshot.nextRow < wave && i < 128; i++) run.Advance(.01, Record);
            Assert.That(run.Snapshot.nextRow, Is.EqualTo(wave));
            return requests;

            bool Record(SurvivalWaveRun.SpawnRequest request)
            {
                Assert.That(request.Wave, Is.EqualTo(wave));
                requests.Add(request);
                return true;
            }
        }

        [Test]
        public void LiveCrowUsesApprovedAirReplacementAndOlderStateKeepsGroundSelection()
        {
            var settings = new SurvivalWaveSettings
            {
                intervalSeconds = 300,
                waves = Enumerable.Repeat(new WaveGradeCounts(15, 7, 0, 0), 3)
                    .Append(new WaveGradeCounts(20, 0, 0, 0)).ToArray()
            };
            var catalog = MonsterCatalog.Live;
            var live = new SurvivalWaveRun(settings, 121, Points(), catalog, enableLiveAir: true);
            var legacy = new SurvivalWaveRun(settings, 121, Points(), catalog);
            var restored = new SurvivalWaveRun(settings, 121, Points(), catalog, enableLiveAir: true);
            Assert.That(restored.TryRestore(legacy.Snapshot), Is.True);
            Assert.That(restored.Snapshot.liveAirEnabled, Is.False);

            for (int wave = 1; wave <= 4; wave++)
            {
                var actual = ReadWave(live, wave);
                var previous = ReadWave(legacy, wave);
                var resumed = ReadWave(restored, wave);
                Assert.That(actual.Select(row => row.Point.Id), Is.EqualTo(previous.Select(row => row.Point.Id)));
                Assert.That(actual.Select(row => row.Grade), Is.EqualTo(previous.Select(row => row.Grade)));
                Assert.That(resumed.Select(row => row.Monster.Id), Is.EqualTo(previous.Select(row => row.Monster.Id)));
                Assert.That(actual.Count(row => row.Monster.Id == "infected-crow"), Is.EqualTo(wave == 3 ? 5 : 0));
                Assert.That(actual.All(row => row.CanDispatchToFactory), Is.True);
            }
        }

        [Test]
        public void ExpandedLiveAirPreservesCrowOnlySaveAndLevelFourFallback()
        {
            var settings = new SurvivalWaveSettings
            {
                intervalSeconds = 300,
                waves = Enumerable.Repeat(new WaveGradeCounts(15, 7, 7, 17), 3)
                    .Append(new WaveGradeCounts(20, 0, 0, 0)).ToArray()
            };
            var catalog = MonsterCatalog.Live;
            var expanded = new SurvivalWaveRun(settings, 121, Points(), catalog, enableExtendedLiveAir: true);
            var crowOnly = new SurvivalWaveRun(settings, 121, Points(), catalog, enableLiveAir: true);
            var restored = new SurvivalWaveRun(settings, 121, Points(), catalog, enableExtendedLiveAir: true);
            Assert.That(restored.TryRestore(crowOnly.Snapshot), Is.True);
            Assert.That(restored.Snapshot.extendedLiveAirEnabled, Is.False);

            for (int wave = 1; wave <= 4; wave++)
            {
                var old = ReadWave(crowOnly, wave);
                var resumed = ReadWave(restored, wave);
                var current = ReadWave(expanded, wave);
                Assert.That(resumed.Select(row => row.Monster.Id), Is.EqualTo(old.Select(row => row.Monster.Id)));
                Assert.That(current.Select(row => row.Point.Id), Is.EqualTo(old.Select(row => row.Point.Id)));
                Assert.That(current.Count, Is.EqualTo(settings.waves[wave - 1].Total));
                var air = current.Where(row => row.Monster.Habitat == MonsterHabitat.Air).ToArray();
                if (wave != 3)
                {
                    Assert.That(air, Is.Empty);
                    continue;
                }
                foreach (var (id, count) in new[] { ("infected-crow", 5), ("mutant-bat", 2), ("flying-experiment", 2), ("storm-wyvern", 2) })
                    Assert.That(air.Count(row => row.Monster.Id == id), Is.EqualTo(count), id);
                Assert.That(current.Where(row => row.Grade == 4).GroupBy(row => row.Monster.Id)
                    .Select(group => group.Count()), Is.All.EqualTo(2));
                Assert.That(current.Count(row => row.Grade == 3), Is.EqualTo(10));
                Assert.That(old.Count(row => row.Grade == 3), Is.EqualTo(12));
            }
        }

        [Test]
        public void LiveWormUsesTwentyFiveMinuteLevelFourPoolAndKeepsOlderAirOnlySaves()
        {
            var settings = new SurvivalWaveSettings
            {
                intervalSeconds = 300,
                waves = Enumerable.Repeat(new WaveGradeCounts(15, 7, 7, 18), 6)
                    .Append(new WaveGradeCounts(20, 0, 0, 0)).ToArray()
            };
            var catalog = MonsterCatalog.Live;
            var worm = catalog.Find("abyss-worm");
            Assert.That(worm.CanSpawnDirectWave, Is.True);
            Assert.That((worm.Health, worm.Defense, worm.MovementStat, worm.CriticalDefense, worm.BodyLengthMeters, worm.SizeTypeId),
                Is.EqualTo((30000, (int?)50, 3f, (float?).30f, (float?)25f, CombatTypeId.Colossal)));
            var live = new SurvivalWaveRun(settings, 121, Points(), catalog, enableLiveUnderground: true);
            var airOnly = new SurvivalWaveRun(settings, 121, Points(), catalog, enableExtendedLiveAir: true);
            var restored = new SurvivalWaveRun(settings, 121, Points(), catalog, enableLiveUnderground: true);
            Assert.That(restored.TryRestore(airOnly.Snapshot), Is.True);
            Assert.That(restored.Snapshot.liveUndergroundEnabled, Is.False);
            Assert.That(live.AllowsDirectWaveCreature(live.Snapshot, 4, worm), Is.False);
            Assert.That(live.AllowsDirectWaveCreature(live.Snapshot, 5, worm), Is.True);
            Assert.That(live.AllowsDirectWaveCreature(live.Snapshot, 6, worm), Is.True);
            Assert.That(live.AllowsDirectWaveCreature(live.Snapshot, 7, worm), Is.False);

            for (int wave = 1; wave <= 7; wave++)
            {
                var old = ReadWave(airOnly, wave);
                var resumed = ReadWave(restored, wave);
                var current = ReadWave(live, wave);
                Assert.That(resumed.Select(row => row.Monster.Id), Is.EqualTo(old.Select(row => row.Monster.Id)));
                Assert.That(current.Select(row => row.Point.Id), Is.EqualTo(old.Select(row => row.Point.Id)));
                Assert.That(current.Count, Is.EqualTo(settings.waves[wave - 1].Total));
                bool wormWave = wave is 5 or 6;
                Assert.That(current.Count(row => row.Monster.Id == worm.Id), Is.EqualTo(wormWave ? 2 : 0));
                Assert.That(current.Count(row => row.Grade == 3), Is.EqualTo(old.Count(row => row.Grade == 3) - (wormWave ? 2 : 0)));
                Assert.That(current.Where(row => row.Grade == 4).GroupBy(row => row.Monster.Id)
                    .All(group => group.Count() <= 2), Is.True);
            }
        }

        [Test]
        public void PreviewRequestsResolveNonGroundMarkerIdsAndBoundsWithoutActors()
        {
            var settings = new SurvivalWaveSettings
            {
                intervalSeconds = 300,
                waves = Enumerable.Repeat(new WaveGradeCounts(15, 7, 7, 17), 9)
                    .Append(new WaveGradeCounts(20, 0, 0, 0)).ToArray()
            };
            var plan = SurvivalWaveRun.CreateCompositionPreview(settings, 23, Points(), MonsterCatalog.Live);
            var bounds = Rect.MinMaxRect(0, -1, 20, 1);
            var ids = new HashSet<string>();
            for (int wave = 1; wave <= 10; wave++)
            {
                foreach (var request in ReadWave(plan, wave))
                {
                    bool nonGround = request.Monster.Habitat != MonsterHabitat.Ground;
                    Assert.That(request.TryGetNeutralPlacement(bounds, out var marker), Is.EqualTo(nonGround));
                    if (!nonGround) continue;

                    Assert.That(request.Monster.CanSpawn, Is.False);
                    var saved = JsonUtility.FromJson<NeutralCreaturePlacement>(JsonUtility.ToJson(marker));
                    Assert.That(saved.TryResolve(bounds, out var definition), Is.True);
                    Assert.That((definition.Id, definition.Habitat, saved.position),
                        Is.EqualTo((request.Monster.Id, request.Monster.Habitat, request.Point.Position)));
                    ids.Add(definition.Id);

                    saved.position.x = bounds.xMax;
                    Assert.That(saved.TryResolve(bounds, out _), Is.False);
                    saved.position = request.Point.Position;
                    saved.position.y = float.NaN;
                    Assert.That(saved.TryResolve(bounds, out _), Is.False);
                    saved.position = request.Point.Position;
                    saved.definitionId = "missing-id";
                    Assert.That(saved.TryResolve(bounds, out _), Is.False);
                }
            }
            Assert.That(ids, Is.EquivalentTo(new[]
                { "infected-crow", "mutant-bat", "flying-experiment", "storm-wyvern", "abyss-worm" }));
        }

        [Test]
        public void ThirtySecondNoticeFollowsOnlyTheCurrentUnstartedWaveAcrossRestore()
        {
            var run = new SurvivalWaveRun(Settings, 52, Points(), MonsterCatalog.Live);
            run.Advance(269.5, _ => false);
            Assert.That(run.Notice, Is.Null);
            run.Advance(.5, _ => false);
            Assert.That(run.Notice, Is.EqualTo((1, 30, false)));
            var restored = new SurvivalWaveRun(Settings, 52, Points(), MonsterCatalog.Live);
            Assert.That(restored.TryRestore(run.Snapshot), Is.True);
            Assert.That(restored.Notice, Is.EqualTo(run.Notice));
            restored.Advance(30, _ => false);
            Assert.That(restored.Notice, Is.Null);
            Assert.That(restored.Spawning, Is.True);
            var jump = new SurvivalWaveRun(Settings, 52, Points(), MonsterCatalog.Live);
            jump.Advance(2970, _ => false);
            Assert.That(jump.Notice, Is.EqualTo((10, 30, true)));
            jump.Stop();
            Assert.That(jump.Notice, Is.Null);
        }

        [Test]
        public void PauseFailureRetryBudgetAndRestorePreserveTheNextRequestAndCounts()
        {
            var settings = Settings;
            var points = Points();
            var run = new SurvivalWaveRun(settings, 10, points, MonsterCatalog.Live);
            run.Advance(299, _ => throw new InvalidOperationException());
            run.Advance(0, _ => throw new InvalidOperationException());
            Assert.That(run.SecondsUntilNext, Is.EqualTo(1));

            SurvivalWaveRun.SpawnRequest rejected = default;
            run.Advance(1, request => { rejected = request; return false; });
            Assert.That(run.Generated.Total, Is.Zero);
            run.Advance(.01, request =>
            {
                Assert.That(request.Point.Id, Is.EqualTo(rejected.Point.Id));
                Assert.That(request.Monster.Id, Is.EqualTo(rejected.Monster.Id));
                return true;
            });
            run.RecordDefeat(1);
            Assert.That(run.Defeated.level1, Is.EqualTo(1));
            Assert.That(run.Active.Total, Is.Zero);
            run.RecordDefeat(1);
            Assert.That(run.Defeated.level1, Is.EqualTo(1));

            var snapshot = JsonUtility.FromJson<SurvivalWaveState>(JsonUtility.ToJson(run.Snapshot));
            var restored = new SurvivalWaveRun(settings, 99, points, MonsterCatalog.Live);
            Assert.That(restored.TryRestore(snapshot), Is.True);
            var first = new List<(int, string, string)>();
            var second = new List<(int, string, string)>();
            run.Advance(75, request => { first.Add((request.Grade, request.Point.Id, request.Monster.Id)); return true; });
            restored.Advance(75, request => { second.Add((request.Grade, request.Point.Id, request.Monster.Id)); return true; });
            Assert.That(first.Count, Is.EqualTo(settings.spawnsPerFrame));
            Assert.That(second, Is.EqualTo(first));
            Assert.That(restored.Generated, Is.EqualTo(run.Generated));
            restored.Stop();
            restored.Advance(500, _ => throw new InvalidOperationException());
            Assert.That(restored.Generated, Is.EqualTo(run.Generated));
            Assert.That(restored.TryRestore(default), Is.False);
            points[0] = points[1];
            Assert.Throws<ArgumentException>(() => new SurvivalWaveRun(settings, 10, points, MonsterCatalog.Live));
        }
    }
}
