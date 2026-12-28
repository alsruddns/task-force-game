using System;
using System.Globalization;
using System.IO;
using NUnit.Framework;
using UnityEngine;

namespace TaskForce.Rts.Tests
{
    public sealed class PerformanceTraceTests
    {
        [Test]
        public void ManualPerformanceFlagRequiresTheInternalQaBuildAndIsOffByDefault()
        {
            Assert.That(Map01Probe.PerformanceEnabled(Array.Empty<string>(), true), Is.False);
            Assert.That(Map01Probe.PerformanceEnabled(Array.Empty<string>(), false), Is.False);
            Assert.That(Map01Probe.PerformanceEnabled(new[] { "-tfQaPerformance" }, false), Is.False);
            Assert.That(Map01Probe.PerformanceEnabled(new[] { "-tfQaPerformance" }, true), Is.True);
            Assert.That(Map01Probe.PerformanceEnabled(new[] { "-tfPerformance" }, false), Is.False);
            Assert.That(Map01Probe.PerformanceEnabled(new[] { "-tfPerformance", "-tfPerformanceSmoke" }, false), Is.True);
        }

        [Test]
        public void RecordsCpuPercentilesMissingCountersAndBothClocks()
        {
            string folder = Path.Combine(Path.GetTempPath(), "tf-performance-" + Guid.NewGuid().ToString("N"));
            CultureInfo previous = CultureInfo.CurrentCulture;
            try
            {
                CultureInfo.CurrentCulture = CultureInfo.GetCultureInfo("fr-FR");
                using var trace = new PerformanceTrace(folder, new PerformanceTrace.Summary
                {
                    realSeconds = 2.5, gameStartSeconds = 720, gameEndSeconds = 765.25,
                    wavePlanned = 300, waveCreated = 12, activeNpc = 9, pooledNpc = 3
                });
                trace.Frame(-1, -1);
                for (int ms = 1; ms <= 100; ms++) trace.Frame(ms * 1_000_000L, ms == 1 ? 128 : 0);
                trace.Event("weather_radio", "forecast, \"fog\"");
                trace.Finish("stop_requested");
                trace.Finish("application_quit");

                var lines = File.ReadAllLines(Path.Combine(folder, "trace.csv"));
                Assert.That(lines[1], Does.StartWith("weather_radio,2.500000,765.250000,\"forecast, \"\"fog\"\"\""));
                Assert.That(lines[2].Split(','), Has.Length.EqualTo(lines[0].Split(',').Length));
                Assert.That(lines[3].Split(','), Has.Length.EqualTo(lines[0].Split(',').Length));
                var report = JsonUtility.FromJson<PerformanceTrace.Summary>(File.ReadAllText(Path.Combine(folder, "summary.json")));
                Assert.That(report.ending, Is.EqualTo("stop_requested"));
                Assert.That(report.endingStatus, Is.EqualTo("capture_stopped_early"));
                Assert.That(report.peakActiveNpc, Is.EqualTo(9));
                Assert.That(report.frameTimingSamples, Is.Zero);
                Assert.That(report.fpsSamples, Is.Zero);
                Assert.That(report.realSeconds, Is.EqualTo(2.5));
                Assert.That(report.gameEndSeconds - report.gameStartSeconds, Is.EqualTo(45.25));
                Assert.That(report.observedFrames, Is.EqualTo(101));
                Assert.That(report.cpuSamples, Is.EqualTo(100));
                Assert.That(report.cpuMeanMs, Is.EqualTo(50.5));
                Assert.That(report.cpuP50Ms, Is.EqualTo(50));
                Assert.That(report.cpuP95Ms, Is.EqualTo(95));
                Assert.That(report.cpuP99Ms, Is.EqualTo(99));
                Assert.That(report.gcAllocationSamples, Is.EqualTo(100));
                Assert.That(report.gcAllocatedSampledBytes, Is.EqualTo(128));
                Assert.That(report.wavePlanned, Is.EqualTo(300));
                Assert.That(report.waveCreated, Is.EqualTo(12));
                Assert.That(report.activeNpc, Is.EqualTo(9));
                Assert.That(report.pooledNpc, Is.EqualTo(3));
                Assert.That(report.gpuFrameMs, Is.EqualTo("N/A"));
                Assert.That(report.fps, Is.EqualTo("N/A"));
            }
            finally
            {
                CultureInfo.CurrentCulture = previous;
                if (Directory.Exists(folder)) Directory.Delete(folder, true);
            }
        }

