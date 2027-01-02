using System.Collections;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UI;

namespace TaskForce.Rts.Tests
{
    public sealed class Map01ShortcutTests
    {
        private static void AssertNoLegacyModeControl()
        {
            Assert.That(Object.FindObjectsByType<Text>(FindObjectsSortMode.None).Any(label =>
                label.text.Contains("Firing mode", System.StringComparison.OrdinalIgnoreCase) ||
                label.text.Contains("Fire mode", System.StringComparison.OrdinalIgnoreCase) ||
                label.text.Contains("사격 모드", System.StringComparison.Ordinal) ||
                label.text.Contains("조정간", System.StringComparison.Ordinal)), Is.False);
        }
        [UnityTest]
        public IEnumerator Map01InventoryTargetPromptUsesTheSavedCancelKeyInBothLanguages()
        {
            string key = "TaskForce-InventoryCancelPrompt-" + System.Guid.NewGuid().ToString("N");
            string folder = System.IO.Path.Combine(System.IO.Path.GetTempPath(), key);
            var settings = InputSystem.settings;
            var background = settings.backgroundBehavior;
            var editor = settings.editorInputBehaviorInPlayMode;
            float previousScale = Time.timeScale;
            string previousLanguage = UiText.PreferredLanguage;
            Keyboard keyboard = null;
            UnitCommand.Map01RosterTestDirectoryOverride = folder;
            UnitCommand.Map01RosterTestShortcutPreferenceOverride = key;
            UnitCommand.SelectMap01RosterTest(false);
            try
            {
                settings.backgroundBehavior = InputSettings.BackgroundBehavior.IgnoreFocus;
                settings.editorInputBehaviorInPlayMode = InputSettings.EditorInputBehaviorInPlayMode.AllDeviceInputAlwaysGoesToGameView;
                var shortcuts = new ShortcutBindings();
                Assert.That(shortcuts.Bind(ShortcutAction.Cancel, Key.F9, out _), Is.EqualTo(ShortcutBindResult.Applied));
                PlayerPrefs.SetString(key, JsonUtility.ToJson(shortcuts.Capture()));
                UiText.SetLanguage(UiText.EnglishCode, persist: false);

                yield return SceneManager.LoadSceneAsync("Map01");
                yield return null;
                Click("Toggle Map01 roster test");
                yield return null;
                yield return null;
                Click("Map01 Test Add rifleman");
                Click("Leader 1");
                Click("Start combat");
                yield return null;
                yield return null;

                var command = Object.FindFirstObjectByType<UnitCommand>();
                var member = command.SquadMembers.Single();
                command.GetComponent<UnitSelection>().SelectSingle(member, false);
                var treatment = new ItemInstance(ItemDefinition.ForSupply(new TreatmentDefinition { id = "treatment" }));
                Assert.That(member.Inventory.TryStore(treatment), Is.True);
                Assert.That(command.Display.Shortcuts[ShortcutAction.Cancel], Is.EqualTo(Key.F9));
                yield return null;

                var router = command.GetComponent<RtsInputController>();
                var menu = command.GetComponent<FormationPanel>();
                Click("Inventory F1");
                Assert.That(router.AimingManualAid, Is.True);
                var status = GameObject.Find("Status").GetComponent<Text>();
                Assert.That(status.text, Is.EqualTo("Select yourself or a squad member / F9 cancels"));

                Click("HUD Language Button");
                Assert.That(status.text, Is.EqualTo("본인 또는 아군 대원을 클릭하세요 / F9 취소"));
                keyboard = InputSystem.AddDevice<Keyboard>();
                yield return Tap(keyboard, () =>
                {
                    if (!Application.isFocused) router.ReadControlShortcuts(menu, keyboard, focused: true);
                }, Key.F9);
                Assert.That(router.AimingManualAid, Is.False);
                Assert.That(member.Inventory.At(0), Is.SameAs(treatment));
            }
            finally
            {
                if (keyboard != null) InputSystem.RemoveDevice(keyboard);
                settings.backgroundBehavior = background;
                settings.editorInputBehaviorInPlayMode = editor;
                Time.timeScale = previousScale;
                UiText.SetLanguage(previousLanguage, persist: false);
                UnitCommand.SelectMap01RosterTest(false);
                UnitCommand.Map01RosterTestDirectoryOverride = null;
                UnitCommand.Map01RosterTestShortcutPreferenceOverride = null;
                PlayerPrefs.DeleteKey(key);
                if (System.IO.Directory.Exists(folder)) System.IO.Directory.Delete(folder, true);
            }
        }

