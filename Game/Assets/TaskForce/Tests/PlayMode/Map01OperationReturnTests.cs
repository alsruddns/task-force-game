using System.Collections;
using System.IO;
using System.Linq;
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

        [UnityTest]
        public IEnumerator SoloMixedNameSurvivesContinueAndFitsReturnCard() => VerifyNamedRoster(1);

        [UnityTest]
        public IEnumerator DuplicateMixedNamesKeepSeparateCardsAfterContinue() => VerifyNamedRoster(8);

        private static IEnumerator VerifyNamedRoster(int count)
        {
            string language = UiText.PreferredLanguage;
            string folder = Path.Combine(Path.GetTempPath(), "TaskForce-25B-" + System.Guid.NewGuid().ToString("N"));
            string mixedName = new string('W', 22) + "가나";
            try
            {
                UiText.SetLanguage(UiText.EnglishCode, persist: false);
                yield return SceneManager.LoadSceneAsync("Map01");
                yield return null;
                var command = Object.FindFirstObjectByType<UnitCommand>();
                var profile = new TraitProfile();
                command.UseIsolatedSaves(folder);
                Assert.That(Map01Probe.PrepareRosterProbe(command, profile, count), Is.True);
                int renamed = count == 1 ? 1 : 2;
                for (int i = 0; i < renamed; i++)
                {
                    var input = GameObject.Find("Member name " + (i + 1)).GetComponent<InputField>();
                    Assert.That(mixedName.Length, Is.EqualTo(input.characterLimit));
                    input.text = mixedName;
                    input.onEndEdit.Invoke(mixedName);
                    Assert.That(input.text, Is.EqualTo(mixedName));
                }
                Click("Start combat");
                var roaming = command.ActiveEncounter.Roaming;
                for (int slot = 0; slot < roaming.Planned && roaming.Skipped < roaming.Planned; slot++)
                    roaming.Advance(.00001, _ => RoamingBlock.Terrain);
                Assert.That(roaming.Skipped, Is.EqualTo(roaming.Planned));
                string[] ids = command.SquadMembers.Select(unit => unit.UnitId).ToArray();
                Assert.That(ids.Distinct().Count(), Is.EqualTo(count));
                yield return null;
                yield return null;
                Click("Pause Match");
                Click("Save and End Match Session");
                Click("Confirm Match Save");
                yield return null;
                yield return null;
                command = Object.FindFirstObjectByType<UnitCommand>();
                command.UseIsolatedSaves(folder);
                command.GetComponent<FormationPanel>().UseTraitProfile(profile);
                yield return null;
                Click("Match Save Browser");
                if (GameObject.Find("Open Manual Saves").GetComponent<Button>().interactable) Click("Open Manual Saves");
                Click("Continue Slot 0");
                yield return null;
                yield return null;

                var selection = command.GetComponent<UnitSelection>();
                Assert.That(command.SquadMembers.Select(unit => unit.UnitId), Is.EqualTo(ids));
                for (int i = 0; i < renamed; i++)
                {
                    Assert.That(command.SquadMembers[i].name, Is.EqualTo(mixedName));
                    selection.SelectSingle(command.SquadMembers[i], false);
                    Assert.That(selection.Selected.Single().UnitId, Is.EqualTo(ids[i]));
                }
                Assert.That(Map01Probe.FinishReturnRecordFixture(command), Is.True);
                yield return null;
                yield return null;
                var match = command.ActiveEncounter.Settlement.match;
                Assert.That(match.members.Take(renamed).Select(member => member.name), Is.All.EqualTo(mixedName));
                Assert.That(match.members.Select(member => member.unitId), Is.EqualTo(ids));
                VerifyCards("Open Result Statistics", ids, renamed, mixedName);
                if (UiText.KoreanAvailable)
                {
                    UiText.SetLanguage(UiText.KoreanCode, persist: false);
                    VerifyCards("Open Result Statistics", ids, renamed, mixedName);
                }

                var restored = TraitProfile.Decode(profile.Encode());
                Click("Return to Formation");
                yield return null;
                yield return null;
                Object.FindFirstObjectByType<FormationPanel>().UseTraitProfile(restored);
                Click("Open Match History");
                VerifyCards("Open History Statistics", ids, renamed, mixedName);
            }
            finally
            {
                UiText.SetLanguage(language, persist: false);
                if (Directory.Exists(folder))
                {
                    foreach (var category in Directory.GetDirectories(folder))
                    {
                        foreach (var file in Directory.GetFiles(category)) File.Delete(file);
                        Directory.Delete(category);
                    }
                    Directory.Delete(folder);
                }
            }
        }

        private static void VerifyCards(string button, string[] ids, int renamed, string mixedName)
        {
            Click(button);
            Click("Statistics Next");
            Click("Toggle Operation Return Card");
            for (int i = 0; i < renamed; i++)
            {
                if (i > 0) Click("Statistics Next");
                var heading = GameObject.Find("Statistics Heading").GetComponent<Text>();
                Assert.That(heading.text, Does.Contain(mixedName));
                if (UiText.KoreanAvailable)
                    Assert.That(heading.font.HasCharacter('가') && heading.font.HasCharacter('나'), Is.True, "Mixed-name glyphs");
                var bounds = heading.rectTransform.rect.size;
                var settings = heading.GetGenerationSettings(bounds);
                var generator = new TextGenerator();
                Assert.That(generator.Populate(heading.text, settings), Is.True);
                Assert.That(generator.characterCountVisible, Is.GreaterThanOrEqualTo(heading.text.Length));
                Assert.That(generator.lines.Sum(line => line.height), Is.LessThanOrEqualTo(bounds.y * settings.scaleFactor + 1));
                Assert.That(Map01Probe.ReturnRecordBody, Does.Contain(ids[i]));
                var card = GameObject.Find("Statistics Card").GetComponent<RectTransform>();
                var scaler = card.GetComponentInParent<CanvasScaler>();
                foreach (var screen in new[] { new Vector2(960, 720), new Vector2(1920, 1080), new Vector2(2560, 1440) })
                {
                    var reference = scaler.referenceResolution;
                    float scale = GameDisplayOptions.CanvasFactor(120, screen, reference, scaler.matchWidthOrHeight, card.rect.size) *
                        Mathf.Pow(screen.x / reference.x, 1 - scaler.matchWidthOrHeight) *
                        Mathf.Pow(screen.y / reference.y, scaler.matchWidthOrHeight);
                    Assert.That(card.rect.width * scale, Is.LessThanOrEqualTo(screen.x));
                    Assert.That(card.rect.height * scale, Is.LessThanOrEqualTo(screen.y));
                }
            }
            Click("Statistics Close");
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
