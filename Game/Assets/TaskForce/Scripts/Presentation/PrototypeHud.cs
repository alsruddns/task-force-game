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
        private Button testFlareButton;
        private Text testFlareText;
        private Button waveButton;
        private Text waveText;
        private Button extractionButton;
        private Text extractionText;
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
            panel.sizeDelta += new Vector2(0, 152);
        }

        private Button CreateHudButton(RectTransform panel, string name, float top, out Text label)
        {
            var control = new GameObject(name, typeof(RectTransform), typeof(Image), typeof(Button));
            control.transform.SetParent(panel, false);
            var rect = (RectTransform)control.transform;
            rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(0, 1);
            rect.anchoredPosition = new Vector2(12, -top);
            rect.sizeDelta = new Vector2(312, 28);
            var image = control.GetComponent<Image>();
            image.color = new Color(.18f, .32f, .34f);
            var button = control.GetComponent<Button>();
            button.targetGraphic = image;
            label = Instantiate(stanceText, rect);
            label.rectTransform.anchoredPosition = new Vector2(8, -2);
            label.rectTransform.sizeDelta = new Vector2(296, 24);
            return button;
        }

        private void RefreshFlareButton(bool placing) =>
            testFlareText.text = placing ? "Click ground to place test flare" : "Place test flare";

        private void StartRegularDemo() => StartWaveDemo(extraction: false);

        private void StartExtractionDemo() => StartWaveDemo(extraction: true);

        private void StartWaveDemo(bool extraction)
        {
            if (command.ActiveEncounter?.WaveDemo != null) return;
            if (!(extraction ? command.StartSurvival(useDemoTime: true) : command.StartWaveDemo()))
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
            observedWave.StatusChanged += RefreshWaveStatus;
            RefreshWaveStatus(observedWave.Status);
        }

        private void RefreshWaveStatus(WaveStatus snapshot)
        {
            if (snapshot.Phase == WavePhase.Regular)
            {
                string warning = snapshot.Number > 0 && snapshot.LastSpawned < snapshot.RequestedPoints
                    ? $" ({snapshot.LastSpawned}/{snapshot.RequestedPoints} spawned)" : "";
                waveText.text = $"Wave {snapshot.Number} | Next {snapshot.SecondsUntilNext}s | Left {snapshot.RemainingEnemies}{warning}";
                extractionText.text = snapshot.SecondsUntilFinal is int seconds ? $"Final wave in {seconds}s" : "";
                return;
            }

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
            testFlareButton.onClick.AddListener(input.ToggleTestFlarePlacement);
            waveButton.onClick.AddListener(StartRegularDemo);
            extractionButton.onClick.AddListener(StartExtractionDemo);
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
            testFlareButton.onClick.RemoveListener(input.ToggleTestFlarePlacement);
            waveButton.onClick.RemoveListener(StartRegularDemo);
            extractionButton.onClick.RemoveListener(StartExtractionDemo);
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
