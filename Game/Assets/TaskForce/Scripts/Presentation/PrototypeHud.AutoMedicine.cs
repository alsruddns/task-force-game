using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace TaskForce.Rts
{
    public sealed partial class PrototypeHud
    {
        private Button autoFirstAid, autoInfectionCare, autoSelfAid, medicalReserve, autoFacilityRepair;
        private Button recoveryOptionsButton;
        private Text recoveryCopyOpenLabel;
        private RectTransform recoveryOptionsPanel;
        private SquadUnit recoveryOptionsUnit;
        private Text recoveryTitle, recoveryClose;
        private RectTransform recoveryCopyPanel;
        private Button recoveryCopyConfirm;
        private Text recoveryCopyTitle, recoveryCopyHint, recoveryCopyConfirmLabel, recoveryCopyCancelLabel;
        private Button[] recoveryCopyTargets;
        private Text[] recoveryCopyLabels;
        private SquadUnit recoveryCopyTarget;
        private readonly Button[] recoveryToggles = new Button[3];
        private readonly Text[] recoveryToggleLabels = new Text[3], recoveryThresholdLabels = new Text[3];
        private (SquadUnit Unit, RecoveryItem Enabled, RecoveryThreshold HP, RecoveryThreshold MP,
            RecoveryThreshold Stamina, bool Korean)? shownRecoveryOptions;

        private void CreateAutomaticRecoveryControls(Transform canvas)
        {
            if (!command.HasMapSettlement) return;
            recoveryOptionsButton = CreateHudButton(detailsPanel, "Open recovery item options", 49, out _, 8, 205);
            recoveryOptionsButton.onClick.AddListener(() =>
            {
                if (!CanEditAutomaticRecovery()) return;
                CloseRecoveryCopy();
                recoveryOptionsUnit = inspectedUnit;
                recoveryOptionsPanel.gameObject.SetActive(true);
                recoveryOptionsPanel.SetAsLastSibling();
                RefreshAutomaticRecoveryOptions();
            });
            recoveryOptionsPanel = CreatePanel("Automatic recovery item options", canvas, new Vector2(.5f, .5f),
                Vector2.zero, new Vector2(380, 218));
            recoveryTitle = CreateLabel("Recovery options title", recoveryOptionsPanel, 10, 8, 236);
            var close = CreateHudButton(recoveryOptionsPanel, "Close recovery item options", 5, out recoveryClose, 254, 116);
            close.onClick.AddListener(() =>
            {
                CloseRecoveryCopy();
                recoveryOptionsPanel.gameObject.SetActive(false);
            });
            for (int index = 0; index < AutomaticRecoveryItems.Options.Length; index++)
            {
                var item = AutomaticRecoveryItems.Options[index];
                int y = 45 + index * 42;
                recoveryToggles[index] = CreateHudButton(recoveryOptionsPanel, "Toggle recovery " + item, y,
                    out recoveryToggleLabels[index], 10, 168);
                recoveryToggles[index].onClick.AddListener(() => ChangeAutomaticRecovery(item, changeThreshold: false));
                var threshold = CreateHudButton(recoveryOptionsPanel, "Threshold recovery " + item, y,
                    out recoveryThresholdLabels[index], 200, 170);
                threshold.onClick.AddListener(() => ChangeAutomaticRecovery(item, changeThreshold: true));
            }
            var copy = CreateHudButton(recoveryOptionsPanel, "Open recovery copy", 178, out recoveryCopyOpenLabel, 10, 360);
            copy.onClick.AddListener(() =>
            {
                if (!CanEditAutomaticRecovery() || recoveryOptionsUnit != inspectedUnit) return;
                recoveryCopyPanel.gameObject.SetActive(true);
                recoveryCopyPanel.SetAsLastSibling();
                RefreshRecoveryCopy();
            });
            recoveryOptionsPanel.gameObject.SetActive(false);
            CreateRecoveryCopyPanel(canvas);
        }

        private void CreateRecoveryCopyPanel(Transform canvas)
        {
            int rows = (command.FormationCapacity + 1) / 2;
            int footer = 70 + rows * 32;
            recoveryCopyPanel = CreatePanel("Recovery copy targets", canvas, new Vector2(.5f, .5f),
                Vector2.zero, new Vector2(380, footer + 38));
            recoveryCopyTitle = CreateLabel("Recovery copy title", recoveryCopyPanel, 10, 8, 360);
            recoveryCopyHint = CreateLabel("Recovery copy hint", recoveryCopyPanel, 10, 34, 360);
            recoveryCopyTargets = new Button[command.FormationCapacity];
            recoveryCopyLabels = new Text[command.FormationCapacity];
            for (int index = 0; index < recoveryCopyTargets.Length; index++)
            {
                int slot = index;
                var button = CreateHudButton(recoveryCopyPanel, "Recovery copy member " + (index + 1),
                    62 + index / 2 * 32, out recoveryCopyLabels[index], 10 + index % 2 * 182, 178);
                recoveryCopyLabels[index].resizeTextForBestFit = true;
                recoveryCopyLabels[index].resizeTextMinSize = 10;
                recoveryCopyLabels[index].resizeTextMaxSize = 14;
                button.onClick.AddListener(() =>
                {
                    if (slot >= command.SquadMembers.Count) return;
                    var member = command.SquadMembers[slot];
                    if (!command.CanCopyAutomaticRecovery(recoveryOptionsUnit, member)) return;
                    recoveryCopyTarget = member;
                    RefreshRecoveryCopy();
                });
                recoveryCopyTargets[index] = button;
            }
            recoveryCopyConfirm = CreateHudButton(recoveryCopyPanel, "Confirm recovery copy", footer,
                out recoveryCopyConfirmLabel, 10, 178);
            recoveryCopyConfirm.onClick.AddListener(() =>
            {
                if (command.CopyAutomaticRecovery(recoveryOptionsUnit, recoveryCopyTarget)) CloseRecoveryCopy();
                else RefreshRecoveryCopy();
            });
            var cancel = CreateHudButton(recoveryCopyPanel, "Cancel recovery copy", footer,
                out recoveryCopyCancelLabel, 192, 178);
            cancel.onClick.AddListener(CloseRecoveryCopy);
            CloseRecoveryCopy();
        }

        private void RefreshRecoveryCopy()
        {
            bool eligible = false;
            for (int index = 0; index < recoveryCopyTargets.Length; index++)
            {
                var member = index < command.SquadMembers.Count ? command.SquadMembers[index] : null;
                bool available = command.CanCopyAutomaticRecovery(recoveryOptionsUnit, member);
                recoveryCopyTargets[index].gameObject.SetActive(available);
                if (!available) continue;
                eligible = true;
                recoveryCopyLabels[index].text = (member == recoveryCopyTarget ? "✓ " : "") + (index + 1) + ". " + member.name;
            }
            recoveryCopyTitle.text = UiText.Get("RecoveryCopyOpen");
            recoveryCopyHint.text = UiText.Get(eligible ? "RecoveryCopyChoose" : "RecoveryCopyEmpty");
            recoveryCopyConfirmLabel.text = UiText.Get("RecoveryCopyConfirm");
            recoveryCopyCancelLabel.text = UiText.Get("SaveBack");
            recoveryCopyConfirm.interactable = command.CanCopyAutomaticRecovery(recoveryOptionsUnit, recoveryCopyTarget);
        }

        private void CloseRecoveryCopy()
        {
            recoveryCopyTarget = null;
            if (recoveryCopyPanel != null) recoveryCopyPanel.gameObject.SetActive(false);
        }

        private bool CanEditAutomaticRecovery() => command.AcceptsWorldInput &&
            command.ActiveEncounter?.IsProductionSurvival == true && !command.QaRolePreview &&
            command.TryGetInvestmentTarget(inspectedUnit, out _);

        private bool PositionAutomaticRecoveryButton(bool medical)
        {
            if (recoveryOptionsButton == null) return false;
            bool visible = CanEditAutomaticRecovery();
            recoveryOptionsButton.gameObject.SetActive(visible);
            if (!visible) return false;
            PositionTop((RectTransform)recoveryOptionsButton.transform, 8, medical ? 81 : 49, 205, 28);
            recoveryOptionsButton.GetComponentInChildren<Text>().text = UiText.Get("RecoveryItemOptions");
            return true;
        }

        private void ChangeAutomaticRecovery(RecoveryItem item, bool changeThreshold)
        {
            if (!CanEditAutomaticRecovery() || recoveryOptionsUnit != inspectedUnit) return;
            var options = inspectedUnit.AutomaticRecoveryItems;
            options.ChangeOption(item, changeThreshold);
            inspectedUnit.AutomaticRecoveryItems = options;
            inspectedUnit.Inventory.CancelAutomaticRecovery(item);
            inspectedUnit.Inventory.ResetRecoverySuppression(item);
            RefreshAutomaticRecoveryOptions();
            EventSystem.current?.SetSelectedGameObject(null);
        }

        private void RefreshAutomaticRecoveryOptions()
        {
            if (recoveryOptionsPanel == null || !recoveryOptionsPanel.gameObject.activeSelf) return;
            if (!CanEditAutomaticRecovery() || recoveryOptionsUnit != inspectedUnit)
            {
                CloseRecoveryCopy();
                recoveryOptionsPanel.gameObject.SetActive(false);
                return;
            }
            var options = inspectedUnit.AutomaticRecoveryItems;
            if (recoveryCopyPanel.gameObject.activeSelf) RefreshRecoveryCopy();
            var caption = (inspectedUnit, options.enabled, options.hp, options.mp, options.stamina, UiText.IsKorean);
            if (shownRecoveryOptions == caption) return;
            shownRecoveryOptions = caption;
            recoveryTitle.text = UiText.Get("RecoveryItemOptions") + " · " + UiText.MemberDisplayName(inspectedUnit);
            recoveryClose.text = UiText.Get("SaveBack");
            recoveryCopyOpenLabel.text = UiText.Get("RecoveryCopyOpen");
            for (int index = 0; index < AutomaticRecoveryItems.Options.Length; index++)
            {
                RecoveryItem item = AutomaticRecoveryItems.Options[index];
                var threshold = options.Threshold(item);
                recoveryToggles[index].interactable = threshold != RecoveryThreshold.Unset;
                recoveryToggleLabels[index].text = UiText.Get("DisplayToggle", UiText.Get("RecoveryItem" + item),
                    UiText.Get((options.enabled & item) != 0 ? "DisplayOn" : "DisplayOff"));
                recoveryThresholdLabels[index].text = threshold == RecoveryThreshold.Unset
                    ? UiText.Get("RecoveryItemThresholdUnset") : UiText.Get("RecoveryItemThreshold", (int)threshold);
            }
        }

        private void CreateAutoMedicalControls()
        {
            if (!command.HasMapSettlement) return;
            autoFirstAid = AutoMedicalButton("Auto first aid", 8, AutoMedicalSkill.FirstAid);
            autoInfectionCare = AutoMedicalButton("Auto infection care", 129, AutoMedicalSkill.InfectionCare);
            autoSelfAid = AutoMedicalButton("Auto self aid", 250, AutoMedicalSkill.SelfAid);
            autoFacilityRepair = CreateHudButton(detailsPanel, "Auto facility repair", 49, out var repairCaption, 8, 116);
            repairCaption.resizeTextForBestFit = true;
            repairCaption.resizeTextMinSize = 10;
            repairCaption.resizeTextMaxSize = 14;
            autoFacilityRepair.onClick.AddListener(() =>
            {
                if (!command.TryGetInvestmentTarget(inspectedUnit, out _) || Time.timeScale <= 0) return;
                command.ActiveEncounter?.SetAutomaticFacilityRepair(inspectedUnit, !inspectedUnit.AutomaticFacilityRepair);
                RefreshAutoMedicalControls();
                EventSystem.current?.SetSelectedGameObject(null);
            });
            medicalReserve = CreateHudButton(detailsPanel, "Auto medicine reserve", 49, out _, 371, 116);
            medicalReserve.onClick.AddListener(() =>
            {
                if (!command.TryGetInvestmentTarget(inspectedUnit, out _) || Time.timeScale <= 0) return;
                var reserve = inspectedUnit.AutoMedicalReserve;
                inspectedUnit.AutoMedicalReserve = reserve == MedicalReserve.ThreeQuarters ? MedicalReserve.Unset : reserve + 1;
                RefreshAutoMedicalControls();
                EventSystem.current?.SetSelectedGameObject(null);
            });
        }

        private Button AutoMedicalButton(string name, int left, AutoMedicalSkill skill)
        {
            var button = CreateHudButton(detailsPanel, name, 49, out var caption, left, 116);
            caption.resizeTextForBestFit = true;
            caption.resizeTextMinSize = 10;
            caption.resizeTextMaxSize = 14;
            button.onClick.AddListener(() =>
            {
                if (!command.TryGetInvestmentTarget(inspectedUnit, out _) || Time.timeScale <= 0) return;
                inspectedUnit.AutoMedicalSkills ^= skill;
                RefreshAutoMedicalControls();
                EventSystem.current?.SetSelectedGameObject(null);
            });
            return button;
        }

        private bool RefreshAutoMedicalControls()
        {
            if (autoFirstAid == null) return false;
            var unit = inspectedUnit;
            var actor = unit != null ? unit.GetComponent<Combatant>() : null;
            bool medic = actor?.ClassRole == ClassSkills.Medic;
            var selfAid = actor == null ? null : SkillCatalog.Resolve(actor.ClassRole, GrowthSkill.Q, true);
            bool canSelfAid = selfAid != null && selfAid == SkillCatalog.SelfAid;
            SetAutoMedicalCaption(autoFirstAid, medic, unit, AutoMedicalSkill.FirstAid, "AutoMedicalFirstAid");
            SetAutoMedicalCaption(autoInfectionCare, medic, unit, AutoMedicalSkill.InfectionCare, "AutoMedicalInfection");
            SetAutoMedicalCaption(autoSelfAid, canSelfAid, unit, AutoMedicalSkill.SelfAid, "AutoMedicalSelfAid");
            bool canRepair = actor?.CanRepairInstallations == true;
            autoFacilityRepair.gameObject.SetActive(canRepair);
            if (canRepair)
                autoFacilityRepair.GetComponentInChildren<Text>().text = UiText.Get("AutoFacilityRepair",
                    UiText.Get(unit.AutomaticFacilityRepair ? "AutoMedicalOn" : "AutoMedicalOff"));
            medicalReserve.gameObject.SetActive(medic || canSelfAid || canRepair);
            if (medic || canSelfAid || canRepair)
            {
                int percent = AutoMedicineRules.ReservePercent(unit.AutoMedicalReserve);
                medicalReserve.GetComponentInChildren<Text>().text = percent < 0
                    ? UiText.Get(canRepair && unit.AutomaticFacilityRepair ? "AutoFacilityRepairReserveNeeded" : "AutoMedicalReserveUnset")
                    : UiText.Get("AutoMedicalReserve", percent);
            }
            return medic || canSelfAid || canRepair;
        }

        private static void SetAutoMedicalCaption(Button button, bool visible, SquadUnit unit,
            AutoMedicalSkill flag, string label)
        {
            button.gameObject.SetActive(visible);
            if (visible)
                button.GetComponentInChildren<Text>().text = UiText.Get(label,
                    UiText.Get((unit.AutoMedicalSkills & flag) != 0 ? "AutoMedicalOn" : "AutoMedicalOff"));
        }
    }
}
