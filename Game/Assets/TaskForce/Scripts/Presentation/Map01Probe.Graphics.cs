using System;
using System.Collections;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.UI;

namespace TaskForce.Rts
{
    public sealed partial class Map01Probe
    {
        private static bool GraphicsSmokeRequested =>
            Array.IndexOf(Environment.GetCommandLineArgs(), "-tfCore15C") >= 0;

        internal static bool ExerciseGraphicsSettings(GameDisplayOptions display)
        {
            bool selected = Press("Formation Display Options") && Press("Open Graphics Options") &&
                Press("Graphics Preset Low") && AppliedGraphics(display, .75f, 25, 0, -1) &&
                Press("Graphics Preset Normal") && AppliedGraphics(display, 1, 50, 0, -1) &&
                Press("Graphics Preset Ultra") && AppliedGraphics(display, 1.25f, 450, 0, -1) &&
                Press("Graphics Preset High") && AppliedGraphics(display, 1.1f, 250, 0, -1) &&
                Press("Graphics Shadows Off") && AppliedGraphics(display, 1.1f, 0, 0, -1) &&
                Press("Graphics Frame Limit Fps30") && AppliedGraphics(display, 1.1f, 0, 0, 30) &&
                Press("Graphics Frame Limit Fps60") && AppliedGraphics(display, 1.1f, 0, 0, 60) &&
                Press("Graphics Frame Limit Fps120") && AppliedGraphics(display, 1.1f, 0, 0, 120) &&
                Press("Graphics VSync") && AppliedGraphics(display, 1.1f, 0, 1, -1) &&
                display.Graphics.frameLimit == GameFrameLimit.Fps120 && !Press("Graphics Frame Limit Fps60");
            return selected && DisplayMenuFits(new Vector2(960, 720)) && DisplayMenuFits(new Vector2(1920, 1080)) &&
                DisplayMenuFits(new Vector2(2560, 1440));
        }

        internal static bool AppliedGraphics(GameDisplayOptions display, float scale, float shadowDistance, int vSync, int cap)
        {
            var runtime = GameGraphicsRuntime.Observe(display.Graphics);
            return Mathf.Approximately(scale, runtime.renderScale) && Mathf.Approximately(shadowDistance, runtime.shadowDistance) &&
                runtime.vSyncCount == vSync && runtime.targetFrameRate == cap;
        }

        private IEnumerator VerifyGraphicsPlayer()
        {
            yield return null;
            var args = Environment.GetCommandLineArgs();
            int index = Array.IndexOf(args, "-tfGraphicsSession") + 1;
            if (!Application.isBatchMode || SystemInfo.graphicsDeviceType != GraphicsDeviceType.Null ||
                index <= 0 || index >= args.Length || !Guid.TryParseExact(args[index], "N", out _))
            {
                Application.Quit(2);
                yield break;
            }

            string key = "taskforce.graphics-probe." + args[index];
            string ordinary = PlayerPrefs.GetString(GameDisplayOptions.PreferenceKey);
            string language = PlayerPrefs.GetString(UiText.LanguagePreference);
            var screen = new Vector2Int(Screen.width, Screen.height);
            UiText.SetLanguage(UiText.EnglishCode, persist: false);
            var command = GetComponent<UnitCommand>();
            command.Display = GameDisplayOptions.Open(key, true, false);
            command.Display.BindGraphics(GameGraphicsRuntime.Apply);

            bool reopened = Array.IndexOf(args, "-tfGraphicsReopen") >= 0;
            bool passed;
            if (!reopened)
            {
                passed = ExerciseGraphicsSettings(command.Display) && PlayerPrefs.HasKey(key);
            }
            else
            {
                bool loaded = command.Display.Graphics.frameLimit == GameFrameLimit.Fps120 &&
                    AppliedGraphics(command.Display, 1.1f, 0, 1, -1);
                bool menu = Press("Formation Display Options") && Press("Open Graphics Options");
                bool koreanLayout = true;
                if (menu && UiText.KoreanAvailable)
                {
                    UiText.SetLanguage(UiText.KoreanCode, persist: false);
                    koreanLayout = GameObject.Find("Graphics Preset High")?.GetComponentInChildren<Text>().text ==
                        UiText.Get("GraphicsTierHigh") && DisplayMenuFits(new Vector2(960, 720)) &&
                        DisplayMenuFits(new Vector2(1920, 1080)) && DisplayMenuFits(new Vector2(2560, 1440));
                }

                passed = loaded && menu && koreanLayout && Press("Graphics VSync") &&
                    AppliedGraphics(command.Display, 1.1f, 0, 0, 120) && Press("Reset Graphics Options") &&
                    AppliedGraphics(command.Display, 1, 50, 0, -1) &&
                    GameDisplayOptions.Open(key, true, false).Graphics.Equals(default(GameGraphicsOptions));
                PlayerPrefs.DeleteKey(key);
                PlayerPrefs.Save();
                Debug.Log($"TFCORE15C: restored={loaded}; KoreanAvailable={UiText.KoreanAvailable}; KoreanLayout={koreanLayout}.");
            }
            bool isolated = ordinary == PlayerPrefs.GetString(GameDisplayOptions.PreferenceKey) &&
                language == PlayerPrefs.GetString(UiText.LanguagePreference) && screen == new Vector2Int(Screen.width, Screen.height);
            Debug.Log($"TFCORE15C: reopened={reopened}; settings={passed}; isolated={isolated}; graphics={SystemInfo.graphicsDeviceType}.");
            Application.Quit(passed && isolated ? 0 : 2);
        }
    }
}
