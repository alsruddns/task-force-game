using System.Collections;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UI;

namespace TaskForce.Rts.Tests
{
    public sealed class Map01SettlementTests
    {
        [UnityTest]
        public IEnumerator ActualEndSettlesOnlyInjectedProfileAndFormationHistoryIsReadOnly()
        {
            yield return SceneManager.LoadSceneAsync("Map01");
            yield return null;
            var profile = new TraitProfile(11);
            string regular = PlayerPrefs.GetString(TraitProfile.SaveKey);
            var command = Object.FindFirstObjectByType<UnitCommand>();
            command.ProbeProfile = profile;
            GameObject.Find("Use default squad").GetComponent<Button>().onClick.Invoke();
            yield return null;
            var encounter = command.ActiveEncounter;
            encounter.Evacuation.Advance(3000 - encounter.Evacuation.Elapsed);
            var unit = Object.FindFirstObjectByType<UnitSelection>().Units[0];
            Assert.That(unit.Navigation.Agent.Warp(encounter.Evacuation.VisibleSite.Value), Is.True);
            Assert.That(encounter.BoardRescue(unit), Is.EqualTo(SkillResult.Applied));
            encounter.Evacuation.Advance(3300 - encounter.Evacuation.Elapsed);
            yield return null;
            var record = encounter.Settlement;
            Assert.That(record.match.outcome, Is.EqualTo(EvacuationOutcome.Partial));
            Assert.That(record.match.difficulty, Is.EqualTo(WeatherDifficulty.Normal));
            Assert.That(record.match.Extracted, Is.EqualTo(1));
            Assert.That(profile.ExactExperience, Is.EqualTo(181m));
            encounter.ResolveMapEvacuation();
            Assert.That(profile.MatchHistoryCount, Is.EqualTo(1));
            yield return null;
            Assert.That(GameObject.Find("Survival Settlement Details").GetComponent<Text>().text,
                Does.Contain(SurvivalSettlementText.Experience(170m)));

            GameObject.Find("Return to Formation").GetComponent<Button>().onClick.Invoke();
            yield return null;
            yield return null;
            var formation = Object.FindFirstObjectByType<FormationPanel>();
            formation.UseTraitProfile(TraitProfile.Decode(profile.Encode()));
            GameObject.Find("Open Match History").GetComponent<Button>().onClick.Invoke();
            Assert.That(GameObject.Find("Match History"), Is.Not.Null);
            Assert.That(profile.ExactExperience, Is.EqualTo(181m));
            Assert.That(PlayerPrefs.GetString(TraitProfile.SaveKey), Is.EqualTo(regular));
        }

        [UnityTest]
        public IEnumerator OrdinaryEditorDeploymentDoesNotSettle()
        {
            yield return SceneManager.LoadSceneAsync("Map01");
            yield return null;
            string regular = PlayerPrefs.GetString(TraitProfile.SaveKey);
            GameObject.Find("Use default squad").GetComponent<Button>().onClick.Invoke();
            yield return null;
            var encounter = Object.FindFirstObjectByType<UnitCommand>().ActiveEncounter;
            encounter.Evacuation.Advance(3300);
            yield return null;
            Assert.That(encounter.CompletedSurvival.outcome, Is.EqualTo(EvacuationOutcome.Failed));
            Assert.That(encounter.Settlement, Is.Null);
            Assert.That(PlayerPrefs.GetString(TraitProfile.SaveKey), Is.EqualTo(regular));
        }
    }
}
