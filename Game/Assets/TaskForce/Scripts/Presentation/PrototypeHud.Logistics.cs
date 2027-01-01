using System.Linq;
using UnityEngine;
using UnityEngine.UI;

namespace TaskForce.Rts
{
    public sealed partial class PrototypeHud
    {
        private sealed class InventoryMove
        {
            internal SquadUnit Source, Recipient;
            internal ItemInstance Item;
            internal ItemInstance[] Stack;
            internal int Slot, TargetSlot = -1;
            internal bool SelectQuantity, IsTransfer;
            internal Vector3? Ground;

            internal int Quantity => Stack?.Length ?? 1;

            internal bool Matches(UnitInventory inventory) => inventory?.ItemForInventoryUi(Slot) == Item &&
                (Stack == null || inventory.ItemsAt(Slot).SequenceEqual(Stack));
        }

        private SquadUnit recipient;
        private InventoryMove inventoryDrag, pendingMove;
        private int lastDragFrame = -1;
        private Text inventoryDragCaption;
        internal bool BlocksWorldInventoryDragInput => inventoryDrag != null || lastDragFrame == Time.frameCount;

        private static bool EligibleRecipient(SquadUnit unit) => unit != null && !unit.HasExtracted &&
            unit.Inventory != null && unit.TryGetComponent<Combatant>(out var actor) && actor.Alive;

        private SquadUnit NextRecipient(SquadUnit current)
        {
            var units = command.SquadMembers;
            int index = -1;
            for (int i = 0; i < units.Count; i++) if (units[i] == current) index = i;
            for (int offset = 1; offset <= units.Count; offset++)
            {
                var unit = units[(index + offset) % units.Count];
                if (unit != inspectedUnit && EligibleRecipient(unit)) return unit;
            }
            return null;
        }

        private string RecipientLabel()
        {
            var transfer = pendingMove is { IsTransfer: true } ? pendingMove : null;
            var target = transfer?.Recipient ?? recipient;
            for (int i = 0; target != null && i < command.SquadMembers.Count; i++)
            {
                if (command.SquadMembers[i] != target) continue;
                string name = $"{i + 1}. {target.name}";
                return transfer == null ? UiText.Get("InventoryCycleRecipient", name) :
                    UiText.Get("InventoryConfirmRecipient", name, target.Inventory.Count(transfer.Item.Definition.Id));
            }
            return UiText.Get("InventoryNoRecipient");
        }

        private void CycleRecipient()
        {
            if (pendingMove != null) return;
            recipient = NextRecipient(recipient);
            RefreshInventoryPanel();
            UnityEngine.EventSystems.EventSystem.current?.SetSelectedGameObject(null);
        }

        private void BeginInventoryDrag(int slot)
        {
            lastDragFrame = Time.frameCount;
            var item = inventorySubject?.ItemForInventoryUi(slot);
            if (item == null || pendingMove != null || healthSubject?.ActionBlocked != false ||
                inventorySubject.IsUsing || !command.AcceptsWorldInput) return;
            bool split = input.QueueModifierHeld;
            inventoryDrag = new InventoryMove
            {
                Source = inspectedUnit, Item = item, Slot = slot, SelectQuantity = split,
                Stack = item == inventorySubject.DisplayEquipment ? null : inventorySubject.ItemsAt(slot).ToArray()
            };
            ShowInventoryDragCaption("InventoryWorldDragTarget");
        }

        private void ShowInventoryDragCaption(string label)
        {
            if (inventoryDragCaption == null) return;
            inventoryDragCaption.gameObject.SetActive(label != null);
            if (label != null) inventoryDragCaption.text = UiText.Get(label);
        }

        internal bool CancelInventoryDrag()
        {
            if (inventoryDrag == null) return false;
            inventoryDrag = null;
            lastDragFrame = Time.frameCount;
            ShowInventoryDragCaption(null);
            return true;
        }

        private void PreviewInventoryDrag(Vector2 position)
        {
            var request = inventoryDrag;
            if (request == null || request.Source != inspectedUnit) return;
            if (!request.Matches(inventorySubject))
            {
                ShowInventoryDragCaption("InventoryWorldDragUnavailable");
                return;
            }
            if (!input.TryReadInventoryDropPoint(position, out var target, out var ground))
            {
                ShowInventoryDragCaption("InventoryWorldDragTarget");
                return;
            }
            bool valid = target == null
                ? command.ActiveEncounter.TryResolveInventoryDrop(request.Source, ground, out _)
                : command.ActiveEncounter.InventoryTransferAccess(request.Source, target, request.Slot) == null &&
                    inventorySubject.CanTransferTo(target.Inventory, request.Slot, request.SelectQuantity ? 1 : request.Quantity);
            ShowInventoryDragCaption(!valid ? "InventoryWorldDragUnavailable" :
                target == null ? "InventoryWorldDragDrop" : "InventoryWorldDragTransfer");
        }

