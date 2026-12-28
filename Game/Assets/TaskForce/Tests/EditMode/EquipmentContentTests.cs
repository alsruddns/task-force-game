using System.Linq;
using NUnit.Framework;

namespace TaskForce.Rts.Tests
{
    public sealed class EquipmentContentTests
    {
        [Test]
        public void DefinitionsKeepIndependentIdsWeightsPartsAndLevels()
        {
            Assert.That(Enumerable.Range(0, 100).GroupBy(EquipmentContent.RollPrimaryClass).Select(group => group.Count()),
                Is.EqualTo(new[] { 40, 30, 15, 15 }));
            Assert.That(InventoryCatalog.FarmEquipment.Where(item => item.Kind == ItemKind.Primary).Select(item => item.Category).Distinct().Count(),
                Is.EqualTo(4));
            Assert.That(InventoryCatalog.FindPickup("primary.precision").Compatible("rifleman"), Is.False);
            Assert.That(EquipmentContent.Candidates("optic").Select(item => item.Level), Is.EqualTo(new[] { 1, 2, 3 }));
            Assert.That(EquipmentContent.Candidates("grip").Single().Part.Value.Critical, Is.EqualTo(.05f));
            Assert.That(EquipmentContent.Candidates("magazine-part").Single().Part.Value.Capacity, Is.EqualTo(20));
            Assert.That(EquipmentContent.Candidates("muzzle"), Is.Empty);
        }

        [Test]
        public void StatefulEquipmentCanMoveWithoutResetOrSharing()
        {
            var source = new UnitInventory("rifleman", new CombatArmor());
            var target = new UnitInventory("rifleman", new CombatArmor());
            var armor = new ItemInstance(InventoryCatalog.Special) { ShieldReadyAt = 60, ShieldExpiresAt = 3, ShieldRemaining = 200 };
            Assert.That(source.TryEquip(armor, out _), Is.True);
            Assert.That(source.TransferTo(target, UnitInventory.ArmorSlot, 1), Is.False);
            target.Unequip(UnitInventory.ArmorSlot);
            Assert.That(source.TransferTo(target, UnitInventory.ArmorSlot, 1), Is.True);
            Assert.That(target.At(UnitInventory.ArmorSlot), Is.SameAs(armor));
            Assert.That(armor.ShieldRemaining, Is.EqualTo(200));
            Assert.That(armor.ShieldReadyAt, Is.EqualTo(60));

            var tool = new ItemInstance(EquipmentContent.Find("flare-tool")) { Charges = 1 };
            Assert.That(source.TryStore(tool), Is.True);
            Assert.That(source.TransferTo(target, 0, 1), Is.True);
            Assert.That(target.At(0), Is.SameAs(tool));
            Assert.That(target.At(0).Charges, Is.EqualTo(1));
            Assert.That(new ItemInstance(tool.Definition).Charges, Is.EqualTo(3));
        }
    }
}
