using System.Collections;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UI;
using Object = UnityEngine.Object;

namespace TaskForce.Rts.Tests
{
    public sealed class Map01WaveMovementTests
    {
        private static readonly Vector3 Origin = new(-1050, 36, -1200);
        private static readonly Vector3 Island = Origin + new Vector3(0, 0, 30);
        private Encounter encounter;
        private Combatant wave, rifle, scout;
        private NavMeshData fixtureMesh;
        private NavMeshDataInstance fixtureNav;
        private GameObject cover;

        [UnitySetUp]
        public IEnumerator OpenWaveMovementFixture()
        {
            yield return SceneManager.LoadSceneAsync("Map01");
            yield return null;
            var command = Object.FindFirstObjectByType<UnitCommand>();
            var profile = new TraitProfile();
            command.ProbeProfile = profile;
            command.GetComponent<FormationPanel>().UseTraitProfile(profile);
            GameObject.Find("Team Name").GetComponent<InputField>().text = "Wave movement";
            Click("Add Rifleman (3 max)");
            Click("Add Scout (4 max)");
            Click("Leader 1");
            Click("Start combat");
            encounter = command.ActiveEncounter;
            encounter.Roaming.Stop();
            yield return null;

            rifle = encounter.SquadCombatants[0];
            scout = encounter.SquadCombatants[1];
            var agent = rifle.InstallationOwner.Navigation.Agent;
            fixtureMesh = NavMeshBuilder.BuildNavMeshData(NavMesh.GetSettingsByID(agent.agentTypeID),
                new List<NavMeshBuildSource>
                {
                    Ground(Origin + Vector3.right * 32, new Vector3(170, 1, 20)),
                    Ground(Island, new Vector3(12, 1, 10))
                },
                new Bounds(Origin + new Vector3(32, 0, 12), new Vector3(180, 12, 62)), Vector3.zero, Quaternion.identity);
            Assert.That(fixtureMesh, Is.Not.Null);
            fixtureNav = NavMesh.AddNavMeshData(fixtureMesh);

            // Exercise the actual schedule/spawn callback, then stop later batches in this fixture.
            var run = encounter.SurvivalWaves;
            encounter.AdvanceSurvivalWaves(300.05 - run.Snapshot.elapsed);
            Assert.That(run.Generated.Total, Is.EqualTo(1));
            wave = encounter.Actors.Single(actor => actor.SpawnWave == 1 && actor.Alive);
            run.Stop();
            Warp(wave, Origin);
            Warp(rifle, Origin + Vector3.right * 60);
            Warp(scout, Origin + Vector3.right * 40);
        }

        [TearDown]
        public void RemoveFixture()
        {
            if (cover != null) Object.DestroyImmediate(cover);
            if (fixtureNav.valid) fixtureNav.Remove();
            if (fixtureMesh != null) Object.DestroyImmediate(fixtureMesh);
        }

        [UnityTest]
        public IEnumerator WaveTracksTheNearestActiveSquadMemberBeyondLocalDetection()
        {
            var local = encounter.SpawnResolved(Origin + Vector3.back * 3);
            local.BeginRoaming("fixture", new Rect(Origin.x - 8, Origin.z - 8, 16, 16), new CheckpointRandom(19));
            Warp(local, Origin + Vector3.back * 3);
            yield return WaitFor(() => wave.Target == scout, "nearest scout beyond the local detection range");
            Assert.That(local.Target, Is.Null);
            Assert.That(local.IsRoaming, Is.True);

            Warp(scout, Origin + Vector3.right * 75);
            yield return WaitFor(() => wave.Target == rifle, "re-evaluate nearest member after movement");
            Vector3 moved = Origin + Vector3.right * 66;
            Warp(rifle, moved);
            yield return WaitFor(() => Vector3.Distance(wave.GetComponent<NavMeshAgent>().destination, moved) < 1, "moving destination");

            rifle.InstallationOwner.HasExtracted = true;
            yield return WaitFor(() => wave.Target == scout, "discard extracted member");
            scout.InstallationOwner.HasExtracted = true;
            yield return WaitFor(() => wave.Target == null && !wave.GetComponent<NavMeshAgent>().hasPath,
                "stop once no active squad member remains");
        }

