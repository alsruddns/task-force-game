using System.Collections.Generic;
using Unity.Profiling;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;

namespace TaskForce.Rts
{
    public sealed partial class PrototypeHud : MonoBehaviour
    {
        [SerializeField] private UnitSelection selection;
        [SerializeField] private UnitCommand command;
        [SerializeField] private RtsCameraController cameraController;
        [SerializeField] private Text selectedText;
        [SerializeField] private Text statusText;
        [SerializeField] private Button resetCameraButton;

        private Text progressionText;
        private Text languageLabel;
        private Button languageButton;
        private Text survivalTitle;
        private Text controlsLabel;
        private RectTransform cameraTools;
        private Text survivalPresetLabel;
        private Text takeSupplyLabel;
        private Text treatmentLabel;
        private Text cureLabel;
        private Text[] hudLabels;
        private string statusKey = "Ready";
        private object[] statusArguments = System.Array.Empty<object>();
        private readonly List<SquadUnit> supportSources = new();
        private SupportActionPresentation? supportResult;
        private double supportResultUntil;
        private (string Id, SupportActionPhase Phase, int Tenths, int Slot, bool Korean)? shownSupport;
        private bool placingFlare;
        private Text memberText;
        private RectTransform squadPanel;
        private RectTransform objectivePanel;
        private RectTransform quickActions;
        private RectTransform detailsPanel;
        private Button detailsButton;
        private Text detailsButtonText;
        private bool detailsOpen;
        private Text stanceText, shieldText;
        private Text sprintText;
        private RectTransform sprintBar;
        private RectTransform sprintFill;
        private int displayedSprintPercent = -1;
        private bool displayedSprintRequested;
        private bool displayedSprinting, displayedSprintWarning, displayedExhausted;
        private Button testFlareButton;
        private Text testFlareText;
        private MapFloorRules floorRules;
        private Text floorLabel;
        private float nextSelectionFloorRefresh;
        private (int Count, int Total, int Floor, bool Korean)? displayedSelection;
        private Text markerLabel;
        private (int Floor, bool Automatic, bool Placing) displayedMapControls;
        private Button waveButton;
        private Text waveText;
        private Button extractionButton;
        private Text extractionText;
        private Button survivalButton;
        private Text suppliesText;
        private Button takeTreatmentButton;
        private Button useTreatmentButton;
        private Button useCureButton;
        private Text infectionText, injuryList, injuryTreatmentText;
        private RectTransform injuryPanel, injuryTreatmentTooltip;
        private bool hoveringInjuries;
        private readonly System.Text.StringBuilder injuryTreatments = new();
        private static readonly (InjuryTreatment Treatment, string Label)[] InjuryTreatmentLabels =
        {
            (InjuryTreatment.InfectionCure, "InjuryCareInfection"),
            (InjuryTreatment.MedicAid, "InjuryCareMedic"),
            (InjuryTreatment.FirstAidItem, "InjuryCareItem"),
            (InjuryTreatment.SelfAid, "InjuryCareSelf"),
            (InjuryTreatment.GroupAid, "InjuryCareGroup"),
            (InjuryTreatment.FieldMedicSelfAid, "InjuryCareFieldMedic")
        };
        private int injuryStamp = -1;
        private readonly System.Text.StringBuilder injuryLines = new();
        private Combatant healthSubject;
        private UnitInventory inventorySubject;
        private WaveSession observedWave;
        private RtsInputController input;
        private SquadUnit inspectedUnit;
        private const int WindRowHeight = 42;
        private Text worldTimeLabel, weatherLabel, windLabel, windCountdown;
        private Text matchElapsedLabel;
        private int shownMatchSeconds = -1;
        private (bool Korean, WindDirection Direction, int Speed, int? Seconds)? shownWind;
        private (bool Korean, WeatherKind Kind, int Level, string Region, int Remaining)? shownWeather;
        private (bool Korean, bool Night, bool Permanent, int Minute)? shownWorldTime;

        private static readonly (HudDisplay Layer, string Label)[] QuickDisplayRows =
        {
            (HudDisplay.Names, "DisplayNames"), (HudDisplay.Health, "DisplayHealth"),
            (HudDisplay.Levels, "DisplayLevels"), (HudDisplay.Placement, "DisplayPlacement"),
            (HudDisplay.Minimap, "DisplayMinimap"), (HudDisplay.MapSquad, "DisplayMapSquad"),
            (HudDisplay.MapObjectives, "DisplayMapObjectives"), (HudDisplay.MapNotes, "DisplayMapNotes"),
            (HudDisplay.MapWeather, "DisplayMapWeather"), (HudDisplay.MapSupplies, "DisplayMapSupplies"),
            (HudDisplay.MapFacilities, "DisplayMapFacilities"), (HudDisplay.MapSurveyAreas, "DisplayMapSurveyAreas"),
            (HudDisplay.TerrainContamination, "DisplayTerrainContamination")
        };

        private RectTransform quickDisplay, quickDisplayRows;
        private Text quickDisplayCaption;
        private Text[] quickDisplayLabels;
        private HudDisplay shownQuickDisplayLayers;

        private DisplayCanvasScale hudScaling;
        internal Canvas GameplayCanvas => objectivePanel.GetComponentInParent<Canvas>();

