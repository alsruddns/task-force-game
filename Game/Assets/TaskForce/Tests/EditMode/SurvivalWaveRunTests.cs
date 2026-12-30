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
                    bool Sink(SurvivalWaveRun.SpawnRequest request)
                    {
                        Assert.That(request.Wave, Is.EqualTo(row + 1));
                        Assert.That(request.Monster.Habitat, Is.EqualTo(MonsterHabitat.Ground));
                        Assert.That(request.Monster.Grade, Is.EqualTo(request.Grade));
                        points.Add(request.Point.Id);
                        touched[request.Wave % touched.Length]++;
                        grades[request.Grade - 1]++;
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
