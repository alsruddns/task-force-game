using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using NUnit.Framework;
using Unity.Profiling;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using Object = UnityEngine.Object;
using Stopwatch = System.Diagnostics.Stopwatch;

namespace TaskForce.Rts.Tests
{
    public sealed partial class Map01UiRenderTests
    {
        [UnityTest]
        public IEnumerator SampleOffscreenMap01Frames()
        {
            var args = Environment.GetCommandLineArgs();
            int option = Array.IndexOf(args, "-tfOffscreenFrameSamples");
            if (option < 0) Assert.Ignore("Use -tfOffscreenFrameSamples with an unused output directory.");
            Assert.That(Application.isBatchMode && !TraitProfile.RegularProfileAllowed, Is.True);
            Assert.That(SystemInfo.graphicsDeviceType, Is.EqualTo(GraphicsDeviceType.Direct3D11));
            Assert.That(option + 1, Is.LessThan(args.Length));
            var directory = args[option + 1];
            Assert.That(Path.IsPathFullyQualified(directory) && !Directory.Exists(directory), Is.True);
            Directory.CreateDirectory(directory);
            bool timingProbe = Array.IndexOf(args, "-tfCheckFrameTimingApi") >= 0;
            bool timingFeature = FrameTimingManager.IsFeatureEnabled();
            var timings = new FrameTiming[1];
            ulong lastFrameTimestamp = 0;
            var timingRows = new List<string> { "scene\tsample\tstatus\ttimestamp\tcpu_frame_ms\tgpu_frame_ms" };
            var timingSummary = new List<string> { "scene\tattempts\tfeature_disabled\tno_frame\tno_timestamp\tduplicate_or_stale\tzero_gpu\tinvalid_gpu\tpositive_gpu" };
            File.WriteAllText(Path.Combine(directory, "device.txt"),
                $"{Application.unityVersion} | {SystemInfo.graphicsDeviceType} | {SystemInfo.graphicsDeviceName} | {SystemInfo.processorType}\n" +
                $"FrameTimingManager feature: {FrameTimingManager.IsFeatureEnabled()} | Per-render-request GPU time: N/A\n");
            var summary = new List<string> { "scene\twidth\theight\tplayers\tframes\twall_total_ms\twall_p50_ms\twall_p95_ms\twall_p99_ms\tcpu_samples\tcpu_p50_ms\tcpu_p95_ms\tcpu_p99_ms\tgpu_ms" };
            var samples = new List<string> { "scene\tframe\twall_ms\tmain_thread_ms" };
            var cameraMetrics = new List<string>();
            var layout = new List<string>();

            foreach (int count in new[] { 1, 8 })
            {
                yield return SceneManager.LoadSceneAsync("Map01");
                yield return null;
                var command = StartCaptureMatch(count);
                var selection = command.GetComponent<UnitSelection>();
                foreach (var member in command.SquadMembers) selection.SelectSingle(member, true);
                yield return null;
                yield return null;
                var camera = command.GetComponent<RtsInputController>().CameraController;
                Assert.That(camera.ZoomSize, Is.EqualTo(24));
                Assert.That(camera.Pitch, Is.EqualTo(60));
                Assert.That(selection.Selected.Count, Is.EqualTo(count));

                foreach (var size in new[] { new Vector2Int(1920, 1080), new Vector2Int(2560, 1440) })
                {
                    var name = $"{count}-{size.x}";
                    yield return Sample(name, size, command, camera.ViewCamera);
                    Assert.That(command.ActiveEncounter.Actors.All(actor => actor == null || !actor.Enemy), Is.True);
                    CaptureCameraFrame(directory, name, size, command, camera, command.SquadMembers[0], false,
                        new[] { "Map01 Minimap", "Squad Roster HUD", "World Weather Panel", "Combat Inventory Dock" }, cameraMetrics, layout);
                }
            }
            File.WriteAllLines(Path.Combine(directory, "summary.tsv"), summary);
            File.WriteAllLines(Path.Combine(directory, "samples.tsv"), samples);
            if (timingProbe)
            {
                File.WriteAllLines(Path.Combine(directory, "frame-timing-api.tsv"), timingRows);
                File.WriteAllLines(Path.Combine(directory, "frame-timing-api-summary.tsv"), timingSummary);
            }

            IEnumerator Sample(string name, Vector2Int size, UnitCommand command, Camera view)
            {
                const int uiLayer = 5, warmup = 12, frameCount = 48;
                var canvases = Object.FindObjectsByType<Canvas>(FindObjectsSortMode.None)
                    .Where(canvas => canvas.isRootCanvas).Select(canvas => new CanvasState(canvas)).ToArray();
                var target = new RenderTexture(size.x, size.y, 24);
                var oldTarget = view.targetTexture;
                var oldAspect = view.aspect;
                var oldMask = view.cullingMask;
                bool oldEnabled = view.enabled;
                var wall = new List<double>(frameCount);
                var cpu = new List<double>(frameCount);
                string[] timingStatuses = { "feature_disabled", "no_frame", "no_timestamp", "duplicate_or_stale", "zero_gpu", "invalid_gpu", "positive_gpu" };
                var statusCounts = new int[timingStatuses.Length];
                using var recorder = ProfilerRecorder.StartNew(ProfilerCategory.Internal, "Main Thread");
                try
                {
                    Assert.That(target.Create(), Is.True);
                    view.enabled = false;
                    view.targetTexture = target;
                    view.aspect = size.x / (float)size.y;
                    view.cullingMask |= 1 << uiLayer;
                    foreach (var canvas in canvases) canvas.Configure(view, uiLayer, size, command.Display.Scale);
                    Canvas.ForceUpdateCanvases();
                    var request = new RenderPipeline.StandardRequest { destination = target };
                    Assert.That(RenderPipeline.SupportsRenderRequest(view, request), Is.True);
                    for (int index = -warmup; index < frameCount; index++)
                    {
                        long start = Stopwatch.GetTimestamp();
                        RenderPipeline.SubmitRenderRequest(view, request);
                        if (timingProbe && timingFeature) FrameTimingManager.CaptureFrameTimings();
                        yield return null;
                        long end = Stopwatch.GetTimestamp();
                        if (timingProbe)
                        {
                            string status = timingFeature ? "no_frame" : "feature_disabled";
                            var timing = default(FrameTiming);
                            if (timingFeature && FrameTimingManager.GetLatestTimings(1, timings) == 1)
                            {
                                timing = timings[0];
                                ulong stamp = timing.frameStartTimestamp;
                                if (stamp == 0) status = "no_timestamp";
                                else if (stamp <= lastFrameTimestamp) status = "duplicate_or_stale";
                                else
                                {
                                    lastFrameTimestamp = stamp;
                                    status = timing.gpuFrameTime == 0 ? "zero_gpu" :
                                        double.IsFinite(timing.gpuFrameTime) && timing.gpuFrameTime > 0 ? "positive_gpu" : "invalid_gpu";
                                }
                            }
                            if (index >= 0)
                            {
                                var key = Array.IndexOf(timingStatuses, status);
                                statusCounts[key]++;
                                // Unity returns timing for the player loop, with no identity for an explicit render request.
                                string cpuValue = PositiveMs(timing.cpuFrameTime);
                                string gpuValue = status == "positive_gpu" ? PositiveMs(timing.gpuFrameTime) : "N/A";
                                timingRows.Add(FormattableString.Invariant(
                                    $"{name}\t{index + 1}\t{status}\t{timing.frameStartTimestamp}\t{cpuValue}\t{gpuValue}"));
                            }
                        }
                        if (index < 0) continue;
                        double interval = (end - start) * (1000d / Stopwatch.Frequency);
                        wall.Add(interval);
                        long nanoseconds = recorder.Valid && recorder.Count > 0 ? recorder.LastValue : 0;
                        double? mainThread = nanoseconds > 0 ? nanoseconds / 1_000_000d : null;
                        if (mainThread.HasValue) cpu.Add(mainThread.Value);
                        string value = mainThread.HasValue ? FormattableString.Invariant($"{mainThread:F3}") : "N/A";
                        samples.Add(FormattableString.Invariant($"{name}\t{index + 1}\t{interval:F3}\t{value}"));
                    }
                }
                finally
                {
                    foreach (var canvas in canvases) canvas.Restore();
                    view.targetTexture = oldTarget;
                    view.aspect = oldAspect;
                    view.cullingMask = oldMask;
                    view.enabled = oldEnabled;
                    Object.DestroyImmediate(target);
                }
                if (timingProbe) timingSummary.Add($"{name}\t{frameCount}\t" + string.Join("\t", statusCounts));
                double total = wall.Sum();
                wall.Sort();
                cpu.Sort();
                summary.Add(FormattableString.Invariant(
                    $"{name}\t{size.x}\t{size.y}\t{command.SquadMembers.Count}\t{wall.Count}\t{total:F3}\t{Percentiles(wall)}\t{cpu.Count}\t{Percentiles(cpu)}\tN/A"));
            }

            static string PositiveMs(double value) => double.IsFinite(value) && value > 0
                ? FormattableString.Invariant($"{value:F3}") : "N/A";

            static string Percentiles(List<double> sorted) => sorted.Count == 0 ? "N/A\tN/A\tN/A" :
                string.Join("\t", new[] { .50, .95, .99 }.Select(fraction =>
                    FormattableString.Invariant($"{sorted[(int)Math.Ceiling(sorted.Count * fraction) - 1]:F3}")));
        }
    }
}
