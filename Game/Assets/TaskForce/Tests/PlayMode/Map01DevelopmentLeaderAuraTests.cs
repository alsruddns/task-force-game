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
    public sealed class Map01DevelopmentLeaderAuraTests
    {
        [UnityTest]
        public IEnumerator LeadershipChangesRangeRecoveryAndSightInMixedTrainingAndAfterResume()
        {
            yield return SceneManager.LoadSceneAsync("Map01");
            yield return null;
            var command = Object.FindFirstObjectByType<UnitCommand>();
            var normal = command.GetComponent<FormationPanel>();
            if (normal != null) Object.Destroy(normal);
            yield return null;

            var panel = command.OpenDevelopmentRoster();
            var folder = Path.Combine(Path.GetTempPath(), "tf-qa16-leader-" + Guid.NewGuid().ToString("N"));
            try
            {
                var medic = Add(ClassSkills.Medic);
                var scout = Add(ClassSkills.Scout);
                var logistics = Add(DevelopmentRoleCatalog.LogisticsRoleId);
                Assert.That(panel.TryStartTraining(), Is.True);
                Assert.That(command.TrainingEnvironment.World.TryRestore(WorldTimeState.At(WorldClock.AtHour(12))), Is.True);
                var weather = command.TrainingEnvironment.Weather.Snapshot;
                weather.options.fixedKind = WeatherKind.Clear;
                weather.options.fixedLevel = 0;
                Assert.That(command.TrainingEnvironment.Weather.TryRestore(weather), Is.True);
                Assert.That(command.TrainingEnvironment.World.IsNight, Is.False);

                var medicUnit = Unit(medic);
                var scoutUnit = Unit(scout);
                var recipient = Unit(logistics);
                Vector3 origin = medicUnit.transform.position;
                Assert.That(LeaderAura.Covers(origin, origin + Vector3.right * 200), Is.True);
                Assert.That(LeaderAura.Covers(origin, origin + Vector3.right * 201), Is.False);
                Assert.That(scoutUnit.Navigation.Agent.Warp(origin), Is.True);
                Assert.That(recipient.Navigation.Agent.Warp(origin), Is.True);
                Assert.That(logistics.ExerciseRecovery(), Is.True);
                Assert.That(medic.DevelopmentLeaderAura.HealthRecovery, Is.Zero);
                Assert.That(logistics.HealthRecovery, Is.EqualTo(2));
                double hp = logistics.Health;
                panel.Roster.Advance(1);
                Assert.That(logistics.Health, Is.EqualTo(hp + 2).Within(.001));

                bool outside = false;
                foreach (var direction in new[] { Vector3.left, Vector3.right, Vector3.forward, Vector3.back })
                {
                    if (!recipient.Navigation.TrySpawnPosition(origin + direction * 250, 10, out var far) ||
                        LeaderAura.Covers(origin, far) || !recipient.Navigation.Agent.Warp(far)) continue;
                    outside = true;
                    break;
                }
                Assert.That(outside, Is.True, "The authored map must provide a valid position outside the aura.");
                Assert.That(logistics.HealthRecovery, Is.EqualTo(.5));
                hp = logistics.Health;
                panel.Roster.Advance(1);
                Assert.That(logistics.Health, Is.EqualTo(hp + .5).Within(.001));
                Assert.That(recipient.Navigation.Agent.Warp(origin), Is.True);

                command.SelectDevelopmentMember(medic.Member);
                Assert.That(command.MarkSelectedDevelopmentInactive(), Is.True);
                Assert.That(logistics.HealthRecovery, Is.EqualTo(.5));

                command.SelectDevelopmentMember(logistics.Member);
                float baseSight = command.DevelopmentExplorationRange;
                command.SelectDevelopmentMember(scout.Member);
                Assert.That(command.MakeDevelopmentLeader(), Is.True);
                Assert.That(scoutUnit.IsLeader, Is.True);
                Assert.That(medicUnit.IsLeader, Is.False);
                Assert.That(scout.DevelopmentLeaderAura.Sight, Is.Zero);
                command.SelectDevelopmentMember(logistics.Member);
                Assert.That(command.DevelopmentExplorationRange, Is.EqualTo(baseSight + 50).Within(.001));

                var store = new DevelopmentTrainingStore(folder);
                string file = panel.ExportTrainingCheckpoint(store);
                Assert.That(file, Is.Not.Null);
                command.EndDevelopmentTraining();
                Assert.That(panel.ImportTrainingCheckpoint(store, file), Is.True);
                Assert.That(panel.Roster.Formation.Leader.RoleId, Is.EqualTo(ClassSkills.Scout));
                Assert.That(command.DevelopmentTrainingUnits.Single(unit => unit.IsLeader).DeploymentMember.RoleId,
                    Is.EqualTo(ClassSkills.Scout));
                Assert.That(command.DevelopmentExplorationRange, Is.EqualTo(baseSight + 50).Within(.001));
                Assert.That(command.MakeDevelopmentLeader(), Is.True);
                Assert.That(command.DevelopmentExplorationRange, Is.EqualTo(baseSight).Within(.001));
                Assert.That(command.ActiveEncounter, Is.Null);

                DevelopmentRosterMember Add(string role)
                {
                    Assert.That(panel.Roster.Add(role), Is.EqualTo(FormationIssue.None));
                    return panel.Roster.Selected;
                }

                SquadUnit Unit(DevelopmentRosterMember state) =>
                    command.DevelopmentTrainingUnits.Single(unit => unit.DeploymentMember.Id == state.Member.Id);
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