        private void Awake()
        {
            objectivePanel = (RectTransform)selectedText.transform.parent;
            var canvas = objectivePanel.parent;
            if (command.HasMapSettlement && canvas.TryGetComponent<CanvasScaler>(out var scaler))
                hudScaling = new DisplayCanvasScale(scaler, new Vector2(1280, 720));
            var tools = cameraTools = CreatePanel("Camera and Training Tools", canvas, Vector2.one, new Vector2(-16, -16), new Vector2(330, 108));
            survivalTitle = objectivePanel.Find("Title").GetComponent<Text>();
            survivalTitle.color = selectedText.color;
            languageButton = CreateHudButton(objectivePanel, "HUD Language Button", 6, out languageLabel, 204, 120);
            languageButton.onClick.AddListener(ToggleLanguage);
            if (command.IsMapPreview)
            {
                var clockPanel = CreatePanel("World Clock Panel", canvas, new Vector2(.5f, 1),
                    new Vector2(0, -12), new Vector2(190, 30));
                clockPanel.GetComponent<Image>().raycastTarget = false;
                worldTimeLabel = CreateLabel("World Clock", clockPanel, 8, 3, 174);
                worldTimeLabel.alignment = TextAnchor.MiddleCenter;
                var weatherPanel = CreatePanel("World Weather Panel", canvas, Vector2.one,
                    new Vector2(-12, -57), new Vector2(336, 108));
                weatherPanel.GetComponent<Image>().raycastTarget = false;
                weatherLabel = CreateLabel("Weather Status", weatherPanel, 12, 5, 312);
                PositionTop(weatherLabel.rectTransform, 12, 5, 312, 44);
                windLabel = CreateLabel("Wind Status", weatherPanel, 12, 51, 312);
                windCountdown = CreateLabel("Wind Update Timing", weatherPanel, 12, 75, 312);
                clockPanel.gameObject.SetActive(false);
                CreateSurvivalWavePanel();
                CreateRegionalWeatherMap(canvas);
                if (disasterMap != null)
                {
                    weatherPanel.SetParent(disasterMap, false);
                    weatherPanel.anchorMin = weatherPanel.anchorMax = Vector2.up;
                    weatherPanel.pivot = Vector2.zero;
                    weatherPanel.anchoredPosition = new Vector2(0, 24);
                    weatherPanel.sizeDelta = new Vector2(194, 60);
                    matchElapsedLabel = CreateLabel("Match elapsed", weatherPanel, 8, 1, 178);
                    PositionTop(weatherLabel.rectTransform, 8, 21, 178, 20);
                    PositionTop(windLabel.rectTransform, 8, 40, 178, 20);
                    windLabel.resizeTextForBestFit = true;
                    windLabel.resizeTextMinSize = 10;
                    windLabel.resizeTextMaxSize = 14;
                    windCountdown.gameObject.SetActive(false);
                }
                CreateWeatherRadioPanel();
                CreateEvacuationPanel(canvas);
            }

            var controls = (RectTransform)objectivePanel.Find("Controls");
            controls.SetParent(tools, false);
            PositionTop(controls, 12, 8, 306, 58);
            controlsLabel = controls.GetComponent<Text>();
            controlsLabel.resizeTextForBestFit = true;
            controlsLabel.resizeTextMinSize = 10;
            controlsLabel.resizeTextMaxSize = controlsLabel.fontSize;
            ((RectTransform)resetCameraButton.transform).SetParent(tools, false);
            PositionTop((RectTransform)resetCameraButton.transform, 12, 68, 132, 28);
            input = command.GetComponent<RtsInputController>();
            testFlareButton = CreateHudButton(tools, "Test Flare Button", 68, out testFlareText, 152, 166);
            RefreshFlareButton(false);
            floorRules = command.GetComponent<MapFloorRules>();
            if (floorRules != null)
            {
                var floorButton = CreateHudButton(objectivePanel, "Floor View Button", 40, out floorLabel, 12, 150);
                floorButton.onClick.AddListener(() =>
                {
                    UnityEngine.EventSystems.EventSystem.current?.SetSelectedGameObject(null);
                    floorRules.CycleFloor();
                });
                if (floorRules.HasPlacementMarker)
                {
                    var markerButton = CreateHudButton(objectivePanel, "Placement Test Button", 40, out markerLabel, 170, 154);
                    markerButton.onClick.AddListener(input.ToggleMarkerPlacement);
                }
            }

            waveButton = CreateHudButton(objectivePanel, "Wave Demo Button", 42, out waveText);

            extractionButton = CreateHudButton(objectivePanel, "Extraction Demo Button", 75, out extractionText);

            survivalButton = CreateHudButton(objectivePanel, "Survival Preset Button", 108, out survivalPresetLabel);
            objectivePanel.sizeDelta = new Vector2(336, 146);

            squadPanel = CreatePanel("Squad HUD", canvas, new Vector2(.5f, 0), new Vector2(0, 12), new Vector2(520, 74));
            selectedText.transform.SetParent(squadPanel, false);
            PositionTop(selectedText.rectTransform, 12, 8, 130, 23);
            statusText.transform.SetParent(squadPanel, false);
            PositionTop(statusText.rectTransform, 146, 9, 270, 22);
            detailsButton = CreateHudButton(squadPanel, "Unit Details Button", 6, out detailsButtonText, 416, 92);
            memberText = CreateLabel("Selected Unit Summary", squadPanel, 12, 33, 238);
            memberText.fontStyle = FontStyle.Bold;
            suppliesText = CreateLabel("Selected Treatment Status", squadPanel, 260, 33, 248);
            sprintText = CreateLabel("Selected Unit Sprint", squadPanel, 12, 55, 248);
            infectionText = CreateLabel("Selected Infection Status", squadPanel, 260, 55, 248);
            sprintBar = CreateBarPart("Stamina Bar", squadPanel, new Color(.16f, .24f, .26f));
            PositionTop(sprintBar, 12, 76, 172, 4);
            sprintFill = CreateBarPart("Stamina Fill", sprintBar, selectedText.color);
            sprintFill.anchorMin = Vector2.zero;
            sprintFill.anchorMax = Vector2.one;
            sprintFill.offsetMin = sprintFill.offsetMax = Vector2.zero;
            sprintBar.gameObject.SetActive(false);

            quickActions = new GameObject("Quick Supplies", typeof(RectTransform)).GetComponent<RectTransform>();
            quickActions.SetParent(squadPanel, false);
            PositionTop(quickActions, 0, 86, 520, 32);
            takeTreatmentButton = CreateHudButton(quickActions, "Take Treatment Button", 0, out takeSupplyLabel, 12, 160);
            useTreatmentButton = CreateHudButton(quickActions, "Use Treatment Button", 0, out treatmentLabel, 180, 160);
            useCureButton = CreateHudButton(quickActions, "Use Infection Cure Button", 0, out cureLabel, 348, 160);

            detailsPanel = CreatePanel("Unit Details", squadPanel, new Vector2(0, 1), new Vector2(12, -122), new Vector2(496, 48));
            progressionText = CreateLabel("Selected Unit Progression", detailsPanel, 8, 3, 480);
            stanceText = CreateLabel("Selected Unit Stance", detailsPanel, 8, 24, 480);
            if (command.IsMapPreview)
                shieldText = CreateLabel("Selected Unit Shield", detailsPanel, 230, 24, 120);
            if (command.IsMapPreview)
            {
                injuryPanel = CreatePanel("Selected Unit Injuries", canvas, Vector2.one, new Vector2(-16, -130), new Vector2(250, 30));
                injuryList = CreateLabel("Injury Timers", injuryPanel, 10, 5, 230);
                injuryList.alignment = TextAnchor.UpperLeft;
                injuryTreatmentTooltip = CreatePanel("Injury treatment tooltip", injuryPanel, Vector2.up,
                    new Vector2(-8, 0), new Vector2(310, 30));
                injuryTreatmentTooltip.pivot = Vector2.one;
                injuryTreatmentTooltip.GetComponent<Image>().raycastTarget = false;
                injuryTreatmentText = CreateLabel("Injury treatment guidance", injuryTreatmentTooltip, 10, 5, 290);
                injuryTreatmentText.alignment = TextAnchor.UpperLeft;
                injuryTreatmentTooltip.gameObject.SetActive(false);
                var hover = injuryPanel.gameObject.AddComponent<EventTrigger>();
                var enter = new EventTrigger.Entry { eventID = EventTriggerType.PointerEnter };
                enter.callback.AddListener(_ =>
                {
                    hoveringInjuries = true;
                    injuryStamp = -1;
                    RefreshInjuryTimers();
                });
                hover.triggers.Add(enter);
                var exit = new EventTrigger.Entry { eventID = EventTriggerType.PointerExit };
                exit.callback.AddListener(_ => HideInjuryTreatmentTooltip());
                hover.triggers.Add(exit);
                injuryPanel.gameObject.SetActive(false);
            }
            CreateRosterStrip();
            CreateInventoryPanel(canvas);
            CreateSkillPanel(canvas);
            CreateInstallationPanel(canvas);
            CreateGrowthPanel(canvas);
            CreateAutoMedicalControls();
            CreateAutomaticRecoveryControls(canvas);
            if (command.HasMapSettlement) itemEnhancementText = CreateLabel("Active item enhancements", detailsPanel, 8, 48, 480);
            CreateMatchDock(canvas);
            if (command.HasMapSettlement) CreateQuickDisplay(canvas);
            CreateStatusEmphasis();
            hudLabels = canvas.GetComponentsInChildren<Text>(true);
            RefreshDetails();
        }

        private void CreateQuickDisplay(Transform canvas)
        {
            const float width = 238, rowHeight = 27;
            quickDisplay = CreatePanel("Quick Display Edge", canvas, Vector2.one, new Vector2(0, -178), new Vector2(104, 28));
            var toggle = CreateHudButton(quickDisplay, "Toggle Quick Display", 0, out quickDisplayCaption, 0, 104);
            toggle.onClick.AddListener(() =>
            {
                if (!ShowsQuickDisplays) return;
                quickDisplayRows.gameObject.SetActive(!quickDisplayRows.gameObject.activeSelf);
                UnityEngine.EventSystems.EventSystem.current?.SetSelectedGameObject(null);
                RefreshQuickDisplayCaptions();
            });
            quickDisplayRows = CreatePanel("Quick Display Panel", quickDisplay, Vector2.one, new Vector2(0, -28),
                new Vector2(width, (QuickDisplayRows.Length + 1) * rowHeight + 8));
            quickDisplayLabels = new Text[QuickDisplayRows.Length];
            for (int i = 0; i < QuickDisplayRows.Length; i++)
            {
                HudDisplay layer = QuickDisplayRows[i].Layer;
                var row = CreateHudButton(quickDisplayRows, "Quick Display " + layer, 4 + i * rowHeight,
                    out quickDisplayLabels[i], 4, width - 8);
                ((RectTransform)row.transform).SetSizeWithCurrentAnchors(RectTransform.Axis.Vertical, rowHeight - 2);
                var label = quickDisplayLabels[i];
                label.fontSize = 13;
                label.resizeTextForBestFit = true;
                label.resizeTextMinSize = 10;
                label.resizeTextMaxSize = 13;
                row.onClick.AddListener(() =>
                {
                    if (!ShowsQuickDisplays) return;
                    command.Display.Toggle(layer);
                    UnityEngine.EventSystems.EventSystem.current?.SetSelectedGameObject(null);
                    RefreshQuickDisplayCaptions();
                });
            }
            CreateTerrainDisplay(canvas, width, 4 + QuickDisplayRows.Length * rowHeight, rowHeight);
            quickDisplayRows.gameObject.SetActive(false);
            quickDisplay.gameObject.SetActive(false);
            RefreshQuickDisplayCaptions();
        }

