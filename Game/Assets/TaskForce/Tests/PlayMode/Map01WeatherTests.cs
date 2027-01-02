using System.Collections;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UI;

namespace TaskForce.Rts.Tests
{
    public sealed class Map01WeatherTests
    {
        internal static void SetWeather(Encounter encounter, WeatherKind kind = WeatherKind.Clear,
            double elapsed = 400, int level = 0)
        {
            var snapshot = encounter.Weather.Snapshot;
            snapshot.options.fixedKind = kind;
            snapshot.options.fixedLevel = level;
            snapshot.elapsed = elapsed;
            Assert.That(encounter.RestoreWeather(snapshot), Is.True);
        }

        [UnityTest]
        public IEnumerator AdaptedMap01RunnerKeepsSprintBonusIntoHeadwind()
        {
            float previousScale = Time.timeScale;
            try
            {
                yield return SceneManager.LoadSceneAsync("Map01");
                yield return null;
                var command = Object.FindFirstObjectByType<UnitCommand>();
                Assert.That(command.DeployIsolatedRoleRoster(new[] { ClassSkills.Rifleman }, 0, new TraitProfile(),
                    new[] { (CommonTrait.WeatherAdaptation, CommonTrait.None) }), Is.True);
                yield return null;
                Time.timeScale = 0;

                var encounter = command.ActiveEncounter;
                SetWeather(encounter, WeatherKind.Snow, 0);
                var unit = command.SquadMembers[0];
                var actor = unit.GetComponent<Combatant>();
                var navigation = unit.Navigation;
                var map = command.MinimapLayout;
                Assert.That(Map01Probe.TryCalibrationGround(navigation, map.timingStart, out var origin), Is.True);
                Assert.That(navigation.Agent.Warp(origin), Is.True);
                command.GetComponent<UnitSelection>().SelectSingle(unit, false);

                var cycle = new WindCycle(encounter.DiagnosticSeed);
                Vector3 destination = default;
                bool foundHeadwind = false;
                for (int i = 1; i * WindCycle.IntervalSeconds < encounter.Evacuation.CloseSeconds; i++)
                {
                    double elapsed = i * WindCycle.IntervalSeconds;
                    var wind = cycle.At(elapsed);
                    if (wind.HeadwindWalkPenalty <= 0) continue;
                    destination = origin + wind.IncomingDirection * 12;
                    if (command.MoveSelected(destination).MovedCount != 1) continue;
                    var corners = navigation.OrdinaryMovePath.corners;
                    if (corners.Length < 2 || wind.MovementPenalty(corners[1] - origin) <= 0)
                        continue;
                    encounter.Evacuation.Advance(elapsed - encounter.StatisticsTime);
                    foundHeadwind = true;
                    break;
                }
                Assert.That(foundHeadwind, Is.True);
                Assert.That(command.MoveSelected(destination).MovedCount, Is.EqualTo(1));
                float walking = navigation.Agent.speed;
                Assert.That(walking, Is.EqualTo(actor.WalkSpeed).Within(.001));

                command.ToggleSprintSelected();
                Assert.That(navigation.SprintRequested, Is.True);
                Assert.That(command.MoveSelected(destination).MovedCount, Is.EqualTo(1));
                float sprintBonus = encounter.MatchStamina.running.At(navigation.CheckpointStamina).speedBonus *
                    actor.MovementStatConversion;
                Assert.That(sprintBonus, Is.GreaterThan(0));
                Assert.That(navigation.Agent.speed, Is.EqualTo(walking + sprintBonus).Within(.001));
            }
            finally
            {
                Time.timeScale = previousScale;
            }
        }

        [UnityTest]
        public IEnumerator LiveMapWeatherCombinesNightVisionMovementAndResources()
        {
            yield return SceneManager.LoadSceneAsync("Map01Floors");
            yield return null;
            GameObject.Find("Use default squad").GetComponent<Button>().onClick.Invoke();
            yield return null;
            var command = Object.FindFirstObjectByType<UnitCommand>();
            var selection = Object.FindFirstObjectByType<UnitSelection>();
            var encounter = command.ActiveEncounter;
            Assert.That(encounter.Weather.Active.Kind, Is.Not.EqualTo(WeatherKind.None));
            var soldier = selection.Units[0];
            for (int i = 1; i < selection.Units.Count; i++) selection.Units[i].gameObject.SetActive(false);
            var origin = new Vector3(-1050, 0, -1200);
            Assert.That(soldier.Navigation.Agent.Warp(origin), Is.True);
            var target = origin + Vector3.right * 175;
            var actor = soldier.GetComponent<Combatant>();
            encounter.WorldTime.TryRestore(new WorldTimeState(180));
            SetWeather(encounter, WeatherKind.Clear, 0);
            Assert.That(encounter.CanSquadSee(target), Is.True);
            SetWeather(encounter, WeatherKind.Fog, 0);
            Assert.That(encounter.CanSquadSee(target), Is.False);
            encounter.AddTestFlare(target);
            Assert.That(encounter.CanSquadSee(target), Is.True);

            float speed = soldier.Navigation.Agent.speed;
            SetWeather(encounter, WeatherKind.Snow, 299.96);
            Assert.That(soldier.Navigation.Agent.speed, Is.EqualTo(speed - 1).Within(.001));
            // Verify direct damage on a shielded actor without taking any additional combat hit.
            double hp = actor.CurrentHealth;
            double shield = actor.Shield;
            actor.ApplyWeatherExposure(.5, 0);
            Assert.That(actor.CurrentHealth, Is.EqualTo(hp - .5));
            Assert.That(actor.Shield, Is.EqualTo(shield));
            Assert.That(actor.HasInjury(Injury.AdvancedInfection), Is.False);
            yield return new WaitForSeconds(.12f);
            Assert.That(encounter.Weather.Active.Kind, Is.EqualTo(WeatherKind.None));
            Assert.That(soldier.Navigation.Agent.speed, Is.EqualTo(speed).Within(.001));

            SetWeather(encounter, WeatherKind.Thunderstorm, 0);
            Assert.That(actor.AttackProfile.Accuracy, Is.EqualTo(.65).Within(.0001));
            double energy = actor.Energy;
            yield return new WaitForSeconds(.26f);
            Assert.That(actor.Energy, Is.LessThan(energy));
            Assert.That(GameObject.Find("Weather Status").GetComponent<Text>().text, Does.Contain(UiText.Get("WeatherThunderstorm")));
            actor.ApplyWeatherExposure(0, actor.MaximumEnergy + 1d);
            Assert.That(actor.Energy, Is.Zero);

            var pausedAt = encounter.Weather.Snapshot.elapsed;
            float previousScale = Time.timeScale;
            Time.timeScale = 0;
            try
            {
                yield return new WaitForSecondsRealtime(.15f);
                Assert.That(encounter.Weather.Snapshot.elapsed, Is.EqualTo(pausedAt));
                Assert.That(actor.Energy, Is.Zero);
            }
            finally { Time.timeScale = previousScale; }

            SetWeather(encounter, WeatherKind.Tornado, 10, 3);
            yield return null;
            Assert.That(encounter.Weather.Active.RegionId, Is.Not.Null);
            Assert.That(GameObject.Find("Regional Weather Extent"), Is.Not.Null);
            soldier.HasExtracted = true;
            double stop = encounter.Weather.Snapshot.elapsed;
            yield return new WaitForSeconds(.12f);
            Assert.That(encounter.Weather.Snapshot.elapsed, Is.EqualTo(stop));
        }
    }
}
