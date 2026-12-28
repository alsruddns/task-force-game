using System;
using System.Collections;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.UI;

namespace TaskForce.Rts
{
    public sealed partial class Map01Probe
    {
        private static bool ShortcutsSmokeRequested =>
            Array.IndexOf(Environment.GetCommandLineArgs(), "-tfCore14D") >= 0;

        private IEnumerator VerifyShortcutPlayer()
        {
            yield return null;
            var args = Environment.GetCommandLineArgs();
            int keyIndex = Array.IndexOf(args, "-tfShortcutSession") + 1;
            if (keyIndex <= 0 || keyIndex >= args.Length || !Guid.TryParseExact(args[keyIndex], "N", out _))
            {
                Application.Quit(2);
                yield break;
            }
            string isolatedKey = "taskforce.shortcut-probe." + args[keyIndex];
            bool reopening = Array.IndexOf(args, "-tfShortcutReload") >= 0;
            string regular = PlayerPrefs.GetString(GameDisplayOptions.PreferenceKey);
            var command = GetComponent<UnitCommand>();
            command.Display = GameDisplayOptions.Open(isolatedKey, true, migrateRoster: false);
            var bindings = command.Display.Shortcuts;
            var background = InputSystem.settings.backgroundBehavior;
            InputSystem.settings.backgroundBehavior = InputSettings.BackgroundBehavior.IgnoreFocus;
            var keyboard = InputSystem.AddDevice<Keyboard>();
            bool passed = false;
            try
            {
                if (!reopening)
                {
                    bool opened = Press("Formation Display Options") && Press("Open Keyboard Shortcuts") &&
                        DisplayMenuFits(new Vector2(960, 720)) && Press("Shortcut Next") && Press("Bind Pause");
                    yield return null;
                    yield return Tap(keyboard, Key.P);
                    var label = GameObject.Find("Bind Pause")?.GetComponentInChildren<Text>()?.text;
                    bool captured = opened && bindings[ShortcutAction.Pause] == Key.P && label?.Contains("P") == true;
                    bool preset = captured && Press("Save Shortcut Preset") && Press("Restore Default Shortcuts") &&
                        bindings[ShortcutAction.Pause] == Key.Escape && Press("Load Shortcut Preset") &&
                        bindings[ShortcutAction.Pause] == Key.P;
                    passed = preset && PlayerPrefs.HasKey(isolatedKey);
                    Debug.Log($"TFCORE14D: settings={opened}; capture={captured}; preset={preset}; save={passed}.");
                }
                else
                {
                    bool loaded = bindings[ShortcutAction.Pause] == Key.P && bindings.HasPreset;
                    bool deployed = loaded && DeployRosterForProbe(command, new TraitProfile(), 1);
                    yield return null;
                    yield return null;
                    yield return Tap(keyboard, Key.P);
                    bool paused = deployed && Time.timeScale == 0 && !command.AcceptsWorldInput;
                    yield return Tap(keyboard, Key.P);
                    bool resumed = paused && command.AcceptsWorldInput;
                    passed = loaded && resumed;
                    Debug.Log($"TFCORE14D: reload={loaded}; deployed={deployed}; pause={paused}; resume={resumed}; pass={passed}.");
                }
            }
            finally
            {
                if (reopening)
                {
                    PlayerPrefs.DeleteKey(isolatedKey);
                    PlayerPrefs.Save();
                }
                Time.timeScale = 1;
                InputSystem.RemoveDevice(keyboard);
                InputSystem.settings.backgroundBehavior = background;
            }
            Application.Quit(passed && PlayerPrefs.GetString(GameDisplayOptions.PreferenceKey) == regular ? 0 : 2);
        }

        private static IEnumerator Tap(Keyboard keyboard, Key key)
        {
            keyboard.MakeCurrent();
            InputSystem.QueueStateEvent(keyboard, new KeyboardState(key));
            yield return null;
            yield return null;
            InputSystem.QueueStateEvent(keyboard, new KeyboardState());
            yield return null;
        }
    }
}
