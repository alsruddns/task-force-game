using System.Collections;
using System.Linq;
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

        [UnityTest]
        public IEnumerator IsolatedRosterQuantityPromptKeepsSplitUntilValidTransferAndSort()
        {
            const string scene = "Map01";
            var profile = new TraitProfile();
            yield return SceneManager.LoadSceneAsync(scene);
            yield return null;
            var command = Object.FindFirstObjectByType<UnitCommand>();
            Assert.That(command.DeployIsolatedRoleRoster(new[] { "rifleman", "tank-crew" }, 0, profile), Is.True);
            yield return null;
            var encounter = command.ActiveEncounter;
            var source = command.SquadMembers[0];
            var target = command.SquadMembers[1];
            Assert.That(target.Navigation.Agent.Warp(source.transform.position), Is.True);
            command.GetComponent<UnitSelection>().SelectSingle(source, false);
            command.GetComponent<RtsInputController>().OpenDetailedInventory();

            var energy = InventoryCatalog.FindPickup("energy");
            for (int i = 0; i < 3; i++) Assert.That(source.Inventory.TryStore(new ItemInstance(energy)), Is.True);
            for (int i = 0; i < 2; i++) Assert.That(target.Inventory.TryStore(new ItemInstance(energy)), Is.True);
            for (int i = 1; i < UnitInventory.GeneralSlots; i++)
                Assert.That(target.Inventory.TryStore(new ItemInstance(InventoryCatalog.FindPickup("gear.medical"))), Is.True);
            var original = source.Inventory.ItemsAt(0).Concat(target.Inventory.ItemsAt(0)).Select(item => item.InstanceId).ToArray();
            var equipment = EquipmentIds(source);
            yield return null;
            Canvas.ForceUpdateCanvases();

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
                Drag("Inventory F1", "Inventory F3");
                var amount = GameObject.Find("Inventory Quantity").GetComponent<InputField>();
                var confirm = GameObject.Find("Inventory Apply Quantity").GetComponent<Button>();
                amount.text = "4";
                Assert.That(confirm.interactable, Is.False);
                amount.text = "2";
                Assert.That(confirm.interactable, Is.True);
                Click("Inventory Apply Quantity");
                Assert.That((source.Inventory.Quantity(0), source.Inventory.Quantity(2)), Is.EqualTo((1, 2)));

                Drag("Inventory F3", "Inventory Recipient");
                amount.text = "2";
                Assert.That(confirm.interactable, Is.False);
                Assert.That(confirm.GetComponentInChildren<Text>().text, Is.EqualTo(UiText.Get("InventoryConfirmNoSpace")));
                confirm.onClick.Invoke();
                Assert.That(amount.gameObject.activeInHierarchy, Is.True);
                Assert.That(source.Inventory.Quantity(2), Is.EqualTo(2));
                Assert.That(GameObject.Find("Inventory Sort").GetComponent<Button>().interactable, Is.False);

                amount.text = "1";
                Assert.That(confirm.interactable, Is.True);
                Click("Inventory Apply Quantity");
                Assert.That(source.Inventory.Quantity(2), Is.EqualTo(1));
                Assert.That(target.Inventory.Quantity(0), Is.EqualTo(3));
                Click("Inventory Sort");
                Assert.That(source.Inventory.Quantity(0), Is.EqualTo(2));
                Assert.That(source.Inventory.Quantity(2), Is.Zero);
                Assert.That(EquipmentIds(source), Is.EqualTo(equipment));
                Assert.That(SharedEnergyIds(), Is.EquivalentTo(original));
            }
            finally
            {
                InputSystem.RemoveDevice(keyboard);
                InputSystem.settings.backgroundBehavior = background;
                InputSystem.settings.editorInputBehaviorInPlayMode = editor;
            }

            Assert.That(encounter.CaptureCheckpoint(out var checkpoint, isolatedRoster: true), Is.EqualTo(CheckpointStatus.Ok));
            var saved = MapMatchCheckpoint.DecodePayload(JsonUtility.ToJson(checkpoint));
            yield return SceneManager.LoadSceneAsync(scene);
            yield return null;
            command = Object.FindFirstObjectByType<UnitCommand>();
            Assert.That(command.ResumeIsolatedRoleRoster(saved, profile), Is.EqualTo(CheckpointStatus.Ok));
            source = command.SquadMembers[0];
            target = command.SquadMembers[1];
            Assert.That(SharedEnergyIds(), Is.EquivalentTo(original));
            Assert.That(EquipmentIds(source), Is.EqualTo(equipment));
            Assert.That((source.Inventory.Quantity(0), target.Inventory.Quantity(0)), Is.EqualTo((2, 3)));

            System.Guid[] SharedEnergyIds() => source.Inventory.ItemsAt(0)
                .Concat(target.Inventory.ItemsAt(0)).Select(item => item.InstanceId).ToArray();

            static System.Guid[] EquipmentIds(SquadUnit unit) => Enumerable.Range(UnitInventory.ReserveSlot, 3)
                .SelectMany(slot => unit.Inventory.ItemsAt(slot)).Select(item => item.InstanceId).ToArray();
        }

        [UnityTest]
        public IEnumerator IsolatedRosterEscapeClosesInventoryLayerBeforeCancellingOrders()
        {
            string folder = System.IO.Path.Combine(System.IO.Path.GetTempPath(), "TaskForce-InventoryEscape-" + System.Guid.NewGuid().ToString("N"));
            UnitCommand.Map01RosterTestDirectoryOverride = folder;
            UnitCommand.SelectMap01RosterTest(false);
            try
            {
                yield return SceneManager.LoadSceneAsync("Map01");
                yield return null;
                Click("Toggle Map01 roster test");
                yield return null;
                yield return null;

                var command = Object.FindFirstObjectByType<UnitCommand>();
                Assert.That(command.Map01RosterTest, Is.True);
                GameObject.Find("Team Name").GetComponent<InputField>().text = "Inventory Escape";
                Click("Map01 Test Add rifleman");
                Click("Map01 Test Add tank-crew");
                Click("Leader 1");
                Click("Start combat");
                yield return null;
                yield return null;
                Assert.That(command.ActiveEncounter?.IsolatedRoleRoster, Is.True);
                yield return VerifyInventoryEscape(command);
            }
            finally
            {
                UnitCommand.SelectMap01RosterTest(false);
                UnitCommand.Map01RosterTestDirectoryOverride = null;
                if (System.IO.Directory.Exists(folder)) System.IO.Directory.Delete(folder, true);
            }
        }

        private static IEnumerator VerifyInventoryEscape(UnitCommand command)
        {
            var input = command.GetComponent<RtsInputController>();
            var menu = command.GetComponent<FormationPanel>();
            var member = command.SquadMembers[1];
            command.GetComponent<UnitSelection>().SelectSingle(member, false);
            input.OpenDetailedInventory();
            var energy = InventoryCatalog.FindPickup("energy");
            Assert.That(member.Inventory.TryStore(new ItemInstance(energy)), Is.True);
            Assert.That(member.Inventory.TryStore(new ItemInstance(energy)), Is.True);
            yield return null;
            Canvas.ForceUpdateCanvases();

            var background = InputSystem.settings.backgroundBehavior;
            var editor = InputSystem.settings.editorInputBehaviorInPlayMode;
            InputSystem.settings.backgroundBehavior = InputSettings.BackgroundBehavior.IgnoreFocus;
            InputSystem.settings.editorInputBehaviorInPlayMode =
                InputSettings.EditorInputBehaviorInPlayMode.AllDeviceInputAlwaysGoesToGameView;
            var keyboard = InputSystem.AddDevice<Keyboard>();
            try
            {
                Click("Open automatic pickup");
                Assert.That(GameObject.Find("Automatic pickup panel"), Is.Not.Null);
                InputSystem.QueueStateEvent(keyboard, new KeyboardState(Key.LeftShift));
                yield return null;
                Drag("Inventory F1", "Inventory F3");
                var amountObject = GameObject.Find("Inventory Quantity");
                Assert.That(amountObject, Is.Not.Null);
                var amount = amountObject.GetComponent<InputField>();
                input.enabled = false;
                yield return EscapeDown();
                EventSystem.current.SetSelectedGameObject(amountObject);
                Assert.That(EventSystem.current.currentSelectedGameObject, Is.SameAs(amountObject));
                member.SkillOrders.QueueMove(member.transform.position, (_, _) => true);
                Assert.That(member.SkillOrders.Pending, Is.EqualTo(1));
                Assert.That(input.ReadControlShortcuts(menu, keyboard, focused: true), Is.True);
                Assert.That(amount.gameObject.activeInHierarchy, Is.False);
                Assert.That(EventSystem.current.currentSelectedGameObject, Is.Null);
                Assert.That(GameObject.Find("Automatic pickup panel"), Is.Not.Null);
                Assert.That((member.Inventory.Quantity(0), member.Inventory.Quantity(2)), Is.EqualTo((2, 0)));
                Assert.That(member.SkillOrders.Pending, Is.EqualTo(1));

                yield return EscapeDown();
                member.SkillOrders.Cancel();
                member.SkillOrders.QueueMove(member.transform.position, (_, _) => true);
                Assert.That(input.ReadControlShortcuts(menu, keyboard, focused: true), Is.True);
                Assert.That(GameObject.Find("Automatic pickup panel"), Is.Null);
                Assert.That(member.SkillOrders.Pending, Is.EqualTo(1));
                Assert.That(input.HandleEscape(), Is.True);
                Assert.That(member.SkillOrders.Pending, Is.Zero);
            }
            finally
            {
                input.enabled = true;
                InputSystem.RemoveDevice(keyboard);
                InputSystem.settings.backgroundBehavior = background;
                InputSystem.settings.editorInputBehaviorInPlayMode = editor;
            }

            IEnumerator EscapeDown()
            {
                InputSystem.QueueStateEvent(keyboard, new KeyboardState());
                yield return null;
                InputSystem.QueueStateEvent(keyboard, new KeyboardState(Key.Escape));
                yield return null;
            }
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