        [UnityTest]
        public IEnumerator Map01SavedCancelKeyLeavesAnotherShortcutCaptureWithoutChangingItsBinding()
        {
            string key = "TaskForce-ShortcutCaptureCancel-" + System.Guid.NewGuid().ToString("N");
            string folder = System.IO.Path.Combine(System.IO.Path.GetTempPath(), key);
            float previousScale = Time.timeScale;
            var settings = InputSystem.settings;
            var background = settings.backgroundBehavior;
            var editor = settings.editorInputBehaviorInPlayMode;
            Keyboard keyboard = null;
            UnitCommand.Map01RosterTestDirectoryOverride = folder;
            UnitCommand.Map01RosterTestShortcutPreferenceOverride = key;
            UnitCommand.SelectMap01RosterTest(false);
            try
            {
                settings.backgroundBehavior = InputSettings.BackgroundBehavior.IgnoreFocus;
                settings.editorInputBehaviorInPlayMode = InputSettings.EditorInputBehaviorInPlayMode.AllDeviceInputAlwaysGoesToGameView;
                yield return SceneManager.LoadSceneAsync("Map01");
                yield return null;
                Click("Toggle Map01 roster test");
                yield return null;
                yield return null;
                Click("Map01 Test Add rifleman");
                Click("Leader 1");
                Click("Start combat");
                yield return null;
                yield return null;

                var command = Object.FindFirstObjectByType<UnitCommand>();
                var menu = command.GetComponent<FormationPanel>();
                var router = command.GetComponent<RtsInputController>();
                keyboard = InputSystem.AddDevice<Keyboard>();
                yield return Tap(keyboard, RouteWhenHidden, Key.F10);
                Assert.That(Time.timeScale, Is.Zero);
                Click("Open Display Options");
                Click("Open Keyboard Shortcuts");
                for (int page = 0; page < 6 && GameObject.Find("Bind Cancel") == null; page++)
                {
                    Click("Shortcut Next");
                    yield return null;
                }
                Click("Bind Cancel");
                yield return Tap(keyboard, RouteWhenHidden, Key.F9);
                Click("Back from Shortcuts");
                Click("Back from Display Options");

                Assert.That(command.Display.Shortcuts[ShortcutAction.Cancel], Is.EqualTo(Key.F9));
                command.Display.UseShortcutPreferences(key);
                Assert.That(command.Display.Shortcuts[ShortcutAction.Cancel], Is.EqualTo(Key.F9));
                Click("Open Display Options");
                Click("Open Keyboard Shortcuts");
                for (int page = 0; page < 6 && GameObject.Find("Bind CameraReset") == null; page++)
                {
                    Click("Shortcut Next");
                    yield return null;
                }
                Click("Bind CameraReset");
                Assert.That(Feedback(), Does.Contain("F9"));
                yield return Tap(keyboard, RouteWhenHidden, Key.F9);

                Assert.That(GameObject.Find("Cancel Shortcut Capture"), Is.Null);
                Assert.That(GameObject.Find("Bind CameraReset").GetComponent<Button>().interactable, Is.True);
                Assert.That(command.Display.Shortcuts[ShortcutAction.CameraReset], Is.EqualTo(Key.PageUp));
                Assert.That(command.Display.Shortcuts[ShortcutAction.Cancel], Is.EqualTo(Key.F9));
                Assert.That(Time.timeScale, Is.Zero);

                for (int page = 0; page < 6 && GameObject.Find("Bind Cancel") == null; page++)
                {
                    Click("Shortcut Next");
                    yield return null;
                }
                Click("Bind Cancel");
                yield return Tap(keyboard, RouteWhenHidden, Key.Escape);
                Assert.That(command.Display.Shortcuts[ShortcutAction.Cancel], Is.EqualTo(Key.Escape));
                Assert.That(GameObject.Find("Cancel Shortcut Capture"), Is.Null);

                void RouteWhenHidden()
                {
                    if (!Application.isFocused) router.ReadControlShortcuts(menu, keyboard, focused: true);
                }
            }
            finally
            {
                if (keyboard != null) InputSystem.RemoveDevice(keyboard);
                settings.backgroundBehavior = background;
                settings.editorInputBehaviorInPlayMode = editor;
                Time.timeScale = previousScale;
                UnitCommand.SelectMap01RosterTest(false);
                UnitCommand.Map01RosterTestDirectoryOverride = null;
                UnitCommand.Map01RosterTestShortcutPreferenceOverride = null;
                PlayerPrefs.DeleteKey(key);
                PlayerPrefs.Save();
                if (System.IO.Directory.Exists(folder)) System.IO.Directory.Delete(folder, true);
            }
        }

        [UnityTest]
        public IEnumerator Map01ControlGuideUsesTheSavedCancelKey()
        {
            string folder = System.IO.Path.Combine(System.IO.Path.GetTempPath(),
                "TaskForce-CancelGuide-" + System.Guid.NewGuid().ToString("N"));
            string preference = "taskforce.cancel-guide." + System.Guid.NewGuid().ToString("N");
            float scale = Time.timeScale;
            var settings = InputSystem.settings;
            var background = settings.backgroundBehavior;
            var editor = settings.editorInputBehaviorInPlayMode;
            Keyboard keyboard = null;
            UnitCommand.Map01RosterTestDirectoryOverride = folder;
            UnitCommand.SelectMap01RosterTest(false);
            try
            {
                settings.backgroundBehavior = InputSettings.BackgroundBehavior.IgnoreFocus;
                settings.editorInputBehaviorInPlayMode = InputSettings.EditorInputBehaviorInPlayMode.AllDeviceInputAlwaysGoesToGameView;
                yield return SceneManager.LoadSceneAsync("Map01");
                yield return null;
                Click("Toggle Map01 roster test");
                yield return null;
                yield return null;
                GameObject.Find("Team Name").GetComponent<InputField>().text = "Cancel shortcut guide";
                Click("Map01 Test Add medic");
                Click("Leader 1");
                Click("Start combat");
                yield return null;
                yield return null;

                var command = Object.FindFirstObjectByType<UnitCommand>();
                command.Display = GameDisplayOptions.Open(preference, persist: true, migrateRoster: false);
                var menu = command.GetComponent<FormationPanel>();
                var router = command.GetComponent<RtsInputController>();
                keyboard = InputSystem.AddDevice<Keyboard>();
                yield return null;
                yield return Tap(keyboard, RouteWhenHidden, Key.F10);
                Assert.That(Time.timeScale, Is.Zero);
                Click("Open Display Options");
                Click("Open Keyboard Shortcuts");
                for (int page = 0; page < 6 && GameObject.Find("Bind Cancel") == null; page++)
                {
                    Click("Shortcut Next");
                    yield return null;
                }
                Click("Bind Cancel");
                yield return Tap(keyboard, RouteWhenHidden, Key.F9);
                Assert.That(command.Display.Shortcuts[ShortcutAction.Cancel], Is.EqualTo(Key.F9));
                Click("Back from Shortcuts");
                Click("Back from Display Options");

                command.Display = GameDisplayOptions.Open(preference, persist: true, migrateRoster: false);
                Assert.That(command.Display.Shortcuts[ShortcutAction.Cancel], Is.EqualTo(Key.F9));
                Click("Open Encyclopedia");
                Click("Encyclopedia Tab 5");
                Click("Encyclopedia Entry 2");
                string details = GameObject.Find("Encyclopedia Details").GetComponent<Text>().text;
                Assert.That(details, Does.Contain(UiText.Get("EncyclopediaControlGuide", "F9", "F10")));
                Assert.That(details, Does.Not.Contain(UiText.Get("EncyclopediaControlGuide", "Escape", "F10")));
                yield return Tap(keyboard, RouteWhenHidden, Key.F9);
                Assert.That(GameObject.Find("Resume Match"), Is.Not.Null);
                Assert.That(Time.timeScale, Is.Zero);

                void RouteWhenHidden()
                {
                    if (!Application.isFocused) router.ReadControlShortcuts(menu, keyboard, focused: true);
                }
            }
            finally
            {
                if (keyboard != null) InputSystem.RemoveDevice(keyboard);
                settings.backgroundBehavior = background;
                settings.editorInputBehaviorInPlayMode = editor;
                Time.timeScale = scale;
                PlayerPrefs.DeleteKey(preference);
                PlayerPrefs.Save();
                UnitCommand.SelectMap01RosterTest(false);
                UnitCommand.Map01RosterTestDirectoryOverride = null;
                if (System.IO.Directory.Exists(folder)) System.IO.Directory.Delete(folder, true);
            }
        }

