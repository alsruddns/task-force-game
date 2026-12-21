using UnityEngine;
using UnityEngine.UI;

namespace TaskForce.Rts
{
    public sealed class PrototypeHud : MonoBehaviour
    {
        [SerializeField] private UnitSelection selection;
        [SerializeField] private UnitCommand command;
        [SerializeField] private RtsCameraController cameraController;
        [SerializeField] private Text selectedText;
        [SerializeField] private Text statusText;
        [SerializeField] private Button resetCameraButton;

        private Text progressionText;
        private Text memberText;
        private RectTransform squadPanel;
        private RectTransform objectivePanel;
        private RectTransform quickActions;
        private RectTransform detailsPanel;
        private Button detailsButton;
        private Text detailsButtonText;
        private bool detailsOpen;
        private Text stanceText;
        private Text sprintText;
        private RectTransform sprintBar;
        private RectTransform sprintFill;
        private int displayedSprintPercent = -1;
        private bool displayedSprintRequested;
        private bool displayedSprinting;
        private Button testFlareButton;
        private Text testFlareText;
        private Button waveButton;
        private Text waveText;
        private Button extractionButton;
        private Text extractionText;
        private Button survivalButton;
        private Text suppliesText;
        private Button takeTreatmentButton;
        private Button useTreatmentButton;
        private Button useCureButton;
        private Text infectionText;
        private Combatant healthSubject;
        private UnitInventory inventorySubject;
        private WaveSession observedWave;
        private RtsInputController input;
        private SquadUnit inspectedUnit;

