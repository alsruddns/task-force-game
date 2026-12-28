using UnityEngine;
using UnityEngine.UI;

namespace TaskForce.Rts
{
    public sealed partial class PrototypeHud
    {
        private RectTransform installationPanel;
        private Text installationStatus, installationToggleLabel, installationRecoverLabel, installationCancelLabel;
        private Button installationToggle, installationRecover, installationCancel;

        private void CreateInstallationPanel(Transform canvas)
        {
            if (!command.IsMapPreview) return;
            installationPanel = CreatePanel("Installation panel", canvas, new Vector2(0, .5f),
                new Vector2(16, 25), new Vector2(300, 132));
            installationStatus = CreateLabel("Installation status", installationPanel, 8, 6, 280);
            PositionTop(installationStatus.rectTransform, 8, 6, 280, 56);
            installationToggle = CreateHudButton(installationPanel, "Operate installation", 62, out installationToggleLabel, 8, 140);
            installationRecover = CreateHudButton(installationPanel, "Recover installation", 62, out installationRecoverLabel, 152, 140);
            installationCancel = CreateHudButton(installationPanel, "Cancel installation action", 95, out installationCancelLabel, 8, 284);
            installationToggle.onClick.AddListener(() =>
            {
                var value = input.SelectedInstallation;
                var unit = command.ActiveSkillUnit;
                var encounter = command.ActiveEncounter;
                if (value == null || unit == null || !command.AcceptsWorldInput || Time.timeScale <= 0) return;
                var actor = unit.GetComponent<Combatant>();
                if (value.Kind == InstallationKind.Light) value.ToggleLight();
                else if (value.Kind == InstallationKind.Generator) encounter.BeginCharging(actor, value);
            });
            installationRecover.onClick.AddListener(() =>
            {
                var unit = command.ActiveSkillUnit;
                if (unit != null && command.AcceptsWorldInput && Time.timeScale > 0)
                    command.ActiveEncounter.BeginRecovery(unit.GetComponent<Combatant>(), input.SelectedInstallation, Time.timeAsDouble);
            });
            installationCancel.onClick.AddListener(() =>
            {
                command.CancelSelectedSkills();
                command.CancelSelectedTreatment();
            });
            installationPanel.gameObject.SetActive(false);
        }

        private void RefreshInstallationPanel()
        {
            if (installationPanel == null) return;
            var value = input.SelectedInstallation;
            bool selected = value != null && value.Active;
            var unit = command.ActiveSkillUnit;
            var actor = unit != null ? unit.GetComponent<Combatant>() : null;
            var encounter = command.ActiveEncounter;
            string action = encounter?.InstallationActionLabel(actor);
            installationPanel.gameObject.SetActive(command.AcceptsWorldInput && (selected || action != null));
            if (!installationPanel.gameObject.activeSelf) return;
            installationCancelLabel.text = UiText.Get("InstallationCancel");
            installationRecover.gameObject.SetActive(selected && value.Kind != InstallationKind.Campfire);
            installationToggle.gameObject.SetActive(selected && value.Kind is InstallationKind.Light or InstallationKind.Generator);
            if (!selected)
            {
                installationStatus.text = UiText.Get(action);
                return;
            }

            if (value.Kind == InstallationKind.Campfire)
            {
                installationStatus.text = UiText.Get("CampfireHud", System.Math.Ceiling(System.Math.Max(0, value.ExpiresAt - Time.timeAsDouble)),
                    UiText.Get(encounter.Weather?.ActiveKind == WeatherKind.Snow ? "CampfireWarming" : "CampfireWaiting"));
                return;
            }

            var owner = value.Owner?.DeploymentMember;
            installationStatus.text = UiText.Get("InstallationStatus", UiText.Get("Installation" + value.Kind),
                UiText.Role(owner?.RoleId, owner?.RoleLabel ?? ""), Mathf.CeilToInt((float)value.Health), value.MaximumHealth,
                Mathf.CeilToInt((float)value.Energy), value.MaximumEnergy);
            if (value.Kind == InstallationKind.ReconRadar)
                installationStatus.text += "\n" + UiText.Get("InstallationRadarDetail",
                    value.RevealRadius, System.Math.Max(0, value.ExpiresAt - Time.timeAsDouble));
            if (action != null) installationStatus.text += "\n" + UiText.Get(action);
            else if (value.DamageReduction > 0)
                installationStatus.text += "\n" + UiText.Get("InstallationDamageReduction", value.DamageReduction);
            else if (value.MaximumHealth > value.BaseMaximumHealth)
                installationStatus.text += "\n" + UiText.Get("LeaderAuraStatus", UiText.Get("Engineer"));
            bool available = encounter.CanUseInstallation(actor, value);
            installationToggle.interactable = actor != null && (value.Kind == InstallationKind.Light || available);
            installationToggleLabel.text = UiText.Get(value.Kind == InstallationKind.Generator
                ? "InstallationCharge" : value.LightOn ? "InstallationLightOff" : "InstallationLightOn");
            installationRecover.interactable = available && value.Recoverable;
            installationRecoverLabel.text = UiText.Get("InstallationRecover");
        }
    }
}