        [UnityTest]
        public IEnumerator CaptureProtectsTheWorldAndRemappedKeysReachTheirExistingCommands()
        {
            var background = InputSystem.settings.backgroundBehavior;
            var editor = InputSystem.settings.editorInputBehaviorInPlayMode;
            float scale = Time.timeScale;
            Keyboard keyboard = null;
            Mouse mouse = null;
            try
            {
                InputSystem.settings.backgroundBehavior = InputSettings.BackgroundBehavior.IgnoreFocus;
                InputSystem.settings.editorInputBehaviorInPlayMode = InputSettings.EditorInputBehaviorInPlayMode.AllDeviceInputAlwaysGoesToGameView;
                yield return SceneManager.LoadSceneAsync("Map01");
                yield return null;
                keyboard = InputSystem.AddDevice<Keyboard>();
                mouse = InputSystem.AddDevice<Mouse>();
                InputSystem.QueueStateEvent(keyboard, new KeyboardState());
                yield return null;
                var command = Object.FindFirstObjectByType<UnitCommand>();
                var keys = command.Display.Shortcuts;
                var router = command.GetComponent<RtsInputController>();
                var menu = command.GetComponent<FormationPanel>();
                Click("Formation Display Options");
                Click("Open Keyboard Shortcuts");
                Assert.That(Map01Probe.DisplayMenuFits(new Vector2(960, 720)), Is.True);
                AssertNoLegacyModeControl();
                Click("Bind PanUp");
                yield return TapRouted(Key.Q);
                Assert.That(Feedback(), Is.EqualTo(UiText.Get("ShortcutReserved")));
                yield return TapRouted(Key.LeftCtrl, Key.I);
                Assert.That(Feedback(), Is.EqualTo(UiText.Get("ShortcutUnsupported")));
                yield return TapRouted(Key.LeftArrow);
                Assert.That(Feedback(), Is.EqualTo(UiText.Get("ShortcutConflict", ShortcutBindings.ActionLabel(ShortcutAction.PanLeft))));
                Assert.That(keys[ShortcutAction.PanUp], Is.EqualTo(Key.UpArrow));
                yield return TapRouted(Key.Escape);
                Assert.That(keys[ShortcutAction.PanUp], Is.EqualTo(Key.UpArrow));
                Click("Bind PanUp");
                yield return TapRouted(Key.I);
                Assert.That(keys[ShortcutAction.PanUp], Is.EqualTo(Key.I));
                Click("Shortcut Next");
                Click("Bind Pause");
                yield return TapRouted(Key.V);
                Click("Bind Inventory");
                yield return TapRouted(Key.Y);
                AssertNoLegacyModeControl();
                Click("Bind Group1");
                yield return TapRouted(Key.G);
                Assert.That(keys[ShortcutAction.Group1], Is.EqualTo(Key.G));
                AssertNoLegacyModeControl();
                Click("Back from Shortcuts");
                Click("Back from Display Options");
                Assert.That(Map01Probe.DeployRosterForProbe(command, new TraitProfile(), 1), Is.True);
                yield return null;
                yield return null;

                var selection = command.GetComponent<UnitSelection>();
                var member = command.SquadMembers[0];
                var camera = Object.FindFirstObjectByType<RtsCameraController>();
                InputSystem.QueueStateEvent(mouse, new MouseState { position = new Vector2(Screen.width * .5f, Screen.height * .55f) });
                selection.SelectSingle(member, false);
                yield return null;
                AssertNoLegacyModeControl();
                Vector2 focus = camera.Focus;
                yield return Tap(keyboard, Key.UpArrow);
                Assert.That(camera.Focus, Is.EqualTo(focus));
                yield return Tap(keyboard, Key.I);
                Assert.That(camera.Focus, Is.Not.EqualTo(focus));
                yield return TapRouted(Key.LeftCtrl, Key.G);
                Assert.That(selection.GroupCount(0), Is.EqualTo(1));
                selection.Clear();
                yield return TapRouted(Key.G);
                Assert.That(selection.Selected[0], Is.SameAs(member));
                var input = command.GetComponent<RtsInputController>();
                Assert.That(input.InventoryShown, Is.True);
                yield return Tap(keyboard, Key.Y);
                Assert.That(input.InventoryShown, Is.False);
                yield return Tap(keyboard, Key.Y);
                Assert.That(input.InventoryShown, Is.True);

                yield return Tap(keyboard, Key.Escape);
                Assert.That(Time.timeScale, Is.GreaterThan(0), "Old pause shortcut relinquished gameplay pause.");
                yield return TapRouted(Key.V);
                Assert.That(Time.timeScale, Is.Zero);
                focus = camera.Focus;
                yield return Tap(keyboard, Key.I);
                Assert.That(camera.Focus, Is.EqualTo(focus));
                yield return TapRouted(Key.V);
                Assert.That(command.AcceptsWorldInput, Is.True);

                Assert.That(keys.Bind(ShortcutAction.WorldCommand, Key.M, out _), Is.EqualTo(ShortcutBindResult.Applied));
                Assert.That(keys.Bind(ShortcutAction.QueueModifier, Key.J, out _), Is.EqualTo(ShortcutBindResult.Applied));
                Assert.That(keys.Bind(ShortcutAction.Pickup, Key.U, out _), Is.EqualTo(ShortcutBindResult.Applied));
                Vector3 destination = new(-1050, 0, -1190);
                camera.ViewCamera.transform.SetPositionAndRotation(destination + Vector3.up * 120, Quaternion.Euler(90, 0, 0));
                Vector2 pointer = camera.ViewCamera.WorldToScreenPoint(destination);
                InputSystem.QueueStateEvent(mouse, new MouseState { position = pointer }.WithButton(MouseButton.Right));
                yield return null;
                Assert.That(member.Navigation.HasDestination, Is.False);
                InputSystem.QueueStateEvent(mouse, new MouseState { position = pointer });
                yield return Tap(keyboard, Key.J, Key.M);
                Assert.That(member.Navigation.HasDestination, Is.True);
                Assert.That(member.SkillOrders.Pending, Is.GreaterThan(0), "The configured modifier queues the movement.");

                var supply = command.ActiveEncounter.SupplyCrates[0];
                Assert.That(member.Navigation.Agent.Warp(supply.Position), Is.True);
                yield return Tap(keyboard, Key.U);
                Assert.That(supply.IsEmpty, Is.True, "The new pickup key invokes the existing inventory flow.");

                IEnumerator TapRouted(params Key[] pressed) => Tap(keyboard, () =>
                {
                    if (Application.isFocused) return;
                    // The hidden window delivers the event but does not dispatch focus-gated shortcuts.
                    if (!router.ReadControlShortcuts(menu, keyboard, focused: true) &&
                        keyboard.gKey.wasPressedThisFrame)
                        Assert.That(router.ReadGroupShortcuts(keyboard, focused: true, overUi: false,
                            focus: null, Time.unscaledTimeAsDouble), Is.True);
                }, pressed);
            }
            finally
            {
                Time.timeScale = scale;
                if (mouse != null) InputSystem.RemoveDevice(mouse);
                if (keyboard != null) InputSystem.RemoveDevice(keyboard);
                InputSystem.settings.backgroundBehavior = background;
                InputSystem.settings.editorInputBehaviorInPlayMode = editor;
            }
        }

