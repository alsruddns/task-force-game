using UnityEngine;
using UnityEngine.UI;

namespace TaskForce.Rts
{
    public sealed partial class PrototypeHud
    {
        private RectTransform inventoryPanel;
        private Text inventoryTitle, dropPrimaryLabel, dropArmorLabel;
        private Button dropPrimary, dropArmor, recipientZone, dropZone, sortSupplies, applyQuantity, cancelQuantity;
        private Text summary, burden, recipientLabel, dropLabel, sortLabel, dragHint, applyLabel, cancelLabel, quantityHint;
        private InputField quantityField;
        private readonly Button[] inventoryButtons = new Button[UnitInventory.SlotCount];
        private readonly Text[] inventoryLabels = new Text[UnitInventory.SlotCount];

        private void CreateInventoryPanel(Transform canvas)
        {
            if (!command.IsMapPreview) return;
            inventoryPanel = CreatePanel("Inventory Panel", canvas, Vector2.zero, new Vector2(12, 12), new Vector2(354, 340));
            inventoryTitle = CreateLabel("Inventory Title", inventoryPanel, 12, 6, 330);
            inventoryTitle.fontStyle = FontStyle.Bold;
            summary = CreateLabel("Squad Supply", inventoryPanel, 12, 27, 330);
            burden = CreateLabel("Inventory Burden", inventoryPanel, 12, 48, 330);
            for (int i = 0; i < inventoryLabels.Length; i++)
            {
                int slot = i;
                var button = inventoryButtons[i] = CreateHudButton(inventoryPanel, $"Inventory F{i + 1}", 73 + i / 2 * 32,
                    out inventoryLabels[i], 12 + i % 2 * 168, 162);
                button.onClick.AddListener(() =>
                {
                    if (lastDragFrame != Time.frameCount && inventoryDrag == null && pendingMove == null)
                        ShowSupplyResult(command.UseInventorySlot(slot));
                });
                var drag = button.gameObject.AddComponent<InventoryDragSource>();
                drag.Begin = () => BeginInventoryDrag(slot);
                drag.End = EndInventoryDrag;
            }
            dropPrimary = CreateHudButton(inventoryPanel, "Drop Primary Button", 204, out dropPrimaryLabel, 12, 162);
            dropArmor = CreateHudButton(inventoryPanel, "Drop Armor Button", 204, out dropArmorLabel, 180, 162);
            dropPrimary.onClick.AddListener(() => ShowSupplyResult(command.DropEquipment(UnitInventory.PrimarySlot)));
            dropArmor.onClick.AddListener(() => ShowSupplyResult(command.DropEquipment(UnitInventory.ArmorSlot)));
            recipientZone = CreateHudButton(inventoryPanel, "Inventory Recipient", 236, out recipientLabel, 12, 162);
            recipientZone.onClick.AddListener(CycleRecipient);
            dropZone = CreateHudButton(inventoryPanel, "Inventory Ground Drop", 236, out dropLabel, 180, 162);
            sortSupplies = CreateHudButton(inventoryPanel, "Inventory Sort", 268, out sortLabel, 12, 162);
            sortSupplies.onClick.AddListener(() => ShowSupplyResult(command.SortInventory()));
            dragHint = CreateLabel("Inventory Drag Hint", inventoryPanel, 12, 301, 337);
            CreateQuantityControls();
            inventoryPanel.gameObject.SetActive(false);
        }

        private void CreateQuantityControls()
        {
            var field = CreatePanel("Inventory Quantity", inventoryPanel, Vector2.zero, Vector2.zero, Vector2.zero);
            PositionTop(field, 12, 300, 112, 28);
            quantityField = field.gameObject.AddComponent<InputField>();
            quantityField.targetGraphic = field.GetComponent<Image>();
            quantityField.contentType = InputField.ContentType.IntegerNumber;
            quantityField.textComponent = CreateLabel("Value", field, 8, 2, 96);
            quantityHint = CreateLabel("Placeholder", field, 8, 2, 96);
            quantityField.placeholder = quantityHint;
            applyQuantity = CreateHudButton(inventoryPanel, "Inventory Apply Quantity", 300, out applyLabel, 133, 101);
            cancelQuantity = CreateHudButton(inventoryPanel, "Inventory Cancel Quantity", 300, out cancelLabel, 241, 101);
            applyQuantity.onClick.AddListener(() =>
            {
                if (int.TryParse(quantityField.text, out int amount)) FinishInventoryMove(amount);
            });
            cancelQuantity.onClick.AddListener(() => { pendingMove = null; RefreshInventoryPanel(); });
        }

