using System.Collections;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UI;

namespace TaskForce.Rts.Tests
{
    public sealed class Map01ContextHelpTests
    {
        [UnityTest]
        public IEnumerator Map01ContextHelpUsesReadingTimeAtTripleSpeed()
        {
            float originalScale = Time.timeScale;
            string folder = System.IO.Path.Combine(System.IO.Path.GetTempPath(),
                "TaskForce-HelpClock-" + System.Guid.NewGuid().ToString("N"));
            string preferences = "TaskForce-HelpClock-" + System.Guid.NewGuid().ToString("N");
            UnitCommand.Map01RosterTestDirectoryOverride = folder;
            UnitCommand.Map01RosterTestHudPreferenceOverride = preferences;
            UnitCommand.SelectMap01RosterTest(false);
            try
            {
                yield return SceneManager.LoadSceneAsync("Map01");
                yield return null;
                Click("Toggle Map01 roster test");
                yield return null;
                yield return null;
                var command = Object.FindFirstObjectByType<UnitCommand>();
                if (command.Display.Shows(HudDisplay.ContextHelp)) command.Display.Toggle(HudDisplay.ContextHelp);
                foreach (var channel in new[] { HudDisplay.Radio, HudDisplay.ImportantDialogue, HudDisplay.Dialogue })
                    if (command.Display.Shows(channel)) command.Display.Toggle(channel);
                GameObject.Find("Team Name").GetComponent<InputField>().text = "Reading time";
                Click("Map01 Test Add medic");
                Click("Leader 1");
                Click("Start combat");
                yield return null;
                yield return null;

                var encounter = command.ActiveEncounter;
                Click("Pause Match");
                double pausedClock = encounter.StatisticsTime;
                Click("Match Speed 30");
                yield return new WaitForSecondsRealtime(.1f);
                Assert.That(encounter.StatisticsTime, Is.EqualTo(pausedClock));
                Click("Resume Match");

                command.GetComponent<UnitSelection>().SelectSingle(command.SquadMembers.Single(), false);
                Assert.That(Map01Probe.SetSupplyWeather(encounter, WeatherKind.Clear, 0), Is.True);
                yield return null;
                Click("Unit Details Button");
                command.Display.Toggle(HudDisplay.ContextHelp);
                yield return null;
                yield return null;
                var keys = command.Display.Shortcuts;
                string selectedHelp = UiText.Get("HelpSelection", keys.KeyLabel(ShortcutAction.WorldCommand),
                    keys.KeyLabel(ShortcutAction.QueueModifier));
                Assert.That(Map01Probe.HelpCaption(), Is.EqualTo(selectedHelp));
                double gameStart = encounter.StatisticsTime;
                double realStart = Time.unscaledTimeAsDouble;
                while (encounter.StatisticsTime - gameStart < 6.25 && Time.unscaledTimeAsDouble - realStart < 5)
                    yield return null;
                Assert.That(encounter.StatisticsTime - gameStart, Is.GreaterThanOrEqualTo(6.25));
                Assert.That(Map01Probe.HelpCaption(), Is.EqualTo(selectedHelp));

                while (Time.unscaledTimeAsDouble - realStart < 6.15)
                    yield return null;
                Assert.That(Map01Probe.HelpCaption(), Is.Not.EqualTo(selectedHelp));
            }
            finally
            {
                Time.timeScale = originalScale;
                UnitCommand.SelectMap01RosterTest(false);
                UnitCommand.Map01RosterTestHudPreferenceOverride = null;
                UnitCommand.Map01RosterTestDirectoryOverride = null;
                PlayerPrefs.DeleteKey(preferences);
                if (System.IO.Directory.Exists(folder)) System.IO.Directory.Delete(folder, true);
            }
        }

