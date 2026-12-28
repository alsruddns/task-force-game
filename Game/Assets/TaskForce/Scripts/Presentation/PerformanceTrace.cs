using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using UnityEngine;

namespace TaskForce.Rts
{
    internal sealed class PerformanceTrace : IDisposable
    {
        private const int FrameCapacity = 1_000_000;
        internal const string InteractiveFrameSource = "unity_realtime_foreground_intervals";
        internal const string ForegroundGpuSource = "unity_frame_timing_foreground";

        [Serializable]
        internal sealed class Summary
        {
            public int schemaVersion = 2, seed, logicalProcessors, systemMemoryMiB, width, height, squadSize;
            public string build, version, unity, os, cpu, graphicsApi, gpu, mode, difficulty, startedUtc, endedUtc, ending;
            public string cpuMetric = "Unity ProfilerRecorder Main Thread (ns converted to ms)";
            public string gpuFrameMs = "N/A", fps = "N/A", fpsSource, gpuTimingSource, endingStatus, matchOutcome;
            public int frameTimingSamples, fpsSamples, peakActiveNpc, matchFinalWave;
            public double realSeconds, gameStartSeconds, gameEndSeconds, interactiveFrameSeconds, interactiveFrameMeanMs;
            public GameGraphicsRuntime.GraphicsObservation graphicsAtStart, graphicsAtEnd;
            public CameraSceneOptions cameraSceneAtStart, cameraSceneAtEnd;
            public float sunIntensityAtStart, sunIntensityAtEnd;
            public int observedFrames, cpuSamples, cpuDropped;
            public double cpuMeanMs, cpuP50Ms, cpuP95Ms, cpuP99Ms;
            public long allocatedBytes, managedBytes, gcAllocatedSampledBytes;
            public int gcAllocationSamples, gen0Collections, gen1Collections, gen2Collections;
            public int activeSquad, activeNpc, pooledNpc, wavePlanned, waveCreated, roamingPlanned, roamingCreated;
            public int requestedLoad, instantiatedLoad, rendererObjects, agentsOnNavMesh, pathsAccepted;
            public int activeVisualObjects, verifiedRenderedObjects = -1, gpuTimingSamples;
        }

        private readonly List<double> frames = new(8192);
        private readonly string directory;
        private readonly StreamWriter csv;
        private double totalMs, gpuTotalMs;
        private double previousInteractiveFrame = double.NaN;
        private ulong lastTimingTimestamp;
        private bool completed;
        internal Summary Report { get; }
        internal bool StopRequested => File.Exists(Path.Combine(directory, "stop.request"));

        internal PerformanceTrace(string directory, Summary report)
        {
            this.directory = directory;
            Report = report;
            Directory.CreateDirectory(directory);
            csv = new StreamWriter(new FileStream(Path.Combine(directory, "trace.csv"), FileMode.CreateNew, FileAccess.Write, FileShare.Read));
            try
            {
                csv.WriteLine("type,real_seconds,game_seconds,detail,observed_frames,cpu_samples,unity_allocated_bytes,managed_bytes,gc_allocated_sampled_bytes,gc_allocation_samples,gc_gen0,gc_gen1,gc_gen2,active_squad,active_npc,pooled_npc,wave_planned,wave_created,roaming_planned,roaming_created");
                csv.Flush();
            }
            catch
            {
                csv.Dispose();
                throw;
            }
        }

        internal void Frame(long cpuNs, long gcBytes)
        {
            Report.observedFrames++;
            if (gcBytes >= 0)
            {
                Report.gcAllocatedSampledBytes += gcBytes;
                Report.gcAllocationSamples++;
            }
            if (cpuNs <= 0) return;
            if (frames.Count == FrameCapacity)
            {
                Report.cpuDropped++;
                return;
            }
            double ms = cpuNs / 1_000_000d;
            totalMs += ms;
            frames.Add(ms);
            Report.cpuSamples++;
        }

        internal bool RecordInteractiveFrame(double wallSeconds, bool eligible)
        {
            if (!eligible || !double.IsFinite(wallSeconds) || wallSeconds < 0)
            {
                BreakInteractiveTiming();
                return false;
            }

            double seconds = wallSeconds - previousInteractiveFrame;
            previousInteractiveFrame = wallSeconds;
            if (!double.IsFinite(seconds) || seconds <= 0) return false;
            Report.interactiveFrameSeconds += seconds;
            Report.fpsSamples++;
            return true;
        }

