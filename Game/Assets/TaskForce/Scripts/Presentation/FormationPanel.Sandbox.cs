using System;
using System.Collections.Generic;
using System.Text;
using UnityEngine;
using UnityEngine.UI;

namespace TaskForce.Rts
{
    public sealed partial class FormationPanel
    {
        private bool sandboxOpen;
        private float sandboxSeconds;
        private Button formationSandbox;

        private GameObject sandboxSessionBar, sandboxInstallationBar;
        private Button sandboxInstallationGrant, sandboxInstallationAim, sandboxInstallationRetrieve, sandboxInstallationCancel, sandboxStorageDeposit, sandboxStorageWithdraw;
        private Text sandboxInstallationStatus, sandboxLightToggleLabel;
        private Button sandboxLightToggle, sandboxGeneratorToggle;
        private Button sandboxClearWeather, sandboxBlizzardWeather;
        private readonly List<Button> sandboxInstallationChoices = new();
        private RtsCameraController sandboxCamera;
        private MatchCameraPose sandboxCameraBefore, sandboxCameraInitial;
        private Canvas sandboxGameplayHud;
        private bool sandboxHudWasEnabled;
        private readonly List<Button> sandboxPlaceButtons = new();
        private readonly SupplyMarkers.Layout sandboxSupplyLayout = new();
        private Button sandboxPickup, sandboxCancelSupply;
        private Text sandboxPackLabel, sandboxSupplyStatus, sandboxRecoveryLabel;
        private readonly Button[] sandboxUseSlots = new Button[UnitInventory.GeneralSlots];
        private Button sandboxCancelUse;

        private void OpenSandboxSession()
        {
            sandboxCamera = FindFirstObjectByType<RtsCameraController>();
            if (sandboxCamera == null || !command.EnterSandboxSession())
            {
                Label(saveCard, UiText.Get("SandboxWorldUnavailable"), 24, 354, 620, 30, 16);
                return;
            }

            sandboxResetPreset = null;
            sandboxCameraBefore = sandboxCamera.CaptureMatchPose();
            sandboxCamera.FocusMapPoint(command.SandboxMember.transform.position);
            sandboxCameraInitial = sandboxCamera.CaptureMatchPose();
            sandboxGameplayHud = FindFirstObjectByType<PrototypeHud>()?.GameplayCanvas;
            sandboxHudWasEnabled = sandboxGameplayHud != null && sandboxGameplayHud.enabled;
            if (sandboxGameplayHud != null) sandboxGameplayHud.enabled = false;
            CloseSaveMenu();
            overlay.SetActive(false);

            var bar = Element<Image>(saveBackdrop.transform.parent, "Sandbox Session", new Vector2(586, 314), new Vector2(0, -12));
            bar.rectTransform.anchorMin = bar.rectTransform.anchorMax = bar.rectTransform.pivot = new Vector2(.5f, 1);
            bar.color = new Color(.065f, .10f, .12f, .95f);
            sandboxSessionBar = bar.gameObject;
            Label(bar.transform, UiText.Get("SandboxWorldTitle"), 12, 8, 153, 28, 16);
            SaveButton(bar.transform, "Open Sandbox Presets", "SandboxPresetTitle", 293, 10, 136, OpenSandboxPresets);
            Label(bar.transform, UiText.Get("SandboxWorldHelp", command.Display.Shortcuts.KeyLabel(ShortcutAction.WorldCommand)),
                12, 39, 204, 32, 13);
            SaveButton(bar.transform, "Exit Sandbox Session", "SandboxExitMap", 439, 10, 135, CloseSandboxSession);
            sandboxClearWeather = SaveButton(bar.transform, "Sandbox Clear Weather", "SandboxWeatherClear", 385, 39, 92,
                () => command.SetSandboxWeather(WeatherKind.None));
            sandboxBlizzardWeather = SaveButton(bar.transform, "Sandbox Blizzard Weather", "SandboxWeatherBlizzard", 482, 39, 92,
                () => command.SetSandboxWeather(WeatherKind.Snow));
            CreateSandboxInstallationBar(saveBackdrop.transform.parent);
            CreateSandboxSupplies(bar.transform);
            CreateSandboxMonsterControls(bar.transform);
        }

