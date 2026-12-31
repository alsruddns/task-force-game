using System.Collections;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UI;

namespace TaskForce.Rts.Tests
{
    public sealed class Map01SurvivalWaveTests
    {
        [UnityTest]
        public IEnumerator Map01DeploysSchedulesAndReusesARealWaveMonster()
        {
            yield return SceneManager.LoadSceneAsync("Map01");
            yield return null;
            GameObject.Find("Use default squad").GetComponent<Button>().onClick.Invoke();
            yield return null;
            var command = Object.FindFirstObjectByType<UnitCommand>();
            var encounter = command.ActiveEncounter;
            var selection = Object.FindFirstObjectByType<UnitSelection>();
            Assert.That(encounter.ValidSurvivalPoints, Is.EqualTo(20));
            var run = encounter.SurvivalWaves;
            Assert.That(run, Is.Not.Null);
            Assert.That(run.Generated.Total, Is.Zero);
            Assert.That(GameObject.Find("Survival Wave Timer"), Is.Null);

            float previousScale = Time.timeScale;
            Time.timeScale = 0;
            try
            {
                double pausedAt = run.Snapshot.elapsed;
                yield return new WaitForSecondsRealtime(.12f);
                Assert.That(run.Snapshot.elapsed, Is.EqualTo(pausedAt));
            }
            finally { Time.timeScale = previousScale; }

            encounter.AdvanceSurvivalWaves(300.05 - run.Snapshot.elapsed);
            Assert.That(run.Planned, Is.EqualTo(new WaveGradeCounts(300, 0, 3, 1)));
            Assert.That(run.Generated.level1, Is.EqualTo(1));
            var first = encounter.Actors.Single(actor => actor.Enemy && actor.Alive && !actor.IsRoaming);
            Assert.That(first.Monster.CanSpawn, Is.True);
            first.Damage(int.MaxValue);
            Assert.That(run.Active.Total, Is.Zero);
            Assert.That(run.Defeated.level1, Is.EqualTo(1));

            encounter.AdvanceSurvivalWaves(.3);
            Assert.That(run.Active.level1, Is.EqualTo(1));
            Assert.That(encounter.Actors.Single(actor => actor.Enemy && actor.Alive && !actor.IsRoaming), Is.SameAs(first));
            Assert.That(run.Defeated.level1, Is.EqualTo(1));
            Assert.That(run.Generated.level1, Is.EqualTo(2));
            Time.timeScale = 0;
            try
            {
                yield return new WaitForSecondsRealtime(.3f);
                var counts = Enumerable.Range(1, 4).Select(grade => encounter.Actors.Count(actor =>
                    actor != null && actor.Alive && actor.Monster?.Grade == grade));
                Assert.That(GameObject.Find("Current monster counts").GetComponent<Text>().text,
                    Is.EqualTo(string.Join(" / ", counts)));
            }
            finally { Time.timeScale = previousScale; }

            foreach (var unit in selection.Units) unit.HasExtracted = true;
            yield return null;
            Assert.That(run.Stopped, Is.True);
        }
    }
}
