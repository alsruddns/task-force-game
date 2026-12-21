using System.Collections;
using System.Linq;
using NUnit.Framework;
using TaskForce.Rts;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UI;

namespace TaskForce.Tests.PlayMode
{
    public sealed class SurvivalPresetTests
    {
        [UnityTest]
        public IEnumerator PresetRunsNineRegularWavesAndUsesAllPointsWithoutAddingFinalBoss()
        {
            yield return SceneManager.LoadSceneAsync("Phase1Rts");
            yield return null;
            GameObject.Find("Use default squad").GetComponent<Button>().onClick.Invoke();
            yield return null;

            var command = Object.FindFirstObjectByType<UnitCommand>();
            var encounter = command.ActiveEncounter;
            var settings = command.SurvivalDemoSettings;
            var waveConfig = command.WaveDemoSettings;
            var startButton = GameObject.Find("Survival Preset Button").GetComponent<Button>();
            double start = Time.timeAsDouble;
            startButton.onClick.Invoke();
            var session = encounter.WaveDemo;
            Assert.That(session.FullSurvival, Is.True);
            Assert.That(session.Status.SecondsUntilNext, Is.EqualTo(300));
            Assert.That(session.Status.SecondsUntilFinal, Is.EqualTo(3000));
            var objective = GameObject.Find("Extraction Demo Button").GetComponentInChildren<Text>();
            Assert.That(objective.text, Does.Contain("50:00"));

            for (int number = 1; number <= 9; number++)
            {
                session.Update(start + 300 * number - .01);
                Assert.That(session.Status.Number, Is.EqualTo(number - 1));
                int before = encounter.Actors.Count;
                // Repeated double additions can place the deadline slightly above start + interval * number.
                session.Update(start + 300 * number + .001);
                Assert.That(session.Status.Phase, Is.EqualTo(WavePhase.Regular));
                Assert.That(session.Status.Number, Is.EqualTo(number));
                Assert.That(session.Status.LastSpawned, Is.EqualTo(waveConfig.pointsPerWave + 1));
                var spawned = encounter.Actors.Skip(before).ToArray();
                var boss = spawned.Single(actor => actor.IsMiniBoss);
                Assert.That(boss.Health, Is.EqualTo(settings.miniBossHealth));
                Assert.That(spawned.Any(actor => !actor.IsMiniBoss &&
                    Vector3.Distance(actor.transform.position, boss.transform.position) < .05f), Is.True);
            }

            session.Update(start + 2999.99);
            Assert.That(session.Status.Number, Is.EqualTo(9));
            int beforeFinal = encounter.Actors.Count;
            session.Update(start + 3000);
            Assert.That(session.Status.Phase, Is.EqualTo(WavePhase.Extraction));
            Assert.That(session.Status.Number, Is.EqualTo(10));
            Assert.That(session.Status.SpawnedMiniBoss, Is.False);
            var finalEnemies = encounter.Actors.Skip(beforeFinal).ToArray();
            Assert.That(finalEnemies.Length, Is.EqualTo(waveConfig.spawnPoints.Length * settings.finalEnemiesPerPoint));
            foreach (var point in waveConfig.spawnPoints)
            {
                Assert.That(Encounter.TryResolveSpawnPoint(point, out var resolved), Is.True);
                Assert.That(finalEnemies.Count(actor => Vector3.Distance(actor.transform.position, resolved) < .05f),
                    Is.EqualTo(settings.finalEnemiesPerPoint));
            }
            Assert.That(finalEnemies.All(actor => !actor.IsMiniBoss), Is.True);
            Assert.That(encounter.Actors.Count(actor => actor.Alive && actor.IsMiniBoss), Is.EqualTo(9));
            Assert.That(session.RescuePoint, Is.Not.Null);
            Assert.That(objective.text, Does.Contain("Board rescue boat"));

            var recycledBoss = encounter.Actors.First(actor => actor.IsMiniBoss);
            recycledBoss.Damage(int.MaxValue);
            var ordinary = encounter.Spawn(waveConfig.spawnPoints[0]);
            Assert.That(ordinary, Is.SameAs(recycledBoss));
            Assert.That(ordinary.IsMiniBoss, Is.False);
            Assert.That(ordinary.Health, Is.EqualTo(encounter.Config.infected.health));
        }
    }
}
