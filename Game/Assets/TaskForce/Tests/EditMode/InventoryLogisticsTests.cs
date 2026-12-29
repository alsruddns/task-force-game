using System.Linq;
using NUnit.Framework;
using UnityEngine;

namespace TaskForce.Rts.Tests
{
    public sealed class InventoryLogisticsTests
    {
        private static UnitInventory Create() => new("rifleman", new CombatArmor());
        private static ItemInstance Magazine() => new(ItemDefinition.Magazine);
        private static ItemInstance Box() => new(ItemDefinition.MagazineBox);

        [Test]
        public void BoxRefillsInSlotOrderAndKeepsMagazineIdentitiesWhenEmptied()
        {
            var inventory = Create();
            var first = Box();
            var second = Box();
            inventory.TryStore(first);
            inventory.TryStore(second);
            Assert.That(first.BoxCount, Is.EqualTo(4));
            Assert.That(second.BoxCount, Is.EqualTo(4));
            var supplied = Enumerable.Range(0, 23).Select(_ => Magazine()).ToArray();
            Assert.That(inventory.TryReceiveLoose(supplied), Is.True);
            Assert.That(first.BoxContents[4], Is.SameAs(supplied[0]));
            Assert.That(first.BoxCount, Is.EqualTo(15));
            Assert.That(second.BoxContents[4], Is.SameAs(supplied[11]));
            Assert.That(second.BoxCount, Is.EqualTo(15));
            Assert.That(inventory.ReserveCount, Is.EqualTo(9));

            var stored = first.BoxContents.ToArray();
            Assert.That(inventory.EmptyMagazineBox(0), Is.True);
            CollectionAssert.IsSubsetOf(stored, inventory.ItemsAt(UnitInventory.ReserveSlot));
            Assert.That(inventory.At(0), Is.SameAs(first));
            Assert.That(first.BoxCount, Is.Zero);
            Assert.That(inventory.ReserveCount, Is.EqualTo(24));
            Assert.That(inventory.TryStore(supplied[0]), Is.False);
            Assert.That(inventory.TryStore(Magazine()), Is.True);
            Assert.That(first.BoxCount, Is.EqualTo(1));
        }

        [TestCase(15, 3f)] [TestCase(16, 2.95f)] [TestCase(20, 2.75f)] [TestCase(200, .5f)]
        public void ReserveLoadScalesAndClamps(int quantity, float expected)
        {
            Assert.That(UnitInventory.ApplyLoad(3, quantity, 1, false), Is.EqualTo(expected).Within(.0001));
            Assert.That(UnitInventory.ApplyLoad(3, quantity, 1, true), Is.Zero);
            Assert.That(UnitInventory.ApplyLoad(3, 20, 1, false, UnitInventory.BandolierReserveLimit), Is.EqualTo(3));
            Assert.That(UnitInventory.ApplyLoad(3.05f, 16, .9f, false), Is.EqualTo(2.7).Within(.0001));
            Assert.That(UnitInventory.ApplyLoad(3.05f, 200, .9f, false), Is.EqualTo(.5));
        }

