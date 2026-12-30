using System;
using System.Collections;
using System.IO;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using Object = UnityEngine.Object;

namespace TaskForce.Rts.Tests
{
    public sealed class Map01DevelopmentAlphaContactTests
    {
        [UnityTest]
        public IEnumerator AuthoredAlphaContactRecordsOnceWithoutChangingRescueOrRoster()
        {
            yield return SceneManager.LoadSceneAsync("Map01");
            yield return null;
            var command = Object.FindFirstObjectByType<UnitCommand>();
            var normal = command.GetComponent<FormationPanel>();
            if (normal != null) Object.Destroy(normal);
            yield return null;

            var panel = command.OpenDevelopmentRoster();
            var folder = Path.Combine(Path.GetTempPath(), "tf-qa16-alpha-" + Guid.NewGuid().ToString("N"));
            try
            {
                Assert.That(panel.Roster.Add(DevelopmentRoleCatalog.LogisticsRoleId), Is.EqualTo(FormationIssue.None));
                Assert.That(panel.Roster.Add(ClassSkills.Scout), Is.EqualTo(FormationIssue.None));
                Assert.That(panel.TryStartTraining(expedition: true), Is.True);
                var units = command.DevelopmentTrainingUnits.ToArray();
                var ids = units.Select(unit => unit.DeploymentMember.Id).ToArray();
                var visitor = units[0];
                command.SelectDevelopmentMember(visitor.DeploymentMember);
                var site = AlphaSite();
                var authored = command.MinimapLayout.objectivePoints.Single(row => row.id == site.Id);
                Assert.That(site.Region, Is.EqualTo(authored.region));
                Assert.That(site.Floor, Is.EqualTo(authored.floor));
                Assert.That(site.AvailableAt, Is.InRange(SurvivalObjectiveRules.StartSecond, SurvivalObjectiveRules.LastStartSecond));
                Assert.That(command.DevelopmentExplorationObjectives.Any(row => row.Id == SurvivalObjectiveRules.Facility), Is.False);
                Assert.That(command.DevelopmentObjectiveVisible(site), Is.False);

                var weather = command.TrainingEnvironment.Weather.Snapshot;
                weather.options.fixedKind = WeatherKind.Clear;
                weather.options.fixedLevel = 0;
                Assert.That(command.TrainingEnvironment.Weather.TryRestore(weather), Is.True);
                panel.Roster.Advance(site.AvailableAt + .25);
                panel.Roster.Reveals.Add(site.Point, panel.Roster.Clock,
                    new VisionSettings.FlareSettings { radius = 100, durationSeconds = 5 }, planar: true);
                Assert.That(command.DevelopmentObjectiveVisible(site), Is.True);
                Assert.That(command.RecordDevelopmentObjective(site), Is.False);
                Assert.That(visitor.Navigation.Agent.Warp(site.Point), Is.True);
                var rescueBefore = command.TrainingExpedition.Rescue.Snapshot;
                decimal xpBefore = visitor.Progression.TotalEarnedExperience;
                Assert.That(command.RecordDevelopmentObjective(site), Is.True);
                Assert.That(site.Completed, Is.True);
                Assert.That(command.TrainingExpedition.Rescue.Snapshot.elapsed, Is.EqualTo(rescueBefore.elapsed));
                Assert.That(command.TrainingExpedition.Rescue.Snapshot.siteId, Is.EqualTo(rescueBefore.siteId));
                Assert.That(command.TrainingExpedition.BoardedCount, Is.Zero);
                Assert.That(visitor.Progression.TotalEarnedExperience, Is.EqualTo(xpBefore));
                Assert.That(command.DevelopmentTrainingUnits.Select(unit => unit.DeploymentMember.Id), Is.EqualTo(ids));

                command.SelectDevelopmentMember(units[1].DeploymentMember);
                Assert.That(AlphaSite().Completed, Is.True);
                Assert.That(command.RecordDevelopmentObjective(site), Is.False);
                Assert.That(command.CaptureDevelopmentCheckpoint().CompletedExplorationObjectives,
                    Is.EqualTo(new[] { SurvivalObjectiveRules.Rescue }));
                var store = new DevelopmentTrainingStore(folder);
                string file = panel.ExportTrainingCheckpoint(store);
                Assert.That(file, Is.Not.Null);
                command.EndDevelopmentTraining();
                Assert.That(panel.ImportTrainingCheckpoint(store, file), Is.True);
                var restored = AlphaSite();
                Assert.That(restored.Completed, Is.True);
                Assert.That(restored.Point, Is.EqualTo(site.Point));
                Assert.That(restored.AvailableAt, Is.EqualTo(site.AvailableAt));
                Assert.That(command.RecordDevelopmentObjective(restored), Is.False);
                Assert.That(command.ActiveEncounter, Is.Null);

                SurvivalObjectives.Site AlphaSite() => command.DevelopmentExplorationObjectives
                    .Single(row => row.Id == SurvivalObjectiveRules.Rescue);
            }
            finally
            {
                command.EndDevelopmentTraining();
                Object.Destroy(panel);
                if (Directory.Exists(folder)) Directory.Delete(folder, true);
            }
        }
    }
}