        internal void CloseSandboxSession()
        {
            if (command.SandboxMember == null) return;
            command.SandboxSuppliesChanged -= RefreshSandboxSupplies;
            command.SandboxRecoveryChanged -= RefreshSandboxRecovery;
            command.SandboxInstallationResourceChanged -= RefreshSandboxInstallationResources;
            command.SandboxMonsterPreviewChanged -= RefreshSandboxMonsterControls;
            command.SandboxMonsterPreviewChanged -= RefreshSandboxSupplies;
            sandboxMonsterSelection = null;
            sandboxMonsterGrade = 1;
            sandboxInstallationChoices.Clear();
            sandboxPlaceButtons.Clear();
            command.ExitSandboxSession();
            sandboxResetPreset = null;
            sandboxSessionBar.SetActive(false);
            Destroy(sandboxSessionBar);
            sandboxInstallationBar.SetActive(false);
            Destroy(sandboxInstallationBar);
            sandboxCamera.RestoreMatchPose(sandboxCameraBefore);
            if (sandboxGameplayHud != null) sandboxGameplayHud.enabled = sandboxHudWasEnabled;
            overlay.SetActive(true);
            sandboxOpen = true;
            DrawSandbox();
        }


        private void CreateSandboxInstallationBar(Transform parent)
        {
            var panel = Element<Image>(parent, "Sandbox Installation Controls", new Vector2(700, 156), new Vector2(0, 12));
            panel.rectTransform.anchorMin = panel.rectTransform.anchorMax = panel.rectTransform.pivot = new Vector2(.5f, 0);
            panel.color = new Color(.065f, .10f, .12f, .95f);
            sandboxInstallationBar = panel.gameObject;
            foreach (var kind in UnitCommand.SandboxInstallationKinds)
                sandboxInstallationChoices.Add(SaveButton(panel.transform, "Select Sandbox " + kind, "Installation" + kind,
                    12 + 114 * sandboxInstallationChoices.Count, 6, 106, () => command.SelectSandboxInstallation(kind)));
            sandboxInstallationStatus = Label(panel.transform, "", 12, 40, 676, 30, 14);
            sandboxInstallationGrant = SaveButton(panel.transform, "Grant Sandbox Storage", "SandboxStorageGrant", 12, 74, 181, command.GrantSandboxInstallation);
            sandboxInstallationAim = SaveButton(panel.transform, "Aim Sandbox Storage", "SandboxStoragePlace", 201, 74, 181, command.AimSandboxInstallation);
            sandboxStorageDeposit = SaveButton(panel.transform, "Deposit Sandbox Storage", "SandboxStorageDeposit", 12, 112, 181,
                () => command.TransferSandboxStorage(true));
            sandboxStorageWithdraw = SaveButton(panel.transform, "Withdraw Sandbox Storage", "SandboxStorageWithdraw", 201, 112, 181,
                () => command.TransferSandboxStorage(false));
            sandboxLightToggle = SaveButton(panel.transform, "Toggle Sandbox Light", "InstallationLightOn", 12, 112, 181,
                command.ToggleSandboxLight);
            sandboxLightToggleLabel = sandboxLightToggle.GetComponentInChildren<Text>();
            sandboxGeneratorToggle = SaveButton(panel.transform, "Toggle Sandbox Generator", "InstallationCharge", 12, 112, 181,
                command.ToggleSandboxGeneratorCharging);
            sandboxInstallationRetrieve = SaveButton(panel.transform, "Retrieve Sandbox Storage", "SandboxStorageRecover", 390, 112, 184,
                command.BeginSandboxInstallationRecovery);
            sandboxInstallationCancel = SaveButton(panel.transform, "Cancel Sandbox Storage", "SandboxStorageCancel", 390, 74, 184,
                () => command.CancelSandboxInstallationWork());
        }

