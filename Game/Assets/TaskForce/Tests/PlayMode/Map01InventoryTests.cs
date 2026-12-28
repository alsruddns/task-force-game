using System.Collections;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UI;

namespace TaskForce.Rts.Tests
{
    public sealed class Map01InventoryTests
    {
        [UnityTest]
        public IEnumerator MapPickupHotkeyAndCancellationUseTheSameSlot()
        {
            yield return SceneManager.LoadSceneAsync("Map01Floors");
            yield return null;
            Click("Use default squad");
            yield return null;
            var command = Object.FindFirstObjectByType<UnitCommand>();
            var selection = Object.FindFirstObjectByType<UnitSelection>();
            var unit = selection.Units[0];
            var actor = unit.GetComponent<Combatant>();
            selection.SelectSingle(unit, false);
            Assert.That(GameObject.Find("Inventory F8"), Is.Not.Null);
            Assert.That(unit.Inventory.Quantity(UnitInventory.ReserveSlot), Is.EqualTo(8));
            Click("Take Treatment Button");
            Assert.That(unit.Inventory.Quantity(0), Is.EqualTo(1));
            Assert.That(selection.Units[1].Inventory.Quantity(0), Is.Zero);
            Assert.That(command.UseInventorySlot(0), Is.EqualTo(SupplyActionResult.HealingUnavailable));
            Assert.That(unit.Inventory.Quantity(0), Is.EqualTo(1));
            actor.ReceiveDirectHealthDamage(100);

            var backgroundBehavior = InputSystem.settings.backgroundBehavior;
            var editorBehavior = InputSystem.settings.editorInputBehaviorInPlayMode;
            InputSystem.settings.backgroundBehavior = InputSettings.BackgroundBehavior.IgnoreFocus;
            InputSystem.settings.editorInputBehaviorInPlayMode =
                InputSettings.EditorInputBehaviorInPlayMode.AllDeviceInputAlwaysGoesToGameView;
            var key = InputSystem.AddDevice<Keyboard>();
            var mouse = InputSystem.AddDevice<Mouse>();
            try
            {
                InputSystem.QueueStateEvent(mouse, new MouseState { position = new Vector2(Screen.width * .5f, Screen.height * .55f) });
                InputSystem.QueueStateEvent(key, new KeyboardState());
                Canvas.ForceUpdateCanvases();
                yield return null;
                EventSystem.current.SetSelectedGameObject(GameObject.Find("Inventory F1"));
                yield return Press(key, Key.F1);
                Assert.That(unit.Inventory.IsUsing, Is.False);
                EventSystem.current.SetSelectedGameObject(null);

                yield return Press(key, Key.F1);
                Assert.That(unit.Inventory.IsUsing, Is.True);
                yield return Press(key, Key.Escape);
                Assert.That(unit.Inventory.IsUsing, Is.False);
                Assert.That(unit.Inventory.Quantity(0), Is.EqualTo(1));

                yield return Press(key, Key.F1);
                Assert.That(unit.Inventory.IsUsing, Is.True);
                yield return new WaitForSeconds(1.1f);
                Assert.That(unit.Inventory.Quantity(0), Is.Zero);
                Assert.That(actor.CurrentHealth, Is.EqualTo(actor.Maximum));
            }
            finally
            {
                InputSystem.RemoveDevice(key);
                InputSystem.RemoveDevice(mouse);
                InputSystem.settings.backgroundBehavior = backgroundBehavior;
                InputSystem.settings.editorInputBehaviorInPlayMode = editorBehavior;
            }
        }

        [UnityTest]
        public IEnumerator ArmorChangesKeepShieldAndExistingApAndDropCanBeRetrieved()
        {
            yield return SceneManager.LoadSceneAsync("Map01Floors");
            yield return null;
            Click("Use default squad");
            yield return null;
            var command = Object.FindFirstObjectByType<UnitCommand>();
            var selection = Object.FindFirstObjectByType<UnitSelection>();
            var unit = selection.Units[0];
            var actor = unit.GetComponent<Combatant>();
            selection.SelectSingle(unit, false);
            Assert.That(command.InvestAttribute(unit, GrowthAttribute.Defense, 0), Is.EqualTo(InvestmentResult.Applied));
            Assert.That(actor.Defense, Is.EqualTo(55));
            actor.ReceiveFixedAreaDamage(4);
            Assert.That(actor.Shield, Is.EqualTo(36));

            Vector3 light = new(-1053, 0, -1097);
            Assert.That(unit.Navigation.Agent.Warp(light), Is.True);
            Assert.That(command.TakeNearbySupply(), Is.EqualTo(SupplyActionResult.Collected));
            Assert.That(actor.Defense, Is.EqualTo(45));
            Assert.That(actor.CriticalDefense, Is.EqualTo(.05).Within(.0001));
            Assert.That(actor.Shield, Is.EqualTo(30));
            Assert.That(actor.MaximumShield, Is.EqualTo(30));
            Assert.That(unit.Navigation.Agent.speed, Is.EqualTo(31).Within(.001));

            var original = unit.Inventory.At(UnitInventory.ArmorSlot);
            Assert.That(unit.Navigation.Agent.Warp(light + Vector3.forward * 12), Is.True);
            Assert.That(command.DropEquipment(UnitInventory.ArmorSlot), Is.EqualTo(SupplyActionResult.EquipmentDropped));
            Assert.That(actor.Defense, Is.EqualTo(15));
            Assert.That(actor.MaximumShield, Is.Zero);
            actor.Recover(10);
            Assert.That(actor.Shield, Is.Zero);
            Assert.That(command.TakeNearbySupply(), Is.EqualTo(SupplyActionResult.Collected));
            Assert.That(unit.Inventory.At(UnitInventory.ArmorSlot), Is.SameAs(original));
            Assert.That(actor.Shield, Is.Zero);
            Assert.That(actor.MaximumShield, Is.EqualTo(30));

            Assert.That(unit.Inventory.TryEquip(new ItemInstance(InventoryCatalog.Reinforced), out var returned), Is.True);
            Assert.That(returned, Is.SameAs(original));
            Assert.That(actor.MaximumShield, Is.EqualTo(60));
            Assert.That(actor.Shield, Is.Zero);
            Assert.That(actor.Defense, Is.EqualTo(75));
        }

        private static void Click(string name) => GameObject.Find(name).GetComponent<Button>().onClick.Invoke();

        private static IEnumerator Press(Keyboard keyboard, Key key)
        {
            InputSystem.QueueStateEvent(keyboard, new KeyboardState(key));
            yield return null;
            InputSystem.QueueStateEvent(keyboard, new KeyboardState());
            yield return null;
        }
    }
}
