using System;
using System.Collections;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.UI;

namespace TaskForce.Rts
{
    public sealed partial class Map01Probe
    {
        private static bool CameraSceneSmokeRequested =>
            Array.IndexOf(Environment.GetCommandLineArgs(), "-tfCore15D") >= 0;

        internal static bool OpenCameraPage() => Press("Formation Display Options") &&
            Press("Open Graphics Options") && Press("Open Camera Options");

        internal static bool ConfigureCameraScene()
        {
            for (int i = 0; i < 5; i++)
                if (!Press("Camera Pan Plus") || !Press("Camera Tilt Minus")) return false;
            for (int i = 0; i < 3; i++)
                if (!Press("Camera Zoom Plus")) return false;
            return Press("Daylight Soft");
        }

        internal static bool CameraValuesMatch(UnitCommand command, bool defaults)
        {
            var camera = FindFirstObjectByType<RtsCameraController>();
            if (camera == null) return false;
            var options = command.Display.CameraScene;
            camera.ResetCamera();
            var origin = camera.Focus;
            float pitch = camera.Pitch;
            float zoom = camera.ZoomSize;
            camera.Pan(Vector2.right, .2f);
            camera.Tilt(120);
            camera.Zoom(1);
            camera.StepPose(5);
            bool expected = options.panPercent == (defaults ? 100 : 150) &&
                options.tiltPercent == (defaults ? 100 : 50) && options.zoomPercent == (defaults ? 100 : 130) &&
                Mathf.Abs(Vector2.Distance(camera.Focus, origin) - (defaults ? 27 : 40.5f)) < .01f &&
                Mathf.Approximately(camera.Pitch - pitch, defaults ? 5 : 2.5f) &&
                Mathf.Approximately(zoom - camera.ZoomSize, defaults ? 24 : 31.2f) &&
                options.daylight == (defaults ? SceneLightLevel.Normal : SceneLightLevel.Soft) &&
                Mathf.Approximately(command.DiagnosticSunIntensity, defaults ? 1.5f : 1.125f);

            for (int i = 0; i < 80; i++) camera.Tilt(120);
            camera.Zoom(100);
            camera.Pan(Vector2.one, 1000);
            camera.StepPose(5);
            bool top = camera.Pitch == 90 && camera.ZoomSize == 75 && camera.Focus == Vector2.one * 1500;
            for (int i = 0; i < 80; i++) camera.Tilt(-120);
            camera.Zoom(-100);
            camera.Pan(-Vector2.one, 1000);
            camera.StepPose(5);
            bool bottom = camera.Pitch == 50 && camera.ZoomSize == 275 && camera.Focus == -Vector2.one * 1500;
            camera.ResetCamera();
            return expected && top && bottom;
        }

        internal static bool CameraPageFits() => DisplayMenuFits(new Vector2(960, 720)) &&
            DisplayMenuFits(new Vector2(1920, 1080)) && DisplayMenuFits(new Vector2(2560, 1440));

        private IEnumerator VerifyCameraScenePlayer()
        {
            yield return null;
            var args = Environment.GetCommandLineArgs();
            int index = Array.IndexOf(args, "-tfCameraSession") + 1;
            if (!Application.isBatchMode || SystemInfo.graphicsDeviceType != GraphicsDeviceType.Null ||
                index <= 0 || index >= args.Length || !Guid.TryParseExact(args[index], "N", out _))
            {
                Application.Quit(2);
                yield break;
            }

            string key = "taskforce.camera-probe." + args[index];
            string ordinary = PlayerPrefs.GetString(GameDisplayOptions.PreferenceKey);
            string language = PlayerPrefs.GetString(UiText.LanguagePreference);
            UiText.SetLanguage(UiText.EnglishCode, persist: false);
            var command = GetComponent<UnitCommand>();
            command.Display = GameDisplayOptions.Open(key, true, false);
            command.ApplySceneLighting();
            bool reopened = Array.IndexOf(args, "-tfCameraReopen") >= 0;
            bool passed;
            if (!reopened)
            {
                passed = OpenCameraPage() && CameraPageFits() && ConfigureCameraScene() &&
                    CameraValuesMatch(command, defaults: false) && PlayerPrefs.HasKey(key);
            }
            else
            {
                bool restored = CameraValuesMatch(command, defaults: false);
                bool menu = OpenCameraPage();
                bool koreanLayout = true;
                if (menu && UiText.KoreanAvailable)
                {
                    UiText.SetLanguage(UiText.KoreanCode, persist: false);
                    koreanLayout = CameraPageFits() && GameObject.Find("Camera input help")?.GetComponent<Text>().text.Contains("마우스 휠") == true;
                }
                passed = restored && menu && koreanLayout && Press("Reset Camera Options") &&
                    CameraValuesMatch(command, defaults: true) &&
                    GameDisplayOptions.Open(key, true, false).CameraScene.Equals(CameraSceneOptions.Defaults);
                PlayerPrefs.DeleteKey(key);
                PlayerPrefs.Save();
                Debug.Log($"TFCORE15D: restored={restored}; KoreanAvailable={UiText.KoreanAvailable}; KoreanLayout={koreanLayout}.");
            }
            bool isolated = ordinary == PlayerPrefs.GetString(GameDisplayOptions.PreferenceKey) &&
                language == PlayerPrefs.GetString(UiText.LanguagePreference);
            Debug.Log($"TFCORE15D: reopened={reopened}; valuesAndLayout={passed}; isolated={isolated}; graphics={SystemInfo.graphicsDeviceType}.");
            Application.Quit(passed && isolated ? 0 : 2);
        }
    }
}
