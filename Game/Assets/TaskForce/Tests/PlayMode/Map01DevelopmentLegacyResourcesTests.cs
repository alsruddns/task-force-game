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
    public sealed class Map01DevelopmentLegacyResourcesTests
    {
        [UnityTest]
        public IEnumerator LegacySquadUsesMovementNaturalRecoveryAndIndependentSelfAid()
        {
            yield return SceneManager.LoadSceneAsync("Map01");
            yield return null;
            var command = Object.FindFirstObjectByType<UnitCommand>();
            var normal = command.GetComponent<FormationPanel>();
            if (normal != null) Object.Destroy(normal);
            yield return null;

            var panel = command.OpenDevelopmentRoster();
            var folder = Path.Combine(Path.GetTempPath(), "tf-qa16-legacy-resource-" + Guid.NewGuid().ToString("N"));
            try
            {
                var rifle = Add(ClassSkills.Rifleman);
                var radio = Add(ClassSkills.Radio);
                var riot = Add(ClassSkills.Riot);
                var engineer = Add(ClassSkills.Engineer);
                var scout = Add(ClassSkills.Scout);
                Train(rifle, GrowthSkill.E, 2);
                Train(radio, GrowthSkill.Training, 4);
                Train(riot, GrowthSkill.Training, 3);
                Train(engineer, GrowthSkill.Training, 1);
                Train(scout, GrowthSkill.Training, 1);

                Assert.That(panel.TryStartTraining(), Is.True);
                var weather = command.TrainingEnvironment.Weather.Snapshot;
                weather.options.fixedKind = WeatherKind.Clear;
                weather.options.fixedLevel = 0;
                Assert.That(command.TrainingEnvironment.Weather.TryRestore(weather), Is.True);
                command.SelectDevelopmentMember(rifle.Member);
                Assert.That(rifle.HealthRecovery, Is.EqualTo(.5));
                Assert.That(rifle.EnergyRecovery, Is.EqualTo(.5));
                Assert.That(radio.EnergyRecovery, Is.EqualTo(1));
                Assert.That(riot.MaximumHealth, Is.EqualTo(330));
                Assert.That(riot.MaximumEnergy, Is.EqualTo(200));
                Assert.That(riot.Move, Is.EqualTo(3.2f).Within(.001));
                Assert.That(riot.StaminaCapacity, Is.EqualTo(engineer.StaminaCapacity + 20));
                Assert.That(scout.ReadSkill(GrowthSkill.Training, selfAid: true).Block, Is.EqualTo(SkillResult.NoBenefit));
                Assert.That(radio.ReadSkill(GrowthSkill.Training).Action, Is.EqualTo(DevelopmentAction.RadioSupply));
                Assert.That(engineer.ReadSkill(GrowthSkill.Training).Action, Is.EqualTo(DevelopmentAction.SelfAid));

                Assert.That(rifle.ExerciseRecovery(), Is.True);
                Assert.That(command.ReadDevelopmentSkillInput(false, false, GrowthSkill.E), Is.True);
                Assert.That(rifle.Energy, Is.EqualTo(110));
                Assert.That(rifle.Move, Is.EqualTo(3.1f).Within(.001));
                Assert.That(command.DevelopmentTrainingUnits[0].Navigation.WalkSpeed,
                    Is.EqualTo(rifle.Move * Map01Layout.MetersPerSecondPerStat).Within(.001));
                Assert.That(rifle.ReadSkill(GrowthSkill.E).Cooldown, Is.EqualTo(45));

                Assert.That(radio.ExerciseRecovery(), Is.True);
                Assert.That(radio.TryApplyDevelopmentInjury(Injury.Bleeding), Is.True);
                Assert.That(radio.TryApplyDevelopmentInjury(Injury.Infection), Is.True);
                Assert.That(radio.UseSkill(GrowthSkill.Training, selfAid: true), Is.EqualTo(SkillResult.Applied));
                Assert.That(radio.Health, Is.EqualTo(205));
                Assert.That(radio.Energy, Is.EqualTo(260));
                Assert.That(radio.DevelopmentInjuryRemaining(Injury.Bleeding), Is.Zero);
                Assert.That(radio.DevelopmentInjuryRemaining(Injury.Infection), Is.GreaterThan(0));
                Assert.That(radio.ReadSkill(GrowthSkill.Training, selfAid: true).Cooldown, Is.EqualTo(30));
                Assert.That(radio.ReadSkill(GrowthSkill.Training).Cooldown, Is.Zero);
                Assert.That(riot.ExerciseRecovery(), Is.True);
                Assert.That(riot.UseSkill(GrowthSkill.Training), Is.EqualTo(SkillResult.Applied));
                Assert.That(riot.Health, Is.EqualTo(255));

                panel.Roster.Advance(1);
                Assert.That(rifle.Health, Is.EqualTo(200.5));
                Assert.That(rifle.Energy, Is.EqualTo(110.5));
                Assert.That(radio.Energy, Is.EqualTo(261));
                command.SetDevelopmentTrainingPaused(true);
                Assert.That(panel.SaveSessionCheckpoint(), Is.True);
                Assert.That(panel.LoadSessionCheckpoint(), Is.True);
                AssertRestored();

                var store = new DevelopmentTrainingStore(folder);
                string file = panel.ExportTrainingCheckpoint(store);
                Assert.That(file, Is.Not.Null);
                command.EndDevelopmentTraining();
                Assert.That(panel.ImportTrainingCheckpoint(store, file), Is.True);
                AssertRestored();
                command.SetDevelopmentTrainingPaused(false);
                panel.Roster.Advance(6);
                Assert.That(rifle.Move, Is.EqualTo(3f).Within(.001));
                Assert.That(rifle.ReadSkill(GrowthSkill.E).Cooldown, Is.EqualTo(38));
                Assert.That(radio.ReadSkill(GrowthSkill.Training, selfAid: true).Cooldown, Is.EqualTo(23));
                panel.Roster.Advance(38);
                Assert.That(rifle.ReadSkill(GrowthSkill.E).Block, Is.EqualTo(SkillResult.None));
                Assert.That(radio.ReadSkill(GrowthSkill.Training, selfAid: true).Block, Is.EqualTo(SkillResult.None));

                DevelopmentRosterMember Add(string role)
                {
                    Assert.That(panel.Roster.Add(role), Is.EqualTo(FormationIssue.None));
                    var state = panel.Roster.Selected;
                    state.Progression.AwardExperience(100000);
                    return state;
                }

                void AssertRestored()
                {
                    rifle = command.DevelopmentSkillMember;
                    var radioUnit = command.DevelopmentTrainingUnits.Single(unit => unit.DeploymentMember.RoleId == ClassSkills.Radio);
                    radio = panel.Roster.StateFor(radioUnit.DeploymentMember);
                    Assert.That(rifle.Move, Is.EqualTo(3.1f).Within(.001));
                    Assert.That(rifle.DevelopmentMedicMovement.Remaining, Is.EqualTo(6));
                    Assert.That(rifle.Energy, Is.EqualTo(110.5));
                    Assert.That(radio.Energy, Is.EqualTo(261));
                    Assert.That(radio.ReadSkill(GrowthSkill.Training, selfAid: true).Cooldown, Is.EqualTo(29));
                }
            }
            finally
            {
                command.EndDevelopmentTraining();
                Object.Destroy(panel);
                if (Directory.Exists(folder)) Directory.Delete(folder, true);
            }
        }

        private static void Train(DevelopmentRosterMember member, GrowthSkill slot, int ranks)
        {
            for (int rank = 0; rank < ranks; rank++)
                Assert.That(member.Invest(slot), Is.EqualTo(InvestmentResult.Applied));
        }
    }
}