        private void CreateSandboxSupplies(Transform bar)
        {
            var options = command.SandboxSupplyOptions;
            for (int index = 0; index < options.Count; index++)
            {
                int item = index;
                var definition = options[index];
                var button = SaveButton(bar, "Place Sandbox " + definition.Id, definition.LabelKey, 12 + index * 143,
                    70, 135, () => command.PlaceSandboxSupply(item));
                sandboxPlaceButtons.Add(button);
            }

            sandboxPickup = SaveButton(bar, "Pick Up Sandbox Supply", "SandboxSupplyPickup", 12, 108, 131, command.PickUpSandboxSupply);
            sandboxCancelSupply = SaveButton(bar, "Cancel Sandbox Supply", "SandboxSupplyCancel", 151, 108, 143, command.CancelSandboxSupply);
            sandboxSupplyStatus = Label(bar, "", 306, 108, 266, 30, 14);
            sandboxPackLabel = Label(bar, "", 12, 144, 560, 49, 15);
            sandboxPackLabel.gameObject.name = "Sandbox Temporary Inventory";
            sandboxRecoveryLabel = Label(bar, "", 12, 198, 560, 30, 15);
            sandboxRecoveryLabel.gameObject.name = "Sandbox Recovery Values";
            for (int slot = 0; slot < sandboxUseSlots.Length; slot++)
            {
                int index = slot;
                var button = ActionButton(bar, "Use Sandbox Slot " + (slot + 1), 12 + slot * 113, 234, 108,
                    () => command.UseSandboxRecovery(index));
                var caption = button.GetComponentInChildren<Text>();
                caption.resizeTextForBestFit = true;
                caption.resizeTextMinSize = 10;
                caption.resizeTextMaxSize = caption.fontSize;
                sandboxUseSlots[index] = button;
            }
            SaveButton(bar, "Set Sandbox Recovery Sample", "SandboxRecoverySample", 12, 273, 218, command.SetSandboxRecoverySample);
            sandboxCancelUse = SaveButton(bar, "Cancel Sandbox Recovery", "SandboxRecoveryCancelUse", 240, 273, 160,
                command.CancelSandboxRecovery);
            SaveButton(bar, "Reset Sandbox Session", "SandboxResetSession", 410, 273, 164, ResetSandboxSession);
            command.SandboxSuppliesChanged += RefreshSandboxSupplies;
            command.SandboxRecoveryChanged += RefreshSandboxRecovery;
            command.SandboxInstallationResourceChanged += RefreshSandboxInstallationResources;
            RefreshSandboxSupplies();
        }

        private void ResetSandboxSession()
        {
            if (sandboxResetPreset != null)
            {
                if (!command.ApplySandboxPreset(sandboxResetPreset)) return;
                sandboxCamera.RestoreMatchPose(sandboxResetPreset.camera);
            }
            else
            {
                if (!command.ResetSandboxSession()) return;
                sandboxCamera.RestoreMatchPose(sandboxCameraInitial);
            }
            SuppressWorldInputForFrame();
        }