        [Test]
        public void TransferSplitGroundAndSortConserveInstancesAndFixedSlots()
        {
            var donor = Create();
            var target = Create();
            var treatment = new TreatmentDefinition { id = "kit" };
            for (int i = 0; i < 7; i++) donor.TryStore(treatment);
            var first = donor.ItemsAt(0).ToArray();
            Assert.That(donor.TransferTo(target, 0, 6), Is.False);
            CollectionAssert.AreEqual(first, donor.ItemsAt(0));
            Assert.That(donor.TransferTo(target, 0, 2), Is.True);
            Assert.That(target.At(0), Is.SameAs(first[0]));
            Assert.That(donor.Quantity(0), Is.EqualTo(3));
            Assert.That(donor.MoveGeneral(0, 1, 3), Is.True);
            Assert.That(donor.Quantity(1), Is.EqualTo(5));
            Assert.That(donor.MoveGeneral(1, UnitInventory.ReserveSlot, 1), Is.False);

            var box = Box();
            donor.TryStore(box);
            var contents = box.BoxContents.ToArray();
            var dropped = donor.Drop(0, 1);
            var crate = new SupplyCrate(Vector3.zero, dropped, 3);
            Assert.That(crate.Take(target, true, Vector3.zero), Is.EqualTo(SupplyActionResult.Collected));
            Assert.That(target.At(1), Is.SameAs(box));
            CollectionAssert.AreEqual(contents, box.BoxContents);
            var given = donor.ItemsAt(UnitInventory.ReserveSlot).Take(3).ToArray();
            Assert.That(donor.TransferTo(target, UnitInventory.ReserveSlot, 3), Is.True);
            CollectionAssert.IsSubsetOf(given, box.BoxContents);
            Assert.That(target.ReserveCount, Is.EqualTo(8));

            var primary = target.At(UnitInventory.PrimarySlot);
            Assert.That(donor.TransferTo(target, UnitInventory.PrimarySlot, 1), Is.False);
            Assert.That(target.SortGeneral(), Is.True);
            Assert.That(target.At(0), Is.SameAs(box));
            Assert.That(target.At(UnitInventory.PrimarySlot), Is.SameAs(primary));
            Assert.That(target.ReserveCount, Is.EqualTo(8));
        }

        [Test]
        public void RecoveryTransferRevalidatesStackSpaceBeforeMovingAnyInstances()
        {
            var donor = Create();
            var target = Create();
            var stamina = InventoryCatalog.FindPickup("stamina");
            var energy = InventoryCatalog.FindPickup("energy");
            var first = new ItemInstance(stamina);
            var second = new ItemInstance(stamina);
            Assert.That(donor.TryStore(first), Is.True);
            Assert.That(donor.TryStore(second), Is.True);
            Assert.That(target.TryStore(new ItemInstance(stamina)), Is.True);
            for (int i = 0; i < (UnitInventory.GeneralSlots - 1) * energy.StackLimit; i++)
                Assert.That(target.TryStore(new ItemInstance(energy)), Is.True);

            Assert.That(donor.TransferTo(target, 0, 2), Is.False);
            Assert.That(donor.ItemsAt(0), Is.EqualTo(new[] { first, second }));
            Assert.That(target.Count(stamina.Id), Is.EqualTo(1));
            Assert.That(donor.TransferTo(target, 0, 1), Is.True);
            Assert.That(donor.At(0), Is.SameAs(second));
            Assert.That(target.ItemsAt(0), Does.Contain(first));
            Assert.That(donor.TransferTo(target, 0, 1), Is.False);
        }

        [Test]
        public void TransferDistanceIncludesExactlyNineMeters()
        {
            Assert.That(UnitInventory.InTransferRange(Vector3.zero, Vector3.right * 9), Is.True);
            Assert.That(UnitInventory.InTransferRange(Vector3.zero, Vector3.right * 9.001f), Is.False);
        }

        [Test]
        public void FullRecipientAndIncompatibleEquipmentDoNotChangeEitherInventory()
        {
            var donor = Create();
            var target = new UnitInventory("sniper", new CombatArmor());
            for (int i = 0; i < 5; i++) target.TryStore(Box());
            var item = Box();
            donor.TryStore(item);
            Assert.That(donor.TransferTo(target, 0, 1), Is.False);
            Assert.That(donor.At(0), Is.SameAs(item));
            target.Unequip(UnitInventory.PrimarySlot);
            var primary = donor.At(UnitInventory.PrimarySlot);
            Assert.That(donor.TransferTo(target, UnitInventory.PrimarySlot, 1), Is.False);
            Assert.That(donor.At(UnitInventory.PrimarySlot), Is.SameAs(primary));
            Assert.That(primary.LoadedMagazines, Is.EqualTo(1));
        }
    }
}
