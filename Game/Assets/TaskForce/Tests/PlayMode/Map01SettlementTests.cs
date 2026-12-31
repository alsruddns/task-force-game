using System;
using System.Collections;
using System.IO;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UI;
using Object = UnityEngine.Object;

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
        public IEnumerator FinalizedObjectiveRunCannotBeReopenedThroughAnotherCheckpoint()
        {
            var folder = Path.Combine(Path.GetTempPath(), "tf-objective-settlement-" + Guid.NewGuid().ToString("N"));
            try
            {
                yield return SceneManager.LoadSceneAsync("Map01");
                yield return null;
                var command = UnityEngine.Object.FindFirstObjectByType<UnitCommand>();
                var profile = new TraitProfile();
                command.UseIsolatedSaves(folder);
                command.GetComponent<FormationPanel>().UseTraitProfile(profile);
                Assert.That(Map01Probe.DeployRosterForProbe(command, profile, 1), Is.True);
                yield return null;
                var encounter = command.ActiveEncounter;
                Assert.That(encounter.CaptureCheckpoint(out var alternate), Is.EqualTo(CheckpointStatus.Ok));
                var sites = encounter.SideObjectives.Sites;
                encounter.Evacuation.Advance(sites.Max(site => site.AvailableAt) - encounter.StatisticsTime);
                foreach (var site in sites)
                {
                    Assert.That(Map01Probe.ApproachObjective(command, site), Is.True);
                    Assert.That(command.InteractWithObjective(site), Is.True);
                    Assert.That(site.Completed, Is.True);
                }
                var completedIds = encounter.SideObjectives.Capture();
                Assert.That(command.PlayerSaves.Save(encounter, MatchSaveType.Manual, "Objective settlement"),
                    Is.EqualTo(CheckpointStatus.Ok));

                yield return SceneManager.LoadSceneAsync("Map01");
                yield return null;
                command = UnityEngine.Object.FindFirstObjectByType<UnitCommand>();
                command.UseIsolatedSaves(folder);
                command.GetComponent<FormationPanel>().UseTraitProfile(profile);
                yield return null;
                Click("Match Save Browser");
                if (GameObject.Find("Open Manual Saves").GetComponent<Button>().interactable) Click("Open Manual Saves");
                Click("Continue Slot 0");
                yield return null;
                encounter = command.ActiveEncounter;
                Assert.That(encounter.RunId, Is.EqualTo(alternate.runId));
                Assert.That(encounter.SideObjectives.Capture(), Is.EquivalentTo(completedIds));
                encounter.Evacuation.Advance(3000 - encounter.StatisticsTime);
                Assert.That(command.SquadMembers[0].Navigation.Agent.Warp(encounter.Evacuation.VisibleSite.Value), Is.True);
                Assert.That(encounter.BoardRescue(command.SquadMembers[0]), Is.EqualTo(SkillResult.Applied));
                yield return null;

                var result = encounter.Settlement;
                Assert.That(result.match.completedObjectives, Is.EquivalentTo(new[]
                    { SurvivalObjectiveRules.Research, SurvivalObjectiveRules.Rescue }));
                Assert.That(result.match.Extracted, Is.EqualTo(1));
                Assert.That(SurvivalRewards.Experience(result.mission), Is.EqualTo(70m));
                Assert.That(GameObject.Find("Survival Settlement Details").GetComponent<Text>().text,
                    Does.Contain(UiText.Get("ObjectiveResultStatus", UiText.Get("ObjectiveResearch"), UiText.Get("ObjectiveCompleted"))));
                Assert.That(profile.MatchHistoryCount, Is.EqualTo(1));
                var encoded = profile.Encode();

                Click("Return to Formation");
                yield return null;
                yield return null;
                command = UnityEngine.Object.FindFirstObjectByType<UnitCommand>();
                command.UseIsolatedSaves(folder);
                var restoredProfile = TraitProfile.Decode(encoded);
                Assert.That(restoredProfile, Is.Not.Null);
                command.GetComponent<FormationPanel>().UseTraitProfile(restoredProfile);
                yield return null;
                Click("Match Save Browser");
                if (GameObject.Find("Open Manual Saves").GetComponent<Button>().interactable) Click("Open Manual Saves");
                Assert.That(GameObject.Find("Continue Slot 0").GetComponent<Button>().interactable, Is.False);
                Assert.That(command.PlayerSaves.List(MatchSaveType.Manual, out var slots), Is.EqualTo(CheckpointStatus.Ok));
                Assert.That(command.PlayerSaves.Read(MatchSaveType.Manual, slots.Single().Id, false, restoredProfile, out var closed),
                    Is.EqualTo(CheckpointStatus.Ended));
                Assert.That(command.ResumePlayerCheckpoint(closed, restoredProfile), Is.EqualTo(CheckpointStatus.Ended));

                // A second saved version from before the objectives were recorded cannot start a divergent result.
                Assert.That(alternate.completedObjectives, Is.Empty);
                Assert.That(command.ResumeDiagnostic(alternate, restoredProfile), Is.EqualTo(CheckpointStatus.Ended));
                Assert.That(command.ActiveEncounter, Is.Null);
                Assert.That(command.RestoreAttempted, Is.False);
                Assert.That(restoredProfile.Encode(), Is.EqualTo(encoded));
            }
            finally
            {
                if (Directory.Exists(folder)) Directory.Delete(folder, recursive: true);
            }

            static void Click(string name)
            {
                var button = GameObject.Find(name)?.GetComponent<Button>();
                Assert.That(button, Is.Not.Null, name);
                Assert.That(button.interactable, Is.True, name);
                button.onClick.Invoke();
            }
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
