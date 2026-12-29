using System;
using System.IO;
using Unity.Profiling;
using UnityEngine;
using UnityEngine.Profiling;
using UnityEngine.Rendering;

namespace TaskForce.Rts
{
    internal sealed class Map01PerformanceMonitor : MonoBehaviour
    {
        private static int activeCaptures;
        internal static bool ProfilingCaptureActive => activeCaptures > 0;
        private UnitCommand command;
        private Encounter encounter;
        private FarmSession farm;
        private PlayerMatchSaves saves;
        private string directory, build;
        private bool smoke, live, interactivePlayer, applicationPaused;
        private int captureFrames;
        private PerformanceTrace trace;
        private ProfilerRecorder cpu, gc;
        private FrameTiming[] renderTiming;
        private double start, nextSample;
        private int gc0, gc1, gc2;
        private (WeatherCycle.RadioMessageKind Kind, int Interval) weatherRadio;
        private string regionalWarning;
        private int waveNotice, wave;
        private EvacuationPhase? rescuePhase;
        private bool settlementLogged;
        internal bool Ended { get; private set; }
        internal bool Failed { get; private set; }

        internal void Configure(UnitCommand commands, string output, string buildId, bool smallSmoke, bool realTime = false,
            bool interactiveQa = false)
        {
            command = commands;
            directory = output;
            build = buildId;
            smoke = smallSmoke;
            live = realTime;
            interactivePlayer = interactiveQa && !smoke && !live && !Application.isBatchMode && !Application.isEditor &&
                SystemInfo.graphicsDeviceType != GraphicsDeviceType.Null;
            saves = command.PlayerSaves;
            saves.Saved += OnSaved;
        }

        private void LateUpdate()
        {
            if (Ended || command == null) return;
            try
            {
                if (trace == null)
                {
                    if (command.ActiveEncounter?.IsProductionSurvival == true) Begin(command.ActiveEncounter);
                    return;
                }
                SetClocks();
                trace.Frame(Value(cpu), Value(gc));
                if (interactivePlayer) RecordForegroundTiming();
                ObserveEvents();
                if (trace.Report.realSeconds >= nextSample)
                {
                    Sample();
                    nextSample = trace.Report.realSeconds + 1;
                    if (trace.StopRequested) Stop("stop_requested");
                }
                if (trace != null && encounter.MatchEnded) Stop("match_ended");
                else if (trace != null && command.ActiveEncounter != encounter) Stop("match_left");
            }
            catch (IOException error) { Fail(error); }
            catch (UnauthorizedAccessException error) { Fail(error); }
        }

        private void Begin(Encounter active)
        {
            encounter = active;
            start = Time.realtimeSinceStartupAsDouble;
            gc0 = GC.CollectionCount(0);
            gc1 = GC.CollectionCount(1);
            gc2 = GC.CollectionCount(2);
            bool graphics = SystemInfo.graphicsDeviceType != GraphicsDeviceType.Null;
            if (interactivePlayer && FrameTimingManager.IsFeatureEnabled()) renderTiming = new FrameTiming[1];
            trace = new PerformanceTrace(directory, new PerformanceTrace.Summary
            {
                seed = active.DiagnosticSeed,
                build = build,
                version = Application.version,
                unity = Application.unityVersion,
                os = SystemInfo.operatingSystem,
                cpu = SystemInfo.processorType,
                logicalProcessors = SystemInfo.processorCount,
                systemMemoryMiB = SystemInfo.systemMemorySize,
                graphicsApi = SystemInfo.graphicsDeviceType.ToString(),
                gpu = graphics ? SystemInfo.graphicsDeviceName : "N/A",
                width = graphics ? Screen.width : 0,
                height = graphics ? Screen.height : 0,
                mode = smoke ? "bounded_headless_smoke" : live ? "map01_realtime_scripted" : "map01_survival",
                difficulty = active.Difficulty.ToString(),
                squadSize = command.SquadMembers.Count,
                startedUtc = DateTime.UtcNow.ToString("O"),
                gameStartSeconds = active.StatisticsTime,
                graphicsAtStart = GameGraphicsRuntime.Observe(command.Display.Graphics),
                cameraSceneAtStart = command.Display.CameraScene,
                sunIntensityAtStart = command.DiagnosticSunIntensity
            });
            activeCaptures++;
            encounter.CapturePickupMarkers = graphics && !Application.isBatchMode;
            farm = encounter.Farming;
            if (farm != null) farm.RoundBoundary += OnFarmRoundBoundary;
            cpu = ProfilerRecorder.StartNew(ProfilerCategory.Internal, "Main Thread");
            gc = ProfilerRecorder.StartNew(ProfilerCategory.Memory, "GC Allocated In Frame");
            SetClocks();
            trace.Event("begin", trace.Report.mode);
            ObserveEvents();
            Sample();
            nextSample = 1;
        }