        private void RefreshInventoryPanel()
        {
            if (inventoryPanel == null) return;
            bool active = inventorySubject?.HasEquipmentSlots == true && healthSubject != null && healthSubject.Alive;
            if (!active || pendingMove?.Source != inspectedUnit) pendingMove = null;
            inventoryPanel.gameObject.SetActive(selection.Selected.Count > 0 && command.AcceptsWorldInput);
            inventoryTitle.text = UiText.Get("InventoryTitle");
            int total = 0, reserves = 0;
            foreach (var unit in command.SquadMembers)
            {
                if (!EligibleRecipient(unit)) continue;
                total += unit.Inventory.StoredSupplyCount;
                reserves += unit.Inventory.ReserveCount;
            }
            summary.text = UiText.Get("InventorySummary", total, reserves);
            burden.text = !active ? UiText.Get("InventoryChooseSource") :
                inventorySubject.Overload > 0 ? UiText.Get("InventorySummaryOver", inventorySubject.Overload, healthSubject.WalkSpeed) :
                inventorySubject.ReserveCount == 0 ? UiText.Get("InventoryLow") : "";
            foreach (var button in inventoryButtons) button.gameObject.SetActive(active);
            dropPrimary.gameObject.SetActive(active);
            dropArmor.gameObject.SetActive(active);
            recipientZone.gameObject.SetActive(active);
            dropZone.gameObject.SetActive(active);
            sortSupplies.gameObject.SetActive(active);
            dragHint.gameObject.SetActive(active && pendingMove == null);
            bool splitting = active && pendingMove != null;
            quantityField.gameObject.SetActive(splitting);
            applyQuantity.gameObject.SetActive(splitting);
            cancelQuantity.gameObject.SetActive(splitting);
            inventoryPanel.sizeDelta = new Vector2(354, active ? 340 : 75);
            if (!active) return;
            if (!EligibleRecipient(recipient) || recipient == inspectedUnit) recipient = NextRecipient(null);
            recipientLabel.text = RecipientLabel();
            dropLabel.text = UiText.Get("InventoryDropStack");
            sortLabel.text = UiText.Get("InventorySort");
            dragHint.text = UiText.Get("InventoryDragHint");
            quantityHint.text = UiText.Get("InventoryQuantity");
            applyLabel.text = UiText.Get("InventoryConfirm");
            cancelLabel.text = UiText.Get("InventoryCancel");
            dropPrimaryLabel.text = UiText.Get("InventoryDropPrimary");
            dropArmorLabel.text = UiText.Get("InventoryDropArmor");
            bool canDrop = !healthSubject.ActionBlocked && !inventorySubject.IsUsing;
            dropPrimary.interactable = canDrop && inventorySubject.At(UnitInventory.PrimarySlot) != null;
            dropArmor.interactable = canDrop && inventorySubject.At(UnitInventory.ArmorSlot) != null;
            for (int slot = 0; slot < inventoryLabels.Length; slot++)
                inventoryLabels[slot].text = $"F{slot + 1}  {DescribeInventorySlot(slot)}";
        }

        private string DescribeInventorySlot(int slot)
        {
            var item = inventorySubject.At(slot);
            if (item == null) return UiText.Get("InventoryEmpty");
            string name = UiText.Get(item.Definition.LabelKey);
            return item.Definition.Kind switch
            {
                ItemKind.Primary => UiText.Get("InventoryLoaded", name, item.LoadedMagazines),
                ItemKind.MagazineBox => UiText.Get("InventoryBoxContents", name, item.BoxCount, UnitInventory.BoxCapacity),
                ItemKind.Armor when item.Definition.ActiveEffectPending => UiText.Get("InventoryArmorPending", name),
                ItemKind.Armor => UiText.Get("InventoryArmor", name, item.Definition.Level),
                _ => UiText.Get("InventoryStack", name, inventorySubject.Quantity(slot))
            };
        }
    }
}
