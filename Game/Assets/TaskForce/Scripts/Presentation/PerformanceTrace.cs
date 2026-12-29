using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using Unity.Profiling;
using UnityEngine;

namespace TaskForce.Rts
{
    internal sealed class PerformanceTrace : IDisposable
    {
        private const int FrameCapacity = 1_000_000;
        internal const string InteractiveFrameSource = "unity_realtime_foreground_intervals";
        internal const string ForegroundGpuSource = "unity_frame_timing_foreground";

        private const int PopulationCpuLimitMs = 1000;
        private const double PopulationMaxAgeSeconds = 2;
        private static readonly int[] PopulationUpperBounds = { 500, 1000, 2500, 5000, 7500, int.MaxValue };
        private static readonly ProfilerMarker CsvMarker = new("TaskForce.QA.TraceCsv");

        [Serializable]
        internal sealed class PopulationCpuBand
        {
            public int min, max, samples, aboveLimitSamples;
            public int p50UpperMs, p95UpperMs, p99UpperMs;
            public double maxSnapshotAgeSeconds;
        }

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
            public int livePickups = -1, peakLivePickups = -1, drawnPickupMarkers = -1, pickupMarkerAgeFrames = -1;
            public long livePickupUnits = -1;
            public int requestedLoad, instantiatedLoad, rendererObjects, agentsOnNavMesh, pathsAccepted;
            public int activeVisualObjects, verifiedRenderedObjects = -1, gpuTimingSamples;
            public PopulationCpuBand[] cpuPopulationBands;
            public int cpuPopulationUnclassifiedSamples, cpuPopulationBucketLimitMs;
            public string cpuPopulationSource;
            public double cpuPopulationMaxAgeSeconds;
        }

        private readonly List<double> frames = new(8192);
        private readonly string directory;
        private readonly StreamWriter csv;
        private double totalMs, gpuTotalMs;
        private readonly int[,] populationHistogram = new int[PopulationUpperBounds.Length, PopulationCpuLimitMs + 2];
        private int populationBand = -1;
        private double populationSnapshotSeconds;
        private double previousInteractiveFrame = double.NaN;
        private ulong lastTimingTimestamp;
        private bool completed;
        internal Summary Report { get; }
        internal bool StopRequested => File.Exists(Path.Combine(directory, "stop.request"));

        internal PerformanceTrace(string directory, Summary report)
        {
            this.directory = directory;
            Report = report;
            report.cpuPopulationSource = "last_active_npc_snapshot";
            report.cpuPopulationMaxAgeSeconds = PopulationMaxAgeSeconds;
            report.cpuPopulationBucketLimitMs = PopulationCpuLimitMs;
            report.cpuPopulationBands = new PopulationCpuBand[PopulationUpperBounds.Length];
            for (int i = 0; i < report.cpuPopulationBands.Length; i++)
            {
                report.cpuPopulationBands[i] = new PopulationCpuBand
                {
                    min = i == 0 ? 0 : PopulationUpperBounds[i - 1] + 1,
                    max = PopulationUpperBounds[i] == int.MaxValue ? -1 : PopulationUpperBounds[i]
                };
            }
            Directory.CreateDirectory(directory);
            csv = new StreamWriter(new FileStream(Path.Combine(directory, "trace.csv"), FileMode.CreateNew, FileAccess.Write, FileShare.Read));
            try
            {
                csv.WriteLine("type,real_seconds,game_seconds,detail,observed_frames,cpu_samples,unity_allocated_bytes,managed_bytes,gc_allocated_sampled_bytes,gc_allocation_samples,gc_gen0,gc_gen1,gc_gen2,active_squad,active_npc,pooled_npc,wave_planned,wave_created,roaming_planned,roaming_created,live_pickups,live_pickup_units,drawn_pickup_markers,pickup_marker_age_frames");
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
            double age = Report.realSeconds - populationSnapshotSeconds;
            if (populationBand < 0 || !double.IsFinite(age) || age < 0 || age > PopulationMaxAgeSeconds)
            {
                Report.cpuPopulationUnclassifiedSamples++;
                return;
            }
            int upperMs = cpuNs > PopulationCpuLimitMs * 1_000_000L
                ? PopulationCpuLimitMs + 1 : (int)((cpuNs + 999_999L) / 1_000_000L);
            populationHistogram[populationBand, upperMs]++;
            var band = Report.cpuPopulationBands[populationBand];
            band.samples++;
            if (upperMs > PopulationCpuLimitMs) band.aboveLimitSamples++;
            band.maxSnapshotAgeSeconds = Math.Max(band.maxSnapshotAgeSeconds, age);
        }

        internal void ObservePopulationSnapshot(int activeNpc)
        {
            populationBand = -1;
            if (activeNpc < 0 || !double.IsFinite(Report.realSeconds) || Report.realSeconds < 0) return;
            populationSnapshotSeconds = Report.realSeconds;
            for (int i = 0; i < PopulationUpperBounds.Length; i++)
            {
                if (activeNpc > PopulationUpperBounds[i]) continue;
                populationBand = i;
                break;
            }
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
            using var measurement = CsvMarker.Auto();
            csv.WriteLine(FormattableString.Invariant(
                $"{kind},{Report.realSeconds:F6},{Report.gameEndSeconds:F6},{CsvField(detail)}{EmptySampleColumns}"));
        }

        private static readonly string EmptySampleColumns = new(',', 20);

        private static string CsvField(string value) => "\"" + (value ?? "").Replace("\"", "\"\"") + "\"";

        internal void Sample(string kind = "sample", string detail = null)
        {
            using var measurement = CsvMarker.Auto();
            var r = Report;
            r.peakActiveNpc = Math.Max(r.peakActiveNpc, r.activeNpc);
            csv.WriteLine(string.Join(",", new[]
            {
                kind, r.realSeconds.ToString("F6", CultureInfo.InvariantCulture),
                r.gameEndSeconds.ToString("F6", CultureInfo.InvariantCulture), detail == null ? "" : CsvField(detail),
                Number(r.observedFrames), Number(r.cpuSamples), Number(r.allocatedBytes), Number(r.managedBytes),
                Number(r.gcAllocatedSampledBytes), Number(r.gcAllocationSamples), Number(r.gen0Collections),
                Number(r.gen1Collections), Number(r.gen2Collections), Number(r.activeSquad),
                Number(r.activeNpc), Number(r.pooledNpc), Number(r.wavePlanned), Number(r.waveCreated),
                Number(r.roamingPlanned), Number(r.roamingCreated), Number(r.livePickups), Number(r.livePickupUnits),
                Number(r.drawnPickupMarkers), Number(r.pickupMarkerAgeFrames)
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
            for (int i = 0; i < Report.cpuPopulationBands.Length; i++)
            {
                var band = Report.cpuPopulationBands[i];
                band.p50UpperMs = PopulationPercentile(i, band.samples, .50);
                band.p95UpperMs = PopulationPercentile(i, band.samples, .95);
                band.p99UpperMs = PopulationPercentile(i, band.samples, .99);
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
        private int PopulationPercentile(int band, int samples, double quantile)
        {
            if (samples == 0) return 0;
            int rank = (int)Math.Ceiling(samples * quantile);
            for (int upperMs = 1; upperMs <= PopulationCpuLimitMs; upperMs++)
            {
                rank -= populationHistogram[band, upperMs];
                if (rank <= 0) return upperMs;
            }
            return PopulationCpuLimitMs + 1;
        }

        public void Dispose() => csv.Dispose();
    }
}
