using System.Collections;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace TaskForce.Rts.Tests
{
    public sealed class Map01DevelopmentRangePreviewTests
    {
        [UnityTest]
        public IEnumerator PreviewUsesCurrentSelectionRankAndAvailability()
        {
            yield return SceneManager.LoadSceneAsync("Map01");
            yield return null;
            var command = Object.FindFirstObjectByType<UnitCommand>();
            var normal = command.GetComponent<FormationPanel>();
            if (normal != null) Object.Destroy(normal);
            yield return null;

            var input = command.GetComponent<RtsInputController>();
            var panel = command.OpenDevelopmentRoster();
            var logistics = Add(DevelopmentRoleCatalog.LogisticsRoleId, GrowthSkill.W, GrowthSkill.R);
            var marksman = Add("designated-marksman", GrowthSkill.Training, GrowthSkill.Training);
            var scout = Add("infiltration-specialist", GrowthSkill.W, GrowthSkill.E, GrowthSkill.E);
            var bio = Add("bio-enhanced-operative", GrowthSkill.R);
            Assert.That(panel.TryStartTraining(), Is.True);

            command.SelectDevelopmentMember(logistics.Member);
            Assert.That(command.ReadDevelopmentRangePreview(), Is.Null);
            Assert.That(command.ReadDevelopmentSkillInput(false, false, GrowthSkill.W), Is.True);
            var origin = command.DevelopmentTrainingUnits[0].transform.position;
            var supply = command.ReadDevelopmentRangePreview(origin).Value;
            Assert.That(supply.Distance, Is.EqualTo(300));
            Assert.That(supply.Radius, Is.Zero);
            Assert.That(supply.EffectCenter, Is.Null);
            Assert.That(logistics.DevelopmentSkillEnergyCost(GrowthSkill.W), Is.EqualTo(60));
            Assert.That(input.CancelDevelopmentTrainingGesture(), Is.True);
            Assert.That(command.ReadDevelopmentRangePreview(), Is.Null);

            Assert.That(command.BeginDevelopmentSupply(GrowthSkill.R), Is.True);
            Assert.That(command.ReadDevelopmentRangePreview(), Is.Null);
            Assert.That(command.SelectDevelopmentGearRequest("gear.backpack"), Is.True);
            Assert.That(command.ReadDevelopmentRangePreview().Value.Distance, Is.EqualTo(300));
            command.SetDevelopmentTrainingPaused(true);
            Assert.That(command.ReadDevelopmentRangePreview(), Is.Null);
            Assert.That(command.BeginDevelopmentSupply(GrowthSkill.W), Is.False);
            command.SetDevelopmentTrainingPaused(false);
            Assert.That(command.ReadDevelopmentRangePreview(), Is.Null);

            command.SelectDevelopmentMember(marksman.Member);
            var sharedPoint = command.DevelopmentTrainingUnits[1].transform.position;
            Assert.That(command.BeginDevelopmentSupport(GrowthSkill.Training), Is.True);
            Assert.That(ClassSkills.TrainingBinoculars.TryRank(marksman.Progression, out var binoculars), Is.True);
            var vision = command.ReadDevelopmentRangePreview(sharedPoint).Value;
            Assert.That(vision.Distance, Is.EqualTo(binoculars.Range));
            Assert.That(vision.Radius, Is.EqualTo(binoculars.AreaRadius));
            Assert.That(vision.EffectCenter, Is.EqualTo(sharedPoint));
            Assert.That(command.ConfirmDevelopmentSupport(sharedPoint), Is.True);
            Assert.That(command.ReadDevelopmentRangePreview().Value.Distance, Is.Zero);
            Assert.That(command.ReadDevelopmentRangePreview().Value.EffectCenter, Is.EqualTo(sharedPoint));
            Assert.That(marksman.ReadSkill(GrowthSkill.Training).Block, Is.EqualTo(SkillResult.Cooldown));
            Assert.That(command.BeginDevelopmentSupport(GrowthSkill.Training), Is.False);
            Assert.That(input.CancelDevelopmentTrainingGesture(), Is.True);
            Assert.That(command.ReadDevelopmentRangePreview(), Is.Null);
            Assert.That(command.HasDevelopmentReveal(sharedPoint), Is.True);

            command.SelectDevelopmentMember(scout.Member);
            var scoutPoint = command.DevelopmentTrainingUnits[2].transform.position;
            Assert.That(command.BeginDevelopmentSupport(GrowthSkill.E), Is.True);
            Assert.That(command.ReadDevelopmentRangePreview(scoutPoint).Value.Distance, Is.EqualTo(200));
            Assert.That(input.CancelDevelopmentTrainingGesture(), Is.True);
            Assert.That(command.BeginDevelopmentSupport(GrowthSkill.W), Is.True);
            var area = command.ReadDevelopmentRangePreview(scoutPoint).Value;
            Assert.That(area.Distance, Is.EqualTo(300));
            Assert.That(area.Radius, Is.EqualTo(30));
            Assert.That(area.EffectCenter, Is.EqualTo(scoutPoint));
            Assert.That(command.ReadDevelopmentRangePreview(scoutPoint + Vector3.forward * 301).Value.EffectCenter, Is.Null);
            scout.ApplyWeatherExposure(0, scout.Energy);
            Assert.That(scout.ReadSkill(GrowthSkill.W).Block, Is.EqualTo(SkillResult.Energy));
            Assert.That(command.ReadDevelopmentRangePreview(scoutPoint), Is.Null);

            command.SelectDevelopmentMember(bio.Member);
            Assert.That(command.ReadDevelopmentRangePreview(), Is.Null);
            var markerPoint = command.DevelopmentTrainingUnits[3].transform.position;
            Assert.That(command.BeginDevelopmentBioMarker(1), Is.True);
            Assert.That(command.ReadDevelopmentRangePreview(markerPoint), Is.Null);
            Assert.That(command.ConfirmDevelopmentBioMarker(markerPoint), Is.True);
            Assert.That(command.ReadDevelopmentRangePreview(), Is.Null);
            Assert.That(command.SelectDevelopmentBioMarker(command.DevelopmentBioMarkers[0].Id, true), Is.True);
            Assert.That(command.ReadDevelopmentRangePreview().Value.Distance, Is.EqualTo(100));

            command.SelectDevelopmentMember(logistics.Member);
            Assert.That(command.ReadDevelopmentRangePreview(), Is.Null);
            Assert.That(logistics.Inventory.TryStore(new ItemInstance(InventoryCatalog.FindPickup("rest-site"))), Is.True);
            var pad = Map01Probe.CampfirePad;
            Assert.That(Map01Probe.InstallationResumeFixture.WarpForPlacement(command.DevelopmentTrainingUnits[0], pad, Vector3.back), Is.True);
            Assert.That(command.AimDevelopmentInstallation(0), Is.True);
            Assert.That(command.ReadDevelopmentRangePreview().Value.Distance, Is.EqualTo(Encounter.PlacementReach));
            Assert.That(command.ConfirmDevelopmentInstallation(pad), Is.True);
            panel.Roster.Advance(2);
            command.AdvanceDevelopmentInstallations();
            Assert.That(command.InspectDevelopmentInstallationRange(command.DevelopmentInstallations[0]), Is.True);
            var recovery = command.ReadDevelopmentRangePreview().Value;
            Assert.That(recovery.Distance, Is.Zero);
            Assert.That(recovery.Radius, Is.EqualTo(10));
            Assert.That(recovery.EffectCenter, Is.EqualTo(pad));
            Assert.That(input.CancelDevelopmentTrainingGesture(), Is.True);
            Assert.That(command.ReadDevelopmentRangePreview(), Is.Null);
            Assert.That(command.ActiveEncounter, Is.Null);

            Object.Destroy(panel);
            yield return null;

            DevelopmentRosterMember Add(string role, params GrowthSkill[] slots)
            {
                Assert.That(panel.Roster.Add(role), Is.EqualTo(FormationIssue.None));
                var member = panel.Roster.Selected;
                member.Progression.AwardExperience(3000);
                foreach (var slot in slots) Assert.That(member.Invest(slot), Is.EqualTo(InvestmentResult.Applied));
                return member;
            }
        }
    }
}