        [UnityTest]
        public IEnumerator Map01TrainingToggleHudFollowsTheReboundTrainingKey()
        {
            string key = "taskforce.training-shortcut-test." + System.Guid.NewGuid().ToString("N");
            string folder = System.IO.Path.Combine(System.IO.Path.GetTempPath(), key);
            var settings = InputSystem.settings;
            var background = settings.backgroundBehavior;
            var editor = settings.editorInputBehaviorInPlayMode;
            float scale = Time.timeScale;
            Keyboard keyboard = null;
            UnitCommand.Map01RosterTestDirectoryOverride = folder;
            UnitCommand.Map01RosterTestShortcutPreferenceOverride = key;
            UnitCommand.SelectMap01RosterTest(false);
            try
            {
                settings.backgroundBehavior = InputSettings.BackgroundBehavior.IgnoreFocus;
                settings.editorInputBehaviorInPlayMode = InputSettings.EditorInputBehaviorInPlayMode.AllDeviceInputAlwaysGoesToGameView;
                yield return SceneManager.LoadSceneAsync("Map01");
                yield return null;
                Click("Toggle Map01 roster test");
                yield return null;
                yield return null;
                Click("Map01 Test Add medic");
                Click("Leader 1");
                Click("Start combat");
                yield return null;
                yield return null;

                var command = Object.FindFirstObjectByType<UnitCommand>();
                var menu = command.GetComponent<FormationPanel>();
                var router = command.GetComponent<RtsInputController>();
                router.enabled = false;
                command.GetComponent<UnitSelection>().SelectSingle(command.SquadMembers.Single(), false);
                keyboard = InputSystem.AddDevice<Keyboard>();
                yield return new WaitForSecondsRealtime(.15f);
                var label = GameObject.Find("Toggle Skills").GetComponentInChildren<Text>();
                Assert.That(label.text, Does.StartWith("B · "));

                yield return Tap(keyboard, RouteControl, Key.F10);
                Assert.That(Time.timeScale, Is.Zero);
                Click("Open Display Options");
                Click("Open Keyboard Shortcuts");
                for (int page = 0; page < (int)ShortcutAction.SkillTraining / 8; page++) Click("Shortcut Next");
                Click("Bind SkillTraining");
                yield return Tap(keyboard, RouteControl, Key.J);
                Assert.That(command.Display.Shortcuts[ShortcutAction.SkillTraining], Is.EqualTo(Key.J));
                var restored = new ShortcutBindings(JsonUtility.FromJson<ShortcutSaveData>(PlayerPrefs.GetString(key)));
                Assert.That(restored[ShortcutAction.SkillTraining], Is.EqualTo(Key.J));
                Click("Back from Shortcuts");
                Click("Back from Display Options");
                Click("Resume Match");
                yield return new WaitForSecondsRealtime(.15f);

                string trainingKey = command.Display.Shortcuts.KeyLabel(ShortcutAction.SkillTraining);
                Assert.That(label.text, Does.StartWith(trainingKey + " · "));
                Assert.That(label.text, Is.EqualTo(UiText.Get("SkillMain", trainingKey)));
                yield return Tap(keyboard, RouteControl, Key.P);
                var hud = Object.FindFirstObjectByType<PrototypeHud>();
                Assert.That(hud.AttributeInvestmentOpen, Is.True);
                yield return Tap(keyboard, RouteControl, Key.B);
                Assert.That(hud.AttributeInvestmentOpen, Is.True);
                Assert.That(command.AuxiliarySkills, Is.False);
                yield return Tap(keyboard, RouteControl, Key.J);
                yield return new WaitForSecondsRealtime(.15f);
                Assert.That(hud.AttributeInvestmentOpen, Is.False);
                Assert.That(command.AuxiliarySkills, Is.True);
                Assert.That(label.text, Is.EqualTo(UiText.Get("SkillAux", trainingKey)));

                void RouteControl() => router.ReadControlShortcuts(menu, keyboard, focused: true);
            }
            finally
            {
                if (keyboard != null) InputSystem.RemoveDevice(keyboard);
                settings.backgroundBehavior = background;
                settings.editorInputBehaviorInPlayMode = editor;
                Time.timeScale = scale;
                PlayerPrefs.DeleteKey(key);
                UnitCommand.SelectMap01RosterTest(false);
                UnitCommand.Map01RosterTestDirectoryOverride = null;
                UnitCommand.Map01RosterTestShortcutPreferenceOverride = null;
                if (System.IO.Directory.Exists(folder)) System.IO.Directory.Delete(folder, true);
            }
        }

