using System.Collections;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UI;

namespace TaskForce.Rts.Tests
{
    public sealed class Map01DifficultyTests
    {
        [UnityTest]
        public IEnumerator FormationLocksThenUnlocksHellAndImpossibleThroughSettlement()
        {
            string regular = PlayerPrefs.GetString(TraitProfile.SaveKey);
            var profile = new TraitProfile();
            yield return SceneManager.LoadSceneAsync("Map01");
            yield return null;
            var command = BeginFormation(profile);
            foreach (var basic in new[] { WeatherDifficulty.Easy, WeatherDifficulty.Normal, WeatherDifficulty.Hard })
                Assert.That(ButtonFor(basic).interactable, Is.True);
            Assert.That(ButtonFor(WeatherDifficulty.Hell).interactable, Is.False);
            Assert.That(ButtonFor(WeatherDifficulty.Impossible).interactable, Is.False);
            ButtonFor(WeatherDifficulty.Hell).onClick.Invoke();
            Assert.That(GameObject.Find("Difficulty status").GetComponent<Text>().text,
                Does.Contain(UiText.Get("DifficultyNormal")));
            Assert.That(command.Deploy(null, profile, WeatherDifficulty.Hell), Is.False);
            Assert.That(command.Deploy(null, profile, (WeatherDifficulty)99), Is.False);
            Assert.That(command.ActiveEncounter, Is.Null);
            foreach (string role in new[] { "Rifleman (3 max)", "Medic (2 max)", "Scout (4 max)", "Radio Operator (4 max)" })
                Assert.That(GameObject.Find("Add " + role).GetComponent<Button>().interactable, Is.True, role);

            string language = UiText.PreferredLanguage;
            try
            {
                UiText.SetLanguage(UiText.EnglishCode, persist: false);
                AssertAccount(profile, "Hell: clear Hard", "Impossible: clear Hell");
                if (UiText.KoreanAvailable)
                {
                    UiText.SetLanguage(UiText.KoreanCode, persist: false);
                    AssertAccount(profile, "헬: 어려움 클리어", "임파서블: 헬 클리어");
                }
            }
            finally { UiText.SetLanguage(language, persist: false); }

            DeploySolo(WeatherDifficulty.Hard);
            command.ActiveEncounter.Roaming.Stop();
            yield return null;
            var hard = command.ActiveEncounter;
            Assert.That(hard.SquadCombatants.Count, Is.EqualTo(1));
            Assert.That(hard.Difficulty, Is.EqualTo(WeatherDifficulty.Hard));
            Assert.That(hard.Weather.Snapshot.options.difficulty, Is.EqualTo(WeatherDifficulty.Hard));
            var hardSchedule = hard.SurvivalWaves.PreviewCopy();
            hardSchedule.Advance(3000, _ => true);
            var planned = hardSchedule.Planned;
            Assert.That(Map01Probe.ClearDifficultyProbe(hard), Is.True);
            Assert.That(hard.Settlement.newDifficulties, Is.EqualTo(new[] { WeatherDifficulty.Hell }));
            Assert.That(profile.ExactExperience, Is.EqualTo(262.5m));
            Assert.That(profile.Settle(hard.CompletedSurvival), Is.SameAs(hard.Settlement));
            Assert.That(profile.ExactExperience, Is.EqualTo(262.5m));

            yield return SceneManager.LoadSceneAsync("Map01");
            yield return null;
            profile = TraitProfile.Decode(profile.Encode());
            command = BeginFormation(profile);
            Assert.That(ButtonFor(WeatherDifficulty.Hell).interactable, Is.True);
            Assert.That(ButtonFor(WeatherDifficulty.Impossible).interactable, Is.False);
            AssertAccount(profile, null, UiText.Get("DifficultyUnlockImpossible"));
            ButtonFor(WeatherDifficulty.Hell).onClick.Invoke();
            Assert.That(Map01Probe.DeployRosterForProbe(command, profile, 8), Is.True);
            command.ActiveEncounter.Roaming.Stop();
            yield return null;
            var hell = command.ActiveEncounter;
            Assert.That(hell.SquadCombatants.Count, Is.EqualTo(8));
            Assert.That(hell.Weather.Snapshot.options.difficulty, Is.EqualTo(WeatherDifficulty.Hell));
            Assert.That(Map01Probe.ClearDifficultyProbe(hell), Is.True);
            Assert.That(hell.SurvivalWaves.Planned, Is.EqualTo(planned));
            Assert.That(hell.Settlement.newDifficulties, Is.EqualTo(new[] { WeatherDifficulty.Impossible }));
            Assert.That(hell.Settlement.match.difficulty, Is.EqualTo(WeatherDifficulty.Hell));
            Assert.That(profile.ExactExperience, Is.EqualTo(682.5m));
            Assert.That(profile.Settle(hell.CompletedSurvival), Is.SameAs(hell.Settlement));
            Assert.That(profile.MatchHistoryCount, Is.EqualTo(2));
            Assert.That(MatchStatistics.Read(hell.Settlement.match.detailedStatistics).members.Length, Is.EqualTo(8));

            yield return SceneManager.LoadSceneAsync("Map01");
            yield return null;
            profile = TraitProfile.Decode(profile.Encode());
            command = BeginFormation(profile);
            Assert.That(ButtonFor(WeatherDifficulty.Hell).interactable, Is.True);
            Assert.That(ButtonFor(WeatherDifficulty.Impossible).interactable, Is.True);
            AssertAccount(profile, null, null);
            DeploySolo(WeatherDifficulty.Impossible);
            command.ActiveEncounter.Roaming.Stop();
            yield return null;
            Assert.That(command.ActiveEncounter.Difficulty, Is.EqualTo(WeatherDifficulty.Impossible));
            Assert.That(PlayerPrefs.GetString(TraitProfile.SaveKey), Is.EqualTo(regular));
        }

