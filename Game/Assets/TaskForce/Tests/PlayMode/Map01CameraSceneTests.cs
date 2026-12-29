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
                camera.Zoom(-1);
                camera.StepPose(1);
                var center = new Vector2(Screen.width * .5f, Screen.height * .5f);
                InputSystem.QueueStateEvent(mouse, new MouseState { position = center, scroll = new Vector2(0, 120) });
                yield return null;
                InputSystem.QueueStateEvent(mouse, new MouseState { position = center });
                yield return null;
                camera.StepPose(1);
                Assert.That(camera.Pitch, Is.EqualTo(62.5f).Within(.001f));
                Assert.That(camera.ZoomSize, Is.EqualTo(39.6f).Within(.001f));
                InputSystem.QueueStateEvent(keyboard, new KeyboardState(Key.PageUp));
                yield return null;
                InputSystem.QueueStateEvent(keyboard, new KeyboardState());
                yield return null;
                camera.StepPose(1);
                Assert.That(camera.ZoomSize, Is.EqualTo(24).Within(.001f));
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

        [UnityTest]
        public IEnumerator Map01DefaultAndCloseZoomKeepAvatarReadable()
        {
            yield return SceneManager.LoadSceneAsync("Map01");
            yield return null;
            var camera = Object.FindFirstObjectByType<RtsCameraController>();
            var command = Object.FindFirstObjectByType<UnitCommand>();
            var avatar = command.SquadMembers[0];
            float height = avatar.GetComponent<CapsuleCollider>().height * avatar.transform.lossyScale.y;

            camera.ResetCamera();
            var initial = camera.CaptureMatchPose();
            Assert.That(initial.zoom, Is.EqualTo(24));
            Assert.That(initial.pitch, Is.EqualTo(60));
            var avatarBase = avatar.transform.position;

            var resolutions = new[] { new Vector2Int(1920, 1080), new Vector2Int(2560, 1440) };
            foreach (var resolution in resolutions)
            {
                camera.RestoreMatchPose(new MatchCameraPose { focus = initial.focus, pitch = initial.pitch, zoom = 65 });
                float previousPixels = ProjectedStandHeight(camera.ViewCamera, avatarBase, height, resolution.y);
                camera.ResetCamera();
                float defaultPixels = ProjectedStandHeight(camera.ViewCamera, avatarBase, height, resolution.y);
                Assert.That(defaultPixels / previousPixels, Is.EqualTo(65f / 24f).Within(.02f), resolution.ToString());

                camera.Zoom(100);
                camera.StepPose(5);
                Assert.That(camera.ZoomSize, Is.EqualTo(12));
                float closePixels = ProjectedStandHeight(camera.ViewCamera, avatarBase, height, resolution.y);
                float fhdPixels = closePixels * 1080f / resolution.y;
                Assert.That(fhdPixels, Is.InRange(35f, 60f), resolution.ToString());
                Assert.That(closePixels, Is.GreaterThan(defaultPixels));
            }

            camera.Zoom(-100);
            camera.Tilt(-120);
            camera.StepPose(5);
            Assert.That(camera.ZoomSize, Is.EqualTo(275));
            Assert.That(camera.Pitch, Is.EqualTo(55));
            for (int i = 0; i < 20; i++) camera.Tilt(-120);
            camera.StepPose(5);
            Assert.That(camera.Pitch, Is.EqualTo(8));
            for (int i = 0; i < 20; i++) camera.Tilt(120);
            camera.StepPose(5);
            Assert.That(camera.Pitch, Is.EqualTo(90));
            camera.RotateWithKeys(-1, -1, .1f);
            camera.StepPose(1);
            Assert.That(camera.Pitch, Is.LessThan(90));
            Assert.That(Mathf.DeltaAngle(initial.yaw, camera.Yaw), Is.LessThan(0));
            var rotated = camera.CaptureMatchPose();
            camera.ResetCamera();
            Assert.That(camera.CaptureMatchPose(), Is.EqualTo(initial));
            camera.RestoreMatchPose(rotated);
            Assert.That(camera.Yaw, Is.EqualTo(rotated.yaw));
            camera.ResetCamera();

            static float ProjectedStandHeight(Camera view, Vector3 feet, float height, int screenHeight)
            {
                float bottom = view.WorldToViewportPoint(feet).y;
                float top = view.WorldToViewportPoint(feet + Vector3.up * height).y;
                return Mathf.Abs(top - bottom) * screenHeight;
            }
        }

        [UnityTest]
        public IEnumerator LowPitchClearsGroundAndShortensAroundAnOrdinaryObstacle()
        {
            yield return SceneManager.LoadSceneAsync("Map01");
            yield return null;
            var camera = Object.FindFirstObjectByType<RtsCameraController>();
            var initial = camera.CaptureMatchPose();
            var ground = GameObject.CreatePrimitive(PrimitiveType.Cube);
            var obstacle = GameObject.CreatePrimitive(PrimitiveType.Cube);
            try
            {
                const float surface = 100f;
                var focus = new Vector3(initial.focus.x, surface, initial.focus.y);
                ground.layer = LayerMask.NameToLayer("Ground");
                ground.transform.position = focus - Vector3.up * .5f;
                ground.transform.localScale = new Vector3(60, 1, 60);
                obstacle.SetActive(false);
                Physics.SyncTransforms();

                var close = initial;
                close.pitch = 8;
                close.zoom = 12;
                camera.RestoreMatchPose(close);
                var view = camera.ViewCamera;
                Vector3 eye = view.transform.position;
                Assert.That(eye.y - surface, Is.InRange(2.7f, 3.1f));
                Assert.That(Physics.Raycast(view.ViewportPointToRay(new Vector3(.5f, .5f)),
                    50f, LayerMask.GetMask("Ground")), Is.True);

                Vector3 behind = Vector3.ProjectOnPlane(eye - focus, Vector3.up).normalized;
                obstacle.layer = LayerMask.NameToLayer("Obstacle");
                obstacle.transform.position = focus + behind * 7f + Vector3.up * 2f;
                obstacle.transform.localScale = Vector3.one * 4f;
                obstacle.SetActive(true);
                Physics.SyncTransforms();
                camera.RestoreMatchPose(close);
                Assert.That(Vector3.Distance(view.transform.position, focus), Is.LessThan(Vector3.Distance(eye, focus)));
                Assert.That(view.transform.position.y, Is.GreaterThan(surface));
            }
            finally
            {
                Object.Destroy(ground);
                Object.Destroy(obstacle);
                camera.RestoreMatchPose(initial);
            }
        }

        [UnityTest]
        public IEnumerator Map01MinimapCanPanTheCameraWithoutIssuingAWorldOrder()
        {
            float timeScale = Time.timeScale;
            yield return SceneManager.LoadSceneAsync("Map01");
            yield return null;
            var command = Object.FindFirstObjectByType<UnitCommand>();
            command.Display = new GameDisplayOptions();
            Assert.That(Map01Probe.DeployRosterForProbe(command, new TraitProfile(), 1), Is.True);
            command.ActiveEncounter.Roaming.Stop();
            yield return null;
            yield return null;
            var hud = Object.FindFirstObjectByType<PrototypeHud>();
            var camera = Object.FindFirstObjectByType<RtsCameraController>();
            var unit = command.SquadMembers[0];
            var selection = command.GetComponent<UnitSelection>();
            selection.SelectSingle(unit, false);
            var map = GameObject.Find("Map01 Minimap").GetComponent<RectTransform>();
            Assert.That(map.gameObject.activeInHierarchy, Is.True);
            Assert.That(GameObject.Find("Minimap friendly 1"), Is.Not.Null);
            Assert.That(GameObject.Find("Rescue ship marker"), Is.Null);
            Assert.That(map.Find("Map01 surface/Main river"), Is.Not.Null);
            var cameraArea = GameObject.Find("Minimap camera extent");
            Assert.That(cameraArea, Is.Not.Null);

            var position = unit.transform.position;
            var entry = camera.CaptureMatchPose();
            try
            {
                var click = RectTransformUtility.WorldToScreenPoint(null, map.TransformPoint(map.rect.center));
                Assert.That(hud.TryPanMinimap(click, null), Is.True);
                Assert.That(Vector2.Distance(camera.Focus, command.MinimapLayout.Bounds.center), Is.LessThan(.01f));
                Assert.That(unit.transform.position, Is.EqualTo(position));
                Assert.That(selection.Selected, Does.Contain(unit));
                Assert.That(unit.Navigation.HasDestination, Is.False);

                Click("Pause Match");
                Assert.That(hud.TryPanMinimap(click, null), Is.False);
                Click("Open Display Options");
                Click("Display Minimap");
                Click("Back from Display Options");
                Click("Resume Match");
                yield return null;
                Assert.That(map.gameObject.activeInHierarchy, Is.False);
                Assert.That(hud.TryPanMinimap(click, null), Is.False);

                command.Display.Toggle(HudDisplay.Minimap);
                var low = entry;
                low.pitch = 8;
                low.zoom = 12;
                camera.RestoreMatchPose(low);
                yield return null;
                Assert.That(GameObject.Find("Minimap camera extent"), Is.Null);
                Assert.That(GameObject.Find("Minimap camera center"), Is.Not.Null);
            }
            finally
            {
                camera.RestoreMatchPose(entry);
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
