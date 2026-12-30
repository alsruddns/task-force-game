using System;
using System.Collections;
using System.IO;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using Object = UnityEngine.Object;

namespace TaskForce.Rts.Tests
{
    public sealed class Map01DevelopmentBarricadeTests
    {
        [UnityTest]
        public IEnumerator EngineerPlacementPreservesWorkChargeAndOwnedBarrierAcrossTrainingCheckpoints()
        {
            yield return SceneManager.LoadSceneAsync("Map01Floors");
            yield return null;
            var command = Object.FindFirstObjectByType<UnitCommand>();
            var normal = command.GetComponent<FormationPanel>();
            if (normal != null) Object.Destroy(normal);
            yield return null;

            var panel = command.OpenDevelopmentRoster();
            var folder = Path.Combine(Path.GetTempPath(), "tf-qa16-barricade-" + Guid.NewGuid().ToString("N"));
            try
            {
                Assert.That(panel.Roster.Add(ClassSkills.Engineer), Is.EqualTo(FormationIssue.None));
                var member = panel.Roster.Selected;
                member.Progression.AwardExperience(100000);
                for (int i = 0; i < 4; i++)
                    Assert.That(member.Invest(GrowthSkill.Q), Is.EqualTo(InvestmentResult.Applied));
                Assert.That(panel.TryStartTraining(), Is.True);
                command.SelectDevelopmentMember(member.Member);
                var unit = command.DevelopmentTrainingUnits.Single();
                var pad = Map01Probe.CampfirePad;
                var weather = command.TrainingEnvironment.Weather.Snapshot;
                weather.options.fixedKind = WeatherKind.Clear;
                weather.options.fixedLevel = 0;
                Assert.That(command.TrainingEnvironment.Weather.TryRestore(weather), Is.True);

                Warp(pad + Vector3.back * .95f);
                Assert.That(command.ReadDevelopmentSkillInput(false, false, GrowthSkill.Q), Is.True);
                Assert.That(command.DevelopmentInstallationAiming, Is.True);
                Assert.That(command.ReadDevelopmentRangePreview().Value.Distance, Is.EqualTo(1));
                Assert.That(command.ConfirmDevelopmentInstallation(pad + Vector3.forward * 2), Is.False);
                Assert.That(command.ConfirmDevelopmentInstallation(pad), Is.True);
                Advance(1);
                Assert.That(command.DevelopmentInstallations, Is.Empty);
                Assert.That(command.CancelDevelopmentInstallation(), Is.True);
                Assert.That(member.Energy, Is.EqualTo(member.MaximumEnergy));
                Assert.That(member.ReadDevelopmentBarricadeCharges().Value.Count, Is.EqualTo(1));

                Begin(pad);
                Advance(1);
                command.SetDevelopmentTrainingPaused(true);
                Assert.That(panel.SaveSessionCheckpoint(), Is.True);
                Assert.That(panel.LoadSessionCheckpoint(), Is.True);
                Rebind();
                Assert.That(command.DevelopmentInstallationProgress.Value.Remaining, Is.EqualTo(.5).Within(.001));
                command.SetDevelopmentTrainingPaused(false);
                Advance(.5);
                var first = command.DevelopmentInstallations.Single();
                var firstId = first.EntityId;
                Assert.That(first.Owner, Is.SameAs(unit));
                Assert.That(first.Health, Is.EqualTo(1250));
                Assert.That(first.GetComponent<NavMeshObstacle>().carving, Is.True);
                Assert.That(command.BeginDevelopmentInstallationRecovery(first), Is.False);
                Assert.That(member.Energy, Is.EqualTo(member.MaximumEnergy - 40).Within(.001));
                Assert.That(member.ReadDevelopmentBarricadeCharges().Value, Is.EqualTo((0, 1, 15d)));
                Assert.That(command.AimDevelopmentBarricade(), Is.False);

                var store = new DevelopmentTrainingStore(folder);
                string file = panel.ExportTrainingCheckpoint(store);
                Assert.That(file, Is.Not.Null);
                command.EndDevelopmentTraining();
                Assert.That(panel.ImportTrainingCheckpoint(store, file), Is.True);
                Rebind();
                Assert.That(command.DevelopmentInstallations.Single().EntityId, Is.EqualTo(firstId));
                Assert.That(command.DevelopmentInstallations.Single().Owner, Is.SameAs(unit));
                Assert.That(member.ReadDevelopmentBarricadeCharges().Value, Is.EqualTo((0, 1, 15d)));
                Advance(14.9);
                Assert.That(command.AimDevelopmentBarricade(), Is.False);
                Advance(.2);
                Assert.That(command.AimDevelopmentBarricade(), Is.True);
                Assert.That(command.ConfirmDevelopmentInstallation(pad), Is.False);
                Assert.That(command.CancelDevelopmentInstallation(), Is.True);

                Begin(pad + Vector3.forward * 3);
                Advance(1.5);
                Advance(15);
                Begin(pad + Vector3.back * 3);
                Advance(1.5);
                Advance(15);
                Assert.That(command.DevelopmentBarricadesOwned(member.Member.Id), Is.EqualTo(3));
                Assert.That(command.AimDevelopmentBarricade(), Is.False);
                command.DevelopmentInstallations[0].Remove();
                Assert.That(command.DevelopmentBarricadesOwned(member.Member.Id), Is.EqualTo(2));
                Assert.That(command.AimDevelopmentBarricade(), Is.True);
                Assert.That(command.ActiveEncounter, Is.Null);

                void Rebind()
                {
                    unit = command.DevelopmentTrainingUnits.Single();
                    member = command.DevelopmentSkillMember;
                }

                void Warp(Vector3 point)
                {
                    Assert.That(unit.Navigation.Agent.Warp(point), Is.True);
                    Physics.SyncTransforms();
                }

                void Begin(Vector3 point)
                {
                    Warp(point + Vector3.back * .95f);
                    Assert.That(command.AimDevelopmentBarricade(), Is.True);
                    Assert.That(command.ConfirmDevelopmentInstallation(point), Is.True, point.ToString());
                }

                void Advance(double seconds)
                {
                    panel.Roster.Advance(seconds);
                    command.AdvanceDevelopmentInstallations();
                }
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