        private void RefreshQuickDisplayCaptions()
        {
            if (quickDisplay == null) return;
            shownQuickDisplayLayers = command.Display.VisibleLayers;
            terrainPreviewLabel.text = UiText.Get("DisplayTerrainContaminationPreview");
            quickDisplayCaption.text = (quickDisplayRows.gameObject.activeSelf ? "› " : "☰ ") + UiText.Get("QuickDisplay");
            for (int i = 0; i < QuickDisplayRows.Length; i++)
            {
                var row = QuickDisplayRows[i];
                quickDisplayLabels[i].text = UiText.Get("DisplayToggle", UiText.Get(row.Label),
                    UiText.Get(command.Display.Shows(row.Layer) ? "DisplayOn" : "DisplayOff"));
            }
        }

        private bool ShowsQuickDisplays => command.AcceptsWorldInput && !MapNotesOpen && !LiveGrowthPlanOpen &&
            command.GetComponent<FormationPanel>()?.SaveMenuOpen != true;

        internal bool PointerOverQuickDisplay(Vector2 position) =>
            quickDisplay != null && quickDisplay.gameObject.activeInHierarchy && ShowsQuickDisplays &&
            (RectTransformUtility.RectangleContainsScreenPoint(quickDisplay, position) ||
                (quickDisplayRows.gameObject.activeInHierarchy &&
                    RectTransformUtility.RectangleContainsScreenPoint(quickDisplayRows, position)));

        internal void PlacePauseButton(RectTransform button)
        {
            const float gap = 12;
            button.SetParent(cameraTools.parent, false);
            button.anchoredPosition = command.HasMapSettlement ? new Vector2(-12, -12) : cameraTools.anchoredPosition;
            button.sizeDelta = new Vector2(146, 40);
            if (!command.HasMapSettlement) cameraTools.anchoredPosition += Vector2.left * (button.rect.width + gap);
        }

        private static RectTransform CreatePanel(string name, Transform parent, Vector2 anchor, Vector2 position, Vector2 size)
        {
            var panel = new GameObject(name, typeof(RectTransform), typeof(Image));
            panel.transform.SetParent(parent, false);
            panel.GetComponent<Image>().color = new Color(.055f, .085f, .095f, .94f);
            var rect = (RectTransform)panel.transform;
            rect.anchorMin = rect.anchorMax = rect.pivot = anchor;
            rect.anchoredPosition = position;
            rect.sizeDelta = size;
            return rect;
        }

        private static RectTransform CreateBarPart(string name, Transform parent, Color color)
        {
            var part = new GameObject(name, typeof(RectTransform), typeof(Image));
            part.transform.SetParent(parent, false);
            var image = part.GetComponent<Image>();
            image.color = color;
            image.raycastTarget = false;
            return image.rectTransform;
        }

        private static void PositionTop(RectTransform rect, float left, float top, float width, float height)
        {
            rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(0, 1);
            rect.anchoredPosition = new Vector2(left, -top);
            rect.sizeDelta = new Vector2(width, height);
        }

        private Text CreateLabel(string name, RectTransform parent, float left, float top, float width)
        {
            var element = new GameObject(name, typeof(RectTransform), typeof(Text));
            element.transform.SetParent(parent, false);
            var label = element.GetComponent<Text>();
            label.font = selectedText.font;
            label.fontSize = 14;
            label.color = selectedText.color;
            label.raycastTarget = false;
            PositionTop(label.rectTransform, left, top, width, 22);
            return label;
        }

        private Text CreateDamageBadge(RectTransform slot)
        {
            var badge = CreateLabel("Damage Type Badge", slot, 0, 0, 15);
            var rect = badge.rectTransform;
            rect.anchorMin = rect.anchorMax = rect.pivot = Vector2.one;
            rect.anchoredPosition = new Vector2(-2, -1);
            rect.sizeDelta = new Vector2(15, 13);
            badge.fontSize = 10;
            badge.fontStyle = FontStyle.Bold;
            badge.alignment = TextAnchor.MiddleCenter;
            badge.gameObject.SetActive(false);
            return badge;
        }

        private static void RefreshDamageBadge(Text badge, GameDamageType? type)
        {
            string glyph = UiText.DamageGlyph(type);
            badge.text = glyph ?? "";
            badge.gameObject.SetActive(glyph != null);
        }

        private Button CreateHudButton(RectTransform panel, string name, float top, out Text label, float left = 12, float width = 312)
        {
            var control = new GameObject(name, typeof(RectTransform), typeof(Image), typeof(Button));
            control.transform.SetParent(panel, false);
            var rect = (RectTransform)control.transform;
            PositionTop(rect, left, top, width, 28);
            var image = control.GetComponent<Image>();
            image.color = new Color(.18f, .32f, .34f);
            var button = control.GetComponent<Button>();
            button.targetGraphic = image;
            label = CreateLabel("Label", rect, 8, 3, width - 16);
            return button;
        }

        private void RefreshFlareButton(bool placing)
        {
            placingFlare = placing;
            testFlareText.text = UiText.Get(placing ? "AimFlare" : "PlaceFlare");
        }

        private void ToggleLanguage()
        {
            UnityEngine.EventSystems.EventSystem.current?.SetSelectedGameObject(null);
            UiText.ToggleLanguage(persist: !Application.isBatchMode &&
                (UnitCommand.PackagedMap01RosterTest || (!command.Map01RosterTest && !command.QaRolePreview)));
        }

        private void RefreshLanguage()
        {
            Font font = UiText.DisplayFont;
            foreach (var label in hudLabels) label.font = font;
            RefreshQuickDisplayCaptions();
            displayedMapControls = default;
            survivalTitle.text = command.IsMapPreview ? "Map01" : UiText.Get("Survival");
            if (command.IsMapPreview)
            {
                waveButton.gameObject.SetActive(false);
                extractionButton.gameObject.SetActive(false);
                survivalButton.gameObject.SetActive(false);
                testFlareButton.gameObject.SetActive(floorRules != null);
                objectivePanel.sizeDelta = new Vector2(336, floorRules != null ? 80 : 42);
            }
            controlsLabel.text = ShortcutHelp();
            resetCameraButton.GetComponentInChildren<Text>().text = UiText.Get("ResetCamera");
            languageLabel.text = UiText.LanguageButtonLabel;
            languageButton.interactable = UiText.KoreanAvailable;
            survivalPresetLabel.text = UiText.Get("SurvivalPreset");
            RefreshPickupShortcut();
            treatmentLabel.text = UiText.Get("UseTreatment");
            cureLabel.text = UiText.Get("UseCure");
            RefreshFlareButton(placingFlare);
            if (observedWave == null)
            {
                waveText.text = UiText.Get("WaveDemo");
                extractionText.text = UiText.Get("ExtractionDemo");
            }
            else RefreshWaveStatus(observedWave.Status);

            RefreshSelection();
            displayedSprintPercent = -1;
            nextSkillRefresh = 0;
            LateUpdate();
            RefreshStatusText();
        }

        private void ShowMarkerResult(MapPlacementResult result) => ShowStatus(result switch
        {
            MapPlacementResult.Placed => "MapMarkerPlaced",
            MapPlacementResult.OutsideMap => "MapOutside",
            MapPlacementResult.Occupied => "MapOccupied",
            MapPlacementResult.ForbiddenTerrain => "MapForbidden",
            _ => "MapUnsupported"
        });

        private void ShowStatus(string key, params object[] arguments)
        {
            statusKey = key;
            statusArguments = arguments;
            RefreshStatusText();
        }

        internal void ShowPassageStatus(string key) => ShowStatus(key);

        internal void ShowSkippedCheckpointMoves()
        {
            bool pickupSkipped = statusKey == "SupplyRestoreSkipped";
            ShowStatus("SaveResumedMovementNotice", pickupSkipped);
        }

        internal void ShowBackupResumeStatus() =>
            ShowStatus(statusKey == "SaveResumedMovementNotice" ? "SaveBackupMovementNotice" :
                statusKey == "SupplyRestoreSkipped" ? "SaveResumedFromBackupPickupSkipped" : "SaveResumedFromBackup",
                statusArguments);

