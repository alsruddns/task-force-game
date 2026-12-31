using System.Collections;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using Object = UnityEngine.Object;

namespace TaskForce.Rts.Tests
{
    public sealed class Map01Qa21SupplyScanTests
    {
        [UnityTest]
        public IEnumerator SourceSupplyScanShowsOnlyLiveNearbyItemsAndResumesUntilExpiry()
        {
            yield return SceneManager.LoadSceneAsync("Map01");
            yield return null;
            var command = Object.FindFirstObjectByType<UnitCommand>();
            Object.Destroy(command.GetComponent<FormationPanel>());
            yield return null;

            var panel = command.OpenDevelopmentRoster(expandedRoster: true);
            try
            {
                Assert.That(panel.Roster.Add("uav-operator"), Is.EqualTo(FormationIssue.None));
                Assert.That(panel.TryStartTraining(), Is.True);
                var member = panel.Roster.Selected;
                var unit = command.DevelopmentTrainingUnits[0];
                Assert.That(Map01Probe.InstallationResumeFixture.WarpForPlacement(unit, Map01Probe.CampfirePad, Vector3.back), Is.True);
                var center = MapRoute.Flat(unit.transform.position);
                var distant = command.DevelopmentFixedSupplies.First(crate =>
                    (MapRoute.Flat(crate.Position) - center).sqrMagnitude > 250 * 250);
                var item = new ItemInstance(InventoryCatalog.FindPickup("energy"));
                Assert.That(member.Inventory.TryStore(item), Is.True);
                Assert.That(command.DropDevelopmentItem(0, 1, item.InstanceId), Is.True);
                var near = command.DevelopmentDroppedGear.Single();

                Assert.That(member.ReadSkill(GrowthSkill.E).Block, Is.EqualTo(SkillResult.Locked));
                var originalEnergy = member.Energy;
                Assert.That(command.UseDevelopmentSupplyScan(), Is.EqualTo(SkillResult.Locked));
                Assert.That(member.Energy, Is.EqualTo(originalEnergy));
                Assert.That(command.DevelopmentScannedSupplies(), Is.Empty);

                Assert.That(member.SupplyScanDuration, Is.EqualTo(30));
                Assert.That(command.ReadDevelopmentSkillInput(true, false, null), Is.True);
                yield return null;
                Assert.That(command.ReadDevelopmentSkillInput(false, false, GrowthSkill.E), Is.True);
                Assert.That(member.Progression.SkillRank(GrowthSkill.E), Is.EqualTo(1));
                member.Progression.AwardExperience(3000);
                Assert.That(member.Invest(GrowthSkill.Training), Is.EqualTo(InvestmentResult.Applied));
                Assert.That(member.SupplyScanDuration, Is.EqualTo(30));
                Assert.That(member.Invest(GrowthSkill.Training), Is.EqualTo(InvestmentResult.Applied));
                Assert.That(member.SupplyScanDuration, Is.EqualTo(45));
                Assert.That(member.Design.SupplyScan.radius, Is.EqualTo(new[] { 100f, 150f, 200f, 250f }));

                command.SetDevelopmentTrainingPaused(true);
                Assert.That(command.UseDevelopmentSupplyScan(), Is.EqualTo(SkillResult.Blocked));
                Assert.That(member.Energy, Is.EqualTo(originalEnergy));
                command.SetDevelopmentTrainingPaused(false);
                yield return null;
                var discoveries = panel.Roster.DiscoveredRegions.ToArray();
                Assert.That(command.ReadDevelopmentSkillInput(false, false, GrowthSkill.E), Is.True);
                Assert.That(member.Energy, Is.EqualTo(originalEnergy - 40));
                Assert.That(member.ReadSkill(GrowthSkill.E).Cooldown, Is.EqualTo(60));
                Assert.That(member.SupplyScanArea?.RadiusSquared, Is.EqualTo(100 * 100));
                Assert.That(command.DevelopmentScannedSupplies().Select(crate => crate.EntityId), Has.Member(near.EntityId));
                Assert.That(command.DevelopmentScannedSupplies().Select(crate => crate.EntityId), Has.No.Member(distant.EntityId));
                Assert.That(panel.Roster.DiscoveredRegions, Is.EquivalentTo(discoveries));
                Assert.That(command.UseDevelopmentSupplyScan(), Is.EqualTo(SkillResult.Cooldown));
                Assert.That(member.Energy, Is.EqualTo(originalEnergy - 40));

                Assert.That(panel.SaveSessionCheckpoint(), Is.True);
                Assert.That(panel.LoadSessionCheckpoint(), Is.True);
                var restored = command.DevelopmentSkillMember;
                Assert.That(restored.ReadSkill(GrowthSkill.E).Cooldown, Is.EqualTo(60));
                Assert.That(command.DevelopmentScannedSupplies().Select(crate => crate.EntityId), Has.Member(near.EntityId));
                Assert.That(command.TakeDevelopmentSupply(), Is.EqualTo(SupplyActionResult.Collected));
                Assert.That(restored.Inventory.At(0).InstanceId, Is.EqualTo(item.InstanceId));
                Assert.That(command.DevelopmentScannedSupplies().Select(crate => crate.EntityId), Has.No.Member(near.EntityId));

                restored.Advance(44);
                Assert.That(restored.SupplyScanArea, Is.Not.Null);
                restored.Advance(1);
                Assert.That(command.DevelopmentScannedSupplies(), Is.Empty);
                Assert.That(restored.ReadSkill(GrowthSkill.E).Cooldown, Is.EqualTo(15));
            }
            finally
            {
                command.EndDevelopmentTraining();
                Object.Destroy(panel);
                Time.timeScale = 1;
            }
        }
    }
}
