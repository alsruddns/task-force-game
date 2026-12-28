using System.Collections;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UI;

namespace TaskForce.Rts.Tests
{
    public sealed class Map01CameraSceneTests
    {
        [UnityTest]
        public IEnumerator CameraMenuChangesNumericalResponsesAndDaylightWithoutChangingSquadVision()
        {
            string language = UiText.PreferredLanguage;
            float timeScale = Time.timeScale;
            var oldBackground = InputSystem.settings.backgroundBehavior;
            var oldEditor = InputSystem.settings.editorInputBehaviorInPlayMode;
            Keyboard keyboard = null;
            Mouse mouse = null;
            try
            {
                UiText.SetLanguage(UiText.EnglishCode, persist: false);
                InputSystem.settings.backgroundBehavior = InputSettings.BackgroundBehavior.IgnoreFocus;
                InputSystem.settings.editorInputBehaviorInPlayMode = InputSettings.EditorInputBehaviorInPlayMode.AllDeviceInputAlwaysGoesToGameView;
                yield return SceneManager.LoadSceneAsync("Map01");
                yield return null;

                var command = Object.FindFirstObjectByType<UnitCommand>();
                var keys = command.Display.Shortcuts;
                Assert.That(keys.Bind(ShortcutAction.ZoomIn, Key.PageUp, out _), Is.EqualTo(ShortcutBindResult.Applied));
                Assert.That(Map01Probe.OpenCameraPage(), Is.True);
                Assert.That(Map01Probe.CameraPageFits(), Is.True);
                Assert.That(Map01Probe.CameraValuesMatch(command, defaults: true), Is.True);
                Assert.That(Map01Probe.ConfigureCameraScene(), Is.True);
                Assert.That(Map01Probe.CameraValuesMatch(command, defaults: false), Is.True);
                Assert.That(GameObject.Find("Camera input help").GetComponent<Text>().text, Does.Contain(keys.KeyLabel(ShortcutAction.ZoomIn)));
                if (UiText.KoreanAvailable)
                {
                    UiText.SetLanguage(UiText.KoreanCode, persist: false);
                    Assert.That(GameObject.Find("Camera input help").GetComponent<Text>().text, Does.Contain("마우스 휠"));
                    Assert.That(Map01Probe.CameraPageFits(), Is.True);
                    UiText.SetLanguage(UiText.EnglishCode, persist: false);
                }
                var panel = command.GetComponent<FormationPanel>();
                Assert.That(panel.HandleSaveMenuEscape(), Is.True);
                Click("Back from Graphics Options");
                Click("Back from Display Options");
                Assert.That(Map01Probe.DeployRosterForProbe(command, new TraitProfile(), 1), Is.True);
                var encounter = command.ActiveEncounter;
                for (int i = 0; i < 300 && encounter.Roaming.Skipped < encounter.Roaming.Planned; i++)
                    encounter.Roaming.Advance(.00001, _ => RoamingBlock.Terrain);
                yield return null;
                yield return null;

                mouse = InputSystem.AddDevice<Mouse>();
                keyboard = InputSystem.AddDevice<Keyboard>();
                mouse.MakeCurrent();
                keyboard.MakeCurrent();
                var camera = Object.FindFirstObjectByType<RtsCameraController>();
                var center = new Vector2(Screen.width * .5f, Screen.height * .5f);
                InputSystem.QueueStateEvent(mouse, new MouseState { position = center, scroll = new Vector2(0, 120) });
                yield return null;
                InputSystem.QueueStateEvent(mouse, new MouseState { position = center });
                yield return null;
                camera.StepPose(1);
                Assert.That(camera.Pitch, Is.EqualTo(62.5f).Within(.001f));
                Assert.That(camera.ZoomSize, Is.EqualTo(170).Within(.001f));
                InputSystem.QueueStateEvent(keyboard, new KeyboardState(Key.PageUp));
                yield return null;
                InputSystem.QueueStateEvent(keyboard, new KeyboardState());
                yield return null;
                camera.StepPose(1);
                Assert.That(camera.ZoomSize, Is.EqualTo(138.8f).Within(.001f));
                Assert.That(camera.Pitch, Is.EqualTo(62.5f).Within(.001f));

                Click("Pause Match");
                Click("Open Display Options");
                Click("Open Graphics Options");
                Click("Open Camera Options");
                Assert.That(command.AcceptsWorldInput, Is.False);
                var origin = command.SquadMembers[0].transform.position;
                bool near = encounter.CanSquadSee(origin);
                bool distant = encounter.CanSquadSee(origin + Vector3.right * 1200);
                double elapsed = encounter.Evacuation.Elapsed;
                Click("Daylight Bright");
                Assert.That(command.DiagnosticSunIntensity, Is.EqualTo(1.875f).Within(.001f));
                Assert.That(encounter.CanSquadSee(origin), Is.EqualTo(near));
                Assert.That(encounter.CanSquadSee(origin + Vector3.right * 1200), Is.EqualTo(distant));
                Assert.That(encounter.Evacuation.Elapsed, Is.EqualTo(elapsed));
                Click("Reset Camera Options");
                Assert.That(Map01Probe.CameraValuesMatch(command, defaults: true), Is.True);
            }
            finally
            {
                if (keyboard != null) InputSystem.RemoveDevice(keyboard);
                if (mouse != null) InputSystem.RemoveDevice(mouse);
                InputSystem.settings.backgroundBehavior = oldBackground;
                InputSystem.settings.editorInputBehaviorInPlayMode = oldEditor;
                UiText.SetLanguage(language, persist: false);
                Time.timeScale = timeScale;
            }
        }

        private static void Click(string name)
        {
            var control = GameObject.Find(name)?.GetComponent<Button>();
            Assert.That(control != null && control.interactable, Is.True, name);
            control.onClick.Invoke();
        }
    }
}
