using System;
using System.Linq;
using NUnit.Framework;

namespace TaskForce.Rts.Tests
{
    public sealed class EnvironmentKitTests
    {
        [Test]
        public void PendingLootUsesRegisteredItemsWithoutChangingTheFarmPool()
        {
            var campfire = InventoryCatalog.FindPickup("campfire");
            var goggles = InventoryCatalog.FindPickup("gear.night-vision");
            Assert.That(campfire.Installation, Is.EqualTo(InstallationKind.Campfire));
            Assert.That(campfire.Level, Is.Zero);
            Assert.That(goggles.Level, Is.Zero);
            Assert.That(goggles.Kind, Is.EqualTo(ItemKind.Passive));
            Assert.That(EquipmentContent.Candidates("passive-gear").Select(item => item.Id),
                Is.EqualTo(new[] { "gear.backpack", "gear.medical", "gear.energy", "gear.communications", "gear.vitals" }));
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
            Assert.That(state.Valid, Is.True);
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