        internal void BreakInteractiveTiming() => previousInteractiveFrame = double.NaN;

        internal void UnityFrameTiming(ulong timestamp, double cpuMs, double gpuMs)
        {
            if (timestamp == 0 || timestamp <= lastTimingTimestamp) return;
            lastTimingTimestamp = timestamp;
            bool gpuValid = double.IsFinite(gpuMs) && gpuMs > 0;
            if (gpuValid || (double.IsFinite(cpuMs) && cpuMs > 0)) Report.frameTimingSamples++;
            if (!gpuValid) return;
            gpuTotalMs += gpuMs;
            Report.gpuTimingSamples++;
        }

        internal void Event(string kind, string detail)
        {
            csv.WriteLine(FormattableString.Invariant(
                $"{kind},{Report.realSeconds:F6},{Report.gameEndSeconds:F6},{CsvField(detail)}{EmptySampleColumns}"));
        }

        private const string EmptySampleColumns = ",,,,,,,,,,,,,,,,";

        private static string CsvField(string value) => "\"" + (value ?? "").Replace("\"", "\"\"") + "\"";

        internal void Sample()
        {
            var r = Report;
            r.peakActiveNpc = Math.Max(r.peakActiveNpc, r.activeNpc);
            csv.WriteLine(string.Join(",", new[]
            {
                "sample", r.realSeconds.ToString("F6", CultureInfo.InvariantCulture),
                r.gameEndSeconds.ToString("F6", CultureInfo.InvariantCulture), "",
                Number(r.observedFrames), Number(r.cpuSamples), Number(r.allocatedBytes), Number(r.managedBytes),
                Number(r.gcAllocatedSampledBytes), Number(r.gcAllocationSamples), Number(r.gen0Collections),
                Number(r.gen1Collections), Number(r.gen2Collections), Number(r.activeSquad),
                Number(r.activeNpc), Number(r.pooledNpc), Number(r.wavePlanned), Number(r.waveCreated),
                Number(r.roamingPlanned), Number(r.roamingCreated)
            }));
            csv.Flush();
        }

        private static string Number(long value) => value.ToString(CultureInfo.InvariantCulture);

        internal void Finish(string ending)
        {
            if (completed) return;
            Report.ending = ending;
            Report.endingStatus = ending switch
            {
                "match_ended" => "match_resolved",
                "stop_requested" or "application_quit" or "scene_closed" or "match_left" => "capture_stopped_early",
                _ => null
            };
            if (Report.fpsSamples > 0)
            {
                Report.fpsSource = InteractiveFrameSource;
                Report.interactiveFrameMeanMs = 1000 * (Report.interactiveFrameSeconds / Report.fpsSamples);
                Report.fps = (Report.fpsSamples / Report.interactiveFrameSeconds).ToString("F6", CultureInfo.InvariantCulture);
            }
            if (Report.gpuTimingSamples > 0)
            {
                Report.gpuTimingSource = ForegroundGpuSource;
                Report.gpuFrameMs = (gpuTotalMs / Report.gpuTimingSamples).ToString("F6", CultureInfo.InvariantCulture);
            }
            Report.endedUtc = DateTime.UtcNow.ToString("O", CultureInfo.InvariantCulture);
            if (frames.Count > 0)
            {
                frames.Sort();
                Report.cpuMeanMs = totalMs / frames.Count;
                Report.cpuP50Ms = Percentile(.50);
                Report.cpuP95Ms = Percentile(.95);
                Report.cpuP99Ms = Percentile(.99);
            }
            Event("end", ending);
            Sample();
            csv.Dispose();
            string path = Path.Combine(directory, "summary.json");
            string temporary = path + ".tmp";
            File.WriteAllText(temporary, JsonUtility.ToJson(Report, prettyPrint: true));
            File.Move(temporary, path);
            completed = true;
        }

        private double Percentile(double fraction) => frames[(int)Math.Ceiling(frames.Count * fraction) - 1];
        public void Dispose() => csv.Dispose();
    }
}
