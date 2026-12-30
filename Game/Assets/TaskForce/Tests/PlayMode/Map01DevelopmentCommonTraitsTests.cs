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
    public sealed class Map01DevelopmentCommonTraitsTests
    {
        [UnityTest]
        public IEnumerator ExplicitTraitsKeepSeparateSlotsAndResourceStateThroughFileResume()
        {
            yield return SceneManager.LoadSceneAsync("Map01");
            yield return null;
            var command = Object.FindFirstObjectByType<UnitCommand>();
            var normal = command.GetComponent<FormationPanel>();
            if (normal != null) Object.Destroy(normal);
            yield return null;

            var panel = command.OpenDevelopmentRoster();
            var folder = Path.Combine(Path.GetTempPath(), "tf-qa16-traits-" + Guid.NewGuid().ToString("N"));
            try
            {
                Assert.That(panel.Roster.Add(ClassSkills.Rifleman), Is.EqualTo(FormationIssue.None));
                var rifle = panel.Roster.Selected;
                Assert.That(panel.Roster.Add(DevelopmentRoleCatalog.LogisticsRoleId), Is.EqualTo(FormationIssue.None));
                var other = panel.Roster.Selected;
                Assert.That(other.DevelopmentTraitAt(0), Is.EqualTo(CommonTrait.None));
                Assert.That(panel.Roster.SetDevelopmentTrait(rifle, 0, CommonTrait.Escape), Is.True);
                Assert.That(panel.Roster.SetDevelopmentTrait(rifle, 1, CommonTrait.Escape), Is.False);
                Assert.That(panel.Roster.SetDevelopmentTrait(rifle, 2, CommonTrait.SurvivalInstinct), Is.False);
                Assert.That(panel.Roster.SetDevelopmentTrait(rifle, 0, CommonTrait.QuickHands), Is.False);
                Assert.That(panel.Roster.SetDevelopmentTrait(rifle, 0, CommonTrait.SurvivalInstinct), Is.True);
                Assert.That(panel.Roster.SetDevelopmentTrait(rifle, 0, CommonTrait.None), Is.True);
                Assert.That(panel.Roster.SetDevelopmentTrait(rifle, 0, CommonTrait.Escape), Is.True);
                Assert.That(panel.Roster.SetDevelopmentTrait(rifle, 1, CommonTrait.SurvivalInstinct), Is.True);
                rifle.Progression.AwardExperience(100000);
                for (int rank = 0; rank < 3; rank++)
                    Assert.That(rifle.Invest(GrowthSkill.Training), Is.EqualTo(InvestmentResult.Applied));

                Assert.That(panel.TryStartTraining(), Is.True);
                command.SelectDevelopmentMember(rifle.Member);
                var weather = command.TrainingEnvironment.Weather.Snapshot;
                weather.options.fixedKind = WeatherKind.Clear;
                weather.options.fixedLevel = 0;
                Assert.That(command.TrainingEnvironment.Weather.TryRestore(weather), Is.True);
                Assert.That(panel.Roster.SetDevelopmentTrait(rifle, 0, CommonTrait.None), Is.False);
                var unit = command.DevelopmentTrainingUnits.Single(row => row.DeploymentMember.Id == rifle.Member.Id);
                Assert.That(rifle.StaminaCapacity, Is.EqualTo(other.StaminaCapacity + 20));
                unit.Navigation.RestoreMovementState(new SquadMemberCheckpoint { stamina = 10 }, 0);
                Assert.That(rifle.ExerciseRecovery(), Is.True);
                Assert.That(rifle.ExerciseRecovery(), Is.True);
                Assert.That(rifle.Stamina, Is.EqualTo(10));
                Assert.That(rifle.ExerciseRecovery(), Is.True);
                Assert.That(rifle.Stamina, Is.EqualTo(rifle.StaminaCapacity));
                Assert.That(rifle.DevelopmentTraitCooldown(CommonTrait.Escape), Is.EqualTo(120));

                Assert.That(command.ApplyDevelopmentInjury(Injury.Infection), Is.False);
                Assert.That(rifle.DevelopmentInjuryRemaining(Injury.Infection), Is.Zero);
                Assert.That(rifle.DevelopmentTraitCooldown(CommonTrait.SurvivalInstinct), Is.EqualTo(90));
                Assert.That(other.TryApplyDevelopmentInjury(Injury.Infection), Is.True);
                Assert.That(other.DevelopmentTraitCooldown(CommonTrait.SurvivalInstinct), Is.Zero);

                panel.Roster.Advance(1);
                var store = new DevelopmentTrainingStore(folder);
                string file = panel.ExportTrainingCheckpoint(store);
                Assert.That(file, Is.Not.Null);
                command.EndDevelopmentTraining();
                Assert.That(panel.ImportTrainingCheckpoint(store, file), Is.True);
                rifle = command.DevelopmentSkillMember;
                Assert.That(rifle.DevelopmentTraitAt(0), Is.EqualTo(CommonTrait.Escape));
                Assert.That(rifle.DevelopmentTraitAt(1), Is.EqualTo(CommonTrait.SurvivalInstinct));
                Assert.That(rifle.DevelopmentTraitCooldown(CommonTrait.Escape), Is.EqualTo(119));
                Assert.That(rifle.DevelopmentTraitCooldown(CommonTrait.SurvivalInstinct), Is.EqualTo(89));
                Assert.That(command.ApplyDevelopmentInjury(Injury.Bleeding), Is.True);
                Assert.That(rifle.DevelopmentInjuryRemaining(Injury.Bleeding), Is.GreaterThan(0));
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
