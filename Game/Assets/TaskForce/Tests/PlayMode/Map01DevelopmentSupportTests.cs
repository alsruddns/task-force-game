using System.Collections;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace TaskForce.Rts.Tests
{
    public sealed class Map01DevelopmentSupportTests
    {
        [UnityTest]
        public IEnumerator SupportUsesOneAuraOrReportsOverlapAndValidatesPointCommands()
        {
            yield return SceneManager.LoadSceneAsync("Map01");
            yield return null;
            var command = Object.FindFirstObjectByType<UnitCommand>();
            var normal = command.GetComponent<FormationPanel>();
            if (normal != null) Object.Destroy(normal);
            yield return null;

            var panel = command.OpenDevelopmentRoster();
            var marksman = Add(panel, "designated-marksman");
            var other = Add(panel, "designated-marksman");
            var traveler = Add(panel, "infiltration-specialist");
            Train(marksman, GrowthSkill.R, GrowthSkill.Training, GrowthSkill.Training);
            Train(other, GrowthSkill.R);
            Train(traveler, GrowthSkill.E);
            Assert.That(panel.TryStartTraining(), Is.True);
            command.SelectDevelopmentMember(marksman.Member);
            Assert.That(command.ReadDevelopmentSkillInput(false, false, GrowthSkill.R), Is.True);
            Assert.That(marksman.Energy, Is.EqualTo(140));
            Assert.That(command.DevelopmentAura(marksman), Is.EqualTo((1, (double?).10)));
            Assert.That(command.DevelopmentAura(traveler), Is.EqualTo((1, (double?).10)));
            Assert.That(command.DevelopmentCriticalChance(traveler), Is.EqualTo(.15).Within(.00001));

            command.SelectDevelopmentMember(other.Member);
            yield return null;
            Assert.That(command.ReadDevelopmentSkillInput(false, false, GrowthSkill.R), Is.True);
            Assert.That(command.DevelopmentAura(traveler).Sources, Is.EqualTo(2));
            Assert.That(command.DevelopmentCriticalChance(traveler), Is.Null);

            command.SelectDevelopmentMember(marksman.Member);
            var center = command.DevelopmentTrainingUnits[0].transform.position;
            Assert.That(command.BeginDevelopmentSupport(GrowthSkill.Training), Is.True);
            Assert.That(command.CancelDevelopmentSupport(), Is.True);
            double energy = marksman.Energy;
            Assert.That(command.BeginDevelopmentSupport(GrowthSkill.Training), Is.True);
            Assert.That(command.ConfirmDevelopmentSupport(center + Vector3.forward * 10000), Is.False);
            Assert.That(marksman.Energy, Is.EqualTo(energy));
            Assert.That(command.ConfirmDevelopmentSupport(center), Is.True);
            Assert.That(marksman.Energy, Is.EqualTo(energy - 20));
            Assert.That(command.HasDevelopmentReveal(center + Vector3.right * 90), Is.True);
            panel.Roster.Advance(16);
            Assert.That(command.HasDevelopmentReveal(center), Is.False);
            Assert.That(command.DevelopmentAura(traveler), Is.EqualTo((0, (double?)0)));

            command.SelectDevelopmentMember(traveler.Member);
            var unit = command.DevelopmentTrainingUnits[2];
            var start = unit.transform.position;
            Assert.That(unit.Navigation.TrySpawnPosition(start + Vector3.forward * 10, 5, out var landing), Is.True);
            Assert.That(command.BeginDevelopmentSupport(GrowthSkill.E), Is.True);
            Assert.That(command.ConfirmDevelopmentSupport(landing), Is.True);
            Assert.That(traveler.Energy, Is.EqualTo(210));
            Assert.That(traveler.ReadSkill(GrowthSkill.E).Cooldown, Is.EqualTo(45).Within(.0001));
            Assert.That(unit.Navigation.HasDestination, Is.True);
            Assert.That(unit.transform.position, Is.EqualTo(start));
            Assert.That(unit.Progression, Is.SameAs(traveler.Progression));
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
            member.Progression.AwardExperience(3000);
            foreach (var slot in slots) Assert.That(member.Invest(slot), Is.EqualTo(InvestmentResult.Applied));
        }
    }
}
