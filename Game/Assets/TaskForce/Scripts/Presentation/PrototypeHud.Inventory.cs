using UnityEngine;
using UnityEngine.UI;

namespace TaskForce.Rts
{
    public sealed partial class PrototypeHud
    {
        private RectTransform inventoryPanel;
        private Text inventoryTitle, dropPrimaryLabel, dropArmorLabel;
        private Button dropPrimary, dropArmor;
        private readonly Text[] inventoryLabels = new Text[UnitInventory.SlotCount];

        private void CreateInventoryPanel(Transform canvas)
        {
            if (!command.IsMapPreview) return;
            inventoryPanel = CreatePanel("Inventory Panel", canvas, Vector2.zero, new Vector2(12, 12), new Vector2(354, 208));
            inventoryTitle = CreateLabel("Inventory Title", inventoryPanel, 12, 6, 330);
            inventoryTitle.fontStyle = FontStyle.Bold;
            for (int i = 0; i < inventoryLabels.Length; i++)
            {
                int slot = i;
                var button = CreateHudButton(inventoryPanel, $"Inventory F{i + 1}", 34 + i / 2 * 32,
                    out inventoryLabels[i], 12 + i % 2 * 168, 162);
                button.onClick.AddListener(() => ShowSupplyResult(command.UseInventorySlot(slot)));
            }
            dropPrimary = CreateHudButton(inventoryPanel, "Drop Primary Button", 170, out dropPrimaryLabel, 12, 162);
            dropArmor = CreateHudButton(inventoryPanel, "Drop Armor Button", 170, out dropArmorLabel, 180, 162);
            dropPrimary.onClick.AddListener(() => ShowSupplyResult(command.DropEquipment(UnitInventory.PrimarySlot)));
            dropArmor.onClick.AddListener(() => ShowSupplyResult(command.DropEquipment(UnitInventory.ArmorSlot)));
            inventoryPanel.gameObject.SetActive(false);
        }

        private void RefreshInventoryPanel()
        {
            if (inventoryPanel == null) return;
            bool active = inventorySubject?.HasEquipmentSlots == true && healthSubject != null && healthSubject.Alive;
            inventoryPanel.gameObject.SetActive(active);
            if (!active) return;
            inventoryTitle.text = UiText.Get("InventoryTitle");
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
                ItemKind.Armor when item.Definition.ActiveEffectPending => UiText.Get("InventoryArmorPending", name),
                ItemKind.Armor => UiText.Get("InventoryArmor", name, item.Definition.Level),
                _ => UiText.Get("InventoryStack", name, inventorySubject.Quantity(slot))
            };
        }
    }
}
