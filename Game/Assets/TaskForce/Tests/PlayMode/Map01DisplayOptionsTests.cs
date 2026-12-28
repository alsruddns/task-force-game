using System.Collections;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UI;

namespace TaskForce.Rts.Tests
{
    public sealed class Map01DisplayOptionsTests
    {
        [UnityTest]
        public IEnumerator FormationAndPauseUseTheSameOptionsAndBlockWorldInput()
        {
            float originalScale = Time.timeScale;
            string realKey = PlayerPrefs.GetString(GameDisplayOptions.PreferenceKey);
            try
            {
                yield return SceneManager.LoadSceneAsync("Map01");
                yield return null;
                var command = Object.FindFirstObjectByType<UnitCommand>();
                Click("Formation Display Options");
                foreach (var viewport in new[] { new Vector2(960, 720), new Vector2(1920, 1080), new Vector2(2560, 1440) })
                    Assert.That(Map01Probe.DisplayMenuFits(viewport), Is.True, viewport.ToString());
                Click("Display Roster");
                Click("Display CameraHelp");
                Click("Display MapObjectives");
                Click("Display Contrast");
                Assert.That(command.Display.Shows(HudDisplay.Roster), Is.False);
                Assert.That(command.Display.Shows(HudDisplay.CameraHelp), Is.False);
                Assert.That(command.Display.Shows(HudDisplay.MapObjectives), Is.False);
                Assert.That(command.Display.Shows(HudDisplay.Contrast), Is.True);
                Click("Back from Display Options");
                Assert.That(Map01Probe.DeployRosterForProbe(command, new TraitProfile(), 8), Is.True);
                yield return null;
                yield return null;
                Assert.That(command.SquadMembers.Count, Is.EqualTo(8));
                Assert.That(GameObject.Find("Member cards"), Is.Null);
                Click("Pause Match");
                Click("Open Display Options");
                Assert.That(Time.timeScale, Is.Zero);
                Assert.That(command.AcceptsWorldInput, Is.False);
                var unit = command.SquadMembers[0];
                command.GetComponent<UnitSelection>().SelectSingle(unit, false);
                command.GetComponent<RtsInputController>().IssueWorldMove(Vector2.one * 100);
                Assert.That(unit.Navigation.HasDestination, Is.False);
                Click("Display Roster");
                var input = command.GetComponent<RtsInputController>();
                Assert.That(input.HandleEscape(), Is.True);
                Assert.That(Time.timeScale, Is.Zero);
                Assert.That(input.HandleEscape(), Is.True);
                yield return null;
                yield return null;
                Assert.That(command.AcceptsWorldInput, Is.True);
                Assert.That(GameObject.Find("Select member 8"), Is.Not.Null);
                Assert.That(PlayerPrefs.GetString(GameDisplayOptions.PreferenceKey), Is.EqualTo(realKey));
            }
            finally { Time.timeScale = originalScale; }
        }

        private static void Click(string name)
        {
            var button = GameObject.Find(name)?.GetComponent<Button>();
            Assert.That(button != null && button.interactable, Is.True, name);
            button.onClick.Invoke();
        }
    }
}
