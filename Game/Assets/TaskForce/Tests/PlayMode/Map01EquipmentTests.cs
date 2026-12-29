using System.Collections;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UI;

namespace TaskForce.Rts.Tests
{
    public sealed class Map01EquipmentTests
    {
        [UnityTest]
        public IEnumerator EquipmentUsesInventoryCommandsAndKeepsOwnedPartsAndCooldowns()
        {
            yield return SceneManager.LoadSceneAsync("Map01Floors");
            yield return null;
            Press("Use default squad");
            yield return null;
            var command = Object.FindFirstObjectByType<UnitCommand>();
            var selection = Object.FindFirstObjectByType<UnitSelection>();
            var unit = selection.Units[0];
            var actor = unit.GetComponent<Combatant>();
            var inventory = unit.Inventory;
            selection.SelectSingle(unit, false);

            var sight = Item("optic.basic");
            var scope = Item("optic.scope");
            var weapon = inventory.At(UnitInventory.PrimarySlot);
            Assert.That(actor.AttackRange, Is.EqualTo(250));
            Assert.That(inventory.TryStore(sight), Is.True);
            Press("Inventory F1");
            Assert.That(inventory.IsUsing, Is.True);
            inventory.AdvanceUse(actor, Time.timeAsDouble + .9);
            Assert.That(weapon.Attached(PartClass.Optic), Is.Null);
            actor.SetOrder(Order.Move);
            Assert.That(inventory.IsUsing, Is.False);
            Assert.That(inventory.At(0), Is.SameAs(sight));

            Press("Inventory F1");
            inventory.AdvanceUse(actor, Time.timeAsDouble + 1.1);
            Assert.That(weapon.Attached(PartClass.Optic), Is.SameAs(sight));
            Assert.That(inventory.At(0), Is.Null);
            Assert.That(actor.AttackRange, Is.EqualTo(350));
            double oldCrit = actor.AttackProfile.CriticalChance;

            Assert.That(inventory.TryStore(scope), Is.True);
            for (int i = 0; i < 4; i++) Assert.That(inventory.TryStore(Item("gear.backpack")), Is.True);
            Assert.That(inventory.ReserveLimit, Is.EqualTo(20));
            Assert.That(command.MoveInventory(unit, 0, UnitInventory.PrimarySlot, 1), Is.EqualTo(SupplyActionResult.Treating));
            inventory.AdvanceUse(actor, Time.timeAsDouble + 1.1);
            Assert.That(inventory.At(0), Is.SameAs(sight));
            Assert.That(weapon.Attached(PartClass.Optic), Is.SameAs(scope));
            Assert.That(actor.AttackRange, Is.EqualTo(250));
            Assert.That(actor.AttackProfile.CriticalChance, Is.EqualTo(oldCrit + .1f).Within(.0001));
            Assert.That(command.DetachPart(unit, PartClass.Optic), Is.EqualTo(SupplyActionResult.InventoryFull));
            var dropped = inventory.Drop(UnitInventory.PrimarySlot, 1).Single();
            Assert.That(dropped, Is.SameAs(weapon));
            Assert.That(dropped.Attached(PartClass.Optic), Is.SameAs(scope));
            Assert.That(inventory.TryEquip(dropped, out _), Is.True);
            inventory.Drop(0, 1);
            Press("Detach Mounted Part");
            inventory.AdvanceUse(actor, Time.timeAsDouble + 1.1);
            Assert.That(inventory.At(0), Is.SameAs(scope));

            var armor = new ItemInstance(InventoryCatalog.Special);
            Assert.That(inventory.TryEquip(armor, out _), Is.True);
            Assert.That(actor.Shield, Is.EqualTo(40));
            Press("Inventory F8");
            Assert.That(actor.TemporaryShield, Is.EqualTo(300));
            actor.ReceiveFixedAreaDamage(305);
            Assert.That(actor.TemporaryShield, Is.Zero);
            Assert.That(actor.Shield, Is.EqualTo(35));
            double cooldown = armor.ShieldReadyAt;
            Assert.That(inventory.Unequip(UnitInventory.ArmorSlot), Is.SameAs(armor));
            Assert.That(inventory.TryEquip(armor, out _), Is.True);
            Assert.That(command.UseInventorySlot(UnitInventory.ArmorSlot), Is.EqualTo(SupplyActionResult.ItemUnavailable));
            Assert.That(armor.ShieldReadyAt, Is.EqualTo(cooldown));
        }

