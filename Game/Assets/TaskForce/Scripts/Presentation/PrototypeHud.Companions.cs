using UnityEngine;
using UnityEngine.UI;

namespace TaskForce.Rts
{
    public sealed partial class PrototypeHud
    {
        private RectTransform companionWorkPanel;
        private Button companionWorkToggle, companionPrevious, companionNext, companionRepair, companionStop, companionPickup;
        private Text companionWorkToggleLabel, companionWorkTitle, companionWorkNotice, companionResourceFlow;
        private Text companionRepairLabel, companionStopLabel, companionPickupLabel;
        private readonly Button[] companionCargoSlots = new Button[UnitInventory.CargoSlots];
        private readonly Text[] companionCargoLabels = new Text[UnitInventory.CargoSlots];
        private readonly System.Guid?[] companionCargoItemIds = new System.Guid?[UnitInventory.CargoSlots];

        private void CreateCompanionWorkPanel()
        {
            companionWorkToggle = CreateHudButton(skillPanel, "Support Companion Work", 6, out companionWorkToggleLabel, 328, 112);
            companionWorkToggle.onClick.AddListener(input.ToggleCompanionWorkPanel);
            companionWorkToggle.gameObject.SetActive(false);

            companionWorkPanel = CreatePanel("Support Companion Work Panel", skillPanel, new Vector2(.5f, 0),
                new Vector2(0, -10), new Vector2(448, 102));
            companionWorkPanel.pivot = new Vector2(.5f, 1);
            companionPrevious = CreateHudButton(companionWorkPanel, "Previous Companion", 5, out var previousLabel, 8, 36);
            companionPrevious.onClick.AddListener(() => input.StepCompanionSelection(-1));
            previousLabel.text = "‹";
            companionNext = CreateHudButton(companionWorkPanel, "Next Companion", 5, out var nextLabel, 404, 36);
            companionNext.onClick.AddListener(() => input.StepCompanionSelection(1));
            nextLabel.text = "›";
            companionWorkTitle = CreateLabel("Support Companion Status", companionWorkPanel, 49, 9, 349);
            companionWorkTitle.fontSize = 13;
            companionWorkTitle.alignment = TextAnchor.MiddleCenter;
            companionRepair = CreateHudButton(companionWorkPanel, "Choose Companion Installation", 38, out companionRepairLabel, 8, 212);
            companionRepair.onClick.AddListener(input.AimCompanionRepair);
            companionStop = CreateHudButton(companionWorkPanel, "Stop Companion Repair", 38, out companionStopLabel, 228, 212);
            companionStop.onClick.AddListener(input.StopCompanionRepair);
            companionPickup = CreateHudButton(companionWorkPanel, "Choose Companion Pickup", 38, out companionPickupLabel, 8, 105);
            companionPickup.onClick.AddListener(input.AimCargoPickup);
            for (int i = 0; i < companionCargoSlots.Length; i++)
            {
                int slot = i;
                var button = CreateHudButton(companionWorkPanel, "Give Companion Slot " + (slot + 1), 38,
                    out companionCargoLabels[slot], 120 + slot * 162, 158);
                button.onClick.AddListener(() => input.AimCargoTransfer(slot, companionCargoItemIds[slot]));
                companionCargoSlots[slot] = button;
            }

            companionWorkNotice = CreateLabel("Support Companion Feedback", companionWorkPanel, 10, 75, 428);
            companionWorkNotice.fontSize = 13;
            companionResourceFlow = CreateLabel("Support Companion Resource Flow", companionWorkPanel, 10, 97, 428);
            companionResourceFlow.fontSize = 13;
            companionWorkPanel.gameObject.SetActive(false);
        }

        private void RefreshCompanionWorkPanel()
        {
            bool hasCompanions = input.HasSupportCompanions;
            companionWorkToggle.gameObject.SetActive(hasCompanions && !input.ChoosingEngineerCompanion);
            companionWorkToggleLabel.text = UiText.Get("CompanionWork");
            if (matchInventoryDock != null)
                PositionTop(skillStatus.rectTransform, 10, 104, 314, companionWorkToggle.gameObject.activeSelf ? 28 : 50);
            else
                PositionTop(skillStatus.rectTransform, 125, 8, hasCompanions ? 197 : 315, 32);

            var repair = input.SelectedRepairCompanion;
            var cargo = input.SelectedCargoCompanion;
            companionWorkPanel.gameObject.SetActive(!input.ChoosingEngineerCompanion && (repair != null || cargo != null));
            if (!companionWorkPanel.gameObject.activeSelf) return;

            companionPrevious.interactable = companionNext.interactable =
                command.ActiveEncounter.RepairCompanions.Count + command.ActiveEncounter.CargoCompanions.Count > 1;
            string notice = input.CompanionNotice ?? (repair?.Approaching == true ? "InstallationApproachingRepair" :
                repair?.Installation != null ? "CompanionRepairStarted" : null);
            companionWorkNotice.text = notice == null ? "" : UiText.Get(notice);
            string owner = (repair != null ? repair.Owner : cargo.Owner).name;
            companionWorkTitle.text = repair != null
                ? UiText.Get("CompanionRepairStatus", owner, repair.Health, RepairCompanion.MaximumHealth,
                    repair.Energy, RepairCompanion.MaximumEnergy)
                : UiText.Get("CompanionCargoStatus", owner, cargo.Health, CargoCompanion.MaximumHealth);
            companionWorkTitle.text = input.CompanionSelectionOrdinal + ". " + companionWorkTitle.text;

            var flow = repair?.ResourceFlow ?? default;
            bool showFlow = flow.Energy != 0;
            companionResourceFlow.gameObject.SetActive(showFlow);
            companionWorkPanel.sizeDelta = new Vector2(448, showFlow ? 124 : 102);
            if (showFlow)
                companionResourceFlow.text = flow.Health > 0
                    ? UiText.Get("CompanionRepairFlow", flow.Health, -flow.Energy)
                    : UiText.Get("CompanionRecoveryFlow", flow.Energy);

            companionRepair.gameObject.SetActive(repair != null);
            companionStop.gameObject.SetActive(repair != null);
            companionStop.interactable = repair?.Installation != null || input.AimingCompanionWork;
            companionRepairLabel.text = UiText.Get("CompanionRepairAction");
            companionStopLabel.text = UiText.Get("CompanionStopAction");
            companionPickup.gameObject.SetActive(cargo != null);
            companionPickupLabel.text = UiText.Get("CompanionPickupAction");
            for (int slot = 0; slot < companionCargoSlots.Length; slot++)
            {
                var item = cargo?.Inventory.At(slot);
                companionCargoItemIds[slot] = item?.InstanceId;
                var button = companionCargoSlots[slot];
                button.gameObject.SetActive(cargo != null);
                button.interactable = item != null;
                companionCargoLabels[slot].text = item == null ? UiText.Get("InventorySlotEmpty") :
                    UiText.Get("CompanionCargoSlot", UiText.ItemName(item.Definition), cargo.Inventory.Quantity(slot));
            }
        }
    }
}
