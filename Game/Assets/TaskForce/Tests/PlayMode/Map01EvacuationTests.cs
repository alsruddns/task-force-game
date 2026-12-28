using System.Collections;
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
