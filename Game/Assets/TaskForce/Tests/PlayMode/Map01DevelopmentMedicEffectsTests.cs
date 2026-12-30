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
    public sealed class Map01DevelopmentMedicEffectsTests
    {
        [UnityTest]
        public IEnumerator MixedTrainingMedicEffectsApplyAndRestoreWithoutStackingTheSameEffect()
        {
            yield return SceneManager.LoadSceneAsync("Map01");
            yield return null;
            var command = Object.FindFirstObjectByType<UnitCommand>();
            var normal = command.GetComponent<FormationPanel>();
            if (normal != null) Object.Destroy(normal);
            yield return null;

            string folder = Path.Combine(Path.GetTempPath(), "tf-qa16-medic-" + Guid.NewGuid().ToString("N"));
            var store = new DevelopmentTrainingStore(folder);
            var panel = command.OpenDevelopmentRoster();
            try
            {
                var medic = Add(panel, ClassSkills.Medic);
                var otherMedic = Add(panel, ClassSkills.Medic);
                var bio = Add(panel, "bio-enhanced-operative");
                Train(medic, GrowthSkill.W);
                Train(medic, GrowthSkill.W);
                Train(medic, GrowthSkill.E);
                Train(medic, GrowthSkill.E);
                Train(otherMedic, GrowthSkill.W);
                Train(otherMedic, GrowthSkill.E);
                Train(bio, GrowthSkill.W);
                Assert.That(panel.TryStartTraining(), Is.True);
                var weather = command.TrainingEnvironment.Weather.Snapshot;
                weather.options.fixedKind = WeatherKind.Clear;
                weather.options.fixedLevel = 0;
                Assert.That(command.TrainingEnvironment.Weather.TryRestore(weather), Is.True);

                SquadUnit Unit(DevelopmentRosterMember member) => command.DevelopmentTrainingUnits
                    .Single(unit => unit.DeploymentMember.Id == member.Member.Id);
                Vector3 position = Unit(medic).transform.position;
                Assert.That(Unit(otherMedic).Navigation.Agent.Warp(position), Is.True);
                var bioUnit = Unit(bio);
                Assert.That(bioUnit.Navigation.TrySpawnPosition(position + Vector3.forward * 5, 1, out var distant), Is.True);
                Assert.That(bioUnit.Navigation.Agent.Warp(distant), Is.True);
                bio.ApplyWeatherExposure(250, 0);
                Assert.That(bio.TryApplyDevelopmentInjury(Injury.Infection), Is.True);
                Assert.That(bio.TryApplyDevelopmentInjury(Injury.Bleeding), Is.True);
                Train(bio, GrowthSkill.Q);

                double energy = medic.Energy;
                float baseMove = bio.Move;
                int bioId = bio.Member.Id;
                command.SelectDevelopmentMember(medic.Member);
                Assert.That(command.BeginDevelopmentSupport(GrowthSkill.W), Is.True);
                Assert.That(command.ConfirmDevelopmentMedicSupport(bioId), Is.EqualTo(SkillResult.InvalidTarget));
                Assert.That(command.CancelDevelopmentSupport(), Is.True);
                Assert.That(medic.Energy, Is.EqualTo(energy));
                Assert.That(bioUnit.Navigation.Agent.Warp(position), Is.True);
                Assert.That(command.BeginDevelopmentSupport(GrowthSkill.W), Is.True);
                Assert.That(command.ConfirmDevelopmentMedicSupport(bioId), Is.EqualTo(SkillResult.Applied));
                Assert.That(bio.DevelopmentInjuryRemaining(Injury.Infection), Is.Zero);
                Assert.That(bio.DevelopmentInjuryRemaining(Injury.Bleeding), Is.GreaterThan(0));
                Assert.That(bio.ImmuneToGameInfection, Is.True);
                Assert.That(bio.DevelopmentMedicRecovery, Is.EqualTo((3, 70d)));
                Assert.That(bio.ReadSkill(GrowthSkill.W).Block, Is.EqualTo(SkillResult.Blocked));
                Assert.That(medic.ReadSkill(GrowthSkill.W).Cooldown, Is.EqualTo(25));

                Assert.That(command.BeginDevelopmentSupport(GrowthSkill.E), Is.True);
                Assert.That(command.ConfirmDevelopmentMedicSupport(bioId), Is.EqualTo(SkillResult.Applied));
                Assert.That(medic.Energy, Is.EqualTo(energy - 100));
                Assert.That(medic.ReadSkill(GrowthSkill.E).Cooldown, Is.EqualTo(45));
                Assert.That(bio.Move, Is.EqualTo(baseMove + .1f).Within(.001));
                command.SelectDevelopmentMember(otherMedic.Member);
                double otherEnergy = otherMedic.Energy;
                Assert.That(command.BeginDevelopmentSupport(GrowthSkill.E), Is.True);
                Assert.That(command.ConfirmDevelopmentMedicSupport(bioId), Is.EqualTo(SkillResult.NoBenefit));
                Assert.That(otherMedic.Energy, Is.EqualTo(otherEnergy));
                Assert.That(command.CancelDevelopmentSupport(), Is.True);
                Assert.That(command.BeginDevelopmentSupport(GrowthSkill.W), Is.True);
                Assert.That(command.ConfirmDevelopmentMedicSupport(bioId), Is.EqualTo(SkillResult.Applied));
                Assert.That(bio.DevelopmentMedicRecovery.Rate, Is.EqualTo(3));

                double health = bio.Health;
                double bleedingRemaining = bio.DevelopmentInjuryRemaining(Injury.Bleeding);
                panel.Roster.Advance(1);
                Assert.That(bio.Health, Is.GreaterThan(health));
                Assert.That(bio.DevelopmentInjuryRemaining(Injury.Bleeding), Is.LessThan(bleedingRemaining));
                command.SetDevelopmentTrainingPaused(true);
                Assert.That(panel.SaveSessionCheckpoint(), Is.True);
                string file = panel.ExportTrainingCheckpoint(store);
                Assert.That(file, Is.Not.Null);
                Assert.That(panel.LoadSessionCheckpoint(), Is.True);
                AssertRestored();
                command.EndDevelopmentTraining();
                Assert.That(panel.ImportTrainingCheckpoint(store, file), Is.True);
                var restoredBio = AssertRestored();

                command.SetDevelopmentTrainingPaused(false);
                panel.Roster.Advance(6);
                Assert.That(restoredBio.DevelopmentMedicMovement.Remaining, Is.Zero);
                Assert.That(restoredBio.Move, Is.EqualTo(baseMove).Within(.001));
                Assert.That(restoredBio.DevelopmentMedicRecovery, Is.EqualTo((3, 63d)));
                panel.Roster.Advance(63);
                Assert.That(restoredBio.DevelopmentMedicRecovery.Rate, Is.Zero);
                Assert.That(command.ActiveEncounter, Is.Null);

                DevelopmentRosterMember AssertRestored()
                {
                    Assert.That(command.DevelopmentTrainingPaused, Is.True);
                    var restored = panel.Roster.StateFor(Unit(bio).DeploymentMember);
                    var restoredMedic = panel.Roster.StateFor(Unit(medic).DeploymentMember);
                    Assert.That(restored.DevelopmentMedicRecovery, Is.EqualTo((3, 69d)));
                    Assert.That(restored.DevelopmentMedicMovement, Is.EqualTo((.1f, 6d)));
                    Assert.That(restoredMedic.ReadSkill(GrowthSkill.W).Cooldown, Is.EqualTo(24));
                    Assert.That(restoredMedic.ReadSkill(GrowthSkill.E).Cooldown, Is.EqualTo(44));
                    return restored;
                }
            }
            finally
            {
                Object.Destroy(panel);
                if (Directory.Exists(folder))
                {
                    foreach (string path in Directory.GetFiles(folder, "*.qa16")) File.Delete(path);
                    Directory.Delete(folder);
                }
            }
            yield return null;
        }

        private static DevelopmentRosterMember Add(DevelopmentRosterPanel panel, string role)
        {
            Assert.That(panel.Roster.Add(role), Is.EqualTo(FormationIssue.None));
            var member = panel.Roster.Selected;
            member.Progression.AwardExperience(3000);
            return member;
        }

        private static void Train(DevelopmentRosterMember member, GrowthSkill slot) =>
            Assert.That(member.Invest(slot), Is.EqualTo(InvestmentResult.Applied));
    }
}