        [UnityTest]
        public IEnumerator Map01CameraShortcutsRebindAndPersistInAnIsolatedRoster()
        {
            string key = "taskforce.camera-shortcuts-test." + System.Guid.NewGuid().ToString("N");
            string folder = System.IO.Path.Combine(System.IO.Path.GetTempPath(), key);
            var settings = InputSystem.settings;
            var background = settings.backgroundBehavior;
            var editor = settings.editorInputBehaviorInPlayMode;
            float scale = Time.timeScale;
            Keyboard keyboard = null;
            UnitCommand.Map01RosterTestDirectoryOverride = folder;
            UnitCommand.Map01RosterTestShortcutPreferenceOverride = key;
            UnitCommand.SelectMap01RosterTest(false);
            try
            {
                settings.backgroundBehavior = InputSettings.BackgroundBehavior.IgnoreFocus;
                settings.editorInputBehaviorInPlayMode = InputSettings.EditorInputBehaviorInPlayMode.AllDeviceInputAlwaysGoesToGameView;
                var older = new ShortcutBindings().Capture();
                System.Array.Resize(ref older.active, (int)ShortcutAction.CameraFollow);
                older.active[(int)ShortcutAction.Inventory] = Key.PageUp;
                PlayerPrefs.SetString(key, JsonUtility.ToJson(older));

                yield return SceneManager.LoadSceneAsync("Map01");
                yield return null;
                Click("Toggle Map01 roster test");
                yield return null;
                yield return null;
                var command = Object.FindFirstObjectByType<UnitCommand>();
                var bindings = command.Display.Shortcuts;
                var menu = command.GetComponent<FormationPanel>();
                var input = command.GetComponent<RtsInputController>();
                input.enabled = false;
                keyboard = InputSystem.AddDevice<Keyboard>();
                Assert.That(bindings[ShortcutAction.Inventory], Is.EqualTo(Key.PageUp));
                Assert.That(bindings[ShortcutAction.CameraReset], Is.EqualTo(Key.None));
                Assert.That(bindings[ShortcutAction.CameraFollow], Is.EqualTo(Key.Insert));
                Assert.That(bindings[ShortcutAction.CycleAndFocus], Is.EqualTo(Key.Tab));

                Click("Formation Display Options");
                Click("Open Keyboard Shortcuts");
                for (int page = 0; page < (int)ShortcutAction.CameraFollow / 8; page++) Click("Shortcut Next");
                Click("Bind CameraFollow");
                yield return Tap(keyboard, () => menu.ReadShortcutCapture(keyboard), Key.Tab);
                Assert.That(Feedback(), Is.EqualTo(UiText.Get("ShortcutConflict",
                    ShortcutBindings.ActionLabel(ShortcutAction.CycleAndFocus))));
                Assert.That(bindings[ShortcutAction.CameraFollow], Is.EqualTo(Key.Insert));
                yield return Tap(keyboard, () => menu.ReadShortcutCapture(keyboard), Key.I);
                Click("Bind CameraReset");
                yield return Tap(keyboard, () => menu.ReadShortcutCapture(keyboard), Key.J);
                Click("Bind CycleAndFocus");
                yield return Tap(keyboard, () => menu.ReadShortcutCapture(keyboard), Key.K);
                Assert.That(bindings[ShortcutAction.CycleAndFocus], Is.EqualTo(Key.K));
                Click("Back from Shortcuts");
                Click("Back from Display Options");

                GameObject.Find("Team Name").GetComponent<InputField>().text = "Camera keys";
                Click("Map01 Test Add medic");
                Click("Map01 Test Add rifleman");
                Click("Leader 1");
                Click("Start combat");
                yield return null;
                yield return null;
                input.enabled = false;
                var selection = command.GetComponent<UnitSelection>();
                var camera = Object.FindFirstObjectByType<RtsCameraController>();
                var first = command.SquadMembers[0];
                var second = command.SquadMembers[1];
                selection.SelectSingle(first, false);
                yield return Tap(keyboard, () => Assert.That(input.ReadCameraSelectionKeys(keyboard, true, true), Is.False), Key.Insert);
                yield return Tap(keyboard, () =>
                {
                    Assert.That(input.ReadCameraSelectionKeys(keyboard, false, true), Is.False);
                    Assert.That(input.ReadCameraSelectionKeys(keyboard, true, true), Is.True);
                }, Key.I);
                Assert.That(camera.FollowedUnit, Is.SameAs(first));
                yield return Tap(keyboard, () => Assert.That(input.ReadCameraSelectionKeys(keyboard, true, true), Is.True), Key.K);
                Assert.That(selection.Selected.Single(), Is.SameAs(second));
                Assert.That(camera.FollowedUnit, Is.SameAs(second));
                float defaultYaw = camera.Yaw;
                camera.RotateWithKeys(0, 1, .15f);
                Assert.That(camera.Yaw, Is.Not.EqualTo(defaultYaw));
                yield return Tap(keyboard, () => Assert.That(input.ReadCameraSelectionKeys(keyboard, true, true), Is.True), Key.J);
                Assert.That(camera.Yaw, Is.EqualTo(defaultYaw));

                Click("Pause Match");
                Click("Save and End Match Session");
                Click("Confirm Match Save");
                yield return null;
                yield return null;
                command = Object.FindFirstObjectByType<UnitCommand>();
                Click("Match Save Browser");
                if (GameObject.Find("Open Manual Saves").GetComponent<Button>().interactable) Click("Open Manual Saves");
                Click("Continue Slot 0");
                yield return null;
                yield return null;
                Assert.That(command.ActiveEncounter, Is.Not.Null);
                bindings = command.Display.Shortcuts;
                Assert.That(bindings[ShortcutAction.CameraFollow], Is.EqualTo(Key.I));
                Assert.That(bindings[ShortcutAction.CameraReset], Is.EqualTo(Key.J));
                Assert.That(bindings[ShortcutAction.CycleAndFocus], Is.EqualTo(Key.K));

                Click("Pause Match");
                Click("Open Display Options");
                Click("Open Keyboard Shortcuts");
                Click("Restore Default Shortcuts");
                Assert.That(bindings[ShortcutAction.CameraFollow], Is.EqualTo(Key.Insert));
                Assert.That(bindings[ShortcutAction.CameraReset], Is.EqualTo(Key.PageUp));
                Assert.That(bindings[ShortcutAction.CycleAndFocus], Is.EqualTo(Key.Tab));
                var reloaded = new ShortcutBindings(JsonUtility.FromJson<ShortcutSaveData>(PlayerPrefs.GetString(key)));
                Assert.That(reloaded[ShortcutAction.CameraReset], Is.EqualTo(Key.PageUp));
            }
            finally
            {
                if (keyboard != null) InputSystem.RemoveDevice(keyboard);
                settings.backgroundBehavior = background;
                settings.editorInputBehaviorInPlayMode = editor;
                Time.timeScale = scale;
                PlayerPrefs.DeleteKey(key);
                PlayerPrefs.Save();
                UnitCommand.SelectMap01RosterTest(false);
                UnitCommand.Map01RosterTestDirectoryOverride = null;
                UnitCommand.Map01RosterTestShortcutPreferenceOverride = null;
                if (System.IO.Directory.Exists(folder)) System.IO.Directory.Delete(folder, true);
            }
        }

