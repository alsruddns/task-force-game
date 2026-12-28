using System.Collections;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UI;

namespace TaskForce.Rts.Tests
{
    public sealed class Map01RoamingTests
    {
        [UnityTest]
        public IEnumerator FullMapSpawnsRoamingIndependentlyAndRejectsVisibleOrNearbySites()
        {
            yield return SceneManager.LoadSceneAsync("Map01");
            yield return null;
            GameObject.Find("Use default squad").GetComponent<Button>().onClick.Invoke();
            yield return null;
            var encounter = Object.FindFirstObjectByType<UnitCommand>().ActiveEncounter;
            var selection = Object.FindFirstObjectByType<UnitSelection>();
            var run = encounter.Roaming;
            Assert.That(run, Is.Not.Null);
            Assert.That(run.Planned, Is.EqualTo(300));
            Assert.That(run.Created, Is.GreaterThan(0));

            var home = new Vector3(-1050, 0, -1200);
            Assert.That(selection.Units[0].Navigation.Agent.Warp(home), Is.True);
            var rect = new Rect(-1300, -1400, 1300, 1000);
            Assert.That(encounter.CheckRoamingSpawn(new Vector2(home.x + 5, home.z), rect, out _),
                Is.EqualTo(RoamingBlock.NearSquad));
            var far = new Vector2(-850, -1020);
            encounter.AddTestFlare(new Vector3(far.x, 0, far.y));
            Assert.That(encounter.CheckRoamingSpawn(far, rect, out _), Is.EqualTo(RoamingBlock.Visible));
            Assert.That(encounter.CheckRoamingSpawn(new Vector2(1600, 1700), rect, out _),
                Is.EqualTo(RoamingBlock.OutsideRegion));

            double deadline = Time.realtimeSinceStartupAsDouble + 20;
            while (run.Created + run.Skipped < 300 && Time.realtimeSinceStartupAsDouble < deadline) yield return null;
            Assert.That(run.Created + run.Skipped, Is.EqualTo(300));
            Assert.That(run.Created, Is.GreaterThan(275));
            Assert.That(encounter.SurvivalWaves.Generated.Total, Is.Zero);
            Assert.That(encounter.Actors.Where(actor => actor.IsRoaming && actor.Alive).All(actor =>
                actor.MonsterGrade == 1 && actor.RoamingRegion != "forward-base"), Is.True);

            var roamer = encounter.Actors.First(actor => actor.IsRoaming && actor.Alive);
            roamer.Damage(int.MaxValue);
            Assert.That(run.Defeated, Is.EqualTo(1));
            Assert.That(encounter.SurvivalWaves.Defeated.Total, Is.Zero);
            encounter.AdvanceSurvivalWaves(300.02 - encounter.SurvivalWaves.Snapshot.elapsed);
            Assert.That(roamer.Alive, Is.True);
            Assert.That(roamer.IsRoaming, Is.False);
            Assert.That(encounter.SurvivalWaves.Active.Total, Is.EqualTo(1));

            encounter.AdvanceRoaming(120.01 - run.Elapsed);
            Assert.That(run.Planned, Is.EqualTo(400));
            Assert.That(run.Created + run.Skipped, Is.GreaterThan(300));
            Assert.That(encounter.SurvivalWaves.Generated.Total, Is.EqualTo(1));
            yield return null;
            Assert.That(GameObject.Find("Roaming Enemy Counts"), Is.Not.Null);
        }
    }
}
