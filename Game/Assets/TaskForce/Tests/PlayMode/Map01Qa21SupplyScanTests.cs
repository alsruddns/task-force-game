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
        public IEnumerator SourceScheduledBundleSurvivesPartialPickupAndContinue()
        {
            yield return SceneManager.LoadSceneAsync("Map01");
            yield return null;
            var command = Object.FindFirstObjectByType<UnitCommand>();
            Object.Destroy(command.GetComponent<FormationPanel>());
            yield return null;
            var panel = command.OpenDevelopmentRoster(expandedRoster: true);
            try
            {
                Assert.That(panel.Roster.Add(DevelopmentRoleCatalog.SupplyScanRoleId), Is.EqualTo(FormationIssue.None));
                Assert.That(panel.TryStartTraining(), Is.True);
                panel.Roster.Advance(2 * ScheduledLootSession.IntervalSeconds);
                var crate = command.DevelopmentScheduledSupplies.First(bundle => bundle.ItemCount > 1 &&
                    bundle.MarkerItem.Definition.Kind is ItemKind.Treatment or ItemKind.InfectionCure);
                var unit = command.DevelopmentTrainingUnits.Single();
                Assert.That(unit.Navigation.Agent.Warp(crate.Position), Is.True);
                // Independent spawn rolls may share a station. Leave only this bundle in pickup range.
                var origin = unit.transform.position;
                panel.Roster.ScheduledSupplies.RemoveAll(other => other != crate && other.InRange(origin));
                panel.Roster.FixedSupplies.RemoveAll(other => other.InRange(origin));
                var member = panel.Roster.Selected;
                var inventory = member.Inventory;
                var definition = crate.MarkerItem.Definition;
                Assert.That(member.Invest(GrowthSkill.E), Is.EqualTo(InvestmentResult.Applied));
                Assert.That(command.UseDevelopmentSupplyScan(), Is.EqualTo(SkillResult.Applied));
                var floors = command.GetComponents<MapFloorRules>().Single();
                var roof = new GameObject("Upper QA supply surface") { layer = LayerMask.NameToLayer("Ground") };
                roof.transform.position = crate.Position + Vector3.up * 4.9f;
                roof.AddComponent<BoxCollider>().size = new Vector3(8, .2f, 8);
                JsonUtility.FromJsonOverwrite("{\"floor\":2}", roof.AddComponent<MapFloorSurface>());
                Physics.SyncTransforms();
                Assert.That(command.DevelopmentScannedSupplies(), Does.Contain(crate));
                floors.CycleFloor();
                floors.CycleFloor();
                Assert.That(command.DevelopmentScannedSupplies(), Has.No.Member(crate));
                floors.CycleFloor();
                floors.CycleFloor();
                Assert.That(command.DevelopmentScannedSupplies(), Does.Contain(crate));
                Object.DestroyImmediate(roof);

                var original = crate.CaptureSupply(0, 1);
                while (inventory.TryStore(new ItemInstance(definition))) { }
                Assert.That(inventory.Drop(0, 1), Has.Length.EqualTo(1));
                Assert.That(command.TakeDevelopmentSupply(), Is.EqualTo(SupplyActionResult.Collected));
                Assert.That(crate.ItemCount, Is.EqualTo(original.items.Length - 1));
                Assert.That(crate.Revision, Is.EqualTo(original.revision + 1));
                Assert.That(panel.SaveSessionCheckpoint(), Is.True);
                Assert.That(panel.LoadSessionCheckpoint(), Is.True);

                var restored = command.DevelopmentScheduledSupplies.Single(bundle => bundle.EntityId == crate.EntityId);
                var remainder = restored.CaptureSupply(0, 1);
                Assert.That(remainder.items.Select(item => item.id), Is.EqualTo(original.items.Skip(1).Select(item => item.id)));
                Assert.That(command.DevelopmentScannedSupplies(), Does.Contain(restored));
                inventory = command.DevelopmentSkillMember.Inventory;
                Assert.That(Enumerable.Range(0, UnitInventory.GeneralSlots)
                    .SelectMany(slot => inventory.ItemsAt(slot)).Count(item => item.InstanceId.ToString("N") == original.items[0].id), Is.EqualTo(1));
                Assert.That(command.TakeDevelopmentSupply(), Is.EqualTo(SupplyActionResult.InventoryFull));
                Assert.That(restored.ItemCount, Is.EqualTo(original.items.Length - 1));
                for (int slot = 0; slot < UnitInventory.GeneralSlots; slot++) inventory.Drop(slot, inventory.Quantity(slot));
                Assert.That(command.TakeDevelopmentSupply(), Is.EqualTo(SupplyActionResult.Collected));
                Assert.That(command.DevelopmentScheduledSupplies, Has.No.Member(restored));
                Assert.That(command.DevelopmentScannedSupplies(), Has.No.Member(restored));
                Assert.That(panel.SaveSessionCheckpoint(), Is.True);
                Assert.That(panel.LoadSessionCheckpoint(), Is.True);
                Assert.That(command.DevelopmentScheduledSupplies.Any(bundle => bundle.EntityId == restored.EntityId), Is.False);
            }
            finally
            {
                command.EndDevelopmentTraining();
                Object.Destroy(panel);
                Time.timeScale = 1;
            }
        }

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
