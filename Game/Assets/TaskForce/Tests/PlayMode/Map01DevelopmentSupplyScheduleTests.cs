using System.Collections;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace TaskForce.Rts.Tests
{
    public sealed class Map01DevelopmentSupplyScheduleTests
    {
        [UnityTest]
        public IEnumerator ScheduledLooseBundlesKeepAuthoredQuantitiesAndRejectInventedStockOnResume()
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
                Assert.That(panel.Roster.Add(DevelopmentRoleCatalog.LogisticsRoleId), Is.EqualTo(FormationIssue.None));
                Assert.That(panel.TryStartTraining(), Is.True);
                panel.Roster.Advance(4 * ScheduledLootSession.IntervalSeconds);
                var crate = command.DevelopmentScheduledSupplies.FirstOrDefault(bundle =>
                    bundle.IsLooseSupply && UnitInventory.IsDevelopmentConsumable(bundle.MarkerItem?.Definition));
                Assert.That(crate, Is.Not.Null);
                var definition = crate.MarkerItem.Definition;
                var baseline = command.CaptureDevelopmentCheckpoint();
                Assert.That(command.CanResumeDevelopmentCheckpoint(baseline), Is.True);

                var excessive = command.CaptureDevelopmentCheckpoint();
                var row = excessive.ScheduledSupplies.Single(bundle => bundle.id == crate.EntityId.ToString("N"));
                row.items = row.items.Append(new ItemInstance(definition).CaptureItem(0)).ToArray();
                Assert.That(command.CanResumeDevelopmentCheckpoint(excessive), Is.False, "One pile exceeds the catalog bundle size.");

                var duplicated = command.CaptureDevelopmentCheckpoint();
                var extra = SupplyCrate.CreateBundle(crate.Position, definition, crate.ItemCount, crate.PickupDistance,
                    SupplySource.ScheduledFarmQa);
                duplicated.ScheduledSupplies = duplicated.ScheduledSupplies
                    .Append(extra.CaptureSupply(0, row.floor)).ToArray();
                Assert.That(command.CanResumeDevelopmentCheckpoint(duplicated), Is.False,
                    "A correctly sized extra pile still exceeds the successful generation ledger.");

                var picked = crate.MarkerItem.InstanceId;
                var inventory = command.DevelopmentSkillMember.Inventory;
                Assert.That(crate.Take(inventory, true, crate.Position), Is.EqualTo(SupplyActionResult.Collected));
                Assert.That(panel.SaveSessionCheckpoint(), Is.True);
                Assert.That(panel.LoadSessionCheckpoint(), Is.True);
                Assert.That(command.DevelopmentScheduledSupplies.Any(bundle => bundle.EntityId == crate.EntityId), Is.False);
                inventory = command.DevelopmentSkillMember.Inventory;
                Assert.That(Enumerable.Range(0, inventory.Capacity).SelectMany(inventory.ItemsAt)
                    .Any(item => item.InstanceId == picked), Is.True);
            }
            finally
            {
                command.EndDevelopmentTraining();
                Object.Destroy(panel);
            }
        }

        [UnityTest]
        public IEnumerator FixedStationRotationsReplayAfterPauseAndKeepLifetimeTierThreeCaps()
        {
            yield return SceneManager.LoadSceneAsync("Map01");
            yield return null;
            var command = Object.FindFirstObjectByType<UnitCommand>();
            var normal = command.GetComponent<FormationPanel>();
            if (normal != null) Object.Destroy(normal);
            yield return null;

            var panel = command.OpenDevelopmentRoster();
            Assert.That(panel.Roster.Add("infiltration-specialist"), Is.EqualTo(FormationIssue.None));
            Assert.That(panel.TryStartTraining(), Is.True);
            Assert.That(command.DevelopmentScheduledSupplies, Is.Empty);
            panel.Roster.Advance(209 - command.TrainingEnvironment.Elapsed);
            command.SetDevelopmentTrainingPaused(true);
            try
            {
                Assert.That(panel.SaveSessionCheckpoint(), Is.True);
                yield return null;
                Assert.That(command.TrainingEnvironment.Elapsed, Is.EqualTo(209).Within(.001));
                Assert.That(command.DevelopmentScheduledSupplies, Is.Empty);
                command.SetDevelopmentTrainingPaused(false);
                panel.Roster.Advance(1.25);
                var first = Describe(command);
                Assert.That(first, Is.Not.Empty);
                Assert.That(command.DevelopmentScheduledSupplies.All(crate => crate.MarkerItem.Definition.Level <= 1), Is.True);

                Assert.That(panel.LoadSessionCheckpoint(), Is.True);
                Assert.That(command.DevelopmentTrainingPaused, Is.True);
                Assert.That(command.DevelopmentScheduledSupplies, Is.Empty);
                command.SetDevelopmentTrainingPaused(false);
                panel.Roster.Advance(1.25);
                Assert.That(Describe(command), Is.EqualTo(first));
                var initialIds = command.DevelopmentScheduledSupplies.Select(crate => crate.EntityId).ToArray();

                Assert.That(ScheduledLootSession.TierAt(899, 99), Is.EqualTo(1));
                Assert.That(ScheduledLootSession.TierAt(900, 99), Is.EqualTo(2));
                Assert.That(ScheduledLootSession.TierAt(1799, 99), Is.EqualTo(2));
                Assert.That(ScheduledLootSession.TierAt(1800, 99), Is.EqualTo(3));
                panel.Roster.Advance(1800 - command.TrainingEnvironment.Elapsed);
                Assert.That(command.DevelopmentScheduledSupplies.All(crate => crate.MarkerItem.Definition.Level <= 2), Is.True);
                Assert.That(command.DevelopmentScheduledSupplies.Any(crate => crate.MarkerItem.Definition.Level == 2), Is.True);

                panel.Roster.Advance(30 * ScheduledLootSession.IntervalSeconds);
                var tierThree = new[] { "armor.special-suit", "armor.heavy" };
                foreach (string id in tierThree)
                    Assert.That(panel.Roster.SupplySchedule.GeneratedTierThree(id), Is.EqualTo(2), id);
                Assert.That(command.DevelopmentScheduledSupplies.Select(crate => crate.EntityId), Is.SupersetOf(initialIds));

                var mobility = command.DevelopmentScheduledSupplies.First(crate => crate.MarkerItem.Definition.Id == "mobility-up");
                var navigation = command.DevelopmentTrainingUnits[0].Navigation;
                Assert.That(navigation.Agent.Warp(mobility.Position), Is.True);
                var member = command.DevelopmentSkillMember;
                double originalMove = member.Move;
                Assert.That(mobility.Take(member.Inventory, true, navigation.transform.position),
                    Is.EqualTo(SupplyActionResult.Collected));
                int slot = Enumerable.Range(0, member.Inventory.Capacity)
                    .Single(i => member.Inventory.At(i)?.Definition.Id == "mobility-up");
                var item = member.Inventory.At(slot).Definition;
                Assert.That(command.UseDevelopmentItem(slot), Is.EqualTo(SupplyActionResult.Treating));
                panel.Roster.Advance(item.UseTime);
                Assert.That(member.Move, Is.EqualTo(originalMove + item.Magnitude).Within(.001));
                panel.Roster.Advance(item.Duration);
                Assert.That(member.Move, Is.EqualTo(originalMove).Within(.001));

                var savedIds = command.DevelopmentScheduledSupplies.Where(crate => !crate.IsEmpty)
                    .Select(crate => crate.EntityId).ToArray();
                Assert.That(panel.SaveSessionCheckpoint(), Is.True);
                panel.Roster.Advance(ScheduledLootSession.IntervalSeconds);
                var next = Describe(command);
                Assert.That(panel.LoadSessionCheckpoint(), Is.True);
                Assert.That(command.DevelopmentScheduledSupplies.Select(crate => crate.EntityId), Is.EqualTo(savedIds));
                panel.Roster.Advance(ScheduledLootSession.IntervalSeconds);
                Assert.That(Describe(command), Is.EqualTo(next));
                foreach (string id in tierThree) Assert.That(panel.Roster.SupplySchedule.GeneratedTierThree(id), Is.EqualTo(2));
                Assert.That(command.ActiveEncounter, Is.Null);
            }
            finally
            {
                command.SetDevelopmentTrainingPaused(false);
                Object.Destroy(panel);
            }
            yield return null;
        }

        private static (Vector3 Point, string Id, int Count)[] Describe(UnitCommand command) =>
            command.DevelopmentScheduledSupplies.Where(crate => !crate.IsEmpty)
                .Select(crate => (crate.Position, crate.MarkerItem.Definition.Id, crate.ItemCount)).ToArray();
    }
}
