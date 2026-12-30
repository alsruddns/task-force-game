using System.Collections;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace TaskForce.Rts.Tests
{
    public sealed class Map01DevelopmentRevivalRepairTests
    {
        [UnityTest]
        public IEnumerator TwoEngineerRepairsShareAFacilityAndResumeWithIndependentEnergyCosts()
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
                var first = Add(panel, ClassSkills.Engineer);
                var second = Add(panel, ClassSkills.Engineer);
                foreach (var engineer in new[] { first, second })
                {
                    Train(engineer, GrowthSkill.Training);
                    Train(engineer, GrowthSkill.Training);
                }

                Assert.That(panel.TryStartTraining(), Is.True);
                var point = Map01Probe.CampfirePad;
                var firstUnit = command.DevelopmentTrainingUnits[0];
                var secondUnit = command.DevelopmentTrainingUnits[1];
                Assert.That(Map01Probe.InstallationResumeFixture.WarpForPlacement(firstUnit, point, Vector3.back), Is.True);
                Assert.That(secondUnit.Navigation.Agent.Warp(firstUnit.transform.position), Is.True);
                Assert.That(first.Inventory.TryStore(new ItemInstance(InventoryCatalog.FindPickup("rest-site"))), Is.True);
                command.SelectDevelopmentMember(first.Member);
                Assert.That(command.AimDevelopmentInstallation(0), Is.True);
                Assert.That(command.ConfirmDevelopmentInstallation(point), Is.True);
                panel.Roster.Advance(2);
                command.AdvanceDevelopmentInstallations();

                var facility = command.DevelopmentInstallations.Single();
                Assert.That(command.PrepareDevelopmentRepairFixture(facility), Is.True);
                Assert.That(command.BeginDevelopmentRepair(facility), Is.True);
                command.SelectDevelopmentMember(second.Member);
                Assert.That(command.BeginDevelopmentRepair(facility), Is.True);
                Assert.That(command.BeginDevelopmentRepair(facility), Is.False, "Each engineer has only one active order.");
                double firstEnergy = first.Energy;
                double secondEnergy = second.Energy;
                command.AdvanceDevelopmentInstallations(.5);
                Assert.That(facility.Health, Is.EqualTo(150));
                Assert.That(first.Energy, Is.EqualTo(firstEnergy - .5));
                Assert.That(second.Energy, Is.EqualTo(secondEnergy - .5));

                command.SetDevelopmentTrainingPaused(true);
                var saved = DevelopmentTrainingStore.Decode(DevelopmentTrainingStore.Encode(command.CaptureDevelopmentCheckpoint()));
                Assert.That(saved.InstallationOrders.Count(order => order.Repair && order.Target == facility.EntityId), Is.EqualTo(2));
                saved.Members.Single(row => row.Id == second.Member.Id).LegacySupport.Energy = .25;
                var restored = command.RestoreDevelopmentCheckpoint(saved);
                Assert.That(restored, Is.Not.Null);
                facility = command.DevelopmentInstallations.Single();
                first = restored.StateFor(restored.Formation.Members[0]);
                second = restored.StateFor(restored.Formation.Members[1]);
                command.SetDevelopmentTrainingPaused(false);
                command.SelectDevelopmentMember(first.Member);
                Assert.That(command.CancelDevelopmentInstallation(), Is.True);
                command.SelectDevelopmentMember(second.Member);
                Assert.That(command.DevelopmentInstallationRepairing, Is.True);

                Assert.That(second.Energy, Is.EqualTo(.25));
                command.AdvanceDevelopmentInstallations(1);
                Assert.That(facility.Health, Is.EqualTo(162.5).Within(.001));
                Assert.That(first.Energy, Is.EqualTo(firstEnergy - .5));
                Assert.That(second.Energy, Is.Zero);
                Assert.That(command.DevelopmentInstallationRepairing, Is.False);
                Assert.That(command.CaptureDevelopmentCheckpoint().InstallationOrders, Is.Empty);
            }
            finally
            {
                Object.Destroy(panel);
            }
            yield return null;
        }

        [UnityTest]
        public IEnumerator RevivalAndFacilityRepairUseApprovedTimeResourcesAndResumeTogether()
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
                var engineer = Add(panel, ClassSkills.Engineer);
                var recipient = Add(panel, "bio-enhanced-operative");
                Train(medic, GrowthSkill.R);
                Train(engineer, GrowthSkill.Training);
                Train(engineer, GrowthSkill.Training);
                Assert.That(panel.TryStartTraining(), Is.True);
                SquadUnit Unit(DevelopmentRosterMember member) => command.DevelopmentTrainingUnits
                    .Single(unit => unit.DeploymentMember.Id == member.Member.Id);
                var sitePoint = Map01Probe.CampfirePad;
                Assert.That(Map01Probe.InstallationResumeFixture.WarpForPlacement(Unit(engineer), sitePoint, Vector3.back), Is.True);
                var item = new ItemInstance(InventoryCatalog.FindPickup("rest-site"));
                Assert.That(engineer.Inventory.TryStore(item), Is.True);
                int slot = Enumerable.Range(0, engineer.Inventory.Capacity)
                    .Single(index => engineer.Inventory.At(index)?.InstanceId == item.InstanceId);
                command.SelectDevelopmentMember(engineer.Member);
                Assert.That(command.AimDevelopmentInstallation(slot), Is.True);
                Assert.That(command.ConfirmDevelopmentInstallation(sitePoint), Is.True);
                panel.Roster.Advance(2);
                command.AdvanceDevelopmentInstallations();
                var site = command.DevelopmentInstallations.Single();
                double startEnergy = engineer.Energy;
                Assert.That(command.PrepareDevelopmentRepairFixture(site), Is.True);
                Assert.That(site.Health, Is.EqualTo(site.MaximumHealth / 2));
                Assert.That(command.BeginDevelopmentRepair(site), Is.True);
                command.AdvanceDevelopmentInstallations(.5);
                Assert.That(site.Health, Is.EqualTo(125));
                Assert.That(engineer.Energy, Is.EqualTo(startEnergy - .5));
                Assert.That(command.CancelDevelopmentInstallation(), Is.True);
                command.AdvanceDevelopmentInstallations(1);
                Assert.That(site.Health, Is.EqualTo(125));
                Assert.That(command.BeginDevelopmentRepair(site), Is.True);

                var origin = Unit(medic).transform.position;
                Assert.That(Unit(recipient).Navigation.Agent.Warp(origin), Is.True);
                command.SelectDevelopmentMember(recipient.Member);
                Assert.That(command.MarkSelectedDevelopmentInactive(), Is.True);
                Assert.That(recipient.Health, Is.Zero);
                Assert.That(Unit(recipient).gameObject.activeSelf, Is.False);
                command.SelectDevelopmentMember(medic.Member);
                double medicEnergy = medic.Energy;
                Assert.That(command.ReadDevelopmentSkillInput(false, false, GrowthSkill.R), Is.True);
                Assert.That(command.ConfirmDevelopmentRevival(recipient.Member.Id), Is.EqualTo(SkillResult.Preparing));
                Assert.That(command.CancelSelectedDevelopmentRevival(), Is.True);
                Assert.That(medic.Energy, Is.EqualTo(medicEnergy));
                Assert.That(command.BeginDevelopmentSupport(GrowthSkill.R), Is.True);
                Assert.That(command.ConfirmDevelopmentRevival(recipient.Member.Id), Is.EqualTo(SkillResult.Preparing));
                Assert.That(medic.RevivalRemaining, Is.EqualTo(4));
                panel.Roster.Advance(1);
                command.AdvanceDevelopmentInstallations(1);
                command.AdvanceDevelopmentRevival();
                Assert.That(recipient.Health, Is.Zero);
                Assert.That(site.Health, Is.EqualTo(176).Within(.001));

                command.SetDevelopmentTrainingPaused(true);
                var saved = DevelopmentTrainingStore.Decode(DevelopmentTrainingStore.Encode(command.CaptureDevelopmentCheckpoint()));
                var restored = command.RestoreDevelopmentCheckpoint(saved);
                Assert.That(restored, Is.Not.Null);
                Assert.That(command.DevelopmentTrainingPaused, Is.True);
                var restoredMedic = restored.StateFor(Unit(medic).DeploymentMember);
                var restoredRecipient = restored.StateFor(Unit(recipient).DeploymentMember);
                Assert.That(restoredMedic.RevivalRemaining, Is.EqualTo(3));
                Assert.That(Unit(recipient).gameObject.activeSelf, Is.False);
                var restoredSite = command.DevelopmentInstallations.Single();
                Assert.That(restoredSite.EntityId, Is.EqualTo(site.EntityId));
                Assert.That(restoredSite.Health, Is.EqualTo(176).Within(.001));

                command.SetDevelopmentTrainingPaused(false);
                restored.Advance(3);
                command.AdvanceDevelopmentInstallations(3);
                command.AdvanceDevelopmentRevival();
                Assert.That(restoredSite.Health, Is.EqualTo(200));
                Assert.That(Unit(recipient).gameObject.activeSelf, Is.True);
                Assert.That(restoredRecipient.Health, Is.EqualTo(restoredRecipient.MaximumHealth * .25));
                Assert.That(restoredRecipient.Energy, Is.Zero);
                Assert.That(restoredMedic.Energy, Is.EqualTo(medicEnergy - 80));
                Assert.That(restoredMedic.ReadSkill(GrowthSkill.R).Cooldown, Is.EqualTo(180));
                command.AdvanceDevelopmentRevival();
                Assert.That(restoredMedic.Energy, Is.EqualTo(medicEnergy - 80));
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
