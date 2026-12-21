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
    public sealed class WaveDemoTests
    {
        [UnityTest]
        public IEnumerator DemoButtonStartsIndependentWavesAndHudTracksPooledEnemies()
        {
            yield return SceneManager.LoadSceneAsync("Phase1Rts");
            yield return null;
            GameObject.Find("Use default squad").GetComponent<Button>().onClick.Invoke();
            yield return null;

            var command = Object.FindFirstObjectByType<UnitCommand>();
            var encounter = command.ActiveEncounter;
            var settings = command.WaveDemoSettings;
            var button = GameObject.Find("Wave Demo Button").GetComponent<Button>();
            var label = button.GetComponentInChildren<Text>();
            Assert.That(encounter.WaveDemo, Is.Null);
            Vector3 firstPoint = new(-21, 0, -9);
            Vector3 secondPoint = new(-18, 0, 5);
            var initialEnemies = encounter.Actors.Where(actor => actor.Enemy).ToArray();
            var manual = encounter.Spawn(new Vector3(-24, 0, 5));
            manual.SetOrder(Order.Stop);
            var recycled = encounter.Spawn(new Vector3(-23, 0, 5));
            recycled.Damage(int.MaxValue);

            float interval = settings.intervalSeconds;
            int count = settings.pointsPerWave;
            var originalPoints = settings.spawnPoints;
            try
            {
                settings.intervalSeconds = .7f;
                settings.pointsPerWave = 3;
                settings.spawnPoints = new[] { firstPoint, firstPoint, new Vector3(1000, 0, 1000), secondPoint };
                button.onClick.Invoke();
                var demo = encounter.WaveDemo;
                Assert.That(demo, Is.Not.Null);
                Assert.That(label.text, Does.Contain("Wave 0").And.Contain("Left 0"));

                yield return WaitForWave(demo, 1);
                Assert.That(demo.Status.Number, Is.EqualTo(1));
                Assert.That(demo.Status.RemainingEnemies, Is.EqualTo(2));
                Assert.That(recycled.Alive, Is.True, "The next wave should use the existing pool.");
                var firstWave = encounter.Actors.Where(actor => actor.Enemy && actor.Alive &&
                    actor != manual && !initialEnemies.Contains(actor)).ToArray();
                Assert.That(firstWave.Length, Is.EqualTo(2));
                Assert.That(firstWave.Count(enemy => Vector3.Distance(enemy.transform.position, firstPoint) < .4f), Is.EqualTo(1));
                Assert.That(firstWave.Count(enemy => Vector3.Distance(enemy.transform.position, secondPoint) < .4f), Is.EqualTo(1));
                foreach (var enemy in firstWave) enemy.SetOrder(Order.Stop);
                Assert.That(label.text, Does.Contain("Wave 1").And.Contain("Left 2").And.Contain("2/3 spawned"));

                button.onClick.Invoke();
                Assert.That(encounter.WaveDemo, Is.SameAs(demo));
                yield return WaitForWave(demo, 2);
                Assert.That(demo.Status.Number, Is.EqualTo(2));
                Assert.That(firstWave.All(enemy => enemy.Alive), Is.True);
                Assert.That(demo.Status.RemainingEnemies, Is.EqualTo(4));

                recycled.Damage(int.MaxValue);
                var reusedManually = encounter.Spawn(new Vector3(-24, 0, 6));
                Assert.That(reusedManually, Is.SameAs(recycled));
                yield return null;
                Assert.That(demo.Status.RemainingEnemies, Is.EqualTo(3));
                Assert.That(label.text, Does.Contain("Wave 2").And.Contain("Left 3"));

                settings.spawnPoints = null;
                yield return WaitForWave(demo, 3);
                Assert.That(demo.Status.Number, Is.EqualTo(3));
                Assert.That(demo.Status.LastSpawned, Is.Zero);
                Assert.That(demo.Status.RemainingEnemies, Is.EqualTo(3));
                Assert.That(label.text, Does.Contain("Wave 3").And.Contain("0/3 spawned"));
            }
            finally
            {
                settings.intervalSeconds = interval;
                settings.pointsPerWave = count;
                settings.spawnPoints = originalPoints;
            }
        }

        private static IEnumerator WaitForWave(WaveSession demo, int wave)
        {
            double deadline = Time.realtimeSinceStartupAsDouble + 3;
            while (demo.Status.Number < wave && Time.realtimeSinceStartupAsDouble < deadline)
                yield return null;
            yield return null;
        }
    }
}
