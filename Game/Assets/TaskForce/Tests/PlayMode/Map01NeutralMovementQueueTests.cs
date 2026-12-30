using System.Collections;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace TaskForce.Rts.Tests
{
    public sealed class Map01NeutralMovementQueueTests
    {
        [UnityTest]
        public IEnumerator FixedNeutralRoutesSkipIdleActorsAndCoalesceIdenticalDestinations()
        {
            yield return SceneManager.LoadSceneAsync("Map01");
            yield return null;
            var command = Object.FindFirstObjectByType<UnitCommand>();
            Assert.That(Map01Probe.DeployRosterForProbe(command, new TraitProfile(), 1), Is.True);
            var encounter = command.ActiveEncounter;
            encounter.Roaming.Stop();
            encounter.SurvivalWaves.Stop();
            encounter.enabled = false;

            const int total = 64;
            const int moving = 16;
            var start = new Vector3(-1050, 0, -1200);
            var units = new CreatureNavigation[total];
            var origins = new Vector3[total];
            var goals = new Vector3[total];

            for (int index = 0; index < total; index++)
            {
                origins[index] = start + new Vector3(0, 0, index * 2);
                goals[index] = origins[index] + Vector3.right * 30;
                units[index] = encounter.SpawnNeutralCreature("infected-crow", origins[index], 3);
                Assert.That(units[index], Is.Not.Null);
                if (index < moving)
                    Assert.That(encounter.MoveNeutralCreature(units[index].Snapshot.id, goals[index]), Is.True);
            }

            int visits = 0, duplicateRequests = 0, ticks = 0;
            for (int step = 0; step < 5; step++)
            {
                foreach (var unit in units.Take(moving))
                    for (int duplicate = 0; duplicate < 3; duplicate++)
                    {
                        Assert.That(encounter.MoveNeutralCreature(unit.Snapshot.id, unit.Destination), Is.True);
                        duplicateRequests++;
                    }
                Assert.That(encounter.MovingNeutralCreatureCount, Is.EqualTo(moving));

                var previous = units[0].Snapshot.anchor;
                if (step == 1)
                {
                    Vector3 replacement = goals[0] + Vector3.right * 4;
                    Assert.That(encounter.MoveNeutralCreature(units[0].Snapshot.id, replacement), Is.True);
                    Assert.That(units[0].Snapshot.anchor, Is.EqualTo(previous));
                    goals[0] = replacement;
                    Assert.That(encounter.MoveNeutralCreature(units[0].Snapshot.id, new Vector3(999999, 0, 0)), Is.False);
                    Assert.That(units[0].Destination, Is.EqualTo(replacement));
                }
                Advance(.1f);
                Assert.That(units[0].Snapshot.anchor.x, Is.GreaterThan(previous.x));
            }

            for (int index = moving; index < total; index++)
                Assert.That(units[index].Snapshot.anchor, Is.EqualTo(origins[index]));

            var stopped = units[0];
            var stopPoint = stopped.Snapshot.anchor;
            Assert.That(encounter.MoveNeutralCreature(stopped.Snapshot.id, stopPoint), Is.True);
            Assert.That(encounter.MoveNeutralCreature(stopped.Snapshot.id, stopPoint), Is.True);
            Assert.That(encounter.RemoveNeutralCreature(units[1].Snapshot.id), Is.True);
            Assert.That(encounter.MovingNeutralCreatureCount, Is.EqualTo(moving - 2));

            Advance(30);
            Assert.That(encounter.MovingNeutralCreatureCount, Is.Zero);
            Assert.That(stopped.Snapshot.anchor, Is.EqualTo(stopPoint));
            for (int index = 2; index < moving; index++)
                Assert.That(units[index].Snapshot.anchor, Is.EqualTo(goals[index]));

            Advance(.1f);
            const int removed = 1;
            int legacyVisits = total * (ticks - 2) + (total - removed) * 2;
            Assert.That(visits, Is.EqualTo(moving * 5 + moving - 2));
            Debug.Log($"TFCORE83B neutral-only: {total} objects, {duplicateRequests} duplicate requests, " +
                $"{ticks} ticks, {visits} active route visits, {legacyVisits} visits for full iteration.");

            void Advance(float delta)
            {
                visits += encounter.MovingNeutralCreatureCount;
                ticks++;
                encounter.AdvanceNeutralCreatures(delta);
            }
        }
    }
}
