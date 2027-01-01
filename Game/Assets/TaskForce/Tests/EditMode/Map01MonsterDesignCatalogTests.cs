using System;
using System.Linq;
using NUnit.Framework;

namespace TaskForce.Rts.Tests
{
    public sealed class Map01MonsterDesignCatalogTests
    {
        [Test]
        public void TerrainCuesKeepOneAnchorPerActiveSourceAndReleaseCapacityAtExpiry()
        {
            var cues = new TerrainCueBuffer();
            var titan = Guid.NewGuid();
            var colossus = Guid.NewGuid();
            var center = UnityEngine.Vector3.one;
            var landing = UnityEngine.Vector3.right * 12;
            Assert.That(cues.TryPlay(titan, TerrainCue.TitanImpact, center, 10), Is.True);
            Assert.That(cues.TryPlay(titan, TerrainCue.TitanImpact, landing, 10.1), Is.False);
            Assert.That(cues.TryPlay(colossus, TerrainCue.ColossusLanding, landing, 10.1), Is.True);
            Assert.That(cues[0].Anchor, Is.EqualTo(center));
            Assert.That(cues[1].Anchor, Is.EqualTo(landing));
            for (int index = 2; index < TerrainCueBuffer.Capacity; index++)
                Assert.That(cues.TryPlay(Guid.NewGuid(), TerrainCue.TitanImpact, center, 10.1), Is.True);
            Assert.That(cues.TryPlay(Guid.NewGuid(), TerrainCue.ColossusLanding, landing, 10.2), Is.False);

            cues.RemoveExpired(11);
            Assert.That(cues.Count, Is.EqualTo(1));
            Assert.That(cues[0].Kind, Is.EqualTo(TerrainCue.ColossusLanding));
            Assert.That(cues.TryPlay(titan, TerrainCue.TitanImpact, center, 11), Is.True);
            cues.RemoveExpired(12);
            Assert.That(cues.Count, Is.Zero);
        }

        [Test]
        public void CreatureStateEventsUseGameTimeChargeOnceAndResumeEachEmergencePhase()
        {
            var mana = new MonsterMana(MonsterManaProfile.For(Map01MonsterDesignCatalog.AlphaPredatorId));
            var frenzy = new AlphaPredatorFrenzy();
            Assert.That(frenzy.OnHealthDecreased(ref mana, 0, 100, 90), Is.False);
            mana.Recover(70);
            Assert.That(frenzy.OnHealthDecreased(ref mana, 10, 100, 100), Is.False);
            Assert.That(frenzy.OnHealthDecreased(ref mana, 10, 90, 100), Is.False);
            Assert.That(frenzy.OnHealthDecreased(ref mana, 10, 100, 0), Is.False);
            Assert.That(mana.Current, Is.EqualTo(120));
            Assert.That(frenzy.OnHealthDecreased(ref mana, 10, 100, 90), Is.True);
            Assert.That(frenzy.OnHealthDecreased(ref mana, 10, 90, 80), Is.False);
            Assert.That(frenzy.OnHealthDecreased(ref mana, 20, 80, 70), Is.False);
            Assert.That(mana.Current, Is.EqualTo(60));
            Assert.That(frenzy.OnHealthDecreased(ref mana, 70, 70, 60), Is.True);

            var emergence = new AbyssWormEmergence();
            Assert.That(emergence.TryStart(10), Is.True);
            Assert.That(emergence.PhaseAt(10.99), Is.EqualTo(AbyssWormEmergencePhase.Warning));
            Assert.That(emergence.TryStart(10.99), Is.False);
            Assert.That(emergence.PhaseAt(11), Is.EqualTo(AbyssWormEmergencePhase.Exposed));
            Assert.That(emergence.TryStart(11), Is.False);
            Assert.That(emergence.PhaseAt(12.5), Is.EqualTo(AbyssWormEmergencePhase.Underground));

            var saved = new MonsterCheckpoint
            {
                definition = Map01MonsterDesignCatalog.AbyssWormId, usesCatalog = true,
                habitat = MonsterHabitat.Underground, source = MonsterSpawnSource.Wave,
                abyssWormEmergenceRemaining = emergence.Remaining(10.5)
            };
            var restored = UnityEngine.JsonUtility.FromJson<MonsterCheckpoint>(UnityEngine.JsonUtility.ToJson(saved));
            Assert.That(restored.ValidAbyssWormState, Is.True);
            emergence.Restore(30, restored.abyssWormEmergenceRemaining, restored.abyssWormSurfaced);
            Assert.That(emergence.PhaseAt(30), Is.EqualTo(AbyssWormEmergencePhase.Warning));
            Assert.That(emergence.PhaseAt(30.5), Is.EqualTo(AbyssWormEmergencePhase.Exposed));
            saved.abyssWormEmergenceRemaining = emergence.Remaining(31.5);
            saved.abyssWormSurfaced = true;
            restored = UnityEngine.JsonUtility.FromJson<MonsterCheckpoint>(UnityEngine.JsonUtility.ToJson(saved));
            Assert.That(restored.ValidAbyssWormState, Is.True);
            emergence.Restore(40, restored.abyssWormEmergenceRemaining, restored.abyssWormSurfaced);
            Assert.That(emergence.PhaseAt(40), Is.EqualTo(AbyssWormEmergencePhase.Exposed));
            Assert.That(emergence.PhaseAt(40.5), Is.EqualTo(AbyssWormEmergencePhase.Underground));
            restored.abyssWormSurfaced = false;
            Assert.That(restored.ValidAbyssWormState, Is.False);
        }

