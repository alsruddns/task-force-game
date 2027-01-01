using System;
using System.Linq;
using NUnit.Framework;

namespace TaskForce.Rts.Tests
{
    public sealed class MonsterCatalogTests
    {
        [TestCase("infected-sprinter", 1, 300, 30, 40, 3.1f, 5, 0)]
        [TestCase("infected-standard", 1, 400, 50, 60, 2.8f, 5, 0)]
        [TestCase("infected-hulking", 1, 550, 70, 80, 2.8f, 10, 0)]
        [TestCase("infected-dog", 1, 250, 40, 50, 3.2f, 0, 0)]
        [TestCase("infected-boar", 1, 350, 60, 70, 3f, 10, 0)]
        [TestCase("infected-enhanced", 2, 500, 70, 90, 2.9f, 15, 10)]
        [TestCase("mutant-hound", 2, 350, 45, 65, 3.3f, 5, 5)]
        [TestCase("infected-armored", 2, 1200, 60, 80, 2.9f, 30, 15)]
        [TestCase("infected-toxic", 2, 400, 55, 75, 2.9f, 10, 10)]
        [TestCase("experiment-giant", 3, 5500, 110, 140, 2.8f, 35, 20)]
        [TestCase("hunter", 3, 3500, 80, 110, 3f, 20, 15)]
        [TestCase("carrier", 3, 4500, 90, 120, 2.5f, 25, 20)]
        [TestCase("titan", 4, 30000, 200, 250, 3f, 70, 35)]
        [TestCase("alpha-predator", 4, 18000, 220, 260, 3f, 40, 25)]
        [TestCase("hive-mother", 4, 35000, 200, 230, 3.1f, 50, 30)]
        public void GroundDefinitionMatchesApprovedTable(string id, int grade, int health, int minimum, int maximum,
            float movement, int defense, int criticalDefense)
        {
            var definition = MonsterCatalog.Live.Find(id);
            var attack = definition.Attack.Value;
            Assert.That(definition.CanSpawn, Is.True);
            Assert.That((definition.Grade, definition.Health, definition.MovementStat, definition.Defense.Value),
                Is.EqualTo((grade, health, movement, defense)));
            Assert.That((attack.Minimum, attack.Maximum), Is.EqualTo(((double)minimum, (double)maximum)));
            Assert.That(definition.CriticalDefense.Value, Is.EqualTo(criticalDefense / 100f));
            Assert.That(definition.AttackInterval, Is.EqualTo(Map01MonsterDesignCatalog.Find(id).AttackInterval));
            Assert.That(attack.Accuracy, Is.EqualTo(new[] { .80, .85, .90, .95 }[grade - 1]));
            Assert.That(attack.CriticalChance, Is.EqualTo(new[] { .05, .10, .15, .20 }[grade - 1]));
            Assert.That(attack.CriticalMultiplier, Is.EqualTo(2));
            Assert.That(definition.Experience, Is.EqualTo(new[] { 1.5m, 5m, 20m, 50m }[grade - 1]));
            Assert.That(definition.InjuryChance, Is.EqualTo(new[] { .10, .15, .20, .30 }[grade - 1]));
        }

        [TestCase("infected-water-deer", 1, 280, 3.2f, 0, 0f, CombatTypeId.Small)]
        [TestCase("infected-rat-cluster", 1, 150, 3.2f, 0, 0f, CombatTypeId.Small)]
        [TestCase("infected-soldier-burst", 2, 500, 2.9f, 10, .1f, CombatTypeId.Small)]
        [TestCase("infected-soldier-ranged", 2, 500, 2.9f, 10, .1f, CombatTypeId.Small)]
        [TestCase("contaminated-mutant", 2, 550, 2.9f, 10, .1f, CombatTypeId.Medium)]
        [TestCase("brute", 3, 6000, 2f, 45, .2f, CombatTypeId.Large)]
        [TestCase("reaper", 3, 3500, 3.8f, 20, .15f, null)]
        [TestCase("creeper", 3, 3000, 2.7f, 20, .15f, null)]
        [TestCase("colossus", 4, 60000, 3f, 80, .30f, null)]
        [TestCase("leviathan", 4, 45000, 3f, 45, .25f, null)]
        [TestCase("mentalis", 4, 15000, 3f, 35, .20f, null)]
        public void ExcludedFromLegacyPoolsEntriesResolveFromStableCheckpointIds(string id, int grade, int maximum,
            float movement, int defense, float criticalDefense, string size)
        {
            var catalog = MonsterCatalog.Live;
            var row = new MonsterCheckpoint
            {
                id = Guid.NewGuid().ToString("N"), definition = id, usesCatalog = true,
                floor = 1, grade = grade, generation = 1, source = MonsterSpawnSource.Wave, wave = grade,
                spawnPoint = Map01Layout.WaveId(0), maximum = maximum, health = maximum
            };
            var saved = UnityEngine.JsonUtility.FromJson<MonsterCheckpoint>(UnityEngine.JsonUtility.ToJson(row));
            Assert.That(saved.Valid, Is.True);
            Assert.That(saved.id, Is.EqualTo(row.id));
            var definition = catalog.Find(saved.definition);
            Assert.That(definition.Id, Is.EqualTo(id));
            Assert.That(definition.AcceptsCheckpointMaximum(saved.maximum), Is.True);
            Assert.That(definition.AcceptsCheckpointMaximum(saved.maximum + 1), Is.False);
            Assert.That((definition.CanSpawn, definition.ExcludedFromLegacyPools), Is.EqualTo((true, true)));
            Assert.That((definition.Grade, definition.Health, definition.MovementStat, definition.Defense.Value),
                Is.EqualTo((grade, maximum, movement, defense)));
            Assert.That(definition.CriticalDefense, Is.EqualTo(criticalDefense));
            Assert.That(definition.SizeTypeId, Is.EqualTo(size));
            Assert.That(catalog.Find("infected-tree"), Is.Null);
        }

