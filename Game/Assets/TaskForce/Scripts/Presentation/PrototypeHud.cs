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
            var panel = (RectTransform)selectedText.transform.parent;
            var label = new GameObject("Selected Unit Progression", typeof(RectTransform), typeof(Text));
            label.transform.SetParent(panel, false);
            progressionText = label.GetComponent<Text>();
            progressionText.font = selectedText.font;
            progressionText.fontSize = 13;
            progressionText.color = selectedText.color;
            progressionText.raycastTarget = false;
            var rect = progressionText.rectTransform;
            rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(0, 1);
            rect.anchoredPosition = new Vector2(12, -166);
            rect.sizeDelta = new Vector2(314, 24);
            stanceText = Instantiate(progressionText, panel);
            stanceText.name = "Selected Unit Stance";
            stanceText.rectTransform.anchoredPosition = new Vector2(12, -188);
            input = command.GetComponent<RtsInputController>();
            testFlareButton = CreateHudButton(panel, "Test Flare Button", 216, out testFlareText);
            RefreshFlareButton(false);
            waveButton = CreateHudButton(panel, "Wave Demo Button", 252, out waveText);
            waveText.text = "Start wave demo";
            extractionButton = CreateHudButton(panel, "Extraction Demo Button", 288, out extractionText);
            extractionText.text = "Start extraction demo";
            suppliesText = Instantiate(progressionText, panel);
            suppliesText.name = "Selected Treatment Status";
            suppliesText.rectTransform.anchoredPosition = new Vector2(12, -322);
            takeTreatmentButton = CreateHudButton(panel, "Take Treatment Button", 348, out var takeText, 12, 152);
            takeText.text = "Take nearby supply";
            useTreatmentButton = CreateHudButton(panel, "Use Treatment Button", 348, out var useText, 172, 152);
            useText.text = "Use treatment";
            infectionText = Instantiate(progressionText, panel);
            infectionText.name = "Selected Infection Status";
            infectionText.rectTransform.anchoredPosition = new Vector2(12, -381);
            useCureButton = CreateHudButton(panel, "Use Infection Cure Button", 405, out var cureText);
            cureText.text = "Use infection cure";
            survivalButton = CreateHudButton(panel, "Survival Preset Button", 441, out var survivalText);
            survivalText.text = "Start 50-minute survival";
            sprintText = Instantiate(progressionText, panel);
            sprintText.name = "Selected Unit Sprint";
            sprintText.rectTransform.anchoredPosition = new Vector2(12, -474);
            sprintBar = CreateSprintBarPart("Stamina Bar", panel, new Color(.16f, .24f, .26f));
            sprintBar.anchorMin = sprintBar.anchorMax = sprintBar.pivot = new Vector2(0, 1);
            sprintBar.anchoredPosition = new Vector2(12, -497);
            sprintBar.sizeDelta = new Vector2(160, 5);
            sprintFill = CreateSprintBarPart("Stamina Fill", sprintBar, selectedText.color);
            sprintFill.anchorMin = Vector2.zero;
            sprintFill.anchorMax = Vector2.one;
            sprintFill.offsetMin = sprintFill.offsetMax = Vector2.zero;
            sprintBar.gameObject.SetActive(false);
            panel.sizeDelta += new Vector2(0, 345);
        }

        private static RectTransform CreateSprintBarPart(string name, Transform parent, Color color)
        {
            var part = new GameObject(name, typeof(RectTransform), typeof(Image));
            part.transform.SetParent(parent, false);
            var image = part.GetComponent<Image>();
            image.color = color;
            image.raycastTarget = false;
            return image.rectTransform;
        }

        private Button CreateHudButton(RectTransform panel, string name, float top, out Text label, float left = 12, float width = 312)
        {
            var control = new GameObject(name, typeof(RectTransform), typeof(Image), typeof(Button));
            control.transform.SetParent(panel, false);
            var rect = (RectTransform)control.transform;
            rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(0, 1);
            rect.anchoredPosition = new Vector2(left, -top);
            rect.sizeDelta = new Vector2(width, 28);
            var image = control.GetComponent<Image>();
            image.color = new Color(.18f, .32f, .34f);
            var button = control.GetComponent<Button>();
            button.targetGraphic = image;
            label = Instantiate(stanceText, rect);
            label.rectTransform.anchoredPosition = new Vector2(8, -2);
            label.rectTransform.sizeDelta = new Vector2(width - 16, 24);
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
            if (selectedText != null)
                selectedText.text = $"Selected  {selection.Selected.Count} / {selection.Units.Count}";
            Inspect(selection.Selected.Count > 0 ? selection.Selected[0] : null);
            BindSupplies(selection.Selected.Count == 1 ? selection.Selected[0] : null);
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
                : "Select one living member for supplies";

            int cures = hasMember ? inventorySubject.Count(command.InfectionCureId) : 0;
            useCureButton.interactable = hasMember && command.AcceptsWorldInput && cures > 0 && healthSubject.IsInfected;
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