        [Test]
        public void AbyssWormCheckpointAndFlareMarkerUseApprovedDisplayState()
        {
            const string id = Map01MonsterDesignCatalog.AbyssWormId;
            var design = Map01MonsterDesignCatalog.Find(id);
            Assert.That((design.MovementStat, design.AttackMin, design.AttackMax, design.AttackInterval),
                Is.EqualTo(((float?)3.2f, (int?)200, (int?)250, (float?)3f)));
            Assert.That(Map01MonsterDesignCatalog.AbyssWormEffectRadius, Is.EqualTo(5));
            Assert.That(MonsterManaProfile.For(id).Cost, Is.Zero);
            Assert.That(MonsterCatalog.Live.Find(id).Attack, Is.Null);

            var saved = new MonsterCheckpoint
            {
                id = Guid.NewGuid().ToString("N"), definition = id, usesCatalog = true,
                source = MonsterSpawnSource.Wave, habitat = MonsterHabitat.Underground,
                heightOffset = SandboxCreatureCheckpoint.HeightOffset(MonsterHabitat.Underground),
                floor = 1, grade = 4, generation = 1, wave = 1, spawnPoint = "fixture",
                order = Order.Stop, health = 30000, maximum = 30000
            };
            Assert.That(saved.Valid, Is.True);
            Assert.That(UnityEngine.JsonUtility.FromJson<MonsterCheckpoint>("{}").abyssWormSurfaced, Is.False);
            saved.abyssWormSurfaced = true;
            var restored = UnityEngine.JsonUtility.FromJson<MonsterCheckpoint>(UnityEngine.JsonUtility.ToJson(saved));
            Assert.That(restored.Valid && restored.abyssWormSurfaced, Is.True);
            restored.definition = Map01MonsterDesignCatalog.StormWyvernId;
            Assert.That(restored.Valid, Is.False);

            bool suppressed = false;
            var flares = new FlareVision(_ => suppressed);
            var point = UnityEngine.Vector3.zero;
            var inventory = RevealSource.InventoryIllumination;
            flares.Add(new FlareVision.RevealArea(point, 5, 10, planar: true));
            Assert.That(flares.Covers(point, 0, inventory), Is.False);
            flares.Add(new FlareVision.RevealArea(point, 5, 10, planar: true, source: inventory));
            Assert.That(flares.Covers(UnityEngine.Vector3.right * 5, 0, inventory), Is.True);
            Assert.That(flares.Covers(UnityEngine.Vector3.right * 6, 0, inventory), Is.False);
            suppressed = true;
            Assert.That(flares.Covers(point, 0, inventory), Is.False);
            suppressed = false;
            Assert.That(flares.Covers(point, 10, inventory), Is.False);
        }

