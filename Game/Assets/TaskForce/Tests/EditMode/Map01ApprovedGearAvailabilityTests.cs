using System;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using UnityEngine;

namespace TaskForce.Rts.Tests
{
    public sealed class Map01ApprovedGearAvailabilityTests
    {
        [Test]
        public void NightVisionUsesNewLevelTwoFarmPoolAndRetainsOwnedIdentityAfterResume()
        {
            const string goggles = EquipmentContent.NightVisionId;
            var policy = new FarmPolicy();
            var current = NewFarm(FarmOtherGearVersion.NightVision);
            var previous = NewFarm(FarmOtherGearVersion.Enhancement);
            var currentRolls = new List<(int Seconds, int Tier, ItemDefinition Item)>();
            var previousRolls = new List<(int Seconds, int Tier, ItemDefinition Item)>();
            Assert.That(current.Advance(1680, (_, _, _) => null, Record(currentRolls)), Is.True);
            Assert.That(previous.Advance(1680, (_, _, _) => null, Record(previousRolls)), Is.True);
            Assert.That(currentRolls.Where(row => row.Seconds < 900),
                Is.EqualTo(previousRolls.Where(row => row.Seconds < 900)));
            Assert.That(currentRolls.Count, Is.EqualTo(previousRolls.Count));
            Assert.That(currentRolls.Any(row => row.Item.Id == goggles), Is.True);
            Assert.That(currentRolls.Where(row => row.Item.Id == goggles)
                .All(row => row.Seconds >= 900 && row.Tier == 2 && row.Item.Level == 2), Is.True);
            Assert.That(previousRolls.Any(row => row.Item.Id == goggles), Is.False);

            foreach (var farm in new[] { current, previous })
            {
                var saved = JsonUtility.FromJson<FarmCheckpoint>(JsonUtility.ToJson(farm.Capture(new CheckpointRandom(1))));
                var resumed = NewFarm(FarmOtherGearVersion.NightVision).RestorePreview(saved);
                Assert.That(resumed, Is.Not.Null);
                var continued = new List<(int Seconds, int Tier, ItemDefinition Item)>();
                var uninterrupted = new List<(int Seconds, int Tier, ItemDefinition Item)>();
                Assert.That(resumed.Advance(3360, (_, _, _) => null, Record(continued)), Is.True);
                Assert.That(farm.Advance(3360, (_, _, _) => null, Record(uninterrupted)), Is.True);
                Assert.That(continued, Is.EqualTo(uninterrupted));
                Assert.That(continued.Any(row => row.Item.Id == goggles), Is.EqualTo(farm == current));
                Assert.That(resumed.Capture(new CheckpointRandom(1)).otherEquipmentTierThree.Single().count, Is.EqualTo(2));
            }

            var definition = currentRolls.First(row => row.Item.Id == goggles).Item;
            var inventory = new UnitInventory("rifleman", null);
            var item = new ItemInstance(definition);
            Assert.That(inventory.TryStore(item), Is.True);
            Assert.That(definition.StackLimit, Is.EqualTo(1));
            Assert.That(inventory.Passive(ItemEffect.NightVision), Is.EqualTo(100));
            var restoredOwner = UnitInventory.FromCheckpoint(inventory.CaptureInventory(0), "rifleman",
                false, false, id => id == "armor.basic" ? InventoryCatalog.StartingArmor(null) :
                    InventoryCatalog.FindPickup(id), new HashSet<Guid>(), 10);
            Assert.That(restoredOwner, Is.Not.Null);
            Assert.That(restoredOwner.At(0).InstanceId, Is.EqualTo(item.InstanceId));
            var recipient = new UnitInventory("rifleman", null);
            Assert.That(restoredOwner.TransferTo(recipient, 0, 1), Is.True);
            Assert.That(recipient.At(0).InstanceId, Is.EqualTo(item.InstanceId));
            Assert.That(restoredOwner.Passive(ItemEffect.NightVision), Is.Zero);
            Assert.That(recipient.Passive(ItemEffect.NightVision), Is.EqualTo(100));

            Assert.That(ApprovedEquipmentCatalog.Entries.Where(row => row.Status == EquipmentCatalogStatus.Future)
                .All(row => InventoryCatalog.FindPickup(row.Id) == null), Is.True);
            Assert.That(FarmPolicy.ApprovedArmors.Count(row => InventoryCatalog.FindPickup(row.Id) != null ||
                row.Id == "armor.basic"), Is.EqualTo(7));
            Assert.That(FarmPolicy.ApprovedInstallationLoot.All(row =>
                EquipmentContent.Definitions.Any(itemDefinition => itemDefinition.Id == row.Id)), Is.True);

            FarmSession NewFarm(FarmOtherGearVersion version) => new(policy, 7, 123, otherGearVersion: version);

            static Func<FarmSession.Roll, FarmSession.Candidate, FarmPlacement> Record(
                List<(int Seconds, int Tier, ItemDefinition Item)> rows) => (roll, candidate) =>
                {
                    rows.Add((roll.Seconds, roll.Level, candidate.Definition));
                    return FarmPlacement.Spawned;
                };
        }
    }
}
