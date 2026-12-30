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
    public sealed class Map01DevelopmentExpeditionRecordTests
    {
        [UnityTest]
        public IEnumerator NoRescueRecordsObjectivesAndGrowthAcrossRestoreAndStartsFresh()
        {
            yield return SceneManager.LoadSceneAsync("Map01");
            yield return null;
            var command = Object.FindFirstObjectByType<UnitCommand>();
            var normal = command.GetComponent<FormationPanel>();
            if (normal != null) Object.Destroy(normal);
            yield return null;

            var panel = command.OpenDevelopmentRoster();
            var folder = Path.Combine(Path.GetTempPath(), "tf-qa16-result-" + Guid.NewGuid().ToString("N"));
            try
            {
                Assert.That(panel.Roster.Add(DevelopmentRoleCatalog.LogisticsRoleId, 5), Is.EqualTo(FormationIssue.None));
                var member = panel.Roster.Selected;
                Assert.That(member.Member.TryRename("Field Lead"), Is.True);
                Assert.That(panel.Roster.SetDevelopmentTrait(member, 0, CommonTrait.Escape), Is.True);
                Assert.That(panel.Roster.Add("infiltration-specialist", 12), Is.EqualTo(FormationIssue.None));
                var inactive = panel.Roster.Selected;
                Assert.That(panel.TryStartTraining(expedition: true), Is.True);

                var weather = command.TrainingEnvironment.Weather.Snapshot;
                weather.options.fixedKind = WeatherKind.Clear;
                weather.options.fixedLevel = 0;
                Assert.That(command.TrainingEnvironment.Weather.TryRestore(weather), Is.True);
                command.SelectDevelopmentMember(inactive.Member);
                Assert.That(command.MarkSelectedDevelopmentInactive(), Is.True);
                command.SelectDevelopmentMember(member.Member);
                member.Progression.AwardExperience(150.5m);

                var run = command.TrainingExpedition;
                var research = command.DevelopmentExplorationObjectives.Single(site => site.Id == SurvivalObjectiveRules.Research);
                panel.Roster.Advance(research.AvailableAt + .25);
                Assert.That(research.Complete(command.TrainingEnvironment.Elapsed), Is.True);
                var deadline = run.Rescue.Snapshot.settings.closeSeconds;
                panel.Roster.Advance(deadline - run.Rescue.Elapsed + 1);
                command.AdvanceDevelopmentExpedition();
                var record = run.Record;
                Assert.That(record, Is.Not.Null);
                Assert.That(record.Rescue.Outcome, Is.EqualTo(EvacuationOutcome.Failed));
                Assert.That(record.Rescue.Extracted, Is.Zero);
                Assert.That(record.Rescue.Missing, Is.EqualTo(1));
                Assert.That(record.Rescue.Dead, Is.EqualTo(1));
                Assert.That(record.Rescue.Elapsed, Is.EqualTo(deadline));
                Assert.That(record.Objectives, Is.EqualTo(new[]
                {
                    (SurvivalObjectiveRules.Research, DevelopmentObjectiveState.Completed),
                    (SurvivalObjectiveRules.Rescue, DevelopmentObjectiveState.Incomplete),
                    (SurvivalObjectiveRules.Facility, DevelopmentObjectiveState.NotRegistered)
                }));
                var row = record.Members.Single(entry => entry.Result.MemberId == 5);
                Assert.That(row.Result.Name, Is.EqualTo("Field Lead"));
                Assert.That(row.Result.Leader, Is.True);
                Assert.That(row.Result.Level, Is.GreaterThan(1));
                Assert.That(row.Result.Experience, Is.EqualTo(member.Progression.Experience));
                Assert.That(row.AttributePoints, Is.EqualTo(member.Progression.AttributePoints));
                Assert.That(row.SkillPoints, Is.EqualTo(member.Progression.SkillPoints));
                Assert.That(row.Health, Is.GreaterThan(0));
                command.AdvanceDevelopmentExpedition();
                Assert.That(run.Record, Is.SameAs(record));

                var store = new DevelopmentTrainingStore(folder);
                string file = panel.ExportTrainingCheckpoint(store);
                Assert.That(file, Is.Not.Null);
                command.EndDevelopmentTraining();
                Assert.That(panel.ImportTrainingCheckpoint(store, file), Is.True);
                var restored = command.TrainingExpedition.Record;
                Assert.That(restored.Rescue.Outcome, Is.EqualTo(record.Rescue.Outcome));
                Assert.That(restored.Rescue.Elapsed, Is.EqualTo(record.Rescue.Elapsed));
                Assert.That(restored.Objectives, Is.EqualTo(record.Objectives));
                Assert.That(restored.Members, Is.EqualTo(record.Members));
                Assert.That(command.DevelopmentTrainingPaused, Is.True);

                Assert.That(panel.PrepareNextExpedition(), Is.True);
                Assert.That(command.TrainingExpedition, Is.Null);
                Assert.That(panel.Roster.Formation.Members.Select(entry => entry.Id), Is.EqualTo(new[] { 5, 12 }));
                Assert.That(panel.Roster.Formation.Leader.Name, Is.EqualTo("Field Lead"));
                var newLeader = panel.Roster.StateFor(panel.Roster.Formation.Leader);
                Assert.That(newLeader.DevelopmentTraitAt(0), Is.EqualTo(CommonTrait.Escape));
                Assert.That(newLeader.Progression.TotalEarnedExperience, Is.Zero);
                Assert.That(panel.TryStartTraining(expedition: true), Is.True);
                Assert.That(command.TrainingExpedition.Rescue.Elapsed, Is.Zero);
                Assert.That(command.TrainingExpedition.Record, Is.Null);
                Assert.That(command.DevelopmentExplorationObjectives.Count, Is.EqualTo(2));
                Assert.That(command.DevelopmentExplorationObjectives.Any(site => site.Completed), Is.False);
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