        internal void ShowGeneralJumpResult(bool landed, bool coolingDown) =>
            ShowStatus(landed ? "JumpCompleted" : coolingDown ? "JumpNotReady" : "JumpLandingUnavailable");

        private void RefreshStatusText() => RefreshStatusText(force: true);

        private void RefreshStatusText(bool force)
        {
            if (input.PreparingJump)
            {
                string key = "JumpPreparationUnavailable";
                if (input.CanAimGeneralJump)
                    key = input.HasLinkedGeneralJumpLandings ? "JumpPreparationLinked" : "JumpPreparation";
                string prompt = UiText.Get(key);
                if (statusText.text != prompt) statusText.text = prompt;
                shownSupport = null;
                shownInstallationWork = null;
                return;
            }

            if (supportResult.HasValue && Time.unscaledTimeAsDouble >= supportResultUntil)
                supportResult = null;
            var state = supportResult;
            // Display one action at a time, preferring a cast in progress over a brief result.
            foreach (var unit in selection.Selected)
            {
                if (unit.CurrentSupportAction is not { } active) continue;
                state = active;
                break;
            }

            if (state is not { } support)
            {
                if (!TryShowInstallationWork(force || shownSupport.HasValue))
                {
                    if (force || shownSupport.HasValue || shownInstallationWork.HasValue)
                        statusText.text = statusKey is "SaveResumedMovementNotice" or "SaveBackupMovementNotice"
                            ? UiText.Get(statusKey, UiText.CheckpointMoveNotice(command.SkippedCheckpointMoves)) +
                                (statusArguments is { Length: > 0 } && statusArguments[0] is true
                                    ? " · " + UiText.Get("SupplyRestoreSkipped") : "")
                            : statusKey is "InventoryAimAid" or "InventoryAimItem"
                                ? UiText.Get(statusKey, command.Display.Shortcuts.KeyLabel(ShortcutAction.Cancel))
                                : UiText.Get(statusKey, statusArguments);
                    shownInstallationWork = null;
                }
                shownSupport = null;
                return;
            }

            shownInstallationWork = null;
            int tenths = Mathf.CeilToInt((float)(support.RemainingSeconds * 10));
            int slot = 0;
            if (selection.Selected.Count > 1)
            {
                var members = selection.Units;
                for (int i = 0; i < members.Count; i++)
                {
                    if (members[i].UnitId != support.SourceUnitId) continue;
                    slot = i + 1;
                    break;
                }
            }

            var stamp = (support.ActionId, support.Phase, tenths, slot, UiText.IsKorean);
            if (!force && shownSupport == stamp) return;
            shownSupport = stamp;
            string skill = UiText.Get(SkillCatalog.Find(support.SkillId)?.LabelKey ?? "SupportAction");
            string message = support.Phase switch
            {
                SupportActionPhase.Approaching => UiText.Get("SupportApproaching", skill),
                SupportActionPhase.Preparing => UiText.Get("SupportPreparing", skill, tenths / 10d),
                SupportActionPhase.Interrupted => UiText.Get("SupportInterrupted", skill),
                _ => UiText.Get("SupportCompleted", skill)
            };
            statusText.text = slot > 0 ? UiText.Get("SupportMemberStatus", slot, message) : message;
        }

        private void OnSupportActionChanged(SupportActionPresentation action)
        {
            if (action.Phase is SupportActionPhase.Interrupted or SupportActionPhase.Completed)
            {
                supportResult = action;
                supportResultUntil = Time.unscaledTimeAsDouble + MissionSubtitles.CaptionSeconds;
            }
            else if (supportResult?.SourceUnitId == action.SourceUnitId)
                supportResult = null;
            RefreshStatusText(force: false);
        }

        private void UnbindSupportSources()
        {
            foreach (var unit in supportSources)
            {
                unit.SupportActionChanged -= OnSupportActionChanged;
                unit.InstallationWorkFinished -= OnInstallationWorkFinished;
            }
            supportSources.Clear();
        }

        private void StartRegularDemo() => StartWave(command.StartWaveDemo());

        private void StartExtractionDemo() => StartWave(command.StartSurvival(useDemoTime: true));

        private void StartSurvivalPreset() => StartWave(command.StartSurvival());

        private void StartWave(bool started)
        {
            if (!started && command.ActiveEncounter?.WaveDemo != null) return;
            if (!started)
            {
                ShowStatus("WaveUnavailable");
                return;
            }
            UnityEngine.EventSystems.EventSystem.current?.SetSelectedGameObject(null);
            BindWave(command.ActiveEncounter.WaveDemo);
        }

        private void BindWave(WaveSession session)
        {
            if (observedWave != null) observedWave.StatusChanged -= RefreshWaveStatus;
            observedWave = session;
            if (observedWave == null) return;

            waveButton.interactable = false;
            extractionButton.interactable = false;
            survivalButton.gameObject.SetActive(false);
            objectivePanel.sizeDelta = new Vector2(336, 112);
            observedWave.StatusChanged += RefreshWaveStatus;
            RefreshWaveStatus(observedWave.Status);
        }

        private void RefreshWaveStatus(WaveStatus snapshot)
        {
            if (snapshot.Phase == WavePhase.Regular)
            {
                int regularSpawned = snapshot.LastSpawned - (snapshot.SpawnedMiniBoss ? 1 : 0);
                string warning = snapshot.Number > 0 && regularSpawned < snapshot.RequestedPoints
                    ? UiText.Get("WaveShortage", regularSpawned, snapshot.RequestedPoints) : "";
                waveText.text = UiText.Get("Wave", snapshot.Number, snapshot.SecondsUntilNext, snapshot.RemainingEnemies, warning);
                extractionText.text = snapshot.SecondsUntilFinal is int seconds
                    ? observedWave.FullSurvival ? UiText.Get("SurviveUntil", UiText.MinutesSeconds(seconds)) : UiText.Get("FinalInSeconds", seconds)
                    : "";
                return;
            }

            if (snapshot.Phase == WavePhase.Cleared) RefreshSupplies();
            waveText.text = UiText.Get("FinalWave", snapshot.Number, snapshot.RemainingEnemies);
            extractionText.text = snapshot.Phase switch
            {
                WavePhase.Extraction => UiText.Get("Board", snapshot.Boarding.Boarded, snapshot.Boarding.Required),
                WavePhase.Cleared => UiText.Get("ExtractionComplete"),
                _ => UiText.Get("MissingRescue")
            };
        }

        private void OnEnable()
        {
            selection.SelectionChanged += RefreshSelection;
            detailsButton.onClick.AddListener(ToggleDetails);
            takeTreatmentButton.onClick.AddListener(TakeTreatment);
            useTreatmentButton.onClick.AddListener(UseTreatment);
            useCureButton.onClick.AddListener(UseInfectionCure);
            testFlareButton.onClick.AddListener(input.ToggleTestFlarePlacement);
            waveButton.onClick.AddListener(StartRegularDemo);
            extractionButton.onClick.AddListener(StartExtractionDemo);
            survivalButton.onClick.AddListener(StartSurvivalPreset);
            BindWave(command.ActiveEncounter?.WaveDemo);
            input.TestFlarePlacementChanged += RefreshFlareButton;
            input.InventorySlotUsed += ShowSupplyResult;
            command.TargetedSupplyChanged += ShowTargetedSupplyResult;
            command.ObjectiveInteractionChanged += ShowObjectiveResult;
            input.RescueOrderIssued += ShowRescueOrderResult;
            command.RescueApproachFailed += ShowRescueApproachFailure;
            input.MarkerPlacementResult += ShowMarkerResult;
            input.JumpPreparationChanged += RefreshStatusText;
            command.MoveIssued += ShowCommand;
            command.StanceChanged += RefreshStance;
            resetCameraButton.onClick.AddListener(cameraController.ResetCamera);
            UiText.Changed += RefreshLanguage;
            RefreshLanguage();
        }

        private void Start() => RefreshSelection();

