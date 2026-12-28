#if UNITY_EDITOR || DEVELOPMENT_BUILD
using System;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using UnityEngine;
using UnityEngine.Rendering;
using Debug = UnityEngine.Debug;

namespace TaskForce.Rts
{
    // Used only by the dedicated diagnostic scene. No encounter, profile or settlement store.
    public sealed class RealTimeEvacuationDiagnostic : MonoBehaviour
    {
        [SerializeField] private Map01Layout layout;
        private const int Seed = 3112;
        private const double ClockTolerance = 5;
        private readonly Stopwatch wall = new();
        private readonly EvacuationMemberResult[] roster =
        {
            new(1, "fixture", "Fixture", EvacuationMemberState.Missing, 1, 0, 0)
        };
        private string output;
        private StreamWriter trace;
        private MapEvacuation evacuation;
        private WorldClock world;
        private EvacuationPhase shownPhase;
        private int revealed, arrived, closed, finishSignals, restored;
        private double simulation, nextHeartbeat, nextStopCheck;
        private double firstRestore, secondRestore, expectedStop;
        private bool preflight, started, completed;

        [Serializable]
        private struct TimerSnapshot
        {
            public MapEvacuationState evacuation;
            public WorldTimeState world;
        }

        internal void Configure(Map01Layout map) => layout = map;

        private void Start()
        {
            try
            {
                string[] args = Environment.GetCommandLineArgs();
                int path = Array.IndexOf(args, "-tfCore20DOutput");
                Require(Application.isBatchMode && SystemInfo.graphicsDeviceType == GraphicsDeviceType.Null &&
                    path >= 0 && path + 1 < args.Length && Path.IsPathFullyQualified(args[path + 1]),
                    "A dedicated headless run and a new absolute output directory are required.");
                output = args[path + 1];
                Require(!Directory.Exists(output), "Output directory already exists.");
                Directory.CreateDirectory(output);
                trace = new StreamWriter(Path.Combine(output, "timeline.tsv")) { AutoFlush = true };
                trace.WriteLine("event\twall_s\tsimulation_s\tevacuation_s\tworld_cycle_s\tphase\tsite\tcan_board\tseconds_left\tfinish_signals");
                preflight = Array.IndexOf(args, "-tfCore20DPreflight") >= 0;
                var schedule = preflight
                    ? new MapEvacuationSettings { revealSeconds = 3, arrivalSeconds = 6, closeSeconds = 9 }
                    : layout.evacuation;
                Require(preflight || (schedule.revealSeconds == 2700 && schedule.arrivalSeconds == 3000 &&
                    schedule.closeSeconds == 3300), "Map01 timeline changed.");
                var candidate = new System.Random(Seed).Next(layout.rescueCandidates.Length);
                var point = layout.rescueCandidates[candidate];
                evacuation = new MapEvacuation(schedule, new Vector3(point.x, 0, point.y), Map01Layout.RescueId(candidate));
                world = NewWorld();
                firstRestore = preflight ? 2 : 1650;
                secondRestore = preflight ? 4 : 2880;
                expectedStop = schedule.closeSeconds + 5;
                Application.targetFrameRate = 12;
                Require(Time.timeScale == 1, "Expected timeScale=1.");
                Trace(preflight ? "preflight_seed_3112" : "started_seed_3112");
                wall.Start();
            }
            catch (Exception error) { Stop(2, error.Message); }
        }

        private WorldClock NewWorld() => new(layout.worldTime, new System.Random(Seed ^ 0x3a6d19));

