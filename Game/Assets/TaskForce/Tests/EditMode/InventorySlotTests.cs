using System.Linq;
using NUnit.Framework;
using UnityEngine;

namespace TaskForce.Rts.Tests
{
    public sealed class InventorySlotTests
    {
        [Test]
        public void StartingSlotsAndInstancesAreIndependent()
        {
            var first = Create();
            var second = Create();
            Assert.That(first.TotalSlots, Is.EqualTo(8));
            Assert.That(first.At(0), Is.Null);
            Assert.That(first.Quantity(UnitInventory.ReserveSlot), Is.EqualTo(8));
            Assert.That(first.At(UnitInventory.PrimarySlot).LoadedMagazines, Is.EqualTo(1));
            Assert.That(first.At(UnitInventory.ArmorSlot).Definition.Id, Is.EqualTo("armor.basic"));
            var slots = Enumerable.Range(0, 8).Where(i => first.At(i) != null).ToArray();
            Assert.That(slots.Select(i => first.At(i).InstanceId).Intersect(slots.Select(i => second.At(i).InstanceId)), Is.Empty);
            Assert.That(second.TryStore(first.At(UnitInventory.ReserveSlot)), Is.False);
            Assert.That(first.TryStore(new ItemInstance(ItemDefinition.Magazine)), Is.True);
            Assert.That(second.Quantity(UnitInventory.ReserveSlot), Is.EqualTo(8));
            Assert.That(first.At(8), Is.Null);
        }

        [Test]
        public void StacksFiveAndRejectsConflictingDefinitionsAndFullSupplyPickup()
        {
            var inventory = Create();
            var treatment = new TreatmentDefinition { id = "aid", healthRestored = 150 };
            var cure = new InfectionCureDefinition { id = "cure" };
            for (int i = 0; i < 6; i++) Assert.That(inventory.TryStore(treatment), Is.True);
            Assert.That(inventory.Quantity(0), Is.EqualTo(5));
            Assert.That(inventory.Quantity(1), Is.EqualTo(1));
            Assert.That(inventory.TryStore(cure), Is.True);
            Assert.That(inventory.At(2).Definition.Kind, Is.EqualTo(ItemKind.InfectionCure));
            Assert.That(inventory.TryStore(new TreatmentDefinition { id = "aid", healthRestored = 1 }), Is.False);
            for (int i = 0; i < 14; i++) Assert.That(inventory.TryStore(cure), Is.True);
            Assert.That(inventory.TryStore(cure), Is.False);
            var crate = new SupplyCrate(Vector3.zero, new TreatmentDefinition { id = "different" }, 1);
            Assert.That(crate.Take(inventory, true, Vector3.zero), Is.EqualTo(SupplyActionResult.InventoryFull));
            Assert.That(crate.IsEmpty, Is.False);
            Assert.That(inventory.Quantity(UnitInventory.ReserveSlot), Is.EqualTo(8));
        }

        [Test]
        public void WrongSlotsAndIncompatibleEquipmentAreRejectedAndSwapKeepsOldStateInCrate()
        {
            var rifleman = Create();
            var medic = new UnitInventory("medic", new CombatArmor { defense = 40, shield = 40 });
            var restricted = new ItemInstance(ItemDefinition.Primary("primary.training", "ItemRifle", PrimaryClass.Rifle, "rifleman"));
            Assert.That(medic.TryEquip(restricted, out _), Is.False);
            Assert.That(rifleman.TryStore(restricted), Is.False);
            Assert.That(rifleman.TryEquip(new ItemInstance(ItemDefinition.Magazine), out _), Is.False);
            var old = rifleman.At(UnitInventory.PrimarySlot);
            var crate = new SupplyCrate(Vector3.zero, restricted, 1);
            Assert.That(crate.Take(rifleman, true, Vector3.zero), Is.EqualTo(SupplyActionResult.Collected));
            Assert.That(rifleman.At(UnitInventory.PrimarySlot), Is.SameAs(restricted));
            Assert.That(crate.Equipment, Is.SameAs(old.Definition));
            Assert.That(crate.Take(medic, true, Vector3.zero), Is.EqualTo(SupplyActionResult.Collected));
            Assert.That(medic.At(UnitInventory.PrimarySlot).InstanceId, Is.EqualTo(old.InstanceId));
            Assert.That(medic.At(UnitInventory.PrimarySlot).LoadedMagazines, Is.EqualTo(1));
            Assert.That(rifleman.Unequip(UnitInventory.ReserveSlot), Is.Null);
        }

        private static UnitInventory Create() => new("rifleman", new CombatArmor { defense = 40, shield = 40 });
    }
}