        [UnityTest]
        public IEnumerator TipsUseLiveBindingsAndDoNotPauseOrExposeUndiscoveredEntries()
        {
            string previous = UiText.PreferredLanguage;
            try
            {
                UiText.SetLanguage(UiText.EnglishCode, persist: false);
                yield return SceneManager.LoadSceneAsync("Map01");
                yield return null;
                var command = Object.FindFirstObjectByType<UnitCommand>();
                var menu = command.GetComponent<FormationPanel>();
                Assert.That(Map01Probe.DeployRosterForProbe(command, new TraitProfile(), 1), Is.True);
                yield return null;
                yield return null;
                var selection = command.GetComponent<UnitSelection>();
                selection.SelectSingle(command.SquadMembers[0], false);
                yield return null;
                Assert.That(GameObject.Find("Weather Radio Message"), Is.Null);
                Assert.That(Map01Probe.HelpCaption(), Is.Null);
                Assert.That(command.Display.SeenHelp, Is.EqualTo(HelpTopic.None));

                Click("Unit Details Button");
                command.Display.Toggle(HudDisplay.Radio);
                command.Display.Toggle(HudDisplay.ImportantDialogue);
                command.Display.Toggle(HudDisplay.Dialogue);
                var keys = command.Display.Shortcuts;
                Assert.That(keys.Bind(ShortcutAction.WorldCommand, Key.M, out _), Is.EqualTo(ShortcutBindResult.Applied));
                yield return null;
                yield return null;
                Assert.That(Map01Probe.HelpCaption(), Is.EqualTo(UiText.Get("HelpSelection",
                    keys.KeyLabel(ShortcutAction.WorldCommand), keys.KeyLabel(ShortcutAction.QueueModifier))));
                Assert.That(keys.Bind(ShortcutAction.QueueModifier, Key.J, out _), Is.EqualTo(ShortcutBindResult.Applied));
                yield return null;
                Assert.That(Map01Probe.HelpCaption(), Is.EqualTo(UiText.Get("HelpSelection", "M", "J")));
                Assert.That(UiText.Format("HelpSelection", true, "M", "J"), Does.Contain("명령"));

                double before = command.ActiveEncounter.Evacuation.Elapsed;
                Click("Context Help Encyclopedia");
                Assert.That(Map01Probe.TitleAt(0), Is.EqualTo("?"));
                Assert.That(menu.BlocksWorldInput, Is.True);
                yield return null;
                yield return null;
                Assert.That(command.ActiveEncounter.Evacuation.Elapsed, Is.GreaterThan(before));
                Click("Encyclopedia Back");
                Assert.That(menu.BlocksWorldInput, Is.True);
                Assert.That(menu.SaveMenuOpen, Is.False);
                yield return null;
                Assert.That(menu.BlocksWorldInput, Is.False);

                Assert.That(Map01Probe.AcquireEncyclopediaTreatment(command), Is.True);
                Assert.That(menu.OpenContextEncyclopedia(command.TreatmentId), Is.True);
                Assert.That(Map01Probe.TitleAt(0), Is.EqualTo(UiText.Get("ItemTreatment")));
                Click("Encyclopedia Related 0");
                Assert.That(GameObject.Find("Encyclopedia Related 1").GetComponent<Button>().interactable, Is.False);
                Click("Encyclopedia Back");
                Assert.That(Map01Probe.DetailContains(UiText.Get("EncyclopediaCarried")), Is.True);
                Click("Encyclopedia Back");
                yield return null;
                yield return null;
                Assert.That(Map01Probe.HelpCaption(), Is.EqualTo(UiText.Get("HelpUnspent", keys.KeyLabel(ShortcutAction.SkillInvestment))));
                Click("Dismiss Context Help");
                command.SquadMembers[0].GetComponent<Combatant>().TryApplyInjury(Injury.Concussion, Time.timeAsDouble);
                yield return null;
                yield return null;
                Assert.That(Map01Probe.HelpCaption(), Is.EqualTo(UiText.Get("HelpInjury")));
                Click("Dismiss Context Help");
                var evac = command.ActiveEncounter.Evacuation;
                evac.Advance(3000 - evac.Elapsed);
                yield return null;
                yield return null;
                Assert.That(Map01Probe.HelpCaption(), Is.EqualTo(UiText.Get("HelpRescue", "M")));
            }
            finally
            {
                UiText.SetLanguage(previous, persist: false);
            }
        }

        private static void Click(string name)
        {
            var button = GameObject.Find(name)?.GetComponent<Button>();
            Assert.That(button, Is.Not.Null, name);
            Assert.That(button.interactable, Is.True, name);
            button.onClick.Invoke();
        }
    }
}