        internal static bool CanSampleForeground(bool focused, bool activeMatch, bool sameResolution, float timeScale, float captureDelta) =>
            focused && activeMatch && sameResolution && timeScale == 1 && captureDelta == 0;

        private void RecordForegroundTiming()
        {
            bool eligible = CanSampleForeground(Application.isFocused && !applicationPaused,
                command.ActiveEncounter == encounter && command.AcceptsWorldInput,
                trace.Report.width > 0 && trace.Report.height > 0 &&
                    Screen.width == trace.Report.width && Screen.height == trace.Report.height,
                Time.timeScale, Time.captureDeltaTime);
            if (!trace.RecordInteractiveFrame(Time.realtimeSinceStartupAsDouble, eligible))
            {
                captureFrames = 0;
                return;
            }
            if (renderTiming == null) return;
            FrameTimingManager.CaptureFrameTimings();
            // GPU timing arrives several frames late. Do not read across a focus or pause gap.
            if (captureFrames < 5) captureFrames++;
            if (captureFrames < 5 || FrameTimingManager.GetLatestTimings(1, renderTiming) != 1) return;
            var timing = renderTiming[0];
            trace.UnityFrameTiming(timing.frameStartTimestamp, timing.cpuFrameTime, timing.gpuFrameTime);
        }

        private void OnApplicationFocus(bool focused)
        {
            if (!focused) InterruptForegroundTiming();
        }

        private void OnApplicationPause(bool paused)
        {
            applicationPaused = paused;
            if (paused) InterruptForegroundTiming();
        }

        private void InterruptForegroundTiming()
        {
            trace?.BreakInteractiveTiming();
            captureFrames = 0;
        }

        private static long Value(ProfilerRecorder recorder) => recorder.Valid && recorder.Count > 0 ? recorder.LastValue : -1;

        private void SetClocks()
        {
            trace.Report.realSeconds = Time.realtimeSinceStartupAsDouble - start;
            trace.Report.gameEndSeconds = encounter.StatisticsTime;
        }

        private void Sample(bool write = true)
        {
            var report = trace.Report;
            report.graphicsAtEnd = GameGraphicsRuntime.Observe(command.Display.Graphics);
            report.cameraSceneAtEnd = command.Display.CameraScene;
            report.sunIntensityAtEnd = command.DiagnosticSunIntensity;
            report.allocatedBytes = Profiler.GetTotalAllocatedMemoryLong();
            report.managedBytes = Profiler.GetMonoUsedSizeLong();
            report.gen0Collections = GC.CollectionCount(0) - gc0;
            report.gen1Collections = GC.CollectionCount(1) - gc1;
            report.gen2Collections = GC.CollectionCount(2) - gc2;
            encounter.ReadDiagnosticPopulation(out report.activeSquad, out report.activeNpc, out report.pooledNpc);
            encounter.ReadDiagnosticPickups(out report.livePickups, out report.livePickupUnits,
                out report.drawnPickupMarkers, out report.pickupMarkerAgeFrames);
            report.peakLivePickups = Math.Max(report.peakLivePickups, report.livePickups);
            if (write) trace.ObservePopulationSnapshot(report.activeNpc);
            report.wavePlanned = encounter.SurvivalWaves?.Planned.Total ?? 0;
            report.waveCreated = encounter.SurvivalWaves?.Generated.Total ?? 0;
            report.roamingPlanned = encounter.Roaming?.Planned ?? 0;
            report.roamingCreated = encounter.Roaming?.Created ?? 0;
            if (write) trace.Sample();
        }