        [Test]
        public void StationaryTreeRetainsItsIdAndVariantAndExposesTheThreeMeterBoundary()
        {
            var tree = new TreeVariantCheckpoint
            {
                id = Guid.NewGuid().ToString("N"), position = new UnityEngine.Vector3(5, 0, 5),
                variant = TreeVariant.Infected
            };
            var saved = UnityEngine.JsonUtility.FromJson<TreeVariantCheckpoint>(UnityEngine.JsonUtility.ToJson(tree));
            Assert.That(saved.Valid, Is.True);
            Assert.That(saved.id, Is.EqualTo(tree.id));
            Assert.That(saved.position, Is.EqualTo(tree.position));
            Assert.That(saved.IsInReactionRange(tree.position + UnityEngine.Vector3.right * 3), Is.True);
            Assert.That(saved.IsInReactionRange(tree.position + UnityEngine.Vector3.right * 3.01f), Is.False);
            saved.variant = TreeVariant.Normal;
            Assert.That(saved.IsInReactionRange(tree.position), Is.False);
        }

        [Test]
        public void AirDefinitionsKeepOnlyApprovedCombatIndependentValues()
        {
            var catalog = MonsterCatalog.Live;
            Assert.That(catalog.Definitions.Count(), Is.EqualTo(31));
            var air = catalog.Definitions.Where(v => v.Habitat == MonsterHabitat.Air).OrderBy(v => v.Grade).ToArray();
            Assert.That(air.Select(v => v.Health), Is.EqualTo(new[] { 200, 400, 3500, 20000 }));
            Assert.That(air.Select(v => v.MovementStat), Is.EqualTo(new[] { 4f, 3f, 3.2f, 3.1f }));
            Assert.That(air.All(v => !v.CanSpawn && !v.Attack.HasValue), Is.True);
            Assert.That(air.Select(v => v.Defense), Is.EqualTo(new int?[] { 0, 5, 15, 35 }));
            Assert.That(air[1].SizeTypeId, Is.EqualTo(CombatTypeId.Medium));
            Assert.That(air[1].CriticalDefense, Is.Zero);
            Assert.That(catalog.Find("infected-dog").SizeTypeId, Is.EqualTo(CombatTypeId.Small));
            Assert.That(catalog.Find("infected-armored").DefenseTypeId, Is.EqualTo(CombatTypeId.HeavyArmor));
            Assert.That(catalog.Find("infected-toxic").SizeTypeId, Is.Null);
            Assert.That(catalog.Find("missing"), Is.Null);
        }

        [TestCase("storm-wyvern", 1, 20000, 3.1f, 35, .25f)]
        [TestCase("abyss-worm", 2, 30000, 3.2f, 50, .30f)]
        public void LevelFourNonGroundMetadataIsRegisteredWithoutGroundEligibility(string id,
            int habitat, int health, float movement, int defense, float? criticalDefense)
        {
            var definition = MonsterCatalog.Live.Find(id);
            Assert.That(definition.CanSpawn, Is.False);
            Assert.That((definition.Id, definition.Grade, definition.Habitat), Is.EqualTo((id, 4, (MonsterHabitat)habitat)));
            Assert.That((definition.Health, definition.MovementStat, definition.Defense.Value),
                Is.EqualTo((health, movement, defense)));
            Assert.That(definition.CriticalDefense, Is.EqualTo(criticalDefense));
            Assert.That(definition.BodyLengthMeters, Is.EqualTo(id == "abyss-worm" ? (float?)25f : null));
            Assert.That(definition.SizeTypeId, Is.EqualTo(id == "abyss-worm" ? CombatTypeId.Colossal : null));
        }

        [Test]
        public void AdditionalGradesDoNotDependOnLegacyArraysAndInvalidDefinitionsFail()
        {
            var grade = new MonsterCatalogAsset.Grade { level = 5, attackInterval = 2,
                accuracyPercent = 90, criticalDamagePercent = 200, injuryPercent = 35, xpHundredths = 3100 };
            var entry = new MonsterCatalogAsset.Entry { id = "future-fixture", grade = 5,
                health = 100, movementStat = 3, attackMin = 20, attackMax = 30 };
            var catalog = new MonsterCatalog(new[] { grade }, new[] { entry });
            var monster = catalog.Find("future-fixture");
            Assert.That(monster.Experience, Is.EqualTo(31m));
            Assert.That(InjuryRules.Roll(5, null, .34, 0, 0, monster.InjuryChance), Is.EqualTo(Injury.Infection));
            Assert.That(InjuryRules.Roll(5, null, .35, 0, 0, monster.InjuryChance), Is.Null);
            Assert.Throws<InvalidOperationException>(() => new MonsterCatalog(new[] { grade, grade }, new[] { entry }));
            Assert.Throws<InvalidOperationException>(() => new MonsterCatalog(new[] { grade }, new[] { entry, entry }));
            entry.grade = 6;
            Assert.Throws<InvalidOperationException>(() => new MonsterCatalog(new[] { grade }, new[] { entry }));
        }
    }
}