        [Test]
        public void AlphaFrenzyPaysOnceAndKeepsBuffAndCooldownAcrossCheckpoint()
        {
            string id = Map01MonsterDesignCatalog.AlphaPredatorId;
            var mana = new MonsterMana(MonsterManaProfile.For(id));
            var frenzy = new AlphaPredatorFrenzy();
            Assert.That((mana.Profile.Maximum, mana.Current, mana.Profile.Cost, mana.Profile.Cooldown),
                Is.EqualTo((250, 50d, 60, 60)));
            Assert.That(frenzy.TryActivate(ref mana, 0), Is.False);
            mana.Recover(10);
            Assert.That(frenzy.TryActivate(ref mana, 10), Is.True);
            Assert.That(mana.Current, Is.Zero);
            mana.Recover(60);
            Assert.That(frenzy.TryActivate(ref mana, 13), Is.False);
            Assert.That(mana.Current, Is.EqualTo(60));

            var record = new MonsterCheckpoint
            {
                usesCatalog = true, definition = id, monsterManaRecorded = true, monsterMana = mana.Current,
                alphaFrenzyRemaining = frenzy.Remaining(13), alphaFrenzyCooldown = frenzy.CooldownRemaining(13)
            };
            var saved = UnityEngine.JsonUtility.FromJson<MonsterCheckpoint>(UnityEngine.JsonUtility.ToJson(record));
            Assert.That(saved.ValidAlphaFrenzy, Is.True);
            Assert.That((saved.alphaFrenzyRemaining, saved.alphaFrenzyCooldown), Is.EqualTo((7d, 57d)));
            frenzy = default;
            Assert.That(frenzy.Restore(100, saved.alphaFrenzyRemaining, saved.alphaFrenzyCooldown), Is.True);
            Assert.That(mana.Restore(saved.monsterManaRecorded, saved.monsterMana), Is.True);
            Assert.That(frenzy.MovementAt(106), Is.EqualTo(.2f));
            Assert.That(frenzy.AttackSpeedAt(106), Is.EqualTo(.30f));
            Assert.That(frenzy.Advance(106), Is.False);
            Assert.That(frenzy.Advance(107), Is.True);
            Assert.That(frenzy.MovementAt(107), Is.Zero);
            Assert.That(frenzy.AttackSpeedAt(107), Is.Zero);
            Assert.That(frenzy.TryActivate(ref mana, 156.9), Is.False);
            Assert.That(frenzy.TryActivate(ref mana, 157), Is.True);
            Assert.That(mana.Current, Is.Zero);
            saved.definition = Map01MonsterDesignCatalog.TitanId;
            Assert.That(saved.ValidAlphaFrenzy, Is.False);
            Assert.That(default(AlphaPredatorFrenzy).Remaining(100), Is.Zero);
        }

