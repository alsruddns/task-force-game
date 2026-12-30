using System;
using System.Collections;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UI;
using Object = UnityEngine.Object;

namespace TaskForce.Rts.Tests
{
    public sealed class Map01EncyclopediaTests
    {
        [UnityTest]
        public IEnumerator MainMenusBrowsePreReleaseRolesWithoutCreatingPurchaseOrRosterActions()
        {
            yield return SceneManager.LoadSceneAsync("Map01");
            yield return null;
            var command = Object.FindFirstObjectByType<UnitCommand>();
            var profile = new TraitProfile(10000);
            command.GetComponent<FormationPanel>().UseTraitProfile(profile);
            string before = profile.Encode();

            Click("Formation Encyclopedia");
            Click("Encyclopedia Tab 2");
            Assert.That(Map01Probe.TitleAt(0), Is.EqualTo(UiText.Role(ClassSkills.Rifleman, "Rifleman")));
            Click("Encyclopedia Next");

            int row = MatchCoreRules.RoleCount;
            foreach (var role in MatchCoreRules.PreReleaseRoles)
            {
                string name = UiText.IsKorean ? role.Korean : role.English;
                Assert.That(Map01Probe.TitleAt(row), Is.EqualTo(name));
                Click("Encyclopedia Entry " + row++);
                Assert.That(Map01Probe.DetailContains(UiText.Get("PreReleaseMainRoleStatus", role.ApprovedUnlockXp)), Is.True);
                var stats = role.ApprovedBaseStats.Value;
                Assert.That(Map01Probe.DetailContains(UiText.Get("EncyclopediaRoleStats", stats.Health, stats.Energy, stats.WalkSpeed)), Is.True);
            }

            Click("Encyclopedia Back");
            Click("Formation Account Profile");
            Click("Profile Tab 1");
            var account = Map01Probe.AccountText("Account Profile Text");
            foreach (var role in MatchCoreRules.PreReleaseRoles)
            {
                string name = UiText.IsKorean ? role.Korean : role.English;
                Assert.That(account, Does.Contain(UiText.Get("AccountUnlockRow", name,
                    UiText.Get("PreReleaseMainRoleStatus", role.ApprovedUnlockXp))));
            }
            Click("Account Back");

            var buttons = Object.FindObjectsByType<Button>(FindObjectsInactive.Include, FindObjectsSortMode.None);
            foreach (var role in MatchCoreRules.PreReleaseRoles)
                Assert.That(buttons.Any(button => button.name == "Unlock " + role.Id ||
                    button.name.StartsWith("Add ", StringComparison.Ordinal) &&
                    (button.name.Contains(role.English) || button.name.Contains(role.Korean))), Is.False, role.Id);
            Assert.That(command.ActiveEncounter, Is.Null);
            Assert.That(profile.Encode(), Is.EqualTo(before));
        }

        [UnityTest]
        public IEnumerator FormationGuideHidesUnknownsAndPauseGuideShowsRealDiscoveries()
        {
            yield return SceneManager.LoadSceneAsync("Map01");
            yield return null;
            var command = Object.FindFirstObjectByType<UnitCommand>();
            var profile = new TraitProfile();
            Click("Formation Encyclopedia");
            Assert.That(Map01Probe.TitleAt(0), Is.EqualTo("?"));
            Assert.That(Map01Probe.DisplayMenuFits(new Vector2(960, 720)), Is.True);
            Click("Encyclopedia Next");
            Assert.That(Map01Probe.TitleAt(8), Is.EqualTo("?"));
            Click("Encyclopedia Tab 1");
            Assert.That(Map01Probe.TitleAt(0), Is.EqualTo("?"));
            Click("Encyclopedia Tab 4");
            Assert.That(Map01Probe.DetailContains(UiText.Get("EncyclopediaSkinPending")), Is.True);
            Assert.That(command.GetComponent<RtsInputController>().HandleEscape(), Is.True);

            Assert.That(Map01Probe.DeployRosterForProbe(command, profile, 8), Is.True);
            yield return null;
            yield return null;
            Assert.That(Map01Probe.AcquireEncyclopediaTreatment(command), Is.True);
            Assert.That(profile.Encyclopedia.KnowsItem(command.TreatmentId), Is.True);
            var encounter = command.ActiveEncounter;
            string id = "infected-boar";
            var origin = command.SquadMembers[0].transform.position;
            Assert.That(profile.Encyclopedia.KnowsMonster(id), Is.False);
            Assert.That(encounter.SpawnMonster(origin + Vector3.back * 40, id), Is.Not.Null);
            for (double limit = Time.timeAsDouble + 2; !profile.Encyclopedia.KnowsMonster(id) && Time.timeAsDouble < limit;)
                yield return null;
            Assert.That(profile.Encyclopedia.KnowsMonster(id), Is.True);
            Assert.That(profile.Experience, Is.Zero);

            Click("Pause Match");
            Click("Open Encyclopedia");
            Assert.That(command.AcceptsWorldInput, Is.False);
            Assert.That(Time.timeScale, Is.Zero);
            Assert.That(Map01Probe.TitleAt(0), Is.EqualTo(UiText.Get("ItemTreatment")));
            Assert.That(Map01Probe.DetailContains(UiText.Get("EncyclopediaCarried")), Is.True);
            Click("Encyclopedia Tab 1");
            int row = Array.FindIndex(MonsterCatalog.Live.Definitions.OrderBy(value => value.Grade).ThenBy(value => value.Id).ToArray(),
                value => value.Id == id);
            Assert.That(Map01Probe.TitleAt(row), Is.EqualTo(UiText.Get("Monster." + id)));
            Assert.That(command.GetComponent<RtsInputController>().HandleEscape(), Is.True);
            Click("Resume Match");
            Assert.That(command.AcceptsWorldInput, Is.True);
        }