        [UnityTest]
        public IEnumerator EscapeCancelsSupportAndF10TogglesPauseWithoutInterruptingIt()
        {
            float scale = Time.timeScale;
            var background = InputSystem.settings.backgroundBehavior;
            var editor = InputSystem.settings.editorInputBehaviorInPlayMode;
            Keyboard keyboard = null;
            try
            {
                InputSystem.settings.backgroundBehavior = InputSettings.BackgroundBehavior.IgnoreFocus;
                InputSystem.settings.editorInputBehaviorInPlayMode = InputSettings.EditorInputBehaviorInPlayMode.AllDeviceInputAlwaysGoesToGameView;
                yield return SceneManager.LoadSceneAsync("Map01");
                yield return null;
                var command = Object.FindFirstObjectByType<UnitCommand>();
                Assert.That(Map01Probe.DeployRosterForProbe(command, new TraitProfile(), 1), Is.True);
                command.ActiveEncounter.Roaming.Stop();
                yield return null;
                yield return null;
                var input = command.GetComponent<RtsInputController>();
                var menu = command.GetComponent<FormationPanel>();
                keyboard = InputSystem.AddDevice<Keyboard>();
                input.enabled = false;
                Assert.That(input.HandleEscape(), Is.False);
                Assert.That(Time.timeScale, Is.EqualTo(scale));

                var unit = command.SquadMembers[0];
                command.GetComponent<UnitSelection>().SelectSingle(unit, false);
                Assert.That(Map01Probe.AcquireEncyclopediaTreatment(command), Is.True);
                unit.GetComponent<Combatant>().ReceiveDirectHealthDamage(10);
                const float runningScale = .01f;
                Time.timeScale = runningScale;
                Assert.That(command.UseTreatment(), Is.EqualTo(SupplyActionResult.Treating));
                Assert.That(unit.Inventory.IsUsing, Is.True);

                yield return KeyDown(Key.F10);
                Assert.That(input.ReadControlShortcuts(menu, keyboard, focused: false), Is.False);
                Assert.That(menu.SaveMenuOpen, Is.False);
                Assert.That(input.ReadControlShortcuts(menu, keyboard, focused: true), Is.True);
                Assert.That(menu.SaveMenuOpen, Is.True);
                Assert.That(Time.timeScale, Is.Zero);
                Assert.That(unit.Inventory.IsUsing, Is.True);

                yield return KeyDown(Key.Escape);
                Assert.That(input.ReadControlShortcuts(menu, keyboard, focused: true), Is.True);
                Assert.That(menu.SaveMenuOpen, Is.False);
                Assert.That(menu.BlocksWorldInput, Is.True);
                Assert.That(Time.timeScale, Is.EqualTo(runningScale));
                Assert.That(unit.Inventory.IsUsing, Is.True);

                yield return KeyDown(Key.F10);
                Assert.That(input.ReadControlShortcuts(menu, keyboard, focused: true), Is.True);
                Click("Open Camera Bookmarks");
                var bookmarkField = GameObject.Find("Camera Bookmark Name");
                Assert.That(bookmarkField, Is.Not.Null);
                EventSystem.current.SetSelectedGameObject(bookmarkField);
                yield return KeyDown(Key.O);
                Assert.That(input.ReadControlShortcuts(menu, keyboard, focused: true), Is.False);
                yield return KeyDown(Key.F10);
                Assert.That(input.ReadControlShortcuts(menu, keyboard, focused: true), Is.False);
                Assert.That(Time.timeScale, Is.Zero);
                EventSystem.current.SetSelectedGameObject(null);
                Assert.That(input.ReadControlShortcuts(menu, keyboard, focused: true), Is.True);
                Assert.That(Time.timeScale, Is.EqualTo(runningScale));
                Assert.That(unit.Inventory.IsUsing, Is.True);
                yield return KeyDown(Key.Escape);
                Assert.That(input.ReadControlShortcuts(menu, keyboard, focused: true), Is.True);
                Assert.That(unit.Inventory.IsUsing, Is.False);
                Assert.That(unit.Inventory.Count(command.TreatmentId), Is.EqualTo(1));
                Assert.That(menu.SaveMenuOpen, Is.False);
            }
            finally
            {
                if (keyboard != null) InputSystem.RemoveDevice(keyboard);
                Time.timeScale = scale;
                InputSystem.settings.backgroundBehavior = background;
                InputSystem.settings.editorInputBehaviorInPlayMode = editor;
            }

            IEnumerator KeyDown(Key key)
            {
                InputSystem.QueueStateEvent(keyboard, new KeyboardState());
                yield return null;
                InputSystem.QueueStateEvent(keyboard, new KeyboardState(key));
                yield return null;
            }
        }