        [UnityTest]
        public IEnumerator NormalOneAndEightMemberSquadsUseTheSameWaveSchedule()
        {
            var profile = new TraitProfile();
            var counts = new WaveGradeCounts[2];
            for (int index = 0; index < counts.Length; index++)
            {
                yield return SceneManager.LoadSceneAsync("Map01");
                yield return null;
                var command = BeginFormation(profile);
                if (index == 0)
                    DeploySolo(WeatherDifficulty.Normal);
                else
                    Assert.That(Map01Probe.DeployRosterForProbe(command, profile, 8), Is.True);
                yield return null;
                Assert.That(command.ActiveEncounter.SquadCombatants.Count, Is.EqualTo(index == 0 ? 1 : 8));
                var waves = command.ActiveEncounter.SurvivalWaves.PreviewCopy();
                waves.Advance(3000, _ => true);
                Assert.That(waves.Wave, Is.EqualTo(10));
                counts[index] = waves.Planned;
            }
            Assert.That(counts[0], Is.EqualTo(counts[1]));
        }

        private static UnitCommand BeginFormation(TraitProfile profile)
        {
            var command = Object.FindFirstObjectByType<UnitCommand>();
            command.ProbeProfile = profile;
            command.GetComponent<FormationPanel>().UseTraitProfile(profile);
            return command;
        }

        private static Button ButtonFor(WeatherDifficulty difficulty) =>
            GameObject.Find("Difficulty " + difficulty).GetComponent<Button>();

        private static void DeploySolo(WeatherDifficulty difficulty)
        {
            ButtonFor(difficulty).onClick.Invoke();
            GameObject.Find("Team Name").GetComponent<InputField>().text = "Solo difficulty";
            Click("Add Rifleman (3 max)");
            Click("Leader 1");
            Click("Start combat");
        }

        private static void AssertAccount(TraitProfile profile, string hellHint, string impossibleHint)
        {
            Click("Formation Account Profile");
            string overview = Map01Probe.AccountText("Account Profile Text");
            Assert.That(overview, Does.Contain(UiText.Get("AccountXp", SurvivalSettlementText.Experience(profile.ExactExperience))));
            Assert.That(overview, Does.Contain(UiText.Get("AccountRecordedMatches", profile.MatchHistoryCount)));
            if (hellHint != null) Assert.That(overview, Does.Contain(hellHint));
            else Assert.That(overview, Does.Not.Contain(UiText.Get("DifficultyUnlockHell")));
            if (impossibleHint != null) Assert.That(overview, Does.Contain(impossibleHint));
            else Assert.That(overview, Does.Not.Contain(UiText.Get("DifficultyUnlockImpossible")));
            Assert.That(Map01Probe.AccountPageFits(), Is.True);
            Click("Account Back");
        }

        private static void Click(string name) => GameObject.Find(name).GetComponent<Button>().onClick.Invoke();
    }
}
