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
    public sealed class Map01LogisticsTests
    {
        [UnityTest]
        public IEnumerator MapCratesHudAndDragPreserveBoxStateAndLoadChangesMovement()
        {
            yield return SceneManager.LoadSceneAsync("Map01Floors");
            yield return null;
            Click("Use default squad");
            yield return null;
            var command = Object.FindFirstObjectByType<UnitCommand>();
            var selection = Object.FindFirstObjectByType<UnitSelection>();
            var source = selection.Units[0];
            var target = selection.Units[1];
            var actor = source.GetComponent<Combatant>();
            selection.SelectSingle(source, false);
            Assert.That(source.Navigation.Agent.Warp(new Vector3(-1055, 0, -1106)), Is.True);
            Click("Take Treatment Button");
            var box = source.Inventory.At(0);
            Assert.That(box?.BoxCount, Is.EqualTo(4));
            Click("Inventory F1");
            Assert.That(source.Inventory.ReserveCount, Is.EqualTo(12));
            Assert.That(box.BoxCount, Is.Zero);
            Assert.That(source.Navigation.Agent.Warp(new Vector3(-1053, 0, -1112)), Is.True);
            Click("Take Treatment Button");
            Assert.That(box.BoxCount, Is.EqualTo(15));
            Assert.That(source.Inventory.ReserveCount, Is.EqualTo(17));
            Assert.That(actor.WalkSpeed, Is.EqualTo(29).Within(.001));

            Vector3 location = source.transform.position;
            Assert.That(target.Navigation.Agent.Warp(location + Vector3.right * 9.1f), Is.True);
            Assert.That(command.TransferInventory(source, target, 0, 1), Is.EqualTo(SupplyActionResult.TransferTooFar));
            Assert.That(source.Inventory.At(0), Is.SameAs(box));
            Assert.That(target.Navigation.Agent.Warp(location + Vector3.right * 8.5f), Is.True);
            yield return null;
            Canvas.ForceUpdateCanvases();
            Drag("Inventory F1", "Inventory Recipient");
            Assert.That(target.Inventory.At(0), Is.SameAs(box),
                $"Distance {Vector3.Distance(source.transform.position, target.transform.position)}; target {GameObject.Find("Inventory Recipient").GetComponentInChildren<Text>().text}");
            Assert.That(box.BoxCount, Is.EqualTo(15));
            Assert.That(source.Inventory.At(0), Is.Null);
            Assert.That(command.TransferInventory(source, target, UnitInventory.ReserveSlot, 2),
                Is.EqualTo(SupplyActionResult.ItemsTransferred));
            Assert.That(actor.WalkSpeed, Is.EqualTo(30).Within(.001));
            Assert.That(target.Inventory.ReserveCount, Is.EqualTo(10));

            var background = InputSystem.settings.backgroundBehavior;
            var editor = InputSystem.settings.editorInputBehaviorInPlayMode;
            InputSystem.settings.backgroundBehavior = InputSettings.BackgroundBehavior.IgnoreFocus;
            InputSystem.settings.editorInputBehaviorInPlayMode =
                InputSettings.EditorInputBehaviorInPlayMode.AllDeviceInputAlwaysGoesToGameView;
            var keyboard = InputSystem.AddDevice<Keyboard>();
            try
            {
                InputSystem.QueueStateEvent(keyboard, new KeyboardState(Key.LeftShift));
                yield return null;
                Drag("Inventory F6", "Inventory Ground Drop");
                var amount = GameObject.Find("Inventory Quantity").GetComponent<InputField>();
                Assert.That(source.Inventory.ReserveCount, Is.EqualTo(15));
                amount.text = "2";
                Click("Inventory Apply Quantity");
                Assert.That(source.Inventory.ReserveCount, Is.EqualTo(13));
                Assert.That(command.TakeNearbySupply(), Is.EqualTo(SupplyActionResult.Collected));
                Assert.That(source.Inventory.ReserveCount, Is.EqualTo(15));
            }
            finally
            {
                InputSystem.RemoveDevice(keyboard);
                InputSystem.settings.backgroundBehavior = background;
                InputSystem.settings.editorInputBehaviorInPlayMode = editor;
            }
        }

        [UnityTest]
        public IEnumerator NearbyRecoveryTransferRequiresSameRegisteredFloor()
        {
            yield return SceneManager.LoadSceneAsync("Map01Floors");
            yield return null;
            var command = Object.FindFirstObjectByType<UnitCommand>();
            command.ProbeProfile = new TraitProfile();
            Click("Use default squad");
            yield return null;
            var donor = command.SquadMembers[0];
            var recipient = command.SquadMembers[1];
            command.GetComponent<UnitSelection>().SelectSingle(donor, false);

            Vector3 ground = new(-1090, 0, -1165);
            Vector3 upstairs = ground + Vector3.up * 5;
            Assert.That(donor.Navigation.Agent.Warp(ground), Is.True);
            Assert.That(recipient.Navigation.Agent.Warp(upstairs), Is.True);
            Assert.That(command.FloorRules.FloorAt(donor.transform.position), Is.EqualTo(1));
            Assert.That(command.FloorRules.FloorAt(recipient.transform.position), Is.EqualTo(2));
            Assert.That(UnitInventory.InTransferRange(donor.transform.position, recipient.transform.position), Is.True);
            var recovery = new ItemInstance(InventoryCatalog.FindPickup("energy"));
            Assert.That(donor.Inventory.TryStore(recovery), Is.True);
            Assert.That(donor.Inventory.At(0), Is.SameAs(recovery));
            Assert.That(command.TransferInventory(donor, recipient, 0, 1),
                Is.EqualTo(SupplyActionResult.TransferDifferentFloor));
            Assert.That(donor.Inventory.At(0), Is.SameAs(recovery));
            Assert.That(recipient.Inventory.Count(recovery.Definition.Id), Is.Zero);

            Assert.That(recipient.Navigation.Agent.Warp(ground + 3 * Vector3.right), Is.True);
            Assert.That(command.FloorRules.FloorAt(recipient.transform.position), Is.EqualTo(1));
            Assert.That(command.TransferInventory(donor, recipient, 0, 1), Is.EqualTo(SupplyActionResult.ItemsTransferred));
            Assert.That(recipient.Inventory.Count(recovery.Definition.Id), Is.EqualTo(1));
        }

        private static void Drag(string from, string to)
        {
            var source = GameObject.Find(from);
            var target = GameObject.Find(to).GetComponent<RectTransform>();
            var eventData = new PointerEventData(EventSystem.current)
            {
                position = RectTransformUtility.WorldToScreenPoint(null, target.TransformPoint(target.rect.center))
            };
            ExecuteEvents.Execute(source, eventData, ExecuteEvents.beginDragHandler);
            ExecuteEvents.Execute(source, eventData, ExecuteEvents.endDragHandler);
        }

        private static void Click(string name) => GameObject.Find(name).GetComponent<Button>().onClick.Invoke();
    }
}