        [Test]
        public void MonsterManaUsesApprovedCostsAndPreservesZeroAcrossCheckpoint()
        {
            foreach (var (id, maximum, cost, cooldown) in new[]
            {
                ("hunter", 150, 60, 60), ("reaper", 150, 60, 60), ("titan", 250, 80, 80),
                ("hive-mother", 250, 60, 60), ("colossus", 250, 60, 60),
                ("leviathan", 250, 90, 90), ("mentalis", 250, 90, 90)
            })
            {
                var profile = MonsterManaProfile.For(id);
                Assert.That((profile.Maximum, profile.Cost, profile.Cooldown), Is.EqualTo((maximum, cost, cooldown)), id);
                var mana = new MonsterMana(profile);
                Assert.That(mana.Current, Is.EqualTo(50), id);
                mana.Recover(cost - 51);
                Assert.That(mana.TrySpend(), Is.False, id);
                mana.Recover(0);
                Assert.That(mana.Current, Is.EqualTo(cost - 1), id);
                mana.Recover(1);
                Assert.That(mana.TrySpend(), Is.True, id);
                Assert.That(mana.TrySpend(), Is.False, id);

                var saved = new MonsterCheckpoint
                {
                    usesCatalog = true, definition = id, monsterManaRecorded = true, monsterMana = mana.Current
                };
                var resumed = UnityEngine.JsonUtility.FromJson<MonsterCheckpoint>(UnityEngine.JsonUtility.ToJson(saved));
                Assert.That(resumed.ValidMonsterMana, Is.True, id);
                Assert.That(mana.Restore(resumed.monsterManaRecorded, resumed.monsterMana), Is.True, id);
                Assert.That(mana.Current, Is.Zero, id);
                mana.Recover(maximum + 1);
                Assert.That(mana.Current, Is.EqualTo(maximum), id);
                Assert.That(mana.Restore(true, maximum + 1), Is.False, id);
                Assert.That(mana.Restore(false, 0), Is.True, id);
                Assert.That(mana.Current, Is.EqualTo(50), id);
            }

            var passive = new MonsterMana(MonsterManaProfile.For(Map01MonsterDesignCatalog.StormWyvernId));
            passive.Recover(120);
            Assert.That(passive.Current, Is.Zero);
            Assert.That(passive.TrySpend(), Is.False);
            Assert.That(Map01MonsterDesignCatalog.LeapMovement("reaper")?.Cooldown, Is.EqualTo(60));
            Assert.That(Map01MonsterDesignCatalog.LeapMovement("colossus")?.Cooldown, Is.EqualTo(60));
        }

        [Test]
        public void ConcealmentRevealRadiusIsPublishedOnlyForTheTwoApprovedCreatureIds()
        {
            var expected = new[] { "mutant-hound", "mutant-bat" };
            Assert.That(Map01MonsterDesignCatalog.Definitions.Where(row => row.ConcealmentRevealRadius > 0).Select(row => row.Id),
                Is.EquivalentTo(expected));
            Assert.That(MonsterCatalog.Live.Definitions.Where(row => row.ConcealmentRevealRadius > 0).Select(row => row.Id),
                Is.EquivalentTo(expected));
            foreach (var id in expected)
            {
                Assert.That(Map01MonsterDesignCatalog.Find(id).ConcealmentRevealRadius, Is.EqualTo(50));
                Assert.That(MonsterCatalog.Live.Find(id).ConcealmentRevealRadius, Is.EqualTo(50));
            }
        }

        [Test]
        public void SilenceEntityCheckpointRequiresItsExclusiveDefinitionAndRequest()
        {
            var saved = new SilenceEntityCheckpoint
            {
                id = System.Guid.NewGuid().ToString("N"), definition = Map01MonsterDesignCatalog.SilenceId,
                sequence = 1, floor = 1, position = UnityEngine.Vector3.one
            };
            Assert.That(default(SilenceEntityCheckpoint).Valid, Is.True);
            Assert.That(saved.Valid, Is.True);
            saved.definition = "titan";
            Assert.That(saved.Valid, Is.False);
            saved.definition = Map01MonsterDesignCatalog.SilenceId;
            saved.sequence = 0;
            Assert.That(saved.Valid, Is.False);
            saved.id = null;
            Assert.That(saved.Valid, Is.False);
        }

        [Test]
        public void SilenceMarkerIncludesItsBoundaryAndHasNoEffectWhenInactive()
        {
            var center = new UnityEngine.Vector3(10, 20, 30);
            var marker = new SilenceAuraMarker { active = true, center = center };
            Assert.That(marker.Valid, Is.True);
            Assert.That(marker.Covers(center + 150 * UnityEngine.Vector3.right), Is.True);
            Assert.That(marker.Covers(center + 150.01f * UnityEngine.Vector3.right), Is.False);
            Assert.That(marker.Covers(center + 150.01f * UnityEngine.Vector3.up), Is.False);
            Assert.That(default(SilenceAuraMarker).Covers(center), Is.False);
            marker.center.x = float.NaN;
            Assert.That(marker.Valid, Is.False);
        }

