using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace TaskForce.Rts.Tests
{
    public sealed class Map01PerformanceTests
    {
        [UnityTest]
        public IEnumerator Map01TerrainOverlayDenseCellsKeepTheSameVisibleMesh()
        {
            string key = "taskforce.terrain-overlay-perf." + Guid.NewGuid().ToString("N");
            string folder = Path.Combine(Path.GetTempPath(), key);
            float previousScale = Time.timeScale;
            UnitCommand.Map01RosterTestHudPreferenceOverride = key;
            UnitCommand.Map01RosterTestDirectoryOverride = folder;
            UnitCommand.SelectMap01RosterTest(false);
            try
            {
                yield return SceneManager.LoadSceneAsync("Map01");
                yield return null;
                Click("Toggle Map01 roster test");
                yield return null;
                yield return null;
                Click("Map01 Test Add medic");
                Click("Leader 1");
                Click("Start combat");
                yield return null;
                yield return null;

                var command = UnityEngine.Object.FindFirstObjectByType<UnitCommand>();
                var encounter = command.ActiveEncounter;
                Assert.That(Map01Probe.SetEnvironmentFixture(encounter, false, WeatherKind.Clear), Is.True);
                Assert.That(MapRoute.TryGround(new Vector2(-1045, -1195), out var near), Is.True);
                Assert.That(command.SquadMembers[0].Navigation.Agent.Warp(near), Is.True);
                var view = command.GetComponent<RtsInputController>().CameraController;
                view.FocusMapPoint(near);
                yield return null;
                Time.timeScale = 0;
                var camera = view.ViewCamera;
                var offset = new Vector3(0, 110, -70);
                camera.transform.SetPositionAndRotation(near + offset, Quaternion.LookRotation(-offset));

                const int side = 150;
                for (int z = 0; z < side; z++)
                    for (int x = 0; x < side; x++)
                        encounter.RecordTerrainDefeat(new Vector3(-1485 + 20 * x, 0, -1495 + 20 * z), (x + z) % 4 + 1);
                for (int i = 0; i < 7; i++) encounter.RecordTerrainDefeat(near, 4);
                Assert.That(encounter.TryReadVisibleTerrainContamination(near, out var before), Is.True);
                Assert.That(before.Value, Is.EqualTo(36));
                Assert.That(encounter.TryReadVisibleTerrainContamination(new Vector3(1005, 0, 1005), out _), Is.False);

                var hud = UnityEngine.Object.FindFirstObjectByType<PrototypeHud>();
                for (int i = 0; i < 8; i++) Assert.That(hud.BuildTerrainDisplay(encounter, camera), Is.True);
                var mesh = (Mesh)typeof(PrototypeHud).GetField("terrainMesh",
                    System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic).GetValue(hud);
                var initial = MeshSignature(mesh);

                const int builds = 60;
                var elapsed = new double[5];
                var allocated = new long[elapsed.Length];
                for (int trial = 0; trial < elapsed.Length; trial++)
                {
                    long startBytes = GC.GetAllocatedBytesForCurrentThread();
                    long startTime = System.Diagnostics.Stopwatch.GetTimestamp();
                    for (int frame = 0; frame < builds; frame++)
                        hud.BuildTerrainDisplay(encounter, camera);
                    elapsed[trial] = (System.Diagnostics.Stopwatch.GetTimestamp() - startTime) * 1000d /
                        System.Diagnostics.Stopwatch.Frequency;
                    allocated[trial] = GC.GetAllocatedBytesForCurrentThread() - startBytes;
                }
                Array.Sort(elapsed);
                Array.Sort(allocated);
                Assert.That(MeshSignature(mesh), Is.EqualTo(initial));
                TestContext.WriteLine($"Terrain overlay {side * side} occupied cells, {builds} builds: " +
                    $"median {elapsed[2]:0.00} ms, {allocated[2]} managed bytes, {initial}.");

                command.Display.SetColorVision(ColorVisionMode.Deutan);
                Assert.That(hud.BuildTerrainDisplay(encounter, camera), Is.True);
                var adjusted = MeshSignature(mesh);
                Assert.That(adjusted.Vertices, Is.EqualTo(initial.Vertices));
                Assert.That(adjusted.Signature, Is.Not.EqualTo(initial.Signature));

                encounter.AdvanceTerrainContamination(5);
                Assert.That(encounter.TryReadVisibleTerrainContamination(near, out var after), Is.True);
                Assert.That(after.Value, Is.EqualTo(before.Value - 1));
                Assert.That(hud.BuildTerrainDisplay(encounter, camera), Is.True);
                var decayed = MeshSignature(mesh);
                Assert.That(decayed.Vertices, Is.LessThan(initial.Vertices));
                TestContext.WriteLine($"Terrain overlay accessibility {adjusted}; after decay {decayed}.");
            }
            finally
            {
                Time.timeScale = previousScale;
                UnitCommand.SelectMap01RosterTest(false);
                UnitCommand.Map01RosterTestDirectoryOverride = null;
                UnitCommand.Map01RosterTestHudPreferenceOverride = null;
                PlayerPrefs.DeleteKey(key);
                if (Directory.Exists(folder)) Directory.Delete(folder, true);
            }

            static void Click(string name)
            {
                var button = GameObject.Find(name)?.GetComponent<UnityEngine.UI.Button>();
                Assert.That(button != null && button.interactable, Is.True, name);
                button.onClick.Invoke();
            }

            static (int Vertices, uint Signature) MeshSignature(Mesh mesh)
            {
                uint signature = 2166136261;
                foreach (var point in mesh.vertices)
                {
                    Add(point.x);
                    Add(point.y);
                    Add(point.z);
                }
                foreach (var color in mesh.colors)
                {
                    Add(color.r);
                    Add(color.g);
                    Add(color.b);
                    Add(color.a);
                }
                return (mesh.vertexCount, signature);

                void Add(float value) => signature = unchecked((signature ^ (uint)BitConverter.SingleToInt32Bits(value)) * 16777619);
            }
        }

        [UnityTest]
        public IEnumerator Map01SquadMoveBatchesPreserveDistinctDestinationsAndReplaceQueuedMoves()
        {
            string folder = Path.Combine(Path.GetTempPath(), "TaskForce-GroupRoutes-" + Guid.NewGuid().ToString("N"));
            float originalScale = Time.timeScale;
            UnitCommand.SelectMap01RosterTest(false);
            UnitCommand.Map01RosterTestDirectoryOverride = folder;
            try
            {
                yield return SceneManager.LoadSceneAsync("Map01");
                yield return null;
                Click("Toggle Map01 roster test");
                yield return null;
                yield return null;
                for (int i = 0; i < 4; i++) Click("Map01 Test Add rifleman");
                for (int i = 0; i < 2; i++)
                {
                    Click("Map01 Test Add scout");
                    Click("Map01 Test Add medic");
                }
                Click("Leader 1");
                Click("Start combat");
                yield return null;
                yield return null;

                var command = UnityEngine.Object.FindFirstObjectByType<UnitCommand>();
                var input = command.GetComponent<RtsInputController>();
                command.ActiveEncounter.Roaming.Stop();
                command.ActiveEncounter.SurvivalWaves.Stop();
                command.GetComponent<UnitSelection>().SelectSquad();
                var units = command.SquadMembers;
                Assert.That(units.Count, Is.EqualTo(8));

                var start = MapRoute.Flat(command.MinimapLayout.timingStart);
                var first = start + Vector2.up * 18;
                var second = start + Vector2.up * 43;
                Assert.That(input.TryIssueMinimapMove(first, append: false), Is.True);
                Assert.That(input.TryIssueMinimapMove(second, append: false), Is.True);

                const int batches = 240;
                var times = new double[3];
                var allocations = new long[times.Length];
                for (int trial = 0; trial < times.Length; trial++)
                {
                    long before = GC.GetAllocatedBytesForCurrentThread();
                    long started = System.Diagnostics.Stopwatch.GetTimestamp();
                    int accepted = 0;
                    for (int batch = 0; batch < batches; batch++)
                    {
                        if (input.TryIssueMinimapMove(batch % 2 == 0 ? first : second, append: false))
                            accepted += command.LastResult.MovedCount;
                    }
                    times[trial] = (System.Diagnostics.Stopwatch.GetTimestamp() - started) * 1000d /
                        System.Diagnostics.Stopwatch.Frequency;
                    allocations[trial] = GC.GetAllocatedBytesForCurrentThread() - before;
                    Assert.That(accepted, Is.EqualTo(batches * units.Count));
                }
                Array.Sort(times);
                Array.Sort(allocations);
                TestContext.WriteLine($"Map01 group move: {batches} batches x {units.Count}, " +
                    $"median {times[1]:0.00} ms, {allocations[1]} managed bytes");

                var destinations = units.Select(unit => unit.Navigation.Destination).ToArray();
                Assert.That(destinations.Distinct().Count(), Is.EqualTo(units.Count));
                Assert.That(input.TryIssueMinimapMove(first, append: true), Is.True);
                Assert.That(units.All(unit => unit.SkillOrders.Pending == 1), Is.True);
                Assert.That(input.TryIssueMinimapMove(new Vector2(99999, 99999), append: false), Is.False);
                Assert.That(units.Select(unit => unit.Navigation.Destination), Is.EqualTo(destinations));
                Assert.That(units.All(unit => unit.SkillOrders.Pending == 1), Is.True);
                Assert.That(input.TryIssueMinimapMove(first, append: false), Is.True);
                Assert.That(units.All(unit => unit.SkillOrders.Pending == 0), Is.True);
                Assert.That(units.Select(unit => unit.Navigation.Destination), Is.Not.EqualTo(destinations));
                Assert.That(input.TryIssueMinimapMove(second, append: true), Is.True);
                command.Issue(Order.Stop);
                foreach (var unit in units)
                {
                    unit.SkillOrders.Advance(Time.timeAsDouble);
                    Assert.That(unit.SkillOrders.Pending, Is.Zero);
                    Assert.That(unit.Navigation.HasDestination, Is.False);
                }

                Assert.That(input.TryIssueMinimapMove(second, append: true), Is.True);
                foreach (var unit in units) unit.SkillOrders.Advance(Time.timeAsDouble);
                Assert.That(units.All(unit => unit.Navigation.HasDestination), Is.True);
                Assert.That(units.Select(unit => unit.Navigation.Destination).Distinct().Count(), Is.EqualTo(units.Count));
            }
            finally
            {
                Time.timeScale = originalScale;
                UnitCommand.SelectMap01RosterTest(false);
                UnitCommand.Map01RosterTestDirectoryOverride = null;
                if (Directory.Exists(folder)) Directory.Delete(folder, true);
            }

            static void Click(string name)
            {
                var button = GameObject.Find(name)?.GetComponent<UnityEngine.UI.Button>();
                Assert.That(button != null && button.interactable, Is.True, name);
                button.onClick.Invoke();
            }
        }

        [UnityTest]
        public IEnumerator DenseCreaturePresentationMatchesLiveVisibilityAtEachPopulation()
        {
            yield return SceneManager.LoadSceneAsync("Map01");
            yield return null;
            var command = UnityEngine.Object.FindFirstObjectByType<UnitCommand>();
            var profile = new TraitProfile();
            Assert.That(Map01Probe.DeployRosterForProbe(command, profile, 8), Is.True);
            var encounter = command.ActiveEncounter;
            encounter.Roaming.Stop();
            var center = MapRoute.Flat(command.SquadMembers[0].transform.position);
            var creatures = new List<Combatant>(300);
            int candidate = 0;

            foreach (int population in new[] { 50, 100, 300 })
            {
                while (creatures.Count < population && candidate < 1000)
                {
                    // Use the authored map and NavMesh. The first creature is a distant visibility control.
                    Vector2 start = creatures.Count == 0 ? center + Vector2.up * 650 : center;
                    Vector2 flat = start + new Vector2((candidate % 25 - 12) * 7, (candidate / 25 - 8) * 7);
                    candidate++;
                    if (!MapRoute.TryGround(flat, out var ground)) continue;
                    var creature = encounter.SpawnResolved(ground);
                    if (creature != null) creatures.Add(creature);
                }
                Assert.That(creatures.Count, Is.EqualTo(population));

                double now = Time.timeAsDouble;
                encounter.RefreshCreaturePresentation(now);
                encounter.RefreshCreaturePresentation(now);
                const int scans = 20;
                long memoryBefore = GC.GetAllocatedBytesForCurrentThread();
                long startTicks = System.Diagnostics.Stopwatch.GetTimestamp();
                for (int scan = 0; scan < scans; scan++) encounter.RefreshCreaturePresentation(now);
                long elapsedTicks = System.Diagnostics.Stopwatch.GetTimestamp() - startTicks;
                long bytes = GC.GetAllocatedBytesForCurrentThread() - memoryBefore;
                double microseconds = elapsedTicks * 1000000d / System.Diagnostics.Stopwatch.Frequency / scans;

                int visible = 0;
                foreach (var creature in creatures)
                {
                    bool expected = encounter.IsCreaturePresented(creature);
                    Assert.That(creature.GetComponentInChildren<Renderer>().forceRenderingOff, Is.EqualTo(!expected));
                    if (expected) visible++;
                }
                Assert.That(visible, Is.InRange(1, population - 1));
                TestContext.WriteLine($"{population} creatures, {visible} visible: {microseconds:0.0} us/scan, {bytes / (double)scans:0.0} bytes/scan.");
            }
        }

        [UnityTest]
        public IEnumerator DenseMap01MinimapPreservesLiveMarkersAcrossLargePopulations()
        {
            float scale = Time.timeScale;
            try
            {
                yield return SceneManager.LoadSceneAsync("Map01");
                yield return null;
                var command = UnityEngine.Object.FindFirstObjectByType<UnitCommand>();
                Assert.That(Map01Probe.DeployRosterForProbe(command, new TraitProfile(), 1), Is.True);
                yield return null;
                yield return null;

                Time.timeScale = 0;
                var encounter = command.ActiveEncounter;
                var map = UnityEngine.Object.FindFirstObjectByType<VisibleCreatureMapGraphic>();
                Assert.That(map, Is.Not.Null);
                var center = MapRoute.Flat(command.SquadMembers[0].transform.position);
                encounter.AddTestFlare(command.SquadMembers[0].transform.position);
                var creatures = new List<Combatant>(2500);
                var markers = new List<Vector3>(2500);
                int candidate = 0;
                double now = Time.timeAsDouble;
                foreach (int population in new[] { 500, 1000, 2500 })
                {
                    while (creatures.Count < population && candidate < 5000)
                    {
                        Vector2 flat = center + new Vector2((candidate % 70 - 35) * 1.7f, (candidate / 70 - 35) * 1.7f);
                        candidate++;
                        if (!MapRoute.TryGround(flat, out var point) || !Encounter.TryResolveSpawnPoint(point, out var navigable))
                            continue;
                        var creature = encounter.SpawnResolved(navigable);
                        if (creature != null) creatures.Add(creature);
                    }
                    Assert.That(creatures.Count, Is.EqualTo(population));
                    var outside = creatures[0];
                    Vector3 hiddenPoint = new(1000, 0, 1000);
                    Assert.That(MapRoute.TryGround(MapRoute.Flat(hiddenPoint), out hiddenPoint), Is.True);
                    outside.transform.position = hiddenPoint;
                    encounter.RefreshCreaturePresentation(now);
                    var floors = encounter.PlacementFloors;
                    var expected = creatures
                        .Where(actor => encounter.IsCreaturePresented(actor) &&
                            floors.FloorAt(actor.CreatureMarkerPosition) <= floors.DisplayedFloor)
                        .Select(actor => actor.CreatureMarkerPosition).ToArray();
                    Assert.That(expected.Length, Is.InRange(population / 2, population - 1));
                    encounter.ReadVisibleCreatureMinimapPoints(markers);
                    Assert.That(markers, Is.EquivalentTo(expected));
                    map.Show(command.MinimapLayout.Bounds, encounter, now);
                    Assert.That(map.MarkerCount, Is.EqualTo(expected.Length));

                    for (int warmup = 0; warmup < 8; warmup++) map.Show(command.MinimapLayout.Bounds, encounter, now);
                    const int updates = 75;
                    long bytesBefore = GC.GetAllocatedBytesForCurrentThread();
                    long start = System.Diagnostics.Stopwatch.GetTimestamp();
                    for (int update = 0; update < updates; update++) map.Show(command.MinimapLayout.Bounds, encounter, now);
                    long ticks = System.Diagnostics.Stopwatch.GetTimestamp() - start;
                    long bytes = GC.GetAllocatedBytesForCurrentThread() - bytesBefore;
                    TestContext.WriteLine($"Minimap {population} NPCs, {expected.Length} markers: " +
                        $"{ticks * 1_000_000d / System.Diagnostics.Stopwatch.Frequency / updates:0.0} us/update, " +
                        $"{bytes / (double)updates:0.0} managed bytes/update.");

                    var moved = creatures.First(actor => expected.Contains(actor.CreatureMarkerPosition));
                    Vector3 movedPoint = moved.transform.position + Vector3.right * .07f;
                    moved.transform.position = movedPoint;
                    encounter.ReadVisibleCreatureMinimapPoints(markers);
                    Assert.That(markers, Has.Member(movedPoint));
                    Assert.That(markers, Has.No.Member(hiddenPoint));
                }

                // Verify the dense filter around a real tagged upper surface, including a ray miss.
                var placement = encounter.PlacementFloors;
                var ground = command.SquadMembers[0].transform.position;
                var upper = ground + Vector3.up * 5;
                var miss = upper + Vector3.up * 50;
                var deck = new GameObject("Minimap floor sample") { layer = LayerMask.NameToLayer("Ground") };
                try
                {
                    deck.transform.position = upper - Vector3.up * .25f;
                    deck.AddComponent<BoxCollider>().size = new Vector3(3, .5f, 3);
                    JsonUtility.FromJsonOverwrite("{\"floor\":2}", deck.AddComponent<MapFloorSurface>());
                    Physics.SyncTransforms();
                    Assert.That(placement.FloorAt(upper), Is.EqualTo(2));
                    Assert.That(placement.FloorAt(miss), Is.EqualTo(1));
                    Assert.That(placement.DisplayedFloor, Is.EqualTo(1));
                    markers.Clear();
                    for (int i = 0; i < 200; i++)
                    {
                        markers.Add(upper);
                        markers.Add(ground);
                        markers.Add(miss);
                    }
                    placement.CullMarkersAboveDisplayedFloor(markers);
                    Assert.That(markers, Is.EqualTo(Enumerable.Repeat(new[] { ground, miss }, 200).SelectMany(pair => pair)));
                }
                finally
                {
                    UnityEngine.Object.DestroyImmediate(deck);
                }
            }
            finally
            {
                Time.timeScale = scale;
            }
        }

        [UnityTest]
        public IEnumerator ObserverRecordsActualAlertAndSettlementWithIndependentClocks()
        {
            string folder = Path.Combine(Path.GetTempPath(), "tf-map-performance-" + Guid.NewGuid().ToString("N"));
            float originalScale = Time.timeScale;
            Map01PerformanceMonitor monitor = null;
            try
            {
                yield return SceneManager.LoadSceneAsync("Map01");
                yield return null;
                var command = UnityEngine.Object.FindFirstObjectByType<UnitCommand>();
                const string build = "TFCORE15A-test";
                command.UseIsolatedSaves(Path.Combine(folder, "slots"));
                monitor = command.gameObject.AddComponent<Map01PerformanceMonitor>();
                monitor.Configure(command, folder, build, smallSmoke: true, interactiveQa: true);
                var profile = new TraitProfile();
                Assert.That(Map01Probe.DeployRosterForProbe(command, profile, 1), Is.True);
                var encounter = command.ActiveEncounter;
                encounter.Roaming.Stop();
                yield return null;
                yield return null;

                Map01Probe.PrepareAlertFixture(encounter);
                yield return null;
                yield return null;
                encounter.Evacuation.Advance(2700 - encounter.Evacuation.Elapsed);
                yield return null;
                yield return null;
                encounter.Evacuation.Advance(3300 - encounter.Evacuation.Elapsed);
                yield return null;
                yield return null;
                Assert.That(monitor.Ended, Is.True);
                Assert.That(monitor.Failed, Is.False);
                var rows = File.ReadAllLines(Path.Combine(folder, "trace.csv"));
                foreach (var name in new[] { "weather_radio", "wave_notice", "rescue_phase", "settlement" })
                    Assert.That(rows.Any(line => line.StartsWith(name + ",", StringComparison.Ordinal)), Is.True, name);
                var report = JsonUtility.FromJson<PerformanceTrace.Summary>(File.ReadAllText(Path.Combine(folder, "summary.json")));
                Assert.That(report.ending, Is.EqualTo("match_ended"));
                Assert.That(report.build, Is.EqualTo(build));
                Assert.That(report.gameEndSeconds, Is.EqualTo(3300));
                Assert.That(report.realSeconds, Is.LessThan(report.gameEndSeconds));
                Assert.That(report.fpsSamples, Is.Zero);
                Assert.That(report.fps, Is.EqualTo("N/A"));
                Assert.That(report.fpsSource, Is.Null.Or.Empty);
                Assert.That(report.gpuTimingSamples, Is.Zero);
                Assert.That(report.gpuFrameMs, Is.EqualTo("N/A"));
                Assert.That(report.gpuTimingSource, Is.Null.Or.Empty);
                Assert.That(report.cpuPopulationSource, Is.EqualTo("last_active_npc_snapshot"));
                Assert.That(report.cpuPopulationBands[0].samples + report.cpuPopulationUnclassifiedSamples,
                    Is.EqualTo(report.cpuSamples));
                Assert.That(report.cpuPopulationBands.Skip(1).All(b => b.samples == 0), Is.True);
                Assert.That(Map01PerformanceMonitor.ProfilingCaptureActive, Is.False);
                Assert.That(report.waveCreated, Is.Zero);
                Assert.That(report.roamingCreated, Is.Zero);
                Assert.That(profile.MatchHistoryCount, Is.EqualTo(1));
            }
            finally
            {
                monitor?.Stop("test_cleanup");
                Time.timeScale = originalScale;
                if (Directory.Exists(folder)) Directory.Delete(folder, true);
            }
        }
    }
}
