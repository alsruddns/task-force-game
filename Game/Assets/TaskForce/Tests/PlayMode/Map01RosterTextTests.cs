using System.Collections;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UI;

namespace TaskForce.Rts.Tests
{
    public sealed class Map01RosterTextTests
    {
        [UnityTest]
        public IEnumerator RosterReflectsGroupCountsNamesAndLocalizedStateAfterBeingHidden()
        {
            string originalLanguage = UiText.PreferredLanguage;
            try
            {
                UiText.SetLanguage(UiText.EnglishCode, persist: false);
                yield return SceneManager.LoadSceneAsync("Map01");
                yield return null;
                var command = Object.FindFirstObjectByType<UnitCommand>();
                if (!command.Display.Shows(HudDisplay.Roster)) command.Display.Toggle(HudDisplay.Roster);
                Assert.That(Map01Probe.DeployRosterForProbe(command, new TraitProfile(), 8), Is.True);
                command.ActiveEncounter.Roaming.Stop();
                yield return null;
                yield return null;

                var hud = Object.FindFirstObjectByType<PrototypeHud>();
                var selection = command.GetComponent<UnitSelection>();
                var member = command.SquadMembers[0];
                var label = FindLabel("Select group 0");
                var card = GameObject.Find("Select member 1");
                var name = card.transform.Find("Label").GetComponent<Text>();
                var state = card.transform.Find("Member status").GetComponent<Text>();

                Assert.That(label.text, Is.EqualTo("0"));
                Assert.That(state.text, Is.EqualTo(member.DeploymentMember.RoleLabel));
                selection.SelectSquad();
                selection.SetGroup(9);
                hud.RefreshRosterStrip();
                Assert.That(label.text, Is.EqualTo("0:8"));

                GameObject.Find("Toggle squad roster").GetComponent<Button>().onClick.Invoke();
                Assert.That(card.activeInHierarchy, Is.False);
                selection.SelectSingle(member, false);
                selection.SetGroup(9);
                member.name = "Roster QA";
                member.IsLeader = true;
                member.HasExtracted = true;
                hud.RefreshRosterStrip();
                Assert.That(label.text, Is.EqualTo("0:1"));

                GameObject.Find("Toggle squad roster").GetComponent<Button>().onClick.Invoke();
                Assert.That(card.activeInHierarchy, Is.True);
                Assert.That(name.text, Is.EqualTo("\u2605 Roster QA"));
                Assert.That(state.text, Is.EqualTo(UiText.English("RosterExtracted")));

                UiText.SetLanguage(UiText.KoreanCode, persist: false);
                hud.RefreshRosterStrip();
                Assert.That(state.text, Is.EqualTo(UiText.Get("RosterExtracted")));
                if (UiText.IsKorean) Assert.That(state.text, Is.Not.EqualTo(UiText.English("RosterExtracted")));

                member.HasExtracted = false;
                member.IsLeader = false;
                hud.RefreshRosterStrip();
                Assert.That(state.text, Is.EqualTo(UiText.Role(member.DeploymentMember.RoleId, member.DeploymentMember.RoleLabel)));
                Assert.That(name.text, Is.EqualTo("Roster QA"));
            }
            finally { UiText.SetLanguage(originalLanguage, persist: false); }
        }

        private static Text FindLabel(string control) =>
            GameObject.Find(control).transform.Find("Label").GetComponent<Text>();
    }
}