        [Test]
        public void SilenceDesignIsSeparateFromBothRegularCatalogs()
        {
            var design = Map01MonsterDesignCatalog.Silence;
            Assert.That(design.Id, Is.EqualTo("silence"));
            Assert.That(design.DisplayName, Is.EqualTo("Silence"));
            Assert.That(design.Grade, Is.EqualTo(4));
            Assert.That(design.Habitat, Is.EqualTo(MonsterHabitat.Ground));
            Assert.That(design.SizeTypeId, Is.EqualTo(CombatTypeId.Colossal));
            Assert.That(design.Health, Is.EqualTo(20000));
            Assert.That(design.MovementStat, Is.EqualTo(3.1f));
            Assert.That(design.Defense, Is.EqualTo(50));
            Assert.That(design.CriticalDefensePercent, Is.Zero);
            Assert.That(design.Experience, Is.Null);
            Assert.That(MonsterDefinition.SilenceEventCreature.Experience, Is.EqualTo(50m));
            Assert.That(MonsterDefinition.SilenceEventCreature.Experience, Is.EqualTo(MatchCoreRules.Reward(4)));
            Assert.That(MonsterDefinition.FixedTreeCreature.Experience, Is.Zero);
            Assert.That(design.AttackMin, Is.EqualTo(200));
            Assert.That(design.AttackMax, Is.EqualTo(250));
            Assert.That(design.AttackInterval, Is.EqualTo(1.5f));
            Assert.That(Map01MonsterDesignCatalog.Find(design.Id), Is.Null);
            Assert.That(Map01MonsterDesignCatalog.Definitions.Count(), Is.EqualTo(32));
            Assert.That(MonsterCatalog.Live.Find(design.Id), Is.Null);
        }

        [Test]
        public void SilenceRequestsOnlyOnUpwardCrossingsAndCanRearmAtTheThreshold()
        {
            var state = SilenceEventState.Start(399);
            Assert.That(state.Observe(400, finalWave: false, hasActiveSilence: false), Is.False);
            Assert.That(state.LastRequest, Is.Null);
            Assert.That(state.Observe(401, finalWave: false, hasActiveSilence: false), Is.True);
            Assert.That(state.LastRequest, Is.EqualTo(("silence", 1L)));
            Assert.That(state.Observe(600, finalWave: false, hasActiveSilence: false), Is.False);
            Assert.That(state.Observe(400, finalWave: false, hasActiveSilence: false), Is.False);
            Assert.That(state.Observe(401, finalWave: false, hasActiveSilence: false), Is.True);
            Assert.That(state.LastRequest, Is.EqualTo(("silence", 2L)));
        }

        [TestCase(true, false)]
        [TestCase(false, true)]
        public void SilenceDoesNotQueueABlockedCrossing(bool finalWave, bool hasActiveSilence)
        {
            var state = SilenceEventState.Start(400);
            Assert.That(state.Observe(401, finalWave, hasActiveSilence), Is.False);
            Assert.That(state.Observe(450, finalWave: false, hasActiveSilence: false), Is.False);
            Assert.That(state.LastRequest, Is.Null);
            Assert.That(state.Observe(399, finalWave: false, hasActiveSilence: false), Is.False);
            Assert.That(state.Observe(402, finalWave: false, hasActiveSilence: false), Is.True);
            Assert.That(state.LastRequest, Is.EqualTo(("silence", 1L)));
        }

        [Test]
        public void SilenceBaselineForAnOldSaveDoesNotGenerateARetroactiveCrossing()
        {
            var state = SilenceEventState.Start(450);
            Assert.That(state.Observe(451, finalWave: false, hasActiveSilence: false), Is.False);
            Assert.That(state.LastRequest, Is.Null);
            Assert.That(state.Observe(400, finalWave: false, hasActiveSilence: false), Is.False);
            Assert.That(state.Observe(401, finalWave: false, hasActiveSilence: false), Is.True);
        }