        private void RefreshSandboxSupplies()
        {
            sandboxClearWeather.interactable = command.SandboxWeather != WeatherKind.None;
            sandboxBlizzardWeather.interactable = command.SandboxWeather != WeatherKind.Snow;
            bool pileExists = command.SandboxPiles.Count > 0;
            foreach (var button in sandboxPlaceButtons) button.interactable = !pileExists;
            sandboxCancelSupply.interactable = pileExists;
            sandboxSupplyStatus.text = UiText.Get(command.SandboxSupplyNotice ?? "SandboxSupplyChoose");
            var inventory = command.SandboxMember.Inventory;
            var installation = command.SandboxInstallation;
            bool aimingOrWorking = command.SandboxInstallationAiming || command.SandboxInstallationWorking;
            bool available = !aimingOrWorking && !command.SandboxMonsterPreviewAiming && !inventory.IsUsing;
            sandboxInstallationGrant.interactable = available && installation == null && command.SandboxCanGrantInstallationKit;
            sandboxInstallationAim.interactable = available && installation == null && command.SandboxHasInstallationItem;
            sandboxStorageDeposit.interactable = sandboxStorageWithdraw.interactable = available && installation?.Storage != null;
            sandboxInstallationRetrieve.interactable = available && installation != null && !installation.Timed;
            sandboxInstallationCancel.interactable = aimingOrWorking || command.SandboxGeneratorCharging;
            for (int i = 0; i < sandboxInstallationChoices.Count; i++)
                sandboxInstallationChoices[i].interactable = available && installation == null &&
                    UnitCommand.SandboxInstallationKinds[i] != command.SandboxInstallationChoice;
            var (radius, rate) = FacilityRecoverySettings.Read(command.MinimapLayout, command.SandboxInstallationChoice);
            string guide = command.SandboxInstallationChoice switch
            {
                InstallationKind.RestSite => UiText.Get("RestSiteGuide", radius, rate),
                InstallationKind.FieldInfirmary => UiText.Get("FieldInfirmaryGuide", radius, rate),
                InstallationKind.Campfire => UiText.Get("CampfireGuide", radius, EquipmentContent.CampfireLifetime, rate),
                _ => ""
            };
            sandboxInstallationStatus.text = installation == null ? UiText.Get("SandboxStorageAbsent") + " " + guide :
                UiText.Get("SandboxStorageState", installation.Health, installation.MaximumHealth, installation.Storage != null
                    ? UiText.Get(installation.Storage.StorageEmpty ? "SandboxStorageEmpty" : "SandboxStorageOccupied")
                    : guide);
            if (installation is { Active: true, Timed: false, Item: not null })
            {
                sandboxInstallationStatus.text += "\n" + UiText.Get("InstallationRecoveryPreparation", installation.RetrievalPolicy.preparationSeconds);
                if (!installation.Recoverable && installation.Storage?.StorageEmpty != false)
                    sandboxInstallationStatus.text += "\n" + UiText.Get("InstallationMinimumRecovery",
                        installation.RetrievalPolicy.minimumHealthFraction * 100);
            }
            RefreshSandboxInstallationResources();
            sandboxPickup.interactable = pileExists && !inventory.IsUsing;
            sandboxCancelUse.interactable = inventory.IsUsing;
            var slots = new StringBuilder();
            for (int slot = 0; slot < inventory.Capacity; slot++)
            {
                if (slot > 0) slots.Append(" · ");
                var item = inventory.At(slot);
                slots.Append(item == null ? UiText.Get("InventoryEmpty") :
                    UiText.Get("SandboxSupplyStack", UiText.Get(item.Definition.LabelKey), inventory.Quantity(slot)));
            }
            sandboxPackLabel.text = UiText.Get("SandboxSupplyPack", slots);
            RefreshSandboxRecovery();
            for (int slot = 0; slot < sandboxUseSlots.Length; slot++)
            {
                var item = inventory.At(slot);
                var button = sandboxUseSlots[slot];
                button.interactable = available && UnitInventory.IsSandboxRecovery(item?.Definition);
                button.GetComponentInChildren<Text>().text = UiText.Get("SandboxRecoverySlot", slot + 1,
                    slot == inventory.PendingUseSlot ? UiText.Get("SandboxRecoveryUsing") :
                    item == null ? UiText.Get("InventoryEmpty") : UiText.Get(item.Definition.LabelKey));
            }
        }

        private void RefreshSandboxInstallationResources()
        {
            var installation = command.SandboxInstallation;
            bool isLight = installation is { Kind: InstallationKind.Light, Active: true };
            sandboxLightToggle.gameObject.SetActive(isLight);
            bool isGenerator = installation is { Kind: InstallationKind.Generator, Active: true };
            sandboxGeneratorToggle.gameObject.SetActive(isGenerator);
            sandboxStorageDeposit.gameObject.SetActive(!isLight && !isGenerator);
            sandboxStorageWithdraw.gameObject.SetActive(!isLight && !isGenerator);
            if (isGenerator)
            {
                sandboxGeneratorToggle.interactable = !command.SandboxInstallationWorking && !command.SandboxMember.Inventory.IsUsing;
                sandboxGeneratorToggle.GetComponentInChildren<Text>().text = UiText.Get(command.SandboxGeneratorCharging
                    ? "SandboxGeneratorStop" : "InstallationCharge");
                sandboxInstallationStatus.text = UiText.Get("SandboxGeneratorState",
                    Mathf.CeilToInt((float)installation.Health), installation.MaximumHealth,
                    Mathf.CeilToInt((float)installation.Energy), installation.MaximumEnergy);
            }
            if (!isLight) return;

            sandboxLightToggle.interactable = command.SandboxCanToggleLight;
            sandboxLightToggleLabel.text = UiText.Get(installation.LightOn ? "InstallationLightOff" : "InstallationLightOn");
            sandboxInstallationStatus.text = UiText.Get("SandboxLightState",
                UiText.Get(installation.LightOn ? "SandboxLightEnabled" : "SandboxLightDisabled"),
                Mathf.CeilToInt((float)installation.Health), installation.MaximumHealth,
                Mathf.CeilToInt((float)installation.Energy), installation.MaximumEnergy);
        }

        private void RefreshSandboxRecovery()
        {
            var (hp, mp, stamina, affected) = command.SandboxRecovery;
            var limit = command.SandboxRecoveryMaximum;
            sandboxRecoveryLabel.text = UiText.Get("SandboxRecoveryValues", hp, limit.Health, mp, limit.Energy,
                stamina, limit.Stamina, UiText.Get(affected ? "SandboxRecoveryFlagSet" : "SandboxRecoveryFlagClear"));
        }

