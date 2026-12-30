using System;
using System.Collections;
using System.IO;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using Object = UnityEngine.Object;

namespace TaskForce.Rts.Tests
{
    public sealed class Map01DevelopmentWeatherNoticeTests
    {
        [UnityTest]
        public IEnumerator WeatherNoticeAndWindFollowTheSameClockAcrossPauseAndResume()
        {
            yield return SceneManager.LoadSceneAsync("Map01");
            yield return null;
            var command = Object.FindFirstObjectByType<UnitCommand>();
            var normal = command.GetComponent<FormationPanel>();
            if (normal != null) Object.Destroy(normal);
            yield return null;

            string directory = Path.Combine(Path.GetTempPath(), "tf-qa16-weather-" + Guid.NewGuid().ToString("N"));
            var store = new DevelopmentTrainingStore(directory);
            var panel = command.OpenDevelopmentRoster();
            try
            {
                Assert.That(panel.Roster.Add("bio-enhanced-operative"), Is.EqualTo(FormationIssue.None));
                Assert.That(panel.TryStartTraining(expedition: true), Is.True);
                var environment = command.TrainingEnvironment;
                double interval = environment.Weather.ToNextRoll;
                string Notice() => DevelopmentRosterPanel.FormatTrainingWeatherNotice(command.TrainingEnvironment, korean: false);
                Assert.That(environment.Weather.Radio.Kind, Is.EqualTo(WeatherCycle.RadioMessageKind.Current));
                Assert.That(Notice(), Does.Contain("Current battlefield weather"));
                Assert.That(DevelopmentRosterPanel.FormatTrainingElapsed(environment.Elapsed, false), Is.EqualTo("Training elapsed 00:00"));
                panel.Roster.Advance(8);
                Assert.That(Notice(), Is.Null);

                panel.Roster.Advance(WindCycle.IntervalSeconds - 8.25);
                Assert.That(environment.Wind.interval, Is.Zero);
                Assert.That(environment.WindRemaining, Is.EqualTo(.25));
                panel.Roster.Advance(.25);
                Assert.That(environment.Wind.interval, Is.EqualTo(1));
                Assert.That(environment.Weather.Radio.Kind, Is.EqualTo(WeatherCycle.RadioMessageKind.None));

                panel.Roster.Advance(interval - WindCycle.IntervalSeconds - 60.25);
                Assert.That(Notice(), Is.Null);
                panel.Roster.Advance(.25);
                Assert.That(environment.Weather.Radio.Kind, Is.EqualTo(WeatherCycle.RadioMessageKind.Forecast));
                Assert.That(Notice(), Does.Contain("expected in 60s"));
                panel.Roster.Advance(13.25);
                string forecast = Notice();
                var wind = environment.Wind;
                double windRemaining = environment.WindRemaining;
                double elapsed = environment.Elapsed;
                double rescueRemaining = command.TrainingExpedition.Rescue.SecondsLeft;
                var nextWeather = environment.Weather.PreviewCopy();
                nextWeather.Advance(46.75);
                Assert.That(command.TrainingExpedition.Rescue.Elapsed, Is.EqualTo(elapsed));

                command.SetDevelopmentTrainingPaused(true);
                Assert.That(panel.SaveSessionCheckpoint(), Is.True);
                string file = panel.ExportTrainingCheckpoint(store);
                Assert.That(file, Is.Not.Null);
                yield return null;
                Assert.That(environment.Elapsed, Is.EqualTo(elapsed));
                Assert.That(Notice(), Is.EqualTo(forecast));

                Assert.That(panel.LoadSessionCheckpoint(), Is.True);
                VerifyRestored();
                command.EndDevelopmentTraining();
                Assert.That(panel.ImportTrainingCheckpoint(store, file), Is.True);
                VerifyRestored();

                command.SetDevelopmentTrainingPaused(false);
                panel.Roster.Advance(46.75);
                environment = command.TrainingEnvironment;
                Assert.That(Notice(), Is.Null, "A forecast that was already shown should not repeat at the change.");
                Assert.That(environment.Weather.Snapshot.currentPlan, Is.EqualTo(nextWeather.Snapshot.currentPlan));
                Assert.That(environment.Weather.Snapshot.nextPlan, Is.EqualTo(nextWeather.Snapshot.nextPlan));
                Assert.That(command.TrainingExpedition.Rescue.SecondsLeft, Is.EqualTo(rescueRemaining - 46.75));
                Assert.That(command.ActiveEncounter, Is.Null);

                void VerifyRestored()
                {
                    Assert.That(command.DevelopmentTrainingPaused, Is.True);
                    Assert.That(Notice(), Is.EqualTo(forecast));
                    var restored = command.TrainingEnvironment;
                    Assert.That(restored.Elapsed, Is.EqualTo(elapsed));
                    Assert.That(restored.Wind.Matches(wind), Is.True);
                    Assert.That(restored.WindRemaining, Is.EqualTo(windRemaining));
                    Assert.That(command.TrainingExpedition.Rescue.SecondsLeft, Is.EqualTo(rescueRemaining));
                }
            }
            finally
            {
                Object.Destroy(panel);
                if (Directory.Exists(directory))
                {
                    foreach (string path in Directory.GetFiles(directory, "*.qa16")) File.Delete(path);
                    Directory.Delete(directory);
                }
            }
            yield return null;
        }
    }
}