        [Test]
        public void OnlyCountsFreshValidTimingAndObservedFrames()
        {
            string folder = Path.Combine(Path.GetTempPath(), "tf-performance-" + Guid.NewGuid().ToString("N"));
            try
            {
                var report = new PerformanceTrace.Summary();
                using var trace = new PerformanceTrace(folder, report);
                trace.UnityFrameTiming(0, 8, 4);
                trace.UnityFrameTiming(1, 8, 0);
                trace.UnityFrameTiming(1, 8, 4);
                trace.UnityFrameTiming(2, 8, 5);
                trace.UnityFrameTiming(3, double.NaN, double.PositiveInfinity);
                Assert.That(trace.RecordInteractiveFrame(0, true), Is.False);
                Assert.That(trace.RecordInteractiveFrame(.01, true), Is.True);
                Assert.That(trace.RecordInteractiveFrame(400, false), Is.False);
                Assert.That(trace.RecordInteractiveFrame(1, true), Is.False);
                Assert.That(trace.RecordInteractiveFrame(1.03, true), Is.True);
                Assert.That(trace.RecordInteractiveFrame(1.03, true), Is.False);
                Assert.That(trace.RecordInteractiveFrame(double.NaN, true), Is.False);
                Assert.That(trace.RecordInteractiveFrame(50, true), Is.False);
                trace.BreakInteractiveTiming();
                Assert.That(trace.RecordInteractiveFrame(60, true), Is.False);
                trace.Finish("match_ended");

                Assert.That(report.frameTimingSamples, Is.EqualTo(2));
                Assert.That(report.gpuTimingSamples, Is.EqualTo(1));
                Assert.That(report.gpuFrameMs, Is.EqualTo("5.000000"));
                Assert.That(report.gpuTimingSource, Is.EqualTo(PerformanceTrace.ForegroundGpuSource));
                Assert.That(report.fpsSamples, Is.EqualTo(2));
                Assert.That(report.fps, Is.EqualTo("50.000000"));
                Assert.That(report.fpsSource, Is.EqualTo(PerformanceTrace.InteractiveFrameSource));
                Assert.That(report.interactiveFrameSeconds, Is.EqualTo(.04).Within(1e-9));
                Assert.That(report.interactiveFrameMeanMs, Is.EqualTo(20).Within(1e-9));
                Assert.That(report.endingStatus, Is.EqualTo("match_resolved"));
            }
            finally
            {
                if (Directory.Exists(folder)) Directory.Delete(folder, true);
            }
        }

        [TestCase(true, true, true, 1f, 0f, true)]
        [TestCase(false, true, true, 1f, 0f, false)]
        [TestCase(true, false, true, 1f, 0f, false)]
        [TestCase(true, true, false, 1f, 0f, false)]
        [TestCase(true, true, true, 0f, 0f, false)]
        [TestCase(true, true, true, 10f, 0f, false)]
        [TestCase(true, true, true, 1f, .02f, false)]
        public void ForegroundTimingRequiresLiveUncapturedPlay(bool focused, bool activeMatch,
            bool sameResolution, float timeScale, float captureDelta, bool allowed)
        {
            Assert.That(Map01PerformanceMonitor.CanSampleForeground(focused, activeMatch, sameResolution,
                timeScale, captureDelta), Is.EqualTo(allowed));
        }

        [Test]
        public void FlushesRecoverableCsvAndWillNotOverwriteAnExistingTrace()
        {
            string folder = Path.Combine(Path.GetTempPath(), "tf-performance-" + Guid.NewGuid().ToString("N"));
            try
            {
                using (var trace = new PerformanceTrace(folder, new PerformanceTrace.Summary()))
                {
                    trace.Sample();
                    Assert.That(trace.StopRequested, Is.False);
                    File.WriteAllText(Path.Combine(folder, "stop.request"), "");
                    Assert.That(trace.StopRequested, Is.True);
                }
                Assert.That(File.ReadAllLines(Path.Combine(folder, "trace.csv")), Has.Length.EqualTo(2));
                Assert.That(File.Exists(Path.Combine(folder, "summary.json")), Is.False);
                Assert.Throws<IOException>(() => new PerformanceTrace(folder, new PerformanceTrace.Summary()));
            }
            finally { Directory.Delete(folder, true); }
        }
    }
}
