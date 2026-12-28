using System.Collections;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UI;

namespace TaskForce.Rts.Tests
{
    public sealed class Map01MatchStatisticsTests
    {
        [UnityTest]
        public IEnumerator MatchEndsWithActualDamageRecoveryAndDetachedHistory()
        {
            yield return SceneManager.LoadSceneAsync("Map01");
            yield return null;
            var command = Object.FindFirstObjectByType<UnitCommand>();
            string regular = PlayerPrefs.GetString(TraitProfile.SaveKey);
            var scratch = new TraitProfile();
            command.ProbeProfile = scratch;
            GameObject.Find("Use default squad").GetComponent<Button>().onClick.Invoke();
            yield return null;
            var encounter = command.ActiveEncounter;
            Assert.That(Map01Probe.ExerciseMatchStatistics(encounter), Is.True);
            encounter.Evacuation.Advance(3300 - encounter.Evacuation.Elapsed);
            yield return null;
            var entry = encounter.Settlement;
            Assert.That(entry, Is.Not.Null);
            Assert.That(Map01Probe.VerifyMatchStatistics(entry.match), Is.True);
            encounter.ResolveMapEvacuation();
            Assert.That(scratch.MatchHistoryCount, Is.EqualTo(1));
            var restored = TraitProfile.Decode(scratch.Encode()).MatchFromNewest(0);
            Assert.That(restored.match.detailedStatistics, Is.EqualTo(entry.match.detailedStatistics));
            yield return null;
            GameObject.Find("Open Result Statistics").GetComponent<Button>().onClick.Invoke();
            Assert.That(GameObject.Find("Statistics Text").GetComponent<Text>().text, Does.Contain("LV4"));
            GameObject.Find("Statistics Next").GetComponent<Button>().onClick.Invoke();
            Assert.That(GameObject.Find("Statistics Heading").GetComponent<Text>().text, Does.Contain("#1"));
            GameObject.Find("Statistics Close").GetComponent<Button>().onClick.Invoke();
            GameObject.Find("Return to Formation").GetComponent<Button>().onClick.Invoke();
            yield return null;
            yield return null;
            Object.FindFirstObjectByType<FormationPanel>().UseTraitProfile(TraitProfile.Decode(scratch.Encode()));
            GameObject.Find("Open Match History").GetComponent<Button>().onClick.Invoke();
            GameObject.Find("Open History Statistics").GetComponent<Button>().onClick.Invoke();
            Assert.That(GameObject.Find("Statistics Text").GetComponent<Text>().text, Does.Contain("LV3"));
            Assert.That(PlayerPrefs.GetString(TraitProfile.SaveKey), Is.EqualTo(regular));
        }
    }
}