        private void OnDisable()
        {
            UiText.Changed -= RefreshLanguage;
            ReleaseTerrainDisplay();
            selection.SelectionChanged -= RefreshSelection;
            UnbindSupportSources();
            supportResult = null;
            lastInstallationWork = null;
            detailsButton.onClick.RemoveListener(ToggleDetails);
            takeTreatmentButton.onClick.RemoveListener(TakeTreatment);
            useTreatmentButton.onClick.RemoveListener(UseTreatment);
            useCureButton.onClick.RemoveListener(UseInfectionCure);
            BindSupplies(null);
            testFlareButton.onClick.RemoveListener(input.ToggleTestFlarePlacement);
            waveButton.onClick.RemoveListener(StartRegularDemo);
            extractionButton.onClick.RemoveListener(StartExtractionDemo);
            survivalButton.onClick.RemoveListener(StartSurvivalPreset);
            BindWave(null);
            input.TestFlarePlacementChanged -= RefreshFlareButton;
            input.InventorySlotUsed -= ShowSupplyResult;
            command.TargetedSupplyChanged -= ShowTargetedSupplyResult;
            command.ObjectiveInteractionChanged -= ShowObjectiveResult;
            input.RescueOrderIssued -= ShowRescueOrderResult;
            command.RescueApproachFailed -= ShowRescueApproachFailure;
            input.MarkerPlacementResult -= ShowMarkerResult;
            input.JumpPreparationChanged -= RefreshStatusText;
            Inspect(null);
            command.MoveIssued -= ShowCommand;
            command.StanceChanged -= RefreshStance;
            if (resetCameraButton != null)
                resetCameraButton.onClick.RemoveListener(cameraController.ResetCamera);
        }

        private void RefreshSelection()
        {
            int count = selection.Selected.Count;
            UnbindSupportSources();
            bool resultSourceSelected = false;
            foreach (var unit in selection.Selected)
            {
                supportSources.Add(unit);
                unit.SupportActionChanged += OnSupportActionChanged;
                unit.InstallationWorkFinished += OnInstallationWorkFinished;
                resultSourceSelected |= supportResult?.SourceUnitId == unit.UnitId;
            }
            if (!resultSourceSelected) supportResult = null;
            if (lastInstallationWork is { } work && command.ActiveSkillUnit != work.Source)
                lastInstallationWork = null;
            RefreshStatusText();
            RefreshSelectionLabel();
            var nextInspected = count == 1 ? selection.Selected[0] : null;
            if ((SkillInvestmentOpen || AttributeRowsOpen) && nextInspected != inspectedUnit)
            {
                // A press from the old panel must neither invest for the new unit nor reach the world.
                growthInvestmentSelectionChangedOn = Time.frameCount;
                command.GetComponent<FormationPanel>()?.SuppressWorldInputForFrame();
            }
            Inspect(nextInspected);
            BindSupplies(inspectedUnit);
            if (inspectedUnit == null) detailsOpen = false;
            RefreshDetails();
        }

        private void RefreshSelectionLabel()
        {
            nextSelectionFloorRefresh = Time.unscaledTime + .1f;
            var units = selection.Selected;
            var floors = floorRules ?? command.ActiveEncounter?.PlacementFloors;
            int floor = 0;
            if (floors != null && units.Count > 0)
            {
                floor = floors.FloorAt(units[0].transform.position);
                for (int index = 1; index < units.Count; index++)
                {
                    if (floors.FloorAt(units[index].transform.position) == floor) continue;
                    floor = -1;
                    break;
                }
            }

            var state = (Count: units.Count, Total: selection.Units.Count, Floor: floor, Korean: UiText.IsKorean);
            if (displayedSelection == state) return;
            displayedSelection = state;
            selectedText.text = floor switch
            {
                -1 => UiText.Get("SelectionMixedFloors", state.Count, state.Total),
                0 => UiText.Get("Selected", state.Count, state.Total),
                _ => UiText.Get("SelectionFloor", state.Count, state.Total, floor)
            };
        }

        private void ToggleDetails()
        {
            if (inspectedUnit == null) return;
            if (!detailsOpen) CloseGrowthInvestment();
            detailsOpen = !detailsOpen;
            RefreshDetails();
            UnityEngine.EventSystems.EventSystem.current?.SetSelectedGameObject(null);
        }

        private void RefreshDetails()
        {
            bool hasMember = inspectedUnit != null;
            detailsButton.gameObject.SetActive(hasMember);
            detailsButtonText.text = UiText.Get(detailsOpen ? "HideDetails" : "Details");
            detailsPanel.gameObject.SetActive(hasMember && detailsOpen);
            PositionTop(quickActions, 0, command.HasMapSettlement ? 125 : hasMember ? 86 : 36, 520, 32);
            int idleHeight = growthSelectionHint != null && selection.Selected.Count > 1 ? 96 : 74;
            bool medical = RefreshAutoMedicalControls();
            bool recovery = PositionAutomaticRecoveryButton(medical);
            int controlsOffset = recovery ? 32 : 0;
            int detailsHeight = (medical ? 80 : 48) + controlsOffset;
            itemEnhancementRows = RefreshItemEnhancementStatus();
            int enhancementHeight = itemEnhancementRows * 22;
            if (enhancementHeight > 0)
                PositionTop(itemEnhancementText.rectTransform, 8, detailsHeight, 480, enhancementHeight);
            int supportStatHeight = supportStatStatus != null && supportStatStatus.gameObject.activeSelf ? 18 : 0;
            if (growthPanel != null)
                growthPanel.anchoredPosition = new Vector2(0, command.HasMapSettlement
                    ? 312 + controlsOffset + enhancementHeight + supportStatHeight : 196);
            if (command.HasMapSettlement)
            {
                quickActions.gameObject.SetActive(hasMember && detailsOpen);
                cameraTools.gameObject.SetActive(detailsOpen);

                int statusHeight = 38 + supportStatHeight;
                detailsPanel.anchorMin = detailsPanel.anchorMax = Vector2.up;
                detailsPanel.anchoredPosition = new Vector2(0, 126 + detailsHeight + enhancementHeight + statusHeight);
                detailsPanel.sizeDelta = new Vector2(496, detailsHeight + enhancementHeight + statusHeight);
                squadPanel.sizeDelta = new Vector2(360, 166);
                if (rosterPanel != null) rosterPanel.anchoredPosition = new Vector2(80, 4);
                if (itemEnhancementText != null && enhancementHeight > 0)
                    PositionTop(itemEnhancementText.rectTransform, 8, detailsHeight + statusHeight, 480, enhancementHeight);
                if (combatStats != null)
                    PositionTop(combatStats.rectTransform, 8, detailsHeight, 480, 18);
                if (traitStatus != null)
                    PositionTop(traitStatus.rectTransform, 8, detailsHeight + 18, 480, 18);
                if (supportStatHeight > 0)
                    PositionTop(supportStatStatus.rectTransform, 8, detailsHeight + 36, 480, 18);
            }
            else
            {
                detailsPanel.sizeDelta = new Vector2(496, detailsHeight + enhancementHeight);
                squadPanel.sizeDelta = new Vector2(520, hasMember ? (detailsOpen ? 130 + detailsHeight + enhancementHeight : 122) : idleHeight);
            }
            RefreshGrowth();
        }

        private void BindSupplies(SquadUnit unit)
        {
            if (healthSubject != null)
            {
                healthSubject.HealthChanged -= RefreshSupplies;
                healthSubject.InfectionChanged -= RefreshSupplies;
            }
            if (inventorySubject != null) inventorySubject.Changed -= OnInventoryHudChanged;
            healthSubject = unit != null ? unit.GetComponent<Combatant>() : null;
            inventorySubject = unit != null ? unit.Inventory : null;
            if (healthSubject != null)
            {
                healthSubject.HealthChanged += RefreshSupplies;
                healthSubject.InfectionChanged += RefreshSupplies;
            }
            if (inventorySubject != null) inventorySubject.Changed += OnInventoryHudChanged;
            RefreshSupplies();
        }

        private void OnInventoryHudChanged()
        {
            RefreshSupplies();
            RefreshGrowthAttributeValue(GrowthAttribute.Energy);
        }

