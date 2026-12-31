using System.Collections;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UI;

namespace TaskForce.Rts.Tests
{
    public sealed class Map01EvacuationTests
    {
        private static IEnumerator Deploy()
        {
            yield return SceneManager.LoadSceneAsync("Map01");
            yield return null;
            GameObject.Find("Use default squad").GetComponent<Button>().onClick.Invoke();
            yield return null;
        }

        [UnityTest]
        public IEnumerator RescueMarkerQueuesApproachAndBoardsOnlySelectedMember()
        {
            yield return Deploy();
            var command = Object.FindFirstObjectByType<UnitCommand>();
            var selection = Object.FindFirstObjectByType<UnitSelection>();
            var encounter = command.ActiveEncounter;
            var run = encounter.Evacuation;
            Assert.That(run, Is.Not.Null);
            run.Advance(2700 - run.Elapsed);
            Assert.That(run.VisibleSite, Is.Not.Null);
            Vector3 boat = run.VisibleSite.Value;
            var first = selection.Units[0];
            var other = selection.Units[1];
            selection.SelectSingle(first, false);
            var input = command.GetComponent<RtsInputController>();
            var camera = Object.FindFirstObjectByType<RtsCameraController>();
            camera.FocusMapPoint(boat);
            Vector2 marker = camera.ViewCamera.WorldToScreenPoint(boat + Vector3.up);
            input.IssueWorldMove(marker);
            Assert.That(first.SkillOrders.Pending, Is.Zero);
            Assert.That(first.HasExtracted, Is.False);
            yield return null;
            Assert.That(GameObject.Find("Locate Rescue Site"), Is.Not.Null);

            run.Advance(3000 - run.Elapsed);
            Assert.That(MapRoute.TryGround(MapRoute.Flat(boat) + Vector2.right * 8, out var nearby), Is.True);
            Assert.That(first.Navigation.Agent.Warp(nearby), Is.True);
            input.IssueWorldMove(marker);
            Assert.That(first.SkillOrders.Result, Is.EqualTo(SkillResult.Moving));
            Assert.That(command.CancelSelectedSkills(), Is.True);
            Assert.That(first.HasExtracted, Is.False);
            input.IssueWorldMove(marker);
            double end = Time.realtimeSinceStartupAsDouble + 4;
            while (!first.HasExtracted && Time.realtimeSinceStartupAsDouble < end) yield return null;
            Assert.That(first.HasExtracted, Is.True, "Right-click should finish boarding after navigation.");
            Assert.That(first.gameObject.activeSelf, Is.False);
            Assert.That(selection.Selected, Is.Empty);
            Assert.That(other.HasExtracted, Is.False);
            Assert.That(encounter.BoardRescue(first), Is.EqualTo(SkillResult.Blocked));
            Assert.That(run.Result, Is.Null);
            var evacuated = first.GetComponent<Combatant>();
            double health = evacuated.CurrentHealth;
            evacuated.Damage(99);
            Assert.That(evacuated.CurrentHealth, Is.EqualTo(health));

            var enemies = encounter.Actors.FindAll(actor => actor.Enemy && actor.Alive);
            run.Advance(3300 - run.Elapsed);
            yield return null;
            Assert.That(run.Result.Outcome, Is.EqualTo(EvacuationOutcome.Partial));
            Assert.That(run.Result.Missing, Is.EqualTo(selection.Units.Count - 1));
            Assert.That(command.AcceptsWorldInput, Is.False);
            double waveTime = encounter.SurvivalWaves.Snapshot.elapsed;
            if (enemies.Count > 0)
            {
                var enemy = enemies[0];
                double enemyHealth = enemy.CurrentHealth;
                enemy.Damage(int.MaxValue);
                Assert.That(enemy.CurrentHealth, Is.EqualTo(enemyHealth));
            }
            yield return null;
            Assert.That(encounter.SurvivalWaves.Snapshot.elapsed, Is.EqualTo(waveTime));
            Assert.That(GameObject.Find("Evacuation Result Roster"), Is.Not.Null);
        }

