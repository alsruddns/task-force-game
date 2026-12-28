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
                AssertSingleLine(state, UiText.English("RadioOperator"));
                selection.SelectSquad();
                selection.SetGroup(9);
                hud.RefreshRosterStrip();
                Assert.That(label.text, Is.EqualTo("0:8"));
                var selected = GameObject.Find("Selected").GetComponent<Text>();
                Assert.That(selected.text, Is.EqualTo("8/8 · Floor 1"));
                AssertSingleLine(selected, selected.text);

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
                Assert.That(selected.text, Is.EqualTo(UiText.Get("SelectionFloor", 1, 8, 1)));
                AssertSingleLine(state, UiText.Get("RadioOperator"));

                member.HasExtracted = false;
                member.IsLeader = false;
                hud.RefreshRosterStrip();
                Assert.That(state.text, Is.EqualTo(UiText.Role(member.DeploymentMember.RoleId, member.DeploymentMember.RoleLabel)));
                Assert.That(name.text, Is.EqualTo("Roster QA"));
            }
            finally { UiText.SetLanguage(originalLanguage, persist: false); }
        }

        [UnityTest]
        public IEnumerator FormationAddRoleCaptionsShowTheFullLimitOnASecondLine()
        {
            string originalLanguage = UiText.PreferredLanguage;
            try
            {
                UiText.SetLanguage(UiText.EnglishCode, persist: false);
                yield return SceneManager.LoadSceneAsync("Map01");
                yield return null;
                AssertCaption("Add Radio Operator\nMax 2");
                if (UiText.KoreanAvailable)
                {
                    UiText.SetLanguage(UiText.KoreanCode, persist: false);
                    yield return null;
                    AssertCaption("통신병 추가\n최대 2명");
                }
            }
            finally { UiText.SetLanguage(originalLanguage, persist: false); }

            static void AssertCaption(string expected)
            {
                var caption = FindLabel("Add Radio Operator (4 max)");
                Assert.That(caption.text, Is.EqualTo(expected));
                var generator = new TextGenerator();
                Assert.That(generator.Populate(caption.text, caption.GetGenerationSettings(caption.rectTransform.rect.size)), Is.True);
                Assert.That(generator.lineCount, Is.EqualTo(2));
                Assert.That(generator.characterCountVisible, Is.GreaterThanOrEqualTo(expected.Length - 1));
            }
        }

        private static Text FindLabel(string control) =>
            GameObject.Find(control).transform.Find("Label").GetComponent<Text>();

        private static void AssertSingleLine(Text label, string expected)
        {
            var generator = new TextGenerator();
            Assert.That(generator.Populate(expected, label.GetGenerationSettings(label.rectTransform.rect.size)), Is.True);
            Assert.That(generator.lineCount, Is.EqualTo(1));
            Assert.That(generator.characterCountVisible, Is.GreaterThanOrEqualTo(expected.Length));
        }
    }
}