        private void RefreshSupplies()
        {
            bool hasMember = healthSubject != null && healthSubject.Alive && inventorySubject != null;
            if (shieldText != null)
                shieldText.text = hasMember && healthSubject.MaximumShield > 0
                    ? UiText.Get("CoreShield", System.Math.Ceiling(healthSubject.Shield), healthSubject.MaximumShield) : "";
            int treatmentCount = hasMember ? inventorySubject.Count(command.TreatmentId) : 0;
            bool canUse = hasMember && command.AcceptsWorldInput && !healthSubject.ActionBlocked && !inventorySubject.IsUsing;
            takeTreatmentButton.interactable = canUse;
            useTreatmentButton.interactable = canUse && treatmentCount > 0 &&
                (healthSubject.CurrentHealth < healthSubject.Maximum || healthSubject.CanTreat(InjuryTreatment.FirstAidItem));
            suppliesText.text = hasMember
                ? healthSubject.MaximumEnergy > 0
                    ? UiText.Get("CoreHealthSupply", healthSubject.Health, healthSubject.Maximum,
                        System.Math.Ceiling(healthSubject.Energy), healthSubject.MaximumEnergy, treatmentCount, inventorySubject.Capacity)
                    : UiText.Get("HealthSupply", healthSubject.Health, healthSubject.Maximum, treatmentCount, inventorySubject.Capacity)
                : "";

            int cures = hasMember ? inventorySubject.Count(command.InfectionCureId) : 0;
            useCureButton.interactable = canUse && cures > 0 && healthSubject.IsInfected;
            injuryStamp = -1;
            infectionText.color = hasMember && healthSubject.IsInfected ? new Color(1f, .7f, .28f) : selectedText.color;
            infectionText.text = hasMember
                ? inventorySubject.IsUsing ? UiText.Get(inventorySubject.IsTreating ? "InjuryTreating" : "InventoryUsing")
                    : UiText.Get("InfectionSupply", UiText.Get(healthSubject.IsInfected ? "InfectionActive" : "InfectionNone"), cures)
                : "";
            RefreshInjuryTimers();
            RefreshInventoryPanel();
        }

        private void TakeTreatment() => ShowSupplyResult(command.TakeNearbySupply());
        private void UseTreatment() => ShowSupplyResult(command.UseTreatment());
        private void UseInfectionCure() => ShowSupplyResult(command.UseInfectionCure());

        private void ShowTargetedSupplyResult(SupplyActionResult result, SquadUnit source) =>
            ShowSupplyResult(result, clearFocus: source == null || source == command.ActiveSkillUnit);

        private void ShowSupplyResult(SupplyActionResult result) => ShowSupplyResult(result, clearFocus: true);

        private void ShowSupplyResult(SupplyActionResult result, bool clearFocus)
        {
            if (clearFocus) UnityEngine.EventSystems.EventSystem.current?.SetSelectedGameObject(null);
            RecordHelpSupplyResult(result);
            if (result == SupplyActionResult.Treating) return;
            ShowStatus(result switch
            {
                SupplyActionResult.Collected => "SupplyCollected",
                SupplyActionResult.GroundSupplyCleared => "GroundSupplyCleared",
                SupplyActionResult.ApproachingGroundSupplyClear => "GroundSupplyClearApproaching",
                SupplyActionResult.GroundSupplyClearCancelled => "GroundSupplyClearCancelled",
                SupplyActionResult.ApproachingPickup => "SupplyApproaching",
                SupplyActionResult.PickupQueued => "SupplyQueued",
                SupplyActionResult.PickupUnreachable => "SupplyUnreachable",
                SupplyActionResult.PickupCancelled => "SupplyCancelled",
                SupplyActionResult.PickupRestoreSkipped => "SupplyRestoreSkipped",
                SupplyActionResult.InfectionCured => "InfectionCured",
                SupplyActionResult.ActionBlocked => "InjuryActionBlocked",
                SupplyActionResult.EmptyInventorySlot => "InventorySlotEmpty",
                SupplyActionResult.EquipmentPassive => "InventoryPassive",
                SupplyActionResult.EquipmentUnavailable => "InventoryEquipmentUnavailable",
                SupplyActionResult.EquipmentDropped => "InventoryDropped",
                SupplyActionResult.DisplayEquipped => "InventoryDisplayEquipped",
                SupplyActionResult.DisplayUnequipped => "InventoryDisplayUnequipped",
                SupplyActionResult.ItemApplied => "InventoryItemApplied",
                SupplyActionResult.Installing => ReadSupportInstallation(command.ActiveSkillUnit).HasValue
                    ? "Ready" : "InventoryInstalling",
                SupplyActionResult.ItemUnavailable => "InventoryItemUnavailable",
                SupplyActionResult.ShieldActivated => "InventoryShieldActive",
                SupplyActionResult.ArmorStunActivated => "InventoryShockGuardUsed",
                SupplyActionResult.AimItem => input.AimingManualAid ? "InventoryAimAid" : "InventoryAimItem",
                SupplyActionResult.BoxEmpty => "InventoryBoxEmpty",
                SupplyActionResult.BoxEmptied => "InventoryBoxUsed",
                SupplyActionResult.ItemsTransferred => "InventoryMoved",
                SupplyActionResult.TransferTooFar => "InventoryTransferTooFar",
                SupplyActionResult.TransferDifferentFloor => "InventoryTransferDifferentFloor",
                SupplyActionResult.TransferPathBlocked => "InventoryTransferPathBlocked",
                SupplyActionResult.TransferUnavailable => "InventoryTransferUnavailable",
                SupplyActionResult.InventorySorted => "InventorySorted",
                SupplyActionResult.NotInfected => "NotInfected",
                SupplyActionResult.Healed => "TreatmentUsed",
                SupplyActionResult.EmptyCrate => "EmptyNearby",
                SupplyActionResult.NoCrateInRange => "NoCrate",
                SupplyActionResult.InventoryFull => "InventoryFull",
                SupplyActionResult.NoTreatment => "ItemUnavailable",
                SupplyActionResult.HealingUnavailable => "FullHealth",
                _ => "SelectOne"
            });
        }

        private void Inspect(SquadUnit unit)
        {
            if (inspectedUnit != null && inspectedUnit.Progression != null)
                inspectedUnit.Progression.Changed -= RefreshProgression;
            inspectedUnit = unit;
            if (inspectedUnit != null && inspectedUnit.Progression != null)
                inspectedUnit.Progression.Changed += RefreshProgression;
            RefreshProgression();
            RefreshStance();
        }

        private void RefreshProgression()
        {
            var progress = inspectedUnit != null ? inspectedUnit.Progression : null;
            var member = inspectedUnit != null ? inspectedUnit.DeploymentMember : null;
            memberText.text = progress == null ? "" : UiText.Get("MemberSummary",
                member == null ? inspectedUnit.name : UiText.Role(member.RoleId, member.RoleLabel), progress.Level);
            string displayName = inspectedUnit == null ? "" : UiText.MemberDisplayName(inspectedUnit);
            progressionText.text = progress == null ? "" : progress.AtMaximumLevel
                ? UiText.Get("CoreMaxProgression", displayName, progress.Level, progress.SkillPoints, progress.AttributePoints, progress.PostCapExperience)
                : UiText.Get("Progression", displayName, progress.Level, progress.Experience, progress.NextLevelExperience,
                    progress.SkillPoints, progress.AttributePoints);
            RefreshGrowth();
        }

        private void RefreshInjuryTimers()
        {
            if (injuryPanel == null) return;
            if (!command.Display.Shows(HudDisplay.Injuries))
            {
                injuryPanel.gameObject.SetActive(false);
                HideInjuryTreatmentTooltip();
                injuryStamp = -1;
                return;
            }
            if (!command.AcceptsWorldInput) HideInjuryTreatmentTooltip();
            int stamp = Mathf.FloorToInt(Time.time * 4);
            if (stamp == injuryStamp) return;
            injuryStamp = stamp;
            injuryLines.Clear();
            injuryTreatments.Clear();
            int count = 0;
            if (healthSubject != null && healthSubject.Alive)
            {
                for (int i = InjuryRules.Count - 1; i >= 0; i--)
                {
                    var injury = (Injury)i;
                    double remaining = healthSubject.InjuryRemaining(injury);
                    if (remaining <= 0) continue;
                    if (count++ > 0) injuryLines.AppendLine();
                    double seconds = System.Math.Ceiling(remaining);
                    if (command.Display.UsesColorVisionCues && injury == Injury.Critical) injuryLines.Append("! ");
                    var damageType = InjuryRules.DamageClassification(injury).Type;
                    if (UiText.DamageGlyph(damageType) is { } glyph)
                        injuryLines.Append('[').Append(glyph).Append("] ");
                    injuryLines.Append(injury == Injury.Critical ? UiText.Get("InjuryCriticalTimer", seconds)
                        : UiText.Get("InjuryTimer", UiText.Get("Injury" + injury), seconds));
                    if (hoveringInjuries)
                    {
                        AppendInjuryTreatmentGuidance(injury);
                        if (UiText.DamageTooltip(damageType) is { } damage)
                            injuryTreatments.AppendLine().Append(damage);
                    }
                }
            }
            injuryPanel.gameObject.SetActive(count > 0);
            if (count == 0)
            {
                HideInjuryTreatmentTooltip();
                return;
            }
            if (hoveringInjuries)
            {
                injuryTreatmentText.text = injuryTreatments.ToString();
                float height = injuryTreatmentText.preferredHeight;
                injuryTreatmentText.rectTransform.sizeDelta = new Vector2(290, height);
                injuryTreatmentTooltip.sizeDelta = new Vector2(310, height + 10);
                injuryTreatmentTooltip.gameObject.SetActive(true);
            }
            injuryPanel.sizeDelta = new Vector2(250, count * 19 + 12);
            injuryList.rectTransform.sizeDelta = new Vector2(230, count * 19);
            injuryList.color = healthSubject.ActionBlocked
                ? command.Display.UsesColorVisionCues ? ColorVisionPalette.For(command.Display.ColorVision).Effect : new Color(1f, .68f, .37f)
                : selectedText.color;
            injuryList.text = injuryLines.ToString();
        }

