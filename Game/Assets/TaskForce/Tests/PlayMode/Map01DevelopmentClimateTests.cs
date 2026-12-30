using System.Collections;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace TaskForce.Rts.Tests
{
    public sealed class Map01DevelopmentClimateTests
    {
        [UnityTest]
        public IEnumerator TrainingRestoresIndependentEnvironmentWhilePaused()
        {
            yield return SceneManager.LoadSceneAsync("Map01");
            yield return null;
            var command = Object.FindFirstObjectByType<UnitCommand>();
            var normal = command.GetComponent<FormationPanel>();
            if (normal != null) Object.Destroy(normal);
            yield return null;

            var panel = command.OpenDevelopmentRoster();
            Assert.That(panel.Roster.Add("logistics-specialist"), Is.EqualTo(FormationIssue.None));
            Assert.That(panel.TryStartTraining(), Is.True);
            var environment = command.TrainingEnvironment;
            var unit = command.DevelopmentTrainingUnits[0];

            Assert.That(environment.World.TryRestore(WorldTimeState.At(WorldClock.AtHour(6))), Is.True);
            var weather = environment.Weather.Snapshot;
            weather.options.fixedKind = WeatherKind.Snow;
            weather.options.fixedLevel = 0;
            weather.hasPlans = false;
            Assert.That(environment.Weather.TryRestore(weather), Is.True);
            Assert.That(command.DevelopmentExplorationRange, Is.EqualTo(200));
            Assert.That(environment.World.TryRestore(WorldTimeState.At(WorldClock.AtHour(21))), Is.True);
            Assert.That(command.DevelopmentExplorationRange, Is.EqualTo(150));
            Assert.That(environment.World.TryRestore(WorldTimeState.At(WorldClock.AtHour(21), true)), Is.True);
            Assert.That(command.DevelopmentExplorationRange, Is.EqualTo(100));

            float expectedWalk = (panel.Roster.Selected.Move + environment.Weather.Movement) *
                Map01Layout.MetersPerSecondPerStat;
            yield return null;
            Assert.That(unit.Navigation.Agent.speed, Is.EqualTo(expectedWalk).Within(.001f));

            double weatherElapsed = environment.Weather.Snapshot.elapsed;
            panel.Roster.Advance(179 - weatherElapsed);
            Assert.That(environment.Wind.interval, Is.Zero);
            Assert.That(environment.WindRemaining, Is.EqualTo(1).Within(.001));
            Assert.That(environment.Weather.ToNextRoll, Is.EqualTo(421).Within(.001));
            Assert.That(environment.Weather.Active.Kind, Is.EqualTo(WeatherKind.Snow));

            command.SetDevelopmentTrainingPaused(true);
            try
            {
                var saved = environment.Capture();
                var savedWind = environment.Wind;
                Assert.That(panel.SaveSessionCheckpoint(), Is.True);
                yield return null;
                Assert.That(environment.Weather.Snapshot.elapsed, Is.EqualTo(saved.Weather.elapsed));
                Assert.That(environment.World.Snapshot.cycleSeconds, Is.EqualTo(saved.World.cycleSeconds));

                command.SetDevelopmentTrainingPaused(false);
                panel.Roster.Advance(421.25);
                Assert.That(environment.Wind.interval, Is.EqualTo(3));
                Assert.That(environment.Weather.Snapshot.plannedInterval, Is.EqualTo(1));
                var advanced = environment.Capture();
                var advancedWind = environment.Wind;

                Assert.That(panel.LoadSessionCheckpoint(), Is.True);
                Assert.That(command.DevelopmentTrainingPaused, Is.True);
                environment = command.TrainingEnvironment;
                Assert.That(environment.World.Snapshot.cycleSeconds, Is.EqualTo(saved.World.cycleSeconds));
                Assert.That(environment.Weather.Snapshot.elapsed, Is.EqualTo(saved.Weather.elapsed));
                Assert.That(environment.Weather.Active.Kind, Is.EqualTo(WeatherKind.Snow));
                Assert.That(environment.Wind.Matches(savedWind), Is.True);
                Assert.That(environment.WindRemaining, Is.EqualTo(1).Within(.001));
                Assert.That(command.DevelopmentExplorationRange, Is.EqualTo(100));

                command.SetDevelopmentTrainingPaused(false);
                panel.Roster.Advance(421.25);
                Assert.That(environment.World.Snapshot.cycleSeconds, Is.EqualTo(advanced.World.cycleSeconds));
                Assert.That(environment.Weather.Snapshot.currentPlan.pathSeed, Is.EqualTo(advanced.Weather.currentPlan.pathSeed));
                Assert.That(environment.Wind.Matches(advancedWind), Is.True);
                Assert.That(command.ActiveEncounter, Is.Null);
            }
            finally
            {
                command.SetDevelopmentTrainingPaused(false);
                Object.Destroy(panel);
            }
            yield return null;
        }
    }
}