        [UnityTest]
        public IEnumerator WaveSkipsACloserUnreachableDestination()
        {
            Warp(scout, Island);
            yield return WaitFor(() => wave.Target == rifle, "skip unreachable island and follow distant reachable member");
            Warp(scout, Origin + Vector3.right * 45);
            yield return WaitFor(() => wave.Target == scout, "retry when previously unreachable member is reachable");
        }

        [UnityTest]
        public IEnumerator ConcealedMemberRequiresAnUnblockedDetectorInRange()
        {
            scout.InstallationOwner.Progression.AwardExperience(450);
            Assert.That(scout.InstallationOwner.Progression.InvestSkill(GrowthSkill.Training, 0), Is.EqualTo(InvestmentResult.Applied));
            Assert.That(scout.InstallationOwner.Progression.InvestSkill(GrowthSkill.Training, 1), Is.EqualTo(InvestmentResult.Applied));
            scout.ToggleReconStealth();
            Assert.That(scout.IsConcealed(Time.timeAsDouble), Is.True);
            yield return WaitFor(() => wave.Target == rifle, "skip concealed member with no detector");

            var config = encounter.Config.infected;
            float originalRange = config.stealthDetectionRadius;
            Combatant detector;
            try
            {
                config.stealthDetectionRadius = 24;
                detector = encounter.SpawnResolved(Origin + Vector3.right * 22);
            }
            finally { config.stealthDetectionRadius = originalRange; }
            Warp(detector, Origin + Vector3.right * 22);
            detector.SetOrder(Order.Stop);
            yield return WaitFor(() => wave.Target == scout, "detector in range reveals concealed member");

            cover = new GameObject("Fixture sight obstruction") { layer = LayerMask.NameToLayer("Obstacle") };
            cover.transform.position = Origin + new Vector3(32, 1, 0);
            cover.AddComponent<BoxCollider>().size = new Vector3(1, 3, 2);
            Physics.SyncTransforms();
            yield return WaitFor(() => wave.Target == rifle, "sight obstruction removes the concealed member");
            Object.DestroyImmediate(cover);
            Physics.SyncTransforms();
            yield return WaitFor(() => wave.Target == scout, "reacquire with clear detector sight");
            Warp(detector, Origin - Vector3.right * 15);
            yield return WaitFor(() => wave.Target == rifle, "leaving detector range invalidates tracking");
        }

        private static NavMeshBuildSource Ground(Vector3 top, Vector3 size) => new()
        {
            shape = NavMeshBuildSourceShape.Box,
            size = size,
            transform = Matrix4x4.Translate(top - Vector3.up * (size.y * .5f))
        };

        private static void Warp(Combatant actor, Vector3 point)
        {
            var agent = actor.GetComponent<NavMeshAgent>();
            var filter = new NavMeshQueryFilter { agentTypeID = agent.agentTypeID, areaMask = agent.areaMask };
            Assert.That(NavMesh.SamplePosition(point, out var hit, 1, filter), Is.True, point.ToString());
            Assert.That(agent.Warp(hit.position), Is.True);
        }

        private static IEnumerator WaitFor(System.Func<bool> condition, string description)
        {
            double deadline = Time.realtimeSinceStartupAsDouble + 5;
            while (!condition() && Time.realtimeSinceStartupAsDouble < deadline) yield return null;
            Assert.That(condition(), Is.True, description);
        }

        private static void Click(string name)
        {
            var button = GameObject.Find(name)?.GetComponent<Button>();
            Assert.That(button != null && button.interactable, Is.True, name);
            button.onClick.Invoke();
        }
    }
}