        [UnityTest]
        public IEnumerator ConsumablesRespectTimeAndChargesAndFarmingSuppliesAreCollectible()
        {
            yield return SceneManager.LoadSceneAsync("Map01Floors");
            yield return null;
            Press("Use default squad");
            yield return null;
            var command = Object.FindFirstObjectByType<UnitCommand>();
            var selection = Object.FindFirstObjectByType<UnitSelection>();
            var encounter = command.ActiveEncounter;
            var unit = selection.Units[0];
            var actor = unit.GetComponent<Combatant>();
            var inventory = unit.Inventory;
            selection.SelectSingle(unit, false);

            var boost = Item("health-up");
            Assert.That(inventory.TryStore(boost), Is.True);
            Assert.That(inventory.TryStore(Item("health-up")), Is.True);
            int previous = actor.Maximum;
            Press("Inventory F1");
            Assert.That(inventory.IsUsing, Is.True);
            float scale = Time.timeScale;
            try
            {
                Time.timeScale = 0;
                yield return new WaitForSecondsRealtime(.55f);
                Assert.That(inventory.Quantity(0), Is.EqualTo(2));
                Assert.That(actor.Maximum, Is.EqualTo(previous));
            }
            finally { Time.timeScale = scale; }
            inventory.AdvanceUse(actor, Time.timeAsDouble + .6);
            Assert.That(inventory.Quantity(0), Is.EqualTo(1));
            Assert.That(actor.Maximum, Is.EqualTo(previous + 150));
            Assert.That(command.UseInventorySlot(0), Is.EqualTo(SupplyActionResult.Treating));
            inventory.AdvanceUse(actor, Time.timeAsDouble + 5);
            Assert.That(inventory.Quantity(0), Is.Zero);
            Assert.That(actor.Maximum, Is.EqualTo(previous + 150));
            actor.AdvanceItemEffects(Time.timeAsDouble + 96);
            Assert.That(actor.Maximum, Is.EqualTo(previous));
            Assert.That(actor.TrySpendEnergy(120), Is.True);
            Assert.That(inventory.TryStore(Item("energy")), Is.True);
            Press("Inventory F2");
            inventory.AdvanceUse(actor, Time.timeAsDouble + .6);
            Assert.That(actor.Energy, Is.EqualTo(actor.MaximumEnergy));
            Assert.That(inventory.TryStore(Item("mobility-up")), Is.True);
            float walk = unit.Navigation.Agent.speed;
            Press("Inventory F2");
            inventory.AdvanceUse(actor, Time.timeAsDouble + .6);
            Assert.That(unit.Navigation.Agent.speed, Is.EqualTo(walk + 2).Within(.001));
            actor.AdvanceItemEffects(Time.timeAsDouble + 91);
            Assert.That(unit.Navigation.Agent.speed, Is.EqualTo(walk).Within(.001));

            var tool = Item("flare-tool");
            Assert.That(inventory.TryStore(tool), Is.True);
            Assert.That(command.UseInventorySlot(1), Is.EqualTo(SupplyActionResult.AimItem));
            Vector3 origin = unit.transform.position;
            Assert.That(command.PlaceInventoryFlare(unit, 1, tool, origin + Vector3.right * 301),
                Is.EqualTo(SupplyActionResult.ItemUnavailable));
            Assert.That(tool.Charges, Is.EqualTo(3));
            Vector3 point = origin + Vector3.right * 300;
            for (int i = 0; i < 3; i++)
                Assert.That(command.PlaceInventoryFlare(unit, 1, tool, point), Is.EqualTo(SupplyActionResult.ItemApplied));
            Assert.That(inventory.At(1), Is.Null);
            Assert.That(encounter.FlareVision.Covers(point + Vector3.up * 100, Time.timeAsDouble + 44), Is.True);
            Assert.That(encounter.FlareVision.Covers(point, Time.timeAsDouble + 45), Is.False);

            var crate = encounter.SupplyCrates.Skip(7).FirstOrDefault(candidate => candidate.Equipment?.Kind == ItemKind.Active);
            Assert.That(crate, Is.Not.Null);
            Assert.That(unit.Navigation.Agent.Warp(crate.Position), Is.True);
            Press("Take Treatment Button");
            Assert.That(crate.IsEmpty, Is.True);
        }

        private static ItemInstance Item(string id) => new(InventoryCatalog.FindPickup(id));
        private static void Press(string name) => GameObject.Find(name).GetComponent<Button>().onClick.Invoke();
    }
}
