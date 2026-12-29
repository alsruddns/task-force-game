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

        [UnityTest]
        public IEnumerator MainMenuUnlockGoalCardsPersistWithoutPurchasingAnything()
        {
            string key = "taskforce.test.goals." + System.Guid.NewGuid().ToString("N");
            string language = UiText.PreferredLanguage;
            try
            {
                yield return SceneManager.LoadSceneAsync("Map01");
                yield return null;
                var formation = Object.FindFirstObjectByType<FormationPanel>();
                var profile = TraitProfile.Load(key);
                formation.UseTraitProfile(profile);
                Click("Formation Encyclopedia");
                Click("Encyclopedia Tab 2");
                var roleTitle = UiText.Role("engineer", "Engineer");
                var engine = System.Array.Find(Object.FindObjectsByType<Button>(FindObjectsSortMode.None),
                    button => button.name.StartsWith("Encyclopedia Entry ") &&
                        button.GetComponentInChildren<Text>().text == roleTitle);
                if (engine == null)
                {
                    Click("Encyclopedia Next");
                    engine = System.Array.Find(Object.FindObjectsByType<Button>(FindObjectsSortMode.None),
                        button => button.name.StartsWith("Encyclopedia Entry ") &&
                            button.GetComponentInChildren<Text>().text == roleTitle);
                }
                Assert.That(engine, Is.Not.Null);
                Click(engine.name);
                Click("Toggle Encyclopedia Unlock Goal");

                Click("Encyclopedia Tab 3");
                Click("Toggle Encyclopedia Unlock Goal"); // Last Stand
                Click("Encyclopedia Entry 7");
                Click("Toggle Encyclopedia Unlock Goal"); // Medic role requirement
                Click("Encyclopedia Entry 1");
                var full = GameObject.Find("Toggle Encyclopedia Unlock Goal").GetComponent<Button>();
                Assert.That(full.interactable, Is.False);
                Assert.That(full.GetComponentInChildren<Text>().text, Is.EqualTo(UiText.Get("UnlockGoalFull")));
                full.onClick.Invoke();
                Assert.That(profile.UnlockGoals, Is.EqualTo(new[] { "role:engineer", "trait:last-stand", "trait:medic-healing-charges" }));
                Assert.That(profile.ExactExperience, Is.Zero);
                Click("Encyclopedia Tab 4");
                Assert.That(GameObject.Find("Toggle Encyclopedia Unlock Goal"), Is.Null);
                Click("Encyclopedia Back");
                profile = TraitProfile.Load(key);
                formation.UseTraitProfile(profile);
                Assert.That(profile.UnlockGoals, Has.Count.EqualTo(3));
                Assert.That(profile.MatchHistoryCount, Is.Zero);
                Assert.That(profile.IsUnlocked(CommonTrait.LastStand), Is.False);

                Click("Formation Account Profile");
                Assert.That(TextOf("Unlock Goal 0"), Does.Contain(roleTitle).And.Contain(UiText.Get("UnlockGoalXpLeft",
                    SurvivalSettlementText.Experience(250))));
                Assert.That(TextOf("Unlock Goal 1"), Does.Contain(UiText.Get("UnlockGoalXpLeft", "250")));
                Assert.That(TextOf("Unlock Goal 2"), Does.Contain(UiText.Role("medic", "Medic")));
                UiText.SetLanguage("en", persist: false);
                VerifyGoalsFit();
                if (UiText.KoreanAvailable)
                {
                    UiText.SetLanguage("ko", persist: false);
                    VerifyGoalsFit();
                    TestContext.WriteLine("English and Korean goal layouts checked.");
                }
                Click("Remove Unlock Goal 0");
                Assert.That(TraitProfile.Load(key).UnlockGoals, Is.EqualTo(new[] { "trait:last-stand", "trait:medic-healing-charges" }));
                Click("Account Back");

                string saved = PlayerPrefs.GetString(key);
                Assert.That(saved, Does.Contain("\"experience\":0"));
                var funded = TraitProfile.Decode(saved.Replace("\"experience\":0", "\"experience\":250"));
                formation.UseTraitProfile(funded);
                Click("Formation Account Profile");
                Assert.That(TextOf("Unlock Goal 0"), Does.Contain(UiText.Get("UnlockGoalReady")));
                Assert.That(funded.IsUnlocked(CommonTrait.LastStand), Is.False);
                Assert.That(funded.ExactExperience, Is.EqualTo(250));
                Click("Account Back");
                var completed = TraitProfile.Decode(saved.Replace("\"unlocked\":[]", "\"unlocked\":[\"last-stand\"]"));
                formation.UseTraitProfile(completed);
                Click("Formation Account Profile");
                Assert.That(TextOf("Unlock Goal 0"), Does.Contain(UiText.Get("UnlockGoalDone")));
                Assert.That(completed.UnlockGoals, Has.Count.EqualTo(2));
                Assert.That(PlayerPrefs.GetString(key), Is.EqualTo(saved));
            }
            finally
            {
                UiText.SetLanguage(language, persist: false);
                PlayerPrefs.DeleteKey(key);
            }

            static string TextOf(string name) => GameObject.Find(name).GetComponent<Text>().text;

            static void VerifyGoalsFit()
            {
                foreach (var view in new[] { new Vector2(1280, 720), new Vector2(1920, 1080), new Vector2(2560, 1440) })
                    Assert.That(Map01Probe.DisplayMenuFits(view), Is.True, $"Account card at {view}");
                for (int i = 0; i < 3; i++)
                {
                    var text = GameObject.Find("Unlock Goal " + i).GetComponent<Text>();
                    Assert.That(text.preferredHeight, Is.LessThanOrEqualTo(text.rectTransform.rect.height));
                }
            }
        }

        private static void Click(string name)
        {
            var button = GameObject.Find(name)?.GetComponent<Button>();
            Assert.That(button != null && button.interactable, Is.True, name);
            button.onClick.Invoke();
        }
    }
}
