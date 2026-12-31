using System;
using System.Linq;
using System.Collections.Generic;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace TaskForce.Rts.Tests
{
    public sealed class RoamingRunTests
    {
        private static Map01Layout Layout => AssetDatabase.LoadAssetAtPath<Map01Layout>("Assets/TaskForce/Data/Map01Layout.asset");

        [Test]
        public void SameGradeCandidateDrawsAreIdenticalAcrossAllEligibleRegionsAfterRestore()
        {
            var catalog = MonsterCatalog.Live;
            var settings = JsonUtility.FromJson<RoamingSettings>(JsonUtility.ToJson(Layout.roaming));
            settings.slotsPerFrame = 2000;
            int firstMixedBatch = (settings.levelTwoUnlockSeconds + settings.intervalSeconds - 1) /
                settings.intervalSeconds * settings.intervalSeconds;
            var baseline = new RoamingRun(settings, 444, catalog);
            baseline.Advance(firstMixedBatch - 1, _ => RoamingBlock.None);
            var saved = JsonUtility.FromJson<RoamingState>(JsonUtility.ToJson(baseline.Snapshot));
            var expected = ReadBatch(baseline, null);
            var eligibleRegions = settings.weights.Where(row => row.percent > 0).Select(row => row.id).ToArray();
            Assert.That(eligibleRegions.Length, Is.EqualTo(6));
            foreach (var region in eligibleRegions)
            {
                settings.weights = new[] { new RoamingSettings.RegionWeight { id = region, percent = 100 } };
                var resumed = new RoamingRun(settings, 0, catalog);
                Assert.That(resumed.TryRestore(saved), Is.True);
                Assert.That(ReadBatch(resumed, region), Is.EqualTo(expected));
            }

            for (int grade = 1; grade <= 2; grade++)
            {
                var gradeDraws = expected.Where(row => row.Grade == grade).ToArray();
                Assert.That(gradeDraws.Length, Is.EqualTo(settings.periodicCount / 2));
                Assert.That(gradeDraws.Select(row => row.Definition).Distinct(), Is.EquivalentTo(catalog.Definitions
                    .Where(row => row.Grade == grade && row.CanSpawn && row.Habitat == MonsterHabitat.Ground)
                    .Select(row => row.Id)));
            }

            List<(int Grade, string Definition, int SiteSeed)> ReadBatch(RoamingRun run, string forcedRegion)
            {
                var result = new List<(int, string, int)>();
                run.Advance(1, request =>
                {
                    if (forcedRegion != null) Assert.That(request.Region, Is.EqualTo(forcedRegion));
                    result.Add((request.Monster.Grade, request.Monster.Id, request.SiteSeed));
                    return RoamingBlock.None;
                });
                return result;
            }
        }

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

            var requests = new List<RoamingRun.Request>();
            RoamingBlock Spawn(RoamingRun.Request request)
            {
                requests.Add(request);
                Assert.That(request.Monster.Grade, Is.InRange(1, 2));
                Assert.That(request.Monster.Habitat, Is.EqualTo(MonsterHabitat.Ground));
                Assert.That(request.Region, Is.Not.EqualTo("forward-base"));
                return RoamingBlock.None;
            }

            Assert.That(run.Planned, Is.EqualTo(300));
            Assert.That(run.Created, Is.Zero);
            for (int batch = 0; batch <= 25; batch++)
            {
                int start = requests.Count;
                if (batch > 0)
                {
                    run.Advance(batch * 120 - .01 - run.Elapsed, Spawn);
                    Assert.That(run.Planned, Is.EqualTo(300 + (batch - 1) * 100));
                }
                run.Advance(Math.Max(.01, batch * 120 - run.Elapsed), Spawn);
                for (int i = 0; i < 40 && run.Created < run.Planned; i++) run.Advance(.01, Spawn);
                Assert.That(run.Created, Is.EqualTo(300 + batch * 100));
                Assert.That(requests.Skip(start).Count(request => request.Monster.Grade == 2),
                    Is.EqualTo(batch < 8 ? 0 : 50));
            }
            run.Advance(120, Spawn);
            Assert.That(run.Planned, Is.EqualTo(2800));
            Assert.That(run.Active, Is.EqualTo(2800));
            Assert.That(requests.Count(request => request.Monster.Grade == 1), Is.EqualTo(1900));
            Assert.That(requests.Count(request => request.Monster.Grade == 2), Is.EqualTo(900));
            var levelOneIds = new[] { "infected-sprinter", "infected-standard", "infected-hulking", "infected-dog",
                "infected-boar", "infected-water-deer", "infected-rat-cluster" };
            var levelTwoIds = new[] { "infected-enhanced", "mutant-hound", "infected-armored", "infected-toxic",
                "infected-soldier-burst", "infected-soldier-ranged", "contaminated-mutant" };
            foreach (var region in requests.GroupBy(request => request.Region))
            {
                Assert.That(region.Where(request => request.Monster.Grade == 1).Select(request => request.Monster.Id).Distinct(),
                    Is.EquivalentTo(levelOneIds));
                Assert.That(region.Where(request => request.Monster.Grade == 2).Select(request => request.Monster.Id).Distinct(),
                    Is.EquivalentTo(levelTwoIds));
            }
        }

        [Test]
        public void LegacyCheckpointKeepsOldRequestSequenceAndRegionAndSiteDrawsMatchModernRun()
        {
            const int seed = 83;
            var settings = Layout.roaming;
            var catalog = MonsterCatalog.Live;
            var current = new RoamingRun(settings, seed, catalog);
            var legacy = new RoamingRun(settings, 999, catalog);
            var oldJson = JsonUtility.ToJson(current.Snapshot).Replace(",\"mixedGroundPool\":true", "");
            var oldState = JsonUtility.FromJson<RoamingState>(oldJson);
            Assert.That(oldState.mixedGroundPool, Is.False);
            Assert.That(legacy.TryRestore(oldState), Is.True);
            var baseIds = new[] { "infected-boar", "infected-dog", "infected-hulking", "infected-sprinter", "infected-standard" };
            var modernRequests = ReadThroughSixteenMinutes(current);
            var oldRequests = ReadThroughSixteenMinutes(legacy);
            for (int slot = 0; slot < oldRequests.Count; slot++)
            {
                var rng = new System.Random(unchecked(seed ^ (slot * 0x2ad68a9)));
                var expectedRegion = legacy.RegionForRoll(rng.Next(100));
                var expectedId = baseIds[rng.Next(baseIds.Length)];
                Assert.That((oldRequests[slot].Region, oldRequests[slot].SiteSeed, oldRequests[slot].Monster.Id),
                    Is.EqualTo((expectedRegion, rng.Next(), expectedId)));
                Assert.That((modernRequests[slot].Region, modernRequests[slot].SiteSeed),
                    Is.EqualTo((oldRequests[slot].Region, oldRequests[slot].SiteSeed)));
                Assert.That(modernRequests[slot].Monster.Grade, Is.EqualTo(slot < 1000 || slot % 2 == 0 ? 1 : 2));
            }

            List<RoamingRun.Request> ReadThroughSixteenMinutes(RoamingRun source)
            {
                var result = new List<RoamingRun.Request>();
                for (int frame = 0; frame < 160 && (frame == 0 || source.Created < source.Planned); frame++)
                    source.Advance(frame == 0 ? 960 : .01, request =>
                    {
                        result.Add(request);
                        return RoamingBlock.None;
                    });
                Assert.That(result.Count, Is.EqualTo(1100));
                return result;
            }
        }

        [TestCase(false)]
        [TestCase(true)]
        public void MixedBatchResumesNextIdAndSeedWithBothAcceptedAndBlockedRequests(bool nearSquad)
        {
            var settings = Layout.roaming;
            var catalog = MonsterCatalog.Live;
            var run = new RoamingRun(settings, 444, catalog);
            var block = nearSquad ? RoamingBlock.NearSquad : RoamingBlock.Unreachable;
            run.Advance(959.1, _ => RoamingBlock.None);
            for (int i = 0; i < 130 && run.Created < run.Planned; i++) run.Advance(.001, _ => RoamingBlock.None);
            Assert.That(run.Created, Is.EqualTo(1000));
            run.Advance(960 - run.Elapsed + .01, request =>
                request.Monster.Grade == 1 ? RoamingBlock.None : block);
            Assert.That(run.Created, Is.EqualTo(1004));
            Assert.That(run.Skipped, Is.EqualTo(4));

            var restored = new RoamingRun(settings, -1, catalog);
            var snapshot = JsonUtility.FromJson<RoamingState>(JsonUtility.ToJson(run.Snapshot));
            Assert.That(snapshot.mixedGroundPool, Is.True);
            Assert.That(restored.TryRestore(snapshot), Is.True);
            var expected = Finish(run);
            Assert.That(Finish(restored), Is.EqualTo(expected));
            Assert.That(expected.Count(entry => entry.Grade == 2), Is.EqualTo(46));
            Assert.That(restored.Created, Is.EqualTo(1050));
            Assert.That(restored.Skipped, Is.EqualTo(50));
            Assert.That(restored.Blocked(block), Is.EqualTo(50));

            List<(int Grade, string Region, int Seed, string Id)> Finish(RoamingRun source)
            {
                var list = new List<(int, string, int, string)>();
                for (int i = 0; i < 15 && source.Created + source.Skipped < source.Planned; i++)
                    source.Advance(.01, request =>
                    {
                        list.Add((request.Monster.Grade, request.Region, request.SiteSeed, request.Monster.Id));
                        return request.Monster.Grade == 1 ? RoamingBlock.None : block;
                    });
                Assert.That(list.Count, Is.EqualTo(92));
                return list;
            }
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

            var requests = new Queue<(string, int, string)>();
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
