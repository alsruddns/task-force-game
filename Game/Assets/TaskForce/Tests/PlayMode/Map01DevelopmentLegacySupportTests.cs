using System.Collections;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace TaskForce.Rts.Tests
{
    public sealed class Map01DevelopmentLegacySupportTests
    {
        [UnityTest]
        public IEnumerator MedicAndScoutSupportShareTheMixedTrainingWorldAndResumeTheirTimers()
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
                var medic = Add(panel, ClassSkills.Medic);
                var scout = Add(panel, ClassSkills.Scout);
                var member = Add(panel, "bio-enhanced-operative");
                Train(medic, GrowthSkill.Q);
                Train(medic, GrowthSkill.Training);
                Train(medic, GrowthSkill.Training);
                Train(scout, GrowthSkill.Training);
                Train(scout, GrowthSkill.Training);
                Assert.That(panel.TryStartTraining(), Is.True);

                var medicUnit = command.DevelopmentTrainingUnits.Single(unit => unit.DeploymentMember == medic.Member);
                var recipient = command.DevelopmentTrainingUnits.Single(unit => unit.DeploymentMember == member.Member);
                Vector3 origin = medicUnit.transform.position;
                Assert.That(recipient.Navigation.TrySpawnPosition(origin + Vector3.forward * 5, 1, out var distant), Is.True);
                Assert.That(recipient.Navigation.Agent.Warp(distant), Is.True);
                command.SelectDevelopmentMember(medic.Member);
                member.ApplyWeatherExposure(200, 0);
                Assert.That(member.TryApplyDevelopmentInjury(Injury.Bleeding), Is.True);
                double before = member.Health, medicEnergy = medic.Energy;
                Assert.That(command.ReadDevelopmentSkillInput(false, false, GrowthSkill.Q), Is.True);
                Assert.That(command.DevelopmentFirstAidAiming, Is.True);
                Assert.That(command.ConfirmDevelopmentFirstAid(member.Member.Id), Is.EqualTo(SkillResult.InvalidTarget));
                Assert.That(medic.Energy, Is.EqualTo(medicEnergy));
                Assert.That(command.CancelDevelopmentSupport(), Is.True);
                Assert.That(command.ConfirmDevelopmentFirstAid(member.Member.Id), Is.EqualTo(SkillResult.Blocked));
                Assert.That(recipient.Navigation.Agent.Warp(origin), Is.True);
                Assert.That(command.BeginDevelopmentSupport(GrowthSkill.Q), Is.True);
                Assert.That(command.ConfirmDevelopmentFirstAid(member.Member.Id), Is.EqualTo(SkillResult.Applied));
                Assert.That(member.Health, Is.EqualTo(before + 180));
                Assert.That(member.DevelopmentInjuryRemaining(Injury.Bleeding), Is.Zero);
                Assert.That(medic.Energy, Is.EqualTo(medicEnergy - 60));
                Assert.That(medic.ReadSkill(GrowthSkill.Q).Cooldown, Is.EqualTo(20));

                command.SelectDevelopmentMember(scout.Member);
                Assert.That(scout.ReadSkill(GrowthSkill.Training).Block, Is.EqualTo(SkillResult.Locked));
                Train(scout, GrowthSkill.Training);
                double scoutEnergy = scout.Energy;
                var scoutUnit = command.DevelopmentTrainingUnits.Single(unit => unit.DeploymentMember == scout.Member);
                var point = scoutUnit.transform.position;
                Assert.That(command.BeginDevelopmentSupport(GrowthSkill.Training), Is.True);
                Assert.That(command.ConfirmDevelopmentSupport(point + Vector3.forward * 601), Is.False);
                Assert.That(scout.Energy, Is.EqualTo(scoutEnergy));
                Assert.That(command.ConfirmDevelopmentSupport(point), Is.True);
                Assert.That(scout.Energy, Is.EqualTo(scoutEnergy - 20));
                Assert.That(command.HasDevelopmentReveal(point + Vector3.forward * 100), Is.True);
                Assert.That(command.HasDevelopmentReveal(point + Vector3.forward * 101), Is.False);
                var saved = DevelopmentTrainingStore.Decode(DevelopmentTrainingStore.Encode(command.CaptureDevelopmentCheckpoint()));
                var restored = command.RestoreDevelopmentCheckpoint(saved);
                Assert.That(restored, Is.Not.Null);
                Assert.That(command.HasDevelopmentReveal(point), Is.True);
                var restoredMedic = restored.StateFor(restored.Formation.Members.Single(entry => entry.Id == medic.Member.Id));
                var restoredScout = command.DevelopmentSkillMember;
                Assert.That(restoredMedic.ReadSkill(GrowthSkill.Q).Cooldown, Is.EqualTo(20));
                Assert.That(restoredScout.ReadSkill(GrowthSkill.Training).Cooldown, Is.EqualTo(20));
                Assert.That(restoredMedic.Energy, Is.EqualTo(medicEnergy - 60));
                Assert.That(restoredScout.Energy, Is.EqualTo(scoutEnergy - 20));
                restored.Advance(5);
                Assert.That(command.HasDevelopmentReveal(point), Is.False);
                Assert.That(restoredScout.ReadSkill(GrowthSkill.Training).Cooldown, Is.EqualTo(15));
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