        [UnityTest]
        public IEnumerator OOpensSkillInvestmentAndRespectsSelectionAndFocus()
        {
            var settings = InputSystem.settings;
            var background = settings.backgroundBehavior;
            var editor = settings.editorInputBehaviorInPlayMode;
            Keyboard keyboard = null;
            GameObject field = null;
            try
            {
                settings.backgroundBehavior = InputSettings.BackgroundBehavior.IgnoreFocus;
                settings.editorInputBehaviorInPlayMode = InputSettings.EditorInputBehaviorInPlayMode.AllDeviceInputAlwaysGoesToGameView;
                yield return SceneManager.LoadSceneAsync("Map01");
                yield return null;
                var command = Object.FindFirstObjectByType<UnitCommand>();
                Assert.That(Map01Probe.DeployRosterForProbe(command, new TraitProfile(), 1), Is.True);
                command.ActiveEncounter.Roaming.Stop();
                yield return null;
                yield return null;
                keyboard = InputSystem.AddDevice<Keyboard>();
                var input = command.GetComponent<RtsInputController>();
                input.enabled = false;
                var menu = command.GetComponent<FormationPanel>();
                var selection = command.GetComponent<UnitSelection>();
                var member = command.SquadMembers[0];
                selection.SelectSingle(member, false);
                var hud = Object.FindFirstObjectByType<PrototypeHud>();

                yield return Press();
                field = new GameObject("QA text input", typeof(RectTransform), typeof(InputField));
                EventSystem.current.SetSelectedGameObject(field);
                Assert.That(input.ReadControlShortcuts(menu, keyboard, focused: true), Is.False);
                EventSystem.current.SetSelectedGameObject(null);
                Assert.That(input.ReadControlShortcuts(menu, keyboard, focused: false), Is.False);
                Assert.That(input.ReadControlShortcuts(menu, keyboard, focused: true), Is.True);
                Assert.That(hud.SkillInvestmentOpen, Is.True);
                Assert.That(GameObject.Find("Growth AP Tab"), Is.Null);
                Assert.That(GameObject.Find("Invest R").GetComponent<Button>().interactable, Is.False);

                var progress = member.Progression;
                Assert.That(progress.SkillPoints, Is.EqualTo(1));
                yield return Press(Key.R);
                Assert.That(input.ReadControlShortcuts(menu, keyboard, focused: true), Is.True);
                Assert.That(progress.SkillPoints, Is.EqualTo(1));
                Assert.That(progress.SkillRank(GrowthSkill.R), Is.Zero);
                Assert.That(hud.SkillInvestmentOpen, Is.True);

                yield return Press(Key.B);
                Assert.That(input.ReadControlShortcuts(menu, keyboard, focused: true), Is.True);
                Assert.That(progress.SkillRank(GrowthSkill.Training), Is.EqualTo(1));
                Assert.That(progress.SkillPoints, Is.Zero);
                Assert.That(command.AuxiliarySkills, Is.False);
                Assert.That(hud.SkillInvestmentOpen, Is.False);
                Assert.That(menu.BlocksWorldInput, Is.True);

                Assert.That(command.Display.Shortcuts.Bind(ShortcutAction.SkillInvestment, Key.F9, out _),
                    Is.EqualTo(ShortcutBindResult.Applied));
                yield return Press();
                Assert.That(input.ReadControlShortcuts(menu, keyboard, focused: true), Is.False);
                yield return Press(Key.F9);
                Assert.That(input.ReadControlShortcuts(menu, keyboard, focused: true), Is.True);
                yield return Press(Key.Q);
                Assert.That(input.ReadControlShortcuts(menu, keyboard, focused: true), Is.True);
                Assert.That(progress.SkillRank(GrowthSkill.Q), Is.Zero);
                Assert.That(hud.SkillInvestmentOpen, Is.True);

                yield return Press(Key.Escape);
                Assert.That(input.ReadControlShortcuts(menu, keyboard, focused: true), Is.True);
                Assert.That(hud.SkillInvestmentOpen, Is.False);
                Assert.That(menu.BlocksWorldInput, Is.True);
                Assert.That(menu.SaveMenuOpen, Is.False);

                float running = Time.timeScale;
                yield return Press(Key.F10);
                Assert.That(input.ReadControlShortcuts(menu, keyboard, focused: true), Is.True);
                Assert.That(Time.timeScale, Is.Zero);
                yield return Press(Key.Escape);
                Assert.That(input.ReadControlShortcuts(menu, keyboard, focused: true), Is.True);
                Assert.That(menu.SaveMenuOpen, Is.False);
                Assert.That(menu.BlocksWorldInput, Is.True);
                Assert.That(Time.timeScale, Is.EqualTo(running));

                progress.AwardExperience(100);
                yield return Press(Key.F9);
                Assert.That(input.ReadControlShortcuts(menu, keyboard, focused: true), Is.True);
                var buyQ = GameObject.Find("Invest Q").GetComponent<Button>();
                Assert.That(buyQ.interactable, Is.True);
                buyQ.onClick.Invoke();
                Assert.That(progress.SkillRank(GrowthSkill.Q), Is.EqualTo(1));
                Assert.That(progress.SkillPoints, Is.Zero);
                Assert.That(hud.SkillInvestmentOpen, Is.False);
                Assert.That(menu.BlocksWorldInput, Is.True);

                progress.AwardExperience(900);
                yield return Press(Key.F9);
                Assert.That(input.ReadControlShortcuts(menu, keyboard, focused: true), Is.True);
                foreach (var (key, skill) in new[] { (Key.Q, GrowthSkill.Q), (Key.W, GrowthSkill.W),
                    (Key.E, GrowthSkill.E), (Key.R, GrowthSkill.R) })
                {
                    long points = progress.SkillPoints;
                    int rank = progress.SkillRank(skill);
                    yield return Press(key);
                    Assert.That(input.ReadControlShortcuts(menu, keyboard, focused: true), Is.True);
                    bool available = skill != GrowthSkill.R;
                    Assert.That(progress.SkillPoints, Is.EqualTo(points - (available ? 1 : 0)), skill.ToString());
                    Assert.That(progress.SkillRank(skill), Is.EqualTo(rank + (available ? 1 : 0)), skill.ToString());
                    Assert.That(input.ReadRangePreview(), Is.Null);
                }
                yield return Press(Key.Escape);
                Assert.That(input.ReadControlShortcuts(menu, keyboard, focused: true), Is.True);
                Assert.That(hud.SkillInvestmentOpen, Is.False);
                Assert.That(menu.BlocksWorldInput, Is.True);

                yield return Press(Key.P);
                Assert.That(input.ReadControlShortcuts(menu, keyboard, focused: true), Is.True);
                Assert.That(hud.AttributeInvestmentOpen, Is.True);
                Assert.That(GameObject.Find("Unit Details"), Is.Null);
                Assert.That(hud.SkillInvestmentOpen, Is.False);
                long ap = progress.AttributePoints;
                var apButton = GameObject.Find("Invest Health").GetComponent<Button>();
                Assert.That(apButton.interactable, Is.True);
                apButton.onClick.Invoke();
                Assert.That(progress.AttributePoints, Is.EqualTo(ap - 1));
                yield return Press(Key.Escape);
                Assert.That(input.ReadControlShortcuts(menu, keyboard, focused: true), Is.True);
                Assert.That(hud.AttributeInvestmentOpen, Is.False);
                Assert.That(Time.timeScale, Is.EqualTo(running));

                selection.Clear();
                yield return Press(Key.F9);
                Assert.That(input.ReadControlShortcuts(menu, keyboard, focused: true), Is.False);
            }
            finally
            {
                if (field != null) Object.Destroy(field);
                if (keyboard != null) InputSystem.RemoveDevice(keyboard);
                settings.backgroundBehavior = background;
                settings.editorInputBehaviorInPlayMode = editor;
            }

            IEnumerator Press(Key key = Key.O)
            {
                InputSystem.QueueStateEvent(keyboard, new KeyboardState());
                yield return null;
                InputSystem.QueueStateEvent(keyboard, new KeyboardState(key));
                yield return null;
            }
        }

