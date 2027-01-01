using System.Collections;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UI;

namespace TaskForce.Rts.Tests
{
    public sealed class Map01MonsterCatalogTests
    {
        private static readonly Vector3 Origin = new(-1050, 0, -1200);
        private Encounter encounter;
        private SquadUnit soldier;

        [UnitySetUp]
        public IEnumerator Deploy()
        {
            yield return SceneManager.LoadSceneAsync("Map01Floors");
            yield return null;
            GameObject.Find("Use default squad").GetComponent<Button>().onClick.Invoke();
            yield return null;
            encounter = Object.FindFirstObjectByType<UnitCommand>().ActiveEncounter;
            Map01WeatherTests.SetWeather(encounter);
            var selection = Object.FindFirstObjectByType<UnitSelection>();
            soldier = selection.Units[0];
            for (int i = 1; i < selection.Units.Count; i++) selection.Units[i].gameObject.SetActive(false);
            Assert.That(soldier.Navigation.Agent.Warp(Origin), Is.True);
        }

        [Test]
        public void BaseGroundDefinitionsCreateLiveInstancesAndResetTheSamePooledActor()
        {
            int count = 0;
            Combatant previous = null;
            foreach (var definition in MonsterCatalog.Live.Definitions)
            {
                if (definition.ExcludedFromLegacyPools) continue;
                if (!definition.CanSpawn)
                {
                    Assert.That(encounter.SpawnMonster(Origin, definition.Id), Is.Null);
                    continue;
                }

                var enemy = encounter.SpawnMonster(Origin + Vector3.right * 8, definition.Id);
                Assert.That(enemy, Is.Not.Null);
                if (previous != null) Assert.That(enemy, Is.SameAs(previous));
                Assert.That(enemy.Monster, Is.SameAs(definition));
                Assert.That(enemy.gameObject.name, Is.EqualTo(definition.Id));
                Assert.That(enemy.CurrentHealth, Is.EqualTo(definition.Health));
                Assert.That(enemy.MonsterGrade, Is.EqualTo(definition.Grade));
                Assert.That(enemy.GetComponent<NavMeshAgent>().speed, Is.EqualTo(definition.Speed));
                Assert.That(enemy.AttackInterval, Is.EqualTo(definition.AttackInterval));
                Assert.That(enemy.AttackProfile, Is.EqualTo(definition.Attack.Value));
                Assert.That(enemy.Defense, Is.EqualTo(definition.Defense.Value));
                Assert.That(enemy.CriticalDefense, Is.EqualTo(definition.CriticalDefense.Value));
                Assert.That(enemy.SizeTypeId, Is.EqualTo(definition.SizeTypeId));
                Assert.That(enemy.DefenseTypeId, Is.EqualTo(definition.DefenseTypeId));
                Assert.That(enemy.Shield, Is.Zero);
                Assert.That(enemy.Target, Is.Null);
                Assert.That(enemy.Current, Is.EqualTo(Order.Hunt));
                enemy.Damage(int.MaxValue);
                Assert.That(enemy.Alive, Is.False);
                previous = enemy;
                count++;
            }

            Assert.That(count, Is.EqualTo(15));
            Assert.That(soldier.Progression.Level, Is.EqualTo(2));
            Assert.That(soldier.Progression.TotalEarnedExperience, Is.EqualTo(237.5m));
            previous.Damage(int.MaxValue);
            Assert.That(soldier.Progression.TotalEarnedExperience, Is.EqualTo(237.5m));

            var legacy = encounter.Spawn(Origin + Vector3.right * 8);
            Assert.That(legacy, Is.SameAs(previous));
            Assert.That(legacy.Monster, Is.Null);
            Assert.That(legacy.Maximum, Is.EqualTo(encounter.Config.infected.health));
            Assert.That(legacy.GetComponent<NavMeshAgent>().speed, Is.EqualTo(encounter.Config.speed));
            Assert.That(legacy.SizeTypeId, Is.EqualTo(CombatTypeId.Medium));
            Assert.That(encounter.SpawnMonster(Origin, "missing"), Is.Null);
        }

        [Test]
        public void LiveGradeFourHitUsesCatalogChanceAndEnvironmentDeathRetainsExistingXpPolicy()
        {
            var titan = encounter.SpawnMonster(Origin + Vector3.right * 8, "titan");
            var member = soldier.GetComponent<Combatant>();
            member.ReceiveFixedAreaDamage(member.Shield);
            var hit = titan.Strike(member, 0, 0, 1, .225, 0);
            Assert.That(hit.Hit, Is.True);
            Assert.That(hit.HealthLoss, Is.GreaterThan(0));
            Assert.That(member.IsInfected, Is.True);
            titan.Damage(6998);
            titan.ReceiveTornadoDamage(2);
            Assert.That(titan.Alive, Is.False);
            Assert.That(soldier.Progression.Experience, Is.EqualTo(50m));
            titan.ReceiveTornadoDamage(2);
            Assert.That(soldier.Progression.Experience, Is.EqualTo(50m));
        }
    }
}
