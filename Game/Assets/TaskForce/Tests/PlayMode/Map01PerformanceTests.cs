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
