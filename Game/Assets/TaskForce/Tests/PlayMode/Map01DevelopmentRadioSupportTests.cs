using System.Collections;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace TaskForce.Rts.Tests
{
    public sealed class Map01DevelopmentRadioSupportTests
    {
        [UnityTest]
        public IEnumerator NetworkReducesMixedTeamCooldownAndSafeSupplyResumesOnce()
        {
            yield return SceneManager.LoadSceneAsync("Map01");
            yield return null;
            var command = Object.FindFirstObjectByType<UnitCommand>();
            var normal = command.GetComponent<FormationPanel>();
            if (normal != null) Object.Destroy(normal);
            yield return null;

            var panel = command.OpenDevelopmentRoster();
            try
            {
                var radio = Add(panel, ClassSkills.Radio);
                var pyro = Add(panel, "pyro-specialist");
                Train(radio, GrowthSkill.W);
                for (int rank = 0; rank < 4; rank++) Train(radio, GrowthSkill.Training);
                Train(pyro, GrowthSkill.W);
                Assert.That(panel.TryStartTraining(), Is.True);
                var radioUnit = command.DevelopmentTrainingUnits.Single(unit => unit.DeploymentMember == radio.Member);
                var pyroUnit = command.DevelopmentTrainingUnits.Single(unit => unit.DeploymentMember == pyro.Member);
                Vector3 pad = Map01Probe.CampfirePad;
                Assert.That(Map01Probe.InstallationResumeFixture.WarpForPlacement(radioUnit, pad, Vector3.back), Is.True);
                Assert.That(pyroUnit.Navigation.TrySpawnPosition(pad + Vector3.right * 4, 1, out var nearby), Is.True);
                Assert.That(pyroUnit.Navigation.Agent.Warp(nearby), Is.True);
                var weather = command.TrainingEnvironment.Weather.Snapshot;
                weather.options.fixedKind = WeatherKind.Clear;
                weather.options.fixedLevel = 0;
                Assert.That(command.TrainingEnvironment.Weather.TryRestore(weather), Is.True);
                command.SelectDevelopmentMember(radio.Member);
                double energy = radio.Energy;

                Assert.That(command.BeginDevelopmentSupport(GrowthSkill.W), Is.True);
                Assert.That(command.ConfirmDevelopmentSupport(pad), Is.True);
                Assert.That(radio.RadioPreparationRemaining, Is.EqualTo(1.5));
                Assert.That(command.CancelDevelopmentSupport(), Is.True);
                Assert.That(radio.Energy, Is.EqualTo(energy));
                Assert.That(command.BeginDevelopmentSupport(GrowthSkill.W), Is.True);
                Assert.That(command.ConfirmDevelopmentSupport(pad), Is.True);
                panel.Roster.Advance(1.25);
                command.AdvanceDevelopmentRadio();
                Assert.That(command.DevelopmentRadioReductionAt(nearby), Is.Zero);
                panel.Roster.Advance(.25);
                command.AdvanceDevelopmentRadio();
                Assert.That(radio.Energy, Is.EqualTo(energy - 30).Within(.001));
                Assert.That(radio.ReadSkill(GrowthSkill.W).Cooldown, Is.EqualTo(60).Within(.001));
                Assert.That(command.DevelopmentRadioReductionAt(pad + Vector3.right * 60), Is.EqualTo(.1f));
                Assert.That(command.DevelopmentRadioReductionAt(pad + Vector3.right * 61), Is.Zero);
                Assert.That(pyro.UseSkill(GrowthSkill.W), Is.EqualTo(SkillResult.Applied));
                Assert.That(pyro.ReadSkill(GrowthSkill.W).Cooldown, Is.EqualTo(81).Within(.001));

                Assert.That(command.BeginDevelopmentSupply(GrowthSkill.Training), Is.True);
                Assert.That(command.ConfirmDevelopmentSupply(pad), Is.True);
                Assert.That(command.CancelDevelopmentSupply(), Is.True);
                Assert.That(command.DevelopmentSupplies, Is.Empty);
                Assert.That(command.BeginDevelopmentSupply(GrowthSkill.Training), Is.True);
                Assert.That(command.ConfirmDevelopmentSupply(pad), Is.True);
                Assert.That(radio.RadioPreparationRemaining, Is.EqualTo(5));
                Assert.That(panel.SaveSessionCheckpoint(), Is.True);
                panel.Roster.Advance(2);
                command.AdvanceDevelopmentRadio();
                Assert.That(command.DevelopmentSupplies, Is.Empty);
                Assert.That(panel.LoadSessionCheckpoint(), Is.True);
                radio = command.DevelopmentSkillMember;
                Assert.That(radio.RadioPreparationRemaining, Is.EqualTo(5));
                Assert.That(radio.ActiveRadioNetwork?.Remaining, Is.EqualTo(30));
                Assert.That(command.DevelopmentRadioReductionAt(nearby), Is.EqualTo(.1f));

                double before = radio.Energy;
                panel.Roster.Advance(5);
                command.AdvanceDevelopmentRadio();
                command.AdvanceDevelopmentRadio();
                Assert.That(command.DevelopmentSupplies.Count, Is.EqualTo(2));
                Assert.That(command.DevelopmentSupplies.Select(crate => crate.MarkerItem.Definition.Id),
                    Is.EquivalentTo(new[] { "treatment", "infection-cure" }));
                Assert.That(command.DevelopmentSupplies.All(crate => crate.ItemCount == 2), Is.True);
                Assert.That(radio.Energy, Is.EqualTo(before + 5 - 50).Within(.001));
                Assert.That(radio.ReadSkill(GrowthSkill.Training).Cooldown, Is.EqualTo(108).Within(.001));

                panel.Roster.Advance(25);
                Assert.That(command.DevelopmentRadioReductionAt(nearby), Is.Zero);
                Assert.That(radio.ReadSkill(GrowthSkill.Training).Cooldown, Is.EqualTo(83).Within(.001));
                Assert.That(command.ActiveEncounter, Is.Null);
            }
            finally
            {
                Object.Destroy(panel);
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
