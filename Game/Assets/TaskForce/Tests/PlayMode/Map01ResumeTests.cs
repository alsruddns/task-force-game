using System;
using System.Collections;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UI;

namespace TaskForce.Rts.Tests
{
    public sealed class Map01ResumeTests
    {
        [UnityTest]
        public IEnumerator ResumesSameRunBeforeFinalWaveAndSettlesOnce() => Check(EvacuationOutcome.All);

        [UnityTest]
        public IEnumerator ResumesAfterFirstBoardingAndKeepsPartialSettlement() => Check(EvacuationOutcome.Partial);

        [UnityTest]
        public IEnumerator ResumesBeforeFinalWaveAndKeepsFailedSettlement() => Check(EvacuationOutcome.Failed);

        private static IEnumerator Check(EvacuationOutcome outcome)
        {
            yield return SceneManager.LoadSceneAsync("Map01");
            yield return null;
            var command = UnityEngine.Object.FindFirstObjectByType<UnitCommand>();
            var profile = new TraitProfile();
            command.ProbeProfile = profile;
            string regular = PlayerPrefs.GetString(TraitProfile.SaveKey);
            GameObject.Find("Use default squad").GetComponent<Button>().onClick.Invoke();
            yield return null;

            var layout = Resources.FindObjectsOfTypeAll<Map01Layout>()[0];
            Assert.That(Map01Probe.PrepareResumeFixture(command, layout, outcome == EvacuationOutcome.Partial), Is.True);
            var before = command.ActiveEncounter;
            Assert.That(before.CaptureCheckpoint(out var saved), Is.EqualTo(CheckpointStatus.Ok));
            Assert.That(saved.CanResume, Is.False);
            string expected = Map01Probe.FinishResumeFixture(before, outcome);
            Assert.That(expected, Is.Not.Null);

            yield return SceneManager.LoadSceneAsync("Map01");
            yield return null;
            command = UnityEngine.Object.FindFirstObjectByType<UnitCommand>();
            profile = new TraitProfile();
            saved.diagnosticResumeVersion = 0;
            Assert.That(command.ResumeDiagnostic(saved, profile), Is.EqualTo(CheckpointStatus.Incompatible));
            saved.diagnosticResumeVersion = 1;
            Assert.That(command.ResumeDiagnostic(saved, profile), Is.EqualTo(CheckpointStatus.Ok));
            var after = command.ActiveEncounter;
            Assert.That(after.CaptureCheckpoint(out var reloaded), Is.EqualTo(CheckpointStatus.Ok));
            Assert.That(Map01Probe.AppliedSnapshotMatches(saved, reloaded), Is.True);
            Assert.That(command.SkippedCheckpointOrders, Is.Empty);
            Assert.That(Map01Probe.FinishResumeFixture(after, outcome), Is.EqualTo(expected));
            Assert.That(profile.Settle(after.Settlement.match), Is.SameAs(after.Settlement));
            Assert.That(profile.MatchHistoryCount, Is.EqualTo(1));
            Assert.That(PlayerPrefs.GetString(TraitProfile.SaveKey), Is.EqualTo(regular));
        }

        [UnityTest]
        public IEnumerator QueuedSelfAidFollowsMovementAndPaysOnce()
        {
            yield return SceneManager.LoadSceneAsync("Map01");
            yield return null;
            var command = UnityEngine.Object.FindFirstObjectByType<UnitCommand>();
            GameObject.Find("Use default squad").GetComponent<Button>().onClick.Invoke();
            yield return null;
            var encounter = command.ActiveEncounter;
            var actor = encounter.SquadCombatants[0];
            var unit = actor.InstallationOwner;
            command.GetComponent<UnitSelection>().SelectSingle(unit, false);
            Assert.That(actor.InvestSkill(GrowthSkill.Training, 0), Is.EqualTo(InvestmentResult.Applied));
            actor.ReceiveDirectHealthDamage(70);
            command.QueueSelectedMove(unit.transform.position + Vector3.right * 10);
            Assert.That(command.UseSkill(unit, SkillCatalog.SelfAid, default, true), Is.EqualTo(SkillResult.Moving));
            Assert.That(encounter.CaptureCheckpoint(out var saved), Is.EqualTo(CheckpointStatus.Ok));
            var row = saved.squad.members[0];
            Assert.That(row.deferred[0].stage, Is.EqualTo(1));
            Assert.That(row.deferred[1].skill, Is.EqualTo("self-aid"));

            yield return SceneManager.LoadSceneAsync("Map01");
            yield return null;
            command = UnityEngine.Object.FindFirstObjectByType<UnitCommand>();
            Assert.That(command.ResumeDiagnostic(saved, new TraitProfile()), Is.EqualTo(CheckpointStatus.Ok));
            var after = command.ActiveEncounter;
            actor = after.SquadCombatants[0];
            unit = actor.InstallationOwner;
            Assert.That(actor.Energy, Is.EqualTo(row.energy));
            Assert.That(unit.Navigation.HasDestination, Is.True);
            double timeout = Time.realtimeSinceStartupAsDouble + 5;
            while (unit.SkillOrders.Pending != 0 && Time.realtimeSinceStartupAsDouble < timeout) yield return null;
            Assert.That(unit.SkillOrders.Pending, Is.Zero);
            Assert.That(unit.SkillOrders.Result, Is.EqualTo(SkillResult.Applied));
            Assert.That(actor.Energy, Is.InRange(row.energy - 20, row.energy - 18));
            var snapshot = MatchStatistics.Read(after.Statistics.Capture(after.StatisticsTime));
            Assert.That(snapshot.members[0].skills.Find(entry => entry.id == "self-aid").count, Is.EqualTo(1));
        }

        [UnityTest]
        public IEnumerator CancelsMissingSupplyWithoutDroppingLaterMove()
        {
            yield return SceneManager.LoadSceneAsync("Map01");
            yield return null;
            var command = UnityEngine.Object.FindFirstObjectByType<UnitCommand>();
            GameObject.Find("Use default squad").GetComponent<Button>().onClick.Invoke();
            yield return null;
            var encounter = command.ActiveEncounter;
            Assert.That(encounter.CaptureCheckpoint(out var saved), Is.EqualTo(CheckpointStatus.Ok));
            var row = saved.squad.members[0];
            row.deferred = new[]
            {
                new PendingSquadAction { kind = "world", targetWorld = Guid.NewGuid().ToString("N"), point = row.position },
                new PendingSquadAction { kind = "move", point = row.position + Vector3.right * 25 }
            };

            yield return SceneManager.LoadSceneAsync("Map01");
            yield return null;
            command = UnityEngine.Object.FindFirstObjectByType<UnitCommand>();
            Assert.That(command.ResumeDiagnostic(saved, new TraitProfile()), Is.EqualTo(CheckpointStatus.Ok));
            var unit = command.ActiveEncounter.SquadCombatants[0].InstallationOwner;
            Assert.That(command.SkippedCheckpointOrders.Count, Is.EqualTo(1));
            Assert.That(unit.SkillOrders.LastFailure, Is.EqualTo(SkillResult.InvalidTarget));
            Assert.That(unit.SkillOrders.Pending, Is.EqualTo(1));
            yield return null;
            Assert.That(unit.Navigation.HasDestination, Is.True);
        }
    }
}