        [TestCase("infected-sprinter", 1, 300, 30, 40, 3.1f, 5, 0, 1f)]
        [TestCase("infected-standard", 1, 400, 50, 60, 2.8f, 5, 0, 1f)]
        [TestCase("infected-hulking", 1, 550, 70, 80, 2.8f, 10, 0, 1.3f)]
        [TestCase("infected-dog", 1, 250, 40, 50, 3.2f, 0, 0, 0.8f)]
        [TestCase("infected-boar", 1, 350, 60, 70, 3f, 10, 0, 0.8f)]
        [TestCase("infected-crow", 1, 200, 30, 40, 4f, 0, null, 0.6f)]
        [TestCase("infected-water-deer", 1, 280, 40, 50, 3.2f, 0, 0, 0.9f)]
        [TestCase("infected-rat-cluster", 1, 150, 20, 30, 3.2f, 0, 0, 0.7f)]
        [TestCase("infected-tree", 1, 600, 100, 120, 0f, 10, 0, 2f)]
        [TestCase("infected-enhanced", 2, 500, 70, 90, 2.9f, 15, 10, 1.3f)]
        [TestCase("mutant-hound", 2, 350, 45, 65, 3.3f, 5, 5, 1.3f)]
        [TestCase("infected-armored", 2, 1200, 60, 80, 2.9f, 30, 15, 1.3f)]
        [TestCase("infected-toxic", 2, 400, 55, 75, 2.9f, 10, 10, 1.3f)]
        [TestCase("mutant-bat", 2, 400, 50, 60, 3f, 5, 0, 1.3f)]
        [TestCase("infected-soldier-burst", 2, 500, 55, 70, 2.9f, 10, 10, 1.3f)]
        [TestCase("contaminated-mutant", 2, 550, 45, 60, 2.9f, 10, 10, 1.3f)]
        [TestCase("infected-soldier-ranged", 2, 500, 20, 30, 2.9f, 10, 10, 0.8f)]
        [TestCase("experiment-giant", 3, 5500, 110, 140, 2.8f, 35, 20, 1.5f)]
        [TestCase("hunter", 3, 3500, 80, 110, 3f, 20, 15, 1f)]
        [TestCase("carrier", 3, 4500, 90, 120, 2.5f, 25, 20, 1.5f)]
        [TestCase("flying-experiment", 3, 3500, 90, 120, 3.2f, 15, 15, 1.2f)]
        [TestCase("brute", 3, 6000, 120, 150, 2f, 45, 20, 1.8f)]
        [TestCase("reaper", 3, 3500, 100, 130, 3.8f, 20, 15, 1.2f)]
        [TestCase("creeper", 3, 3000, 90, 120, 2.7f, 20, 15, 1.3f)]
        [TestCase("titan", 4, 30000, 200, 250, 3f, 70, 35, 2f)]
        [TestCase("alpha-predator", 4, 18000, 220, 260, 3f, 40, 25, 2f)]
        [TestCase("hive-mother", 4, 35000, 200, 230, 3.1f, 50, 30, 2f)]
        [TestCase("storm-wyvern", 4, 20000, 220, 260, 3.1f, 35, 25, 2f)]
        [TestCase("colossus", 4, 60000, 250, 300, 3f, 80, 30, 2f)]
        [TestCase("leviathan", 4, 45000, 230, 280, 3f, 45, 25, 2f)]
        [TestCase("mentalis", 4, 15000, 200, 240, 3f, 35, 20, 2f)]
        [TestCase("abyss-worm", 4, 30000, 200, 250, 3.2f, 50, 30, 3f)]
        public void DefinitionMatchesGdd96(string id, int grade, int health, int? attackMin, int? attackMax,
            float? movement, int? defense, int? criticalDefense, float? interval)
        {
            var definition = Map01MonsterDesignCatalog.Find(id);
            Assert.That(definition, Is.Not.Null);
            Assert.That((definition.Grade, definition.Health), Is.EqualTo((grade, health)));
            Assert.That((definition.AttackMin, definition.AttackMax), Is.EqualTo((attackMin, attackMax)));
            Assert.That((definition.MovementStat, definition.Defense, definition.CriticalDefensePercent),
                Is.EqualTo((movement, defense, criticalDefense)));
            Assert.That(definition.AttackInterval, Is.EqualTo(interval));
        }

