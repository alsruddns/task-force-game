using System.Linq;
using NUnit.Framework;
using UnityEngine;

namespace TaskForce.Rts.Tests
{
    public sealed class Map01MonsterEncyclopediaRegistrationTests
    {
        [Test]
        public void PublishedDiscoveryMatchesRegisteredCatalogIncludingDirectMovement()
        {
            var catalog = MonsterCatalog.Live;
            var entries = catalog.Definitions.ToArray();
            Assert.That(entries.GroupBy(row => row.Grade).OrderBy(group => group.Key).Select(group => group.Count()),
                Is.EqualTo(new[] { 8, 8, 7, 8 }));
            Assert.That(entries.GroupBy(row => row.Habitat).OrderBy(group => group.Key).Select(group => group.Count()),
                Is.EqualTo(new[] { 26, 4, 1 }));

            var knowledge = EncyclopediaKnowledge.Open(null);
            var point = new SurvivalWaveRun.SpawnPoint("catalog-fixture", Vector3.zero);
            var bounds = new Rect(-4, -4, 8, 8);
            foreach (var monster in entries)
            {
                var request = new SurvivalWaveRun.SpawnRequest(1, monster.Grade, point, monster);
                Assert.That(request.CanDispatchToFactory, Is.True, monster.Id);
                Assert.That(knowledge.KnowsMonster(monster.Id), Is.False);
                knowledge.DiscoverMonster(monster.Id);
                Assert.That(knowledge.KnowsMonster(monster.Id), Is.True, monster.Id);
                Assert.That(UiText.Format(monster.LabelKey, false), Is.Not.EqualTo(monster.LabelKey));
                if (!monster.CanSpawnDirectWave) continue;
                Assert.That(request.TryGetNeutralPlacement(bounds, out var placement), Is.True, monster.Id);
                var restored = JsonUtility.FromJson<NeutralCreaturePlacement>(JsonUtility.ToJson(placement));
                Assert.That(restored.TryResolve(bounds, out var design), Is.True);
                Assert.That((design.Id, design.Grade, design.Habitat, design.Health, design.MovementStat, design.Defense),
                    Is.EqualTo((monster.Id, monster.Grade, monster.Habitat, monster.Health, (float?)monster.MovementStat, monster.Defense)));
            }
            knowledge.DiscoverMonster("unknown-fixture");
            Assert.That(knowledge.KnowsMonster("unknown-fixture"), Is.False);
            Assert.That(catalog.Find("infected-tree"), Is.Null);
            Assert.That(catalog.Find("silence"), Is.Null);
            Assert.That(MonsterDefinition.FixedTreeCreature.CanSpawnFixedTree, Is.True);
            Assert.That(MonsterDefinition.SilenceEventCreature.CanSpawnSpecialEvent, Is.True);

            var previousLanguage = UiText.PreferredLanguage;
            try
            {
                UiText.SetLanguage(UiText.EnglishCode, persist: false);
                Assert.That(Detail("infected-crow"), Does.Contain("Air").And.Contain("Critical defense Pending"));
                Assert.That(Detail("mutant-bat"), Does.Contain("Medium").And.Contain("Critical defense 0%"));
                Assert.That(Detail("flying-experiment"), Does.Contain("illumination").And.Contain("100 m"));
                Assert.That(Detail("storm-wyvern"), Does.Contain("30 HP/s").And.Contain("Overlap pending"));
                Assert.That(Detail("abyss-worm"), Does.Contain("Underground").And.Contain("25m"));
                Assert.That(Detail("hive-mother"), Does.Contain("100 LV2").And.Contain("Composition pending"));
                Assert.That(catalog.Find("colossus").SizeTypeId, Is.EqualTo(CombatTypeId.Colossal));
                Assert.That(Detail("colossus"), Does.Contain("Colossal"));
            }
            finally { UiText.SetLanguage(previousLanguage, persist: false); }

            string Detail(string id) => FormationPanel.MonsterEncyclopediaDetail(catalog.Find(id));
        }
    }
}
