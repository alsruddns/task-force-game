using System;
using System.Linq;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace TaskForce.Rts.Tests
{
    public sealed class RoamingRunTests
    {
        private static Map01Layout Layout => AssetDatabase.LoadAssetAtPath<Map01Layout>("Assets/TaskForce/Data/Map01Layout.asset");

        [Test]
        public void RegionWeightsAndInitialAndPeriodicCountsMatchThePlanThroughFiftyMinutes()
        {
            var run = new RoamingRun(Layout.roaming, 71, MonsterCatalog.Live);
            var weights = Enumerable.Range(0, 100).Select(run.RegionForRoll).ToLookup(id => id);
            Assert.That(weights["forward-base"].Count(), Is.Zero);
            Assert.That(weights["forest-checkpoint"].Count(), Is.EqualTo(15));
            Assert.That(weights["military"].Count(), Is.EqualTo(20));
            Assert.That(weights["research"].Count(), Is.EqualTo(15));
            Assert.That(weights["city-hospital"].Count(), Is.EqualTo(25));
            Assert.That(weights["industry-logistics"].Count(), Is.EqualTo(15));
            Assert.That(weights["port"].Count(), Is.EqualTo(10));

            RoamingBlock Spawn(RoamingRun.Request request)
            {
                Assert.That(request.Monster.Grade, Is.EqualTo(1));
                Assert.That(request.Monster.Habitat, Is.EqualTo(MonsterHabitat.Ground));
                Assert.That(request.Region, Is.Not.EqualTo("forward-base"));
                return RoamingBlock.None;
            }

            Assert.That(run.Planned, Is.EqualTo(300));
            Assert.That(run.Created, Is.Zero);
            for (int batch = 0; batch <= 25; batch++)
            {
                if (batch > 0)
                {
                    run.Advance(batch * 120 - .01 - run.Elapsed, Spawn);
                    Assert.That(run.Planned, Is.EqualTo(300 + (batch - 1) * 100));
                }
                run.Advance(Math.Max(.01, batch * 120 - run.Elapsed), Spawn);
                for (int i = 0; i < 40 && run.Created < run.Planned; i++) run.Advance(.01, Spawn);
                Assert.That(run.Created, Is.EqualTo(300 + batch * 100));
            }
            run.Advance(120, Spawn);
            Assert.That(run.Planned, Is.EqualTo(2800));
            Assert.That(run.Active, Is.EqualTo(2800));
        }

        [Test]
        public void BothSchedulesCrossTenMinutesWithoutSharingCounts()
        {
            var roaming = new RoamingRun(Layout.roaming, 31, MonsterCatalog.Live);
            var points = Enumerable.Range(0, 20).Select(i =>
                new SurvivalWaveRun.SpawnPoint(Map01Layout.WaveId(i), new Vector3(i, 0, 0))).ToArray();
            var waves = new SurvivalWaveRun(Layout.survivalWaves, 31, points, MonsterCatalog.Live);
            roaming.Advance(599.99, _ => RoamingBlock.None);
            waves.Advance(599.99, _ => true);
            Assert.That(roaming.Planned, Is.EqualTo(700));
            Assert.That(waves.Wave, Is.EqualTo(1));
            roaming.Advance(.02, _ => RoamingBlock.None);
            waves.Advance(.02, _ => true);
            Assert.That(roaming.Planned, Is.EqualTo(800));
            Assert.That(waves.Wave, Is.EqualTo(2));
            Assert.That(waves.Planned, Is.EqualTo(new WaveGradeCounts(700, 105, 8, 3)));
            roaming.RecordDefeat();
            Assert.That(roaming.Defeated, Is.EqualTo(1));
            Assert.That(waves.Defeated.Total, Is.Zero);
        }

        [Test]
        public void SnapshotRestoresTheNextRegionAndSeedAndAccountsForTerminalRejections()
        {
            var run = new RoamingRun(Layout.roaming, 35, MonsterCatalog.Live);
            run.Advance(.1, _ => RoamingBlock.Visible);
            Assert.That(run.Skipped, Is.EqualTo(8));
            Assert.That(run.Blocked(RoamingBlock.Visible), Is.EqualTo(8));
            run.Advance(.1, _ => RoamingBlock.None);
            run.RecordDefeat();
            var restored = new RoamingRun(Layout.roaming, -9, MonsterCatalog.Live);
            var snapshot = JsonUtility.FromJson<RoamingState>(JsonUtility.ToJson(run.Snapshot));
            Assert.That(restored.TryRestore(snapshot), Is.True);
            Assert.That(restored.Active, Is.EqualTo(7));
            Assert.That(restored.Defeated, Is.EqualTo(1));

            var requests = new System.Collections.Generic.Queue<(string, int, string)>();
            run.Advance(.2, r => { requests.Enqueue((r.Region, r.SiteSeed, r.Monster.Id)); return RoamingBlock.Unreachable; });
            restored.Advance(.2, r =>
            {
                Assert.That((r.Region, r.SiteSeed, r.Monster.Id), Is.EqualTo(requests.Dequeue()));
                return RoamingBlock.Unreachable;
            });
            Assert.That(restored.Blocked(RoamingBlock.Unreachable), Is.EqualTo(8));
            Assert.That(restored.Skipped, Is.EqualTo(16));
            Assert.That(requests, Is.Empty);
            double before = restored.Elapsed;
            restored.Advance(0, _ => throw new InvalidOperationException());
            restored.Stop();
            restored.Advance(120, _ => throw new InvalidOperationException());
            Assert.That(restored.Elapsed, Is.EqualTo(before));
            Assert.That(restored.TryRestore(default), Is.False);
        }
    }
}
