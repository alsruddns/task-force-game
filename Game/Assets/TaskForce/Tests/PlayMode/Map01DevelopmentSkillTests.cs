using System.Collections;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace TaskForce.Rts.Tests
{
    public sealed class Map01DevelopmentSkillTests
    {
        [UnityTest]
        public IEnumerator TrainingSkillCommandsUseExistingStateAndConsumeInvestmentInputOnce()
        {
            yield return SceneManager.LoadSceneAsync("Map01");
            yield return null;
            var command = Object.FindFirstObjectByType<UnitCommand>();
            var normal = command.GetComponent<FormationPanel>();
            if (normal != null) Object.Destroy(normal);
            yield return null;

            var panel = command.OpenDevelopmentRoster();
            var pyro = Add(panel, "pyro-specialist");
            var bio = Add(panel, "bio-enhanced-operative");
            var energy = Add(panel, "advanced-weapons-specialist");
            var infiltration = Add(panel, "infiltration-specialist");
            var marksman = Add(panel, "designated-marksman");
            Train(pyro, GrowthSkill.E);
            Train(bio, GrowthSkill.Q, GrowthSkill.W, GrowthSkill.E);
            Train(energy, GrowthSkill.W);
            Train(infiltration, GrowthSkill.Q, GrowthSkill.Training, GrowthSkill.Training);
            Train(marksman, GrowthSkill.E);
            Assert.That(panel.TryStartTraining(), Is.True);
            command.SelectDevelopmentMember(pyro.Member);
            Assert.That(pyro.Progression.SkillPoints, Is.Zero);
            pyro.Progression.AwardExperience(100);
            Assert.That(pyro.Progression.SkillPoints, Is.EqualTo(1));
            double pyroMp = pyro.Energy;
            Press(command, GrowthSkill.W, investment: true);
            Assert.That(panel.InvestmentOpen, Is.True);
            Assert.That(pyro.Progression.SkillRank(GrowthSkill.W), Is.Zero);
            yield return null;

            Press(command, GrowthSkill.W);
            Press(command, GrowthSkill.W);
            Assert.That(panel.InvestmentOpen, Is.False);
            Assert.That(pyro.Progression.SkillRank(GrowthSkill.W), Is.EqualTo(1));
            Assert.That(pyro.Energy, Is.EqualTo(pyroMp));
            yield return null;

            Press(command, GrowthSkill.W);
            Assert.That(pyro.Shield, Is.EqualTo(500));
            Assert.That(pyro.Energy, Is.EqualTo(pyroMp - 90).Within(.03));
            Assert.That(pyro.ReadSkill(GrowthSkill.W).Block, Is.EqualTo(SkillResult.Cooldown));
            yield return null;
            Press(command, GrowthSkill.E);
            Assert.That(pyro.Move, Is.EqualTo(2.95f).Within(.001));
            Assert.That(pyro.ReadSkill(GrowthSkill.R).Block, Is.EqualTo(SkillResult.Unsupported));

            command.SelectDevelopmentMember(bio.Member);
            Assert.That(bio.ReadSkill(GrowthSkill.W).Block, Is.EqualTo(SkillResult.NoBenefit));
            Assert.That(bio.ImmuneToGameInfection, Is.True);
            Assert.That(bio.HealthRecovery, Is.EqualTo(1));
            Assert.That(bio.ExerciseRecovery(), Is.True);
            yield return null;
            Press(command, GrowthSkill.W);
            Assert.That(bio.ReadSkill(GrowthSkill.W).Active, Is.True);
            yield return null;
            Press(command, GrowthSkill.E);
            Assert.That(bio.Move, Is.EqualTo(1.55f).Within(.001));

            command.SelectDevelopmentMember(energy.Member);
            double energyStart = energy.Energy;
            yield return null;
            Press(command, GrowthSkill.W);
            Assert.That(energy.ReadSkill(GrowthSkill.W).Active, Is.True);
            panel.Roster.Advance(4);
            Assert.That(energy.Energy, Is.EqualTo(energyStart - 2).Within(.03));
            Assert.That(bio.Health, Is.EqualTo(bio.MaximumHealth));
            Assert.That(pyro.Shield, Is.EqualTo(500));

            command.SelectDevelopmentMember(infiltration.Member);
            yield return null;
            Press(command, GrowthSkill.Training);
            Assert.That(infiltration.Concealed, Is.True);
            Assert.That(infiltration.Move, Is.EqualTo(3.25f).Within(.001));

            command.SelectDevelopmentMember(marksman.Member);
            yield return null;
            Press(command, GrowthSkill.E);
            Assert.That(marksman.FocusRange, Is.EqualTo(50));
            Assert.That(marksman.FocusActionRate, Is.EqualTo(.10).Within(.001));
            panel.Roster.Advance(16);
            Assert.That(marksman.FocusRange, Is.Zero);
            Assert.That(pyro.Shield, Is.Zero);
            yield return null;
            Assert.That(marksman.Progression.SkillPoints, Is.Zero);
            Press(command, GrowthSkill.E, investment: true);
            Assert.That(panel.InvestmentOpen, Is.False);
            marksman.Progression.AwardExperience(100);
            Assert.That(marksman.Progression.SkillPoints, Is.EqualTo(1));
            yield return null;
            Press(command, GrowthSkill.E, investment: true);
            Assert.That(panel.InvestmentOpen, Is.True);
            yield return null;
            Assert.That(command.ReadDevelopmentSkillInput(false, true, GrowthSkill.E), Is.True);
            Assert.That(panel.InvestmentOpen, Is.False);
            Assert.That(command.ActiveEncounter, Is.Null);

            Object.Destroy(panel);
            yield return null;
        }

        private static DevelopmentRosterMember Add(DevelopmentRosterPanel panel, string id)
        {
            Assert.That(panel.Roster.Add(id), Is.EqualTo(FormationIssue.None));
            return panel.Roster.Selected;
        }

        private static void Train(DevelopmentRosterMember member, params GrowthSkill[] slots)
        {
            if (slots.Length > 1) member.Progression.AwardExperience(1000);
            foreach (var slot in slots) Assert.That(member.Invest(slot), Is.EqualTo(InvestmentResult.Applied));
        }

        private static void Press(UnitCommand command, GrowthSkill slot, bool investment = false) =>
            Assert.That(command.ReadDevelopmentSkillInput(investment, false, slot), Is.True);
    }
}
