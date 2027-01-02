using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;

namespace TaskForce.Rts
{
    public sealed partial class PrototypeHud
    {
        internal bool IsInventoryQuantityField(InputField field) =>
            field != null && field == quantityField && pendingMove != null && field.gameObject.activeInHierarchy;

        internal bool CloseInventoryInteraction()
        {
            if (CancelInventoryDrag()) return true;
            if (IsInventoryQuantityField(quantityField))
            {
                CancelInventoryQuantity();
                return true;
            }
            if (alliedSuppliesPanel?.gameObject.activeInHierarchy == true)
            {
                alliedSuppliesPanel.gameObject.SetActive(false);
                return true;
            }
            if (automaticPickupPanel?.gameObject.activeInHierarchy == true)
            {
                automaticPickupPanel.gameObject.SetActive(false);
                return true;
            }
            if (storagePanel?.gameObject.activeInHierarchy != true) return false;
            openStorage = null;
            RefreshStoragePanel();
            return true;
        }

        internal void CancelInventoryPointerInteraction()
        {
            CancelInventoryDrag();
            if (pendingMove != null) CancelInventoryQuantity();
        }

        private void CancelInventoryQuantity()
        {
            pendingMove = null;
            var events = EventSystem.current;
            if (events != null && events.currentSelectedGameObject == quantityField.gameObject)
                events.SetSelectedGameObject(null);
            RefreshInventoryPanel();
        }

        private RectTransform inventoryPanel, automaticPickupPanel;
        private Button automaticPickupOpen;
        private Text automaticPickupOpenLabel, automaticPickupToggleLabel, automaticPickupCloseLabel, automaticPickupHint;
        private Text[] automaticPickupLabels;
        private (bool Enabled, uint Items, bool Korean)? shownAutomaticPickup;
        private Text inventoryTitle, dropPrimaryLabel, dropArmorLabel, medicalKitEffectLabel;
        private int medicalKitEffectSeconds;
        private Button dropPrimary, dropArmor, recipientZone, dropZone, sortSupplies, applyQuantity, cancelQuantity;
        private Text summary, burden, recipientLabel, dropLabel, sortLabel, dragHint, applyLabel, cancelLabel, quantityHint;
        private InputField quantityField;
        private Button detachPart;
        private Text detachLabel, partsLabel;
        private PartClass? displayedPart;
        private (ItemInstance Item, int Temporary, int Cooldown) armorStatus;
        private static readonly PartClass[] PartSlots = (PartClass[])System.Enum.GetValues(typeof(PartClass));
        private readonly int[] supportCooldowns = new int[UnitInventory.GeneralSlots];
        private float shownNightVisionSight;
        private readonly Button[] inventoryButtons = new Button[UnitInventory.SlotCount];
        private readonly Text[] inventoryLabels = new Text[UnitInventory.SlotCount];
        private readonly Text[] inventoryDamageBadges = new Text[UnitInventory.SlotCount];
        private Text inventoryDamageTooltip;
        private int? hoveredDamageSlot;
        private (ItemDefinition Definition, bool Mounted, string Role, int StackLimit, int TreatmentHealing, bool Korean)?
            shownInventoryTooltip;