        private void EndInventoryDrag(Vector2 position)
        {
            lastDragFrame = Time.frameCount;
            var request = inventoryDrag;
            inventoryDrag = null;
            ShowInventoryDragCaption(null);
            if (request == null || request.Source != inspectedUnit) return;
            if (!request.Matches(inventorySubject))
            {
                ShowSupplyResult(SupplyActionResult.TransferUnavailable);
                return;
            }
            if (Contains(recipientZone, position))
            {
                if (recipient == null) return;
                request.Recipient = recipient;
                request.IsTransfer = true;
            }
            else if (!Contains(dropZone, position))
            {
                if ((request.Item.Definition.Kind == ItemKind.Part || request.Item.Definition.CanMountInDisplaySlot) &&
                    Contains(inventoryButtons[UnitInventory.PrimarySlot], position))
                    request.TargetSlot = UnitInventory.PrimarySlot;
                for (int i = 0; i < UnitInventory.GeneralSlots; i++)
                    if (Contains(inventoryButtons[i], position)) { request.TargetSlot = i; break; }
                if (request.TargetSlot == request.Slot) return;
                if (request.TargetSlot < 0)
                {
                    if (!input.TryReadInventoryDropPoint(position, out var target, out var ground)) return;
                    if (target != null)
                    {
                        request.Recipient = target;
                        request.IsTransfer = true;
                    }
                    else if (command.ActiveEncounter.TryResolveInventoryDrop(request.Source, ground, out _))
                        request.Ground = ground;
                    else
                    {
                        ShowSupplyResult(SupplyActionResult.TransferUnavailable);
                        return;
                    }
                }
            }
            pendingMove = request;
            int quantity = request.Quantity;
            if (!request.SelectQuantity || quantity == 1) FinishInventoryMove(quantity);
            else
            {
                if (matchInventoryDock != null && !input.InventoryShown)
                {
                    input.OpenDetailedInventory();
                    RefreshInventoryVisibility();
                }
                quantityField.SetTextWithoutNotify("1");
                RefreshInventoryPanel();
                quantityField.ActivateInputField();
            }
        }

        private static bool Contains(Button button, Vector2 point) =>
            button.gameObject.activeInHierarchy &&
            RectTransformUtility.RectangleContainsScreenPoint((RectTransform)button.transform, point);

        private string QuantityMoveBlock(int quantity)
        {
            var request = pendingMove;
            if (request == null || request.Source != inspectedUnit ||
                !request.Matches(inventorySubject) ||
                healthSubject.ActionBlocked || inventorySubject.IsUsing || !command.AcceptsWorldInput)
                return "InventoryConfirmUnavailable";

            if (quantity <= 0 || quantity > request.Quantity) return "InventoryConfirmAmount";
            if (request.IsTransfer)
            {
                var blocked = command.ActiveEncounter.InventoryTransferAccess(request.Source, request.Recipient, request.Slot);
                return blocked switch
                {
                    SupplyActionResult.TransferTooFar => "InventoryConfirmTooFar",
                    SupplyActionResult.TransferDifferentFloor => "InventoryConfirmDifferentFloor",
                    SupplyActionResult.TransferPathBlocked => "InventoryConfirmPathBlocked",
                    not null => "InventoryConfirmUnavailable",
                    _ => inventorySubject.CanTransferTo(request.Recipient.Inventory, request.Slot, quantity)
                        ? null : "InventoryConfirmNoSpace"
                };
            }

            if (request.Ground is Vector3 point && !command.ActiveEncounter.TryResolveInventoryDrop(request.Source, point, out _))
                return "InventoryWorldDragUnavailable";

            return request.TargetSlot is >= 0 and < UnitInventory.GeneralSlots &&
                !inventorySubject.CanMoveGeneral(request.Slot, request.TargetSlot, quantity)
                ? "InventoryConfirmStack" : null;
        }

        private void RefreshQuantityConfirmation()
        {
            string blocked = pendingMove == null ? null :
                int.TryParse(quantityField.text, out int amount) ? QuantityMoveBlock(amount) : "InventoryConfirmAmount";
            applyQuantity.interactable = blocked == null;
            string text = UiText.Get(blocked ?? "InventoryConfirm");
            if (applyLabel.text != text) applyLabel.text = text;
        }

        private void FinishInventoryMove(int quantity)
        {
            var request = pendingMove;
            pendingMove = null;
            if (request == null) return;
            if (request.Source != inspectedUnit || !request.Matches(inventorySubject))
            {
                ShowSupplyResult(SupplyActionResult.TransferUnavailable);
                RefreshInventoryPanel();
                return;
            }
            var result = request.IsTransfer
                ? command.TransferInventory(request.Source, request.Recipient, request.Slot, quantity)
                : request.TargetSlot >= 0
                    ? command.MoveInventory(request.Source, request.Slot, request.TargetSlot, quantity)
                    : command.DropInventory(request.Source, request.Slot, quantity, request.Ground);
            ShowSupplyResult(result);
            RefreshInventoryPanel();
        }
    }
}