        private void HideInjuryTreatmentTooltip()
        {
            hoveringInjuries = false;
            injuryTreatmentTooltip.gameObject.SetActive(false);
        }

        private void AppendInjuryTreatmentGuidance(Injury injury)
        {
            if (injuryTreatments.Length > 0) injuryTreatments.AppendLine();
            injuryTreatments.Append(UiText.Get("InjuryCareHeading", UiText.Get("Injury" + injury)));
            bool needsSeparator = false;
            foreach (var (treatment, label) in InjuryTreatmentLabels)
            {
                if (!InjuryRules.Treats(treatment, injury) ||
                    (treatment == InjuryTreatment.FieldMedicSelfAid && InjuryRules.Treats(InjuryTreatment.SelfAid, injury))) continue;
                if (needsSeparator) injuryTreatments.Append(" / ");
                injuryTreatments.Append(UiText.Get(label));
                needsSeparator = true;
            }
            if (injury != Injury.Critical) injuryTreatments.Append(" / ").Append(UiText.Get("InjuryCareExpiry"));
        }

        private void RefreshWorldTime()
        {
            var clock = command.ActiveEncounter?.WorldTime;
            if (worldTimeLabel == null || clock == null) return;
            var stamp = (UiText.IsKorean, clock.IsNight, clock.Snapshot.permanentNight, clock.MinuteOfDay);
            if (shownWorldTime == stamp) return;
            shownWorldTime = stamp;
            worldTimeLabel.transform.parent.gameObject.SetActive(true);
            worldTimeLabel.text = DockClockText(clock, UiText.IsKorean);
        }

        internal static string FormatWorldTime(WorldClock clock, bool korean)
        {
            string phase = clock.Snapshot.permanentNight ? "WorldPermanentNight" : clock.IsNight ? "WorldNight" : "WorldDay";
            int minute = clock.MinuteOfDay;
            return UiText.Format("WorldClockPermanent", korean, UiText.Format(phase, korean), minute / 60, minute % 60);
        }

        private void RefreshWeatherStatus()
        {
            var weather = command.ActiveEncounter?.Weather;
            if (weatherLabel == null || weather == null) return;
            var active = weather.Active;
            if (matchElapsedLabel != null)
            {
                int elapsed = (int)command.ActiveEncounter.StatisticsTime;
                if (shownMatchSeconds != elapsed)
                {
                    shownMatchSeconds = elapsed;
                    matchElapsedLabel.text = FormatMatchElapsed(elapsed);
                }
            }
            var seconds = (int)System.Math.Ceiling(active.Kind == WeatherKind.None ? weather.ToNextRoll : active.Remaining);
            var stamp = (UiText.IsKorean, active.Kind, active.Level, active.RegionId, matchElapsedLabel != null ? 0 : seconds);
            if (shownWeather == stamp) return;
            shownWeather = stamp;
            if (matchElapsedLabel != null)
            {
                weatherLabel.text = CompactWeatherName(active, UiText.IsKorean);
                return;
            }
            if (active.Kind == WeatherKind.None)
            {
                weatherLabel.text = UiText.Get("WeatherWaiting", seconds / 60, seconds % 60);
                return;
            }
            weatherLabel.text = FormatActiveWeatherStatus(active, UiText.IsKorean);
        }

        internal static string FormatActiveWeatherStatus(WeatherCycle.WeatherEvent active, bool korean)
        {
            int seconds = (int)System.Math.Ceiling(active.Remaining);
            string status = UiText.Format("WeatherActive", korean, WeatherDisplayName(active, korean), seconds / 60, seconds % 60);
            if (active.Effect.healthLossPerSecond > 0)
                status += "\n" + UiText.Format("WeatherHealthDrain", korean, active.Effect.healthLossPerSecond);
            if (active.Effect.energyLossPerSecond > 0)
                status += "\n" + UiText.Format("WeatherEnergyDrain", korean, active.Effect.energyLossPerSecond);
            int supplyOffset = Encounter.SupplyGustDistance(active);
            if (supplyOffset > 0) status += "\n" + UiText.Format("WeatherSupplyGust", korean, supplyOffset);
            return status;
        }

        private void RefreshWindStatus()
        {
            var encounter = command.ActiveEncounter;
            if (windLabel == null || encounter?.Wind is not WindState wind) return;
            int? seconds = encounter.WindSecondsUntilChange is double remaining ? (int)System.Math.Ceiling(remaining) : null;
            var stamp = (UiText.IsKorean, wind.direction, wind.speed, matchElapsedLabel != null ? null : seconds);
            if (shownWind == stamp) return;
            shownWind = stamp;
            windLabel.text = matchElapsedLabel != null ? CompactWindStatus(wind, UiText.IsKorean) : FormatWindStatus(wind, UiText.IsKorean);
            if (matchElapsedLabel == null) windCountdown.text = FormatWindCountdown(wind, seconds, UiText.IsKorean);
        }

        internal static string FormatMatchElapsed(int seconds) => $"{seconds / 60:00}:{seconds % 60:00}";

        internal static string CompactWeatherName(WeatherCycle.WeatherEvent active, bool korean) =>
            UiText.Format("Weather" + active.Kind, korean);

        internal static string CompactWindStatus(WindState wind, bool korean) => UiText.Format("CompactWindStatus", korean,
            UiText.Format("Wind" + wind.direction, korean), wind.speed, UiText.Format("Wind" + wind.Tier, korean));

        internal static string FormatWindStatus(WindState wind, bool korean) =>
            UiText.Format("WindStatus", korean, UiText.Format("Wind" + wind.direction, korean), wind.speed,
                UiText.Format("Wind" + wind.Tier, korean));

        internal static string FormatWindCountdown(WindState wind, int? seconds, bool korean)
        {
            string timing = seconds.HasValue ? UiText.Format("WindNextChange", korean, UiText.MinutesSeconds(seconds.Value)) :
                UiText.Format("WindNoChangeBeforeClose", korean);
            string walking = wind.HeadwindWalkPenalty > 0
                ? UiText.Format("WindWalkPenalty", korean, UiText.Format("Wind" + wind.direction, korean), wind.HeadwindWalkPenalty)
                : UiText.Format("WindWalkUnchanged", korean);
            return timing + " · " + walking;
        }

        private (Graphic Graphic, Outline Outline, Color DefaultColor)[] statusEmphasisOutlines;
        private Encounter emphasizedEncounter;
        private SelectionEmphasis displayedEmphasis;

        private void CreateStatusEmphasis()
        {
            if (!command.HasMapSettlement || mapEvacuation == null) return;
            statusEmphasisOutlines = new[]
            {
                MakeOutline(weatherLabel), MakeOutline(weatherRadioLabel), MakeOutline(regionalAlert),
                MakeOutline(evacuationTime), MakeOutline(evacuationRoster), MakeOutline(mapEvacuation.GetComponent<Image>()),
                MakeOutline(objectiveMarkers[0].GetComponent<Image>()), MakeOutline(objectiveMarkers[1].GetComponent<Image>())
            };

            static (Graphic, Outline, Color) MakeOutline(Graphic graphic)
            {
                var outline = graphic.gameObject.AddComponent<Outline>();
                outline.effectColor = Color.black;
                outline.effectDistance = new Vector2(1.25f, -1.25f);
                outline.enabled = false;
                return (graphic, outline, graphic.color);
            }
        }

