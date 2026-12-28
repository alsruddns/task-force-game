using System.Collections;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UI;

namespace TaskForce.Rts.Tests
{
    public sealed class Map01AccountProfileTests
    {
        [UnityTest]
        public IEnumerator ProfileAndUpdatesUseActualMenusAndPreserveTheLocalAccount()
        {
            float scale = Time.timeScale;
            try
            {
                yield return SceneManager.LoadSceneAsync("Map01");
                yield return null;
                var command = Object.FindFirstObjectByType<UnitCommand>();
                var profile = Map01Probe.AccountFixture();
                command.GetComponent<FormationPanel>().UseTraitProfile(profile);
                string saved = profile.Encode();
                string regular = PlayerPrefs.GetString(TraitProfile.SaveKey);
                Click("Formation Account Profile");
                Assert.That(Map01Probe.AccountPageFits(), Is.True);
                Assert.That(Map01Probe.AccountText("Development Version"),
                    Is.EqualTo(UiText.Get("AccountDevelopmentVersion", Application.version)));
                string overview = Map01Probe.AccountText("Account Profile Text");
                Assert.That(overview, Does.Contain(UiText.Get("AccountXp", SurvivalSettlementText.Experience(profile.ExactExperience))));
                Assert.That(overview, Does.Contain(UiText.Get("AccountDifficultyRow", UiText.Get("DifficultyNormal"),
                    UiText.Get("TraitUnlocked"), 1, 0, 0)));
                Click("Use default squad");
                Assert.That(command.AcceptsWorldInput, Is.False);
                Assert.That(GameObject.Find("Formation Account Profile"), Is.Not.Null, "Background deployment must be blocked.");
                Click("Profile Tab 1");
                Assert.That(Map01Probe.AccountText("Account Profile Text"), Does.Contain(UiText.Get("AccountLocked")));
                Click("Profile Tab 2");
                Assert.That(Map01Probe.AccountPageFits(), Is.True, "Clipped trait list and footer fit.");
                Assert.That(Map01Probe.AccountText("Account Profile Text"), Does.Contain(UiText.Get("AccountUnlockRow",
                    UiText.Get(CommonTraits.Find(CommonTrait.ResourceRecovery).LabelKey), UiText.Get("TraitUnlocked"))));
                Click("Open Update History");
                Assert.That(Map01Probe.AccountText("Update History Text"), Does.Contain(UiText.Get("UpdatesMap01")));
                Click("Update Category 1");
                Assert.That(Map01Probe.AccountText("Update History Text"), Does.Contain(UiText.Get("UpdatesAccount")));
                Click("Update Category 2");
                Assert.That(Map01Probe.AccountText("Update History Text"), Does.Contain(UiText.Get("UpdatesMedicHealing")));
                Click("Update Category 3");
                Assert.That(Map01Probe.AccountText("Update History Text"), Does.Contain(UiText.Get("UpdatesPassage")));
                Assert.That(Map01Probe.AccountPageFits(), Is.True);
                Assert.That(command.GetComponent<RtsInputController>().HandleEscape(), Is.True);
                Click("Open Update History");
                Assert.That(Map01Probe.AccountText("Update History Text"), Does.Contain(UiText.Get("UpdatesMap01")));
                Click("Account Back");
                Click("Profile Match History");
                Click("Open History Statistics");
                Assert.That(Map01Probe.AccountText("Statistics Text"), Does.Contain(UiText.Get("StatisticsRecovery")));
                Click("Statistics Close");
                Click("Close Match History");

                Assert.That(Map01Probe.DeployRosterForProbe(command, profile, 1), Is.True);
                yield return null;
                yield return null;
                Click("Pause Match");
                Click("Pause Update History");
                Assert.That(Time.timeScale, Is.Zero);
                Assert.That(command.AcceptsWorldInput, Is.False);
                Assert.That(command.GetComponent<RtsInputController>().HandleEscape(), Is.True);
                Assert.That(Time.timeScale, Is.Zero, "Back returns to the pause menu.");
                Click("Resume Match");
                Assert.That(command.AcceptsWorldInput, Is.True);
                Assert.That(profile.Encode(), Is.EqualTo(saved));
                Assert.That(PlayerPrefs.GetString(TraitProfile.SaveKey), Is.EqualTo(regular));
            }
            finally { Time.timeScale = scale; }
        }

        private static void Click(string name)
        {
            var button = GameObject.Find(name)?.GetComponent<Button>();
            Assert.That(button != null && button.interactable, Is.True, name);
            button.onClick.Invoke();
        }
    }
}