        private void Update()
        {
            if (completed || trace == null) return;
            try
            {
                if (!started) { started = true; wall.Restart(); return; }
                double actual = wall.Elapsed.TotalSeconds;
                if (actual >= nextStopCheck)
                {
                    nextStopCheck = actual + 1;
                    if (File.Exists(Path.Combine(output, "stop.request")))
                    {
                        WriteSnapshot("stopped");
                        Stop(3, "Stopped by request; partial diagnostic recorded.");
                        return;
                    }
                }
                Require(Time.timeScale == 1 && actual <= expectedStop + 10, "Time scale changed or diagnostic overran.");
                simulation += Time.deltaTime;
                world.Advance(evacuation.Advance(Time.deltaTime));
                Require(Math.Abs(actual - simulation) <= ClockTolerance, "Wall and simulation clocks diverged.");
                if (evacuation.Phase != shownPhase && !evacuation.DeadlineReached)
                {
                    shownPhase = evacuation.Phase;
                    if (shownPhase == EvacuationPhase.Incoming && evacuation.VisibleSite.HasValue && !evacuation.CanBoard)
                    { revealed++; Trace("revealed"); }
                    else if (shownPhase == EvacuationPhase.Boarding && evacuation.CanBoard)
                    { arrived++; Trace("arrived"); }
                    else throw new InvalidOperationException("Unexpected visible evacuation state.");
                }
                if (evacuation.DeadlineReached && evacuation.Result == null)
                {
                    Require(!evacuation.CanBoard, "Boarding enabled at the deadline.");
                    closed++;
                    Trace("closed");
                }
                if (evacuation.TryFinish(hasLivingUnboarded: true, roster))
                {
                    Require(evacuation.DeadlineReached, "Premature finish signal.");
                    finishSignals++;
                    Trace("finish_signal");
                }
                if ((restored == 0 && simulation >= firstRestore) || (restored == 1 && simulation >= secondRestore))
                    RestoreSnapshot();
                if (actual >= nextHeartbeat)
                {
                    nextHeartbeat = actual + (preflight ? 2 : 300);
                    Trace("heartbeat");
                }
                if (actual >= expectedStop && simulation >= expectedStop)
                {
                    Require(revealed == 1 && arrived == 1 && closed == 1 && finishSignals == 1 && restored == 2 &&
                        evacuation.Phase == EvacuationPhase.Ended, "Missing or repeated transition.");
                    WriteSnapshot("finished");
                    Stop(0, "Completed all real-time diagnostic checks.");
                }
            }
            catch (Exception error) { Stop(2, error.Message); }
            // Headless frame pacing can ignore targetFrameRate; keep this isolated process low-load.
            System.Threading.Thread.Sleep(60);
        }

        private string WriteSnapshot(string label)
        {
            string path = Path.Combine(output, label + ".json");
            File.WriteAllText(path + ".tmp", JsonUtility.ToJson(new TimerSnapshot
                { evacuation = evacuation.Snapshot, world = world.Snapshot }, prettyPrint: true));
            File.Move(path + ".tmp", path);
            return path;
        }

        private void RestoreSnapshot()
        {
            var before = evacuation.Snapshot;
            var clock = world.Snapshot;
            var saved = JsonUtility.FromJson<TimerSnapshot>(File.ReadAllText(WriteSnapshot("checkpoint-" + (restored + 1))));
            Require(saved.evacuation.version == MapEvacuationState.CurrentVersion && !saved.evacuation.ended &&
                saved.evacuation.site == before.site && saved.evacuation.siteId == before.siteId &&
                Math.Abs(saved.evacuation.elapsed - before.elapsed) < .001, "Evacuation checkpoint changed.");
            var resumed = new MapEvacuation(saved.evacuation.settings, saved.evacuation.site, saved.evacuation.siteId);
            resumed.Advance(saved.evacuation.elapsed);
            var resumedClock = NewWorld();
            Require(resumed.Phase == evacuation.Phase && resumed.VisibleSiteId == evacuation.VisibleSiteId &&
                resumedClock.TryRestore(saved.world) && Math.Abs(clock.cycleSeconds - resumedClock.Snapshot.cycleSeconds) < .001,
                "Timer restore changed the current state.");
            world = resumedClock;
            evacuation = resumed;
            restored++;
            Trace("restored_" + restored);
        }

        private void Trace(string name)
        {
            trace.WriteLine(string.Format(CultureInfo.InvariantCulture, "{0}\t{1:F6}\t{2:F6}\t{3:F6}\t{4:F6}\t{5}\t{6}\t{7}\t{8:F6}\t{9}",
                name, wall.Elapsed.TotalSeconds, simulation, evacuation.Elapsed, world.Snapshot.cycleSeconds,
                evacuation.Phase, evacuation.VisibleSiteId ?? "-", evacuation.CanBoard, evacuation.SecondsLeft, finishSignals));
        }

        private static void Require(bool valid, string message)
        {
            if (!valid) throw new InvalidOperationException(message);
        }

        private void Stop(int code, string message)
        {
            completed = true;
            if (trace != null && evacuation != null) Trace("exit_" + code);
            trace?.Dispose();
            Debug.Log($"TFCORE20D: {message} code={code}.");
            Application.Quit(code);
        }
    }
}
#endif
