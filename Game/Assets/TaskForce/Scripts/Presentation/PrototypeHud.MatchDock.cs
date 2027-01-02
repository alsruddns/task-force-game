using UnityEngine;
using UnityEngine.UI;

namespace TaskForce.Rts
{
    public sealed partial class PrototypeHud
    {
        private const float DockLeft = 208;
        private const float CommandWidth = 334, DockGap = 12;
        private RectTransform matchInventoryDock, dockTraitPanel;
        private Text selectedPortrait, selectedStats, dockTraits, dockMagazineDetail;
        private float nextDockRefresh;

        private void CreateMatchDock(Transform canvas)
        {
            if (!command.HasMapSettlement) return;

            squadPanel.anchorMin = squadPanel.anchorMax = squadPanel.pivot = Vector2.zero;
            squadPanel.anchoredPosition = new Vector2(DockLeft, 12);
            PositionTop(selectedText.rectTransform, 86, 8, 110, 21);
            attributeInvestmentButton = CreateHudButton(squadPanel, "Attribute Investment Button", 6, out var apLabel, 201, 52);
            apLabel.text = "AP";
            attributeInvestmentButton.onClick.AddListener(() => ToggleAttributeInvestment());
            PositionTop((RectTransform)detailsButton.transform, 260, 6, 90, 26);
            PositionTop(memberText.rectTransform, 86, 28, 262, 20);
            PositionTop(suppliesText.rectTransform, 86, 48, 262, 20);
            PositionTop(sprintText.rectTransform, 86, 78, 165, 17);
            PositionTop(sprintBar, 86, 97, 138, 4);
            PositionTop(infectionText.rectTransform, 86, 102, 264, 18);
            PositionTop(statusText.rectTransform, 12, 130, 338, 34);
            selectedPortrait = CreateLabel("Selected member portrait placeholder", squadPanel, 12, 33, 65);
            selectedPortrait.alignment = TextAnchor.MiddleCenter;
            selectedPortrait.fontSize = 19;
            PositionTop(selectedPortrait.rectTransform, 8, 24, 72, 64);
            selectedStats = CreateLabel("Selected member game stats", squadPanel, 252, 9, 246);
            selectedStats.fontSize = 12;
            PositionTop(selectedStats.rectTransform, 86, 63, 264, 18);

            if (disasterMap != null)
            {
                disasterMap.anchorMin = disasterMap.anchorMax = disasterMap.pivot = Vector2.zero;
                disasterMap.anchoredPosition = new Vector2(12, 12);
            }

            matchInventoryDock = CreatePanel("Combat Inventory Dock", canvas, new Vector2(1, 0),
                new Vector2(-CommandWidth - DockGap * 2, 12), new Vector2(318, 166));
            inventoryPanel.anchorMin = inventoryPanel.anchorMax = inventoryPanel.pivot = new Vector2(1, 0);
            inventoryPanel.anchoredPosition = new Vector2(-CommandWidth - DockGap * 2, 184);
            inventoryPanel.sizeDelta = new Vector2(354, 424);
            input.CloseDetailedInventoryByDefault();
            var inventoryDetails = CreateHudButton(matchInventoryDock, "Combat Inventory Details", 4, out dockInventoryLabel, 207, 102);
            inventoryDetails.onClick.AddListener(input.ToggleInventory);
            for (int i = 0; i < inventoryButtons.Length; i++)
            {
                var slot = (RectTransform)inventoryButtons[i].transform;
                slot.SetParent(matchInventoryDock, false);
                PositionTop(slot, 10 + i % 2 * 150, 32 + i / 2 * 32, 147, 28);
            }

            inventoryDragCaption = CreateLabel("Inventory World Drop Preview", matchInventoryDock, 8, -30, 300);
            inventoryDragCaption.raycastTarget = false;
            inventoryDragCaption.gameObject.SetActive(false);

            var inventoryTooltip = (RectTransform)inventoryDamageTooltip.transform.parent;
            inventoryTooltip.SetParent(matchInventoryDock, false);
            inventoryTooltip.anchorMin = inventoryTooltip.anchorMax = Vector2.up;
            inventoryTooltip.pivot = Vector2.zero;
            inventoryTooltip.anchoredPosition = new Vector2(6, 4);

            skillPanel.anchorMin = skillPanel.anchorMax = skillPanel.pivot = new Vector2(1, 0);
            skillPanel.anchoredPosition = new Vector2(-12, 12);
            skillPanel.sizeDelta = new Vector2(CommandWidth, 166);
            for (int i = 0; i < skillSlots.Length; i++)
            {
                var button = (RectTransform)skillSlots[i].transform.parent;
                PositionTop(button, 8 + i * 64, 42, 62, 58);
                PositionTop(skillSlots[i].rectTransform, 4, 3, 54, 52);
                skillSlots[i].resizeTextForBestFit = true;
                skillSlots[i].resizeTextMinSize = 9;
                skillSlots[i].resizeTextMaxSize = 12;
            }
            var training = (RectTransform)skillMode.transform.parent;
            PositionTop(training, 264, 42, 62, 58);
            PositionTop(skillMode.rectTransform, 4, 3, 54, 52);
            skillMode.resizeTextForBestFit = true;
            skillMode.resizeTextMinSize = 9;
            skillMode.resizeTextMaxSize = 12;
            PositionTop(skillStatus.rectTransform, 10, 104, 314, 50);
            ReparentTop(magazineStatus, matchInventoryDock, 12, 7, 187, 22);
            dockMagazineDetail = CreateLabel("Magazine details", inventoryPanel, 12, 396, 330);
            dockMagazineDetail.fontSize = 12;
            PositionTop(dockMagazineDetail.rectTransform, 12, 396, 330, 24);
            CreateDockCommandTabs();
            ReparentTop(combatStats, detailsPanel, 8, 49, 480, 18);
            ReparentTop(traitStatus, detailsPanel, 8, 67, 480, 18);
            ReparentTop(supportStatStatus, detailsPanel, 8, 85, 480, 18);
            PositionTop((RectTransform)clearMalfunction.transform, 184, 134, 141, 26);
            foreach (var badge in receivedAuraBadges) badge.transform.SetParent(squadPanel, false);
            PlaceAboveSkillRow(trainingTooltipPanel);
            PlaceAboveSkillRow(companionPicker);
            PlaceAboveSkillRow(sniperModePicker);
            PlaceAboveSkillRow(companionWorkPanel);
            PositionTop((RectTransform)companionWorkToggle.transform, 10, 134, 126, 26);
            cameraTools.anchoredPosition = new Vector2(-12, -173);
        }

