using UnityEngine;
using UnityEngine.UI;

namespace TaskForce.Rts
{
    public sealed partial class FormationPanel
    {
        private bool cameraOptionsOpen, cameraOptionsFromPause;
        private static readonly CameraAxis[] CameraAxes = { CameraAxis.Pan, CameraAxis.Tilt, CameraAxis.Zoom };
        private static readonly SceneLightLevel[] DaylightLevels = { SceneLightLevel.Soft, SceneLightLevel.Normal, SceneLightLevel.Bright };

        private void OpenCameraOptions() => OpenCameraOptions(false);

        private void OpenCameraOptions(bool fromPause)
        {
            cameraOptionsFromPause = fromPause;
            cameraOptionsOpen = true;
            DrawCameraOptions();
        }

        private void CloseCameraOptions()
        {
            cameraOptionsOpen = false;
            if (cameraOptionsFromPause) DrawPause();
            else DrawGraphicsOptions();
        }

        private void DrawCameraOptions()
        {
            StartSavePage("CameraSceneTitle");
            var options = command.Display.CameraScene;
            for (int i = 0; i < CameraAxes.Length; i++)
            {
                var axis = CameraAxes[i];
                int value = options.Percent(axis);
                int y = 76 + i * 44;
                Label(saveCard, UiText.Get("CameraScene" + axis), 24, y, 326, 29, 17);
                SaveButton(saveCard, "Camera " + axis + " Minus", "GraphicsCameraMinus", 363, y, 62,
                    () => ApplyCameraOptions(options.Adjust(axis, -1))).interactable = value > CameraSceneOptions.Minimum;
                Label(saveCard, UiText.Get("CameraScenePercent", value), 431, y, 136, 28, 16).alignment = TextAnchor.MiddleCenter;
                SaveButton(saveCard, "Camera " + axis + " Plus", "GraphicsCameraPlus", 592, y, 62,
                    () => ApplyCameraOptions(options.Adjust(axis, 1))).interactable = value < CameraSceneOptions.Maximum;
            }

            var keys = command.Display.Shortcuts;
            var help = Label(saveCard, UiText.Get("CameraSceneHelp", keys.KeyLabel(ShortcutAction.PanUp),
                keys.KeyLabel(ShortcutAction.PanDown), keys.KeyLabel(ShortcutAction.PanLeft), keys.KeyLabel(ShortcutAction.PanRight),
                keys.KeyLabel(ShortcutAction.ZoomIn), keys.KeyLabel(ShortcutAction.ZoomOut),
                keys.KeyLabel(ShortcutAction.TiltUp), keys.KeyLabel(ShortcutAction.TiltDown),
                keys.KeyLabel(ShortcutAction.YawLeft), keys.KeyLabel(ShortcutAction.YawRight),
                command.IsMapPreview ? UiText.Get("ControlsEdge") : string.Empty,
                keys.KeyLabel(ShortcutAction.PitchIncrease), keys.KeyLabel(ShortcutAction.PitchDecrease)), 24, 212, 630, 65, 15);
            help.name = "Camera input help";
            if (command.HasEnvironmentSun)
            {
                Label(saveCard, UiText.Get("CameraSceneDaylight"), 24, 289, 620, 24, 17);
                for (int i = 0; i < DaylightLevels.Length; i++)
                {
                    var level = DaylightLevels[i];
                    var next = options;
                    next.daylight = level;
                    SaveButton(saveCard, "Daylight " + level, "CameraSceneLight" + level, 24 + 210 * i, 322, 200,
                        () => ApplyCameraOptions(next)).interactable = options.daylight != level;
                }
                Label(saveCard, UiText.Get("CameraSceneLightHelp"), 24, 365, 630, 39, 14);
            }

            SaveButton(saveCard, "Back from Camera Options", "SaveBack", 24, 448, 182, CloseCameraOptions);
            SaveButton(saveCard, "Reset Camera Options", "CameraSceneReset", 375, 448, 279,
                () => ApplyCameraOptions(CameraSceneOptions.Defaults)).interactable = !options.Equals(CameraSceneOptions.Defaults);
        }

        private void ApplyCameraOptions(CameraSceneOptions options)
        {
            command.Display.SetCameraScene(options);
            command.ApplySceneLighting();
            DrawCameraOptions();
        }
    }
}
