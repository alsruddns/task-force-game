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
            panel.sizeDelta += new Vector2(0, 44);
        }

        private void OnEnable()
        {
            selection.SelectionChanged += RefreshSelection;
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