        private void OnGUI()
        {
            if (sandboxPresetsOpen || Event.current.type != EventType.Repaint || command?.SandboxMember == null ||
                command.SandboxPiles.Count == 0) return;
            SupplyMarkers.Draw(sandboxCamera.ViewCamera, command.SandboxPiles, sandboxSupplyLayout, UnitCommand.SandboxSupplyVisibility);
        }

        private void OpenSandbox()
        {
            if (command.ActiveEncounter != null || command.SandboxTimeline?.Valid != true) return;
            sandboxSeconds = 0;
            sandboxOpen = true;
            DrawSandbox();
        }

        private void DrawSandbox()
        {
            var timeline = command.SandboxTimeline;
            StartSavePage("SandboxMode");
            Label(saveCard, UiText.Get("SandboxScope"), 24, 74, 630, 48, 16);
            var clock = Label(saveCard, "", 24, 137, 630, 31, 20);
            var phase = Label(saveCard, "", 24, 232, 630, 42, 17);
            phase.gameObject.name = "Sandbox Timeline Phase";

            var track = Element<Image>(saveCard, "Sandbox Preview Time", new Vector2(620, 32), new Vector2(24, -180));
            track.color = new Color(.14f, .21f, .23f);
            var area = new GameObject("Handle Area", typeof(RectTransform)).GetComponent<RectTransform>();
            area.SetParent(track.transform, false);
            area.anchorMin = Vector2.zero;
            area.anchorMax = Vector2.one;
            area.offsetMin = new Vector2(12, 0);
            area.offsetMax = new Vector2(-12, 0);
            var handle = Element<Image>(area, "Time Handle", new Vector2(22, 32), Vector2.zero);
            handle.rectTransform.anchorMax = new Vector2(0, 1);
            handle.rectTransform.anchorMin = new Vector2(0, 0);
            handle.rectTransform.sizeDelta = new Vector2(22, 0);
            handle.rectTransform.pivot = new Vector2(.5f, .5f);
            handle.color = new Color(.48f, .77f, .79f);

            var slider = track.gameObject.AddComponent<Slider>();
            slider.targetGraphic = handle;
            slider.handleRect = handle.rectTransform;
            slider.minValue = 0;
            slider.maxValue = timeline.closeSeconds;
            slider.wholeNumbers = true;
            slider.SetValueWithoutNotify(sandboxSeconds);
            slider.onValueChanged.AddListener(ShowTime);
            ShowTime(slider.value);

            AddMilestone("Sandbox Reveal", "SandboxReveal", 24, timeline.revealSeconds);
            AddMilestone("Sandbox Arrival", "SandboxArrival", 238, timeline.arrivalSeconds);
            AddMilestone("Sandbox Deadline", "SandboxDeadline", 452, timeline.closeSeconds);
            SaveButton(saveCard, "Reset Sandbox Time", "SandboxReset", 24, 448, 186, () => slider.value = 0);
            SaveButton(saveCard, "Enter Sandbox Session", "SandboxEnterMap", 222, 448, 277, OpenSandboxSession);
            SaveButton(saveCard, "Close Sandbox Mode", "SaveBack", 511, 448, 143, CloseSaveMenu);

            void AddMilestone(string name, string key, float x, float seconds)
            {
                var button = SaveButton(saveCard, name, key, x, 301, 202, () => slider.value = seconds);
                button.GetComponentInChildren<Text>().text = UiText.Get(key, UiText.MinutesSeconds((int)seconds));
            }

            void ShowTime(float seconds)
            {
                sandboxSeconds = seconds;
                var preview = new MapEvacuation(timeline, null, null);
                preview.Advance(seconds);
                string statusKey = preview.DeadlineReached ? "SandboxClosed" : preview.Phase switch
                {
                    EvacuationPhase.Hidden => "SandboxHidden",
                    EvacuationPhase.Incoming => "SandboxIncoming",
                    _ => "SandboxBoarding"
                };
                clock.text = UiText.Get("SandboxClock", UiText.MinutesSeconds((int)preview.Elapsed));
                phase.text = UiText.Get(statusKey, UiText.MinutesSeconds((int)Math.Ceiling(preview.SecondsLeft)));
            }
        }
    }
}
