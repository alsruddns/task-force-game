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
        private Map01Layout layoutCopy;

        [UnitySetUp]
        public IEnumerator OpenWaveMovementFixture()
        {
            yield return SceneManager.LoadSceneAsync("Map01");
            yield return null;
            var command = Object.FindFirstObjectByType<UnitCommand>();
            var field = typeof(UnitCommand).GetField("mapPreview",
                System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic);
            var production = (Map01Layout)field.GetValue(command);
            Assert.That(production.excludedNpcDestinationTypes, Is.EquivalentTo(new[] { "mine", "satchel" }));
            layoutCopy = Object.Instantiate(production);
            layoutCopy.excludedNpcDestinationTypes = production.excludedNpcDestinationTypes.Append("campfire").ToArray();
            field.SetValue(command, layoutCopy);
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
                    Ground(Island, new Vector3(12, 1, 10)),
                    Ground(Origin + Vector3.forward * 19, new Vector3(5, 1, 5))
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
            if (layoutCopy != null) Object.DestroyImmediate(layoutCopy);
            if (fixtureNav.valid) fixtureNav.Remove();
            if (fixtureMesh != null) Object.DestroyImmediate(fixtureMesh);
        }

        [UnityTest]
        public IEnumerator MovingWaypointsKeepAnActiveGroundPathUntilAReplacementIsReady()
        {
            wave.SetOrder(Order.Stop);
            var movement = wave.GetComponent<CreatureNavigation>();
            var nav = wave.GetComponent<NavMeshAgent>();
            nav.isStopped = false;
            Assert.That(movement.SetDestination(Origin + Vector3.right * 40), Is.True);
            yield return WaitFor(() => nav.hasPath && !nav.pathPending && nav.velocity.x > .5f,
                "establish active walking toward the first waypoint");

            float startX = wave.transform.position.x;
            int pendingFrames = 0, missingPaths = 0, stoppedFrames = 0;
            const int refreshes = 8;
            for (int i = 0; i < refreshes; i++)
            {
                Vector3 waypoint = Origin + Vector3.right * (41 + i);
                Assert.That(movement.SetDestination(waypoint), Is.True);
                if (nav.pathPending) pendingFrames++;
                if (!nav.hasPath || nav.isStopped) missingPaths++;
                yield return null;
                if (nav.velocity.x <= .01f) stoppedFrames++;
                Assert.That(Vector3.Distance(nav.destination, waypoint), Is.LessThan(1f));
            }
            float distance = wave.transform.position.x - startX;
            Debug.Log($"TFCORE79D route refreshes={refreshes}; pending={pendingFrames}; missing={missingPaths}; stopped={stoppedFrames}; moved={distance:F3}m.");
            Assert.That(pendingFrames, Is.Zero, "A replacement should be ready when it becomes the active route.");
            Assert.That(missingPaths, Is.Zero);
            Assert.That(stoppedFrames, Is.Zero);
            Assert.That(distance, Is.GreaterThan(0));

            var retained = nav.destination;
            Assert.That(movement.SetDestination(Island), Is.False);
            Assert.That(nav.destination, Is.EqualTo(retained));
            Assert.That(nav.hasPath && !nav.pathPending, Is.True);
            wave.SetOrder(Order.Stop);
            Assert.That(nav.hasPath || nav.pathPending, Is.False);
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

        [UnityTest]
        public IEnumerator VisibleDestinationsPrioritizeBarricadesAndSkipExcludedTypes()
        {
            var local = encounter.SpawnResolved(Origin + Vector3.back * 3);
            local.BeginRoaming("fixture", new Rect(Origin.x - 8, Origin.z - 8, 16, 16), new CheckpointRandom(29));
            MoveSpeed(wave, 0);
            MoveSpeed(local, 0);
            Warp(local, Origin + Vector3.back * 3);
            yield return WaitFor(() => wave.Target == scout && local.Target == null, "only a wave follows a distant member");

            var excluded = MakeInstallation(InstallationKind.Campfire, Origin + Vector3.right * 5);
            var near = MakeInstallation(InstallationKind.Light, Origin + Vector3.right * 8);
            var other = MakeInstallation(InstallationKind.Generator, Origin + Vector3.right * 11);
            var nearerWall = MakeInstallation(InstallationKind.Barricade, Origin + Vector3.right * 12);
            var fartherWall = MakeInstallation(InstallationKind.Barricade, Origin + Vector3.right * 14);
            yield return WaitFor(() => SelectedByBoth(nearerWall), "nearer barricade outranks nearer ordinary installations");
            var nav = wave.GetComponent<NavMeshAgent>();
            Assert.That(nav.hasPath, Is.True);
            Assert.That(nav.destination.x, Is.GreaterThan(Origin.x + 5));
            nav.speed = 2;
            yield return WaitFor(() => wave.transform.position.x > Origin.x + .2f, "moves toward the installation approach");
            nav.speed = 0;
            Assert.That(wave.Target, Is.Null);

            nearerWall.gameObject.SetActive(false);
            yield return WaitFor(() => SelectedByBoth(fartherWall), "disabled barricade is skipped");
            fartherWall.Remove();
            yield return WaitFor(() => SelectedByBoth(near), "nearest eligible ordinary installation is next");
            near.gameObject.SetActive(false);
            yield return WaitFor(() => SelectedByBoth(other), "second ordinary installation replaces the disabled one");
            other.Remove();
            Assert.That(excluded.Active, Is.True);
            yield return WaitFor(() => wave.InstallationMovementDestination == null && wave.Target == scout &&
                local.InstallationMovementDestination == null && local.Target == null,
                "excluded active decoration does not alter the wave fallback or roaming state");
            Assert.That(local.IsRoaming, Is.True);

            Warp(rifle, Origin + Vector3.right * 13);
            yield return WaitFor(() => wave.Target == rifle && local.Target == rifle, "both follow a visible eligible member");

            bool SelectedByBoth(InstalledStructure value) =>
                wave.InstallationMovementDestination == value && local.InstallationMovementDestination == value;
        }

        [UnityTest]
        public IEnumerator InstallationWithoutAReachableApproachLosesToAReachableDecoration()
        {
            Vector3 origin = Origin + Vector3.forward * 8;
            Warp(wave, origin);
            MoveSpeed(wave, 0);
            var blocked = MakeInstallation(InstallationKind.Barricade, Origin + Vector3.forward * 19);
            var accessible = MakeInstallation(InstallationKind.Light, origin + Vector3.right * 8);
            var nav = wave.GetComponent<NavMeshAgent>();
            var testPath = new NavMeshPath();
            nav.CalculatePath(blocked.transform.position, testPath);
            Assert.That(testPath.status, Is.Not.EqualTo(NavMeshPathStatus.PathComplete));
            yield return WaitFor(() => wave.InstallationMovementDestination == accessible,
                "wave skips the unreachable barricade and uses a reachable visible installation");
        }

        [UnityTest]
        public IEnumerator RoamingWithoutVisibleDestinationsKeepsItsLocalPatrol()
        {
            var roaming = encounter.Roaming;
            var state = roaming.Snapshot;
            state.stopped = false;
            Assert.That(roaming.TryRestore(state), Is.True);
            for (int batch = 0; batch < 300 && roaming.Created + roaming.Skipped < roaming.Planned; batch++)
                roaming.Advance(.00001, _ => RoamingBlock.Terrain);
            Assert.That(roaming.Created, Is.Zero);

            var flat = new Vector2(Origin.x, Origin.z);
            Assert.That(MapRoute.TryGround(flat, out var start), Is.True);
            var region = new Rect(flat - Vector2.one * 8, Vector2.one * 16);
            var local = encounter.SpawnResolved(start);
            local.BeginRoaming("fixture", region, new CheckpointRandom(29));
            var nav = local.GetComponent<NavMeshAgent>();
            yield return WaitFor(() => nav.hasPath && (local.transform.position - start).sqrMagnitude > .04f,
                "ordinary roaming still takes a local patrol path");
            Assert.That(region.Contains(MapRoute.Flat(nav.destination)), Is.True);
            Assert.That(local.Target, Is.Null);
            Assert.That(local.InstallationMovementDestination, Is.Null);
            Assert.That(local.IsRoaming, Is.True);
        }

        private InstalledStructure MakeInstallation(InstallationKind kind, Vector3 point)
        {
            var root = new GameObject("Navigation fixture " + kind);
            root.transform.position = point;
            var installation = root.AddComponent<InstalledStructure>();
            var registered = (List<InstalledStructure>)encounter.Installations;
            installation.Initialize(encounter, kind, rifle.InstallationOwner, null, 100,
                value => registered.Remove(value));
            registered.Add(installation);
            return installation;
        }

        private static void MoveSpeed(Combatant actor, float value) => actor.GetComponent<NavMeshAgent>().speed = value;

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