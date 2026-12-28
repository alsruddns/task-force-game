using System;
using System.Collections;
using System.IO;
using System.Linq;
using UnityEngine;
using UnityEngine.Rendering;

namespace TaskForce.Rts
{
    public sealed partial class Map01Probe
    {
#if TF_INTERNAL_QA
        private const bool QaPerformanceBuild = true;
#else
        private const bool QaPerformanceBuild = false;
#endif
        private const string QaPerformanceFlag = "-tfQaPerformance";
        private static bool PerformanceRequested => PerformanceEnabled(Environment.GetCommandLineArgs(), QaPerformanceBuild);

        internal static bool PerformanceEnabled(string[] args, bool internalQa) =>
            (internalQa && args.Contains(QaPerformanceFlag)) ||
            (args.Contains("-tfPerformance") &&
                (args.Contains("-tfPerformanceSmoke") || args.Contains("-tfPerformanceLive")));

        private IEnumerator RunPerformancePlayer()
        {
            yield return null;
            var args = Environment.GetCommandLineArgs();
            bool qa = QaPerformanceBuild && args.Contains(QaPerformanceFlag);
            bool smoke = args.Contains("-tfPerformanceSmoke");
            bool live = args.Contains("-tfPerformanceLive");
            if (qa && !args.Contains("-tfPerformanceOutput"))
            {
                args = args.Concat(new[]
                {
                    "-tfPerformanceOutput", Path.Combine(Application.persistentDataPath, "QA-Performance"),
                    "-tfPerformanceBuild", Application.buildGUID,
                    "-tfPerformanceRun", DateTime.UtcNow.ToString("yyyyMMdd-HHmmss") + "-" + Guid.NewGuid().ToString("N")[..8]
                }).ToArray();
            }
            if (TraitProfile.RegularProfileAllowed || (Application.isBatchMode && !smoke && !live) || (smoke && live) ||
                ((smoke || live) && (!Application.isBatchMode || SystemInfo.graphicsDeviceType != GraphicsDeviceType.Null)) ||
                (live && Time.timeScale != 1) ||
                ((!qa || smoke || live) && !int.TryParse(PerformanceArg(args, "-tfFarmSeed"), out _)) ||
                !TryPerformanceDirectory(args, out string folder, out string build))
            {
                Debug.LogError("Map01 diagnostics require a new run directory, explicit seed/build, and headless batch mode for bounded smoke.");
                Application.Quit(2);
                yield break;
            }

            var command = GetComponent<UnitCommand>();
            string regular = PlayerPrefs.GetString(TraitProfile.SaveKey);
            string settings = PlayerPrefs.GetString(GameDisplayOptions.PreferenceKey);
            command.UseIsolatedSaves(Path.Combine(folder, "IsolatedSlots"));
            if (!smoke) command.Display.BindGraphics(GameGraphicsRuntime.Apply);
            if (live)
            {
                var graphics = command.Display.Graphics;
                graphics.frameLimit = GameFrameLimit.Fps60;
                command.Display.SetGraphics(graphics);
            }
            var monitor = gameObject.AddComponent<Map01PerformanceMonitor>();
            monitor.Configure(command, folder, build, smoke, live);
            Debug.Log("Map01 diagnostics: " + folder);
            if (live)
            {
                yield return RunLiveMap01(command, monitor, folder, regular, settings);
                yield break;
            }
            if (!smoke) yield break;

            // Spawn one existing roaming batch before yielding a frame. Keep the rest of the
            // ordinary 300-request startup schedule disabled only in this test fixture.
            bool deployed = DeployRosterForProbe(command, new TraitProfile(), 1);
            bool bounded = deployed && command.ActiveEncounter.StartBoundedDiagnosticRoaming();
            if (!bounded)
            {
                Debug.LogError("TFCORE15A: could not initialize bounded roaming fixture.");
                Application.Quit(2);
                yield break;
            }

            yield return new WaitForSecondsRealtime(.6f);
            bool saved = SavePerformanceSmoke(command);
            yield return new WaitForSecondsRealtime(1.2f);
            File.WriteAllText(Path.Combine(folder, "stop.request"), "");
            double deadline = Time.realtimeSinceStartupAsDouble + 4;
            while (!monitor.Ended && Time.realtimeSinceStartupAsDouble < deadline) yield return null;

            string summary = Path.Combine(folder, "summary.json");
            string csv = Path.Combine(folder, "trace.csv");
            var record = File.Exists(summary) ? JsonUtility.FromJson<PerformanceTrace.Summary>(File.ReadAllText(summary)) : null;
            bool isolated = regular == PlayerPrefs.GetString(TraitProfile.SaveKey) &&
                settings == PlayerPrefs.GetString(GameDisplayOptions.PreferenceKey);
            bool pass = !monitor.Failed && saved && isolated && record is { ending: "stop_requested" } &&
                record.observedFrames > 0 && record.realSeconds > 0 && record.gameEndSeconds > record.gameStartSeconds &&
                record.roamingPlanned == 300 && record.roamingCreated is > 0 and <= 16 &&
                record.activeNpc == record.roamingCreated && record.pooledNpc == 0 && record.gpuFrameMs == "N/A" &&
                File.ReadLines(csv).Any(line => line.StartsWith("save_written,", StringComparison.Ordinal));
            Debug.Log($"TFCORE15A: saved={saved}; isolated={isolated}; cpuSamples={record?.cpuSamples}; " +
                $"roamingCreated={record?.roamingCreated}; pass={pass}.");
            Application.Quit(pass ? 0 : 2);
        }

        private static bool SavePerformanceSmoke(UnitCommand command)
        {
            var encounter = command.ActiveEncounter;
            var state = encounter.Roaming.Snapshot;
            state.stopped = false;
            if (!encounter.Roaming.TryRestore(state)) return false;
            try
            {
                return command.PlayerSaves.Save(encounter, MatchSaveType.Manual, "Diagnostic smoke") == CheckpointStatus.Ok;
            }
            finally { encounter.Roaming.Stop(); }
        }

        internal static string PerformanceArg(string[] args, string name)
        {
            int index = Array.IndexOf(args, name);
            return index >= 0 && index + 1 < args.Length ? args[index + 1] : null;
        }

        internal static bool TryPerformanceDirectory(string[] args, out string directory, out string build)
        {
            directory = null;
            build = PerformanceArg(args, "-tfPerformanceBuild");
            string output = PerformanceArg(args, "-tfPerformanceOutput");
            string run = PerformanceArg(args, "-tfPerformanceRun");
            if (string.IsNullOrEmpty(output) || !ValidPerformanceLabel(run) || !ValidPerformanceLabel(build)) return false;
            try
            {
                if (!Path.IsPathFullyQualified(output)) return false;
                directory = Path.Combine(Path.GetFullPath(output), run);
                if (Directory.Exists(directory)) return false;
                Directory.CreateDirectory(directory);
                using var reservation = new FileStream(Path.Combine(directory, "session.lock"), FileMode.CreateNew, FileAccess.Write);
                return true;
            }
            catch (ArgumentException) { return false; }
            catch (NotSupportedException) { return false; }
            catch (IOException) { return false; }
            catch (UnauthorizedAccessException) { return false; }
        }

        private static bool ValidPerformanceLabel(string label) => label is { Length: > 0 and <= 64 } &&
            label.All(c => (c is >= 'a' and <= 'z' or >= 'A' and <= 'Z' or >= '0' and <= '9') || c is '-' or '_');
    }
}
