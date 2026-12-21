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
    public sealed class ExtractionDemoTests
    {
        private UnitCommand command;
        private Encounter encounter;
        private UnitSelection selection;

        [UnitySetUp]
        public IEnumerator LoadMission()
        {
            yield return SceneManager.LoadSceneAsync("Phase1Rts");
            yield return null;
            GameObject.Find("Use default squad").GetComponent<Button>().onClick.Invoke();
            yield return null;
            command = Object.FindFirstObjectByType<UnitCommand>();
            encounter = command.ActiveEncounter;
            selection = Object.FindFirstObjectByType<UnitSelection>();
        }

        [UnityTest]
        public IEnumerator FinalDeadlineSpawnsAllSitesOnceAndBoardingClearsWithEnemiesAlive()
        {
            var wave = command.WaveDemoSettings;
            var survival = command.SurvivalDemoSettings;
            var first = new Vector3(-21, 0, -9);
            var second = new Vector3(-18, 0, 5);
            var rescue = new Vector3(-17, 0, -3);
            var invalid = new Vector3(1000, 0, 1000);
            var originalWavePoints = wave.spawnPoints;
            int originalCount = wave.pointsPerWave;
            var originalRescuePoints = survival.rescuePoints;
            float originalDeadline = survival.demoFinalAfterSeconds;
            try
            {
                wave.spawnPoints = new[] { first, first, invalid, second };
                wave.pointsPerWave = 1;
                survival.rescuePoints = new[] { invalid, rescue };
                survival.demoFinalAfterSeconds = wave.intervalSeconds * 2;
                foreach (var unit in selection.Units)
                    Assert.That(unit.Navigation.Agent.Warp(rescue), Is.True);

                var initial = encounter.Actors.Where(actor => actor.Enemy).ToArray();
                double start = Time.timeAsDouble;
                var button = GameObject.Find("Extraction Demo Button").GetComponent<Button>();
                var label = button.GetComponentInChildren<Text>();
                button.onClick.Invoke();
                var session = encounter.WaveDemo;
                Assert.That(session.Status.Phase, Is.EqualTo(WavePhase.Regular));
                Assert.That(label.text, Does.Contain("Final wave in"));

                session.Update(start + wave.intervalSeconds);
                Assert.That(session.Status.Number, Is.EqualTo(1));
                Assert.That(session.Status.RemainingEnemies, Is.EqualTo(1));
                Assert.That(session.RescuePoint, Is.Null, "Standing at the candidate before the deadline cannot clear.");
                var regularEnemy = encounter.Actors.Single(actor => actor.Enemy && !initial.Contains(actor));
                Assert.That(selection.Units[0].Navigation.Agent.Warp(new Vector3(-23, 0, -10)), Is.True);

                session.Update(start + survival.demoFinalAfterSeconds);
                Assert.That(session.Status.Phase, Is.EqualTo(WavePhase.Extraction));
                Assert.That(session.Status.Number, Is.EqualTo(2), "No regular wave at the shared deadline.");
                Assert.That(session.Status.RequestedPoints, Is.EqualTo(2));
                Assert.That(session.Status.LastSpawned, Is.EqualTo(4));
                Assert.That(session.Status.RemainingEnemies, Is.EqualTo(5));
                Assert.That(regularEnemy.Alive, Is.True);
                Assert.That(initial.All(actor => actor.Alive), Is.True);
                var finalEnemies = encounter.Actors.Where(actor => actor.Enemy && actor != regularEnemy &&
                    !initial.Contains(actor)).ToArray();
                Assert.That(finalEnemies.Count(actor => Vector3.Distance(actor.transform.position, first) < .25f), Is.EqualTo(2));
                Assert.That(finalEnemies.Count(actor => Vector3.Distance(actor.transform.position, second) < .25f), Is.EqualTo(2));
                Assert.That(Vector3.Distance(session.RescuePoint.Value, rescue), Is.LessThan(.25f));
                Assert.That(session.Status.Boarding.Boarded, Is.EqualTo(3));
                Assert.That(label.text, Does.Contain("3/4"));

                session.Update(start + survival.demoFinalAfterSeconds + wave.intervalSeconds);
                Assert.That(session.Status.Phase, Is.EqualTo(WavePhase.Extraction));
                Assert.That(session.Status.RemainingEnemies, Is.EqualTo(5));
                Assert.That(Vector3.Distance(session.RescuePoint.Value, rescue), Is.LessThan(.25f));

                Assert.That(selection.Units[0].Navigation.Agent.Warp(rescue), Is.True);
                session.Update(start + survival.demoFinalAfterSeconds + wave.intervalSeconds + .1);
                Assert.That(session.Status.Phase, Is.EqualTo(WavePhase.Cleared));
                Assert.That(session.Status.RemainingEnemies, Is.EqualTo(5));
                Assert.That(label.text, Is.EqualTo("Extraction complete"));
                Assert.That(command.AcceptsWorldInput, Is.False);
            }
            finally
            {
                wave.spawnPoints = originalWavePoints;
                wave.pointsPerWave = originalCount;
                survival.rescuePoints = originalRescuePoints;
                survival.demoFinalAfterSeconds = originalDeadline;
            }
            yield return null;
        }

        [UnityTest]
        public IEnumerator InvalidRescueCandidatesCannotClear()
        {
            var survival = command.SurvivalDemoSettings;
            var originalPoints = survival.rescuePoints;
            float originalDeadline = survival.demoFinalAfterSeconds;
            try
            {
                survival.rescuePoints = new[] { new Vector3(1000, 0, 1000) };
                survival.demoFinalAfterSeconds = .25f;
                double start = Time.timeAsDouble;
                var button = GameObject.Find("Extraction Demo Button").GetComponent<Button>();
                button.onClick.Invoke();
                var session = encounter.WaveDemo;
                session.Update(start + .25);
                Assert.That(session.Status.Phase, Is.EqualTo(WavePhase.MissingRescuePoint));
                Assert.That(session.RescuePoint, Is.Null);
                Assert.That(button.GetComponentInChildren<Text>().text, Does.Contain("no valid rescue point"));
                foreach (var actor in encounter.Actors)
                    if (actor.Enemy) actor.Damage(int.MaxValue);
                session.Update(start + 1);
                Assert.That(session.Status.Phase, Is.EqualTo(WavePhase.MissingRescuePoint));
            }
            finally
            {
                survival.rescuePoints = originalPoints;
                survival.demoFinalAfterSeconds = originalDeadline;
            }
            yield return null;
        }
    }
}