        private void CreateInventoryPanel(Transform canvas)
        {
            if (!command.IsMapPreview) return;
            inventoryPanel = CreatePanel("Inventory Panel", canvas, Vector2.zero, new Vector2(12, 12), new Vector2(354, 340));
            inventoryTitle = CreateLabel("Inventory Title", inventoryPanel, 12, 6, 106);
            CreateAutomaticPickupPanel(canvas);
            inventoryTitle.fontStyle = FontStyle.Bold;
            inventoryTitle.resizeTextForBestFit = true;
            inventoryTitle.resizeTextMinSize = 10;
            inventoryTitle.resizeTextMaxSize = inventoryTitle.fontSize;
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
                        ShowSupplyResult(command.SelectManualInventorySlot(slot));
                });
                inventoryDamageBadges[i] = CreateDamageBadge((RectTransform)button.transform);
                AddInventoryDamageHover(button.gameObject, slot);
                var drag = button.gameObject.AddComponent<InventoryDragSource>();
                drag.Begin = () => BeginInventoryDrag(slot);
                drag.Move = PreviewInventoryDrag;
                drag.End = EndInventoryDrag;
            }
            dropPrimary = CreateHudButton(inventoryPanel, "Drop Primary Button", 204, out dropPrimaryLabel, 12, 162);
            dropArmor = CreateHudButton(inventoryPanel, "Drop Armor Button", 204, out dropArmorLabel, 180, 162);
            dropPrimary.onClick.AddListener(() => ShowSupplyResult(command.DropEquipment(UnitInventory.PrimarySlot)));
            dropArmor.onClick.AddListener(() => ShowSupplyResult(command.DropEquipment(UnitInventory.ArmorSlot)));
            recipientZone = CreateHudButton(inventoryPanel, "Inventory Recipient", 236, out recipientLabel, 12, 162);
            recipientLabel.supportRichText = false;
            recipientLabel.resizeTextForBestFit = true;
            recipientLabel.resizeTextMinSize = 10;
            recipientLabel.resizeTextMaxSize = recipientLabel.fontSize;
            recipientZone.onClick.AddListener(CycleRecipient);
            dropZone = CreateHudButton(inventoryPanel, "Inventory Ground Drop", 236, out dropLabel, 180, 162);
            sortSupplies = CreateHudButton(inventoryPanel, "Inventory Sort", 268, out sortLabel, 12, 162);
            sortSupplies.onClick.AddListener(() =>
            {
                if (pendingMove == null) ShowSupplyResult(command.SortInventory());
            });
            detachPart = CreateHudButton(inventoryPanel, "Detach Mounted Part", 268, out detachLabel, 180, 162);
            detachPart.onClick.AddListener(() =>
            {
                if (displayedPart is PartClass part) ShowSupplyResult(command.DetachPart(inspectedUnit, part));
            });
            dragHint = CreateLabel("Inventory Drag Hint", inventoryPanel, 12, 301, 337);
            partsLabel = CreateLabel("Mounted parts", inventoryPanel, 12, 331, 330);
            partsLabel.horizontalOverflow = HorizontalWrapMode.Wrap;
            PositionTop(partsLabel.rectTransform, 12, 331, 330, 37);
            medicalKitEffectLabel = CreateLabel("Inventory Medical Kit Effect", inventoryPanel, 12, 371, 330);
            medicalKitEffectLabel.gameObject.SetActive(false);
            var damageTooltip = CreatePanel("Inventory Damage Tooltip Panel", inventoryPanel, Vector2.one,
                new Vector2(6, -73), new Vector2(175, 30));
            damageTooltip.pivot = Vector2.up;
            damageTooltip.GetComponent<Image>().raycastTarget = false;
            inventoryDamageTooltip = CreateLabel("Inventory Damage Tooltip", damageTooltip, 8, 4, 160);
            damageTooltip.gameObject.SetActive(false);
            CreateQuantityControls();
            inventoryPanel.gameObject.SetActive(false);
        }

        private void CreateAutomaticPickupPanel(Transform canvas)
        {
            automaticPickupOpen = CreateHudButton(inventoryPanel, "Open automatic pickup", 3, out automaticPickupOpenLabel, 120, 104);
            automaticPickupOpen.onClick.AddListener(() =>
            {
                if (!command.AcceptsWorldInput) return;
                bool opening = !automaticPickupPanel.gameObject.activeSelf;
                if (opening) alliedSuppliesPanel?.gameObject.SetActive(false);
                automaticPickupPanel.gameObject.SetActive(opening);
            });
            automaticPickupPanel = CreatePanel("Automatic pickup panel", canvas, new Vector2(.5f, .5f),
                Vector2.zero, new Vector2(380, 294));
            var toggle = CreateHudButton(automaticPickupPanel, "Toggle automatic pickup", 8, out automaticPickupToggleLabel, 8, 230);
            toggle.onClick.AddListener(() =>
            {
                if (!command.AcceptsWorldInput || healthSubject?.InstallationOwner is not { } member) return;
                var preference = command.PickupPreference(member);
                member.AutomaticPickup = AutomaticPickupPreference.Create(!preference.enabled, preference.items);
                RefreshAutomaticPickup();
            });
            var close = CreateHudButton(automaticPickupPanel, "Close automatic pickup", 8, out automaticPickupCloseLabel, 248, 124);
            close.onClick.AddListener(() => automaticPickupPanel.gameObject.SetActive(false));
            automaticPickupHint = CreateLabel("Automatic pickup conditions", automaticPickupPanel, 10, 42, 360);
            PositionTop(automaticPickupHint.rectTransform, 10, 42, 360, 44);
            automaticPickupLabels = new Text[AutomaticPickupOptions.Items.Length];
            for (int index = 0; index < automaticPickupLabels.Length; index++)
            {
                int option = index;
                var button = CreateHudButton(automaticPickupPanel, "Auto pickup " + AutomaticPickupOptions.Items[index].Id,
                    88 + index / 2 * 32, out automaticPickupLabels[index], 8 + index % 2 * 184, 180);
                automaticPickupLabels[index].resizeTextForBestFit = true;
                automaticPickupLabels[index].resizeTextMinSize = 10;
                button.onClick.AddListener(() =>
                {
                    if (!command.AcceptsWorldInput || healthSubject?.InstallationOwner is not { } member) return;
                    var preference = command.PickupPreference(member);
                    member.AutomaticPickup = AutomaticPickupPreference.Create(preference.enabled, preference.items ^ (1u << option));
                    RefreshAutomaticPickup();
                });
            }
            automaticPickupPanel.gameObject.SetActive(false);
        }

        private void RefreshAutomaticPickup()
        {
            if (automaticPickupPanel == null) return;
            bool allowed = command.AcceptsWorldInput && command.ActiveEncounter?.IsProductionSurvival == true && !command.QaRolePreview;
            automaticPickupOpen.gameObject.SetActive(allowed);
            if (!allowed || !inventoryPanel.gameObject.activeSelf) automaticPickupPanel.gameObject.SetActive(false);
            var preference = command.PickupPreference(healthSubject?.InstallationOwner);
            var state = (Enabled: preference.enabled, Items: preference.items, Korean: UiText.IsKorean);
            if (shownAutomaticPickup == state) return;
            shownAutomaticPickup = state;
            automaticPickupOpenLabel.text = UiText.Get("AutomaticPickupShort");
            automaticPickupToggleLabel.text = UiText.Get("DisplayToggle", UiText.Get("AutomaticPickupShort"),
                UiText.Get(state.Enabled ? "DisplayOn" : "DisplayOff"));
            automaticPickupCloseLabel.text = UiText.Get("SaveBack");
            automaticPickupHint.text = UiText.Get("AutomaticPickupConditions");
            for (int index = 0; index < automaticPickupLabels.Length; index++)
            {
                string check = (state.Items & (1u << index)) != 0 ? "[x]" : "[ ]";
                automaticPickupLabels[index].text = check + " " + UiText.Get(AutomaticPickupOptions.Items[index].Label);
            }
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
                if (int.TryParse(quantityField.text, out int amount) && QuantityMoveBlock(amount) == null)
                    FinishInventoryMove(amount);
                else RefreshQuantityConfirmation();
            });
            quantityField.onValueChanged.AddListener(_ => RefreshQuantityConfirmation());
            cancelQuantity.onClick.AddListener(CancelInventoryQuantity);
        }

        private void AddInventoryDamageHover(GameObject button, int slot)
        {
            var trigger = button.AddComponent<EventTrigger>();
            Bind(EventTriggerType.PointerEnter, () => hoveredDamageSlot = slot);
            Bind(EventTriggerType.PointerExit, () => { if (hoveredDamageSlot == slot) hoveredDamageSlot = null; });

            void Bind(EventTriggerType type, System.Action update)
            {
                var entry = new EventTrigger.Entry { eventID = type };
                entry.callback.AddListener(_ => { update(); RefreshInventoryDamageTooltip(); });
                trigger.triggers.Add(entry);
            }
        }

        private void RefreshInventoryDamageTooltip()
        {
            var item = hoveredDamageSlot is int slot && inventoryButtons[slot].gameObject.activeInHierarchy &&
                command.AcceptsWorldInput && pendingMove == null &&
                inventoryDrag == null && healthSubject?.Alive == true ? inventorySubject?.ItemForInventoryUi(slot) : null;
            var definition = item?.Definition;
            bool mounted = item != null && item == inventorySubject.DisplayEquipment;
            string role = inspectedUnit?.DeploymentMember?.RoleId;
            int stackLimit = definition?.Kind is ItemKind.Active or ItemKind.Treatment or ItemKind.InfectionCure
                ? inventorySubject.GeneralStackLimit(definition) : 0;
            // A held hover still reads live training and selection, but only reformats when the display inputs change.
            var state = (definition, mounted, role, stackLimit, definition?.TreatmentHealing ?? 0, UiText.IsKorean);
            if (shownInventoryTooltip == state) return;
            shownInventoryTooltip = state;
            string catalog = UiText.DisplayEquipmentTooltip(item?.Definition) ?? UiText.DisplayPartEffect(item?.Definition);
            var damage = UiText.DamageTooltip(item?.Definition.DamageClassification.Type);
            if (item?.Definition.Kind == ItemKind.InventoryOnly)
            {
                string descriptionKey = "InventoryOnlyDescription";
                if (mounted) descriptionKey = "InventoryCatalogMounted";
                else if (item.Definition.CanMountInDisplaySlot)
                    descriptionKey = item.Definition.CanMountCatalogFor(role)
                        ? "InventoryCatalogSlotDescription" : "InventoryCatalogIncompatible";
                string description = UiText.Get(descriptionKey);
                catalog = item.Definition.CatalogReview is EquipmentReviewValues review
                    ? description + "\n" + FormationPanel.EquipmentReviewDetail(review, mounted)
                    : description;
            }
            if (UiText.DisplayRecoveryConsumable(item?.Definition) is string recovery)
                catalog = recovery + "\n" + UiText.Get("InventoryRecoveryStackLimit", stackLimit);
            if (UnitCommand.UsesManualAidTarget(item?.Definition))
            {
                string targeting = UiText.Get("InventoryInstantManualAidTooltip", UnitCommand.ManualAidRange);
                catalog = catalog == null ? targeting : catalog + "\n" + targeting;
            }
            if (item?.Definition.Effect == ItemEffect.SmokeArea)
            {
                var smoke = item.Definition;
                catalog = UiText.Get("EncyclopediaSmokeConsumable", smoke.SupplyBundle, smoke.PointRange,
                    smoke.Magnitude, smoke.Duration, smoke.AreaMovementSlow * 100, smoke.StackLimit);
            }
            else if (item?.Definition.AreaMovementSlow > 0)
                catalog = UiText.Get("EncyclopediaLightMovementSlow", item.Definition.AreaMovementSlow * 100);
            string details = UiText.AppendDamageTooltip(catalog, damage);
            inventoryDamageTooltip.text = details ?? "";
            var panel = (RectTransform)inventoryDamageTooltip.transform.parent;
            int extraLine = catalog != null && damage != null ? 16 : 0;
            int catalogHeight = item?.Definition.CatalogReview != null ? 154 : 102;
            panel.sizeDelta = catalog == null ? new Vector2(175, 30) : new Vector2(290, catalogHeight + extraLine);
            inventoryDamageTooltip.rectTransform.sizeDelta = catalog == null ? new Vector2(160, 22) : new Vector2(274, catalogHeight - 14 + extraLine);
            panel.gameObject.SetActive(details != null);
        }

        private void RefreshInventoryVisibility()
        {
            if (inventoryPanel == null) return;
            if (inventoryDrag != null && (!command.AcceptsWorldInput || inventoryDrag.Source != inspectedUnit ||
                !EligibleRecipient(inspectedUnit))) CancelInventoryDrag();
            if (pendingMove is { IsTransfer: true } transfer && !EligibleRecipient(transfer.Recipient))
                CancelInventoryQuantity();
            bool show = selection.Selected.Count > 0 && command.AcceptsWorldInput && input.InventoryShown;
            if (inventoryPanel.gameObject.activeSelf != show) inventoryPanel.gameObject.SetActive(show);
            if (matchInventoryDock != null)
                matchInventoryDock.gameObject.SetActive(inspectedUnit != null && command.AcceptsWorldInput);
            if (!show && matchInventoryDock?.gameObject.activeSelf != true) hoveredDamageSlot = null;
            RefreshInventoryDamageTooltip();
            RefreshAutomaticPickup();
            if (show && applyQuantity.gameObject.activeSelf) RefreshQuantityConfirmation();
        }

        private void RefreshInventoryPanel()
        {
            if (inventoryPanel == null) return;
            bool active = inventorySubject?.HasEquipmentSlots == true && healthSubject != null && healthSubject.Alive;
            if (!active || pendingMove?.Source != inspectedUnit) pendingMove = null;
            var shortcuts = command.Display.Shortcuts;
            RefreshInventoryVisibility();
            inventoryTitle.text = shortcuts.IsDefault(ShortcutAction.Inventory) ? UiText.Get("InventoryTitle") :
                UiText.Get("ShortcutLabelKey", UiText.Get("InventoryTitle"), shortcuts.KeyLabel(ShortcutAction.Inventory));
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
            RefreshMedicalKitEffect(active, Time.timeAsDouble, force: true);
            detachPart.gameObject.SetActive(false);
            partsLabel.gameObject.SetActive(false);
            if (!active) return;
            if (!EligibleRecipient(recipient) || recipient == inspectedUnit) recipient = NextRecipient(null);
            recipientZone.interactable = pendingMove == null && recipient != null;
            recipientLabel.text = RecipientLabel();
            dropLabel.text = UiText.Get("InventoryDropStack");
            sortSupplies.interactable = !splitting;
            sortLabel.text = UiText.Get(splitting ? "InventoryFinishQuantity" : "InventorySort");
            dragHint.text = UiText.Get("InventoryDragHint", shortcuts.KeyLabel(ShortcutAction.QueueModifier));
            quantityHint.text = UiText.Get("InventoryQuantity");
            RefreshQuantityConfirmation();
            cancelLabel.text = UiText.Get("InventoryCancel");
            dropPrimaryLabel.text = UiText.Get(inventorySubject.DisplayEquipment == null ? "InventoryDropPrimary" : "InventoryDropDisplay");
            dropArmorLabel.text = UiText.Get("InventoryDropArmor");
            bool canDrop = !healthSubject.ActionBlocked && !inventorySubject.IsUsing;
            dropPrimary.interactable = canDrop && inventorySubject.ItemForInventoryUi(UnitInventory.PrimarySlot) != null;
            dropArmor.interactable = canDrop && inventorySubject.At(UnitInventory.ArmorSlot) != null;
            for (int slot = 0; slot < inventoryLabels.Length; slot++)
            {
                var badge = inventoryDamageBadges[slot];
                RefreshDamageBadge(badge, inventorySubject.ItemForInventoryUi(slot)?.Definition.DamageClassification.Type);
                var label = inventoryLabels[slot].rectTransform;
                float buttonWidth = ((RectTransform)inventoryButtons[slot].transform).rect.width;
                label.sizeDelta = new Vector2(buttonWidth - (badge.gameObject.activeSelf ? 25 : 16), label.sizeDelta.y);
                inventoryLabels[slot].text = $"F{slot + 1}  {DescribeInventorySlot(slot)}";
            }

            displayedPart = null;
            var primary = inventorySubject.ItemForInventoryUi(UnitInventory.PrimarySlot);
            var names = new System.Collections.Generic.List<string>();
            foreach (var part in PartSlots)
            {
                var mounted = primary?.Attached(part);
                if (mounted == null) continue;
                displayedPart ??= part;
                names.Add(DescribePart(mounted.Definition));
            }
            if (primary?.Definition.Weapon != null)
            {
                partsLabel.gameObject.SetActive(true);
                partsLabel.text = UiText.Get("InventoryPrimaryDetail", healthSubject.GameMagazineCapacity,
                    names.Count == 0 ? UiText.Get("InventoryEmpty") : string.Join(" · ", names));
            }
            else if (primary?.Definition.CanMountInDisplaySlot == true && names.Count > 0)
            {
                partsLabel.gameObject.SetActive(true);
                partsLabel.text = UiText.Get("InventoryDisplayMountedParts", string.Join(" · ", names));
            }
            if (names.Count > 0)
            {
                detachPart.gameObject.SetActive(true);
                detachPart.interactable = canDrop && selection.Selected.Count == 1;
                detachLabel.text = UiText.Get("InventoryPartDetach",
                    UiText.ItemName(primary.Attached(displayedPart.Value).Definition));
            }
        }

        private void RefreshSupportCooldowns()
        {
            if (inventoryPanel == null || healthSubject?.Alive != true) return;
            bool showDetails = inventoryPanel.gameObject.activeInHierarchy;
            if (!showDetails && matchInventoryDock?.gameObject.activeInHierarchy != true) return;
            double now = Time.timeAsDouble;
            if (showDetails) RefreshMedicalKitEffect(active: true, now);
            float nightVisionSight = healthSubject.NightVisionSightBonus;
            bool nightVisionChanged = shownNightVisionSight != nightVisionSight;
            shownNightVisionSight = nightVisionSight;
            for (int slot = 0; slot < supportCooldowns.Length; slot++)
            {
                var item = inventorySubject?.At(slot);
                if (item?.Definition.Reusable != true)
                {
                    supportCooldowns[slot] = 0;
                    if (nightVisionChanged && item?.Definition.Effect == ItemEffect.NightVision)
                        inventoryLabels[slot].text = $"F{slot + 1}  {DescribeInventorySlot(slot)}";
                    continue;
                }
                int seconds = SupportStatus(item, now);
                if (seconds != supportCooldowns[slot])
                    inventoryLabels[slot].text = $"F{slot + 1}  {DescribeInventorySlot(slot)}";
                supportCooldowns[slot] = seconds;
            }
        }

        private Text itemEnhancementText;
        private int itemEnhancementRows;
        private (int HpSeconds, int MoveSeconds, float HpBonus, float MoveBonus, int MaxHp, float Walk, double CriticalPoints, bool Korean)? shownItemEnhancements;

        private int RefreshItemEnhancementStatus()
        {
            if (itemEnhancementText == null) return 0;
            var actor = detailsOpen && healthSubject?.CanReceiveMatchEffects == true ? healthSubject : null;
            double now = Time.timeAsDouble;
            var health = actor?.ReadItemEffect(ItemEffect.HealthUp, now) ?? default;
            var mobility = actor?.ReadItemEffect(ItemEffect.Mobility, now) ?? default;
            int hpSeconds = (int)System.Math.Ceiling(health.Remaining);
            int moveSeconds = (int)System.Math.Ceiling(mobility.Remaining);
            double criticalPoints = actor?.EquipmentCriticalStatPoints ?? 0;
            int rows = (hpSeconds > 0 ? 1 : 0) + (moveSeconds > 0 ? 1 : 0) + (criticalPoints > 0 ? 1 : 0);
            itemEnhancementText.gameObject.SetActive(rows > 0);
            if (rows == 0) return 0;

            var state = (hpSeconds, moveSeconds, health.Bonus, mobility.Bonus, actor.Maximum, actor.WalkSpeed, criticalPoints, UiText.IsKorean);
            if (shownItemEnhancements == state) return rows;
            shownItemEnhancements = state;
            string hp = hpSeconds > 0
                ? UiText.Get("ActiveHealthEnhancement", UiText.Get("ItemHealthUp"), hpSeconds, actor.Maximum, health.Bonus) : "";
            string move = moveSeconds > 0
                ? UiText.Get("ActiveMobilityEnhancement", UiText.Get("ItemMobilityUp"), moveSeconds, actor.WalkSpeed, mobility.Bonus) : "";
            if (hpSeconds > 0 && moveSeconds > 0) hp += "\n";
            string critical = criticalPoints > 0 ? UiText.Get("DetailsEquipmentCritical", criticalPoints) : "";
            if (criticalPoints > 0 && (hpSeconds > 0 || moveSeconds > 0)) critical = "\n" + critical;
            itemEnhancementText.text = hp + move + critical;
            return rows;
        }

        private void RefreshMedicalKitEffect(bool active, double now, bool force = false)
        {
            int seconds = active ? (int)System.Math.Ceiling(healthSubject.MedicalKitRemainingAt(now)) : 0;
            if (!force && seconds == medicalKitEffectSeconds) return;
            medicalKitEffectSeconds = seconds;
            medicalKitEffectLabel.gameObject.SetActive(seconds > 0);
            medicalKitEffectLabel.text = seconds > 0 ? UiText.Get("InventoryMedicalKitEffect", seconds) : "";
            inventoryPanel.sizeDelta = new Vector2(354, active ? seconds > 0 ? 397 : 374 : 75);
        }

        private int SupportStatus(ItemInstance item, double now)
        {
            int seconds = (int)System.Math.Ceiling(CheckpointNumber.Remaining(item.ReuseReadyAt, now));
            return seconds == 0 && item.Definition.Effect == ItemEffect.Medical &&
                (healthSubject?.MedicalKitRemainingAt(now) ?? 0) > 0 ? -1 : seconds;
        }

        private string DescribeReusableSupport(ItemInstance item, string name)
        {
            int status = SupportStatus(item, Time.timeAsDouble);
            return status switch
            {
                < 0 => UiText.Get("InventorySupportEffectActive", name),
                > 0 => UiText.Get("InventorySupportCooldown", name, status),
                _ => UiText.Get("InventorySupportReady", name)
            };
        }

        private void RefreshArmorStatus()
        {
            if (inventoryPanel == null || !inventoryPanel.gameObject.activeSelf || healthSubject?.Alive != true) return;
            var item = inventorySubject?.At(UnitInventory.ArmorSlot);
            if (item == null || (!item.Definition.HasTemporaryShield && !item.Definition.HasShockGuardEffect))
            {
                armorStatus = default;
                return;
            }
            double readyAt = item.Definition.HasShockGuardEffect ? item.ReuseReadyAt : item.ShieldReadyAt;
            var status = (item, (int)System.Math.Ceiling(healthSubject.ArmorTemporaryShield),
                (int)System.Math.Ceiling(CheckpointNumber.Remaining(readyAt, Time.timeAsDouble)));
            if (status != armorStatus) inventoryLabels[UnitInventory.ArmorSlot].text = "F8  " + DescribeInventorySlot(UnitInventory.ArmorSlot);
            armorStatus = status;
        }

        private string DescribeSpecialArmor(ItemInstance item)
        {
            if (healthSubject.ArmorTemporaryShield > 0)
                return UiText.Get("InventoryArmorShield", System.Math.Ceiling(healthSubject.ArmorTemporaryShield));
            double cooldown = System.Math.Ceiling(item.ShieldReadyAt - Time.timeAsDouble);
            return cooldown > 0 ? UiText.Get("InventoryArmorCooldown", cooldown) : UiText.Get("InventoryArmorActive");
        }

        private static string DescribePart(ItemDefinition definition, bool compact = false)
        {
            string name = UiText.ItemName(definition);
            int bonus = definition.DisplayActionFrequencyPercent;
            if (bonus > 0) return compact ? $"{name} +{bonus}%" : UiText.Get("InventoryPartActionFrequency", name, bonus);
            string display = compact ? null : UiText.DisplayPartEffect(definition);
            return display == null ? name : $"{name} ({display})";
        }

        private string DescribeNightVision(ItemInstance item, string name)
        {
            if (inventorySubject.ActivePassiveItem(ItemEffect.NightVision) != item)
                return UiText.Get("InventoryNightVisionSpare", name);
            float bonus = healthSubject.NightVisionSightBonus;
            return bonus > 0 ? UiText.Get("InventoryNightVisionActive", name, bonus) : UiText.Get("InventoryNightVisionInactive", name);
        }

        private string DescribeInventorySlot(int slot)
        {
            var item = inventorySubject.ItemForInventoryUi(slot);
            if (item == null) return UiText.Get("InventoryEmpty");
            string name = UiText.ItemName(item.Definition);
            if (item.Definition.Kind == ItemKind.CatalogPreview &&
                ApprovedEquipmentCatalog.TryGet(item.Definition.Id, out var entry))
            {
                string label = UiText.IsKorean ? entry.Korean : entry.English;
                return entry.Status == EquipmentCatalogStatus.FarmDisplay && command.ActiveEncounter?.ScheduledLoot == null
                    ? UiText.Get(slot == UnitInventory.PrimarySlot ? "InventoryDisplayGearMounted" : "InventoryDisplayGear", label, entry.Tier)
                    : UiText.Get("InventoryCatalogPreview", label);
            }
            return item.Definition.Kind switch
            {
                ItemKind.Primary => UiText.Get("InventoryLoaded", name, item.LoadedRounds, item.MagazineCapacity),
                ItemKind.MagazineBox => UiText.Get("InventoryBoxContents", name, item.BoxCount, UnitInventory.BoxCapacity),
                ItemKind.Part when item.Definition.DisplayActionFrequencyPercent > 0 => DescribePart(item.Definition, compact: true),
                ItemKind.Armor when item.Definition.HasTemporaryShield => DescribeSpecialArmor(item),
                ItemKind.Armor when item.Definition.HasShockGuardEffect => item.ReuseReadyAt > Time.timeAsDouble
                    ? UiText.Get("InventoryShockGuardCooldown", name,
                        System.Math.Ceiling(CheckpointNumber.Remaining(item.ReuseReadyAt, Time.timeAsDouble)))
                    : UiText.Get("InventoryShockGuardReady", name),
                ItemKind.Passive when item.Definition.Effect == ItemEffect.EnhancementModule =>
                    inventorySubject.ActivePassiveItem(ItemEffect.EnhancementModule) == item
                        ? UiText.Get("InventoryEnhancementActive", name, healthSubject.CarriedAttackStatModifier.Percent)
                        : UiText.Get("InventoryEnhancementSpare", name),
                ItemKind.Passive when item.Definition.Effect == ItemEffect.NightVision =>
                    DescribeNightVision(item, name),
                ItemKind.Passive when item.Definition.Effect == ItemEffect.EnergyPack =>
                    UiText.Get(inventorySubject.ActivePassiveItem(ItemEffect.EnergyPack) == item
                        ? "InventoryEnergyPackActive" : "InventoryEnergyPackSpare", name),
                ItemKind.Passive when item.Definition.Effect == ItemEffect.Communications =>
                    inventorySubject.ActivePassiveItem(ItemEffect.Communications) == item
                        ? UiText.Get("InventoryCommsActive", name, item.Definition.Magnitude * 100)
                        : UiText.Get("InventoryPassiveSpare", name),
                ItemKind.Passive when item.Definition.Effect == ItemEffect.Backpack =>
                    inventorySubject.ActivePassiveItem(ItemEffect.Backpack) == item && inventorySubject.BackpackAddedAllowance > 0
                        ? UiText.Get("InventoryBackpackActive", name, inventorySubject.BackpackAddedAllowance)
                        : UiText.Get("InventoryPassiveSpare", name),
                ItemKind.InventoryOnly => UiText.Get("InventoryOnlyStack", name, inventorySubject.Quantity(slot),
                    inventorySubject.GeneralStackLimit(item.Definition)),
                ItemKind.Active when item.Definition.Reusable => DescribeReusableSupport(item, name),
                ItemKind.Active when item.Definition.Effect == ItemEffect.FlareTool => $"{name} ({item.Charges}/{EquipmentContent.LightToolCharges})",
                ItemKind.Armor => UiText.Get("InventoryArmor", name, item.Definition.Level),
                _ when item.Definition.HasRevisedStackLimit => UiText.Get("InventoryCappedStack", name,
                    inventorySubject.Quantity(slot), inventorySubject.GeneralStackLimit(item.Definition)),
                _ => UiText.Get("InventoryStack", name, inventorySubject.Quantity(slot))
            };
        }
    }
}