        private void ObserveEvents()
        {
            var radio = encounter.Weather?.Radio ?? default;
            var radioKey = (radio.Kind, radio.Interval);
            if (radioKey != weatherRadio && radio.Kind != WeatherCycle.RadioMessageKind.None)
                trace.Event("weather_radio", $"{radio.Kind}:{radio.Weather.Kind}");
            weatherRadio = radioKey;

            var warning = encounter.Weather?.Warning ?? default;
            if (warning.RegionId != regionalWarning && warning.RegionId != null)
                trace.Event("regional_warning", warning.RegionId);
            regionalWarning = warning.RegionId;

            var notice = encounter.SurvivalWaves?.Notice;
            if (notice.HasValue && notice.Value.Wave != waveNotice)
            {
                waveNotice = notice.Value.Wave;
                trace.Event("wave_notice", waveNotice.ToString());
            }
            int currentWave = encounter.SurvivalWaves?.Wave ?? 0;
            if (currentWave != wave)
            {
                wave = currentWave;
                trace.Event("wave_started", wave.ToString());
            }

            var phase = encounter.Evacuation?.Phase;
            if (phase != rescuePhase)
            {
                rescuePhase = phase;
                trace.Event("rescue_phase", phase?.ToString());
            }
            if (!settlementLogged && encounter.CompletedSurvival != null)
            {
                settlementLogged = true;
                var result = encounter.Evacuation.Result;
                var recorded = encounter.CompletedSurvival;
                trace.Report.matchOutcome = recorded.outcome.ToString();
                trace.Report.matchFinalWave = recorded.finalWave;
                trace.Event("settlement", $"{recorded.outcome}; extracted={result.Extracted}; dead={result.Dead}; " +
                    $"missing={result.Missing}; finalWave={recorded.finalWave}; applied={encounter.Settlement != null}");
            }
        }

        internal void InputEvent(string detail)
        {
            if (trace == null) return;
            try
            {
                SetClocks();
                trace.Event("scripted_input", detail);
            }
            catch (IOException error) { Fail(error); }
            catch (UnauthorizedAccessException error) { Fail(error); }
        }

        private void OnFarmRoundBoundary(int seconds, bool after)
        {
            if (trace == null) return;
            try
            {
                SetClocks();
                Sample(write: false);
                var (attempts, piles, units, firstRecordedCycle) = farm.ReadScheduledLootTotals();
                string history = firstRecordedCycle switch { -1 => "unavailable", 0 => "full", _ => "partial" };
                trace.Sample(after ? "farm_round_after" : "farm_round_before", FormattableString.Invariant(
                    $"scheduled_seconds={seconds}; round={farm.DiagnosticRoundTag(seconds)}; cycle={farm.Cycles + (after ? 0 : 1)}; scheduled_attempts={attempts}; scheduled_piles={piles}; scheduled_units={units}; scheduled_history={history}; first_recorded_cycle={firstRecordedCycle}"));
            }
            catch (IOException error) { Fail(error); }
            catch (UnauthorizedAccessException error) { Fail(error); }
        }

        private void OnSaved(Encounter savedMatch, MatchSaveType type)
        {
            if (trace == null || savedMatch != encounter) return;
            try
            {
                SetClocks();
                trace.Event("save_written", type.ToString());
            }
            catch (IOException error) { Fail(error); }
            catch (UnauthorizedAccessException error) { Fail(error); }
        }

        internal void Stop(string reason)
        {
            if (trace == null || Ended) return;
            try
            {
                SetClocks();
                Sample(write: false);
                trace.Finish(reason);
            }
            catch (IOException error) { Fail(error); }
            catch (UnauthorizedAccessException error) { Fail(error); }
            finally { Close(); }
        }

        private void Fail(Exception error)
        {
            Failed = true;
            Debug.LogWarning("Map01 performance recording ended: " + error.Message);
            Close();
        }

        private void Close()
        {
            if (Ended) return;
            Ended = true;
            if (saves != null) saves.Saved -= OnSaved;
            if (farm != null) farm.RoundBoundary -= OnFarmRoundBoundary;
            if (encounter != null) encounter.CapturePickupMarkers = false;
            cpu.Dispose();
            gc.Dispose();
            if (trace != null) activeCaptures--;
            try { trace?.Dispose(); }
            catch (IOException error) { Debug.LogWarning("Map01 performance trace flush: " + error.Message); }
            trace = null;
        }

        private void OnApplicationQuit() => Stop("application_quit");
        private void OnDestroy()
        {
            Stop("scene_closed");
            Close();
        }
    }
}