        [Test]
        public void SandboxCatalogNamesCoverAllDesignsInBothLanguages()
        {
            foreach (var entry in Map01MonsterDesignCatalog.Definitions)
            {
                string key = "Monster." + entry.Id;
                Assert.That(UiText.Format(key, false), Is.Not.EqualTo(key));
                Assert.That(UiText.Format(key, true), Is.Not.EqualTo(key));
            }
        }

        [Test]
        public void PlanningMetadataDistinguishesUnknownFromZeroAndKeepsVisualKeysUnique()
        {
            var entries = Map01MonsterDesignCatalog.Definitions;
            Assert.That(entries.GroupBy(entry => entry.Grade).OrderBy(group => group.Key).Select(group => group.Count()),
                Is.EqualTo(new[] { 9, 8, 7, 8 }));
            Assert.That(entries.Select(entry => entry.VisualConceptId).Distinct().Count(), Is.EqualTo(32));

            var tree = Map01MonsterDesignCatalog.Find("infected-tree");
            Assert.That(tree.Stationary, Is.True);
            Assert.That(tree.Habitat, Is.EqualTo(MonsterHabitat.Ground));
            var bat = Map01MonsterDesignCatalog.Find("mutant-bat");
            Assert.That(bat.Habitat, Is.EqualTo(MonsterHabitat.Air));
            Assert.That(bat.Defense, Is.EqualTo(5));
            Assert.That(bat.SizeTypeId, Is.EqualTo(CombatTypeId.Medium));
            Assert.That(bat.AttackIntervalOverride, Is.Null);
            var worm = Map01MonsterDesignCatalog.Find("abyss-worm");
            Assert.That(worm.Habitat, Is.EqualTo(MonsterHabitat.Underground));
            Assert.That(worm.ProvisionalHealth, Is.False);
            Assert.That(worm.Stationary, Is.False);
            Assert.That(worm.BodyLengthMeters, Is.EqualTo(25f));
            Assert.That(worm.SizeTypeId, Is.EqualTo(CombatTypeId.Colossal));
            Assert.That(worm.AttackInterval, Is.EqualTo(3f));
            Assert.That(Map01MonsterDesignCatalog.Find("infected-standard").SizeTypeId, Is.EqualTo(CombatTypeId.Small));
            Assert.That(Map01MonsterDesignCatalog.Find("brute").DefenseTypeId, Is.EqualTo(CombatTypeId.HardenedHide));
        }

        [Test]
        public void ExistingResourceLookupRetainsLegacySavedIdsAndSpawnGate()
        {
            var live = MonsterCatalog.Live;
            Assert.That(live.Definitions.Count(), Is.EqualTo(31));
            Assert.That(live.Definitions.Count(entry => entry.CanSpawn), Is.EqualTo(26));
            foreach (var entry in live.Definitions)
            {
                var definition = Map01MonsterDesignCatalog.Find(entry.Id);
                Assert.That(definition, Is.Not.Null, entry.Id);
                Assert.That(definition.Grade, Is.EqualTo(entry.Grade), entry.Id);
            }

            Assert.That(live.Find("infected-standard").AcceptsCheckpointMaximum(200), Is.True);
            Assert.That(live.Find("titan").AcceptsCheckpointMaximum(7000), Is.True);
            Assert.That(live.Find("titan").AcceptsCheckpointMaximum(7001), Is.False);
            Assert.That(Map01MonsterDesignCatalog.Definitions.Count(entry => live.Find(entry.Id) == null), Is.EqualTo(1));
            Assert.That(live.Find("mutant-bat").CanSpawn, Is.False);
        }

        [Test]
        public void InvalidIdAndDuplicateDefinitionsAreRejected()
        {
            var valid = Map01MonsterDesignCatalog.Find("infected-tree");
            var invalid = new Map01MonsterDesign("invalid/key", 1, 1, 1, 1, 1, 0, 0);
            Assert.Throws<InvalidOperationException>(() => Map01MonsterDesignCatalog.Index(new[] { valid, valid }));
            Assert.Throws<InvalidOperationException>(() => Map01MonsterDesignCatalog.Index(new[] { invalid }));
        }
    }
}
