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

        private void OnEnable()
        {
            selection.SelectionChanged += RefreshSelection;
            command.MoveIssued += ShowCommand;
            resetCameraButton.onClick.AddListener(cameraController.ResetCamera);
            RefreshSelection();
            statusText.text = "Ready";
        }

        private void Start() => RefreshSelection();

        private void OnDisable()
        {
            selection.SelectionChanged -= RefreshSelection;
            command.MoveIssued -= ShowCommand;
            if (resetCameraButton != null)
                resetCameraButton.onClick.RemoveListener(cameraController.ResetCamera);
        }

        private void RefreshSelection()
        {
            if (selectedText != null)
                selectedText.text = $"Selected  {selection.Selected.Count} / {selection.Units.Count}";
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
