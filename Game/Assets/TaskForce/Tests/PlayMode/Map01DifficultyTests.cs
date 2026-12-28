using System.Collections;
using System.Reflection;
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

            SelectAndDeploy(WeatherDifficulty.Hard, solo: true);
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
            SelectAndDeploy(WeatherDifficulty.Hell, solo: false);
            yield return null;
            var hell = command.ActiveEncounter;
            Assert.That(hell.SquadCombatants.Count, Is.EqualTo(4));
            Assert.That(hell.Weather.Snapshot.options.difficulty, Is.EqualTo(WeatherDifficulty.Hell));
            Assert.That(Map01Probe.ClearDifficultyProbe(hell), Is.True);
            Assert.That(hell.SurvivalWaves.Planned, Is.EqualTo(planned));
            Assert.That(hell.Settlement.newDifficulties, Is.EqualTo(new[] { WeatherDifficulty.Impossible }));
            Assert.That(hell.Settlement.match.difficulty, Is.EqualTo(WeatherDifficulty.Hell));
            Assert.That(profile.ExactExperience, Is.EqualTo(622.5m));
            Assert.That(profile.MatchHistoryCount, Is.EqualTo(2));
            Assert.That(MatchStatistics.Read(hell.Settlement.match.detailedStatistics).members.Length, Is.EqualTo(4));

            yield return SceneManager.LoadSceneAsync("Map01");
            yield return null;
            profile = TraitProfile.Decode(profile.Encode());
            command = BeginFormation(profile);
            Assert.That(ButtonFor(WeatherDifficulty.Hell).interactable, Is.True);
            Assert.That(ButtonFor(WeatherDifficulty.Impossible).interactable, Is.True);
            SelectAndDeploy(WeatherDifficulty.Impossible, solo: true);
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
                    SelectAndDeploy(WeatherDifficulty.Normal, solo: true);
                else
                    DeployEightMemberFixture(command);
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

        private static void DeployEightMemberFixture(UnitCommand command)
        {
            // The shipped preview scene exposes four deployment slots. Extend only this test scene.
            var selection = command.GetComponent<UnitSelection>();
            var id = typeof(SquadUnit).GetField("unitId", BindingFlags.Instance | BindingFlags.NonPublic);
            Assert.That(id, Is.Not.Null);
            for (int index = 0; index < 4; index++)
            {
                var original = selection.Units[index];
                var copy = Object.Instantiate(original, original.transform.position + Vector3.right * 2,
                    original.transform.rotation, original.transform.parent);
                id.SetValue(copy, $"difficulty-fixture-{index}");
                selection.Register(copy);
            }
            command.GetComponent<FormationPanel>().CloseDeploymentPanel();
            Assert.That(command.Deploy(null, command.ProbeProfile), Is.True);
        }

        private static Button ButtonFor(WeatherDifficulty difficulty) =>
            GameObject.Find("Difficulty " + difficulty).GetComponent<Button>();

        private static void SelectAndDeploy(WeatherDifficulty difficulty, bool solo)
        {
            ButtonFor(difficulty).onClick.Invoke();
            if (solo)
            {
                GameObject.Find("Team Name").GetComponent<InputField>().text = "Solo difficulty";
                Click("Add Rifleman (3 max)");
                Click("Leader 1");
            }
            else
            {
                foreach (string role in new[] { "Rifleman (3 max)", "Medic (2 max)", "Scout (4 max)", "Engineer (4 max)" })
                    Click("Add " + role);
                GameObject.Find("Team Name").GetComponent<InputField>().text = "Full difficulty";
                Click("Leader 1");
            }
            Click("Start combat");
        }

        private static void Click(string name) => GameObject.Find(name).GetComponent<Button>().onClick.Invoke();
    }
}
