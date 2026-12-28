using System;
using System.Collections.Generic;
using NUnit.Framework;

namespace TaskForce.Rts.Tests
{
    public sealed class SquadCheckpointInventoryTests
    {
        [Test]
        public void BoxAndMountedPartPreserveIdentityWithoutStarterRegrant()
        {
            var inventory = new UnitInventory("rifleman", new CombatArmor());
            var box = new ItemInstance(ItemDefinition.MagazineBox);
            Assert.That(inventory.TryStore(box), Is.True);
            var primary = inventory.At(UnitInventory.PrimarySlot);
            var part = new ItemInstance(InventoryCatalog.FindPickup("magazine.extended"));
            primary.ExchangePart(PartClass.Magazine, part);
            primary.FillMagazine();
            primary.SpendRound();
            var state = inventory.CaptureInventory(12);
            var restored = UnitInventory.FromCheckpoint(state, "rifleman", false, false, Find, new HashSet<Guid>(), 100);
            Assert.That(restored, Is.Not.Null);
            Assert.That(restored.ReserveCount, Is.EqualTo(8));
            Assert.That(restored.At(0).BoxCount, Is.EqualTo(box.BoxCount));
            Assert.That(restored.At(0).BoxContents[0].InstanceId, Is.EqualTo(box.BoxContents[0].InstanceId));
            Assert.That(restored.At(UnitInventory.PrimarySlot).Attached(PartClass.Magazine).InstanceId, Is.EqualTo(part.InstanceId));
            Assert.That(restored.At(UnitInventory.PrimarySlot).LoadedRounds, Is.EqualTo(primary.LoadedRounds));
            state.slots[UnitInventory.ReserveSlot].items[0].id = state.slots[0].items[0].contents[0].id;
            Assert.That(UnitInventory.FromCheckpoint(state, "rifleman", false, false, Find, new HashSet<Guid>(), 100), Is.Null);
            state.slots[UnitInventory.ReserveSlot].items[0].id = "broken";
            Assert.That(UnitInventory.FromCheckpoint(state, "rifleman", false, false, Find, new HashSet<Guid>(), 100), Is.Null);
        }

        private static ItemDefinition Find(string id) => id == "armor.basic"
            ? InventoryCatalog.StartingArmor(new CombatArmor()) : InventoryCatalog.FindPickup(id);
    }
}
