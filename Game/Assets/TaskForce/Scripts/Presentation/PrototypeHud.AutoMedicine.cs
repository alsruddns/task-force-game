using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace TaskForce.Rts
{
    public sealed partial class PrototypeHud
    {
        private Button autoFirstAid, autoInfectionCare, autoSelfAid, medicalReserve;
        private Button recoveryOptionsButton;
        private RectTransform recoveryOptionsPanel;
        private SquadUnit recoveryOptionsUnit;
        private Text recoveryTitle, recoveryClose;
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
                recoveryOptionsUnit = inspectedUnit;
                recoveryOptionsPanel.gameObject.SetActive(true);
                recoveryOptionsPanel.SetAsLastSibling();
                RefreshAutomaticRecoveryOptions();
            });
            recoveryOptionsPanel = CreatePanel("Automatic recovery item options", canvas, new Vector2(.5f, .5f),
                Vector2.zero, new Vector2(380, 184));
            recoveryTitle = CreateLabel("Recovery options title", recoveryOptionsPanel, 10, 8, 236);
            var close = CreateHudButton(recoveryOptionsPanel, "Close recovery item options", 5, out recoveryClose, 254, 116);
            close.onClick.AddListener(() => recoveryOptionsPanel.gameObject.SetActive(false));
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
            recoveryOptionsPanel.gameObject.SetActive(false);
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
            var threshold = options.Threshold(item);
            if (changeThreshold)
                options.SetThreshold(item, threshold switch
                {
                    RecoveryThreshold.Quarter => RecoveryThreshold.Half,
                    RecoveryThreshold.Half => RecoveryThreshold.ThreeQuarters,
                    RecoveryThreshold.ThreeQuarters => RecoveryThreshold.Unset,
                    _ => RecoveryThreshold.Quarter
                });
            else if (threshold != RecoveryThreshold.Unset)
                options.enabled ^= item;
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
                recoveryOptionsPanel.gameObject.SetActive(false);
                return;
            }
            var options = inspectedUnit.AutomaticRecoveryItems;
            var caption = (inspectedUnit, options.enabled, options.hp, options.mp, options.stamina, UiText.IsKorean);
            if (shownRecoveryOptions == caption) return;
            shownRecoveryOptions = caption;
            recoveryTitle.text = UiText.Get("RecoveryItemOptions") + " · " + inspectedUnit.name;
            recoveryClose.text = UiText.Get("SaveBack");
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
            medicalReserve.gameObject.SetActive(medic || canSelfAid);
            if (medic || canSelfAid)
            {
                int percent = AutoMedicineRules.ReservePercent(unit.AutoMedicalReserve);
                medicalReserve.GetComponentInChildren<Text>().text = percent < 0
                    ? UiText.Get("AutoMedicalReserveUnset") : UiText.Get("AutoMedicalReserve", percent);
            }
            return medic || canSelfAid;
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