        private void Awake()
        {
            objectivePanel = (RectTransform)selectedText.transform.parent;
            var canvas = objectivePanel.parent;
            var tools = CreatePanel("Camera and Training Tools", canvas, Vector2.one, new Vector2(-16, -16), new Vector2(330, 108));
            var title = objectivePanel.Find("Title").GetComponent<Text>();
            title.text = "Survival";
            title.color = selectedText.color;

            var controls = (RectTransform)objectivePanel.Find("Controls");
            controls.SetParent(tools, false);
            PositionTop(controls, 12, 8, 306, 50);
            ((RectTransform)resetCameraButton.transform).SetParent(tools, false);
            PositionTop((RectTransform)resetCameraButton.transform, 12, 68, 132, 28);
            input = command.GetComponent<RtsInputController>();
            testFlareButton = CreateHudButton(tools, "Test Flare Button", 68, out testFlareText, 152, 166);
            RefreshFlareButton(false);

            waveButton = CreateHudButton(objectivePanel, "Wave Demo Button", 42, out waveText);
            waveText.text = "Start wave demo";
            extractionButton = CreateHudButton(objectivePanel, "Extraction Demo Button", 75, out extractionText);
            extractionText.text = "Start extraction demo";
            survivalButton = CreateHudButton(objectivePanel, "Survival Preset Button", 108, out var survivalText);
            survivalText.text = "Start 50-minute survival";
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
            takeTreatmentButton = CreateHudButton(quickActions, "Take Treatment Button", 0, out var takeText, 12, 160);
            takeText.text = "Take nearby supply";
            useTreatmentButton = CreateHudButton(quickActions, "Use Treatment Button", 0, out var useText, 180, 160);
            useText.text = "Use treatment";
            useCureButton = CreateHudButton(quickActions, "Use Infection Cure Button", 0, out var cureText, 348, 160);
            cureText.text = "Use infection cure";

            detailsPanel = CreatePanel("Unit Details", squadPanel, new Vector2(0, 1), new Vector2(12, -122), new Vector2(496, 48));
            progressionText = CreateLabel("Selected Unit Progression", detailsPanel, 8, 3, 480);
            stanceText = CreateLabel("Selected Unit Stance", detailsPanel, 8, 24, 480);
            RefreshDetails();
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

        private void RefreshFlareButton(bool placing) =>
            testFlareText.text = placing ? "Click ground to place test flare" : "Place test flare";

        private void StartRegularDemo() => StartWave(command.StartWaveDemo());

        private void StartExtractionDemo() => StartWave(command.StartSurvival(useDemoTime: true));

        private void StartSurvivalPreset() => StartWave(command.StartSurvival());

        private void StartWave(bool started)
        {
            if (!started && command.ActiveEncounter?.WaveDemo != null) return;
            if (!started)
            {
                statusText.text = "Wave demo settings are unavailable.";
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
                    ? $" ({regularSpawned}/{snapshot.RequestedPoints} spawned)" : "";
                waveText.text = $"Wave {snapshot.Number} | Next {snapshot.SecondsUntilNext}s | Left {snapshot.RemainingEnemies}{warning}";
                extractionText.text = snapshot.SecondsUntilFinal is int seconds
                    ? observedWave.FullSurvival ? $"Survive | Final wave in {seconds / 60}:{seconds % 60:00}" : $"Final wave in {seconds}s"
                    : "";
                return;
            }

            if (snapshot.Phase == WavePhase.Cleared) RefreshSupplies();
            waveText.text = $"Final wave {snapshot.Number} | Left {snapshot.RemainingEnemies}";
            extractionText.text = snapshot.Phase switch
            {
                WavePhase.Extraction => $"Board rescue boat | {snapshot.Boarding.Boarded}/{snapshot.Boarding.Required}",
                WavePhase.Cleared => "Extraction complete",
                _ => "Setup error: no valid rescue point"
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
            command.MoveIssued += ShowCommand;
            command.StanceChanged += RefreshStance;
            resetCameraButton.onClick.AddListener(cameraController.ResetCamera);
            RefreshSelection();
            statusText.text = "Ready";
        }

        private void Start() => RefreshSelection();

        private void OnDisable()
        {
            selection.SelectionChanged -= RefreshSelection;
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
            Inspect(null);
            command.MoveIssued -= ShowCommand;
            command.StanceChanged -= RefreshStance;
            if (resetCameraButton != null)
                resetCameraButton.onClick.RemoveListener(cameraController.ResetCamera);
        }

        private void RefreshSelection()
        {
            int count = selection.Selected.Count;
            selectedText.text = $"Selected {count} / {selection.Units.Count}";
            Inspect(count == 1 ? selection.Selected[0] : null);
            BindSupplies(inspectedUnit);
            if (inspectedUnit == null) detailsOpen = false;
            RefreshDetails();
        }

        private void ToggleDetails()
        {
            if (inspectedUnit == null) return;
            detailsOpen = !detailsOpen;
            RefreshDetails();
            UnityEngine.EventSystems.EventSystem.current?.SetSelectedGameObject(null);
        }

        private void RefreshDetails()
        {
            bool hasMember = inspectedUnit != null;
            detailsButton.gameObject.SetActive(hasMember);
            detailsButtonText.text = detailsOpen ? "Hide details" : "Details";
            detailsPanel.gameObject.SetActive(hasMember && detailsOpen);
            PositionTop(quickActions, 0, hasMember ? 86 : 36, 520, 32);
            squadPanel.sizeDelta = new Vector2(520, hasMember ? (detailsOpen ? 178 : 122) : 74);
        }

        private void BindSupplies(SquadUnit unit)
        {
            if (healthSubject != null)
            {
                healthSubject.HealthChanged -= RefreshSupplies;
                healthSubject.InfectionChanged -= RefreshSupplies;
            }
            if (inventorySubject != null) inventorySubject.Changed -= RefreshSupplies;
            healthSubject = unit != null ? unit.GetComponent<Combatant>() : null;
            inventorySubject = unit != null ? unit.Inventory : null;
            if (healthSubject != null)
            {
                healthSubject.HealthChanged += RefreshSupplies;
                healthSubject.InfectionChanged += RefreshSupplies;
            }
            if (inventorySubject != null) inventorySubject.Changed += RefreshSupplies;
            RefreshSupplies();
        }

        private void RefreshSupplies()
        {
            bool hasMember = healthSubject != null && healthSubject.Alive && inventorySubject != null;
            int treatmentCount = hasMember ? inventorySubject.Count(command.TreatmentId) : 0;
            takeTreatmentButton.interactable = hasMember && command.AcceptsWorldInput;
            useTreatmentButton.interactable = hasMember && command.AcceptsWorldInput &&
                treatmentCount > 0 && healthSubject.Health < healthSubject.Maximum;
            suppliesText.text = hasMember
                ? $"HP {healthSubject.Health}/{healthSubject.Maximum}  |  Treatment {treatmentCount}/{inventorySubject.Capacity}"
                : "";

            int cures = hasMember ? inventorySubject.Count(command.InfectionCureId) : 0;
            useCureButton.interactable = hasMember && command.AcceptsWorldInput && cures > 0 && healthSubject.IsInfected;
            infectionText.color = hasMember && healthSubject.IsInfected ? new Color(1f, .7f, .28f) : selectedText.color;
            infectionText.text = hasMember
                ? $"Infection: {(healthSubject.IsInfected ? "Active" : "None")}  |  Cure {cures}"
                : "";
        }

        private void TakeTreatment() => ShowSupplyResult(command.TakeNearbySupply());
        private void UseTreatment() => ShowSupplyResult(command.UseTreatment());
        private void UseInfectionCure() => ShowSupplyResult(command.UseInfectionCure());

        private void ShowSupplyResult(SupplyActionResult result)
        {
            UnityEngine.EventSystems.EventSystem.current?.SetSelectedGameObject(null);
            statusText.text = result switch
            {
                SupplyActionResult.Collected => "Supply collected",
                SupplyActionResult.InfectionCured => "Infection cured",
                SupplyActionResult.NotInfected => "Member is not infected",
                SupplyActionResult.Healed => "Treatment used",
                SupplyActionResult.EmptyCrate => "Nearby supply crate is empty",
                SupplyActionResult.NoCrateInRange => "No supply crate in reach",
                SupplyActionResult.InventoryFull => "General inventory is full",
                SupplyActionResult.NoTreatment => "Item unavailable in inventory",
                SupplyActionResult.HealingUnavailable => "Health is already full",
                _ => "Select one living member first"
            };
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
            memberText.text = progress == null ? "" :
                $"{inspectedUnit.DeploymentMember?.RoleLabel ?? inspectedUnit.name}  |  Lv {progress.Level}";
            progressionText.text = progress == null ? "" :
                $"{inspectedUnit.name}  Lv {progress.Level}  XP {progress.Experience}/{progress.NextLevelExperience}  SP {progress.SkillPoints}  AP {progress.AttributePoints}";
        }

        private void LateUpdate()
        {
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
            if (displayedSprintPercent == percent && displayedSprintRequested == requested && displayedSprinting == sprinting)
                return;

            if (displayedSprintPercent == -1) sprintBar.gameObject.SetActive(true);
            sprintFill.anchorMax = new Vector2(percent / 100f, 1f);
            displayedSprintPercent = percent;
            displayedSprintRequested = requested;
            displayedSprinting = sprinting;
            string state = sprinting ? "Sprinting" : requested ? "Sprint ready" : "Walking";
            sprintText.text = $"{state}   |   Stamina {percent}%   |   T Toggle";
        }

        private void RefreshStance()
        {
            stanceText.text = inspectedUnit != null && inspectedUnit.TryGetComponent<Combatant>(out var actor)
                ? $"{(actor.IsProne ? "Prone" : "Standing")}   |   Range {actor.AttackRange:0.##}   |   C Toggle"
                : "";
        }

        private void ShowCommand(MoveCommandResult result)
        {
            statusText.text = result.Status switch
            {
                MoveCommandStatus.Success => $"Move ordered  {result.MovedCount}",
                MoveCommandStatus.NoSelection => "Select a unit first",
                MoveCommandStatus.InvalidDestination => "Invalid destination",
                MoveCommandStatus.NoCompletePath => "No complete route",
                _ => $"Move applied  {result.MovedCount} / {result.RequestedCount}"
            };
        }
    }
}
