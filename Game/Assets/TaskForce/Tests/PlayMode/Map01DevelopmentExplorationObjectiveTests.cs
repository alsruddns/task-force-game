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
    public sealed class Map01DevelopmentExplorationObjectiveTests
    {
        [UnityTest]
        public IEnumerator AuthoredResearchObjectiveRequiresTimedContactAndRestoresRecordedCompletion()
        {
            yield return SceneManager.LoadSceneAsync("Map01");
            yield return null;
            var command = Object.FindFirstObjectByType<UnitCommand>();
            var normal = command.GetComponent<FormationPanel>();
            if (normal != null) Object.Destroy(normal);
            yield return null;

            var panel = command.OpenDevelopmentRoster();
            var folder = Path.Combine(Path.GetTempPath(), "tf-qa16-explore-" + Guid.NewGuid().ToString("N"));
            try
            {
                Assert.That(panel.Roster.Add(DevelopmentRoleCatalog.LogisticsRoleId), Is.EqualTo(FormationIssue.None));
                Assert.That(panel.TryStartTraining(), Is.True);
                var unit = command.DevelopmentTrainingUnits.Single();
                var site = command.DevelopmentExplorationObjectives.Single(row => row.Id == SurvivalObjectiveRules.Research);
                var authored = command.MinimapLayout.objectivePoints.Single(point => point.id == SurvivalObjectiveRules.Research);
                Assert.That(site.Id, Is.EqualTo(authored.id));
                Assert.That(site.Region, Is.EqualTo(authored.region));
                Assert.That(site.Floor, Is.EqualTo(authored.floor));
                Assert.That(site.AvailableAt, Is.InRange(SurvivalObjectiveRules.StartSecond, SurvivalObjectiveRules.LastStartSecond));

                var weather = command.TrainingEnvironment.Weather.Snapshot;
                weather.options.fixedKind = WeatherKind.Clear;
                weather.options.fixedLevel = 0;
                Assert.That(command.TrainingEnvironment.Weather.TryRestore(weather), Is.True);
                panel.Roster.Advance(site.AvailableAt - .25);
                Assert.That(command.RecordDevelopmentObjective(site), Is.False);
                Assert.That(command.DevelopmentObjectiveVisible(site), Is.False);
                panel.Roster.Advance(.5);
                Assert.That(command.DevelopmentObjectiveVisible(site), Is.False);

                panel.Roster.Reveals.Add(site.Point, panel.Roster.Clock,
                    new VisionSettings.FlareSettings { radius = 100, durationSeconds = 5 }, planar: true);
                Assert.That(command.DevelopmentObjectiveVisible(site), Is.True);
                Assert.That(command.RecordDevelopmentObjective(site), Is.False, "Map visibility alone does not satisfy contact.");
                Assert.That(unit.Navigation.Agent.Warp(site.Point), Is.True);
                Assert.That(command.CanRecordDevelopmentObjective(site), Is.True);
                command.SetDevelopmentTrainingPaused(true);
                Assert.That(command.RecordDevelopmentObjective(site), Is.False);
                command.SetDevelopmentTrainingPaused(false);
                var member = command.DevelopmentSkillMember;
                decimal xp = member.Progression.TotalEarnedExperience;
                var invBefore = member.Inventory.CaptureInventory(panel.Roster.Clock).slots;
                Assert.That(command.RecordDevelopmentObjective(site), Is.True);
                Assert.That(site.Completed, Is.True);
                Assert.That(command.RecordDevelopmentObjective(site), Is.False);
                Assert.That(member.Progression.TotalEarnedExperience, Is.EqualTo(xp));
                Assert.That(member.Inventory.CaptureInventory(panel.Roster.Clock).slots.Select(slot => slot.items.Length),
                    Is.EqualTo(invBefore.Select(slot => slot.items.Length)));

                var store = new DevelopmentTrainingStore(folder);
                string file = panel.ExportTrainingCheckpoint(store);
                Assert.That(file, Is.Not.Null);
                var invalid = command.CaptureDevelopmentCheckpoint();
                invalid.CompletedExplorationObjectives = new[] { SurvivalObjectiveRules.Facility };
                Assert.That(command.RestoreDevelopmentCheckpoint(invalid), Is.Null);
                Assert.That(site.Completed, Is.True);

                command.EndDevelopmentTraining();
                Assert.That(panel.ImportTrainingCheckpoint(store, file), Is.True);
                var restored = command.DevelopmentExplorationObjectives.Single(row => row.Id == SurvivalObjectiveRules.Research);
                Assert.That(restored.Id, Is.EqualTo(site.Id));
                Assert.That(restored.Point, Is.EqualTo(site.Point));
                Assert.That(restored.AvailableAt, Is.EqualTo(site.AvailableAt));
                Assert.That(restored.Completed, Is.True);
                Assert.That(command.RecordDevelopmentObjective(restored), Is.False);
                Assert.That(command.ActiveEncounter, Is.Null);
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
