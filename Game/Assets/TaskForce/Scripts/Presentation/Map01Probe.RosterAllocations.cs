using System;
using System.Collections;
using System.IO;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Profiling;
using UnityEngine.Scripting;
using UnityEngine.UI;

namespace TaskForce.Rts
{
    public sealed partial class Map01Probe
    {
        private static bool RosterAllocationsRequested =>
            Array.IndexOf(Environment.GetCommandLineArgs(), "-tfRosterAllocations") >= 0;

        [Serializable]
        private sealed class RosterAllocationReport
        {
            public string build;
            public int members;
            public int roamingCreated;
            public int refreshesPerSample;
            public long[] allocatedBytes;
            public long[] monoHeapGrowthBytes;
            public long threadCounterControlBytes;
            public long monoHeapControlBytes;
        }

        private IEnumerator RunRosterAllocations()
        {
            yield return null;
            var args = Environment.GetCommandLineArgs();
            if (!Application.isBatchMode || SystemInfo.graphicsDeviceType != GraphicsDeviceType.Null ||
                TraitProfile.RegularProfileAllowed || !int.TryParse(PerformanceArg(args, "-tfFarmSeed"), out _) ||
                !TryPerformanceDirectory(args, out string folder, out string build))
            {
                Debug.LogError("Roster allocation probe requires headless batch mode, an explicit seed and an isolated run directory.");
                Application.Quit(2);
                yield break;
            }

            var command = GetComponent<UnitCommand>();
            var selection = FindFirstObjectByType<UnitSelection>();
            var hud = FindFirstObjectByType<PrototypeHud>();
            command.UseIsolatedSaves(Path.Combine(folder, "IsolatedSlots"));
            if (!command.Display.Shows(HudDisplay.Roster)) command.Display.Toggle(HudDisplay.Roster);
            if (!DeployRosterForProbe(command, new TraitProfile(), 8) || command.SquadMembers.Count != 8 ||
                !command.ActiveEncounter.StartBoundedDiagnosticRoaming() || selection == null || hud == null)
            {
                Application.Quit(2);
                yield break;
            }

            yield return null;
            yield return null;
            selection.SelectSquad();
            selection.SetGroup(0);
            int roamingCreated = command.ActiveEncounter.Roaming.Created;
            hud.RefreshRosterStrip();
            var groupLabel = GameObject.Find("Select group 1")?.GetComponentInChildren<Text>();
            if (!command.AcceptsWorldInput || roamingCreated is < 1 or > 16 || selection.GroupCount(0) != 8 ||
                groupLabel == null || groupLabel.text != "1:8" || GameObject.Find("Select member 8") == null)
            {
                Debug.LogError("Roster allocation fixture did not reach the active eight-member roster.");
                Application.Quit(2);
                yield break;
            }

            const int refreshesPerSample = 512;
            var report = new RosterAllocationReport
            {
                build = build,
                members = command.SquadMembers.Count,
                roamingCreated = roamingCreated,
                refreshesPerSample = refreshesPerSample,
                allocatedBytes = new long[5],
                monoHeapGrowthBytes = new long[5]
            };
            MeasureRosterBytes(hud, 128);
            GC.Collect();
            var previousMode = GarbageCollector.GCMode;
            try
            {
                GarbageCollector.GCMode = GarbageCollector.Mode.Disabled;
                long heapBefore = Profiler.GetMonoUsedSizeLong();
                long threadBefore = GC.GetAllocatedBytesForCurrentThread();
                var control = new byte[1024 * 1024];
                report.threadCounterControlBytes = GC.GetAllocatedBytesForCurrentThread() - threadBefore;
                report.monoHeapControlBytes = Profiler.GetMonoUsedSizeLong() - heapBefore;
                GC.KeepAlive(control);

                for (int sample = 0; sample < report.allocatedBytes.Length; sample++)
                {
                    heapBefore = Profiler.GetMonoUsedSizeLong();
                    report.allocatedBytes[sample] = MeasureRosterBytes(hud, refreshesPerSample);
                    report.monoHeapGrowthBytes[sample] = Profiler.GetMonoUsedSizeLong() - heapBefore;
                }
            }
            finally { GarbageCollector.GCMode = previousMode; }

            File.WriteAllText(Path.Combine(folder, "roster-allocations.json"), JsonUtility.ToJson(report, true));
            Application.Quit(0);
        }

        private static long MeasureRosterBytes(PrototypeHud hud, int refreshes)
        {
            long before = GC.GetAllocatedBytesForCurrentThread();
            for (int index = 0; index < refreshes; index++) hud.RefreshRosterStrip();
            return GC.GetAllocatedBytesForCurrentThread() - before;
        }
    }
}