        private void CreateDockCommandTabs()
        {
            var use = CreateHudButton(skillPanel, "Command Use tab", 7, out dockUseLabel, 8, 102);
            var invest = CreateHudButton(skillPanel, "Command Invest tab", 7, out dockInvestLabel, 116, 102);
            var traits = CreateHudButton(skillPanel, "Command Traits tab", 7, out dockTraitsLabel, 224, 102);
            dockTraitPanel = CreatePanel("Read-only command traits", skillPanel, Vector2.zero,
                Vector2.zero, new Vector2(326, 80));
            PlaceAboveSkillRow(dockTraitPanel);
            dockTraits = CreateLabel("Current command traits", dockTraitPanel, 10, 8, 306);
            PositionTop(dockTraits.rectTransform, 10, 8, 306, 64);
            dockTraits.horizontalOverflow = HorizontalWrapMode.Wrap;
            dockTraitPanel.gameObject.SetActive(false);
            use.onClick.AddListener(() => { CloseSkillInvestment(); dockTraitPanel.gameObject.SetActive(false); });
            invest.onClick.AddListener(() => { dockTraitPanel.gameObject.SetActive(false); if (!SkillInvestmentOpen) ToggleSkillInvestment(); });
            traits.onClick.AddListener(() =>
            {
                CloseSkillInvestment();
                dockTraitPanel.gameObject.SetActive(!dockTraitPanel.gameObject.activeSelf);
            });
        }

        private Text dockUseLabel, dockInvestLabel, dockTraitsLabel, dockInventoryLabel;

        private void PlaceAboveSkillRow(RectTransform panel)
        {
            panel.anchorMin = panel.anchorMax = Vector2.one;
            panel.pivot = Vector2.right;
            panel.anchoredPosition = new Vector2(0, 6);
        }

        private static void ReparentTop(Text text, RectTransform parent, float x, float y, float width, float height)
        {
            text.transform.SetParent(parent, false);
            PositionTop(text.rectTransform, x, y, width, height);
        }

        internal static string DockPortraitText(string name)
        {
            if (string.IsNullOrWhiteSpace(name)) return "–";
            return System.Globalization.StringInfo.GetNextTextElement(name.Trim());
        }

        internal static string DockClockText(WorldClock clock, bool korean) =>
            (clock.IsNight ? "☾ " : "☀ ") + FormatWorldTime(clock, korean);

        private void RefreshMatchDock()
        {
            if (matchInventoryDock == null || Time.unscaledTime < nextDockRefresh) return;
            nextDockRefresh = Time.unscaledTime + .1f;
            dockInventoryLabel.text = UiText.Get("InventoryTitle");
            dockUseLabel.text = UiText.Get("HudDockUse");
            dockInvestLabel.text = UiText.Get("HudDockInvest");
            dockTraitsLabel.text = UiText.Get("HudDockTraits");
            if (SkillInvestmentOpen || !command.AcceptsWorldInput) dockTraitPanel.gameObject.SetActive(false);
            var actor = healthSubject;
            if (dockTraitPanel.gameObject.activeSelf)
            {
                var text = new System.Text.StringBuilder(string.IsNullOrWhiteSpace(traitStatus.text)
                    ? UiText.Get("HudDockNoTraits") : traitStatus.text);
                if (actor?.RunTraits is { } run)
                    for (int slot = 0; slot < CommonTraits.Slots; slot++)
                        if (run.PassiveDescription(slot, UiText.IsKorean) is { } description)
                            text.AppendLine().Append(description);
                dockTraits.text = text.ToString();
                float height = Mathf.Max(64, dockTraits.preferredHeight);
                dockTraits.rectTransform.sizeDelta = new Vector2(306, height);
                dockTraitPanel.sizeDelta = new Vector2(326, height + 16);
            }
            bool visible = actor != null && actor.Alive;
            selectedPortrait.text = visible ? $"◯ {DockPortraitText(inspectedUnit.name)}" : "◯";
            if (!visible)
            {
                selectedStats.text = "";
                return;
            }
            var attack = actor.BasicAttackStat;
            selectedStats.text = UiText.Get(actor.BasicAttackStatBonus > 0 ? "HudDockBasicAttackStats" : "HudDockStats",
                attack.Minimum, attack.Maximum, actor.Defense, actor.WalkSpeed);
        }
    }
}