        [UnityTest]
        public IEnumerator PauseGuideLinksOnlyDiscoveredRecoveryAndReturnsToTheExactPage()
        {
            string previousLanguage = UiText.IsKorean ? UiText.KoreanCode : UiText.EnglishCode;
            var settings = InputSystem.settings;
            var background = settings.backgroundBehavior;
            var editor = settings.editorInputBehaviorInPlayMode;
            Keyboard keyboard = null;
            try
            {
                UiText.SetLanguage(UiText.EnglishCode, persist: false);
                settings.backgroundBehavior = InputSettings.BackgroundBehavior.IgnoreFocus;
                settings.editorInputBehaviorInPlayMode = InputSettings.EditorInputBehaviorInPlayMode.AllDeviceInputAlwaysGoesToGameView;
                yield return SceneManager.LoadSceneAsync("Map01");
                yield return null;
                var command = Object.FindFirstObjectByType<UnitCommand>();
                var profile = new TraitProfile();
                Assert.That(Map01Probe.DeployRosterForProbe(command, profile, 1), Is.True);
                command.ActiveEncounter.Roaming.Stop();
                var selection = command.GetComponent<UnitSelection>();
                var member = command.SquadMembers[0];
                selection.SelectSingle(member, false);
                yield return null;
                yield return null;
                var menu = command.GetComponent<FormationPanel>();
                var input = command.GetComponent<RtsInputController>();
                keyboard = InputSystem.AddDevice<Keyboard>();
                yield return PressPause();
                double pausedAt = Time.timeAsDouble;
                Assert.That(Time.timeScale, Is.Zero);
                Click("Open Encyclopedia");
                Click("Encyclopedia Tab 5");
                Assert.That(Map01Probe.TitleAt(0), Is.EqualTo(UiText.Get("EncyclopediaRecoveryTitle")));
                Assert.That(LinkTitle(0), Is.EqualTo(UiText.Get("Growth")));
                Assert.That(LinkTitle(1), Is.EqualTo(UiText.Get("ShortcutsTitle")));
                Assert.That(GameObject.Find("Encyclopedia Related 2"), Is.Null);
                Assert.That(menu.TryFollowEncyclopediaEntry(0, command.TreatmentId), Is.False);
                Assert.That(menu.TryFollowEncyclopediaEntry(0, "missing-guide-entry"), Is.False);
                Assert.That(menu.TryFollowEncyclopediaEntry(0, null), Is.False);
                Assert.That(menu.TryFollowEncyclopediaEntry(99, command.TreatmentId), Is.False);
                Assert.That(profile.Encyclopedia.KnowsMonster("infected-boar"), Is.False);
                Assert.That(Time.timeAsDouble, Is.EqualTo(pausedAt));
                Click("Encyclopedia Back");
                Assert.That(GameObject.Find("Resume Match"), Is.Not.Null, "invalid links added no history");
                yield return PressPause();
                Assert.That(menu.SaveMenuOpen, Is.False);
                Assert.That(Map01Probe.AcquireEncyclopediaTreatment(command), Is.True);
                var energy = InventoryCatalog.FindPickup("energy");
                var stamina = InventoryCatalog.FindPickup("stamina");
                profile.Encyclopedia.DiscoverItem(energy.Id);
                profile.Encyclopedia.DiscoverItem(stamina.Id);

                yield return PressPause();
                pausedAt = Time.timeAsDouble;
                Click("Open Encyclopedia");
                Click("Encyclopedia Tab 5");
                foreach (var viewport in new[] { new Vector2(960, 720), new Vector2(1920, 1080), new Vector2(2560, 1440) })
                    Assert.That(Map01Probe.DisplayMenuFits(viewport), Is.True, viewport.ToString());
                var titles = new[]
                {
                    UiText.Get("ItemTreatment"), UiText.Get(energy.LabelKey), UiText.Get(stamina.LabelKey),
                    UiText.Get("Growth"), UiText.Get("ShortcutsTitle")
                };
                for (int i = 0; i < titles.Length; i++)
                {
                    Assert.That(LinkTitle(i), Is.EqualTo(titles[i]));
                    Click("Encyclopedia Related " + i);
                    Assert.That(Map01Probe.DetailContains(titles[i]), Is.True);
                    if (i == 0)
                    {
                        // The existing treatment-to-medic link gives a two-level history.
                        Click("Encyclopedia Related 0");
                        Click("Encyclopedia Back");
                        Assert.That(Map01Probe.DetailContains(titles[0]), Is.True);
                    }
                    if (i == 3)
                        Assert.That(Map01Probe.DetailContains(command.Display.Shortcuts.KeyLabel(ShortcutAction.SkillInvestment)), Is.True);
                    if (i == 4)
                        Assert.That(Map01Probe.DetailContains("Escape") && Map01Probe.DetailContains("F10"), Is.True);
                    Click("Encyclopedia Back");
                    Assert.That(Map01Probe.DetailContains(UiText.Get("EncyclopediaRecoveryTitle")), Is.True);
                    Assert.That(LinkTitle(i), Is.EqualTo(titles[i]));
                }

                UiText.SetLanguage(UiText.KoreanCode, persist: false);
                Assert.That(LinkTitle(0), Is.EqualTo(UiText.Get("ItemTreatment")));
                Assert.That(LinkTitle(4), Is.EqualTo(UiText.Get("ShortcutsTitle")));
                Assert.That(Map01Probe.DisplayMenuFits(new Vector2(960, 720)), Is.True);
                Assert.That(Time.timeScale, Is.Zero);
                Assert.That(Time.timeAsDouble, Is.EqualTo(pausedAt));
                Assert.That(selection.Selected.Single(), Is.SameAs(member));
                Assert.That(profile.Encyclopedia.KnowsMonster("infected-boar"), Is.False);
                Click("Encyclopedia Back");
                yield return PressPause();
                Assert.That(command.AcceptsWorldInput, Is.True);
                Assert.That(selection.Selected.Single(), Is.SameAs(member));

                IEnumerator PressPause()
                {
                    InputSystem.QueueStateEvent(keyboard, new KeyboardState());
                    yield return null;
                    InputSystem.QueueStateEvent(keyboard, new KeyboardState(Key.F10));
                    yield return null;
                    Assert.That(keyboard.f10Key.wasPressedThisFrame, Is.True);
                    if (!Application.isFocused)
                        Assert.That(input.ReadControlShortcuts(menu, keyboard, focused: true), Is.True);
                }
            }
            finally
            {
                if (keyboard != null) InputSystem.RemoveDevice(keyboard);
                settings.backgroundBehavior = background;
                settings.editorInputBehaviorInPlayMode = editor;
                UiText.SetLanguage(previousLanguage, persist: false);
            }

            static string LinkTitle(int index) => GameObject.Find("Encyclopedia Related " + index)
                ?.GetComponentInChildren<Text>().text;
        }

        private static void Click(string id)
        {
            var button = GameObject.Find(id)?.GetComponent<Button>();
            Assert.That(button, Is.Not.Null, id);
            Assert.That(button.interactable, Is.True, id);
            button.onClick.Invoke();
        }
    }
}
