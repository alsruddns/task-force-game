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
    public sealed class Map01DevelopmentScoutSupportTests
    {
        [UnityTest]
        public IEnumerator SharedMarkersAndScoutLeapRespectMapRulesResourcesAndRestore()
        {
            yield return SceneManager.LoadSceneAsync("Map01Floors");
            yield return null;
            var command = Object.FindFirstObjectByType<UnitCommand>();
            var normal = command.GetComponent<FormationPanel>();
            if (normal != null) Object.Destroy(normal);
            yield return null;

            var panel = command.OpenDevelopmentRoster();
            var folder = Path.Combine(Path.GetTempPath(), "tf-qa16-scout-" + Guid.NewGuid().ToString("N"));
            try
            {
                Assert.That(panel.Roster.Add(ClassSkills.Scout), Is.EqualTo(FormationIssue.None));
                var scout = panel.Roster.Selected;
                scout.Progression.AwardExperience(100000);
                for (int i = 0; i < 2; i++)
                {
                    Assert.That(scout.Invest(GrowthSkill.W), Is.EqualTo(InvestmentResult.Applied));
                    Assert.That(scout.Invest(GrowthSkill.R), Is.EqualTo(InvestmentResult.Applied));
                }
                Assert.That(panel.TryStartTraining(), Is.True);
                command.SelectDevelopmentMember(scout.Member);
                var unit = command.DevelopmentTrainingUnits.Single();
                var ground = Map01Probe.CampfirePad;
                var upstairs = ground + new Vector3(6, 5, 0);
                var weather = command.TrainingEnvironment.Weather.Snapshot;
                weather.options.fixedKind = WeatherKind.Clear;
                weather.options.fixedLevel = 0;
                Assert.That(command.TrainingEnvironment.Weather.TryRestore(weather), Is.True);

                WarpNear(ground);
                double mp = scout.Energy;
                Assert.That(command.ReadDevelopmentSkillInput(false, false, GrowthSkill.W), Is.True);
                Assert.That(command.ReadDevelopmentRangePreview(ground).Value.Distance, Is.EqualTo(1));
                Assert.That(command.ConfirmDevelopmentSupport(ground + Vector3.forward * 2), Is.False);
                Assert.That(command.CancelDevelopmentSupport(), Is.True);
                Assert.That(scout.Energy, Is.EqualTo(mp));
                Assert.That(command.BeginDevelopmentSupport(GrowthSkill.W), Is.True);
                Assert.That(command.ConfirmDevelopmentSupport(ground), Is.True);
                Assert.That(command.HasDevelopmentReveal(ground + Vector3.right * 400), Is.True);
                Assert.That(command.HasDevelopmentReveal(ground + Vector3.right * 401), Is.False);
                Assert.That(command.DevelopmentScoutMarkers(scout.Member.Id), Is.EqualTo((1, 130d)));
                Assert.That(scout.ReadSkill(GrowthSkill.W).Cooldown, Is.EqualTo(60));
                var firstId = command.DevelopmentReveals.Single().Id;

                Assert.That(command.BeginDevelopmentSupport(GrowthSkill.R), Is.True);
                Assert.That(command.ReadDevelopmentRangePreview(upstairs).Value.Distance, Is.EqualTo(60));
                Assert.That(command.ConfirmDevelopmentSupport(ground + Vector3.left * 61), Is.False);
                Assert.That(command.ConfirmDevelopmentSupport(ground + Vector3.up * 18), Is.False);
                Assert.That(command.CancelDevelopmentSupport(), Is.True);
                Assert.That(scout.Energy, Is.EqualTo(mp - 30));
                Assert.That(command.BeginDevelopmentSupport(GrowthSkill.R), Is.True);
                Assert.That(command.ConfirmDevelopmentSupport(upstairs), Is.True);
                Assert.That(unit.SightFloor, Is.EqualTo(2));
                Assert.That(scout.Energy, Is.EqualTo(mp - 70));
                Assert.That(scout.ReadSkill(GrowthSkill.R).Cooldown, Is.EqualTo(45));

                var store = new DevelopmentTrainingStore(folder);
                string file = panel.ExportTrainingCheckpoint(store);
                Assert.That(file, Is.Not.Null);
                command.EndDevelopmentTraining();
                Assert.That(panel.ImportTrainingCheckpoint(store, file), Is.True);
                scout = command.DevelopmentSkillMember;
                unit = command.DevelopmentTrainingUnits.Single();
                Assert.That(unit.SightFloor, Is.EqualTo(2));
                Assert.That(command.DevelopmentReveals.Single().Id, Is.EqualTo(firstId));
                Assert.That(command.DevelopmentScoutMarkers(scout.Member.Id), Is.EqualTo((1, 130d)));
                Assert.That(command.BeginDevelopmentSupport(GrowthSkill.R), Is.False);
                Assert.That(command.BeginDevelopmentSupport(GrowthSkill.W), Is.False);

                panel.Roster.Advance(45);
                Assert.That(command.BeginDevelopmentSupport(GrowthSkill.R), Is.True);
                Assert.That(command.ConfirmDevelopmentSupport(ground), Is.True);
                Assert.That(unit.SightFloor, Is.EqualTo(1));
                panel.Roster.Advance(15);
                Assert.That(command.BeginDevelopmentSupport(GrowthSkill.W), Is.True);
                Assert.That(command.ConfirmDevelopmentSupport(ground), Is.False, "Restored marker retains its footprint.");
                var second = ground + Vector3.forward * 3;
                WarpNear(second);
                Assert.That(command.ConfirmDevelopmentSupport(second), Is.True);
                Assert.That(command.DevelopmentScoutMarkers(scout.Member.Id).Active, Is.EqualTo(2));

                panel.Roster.Advance(60);
                Assert.That(scout.ReadSkill(GrowthSkill.W).Cooldown, Is.Zero);
                Assert.That(command.BeginDevelopmentSupport(GrowthSkill.W), Is.False);
                panel.Roster.Advance(10);
                Assert.That(command.DevelopmentReveals.Any(marker => marker.Id == firstId), Is.False);
                Assert.That(command.DevelopmentScoutMarkers(scout.Member.Id).Active, Is.EqualTo(1));
                WarpNear(ground);
                Assert.That(command.BeginDevelopmentSupport(GrowthSkill.W), Is.True);
                Assert.That(command.ConfirmDevelopmentSupport(ground), Is.True);
                Assert.That(command.ActiveEncounter, Is.Null);

                void WarpNear(Vector3 point)
                {
                    Assert.That(unit.Navigation.Agent.Warp(point + Vector3.back * .8f), Is.True);
                    Physics.SyncTransforms();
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
