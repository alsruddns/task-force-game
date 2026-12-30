using System;
using System.Collections;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace TaskForce.Rts.Tests
{
    public sealed class Map01EnvironmentRoomResumeTests
    {
        [UnityTest]
        public IEnumerator FixedEnvironmentFollowsClinicEntryAndResumedMapPosition()
        {
            yield return SceneManager.LoadSceneAsync("Map01");
            yield return null;
            float originalScale = Time.timeScale;
            try
            {
                var command = UnityEngine.Object.FindFirstObjectByType<UnitCommand>();
                Assert.That(Map01Probe.DeployRosterForProbe(command, new TraitProfile(), 1), Is.True);
                var encounter = command.ActiveEncounter;
                var unit = command.SquadMembers[0];
                var actor = unit.GetComponent<Combatant>();
                var clinic = GameObject.Find("Civilian Clinic").transform;
                var warehouse = GameObject.Find("Logistics Warehouse").transform;
                var entrance = clinic.Find("Clinic Passage");
                Vector3 outside = entrance.position - clinic.forward * 4;
                Vector3 inside = entrance.position + clinic.forward * 4;
                var neutral = new[] { new WyvernStormArea(Guid.NewGuid(), entrance.position + Vector3.up * 20) };

                Assert.That(encounter.ReadMapExposure(warehouse.position + Vector3.up * .1f), Is.EqualTo(MapExposure.Indoor));
                Assert.That(encounter.ReadMapExposure(clinic.position + Vector3.up * 8), Is.EqualTo(MapExposure.Unknown));
                Warp(unit, outside);
                Assert.That(encounter.ReadMapExposure(unit.transform.position), Is.EqualTo(MapExposure.Outdoor));
                double initial = Pool(actor);
                Assert.That(encounter.ApplyWyvernEnvironment(actor, neutral, false, .25).State, Is.EqualTo(WyvernExposureState.Active));
                Assert.That(Pool(actor), Is.EqualTo(initial - 7.5).Within(.001));

                Warp(unit, inside);
                Assert.That(encounter.ReadMapExposure(unit.transform.position), Is.EqualTo(MapExposure.Indoor));
                Assert.That(encounter.ApplyWyvernEnvironment(actor, neutral, false, 1).State, Is.EqualTo(WyvernExposureState.None));
                Assert.That(Pool(actor), Is.EqualTo(initial - 7.5).Within(.001));
                Assert.That(encounter.CaptureCheckpoint(out var checkpoint), Is.EqualTo(CheckpointStatus.Ok));

                yield return SceneManager.LoadSceneAsync("Map01");
                yield return null;
                command = UnityEngine.Object.FindFirstObjectByType<UnitCommand>();
                Assert.That(command.ResumeDiagnostic(checkpoint, new TraitProfile()), Is.EqualTo(CheckpointStatus.Ok));
                encounter = command.ActiveEncounter;
                unit = command.SquadMembers[0];
                actor = unit.GetComponent<Combatant>();
                Assert.That(encounter.ReadMapExposure(unit.transform.position), Is.EqualTo(MapExposure.Indoor));
                Assert.That(encounter.Evacuation.Elapsed, Is.EqualTo(checkpoint.elapsed).Within(.001));
                double restored = Pool(actor);
                Assert.That(restored, Is.EqualTo(initial - 7.5).Within(.001));
                Assert.That(encounter.ApplyWyvernEnvironment(actor, neutral, false, .5).State, Is.EqualTo(WyvernExposureState.None));
                Assert.That(Pool(actor), Is.EqualTo(restored).Within(.001));

                Warp(unit, outside);
                Time.timeScale = 0;
                Assert.That(encounter.ApplyWyvernEnvironment(actor, neutral, false, .75).State, Is.EqualTo(WyvernExposureState.Active));
                Assert.That(Pool(actor), Is.EqualTo(restored).Within(.001));
                Time.timeScale = 1;
                Assert.That(encounter.ApplyWyvernEnvironment(actor, neutral, false, .75).State, Is.EqualTo(WyvernExposureState.Active));
                Assert.That(Pool(actor), Is.EqualTo(initial - 30).Within(.001));
            }
            finally { Time.timeScale = originalScale; }
        }

        private static void Warp(SquadUnit unit, Vector3 destination)
        {
            Assert.That(unit.Navigation.TrySpawnPosition(destination, 2, out var position), Is.True);
            Assert.That(unit.Navigation.Agent.Warp(position), Is.True);
        }

        private static double Pool(Combatant actor) => actor.CurrentHealth + actor.Shield + actor.TemporaryShield;
    }
}