        private void RefreshSelectionEmphasis()
        {
            if (statusEmphasisOutlines == null) return;
            var encounter = command.ActiveEncounter;
            var emphasis = command.Display.Emphasis;
            if (displayedEmphasis == emphasis && emphasizedEncounter == encounter) return;
            displayedEmphasis = emphasis;
            emphasizedEncounter = encounter;
            bool ring = (emphasis & SelectionEmphasis.Ring) != 0;
            foreach (var member in command.SquadMembers) member.SetSelectionEmphasis(ring);
            bool status = (emphasis & SelectionEmphasis.Status) != 0;
            foreach (var (graphic, outline, defaultColor) in statusEmphasisOutlines)
            {
                outline.enabled = status;
                if (graphic is Text) graphic.color = status ? Color.white : defaultColor;
            }
        }

        private void RefreshPickupShortcut()
        {
            var shortcuts = command.Display.Shortcuts;
            takeSupplyLabel.text = shortcuts.IsDefault(ShortcutAction.Pickup) ? UiText.Get("TakeSupply") :
                UiText.Get("ShortcutLabelKey", UiText.Get("TakeSupply"), shortcuts.KeyLabel(ShortcutAction.Pickup));
        }

        private int displayedShortcutRevision = -1;
        private ShortcutBindings displayedShortcuts;

        private string ShortcutHelp()
        {
            var shortcuts = command.Display.Shortcuts;
            return UiText.Get("Controls", shortcuts.KeyLabel(ShortcutAction.PanUp), shortcuts.KeyLabel(ShortcutAction.PanDown),
                shortcuts.KeyLabel(ShortcutAction.PanLeft), shortcuts.KeyLabel(ShortcutAction.PanRight),
                shortcuts.KeyLabel(ShortcutAction.ZoomIn), shortcuts.KeyLabel(ShortcutAction.ZoomOut),
                shortcuts.KeyLabel(ShortcutAction.QueueModifier), shortcuts.KeyLabel(ShortcutAction.WorldCommand),
                shortcuts.KeyLabel(ShortcutAction.TiltUp), shortcuts.KeyLabel(ShortcutAction.TiltDown),
                shortcuts.KeyLabel(ShortcutAction.YawLeft), shortcuts.KeyLabel(ShortcutAction.YawRight),
                command.IsMapPreview ? UiText.Get("ControlsEdge") : string.Empty,
                shortcuts.KeyLabel(ShortcutAction.PitchIncrease), shortcuts.KeyLabel(ShortcutAction.PitchDecrease),
                shortcuts.KeyLabel(ShortcutAction.Stop), shortcuts.KeyLabel(ShortcutAction.Hold),
                shortcuts.KeyLabel(ShortcutAction.TargetCommand));
        }

        private static readonly ProfilerMarker RefreshMarker = new("TaskForce.QA.HudRefresh");

        private void LateUpdate()
        {
            using var measurement = Map01PerformanceMonitor.ProfilingCaptureActive ? RefreshMarker.Auto() : default;
            var shortcuts = command.Display.Shortcuts;
            bool shortcutsChanged = displayedShortcuts != shortcuts || displayedShortcutRevision != shortcuts.Revision;
            if (shortcutsChanged)
            {
                displayedShortcuts = shortcuts;
                displayedShortcutRevision = shortcuts.Revision;
                controlsLabel.text = ShortcutHelp();
                RefreshPickupShortcut();
            }
            hudScaling?.Refresh(command.Display.Scale);
            controlsLabel.gameObject.SetActive(command.Display.Shows(HudDisplay.CameraHelp));
            RefreshWorldTime();
            RefreshWeatherStatus();
            RefreshWindStatus();
            RefreshSurvivalWaves();
            RefreshEvacuation();
            RefreshRegionalWeather();
            RefreshWeatherRadio();
            RefreshSideObjectiveHud();
            RefreshMinimap();
            RefreshSelectionEmphasis();
            RefreshInjuryTimers();
            RefreshInventoryVisibility();
            RefreshAutomaticRecoveryOptions();
            RefreshStatusText(force: shortcutsChanged && (statusKey is "InventoryAimAid" or "InventoryAimItem"));
            RefreshSupportCooldowns();
            RefreshArmorStatus();
            RefreshSkills();
            RefreshMatchDock();
            if (quickDisplay != null)
            {
                bool showsQuickDisplays = ShowsQuickDisplays;
                if (quickDisplay.gameObject.activeSelf != showsQuickDisplays)
                {
                    quickDisplay.gameObject.SetActive(showsQuickDisplays);
                    if (showsQuickDisplays) RefreshQuickDisplayCaptions();
                }
                else if (showsQuickDisplays && shownQuickDisplayLayers != command.Display.VisibleLayers)
                    RefreshQuickDisplayCaptions();
            }
            RefreshTerrainDisplay();
            RefreshInstallationPanel();
            RefreshRosterStrip();
            if (Time.unscaledTime >= nextSelectionFloorRefresh)
            {
                RefreshSelectionLabel();
                RefreshGrowthAttributeValue(GrowthAttribute.Mobility);
                if (detailsOpen && RefreshItemEnhancementStatus() != itemEnhancementRows) RefreshDetails();
            }
            if (floorRules != null)
            {
                var mapControls = (Floor: floorRules.DisplayedFloor, Automatic: floorRules.AutomaticDisplay, Placing: input.PlacingMarker);
                if (mapControls != displayedMapControls)
                {
                    floorLabel.text = UiText.Get(mapControls.Automatic ? "MapAutoFloor" : "MapFloor", mapControls.Floor);
                    if (markerLabel != null)
                        markerLabel.text = UiText.Get(mapControls.Placing ? "MapAimPlacement" : "MapTestPlacement");
                    displayedMapControls = mapControls;
                }
            }
            if (selection.Selected.Count != 1 || healthSubject == null || !healthSubject.Alive)
            {
                if (displayedSprintPercent != -1)
                {
                    sprintText.text = "";
                    sprintBar.gameObject.SetActive(false);
                }
                displayedSprintPercent = -1;
                return;
            }

            var navigation = inspectedUnit.Navigation;
            int percent = navigation.SprintPercent;
            bool requested = navigation.SprintRequested;
            bool sprinting = navigation.IsSprinting;
            bool warning = navigation.SprintWarning;
            bool exhausted = navigation.Exhausted;
            if (!shortcutsChanged && displayedSprintPercent == percent && displayedSprintRequested == requested && displayedSprinting == sprinting &&
                displayedSprintWarning == warning && displayedExhausted == exhausted)
                return;

            if (displayedSprintPercent == -1) sprintBar.gameObject.SetActive(true);
            sprintFill.anchorMax = new Vector2(percent / 100f, 1f);
            displayedSprintPercent = percent;
            displayedSprintRequested = requested;
            displayedSprinting = sprinting;
            displayedSprintWarning = warning;
            displayedExhausted = exhausted;
            string state = UiText.Get(exhausted ? "SprintExhausted" : warning ? "SprintWarning" :
                sprinting ? "Sprinting" : requested ? "SprintReady" : "Walking");
            sprintText.text = UiText.Get("SprintStatus", state, percent, shortcuts.KeyLabel(ShortcutAction.Sprint));
        }

        private void RefreshStance()
        {
            stanceText.text = inspectedUnit != null && inspectedUnit.TryGetComponent<Combatant>(out var actor)
                ? UiText.Get("Stance", UiText.Get(actor.IsProne ? "Prone" : "Standing"), actor.AttackRange)
                : "";
        }

        private void ShowCommand(MoveCommandResult result)
        {
            ShowStatus(result.Status switch
            {
                MoveCommandStatus.Success => "MoveOrdered",
                MoveCommandStatus.QueueCancelled => "QueuedMoveCancelled",
                MoveCommandStatus.NoSelection => "SelectUnit",
                MoveCommandStatus.InvalidDestination => "InvalidDestination",
                MoveCommandStatus.NoWalkableFloor => "NoWalkableFloor",
                MoveCommandStatus.NoCompletePath => "NoRoute",
                _ => "MoveApplied"
            }, result.MovedCount, result.RequestedCount);
        }
    }
}
