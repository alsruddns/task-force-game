using System;
using System.Linq;
using NUnit.Framework;

namespace TaskForce.Rts.Tests
{
    public sealed class EnvironmentKitTests
    {
        [Test]
        public void EnvironmentLootUsesApprovedInstallationAndOtherGearPools()
        {
            var campfire = InventoryCatalog.FindPickup("campfire");
            var goggles = InventoryCatalog.FindPickup("gear.night-vision");
            Assert.That(campfire.Installation, Is.EqualTo(InstallationKind.Campfire));
            Assert.That(campfire.Level, Is.Zero);
            Assert.That(goggles.Level, Is.Zero);
            Assert.That(goggles.Kind, Is.EqualTo(ItemKind.Passive));
            var legacyGear = new[]
            {
                EquipmentContent.ProductionCarriedGear(1, 1, 0),
                EquipmentContent.ProductionCarriedGear(2, 2, 0),
                EquipmentContent.ProductionCarriedGear(2, 2, .5),
                EquipmentContent.ProductionCarriedGear(2, 2, .9),
                EquipmentContent.ProductionCarriedGear(3, 3, 0)
            };
            Assert.That(legacyGear.Select(item => item.Id),
                Is.EqualTo(new[] { "gear.backpack", "gear.medical", "gear.energy", "gear.communications", "gear.vitals" }));
            Assert.That(EquipmentContent.ApprovedOtherGear.Select(item => item.Id),
                Is.EquivalentTo(new[] { "gear.backpack", "gear.medical", "gear.energy", "gear.communications" }));
            var approvedCampfire = FarmPolicy.ApprovedInstallationLoot.Single(entry => entry.Id == campfire.Id);
            Assert.That(approvedCampfire.Weight, Is.EqualTo(10));
            Assert.That(approvedCampfire.Quantity, Is.EqualTo(1));
            Assert.That(FarmPolicy.ApprovedInstallationLoot.Any(entry => entry.Id == goggles.Id), Is.False);
            var policy = new FarmPolicy();
            Assert.That(policy.consumables.Any(row => row.id == campfire.Id || row.id == goggles.Id), Is.False);
            Assert.That(policy.extraGroups.SelectMany(group => group.entries)
                .Any(row => row.id == campfire.Id || row.id == goggles.Id), Is.False);
        }

        [Test]
        public void TimedCampfireCheckpointRejectsExpiredOrUnapprovedDurability()
        {
            var state = new InstallationCheckpoint
            {
                floor = 1, owner = "fixture", kind = InstallationKind.Campfire, usesItem = true,
                remaining = EquipmentContent.CampfireLifetime, charging = Array.Empty<string>()
            };
            Assert.That(state.Valid, Is.True, "Legacy saves used three zero health fields.");
            state.health = 149;
            state.maximum = state.baseMaximum = EquipmentContent.CampfireHealth;
            Assert.That(state.Valid, Is.True);
            state.baseMaximum = EquipmentContent.CampfireHealth * ClassSkills.EngineerInstallationHealthMultiplier;
            state.maximum = state.baseMaximum * 1.1;
            Assert.That(state.Valid, Is.True, "Training affects base health and the aura affects current maximum.");
            state.remaining += .1;
            Assert.That(state.Valid, Is.False);
            state.remaining = 0;
            Assert.That(state.Valid, Is.False);
            state.remaining = 1;
            state.health = state.maximum = state.baseMaximum = 1;
            Assert.That(state.Valid, Is.False);
        }
    }
}
