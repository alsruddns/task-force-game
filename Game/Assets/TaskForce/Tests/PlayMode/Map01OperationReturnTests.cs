using System.Collections;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UI;

namespace TaskForce.Rts.Tests
{
    public sealed class Map01OperationReturnTests
    {
        [UnityTest]
        public IEnumerator EightMembersHaveIndependentCardsInLiveResultAndDecodedHistory()
        {
            yield return SceneManager.LoadSceneAsync("Map01");
            yield return null;
            var command = Object.FindFirstObjectByType<UnitCommand>();
            string regular = PlayerPrefs.GetString(TraitProfile.SaveKey);
            var profile = new TraitProfile();
            Assert.That(Map01Probe.DeployRosterForProbe(command, profile, 8), Is.True);
            yield return null;
            var encounter = command.ActiveEncounter;
            Assert.That(Map01Probe.FinishReturnRecordFixture(command), Is.True);
            yield return null;
            var entry = encounter.Settlement;
            Assert.That(entry?.match.outcome, Is.EqualTo(EvacuationOutcome.Partial));
            Assert.That(entry.match.members.Length, Is.EqualTo(8));
            encounter.ResolveMapEvacuation();
            Assert.That(profile.MatchHistoryCount, Is.EqualTo(1));
            string profileBeforeReview = profile.Encode();
            yield return null;
            Click("Open Result Statistics");
            Assert.That(GameObject.Find("Toggle Operation Return Card"), Is.Null, "The team page retains aggregate statistics.");
            Click("Statistics Next");
            string detail = Map01Probe.ReturnRecordBody;
            Click("Toggle Operation Return Card");
            string first = Map01Probe.ReturnRecordBody;
            Assert.That(first, Does.Contain(UiText.Get("ReturnCardExtracted")));
            Assert.That(first, Does.Contain(UiText.Get("ReturnCardSurvival", "50:00")));
            Assert.That(first, Does.Contain(entry.match.members[0].unitId));
            Click("Toggle Operation Return Card");
            Assert.That(Map01Probe.ReturnRecordBody, Is.EqualTo(detail));
            Click("Toggle Operation Return Card");
            for (int index = 1; index < entry.match.members.Length; index++)
            {
                Click("Statistics Next");
                Assert.That(Map01Probe.ReturnRecordBody, Does.Contain(entry.match.members[index].unitId)
                    .And.Contain(UiText.Get("ReturnCardMissing")));
            }
            Assert.That(GameObject.Find("Statistics Next").GetComponent<Button>().interactable, Is.False);
            Click("Statistics Close");
            Click("Return to Formation");
            yield return null;
            yield return null;
            var decoded = TraitProfile.Decode(profileBeforeReview);
            Object.FindFirstObjectByType<FormationPanel>().UseTraitProfile(decoded);
            Click("Open Match History");
            Click("Open History Statistics");
            Click("Statistics Next");
            Click("Toggle Operation Return Card");
            Assert.That(Map01Probe.ReturnRecordBody, Is.EqualTo(first));
            Assert.That(decoded.Encode(), Is.EqualTo(profileBeforeReview));
            Assert.That(PlayerPrefs.GetString(TraitProfile.SaveKey), Is.EqualTo(regular));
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
