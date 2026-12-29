using System.Collections;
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
    public sealed class Map01RosterTextTests
    {
        [UnityTest]
        public IEnumerator GroupShortcutSelectsAndSecondPressFocusesWithoutIssuingOrders()
        {
            yield return SceneManager.LoadSceneAsync("Map01");
            yield return null;
            var command = Object.FindFirstObjectByType<UnitCommand>();
            command.Display = new GameDisplayOptions();
            Assert.That(Map01Probe.DeployRosterForProbe(command, new TraitProfile(), 2), Is.True);
            command.ActiveEncounter.Roaming.Stop();
            yield return null;
            yield return null;
            var selection = command.GetComponent<UnitSelection>();
            var first = command.SquadMembers[0];
            var second = command.SquadMembers[1];
            selection.SelectSquad();
            var input = command.GetComponent<RtsInputController>();
            input.enabled = false;
            var camera = input.CameraController;
            camera.FocusMapPoint(new Vector3(-400, 0, -600));
            Vector2 initial = camera.Focus;
            var pose = camera.CaptureMatchPose();
            var center = MapRoute.Flat((first.transform.position + second.transform.position) / 2);
            var settings = InputSystem.settings;
            var background = settings.backgroundBehavior;
            var editor = settings.editorInputBehaviorInPlayMode;
            settings.backgroundBehavior = InputSettings.BackgroundBehavior.IgnoreFocus;
            settings.editorInputBehaviorInPlayMode = InputSettings.EditorInputBehaviorInPlayMode.AllDeviceInputAlwaysGoesToGameView;
            var keyboard = InputSystem.AddDevice<Keyboard>();
            var field = new GameObject("Group key text fixture", typeof(InputField));
            bool handled = false;
            double now = 10, gap = settings.multiTapDelayTime / 2;
            try
            {
                yield return Tap(Key.Digit0, assigning: true, focused: false);
                Assert.That(handled, Is.False);
                Assert.That(selection.GroupCount(9), Is.Zero);
                yield return Tap(Key.Digit0, assigning: true);
                Assert.That(handled, Is.True);
                Assert.That(selection.GroupCount(9), Is.EqualTo(2));
                Assert.That(camera.Focus, Is.EqualTo(initial));
                selection.Clear();

                yield return Tap(Key.Digit0);
                Assert.That(selection.Selected.Count, Is.EqualTo(2));
                Assert.That(camera.Focus, Is.EqualTo(initial));
                now += gap;
                yield return Tap(Key.Digit0, focus: field.GetComponent<InputField>());
                Assert.That(handled, Is.False);
                now += gap;
                yield return Tap(Key.Digit0);
                Assert.That(camera.Focus, Is.EqualTo(initial), "Text focus breaks the pair.");
                now += gap;
                yield return Tap(Key.Digit1);
                Assert.That(selection.Selected, Is.Empty, "Empty group still has its original selection behavior.");
                Assert.That(camera.Focus, Is.EqualTo(initial));
                now += gap;
                yield return Tap(Key.Digit0);
                Assert.That(camera.Focus, Is.EqualTo(initial), "A different key does not complete the pair.");
                now += settings.multiTapDelayTime + gap;
                yield return Tap(Key.Digit0);
                Assert.That(camera.Focus, Is.EqualTo(initial), "Expired presses begin a fresh pair.");
                now += gap;
                yield return Tap(Key.Digit0, assigning: true);
                Assert.That(camera.Focus, Is.EqualTo(initial), "Ctrl assigns without centering.");
                now += gap;
                yield return Tap(Key.Digit0);
                Assert.That(camera.Focus, Is.EqualTo(initial));

                Assert.That(command.Display.Shortcuts.Bind(ShortcutBindings.Group(9), Key.L, out _),
                    Is.EqualTo(ShortcutBindResult.Applied));
                now += gap;
                yield return Tap(Key.L);
                Assert.That(camera.Focus, Is.EqualTo(initial), "The changed binding starts a fresh pair.");
                now += gap;
                yield return Tap(Key.L);
                Assert.That(camera.Focus, Is.EqualTo(center));
                Assert.That(selection.Selected.Count, Is.EqualTo(2));
                Assert.That(camera.Pitch, Is.EqualTo(pose.pitch));
                Assert.That(camera.Yaw, Is.EqualTo(pose.yaw));
                Assert.That(camera.ZoomSize, Is.EqualTo(pose.zoom));
                Assert.That(first.Navigation.HasDestination || second.Navigation.HasDestination, Is.False);
                Assert.That(first.SkillOrders.Pending + second.SkillOrders.Pending, Is.Zero);
            }
            finally
            {
                Object.Destroy(field);
                InputSystem.RemoveDevice(keyboard);
                settings.backgroundBehavior = background;
                settings.editorInputBehaviorInPlayMode = editor;
            }

            IEnumerator Tap(Key key, bool assigning = false, bool focused = true, Selectable focus = null)
            {
                InputSystem.QueueStateEvent(keyboard, new KeyboardState());
                yield return null;
                InputSystem.QueueStateEvent(keyboard, assigning ? new KeyboardState(Key.LeftCtrl, key) : new KeyboardState(key));
                yield return null;
                Assert.That(keyboard[key].wasPressedThisFrame, Is.True);
                Assert.That(keyboard.ctrlKey.isPressed, Is.EqualTo(assigning));
                handled = input.ReadGroupShortcuts(keyboard, focused, overUi: false, focus, now);
            }
        }

        [UnityTest]
        public IEnumerator PortraitDoubleClickFocusesOnlyTheAvailableMember()
        {
            yield return SceneManager.LoadSceneAsync("Map01");
            yield return null;
            var command = Object.FindFirstObjectByType<UnitCommand>();
            command.Display = new GameDisplayOptions();
            if (!command.Display.Shows(HudDisplay.Roster)) command.Display.Toggle(HudDisplay.Roster);
            Assert.That(Map01Probe.DeployRosterForProbe(command, new TraitProfile(), 2), Is.True);
            command.ActiveEncounter.Roaming.Stop();
            yield return null;
            yield return null;
            var member = command.SquadMembers[1];
            var selection = command.GetComponent<UnitSelection>();
            var input = command.GetComponent<RtsInputController>();
            var camera = input.CameraController;
            camera.FocusMapPoint(new Vector3(-400, 0, -600));
            Vector2 initial = camera.Focus;
            var card = GameObject.Find("Select member 2");
            ClickCard(PointerEventData.InputButton.Left, 1);
            Assert.That(selection.Selected[0], Is.SameAs(member));
            Assert.That(camera.Focus, Is.EqualTo(initial));
            ClickCard(PointerEventData.InputButton.Right, 2);
            Assert.That(camera.Focus, Is.EqualTo(initial));
            ClickCard(PointerEventData.InputButton.Left, 2);
            Assert.That(camera.Focus, Is.EqualTo(MapRoute.Flat(member.transform.position)));
            Assert.That(member.Navigation.HasDestination, Is.False);
            Assert.That(member.SkillOrders.Pending, Is.Zero);

            camera.FocusMapPoint(new Vector3(-400, 0, -600));
            member.enabled = false;
            yield return null;
            ClickCard(PointerEventData.InputButton.Left, 2);
            Assert.That(camera.Focus, Is.EqualTo(initial));
            Assert.That(selection.Selected, Is.Empty);
            member.enabled = true;

            void ClickCard(PointerEventData.InputButton button, int count) =>
                ExecuteEvents.Execute(card, new PointerEventData(EventSystem.current) { button = button, clickCount = count },
                    ExecuteEvents.pointerClickHandler);
        }

        [UnityTest]
        public IEnumerator RosterReflectsGroupCountsNamesAndLocalizedStateAfterBeingHidden()
        {
            string originalLanguage = UiText.PreferredLanguage;
            try
            {
                UiText.SetLanguage(UiText.EnglishCode, persist: false);
                yield return SceneManager.LoadSceneAsync("Map01");
                yield return null;
                var command = Object.FindFirstObjectByType<UnitCommand>();
                if (!command.Display.Shows(HudDisplay.Roster)) command.Display.Toggle(HudDisplay.Roster);
                Assert.That(Map01Probe.DeployRosterForProbe(command, new TraitProfile(), 8), Is.True);
                command.ActiveEncounter.Roaming.Stop();
                yield return null;
                yield return null;

                var hud = Object.FindFirstObjectByType<PrototypeHud>();
                var selection = command.GetComponent<UnitSelection>();
                var member = command.SquadMembers[0];
                var label = FindLabel("Select group 0");
                var card = GameObject.Find("Select member 1");
                var name = card.transform.Find("Label").GetComponent<Text>();
                var state = card.transform.Find("Member status").GetComponent<Text>();

                Assert.That(label.text, Is.EqualTo("0"));
                Assert.That(state.text, Is.EqualTo(member.DeploymentMember.RoleLabel));
                AssertSingleLine(state, UiText.English("RadioOperator"));
                selection.SelectSquad();
                selection.SetGroup(9);
                hud.RefreshRosterStrip();
                Assert.That(label.text, Is.EqualTo("0:8"));
                var selected = GameObject.Find("Selected").GetComponent<Text>();
                Assert.That(selected.text, Is.EqualTo("8/8 · Floor 1"));
                AssertSingleLine(selected, selected.text);

                GameObject.Find("Toggle squad roster").GetComponent<Button>().onClick.Invoke();
                Assert.That(card.activeInHierarchy, Is.False);
                selection.SelectSingle(member, false);
                selection.SetGroup(9);
                member.name = "Roster QA";
                member.IsLeader = true;
                member.HasExtracted = true;
                hud.RefreshRosterStrip();
                Assert.That(label.text, Is.EqualTo("0:1"));

                GameObject.Find("Toggle squad roster").GetComponent<Button>().onClick.Invoke();
                Assert.That(card.activeInHierarchy, Is.True);
                Assert.That(name.text, Is.EqualTo("\u2605 Roster QA"));
                Assert.That(state.text, Is.EqualTo(UiText.English("RosterExtracted")));

                UiText.SetLanguage(UiText.KoreanCode, persist: false);
                hud.RefreshRosterStrip();
                Assert.That(state.text, Is.EqualTo(UiText.Get("RosterExtracted")));
                if (UiText.IsKorean) Assert.That(state.text, Is.Not.EqualTo(UiText.English("RosterExtracted")));
                Assert.That(selected.text, Is.EqualTo(UiText.Get("SelectionFloor", 1, 8, 1)));
                AssertSingleLine(state, UiText.Get("RadioOperator"));

                member.HasExtracted = false;
                member.IsLeader = false;
                hud.RefreshRosterStrip();
                Assert.That(state.text, Is.EqualTo(UiText.Role(member.DeploymentMember.RoleId, member.DeploymentMember.RoleLabel)));
                Assert.That(name.text, Is.EqualTo("Roster QA"));
            }
            finally { UiText.SetLanguage(originalLanguage, persist: false); }
        }

        [UnityTest]
        public IEnumerator FormationAddRoleCaptionsShowTheFullLimitOnASecondLine()
        {
            string originalLanguage = UiText.PreferredLanguage;
            try
            {
                UiText.SetLanguage(UiText.EnglishCode, persist: false);
                yield return SceneManager.LoadSceneAsync("Map01");
                yield return null;
                AssertCaption("Add Radio Operator\nMax 2");
                if (UiText.KoreanAvailable)
                {
                    UiText.SetLanguage(UiText.KoreanCode, persist: false);
                    yield return null;
                    AssertCaption("통신병 추가\n최대 2명");
                }
            }
            finally { UiText.SetLanguage(originalLanguage, persist: false); }

            static void AssertCaption(string expected)
            {
                var caption = FindLabel("Add Radio Operator (4 max)");
                Assert.That(caption.text, Is.EqualTo(expected));
                var generator = new TextGenerator();
                Assert.That(generator.Populate(caption.text, caption.GetGenerationSettings(caption.rectTransform.rect.size)), Is.True);
                Assert.That(generator.lineCount, Is.EqualTo(2));
                Assert.That(generator.characterCountVisible, Is.GreaterThanOrEqualTo(expected.Length - 1));
            }
        }

        private static Text FindLabel(string control) =>
            GameObject.Find(control).transform.Find("Label").GetComponent<Text>();

        private static void AssertSingleLine(Text label, string expected)
        {
            var generator = new TextGenerator();
            Assert.That(generator.Populate(expected, label.GetGenerationSettings(label.rectTransform.rect.size)), Is.True);
            Assert.That(generator.lineCount, Is.EqualTo(1));
            Assert.That(generator.characterCountVisible, Is.GreaterThanOrEqualTo(expected.Length));
        }
    }
}