        [UnityTest]
        public IEnumerator IncomingRescueAllowsOrdinaryApproachAcrossMixedRosterContinue()
        {
            var profile = new TraitProfile();
            float previousScale = Time.timeScale;
            try
            {
                yield return SceneManager.LoadSceneAsync("Map01");
                yield return null;
                var command = Object.FindFirstObjectByType<UnitCommand>();
                var roles = Enumerable.Repeat(ClassSkills.Rifleman, 8).ToArray();
                roles[0] = DevelopmentRoleCatalog.LogisticsRoleId;
                Assert.That(command.DeployIsolatedRoleRoster(roles, 1, profile), Is.True);
                yield return null;

                var encounter = command.ActiveEncounter;
                var run = encounter.Evacuation;
                var objective = encounter.SideObjectives.Sites.Single(site => site.Id == SurvivalObjectiveRules.Research);
                run.Advance(objective.AvailableAt - run.Elapsed);
                Assert.That(Map01Probe.ApproachObjective(command, objective), Is.True);
                Assert.That(command.InteractWithObjective(objective), Is.True);
                run.Advance(2699 - run.Elapsed);
                Assert.That(run.VisibleSite, Is.Null);
                run.Advance(1);
                Assert.That(run.Phase, Is.EqualTo(EvacuationPhase.Incoming));
                Assert.That(run.CanBoard, Is.False);

                var unit = command.SquadMembers[0];
                string[] memberIds = command.SquadMembers.Select(member => member.UnitId).ToArray();
                Vector3 boat = run.VisibleSite.Value;
                Assert.That(MapRoute.TryGround(MapRoute.Flat(boat) + Vector2.right * 8, out var nearby), Is.True);
                Assert.That(unit.Navigation.Agent.Warp(nearby), Is.True);
                var input = command.GetComponent<RtsInputController>();
                command.GetComponent<UnitSelection>().SelectSingle(unit, false);
                input.CameraController.FocusMapPoint(boat);
                input.IssueWorldMove(input.CameraController.ViewCamera.WorldToScreenPoint(boat));
                Assert.That(unit.Navigation.HasDestination, Is.True, "Right-clicking the incoming zone should move the unit.");
                Assert.That(unit.SkillOrders.Pending, Is.Zero);
                Assert.That(unit.HasExtracted, Is.False);

                run.Advance(2999 - run.Elapsed);
                Time.timeScale = 0;
                Assert.That(encounter.CaptureCheckpoint(out var saved, isolatedRoster: true), Is.EqualTo(CheckpointStatus.Ok));
                var payload = JsonUtility.ToJson(saved);
                yield return SceneManager.LoadSceneAsync("Map01");
                yield return null;
                command = Object.FindFirstObjectByType<UnitCommand>();
                Assert.That(command.ResumeIsolatedRoleRoster(MapMatchCheckpoint.DecodePayload(payload), profile), Is.EqualTo(CheckpointStatus.Ok));
                encounter = command.ActiveEncounter;
                run = encounter.Evacuation;
                unit = command.SquadMembers[0];
                Assert.That(command.SquadMembers.Select(member => member.UnitId), Is.EqualTo(memberIds));
                Assert.That(run.Elapsed, Is.EqualTo(2999));
                Assert.That(run.VisibleSite, Is.EqualTo(boat));
                Assert.That(unit.Navigation.HasDestination, Is.True);
                Assert.That(encounter.SideObjectives.Completed(SurvivalObjectiveRules.Research), Is.True);

                Time.timeScale = previousScale;
                yield return null;
                run.Advance(3000 - run.Elapsed);
                Assert.That(unit.Navigation.Agent.Warp(boat), Is.True);
                command.GetComponent<UnitSelection>().SelectSingle(unit, false);
                Assert.That(command.BoardSelectedRescue(append: false), Is.EqualTo(SkillResult.Applied));
                Assert.That(unit.HasExtracted, Is.True);
                Assert.That(encounter.BoardRescue(unit), Is.EqualTo(SkillResult.Blocked));

                run.Advance(3299 - run.Elapsed);
                Assert.That(encounter.CaptureCheckpoint(out var partial, isolatedRoster: true), Is.EqualTo(CheckpointStatus.Ok));
                Assert.That(partial.extracted, Is.EqualTo(1));
                var premature = MapMatchCheckpoint.DecodePayload(JsonUtility.ToJson(partial));
                premature.elapsed = premature.evacuation.elapsed = 2999;
                premature.wind = saved.wind;
                Assert.That(premature.Validate(isolatedRoster: true), Is.EqualTo(CheckpointStatus.Corrupt));
                Time.timeScale = 0;
                var partialPayload = JsonUtility.ToJson(partial);
                yield return SceneManager.LoadSceneAsync("Map01");
                yield return null;
                command = Object.FindFirstObjectByType<UnitCommand>();
                Assert.That(command.ResumeIsolatedRoleRoster(MapMatchCheckpoint.DecodePayload(partialPayload), profile), Is.EqualTo(CheckpointStatus.Ok));
                encounter = command.ActiveEncounter;
                run = encounter.Evacuation;
                unit = command.SquadMembers.Single(member => member.UnitId == memberIds[0]);
                Assert.That(unit.HasExtracted, Is.True);
                Assert.That(unit.gameObject.activeSelf, Is.False);

                Time.timeScale = previousScale;
                Assert.That(encounter.BoardRescue(unit), Is.EqualTo(SkillResult.Blocked));
                run.Advance(1);
                Assert.That(encounter.CaptureCheckpoint(out _, isolatedRoster: true), Is.EqualTo(CheckpointStatus.Ended));
                encounter.ResolveMapEvacuation();
                Assert.That(run.Result.Outcome, Is.EqualTo(EvacuationOutcome.Partial));
                Assert.That(run.Result.Members.Single(member => member.State == EvacuationMemberState.Extracted).UnitId, Is.EqualTo(memberIds[0]));
                Assert.That(run.Result.Missing, Is.EqualTo(7));
                Assert.That(encounter.CompletedSurvival.completedObjectives, Is.EqualTo(new[] { SurvivalObjectiveRules.Research }));
                var result = encounter.CompletedSurvival;
                encounter.ResolveMapEvacuation();
                Assert.That(encounter.CompletedSurvival, Is.SameAs(result));
                Assert.That(profile.MatchHistoryCount, Is.EqualTo(1));
            }
            finally
            {
                Time.timeScale = previousScale;
            }
        }

        [UnityTest]
        public IEnumerator WipeEndsBeforeRevealAndPreventsRevivalOrRepeatSettlement()
        {
            yield return Deploy();
            var encounter = Object.FindFirstObjectByType<UnitCommand>().ActiveEncounter;
            foreach (var actor in encounter.SquadCombatants)
                actor.ReceiveDirectHealthDamage(int.MaxValue, allowLastStand: false);
            var result = encounter.Evacuation.Result;
            Assert.That(result.Outcome, Is.EqualTo(EvacuationOutcome.Failed));
            Assert.That(result.Dead, Is.EqualTo(encounter.SquadCombatants.Count));
            Assert.That(encounter.SquadCombatants[0].Revive(25), Is.False);
            Assert.That(encounter.Evacuation.VisibleSite, Is.Null);
            yield return null;
            Assert.That(encounter.Evacuation.Result, Is.SameAs(result));
        }
    }
}
