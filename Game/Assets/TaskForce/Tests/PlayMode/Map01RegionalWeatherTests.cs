using System.Collections;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UI;

namespace TaskForce.Rts.Tests
{
    public sealed class Map01RegionalWeatherTests
    {
        private Encounter encounter;
        private SquadUnit unit;
        private Combatant actor;

        [UnitySetUp]
        public IEnumerator Deploy()
        {
            yield return SceneManager.LoadSceneAsync("Map01Floors");
            yield return null;
            GameObject.Find("Use default squad").GetComponent<Button>().onClick.Invoke();
            yield return null;
            encounter = Object.FindFirstObjectByType<UnitCommand>().ActiveEncounter;
            var selection = Object.FindFirstObjectByType<UnitSelection>();
            unit = selection.Units[0];
            actor = unit.GetComponent<Combatant>();
            actor.SetOrder(Order.Stop);
            selection.SelectSingle(unit, false);
        }

        private void SetForwardBaseWeather(WeatherKind kind, double time, int level)
        {
            var snapshot = encounter.Weather.Snapshot;
            snapshot.options.fixedKind = kind;
            snapshot.options.fixedLevel = level;
            snapshot.elapsed = time;
            for (int seed = 0; seed < 100; seed++)
            {
                snapshot.seed = seed;
                Assert.That(encounter.RestoreWeather(snapshot), Is.True);
                if ((encounter.Weather.Active.RegionId ?? encounter.Weather.Warning.RegionId) == "forward-base")
                    return;
            }
            Assert.Fail("Unable to select forward-base with a test seed.");
        }

        [UnityTest]
        public IEnumerator EarthquakeWarnsDamagesOnlyInsideAndReleasesDestroyedPlacement()
        {
            var pad = new Vector3(-1096, 0, -1165);
            Assert.That(unit.Navigation.Agent.Warp(pad + Vector3.back * .8f), Is.True);
            Map01WeatherTests.SetWeather(encounter);
            Assert.That(encounter.PlaceSkillBarricade(actor, pad, 0, 50), Is.True);
            var built = encounter.Installations[0];
            SetForwardBaseWeather(WeatherKind.Earthquake, 599.8, 4);
            yield return null;
            Assert.That(GameObject.Find("Regional Weather Alert"), Is.Not.Null);
            Assert.That(built.Health, Is.EqualTo(50));
            float previousScale = Time.timeScale;
            Time.timeScale = 0;
            try
            {
                double paused = encounter.Weather.Snapshot.elapsed;
                yield return new WaitForSecondsRealtime(.23f);
                Assert.That(encounter.Weather.Snapshot.elapsed, Is.EqualTo(paused));
                Assert.That(built.Health, Is.EqualTo(50));
            }
            finally { Time.timeScale = previousScale; }

            built.transform.position = Vector3.zero;
            yield return new WaitForSeconds(.3f);
            Assert.That(encounter.Weather.Active.Kind, Is.EqualTo(WeatherKind.Earthquake));
            Assert.That(built.Health, Is.EqualTo(50));
            Assert.That(GameObject.Find("Regional Weather Alert"), Is.Null);
            Assert.That(GameObject.Find("Regional Weather Extent"), Is.Not.Null);
            built.transform.position = pad;
            yield return new WaitForSeconds(.35f);
            Assert.That(encounter.Installations, Is.Empty);
            Assert.That(encounter.CanPlaceInstallation(actor, pad), Is.True);
            Map01WeatherTests.SetWeather(encounter, WeatherKind.Earthquake, 780, 4);
            yield return null;
            Assert.That(GameObject.Find("Map01 Minimap"), Is.Not.Null);
            Assert.That(GameObject.Find("Regional Weather Extent"), Is.Null);
        }

        [UnityTest]
        public IEnumerator TornadoContactUsesShieldThenHpAndStopsOutside()
        {
            SetForwardBaseWeather(WeatherKind.Tornado, 10, 4);
            var runtime = encounter.RegionalWeather;
            Assert.That(runtime.ActiveCount, Is.EqualTo(4));
            bool found = false;
            for (int i = 0; i < runtime.ActiveCount; i++)
            {
                var point = runtime.Positions[i];
                if (!NavMesh.SamplePosition(new Vector3(point.x, 0, point.y), out var hit, 4, NavMesh.AllAreas)) continue;
                found = unit.Navigation.Agent.Warp(hit.position);
                if (found) break;
            }
            Assert.That(found, Is.True);
            var enemy = encounter.Spawn(unit.transform.position);
            Assert.That(enemy, Is.Not.Null);
            enemy.SetOrder(Order.Stop);
            double enemyHealth = enemy.CurrentHealth;
            double shield = actor.Shield;
            double health = actor.CurrentHealth;
            yield return new WaitForSeconds(.12f);
            Assert.That(enemy.CurrentHealth, Is.LessThan(enemyHealth));
            Assert.That(actor.Shield, Is.LessThan(shield));
            Assert.That(actor.CurrentHealth, Is.EqualTo(health));
            actor.ReceiveTornadoDamage(actor.Shield + 2);
            Assert.That(actor.Shield, Is.Zero);
            Assert.That(actor.CurrentHealth, Is.EqualTo(health - 2).Within(.2));
            Assert.That(actor.IsInfected, Is.False);
            Assert.That(unit.Navigation.Agent.Warp(new Vector3(-1050, 0, -700)), Is.True);
            double outside = actor.CurrentHealth;
            yield return new WaitForSeconds(.12f);
            Assert.That(actor.CurrentHealth, Is.GreaterThanOrEqualTo(outside));
        }
    }
}
