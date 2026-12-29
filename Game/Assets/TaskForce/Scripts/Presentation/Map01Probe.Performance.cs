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
            monitor.Configure(command, folder, build, smoke, live, interactiveQa: qa);
            Debug.Log("Map01 diagnostics: " + folder);
            if (live)
            {
                yield return RunLiveMap01(command, monitor, folder, regular, settings);
                yield break;
            }
            if (!smoke) yield break;

            int members = qa && args.Contains("-tfQaRosterEight") ? 8 : 1;
            bool deployed = DeployRosterForProbe(command, new TraitProfile(), members);
            // The internal UI smoke skips initial NPC requests. The legacy diagnostic
            // still samples its existing single NPC batch.
            bool bounded = deployed && (qa ? SkipQaSmokeRoaming(command.ActiveEncounter.Roaming)
                : command.ActiveEncounter.StartBoundedDiagnosticRoaming());
            if (!bounded)
            {
                Debug.LogError("TFCORE15A: could not initialize bounded roaming fixture.");
                Application.Quit(2);
                yield break;
            }

            yield return new WaitForSecondsRealtime(.6f);
            bool farmBoundary = qa && args.Contains("-tfQaFarmBoundarySmoke");
            if (farmBoundary) command.ActiveEncounter.AdvanceFarm(1890);
            var selection = command.GetComponent<UnitSelection>();
            bool prepared = !qa || (command.SquadMembers.Count == members && Press("Select member " + members) &&
                selection.Selected.Count == 1 && selection.Selected[0] == command.SquadMembers[members - 1] &&
                Press("Select squad") && selection.Selected.Count == members && Press("Pause Match"));
            bool saved = prepared && SavePerformanceSmoke(command);
            if (qa && saved)
            {
                saved = command.PlayerSaves.List(MatchSaveType.Manual, out var slots) == CheckpointStatus.Ok &&
                    slots.Count == 1 && slots[0].CanResume &&
                    command.PlayerSaves.Read(MatchSaveType.Manual, slots[0].Id, false, null, out var checkpoint) == CheckpointStatus.Ok &&
                    checkpoint.squad.members.Length == members && Press("Resume Match");
            }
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
                record.roamingPlanned == 300 && (qa ? record.roamingCreated == 0 : record.roamingCreated is > 0 and <= 16) &&
                record.activeNpc == record.roamingCreated && record.pooledNpc == 0 && record.gpuFrameMs == "N/A" &&
                File.ReadLines(csv).Any(line => line.StartsWith("save_written,", StringComparison.Ordinal));
            if (farmBoundary && pass)
            {
                var boundaries = File.ReadLines(csv).Where(line => line.Contains("scheduled_seconds=1890; round=approved_125_first")).ToArray();
                pass = boundaries.Length == 2 && boundaries[0].StartsWith("farm_round_before,") &&
                    boundaries[1].StartsWith("farm_round_after,") && record.livePickups > 0 &&
                    record.livePickupUnits >= record.livePickups && record.drawnPickupMarkers == -1;
                Debug.Log($"TFQA41A boundary: rows={boundaries.Length}; live={record.livePickups}/{record.livePickupUnits}; markers={record.drawnPickupMarkers}; pass={pass}.");
            }
            Debug.Log($"TFCORE15A: members={members}; prepared={prepared}; saved={saved}; isolated={isolated}; cpuSamples={record?.cpuSamples}; " +
                $"roamingCreated={record?.roamingCreated}; pass={pass}.");
            Application.Quit(pass ? 0 : 2);
        }

        private static bool SkipQaSmokeRoaming(RoamingRun roaming)
        {
            for (int batch = 0; batch < 300 && roaming.Created + roaming.Skipped < roaming.Planned; batch++)
                roaming.Advance(.00001, _ => RoamingBlock.Terrain);
            roaming.Stop();
            return roaming.Created == 0 && roaming.Skipped == roaming.Planned;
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