        [UnityTest]
        public IEnumerator FLocallyReservesTheNextClickForOneMember() => VerifyJumpPreparation(1);

        [UnityTest]
        public IEnumerator FEscAndRightClickPreserveEightMemberSelection() => VerifyJumpPreparation(8);

        private static IEnumerator VerifyJumpPreparation(int members)
        {
            var background = InputSystem.settings.backgroundBehavior;
            var editor = InputSystem.settings.editorInputBehaviorInPlayMode;
            Keyboard keyboard = null;
            Mouse mouse = null;
            try
            {
                InputSystem.settings.backgroundBehavior = InputSettings.BackgroundBehavior.IgnoreFocus;
                InputSystem.settings.editorInputBehaviorInPlayMode = InputSettings.EditorInputBehaviorInPlayMode.AllDeviceInputAlwaysGoesToGameView;
                yield return SceneManager.LoadSceneAsync("Map01");
                yield return null;
                var command = Object.FindFirstObjectByType<UnitCommand>();
                Assert.That(Map01Probe.DeployRosterForProbe(command, new TraitProfile(), members), Is.True);
                command.ActiveEncounter.Roaming.Stop();
                yield return null;
                yield return null;

                keyboard = InputSystem.AddDevice<Keyboard>();
                mouse = InputSystem.AddDevice<Mouse>();
                var input = command.GetComponent<RtsInputController>();
                var selection = command.GetComponent<UnitSelection>();
                selection.Clear();
                Vector2 point = new(Screen.width * .5f, Screen.height * .55f);
                InputSystem.QueueStateEvent(mouse, new MouseState { position = point });
                yield return Tap(keyboard, Key.F);
                Assert.That(input.PreparingJump, Is.False);
                selection.SelectSquad();
                Assert.That(selection.Selected.Count, Is.EqualTo(members));
                yield return Tap(keyboard, Key.Space);
                Assert.That(input.PreparingJump, Is.False);
                yield return Tap(keyboard, Key.F);
                Assert.That(input.PreparingJump, Is.True);
                Assert.That(GameObject.Find("Status").GetComponent<Text>().text,
                    Is.EqualTo(UiText.Get(members == 1 ? "JumpPreparation" : "JumpPreparationUnavailable")));
                yield return Tap(keyboard, () =>
                {
                    Assert.That(keyboard.escapeKey.wasPressedThisFrame, Is.True);
                    if (Application.isFocused) return;
                    var menu = command.GetComponent<FormationPanel>();
                    Assert.That(input.PreparingJump, Is.True);
                    Assert.That(input.ReadControlShortcuts(menu, keyboard, focused: false), Is.False);
                    Assert.That(input.PreparingJump, Is.True);
                    Assert.That(input.ReadControlShortcuts(menu, keyboard, focused: true), Is.True);
                }, Key.Escape);
                Assert.That(input.PreparingJump, Is.False);
                Assert.That(Time.timeScale, Is.GreaterThan(0));

                yield return Tap(keyboard, Key.F);
                yield return MouseClick(MouseButton.Right);
                Assert.That(input.PreparingJump, Is.False);
                yield return Tap(keyboard, Key.F);
                yield return MouseClick(MouseButton.Left);
                Assert.That(input.PreparingJump, Is.False);
                Assert.That(selection.Selected.Count, Is.EqualTo(members));
                foreach (var member in command.SquadMembers)
                {
                    Assert.That(member.Navigation.HasDestination, Is.False);
                    Assert.That(member.Navigation.SprintPercent, Is.EqualTo(100));
                }
            }
            finally
            {
                if (mouse != null) InputSystem.RemoveDevice(mouse);
                if (keyboard != null) InputSystem.RemoveDevice(keyboard);
                InputSystem.settings.backgroundBehavior = background;
                InputSystem.settings.editorInputBehaviorInPlayMode = editor;
            }

            IEnumerator MouseClick(MouseButton button)
            {
                Vector2 point = mouse.position.ReadValue();
                InputSystem.QueueStateEvent(mouse, new MouseState { position = point }.WithButton(button));
                yield return null;
                yield return null;
                InputSystem.QueueStateEvent(mouse, new MouseState { position = point });
                yield return null;
            }
        }

        private static string Feedback() => GameObject.Find("Shortcut Feedback")?.GetComponent<Text>().text;

        private static IEnumerator Tap(Keyboard keyboard, params Key[] keys) => Tap(keyboard, null, keys);

        private static IEnumerator Tap(Keyboard keyboard, System.Action onPressed, params Key[] keys)
        {
            yield return null;
            keyboard.MakeCurrent();
            InputSystem.QueueStateEvent(keyboard, new KeyboardState(keys));
            yield return null;
            Assert.That(keyboard[keys[0]].isPressed, Is.True, "The virtual keyboard must deliver the input.");
            onPressed?.Invoke();
            yield return null;
            InputSystem.QueueStateEvent(keyboard, new KeyboardState());
            yield return null;
        }

        private static void Click(string name)
        {
            var button = GameObject.Find(name)?.GetComponent<Button>();
            Assert.That(button != null && button.interactable, Is.True, name);
            button.onClick.Invoke();
        }
    }
}
