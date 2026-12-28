using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using Unity.Profiling;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.Profiling;
using UnityEngine.Rendering;

namespace TaskForce.Rts
{
    public sealed partial class Map01Probe
    {
        private static bool CrowdPerformanceRequested =>
            Array.IndexOf(Environment.GetCommandLineArgs(), "-tfPerformanceCrowd") >= 0;
        internal static readonly int[] LoadStages = { 300, 500, 1000, 2500 };
        private const long AllocationCeiling = 12L * 1024 * 1024 * 1024;

        private IEnumerator RunCrowdPerformance()
        {
            yield return null;
            var args = Environment.GetCommandLineArgs();
            if (!Application.isBatchMode || SystemInfo.graphicsDeviceType != GraphicsDeviceType.Null ||
                TraitProfile.RegularProfileAllowed || Time.timeScale != 1 ||
                !int.TryParse(PerformanceArg(args, "-tfFarmSeed"), out int seed) ||
                !TryPerformanceDirectory(args, out string folder, out string build))
            {
                Debug.LogError("TFCORE16A crowd requires a new isolated output, seed and hidden headless batch.");
                Application.Quit(2);
                yield break;
            }
            QualitySettings.vSyncCount = 0;
            Application.targetFrameRate = 60;
            var prototype = GameObject.CreatePrimitive(PrimitiveType.Capsule);
            prototype.name = "Noncombat load mesh source";
            prototype.SetActive(false);
            var mesh = prototype.GetComponent<MeshFilter>().sharedMesh;
            var material = prototype.GetComponent<MeshRenderer>().sharedMaterial;
            var root = new GameObject("Noncombat load stage");
            var pool = new List<NavMeshAgent>(LoadStages[^1]);
            var startPositions = new List<Vector3>(LoadStages[^1]);
            var bounds = layout.Bounds;
            var random = new System.Random(seed);
            var offset = new Vector2((float)random.NextDouble(), (float)random.NextDouble());
            int gridIndex = 0;
            bool pass = true;
            foreach (int count in LoadStages)
            {
                using var load = new PerformanceTrace(Path.Combine(folder, "crowd-" + count),
                    CreateCrowdReport(build, seed, count));
                var report = load.Report;
                double start = Time.realtimeSinceStartupAsDouble;
                int gc0 = GC.CollectionCount(0), gc1 = GC.CollectionCount(1), gc2 = GC.CollectionCount(2);
                string ending = null;
                load.Event("begin", "noncombat Capsule renderer and NavMeshAgent pool; Null graphics");

                for (int i = 0; i < count; i++)
                {
                    if (i >= pool.Count)
                    {
                        if (!TryCrowdSpawn(bounds, offset, ref gridIndex, out Vector3 point))
                        {
                            ending = "insufficient_valid_navmesh_points";
                            break;
                        }
                        startPositions.Add(point);
                        pool.Add(CreateCrowdAgent(root.transform, mesh, material, point));
                    }
                    else
                    {
                        pool[i].transform.position = startPositions[i];
                        pool[i].gameObject.SetActive(true);
                    }

                    var agent = pool[i];
                    Vector3 destination = startPositions[i] + new Vector3(6, 0, 4);
                    if (agent.isOnNavMesh && NavMesh.SamplePosition(destination, out var target, 4, agent.areaMask) &&
                        agent.SetDestination(target.position)) report.pathsAccepted++;
                    if ((i + 1) % 16 != 0) continue;
                    if ((i + 1) % 128 == 0)
                    {
                        UpdateCrowdReport(report, pool, start, gc0, gc1, gc2);
                        load.Sample();
                        ending = CrowdStopReason(folder, count, report.realSeconds);
                        if (ending != null) break;
                    }
                    yield return null;
                }

                UpdateCrowdReport(report, pool, start, gc0, gc1, gc2);
                load.Event("activated", $"requested={count}; instances={report.instantiatedLoad}; agents={report.agentsOnNavMesh}");
                load.Sample();
                if (ending == null)
                {
                    yield return new WaitForSecondsRealtime(1);
                    using var cpu = ProfilerRecorder.StartNew(ProfilerCategory.Internal, "Main Thread");
                    using var gc = ProfilerRecorder.StartNew(ProfilerCategory.Memory, "GC Allocated In Frame");
                    double measuredAt = Time.realtimeSinceStartupAsDouble;
                    double nextSample = measuredAt + 1;
                    load.Event("measurement_start", "six real seconds");
                    while (Time.realtimeSinceStartupAsDouble - measuredAt < 6)
                    {
                        yield return null;
                        load.Frame(cpu.Valid && cpu.Count > 0 ? cpu.LastValue : -1,
                            gc.Valid && gc.Count > 0 ? gc.LastValue : -1);
                        if (Time.realtimeSinceStartupAsDouble < nextSample) continue;
                        UpdateCrowdReport(report, pool, start, gc0, gc1, gc2);
                        load.Sample();
                        nextSample = Time.realtimeSinceStartupAsDouble + 1;
                        ending = CrowdStopReason(folder, count, report.realSeconds);
                        if (ending != null) break;
                    }
                    UpdateCrowdReport(report, pool, start, gc0, gc1, gc2);
                    report.gameEndSeconds = 0;
                    load.Event("measurement_end", FormattableString.Invariant(
                        $"seconds={Time.realtimeSinceStartupAsDouble - measuredAt:F3}"));
                    if (ending == null && (report.instantiatedLoad != count || report.rendererObjects != count ||
                        report.agentsOnNavMesh != count || report.cpuSamples == 0))
                        ending = "incomplete_stage";
                }

                foreach (var agent in pool) agent.gameObject.SetActive(false);
                report.pooledNpc = pool.Count;
                load.Event("pool_return", pool.Count.ToString());
                load.Finish(ending ?? "stage_complete");
                Debug.Log($"TFCORE16A crowd: requested={count}; instances={report.instantiatedLoad}; " +
                    $"renderers={report.rendererObjects}; agents={report.agentsOnNavMesh}; pool={report.pooledNpc}; " +
                    $"cpuSamples={report.cpuSamples}; ending={report.ending}.");
                if (ending == null) continue;
                pass = false;
                break;
            }
            Destroy(root);
            Destroy(prototype);
            Application.Quit(pass ? 0 : 2);
        }

        private static PerformanceTrace.Summary CreateCrowdReport(string build, int seed, int count) => new()
        {
            seed = seed, build = build, version = Application.version, unity = Application.unityVersion,
            os = SystemInfo.operatingSystem, cpu = SystemInfo.processorType,
            logicalProcessors = SystemInfo.processorCount, systemMemoryMiB = SystemInfo.systemMemorySize,
            graphicsApi = SystemInfo.graphicsDeviceType.ToString(), gpu = "N/A", mode = "noncombat_navmesh_renderer_load",
            startedUtc = DateTime.UtcNow.ToString("O"), requestedLoad = count,
            graphicsAtStart = GameGraphicsRuntime.Observe(new GameGraphicsOptions { frameLimit = GameFrameLimit.Fps60 }),
            cameraSceneAtStart = CameraSceneOptions.Defaults, sunIntensityAtStart = -1, sunIntensityAtEnd = -1
        };

        private static NavMeshAgent CreateCrowdAgent(Transform root, Mesh mesh, Material material, Vector3 position)
        {
            var actor = new GameObject("Load proxy", typeof(MeshRenderer), typeof(MeshFilter));
            actor.SetActive(false);
            actor.transform.SetParent(root);
            actor.transform.position = position;
            actor.GetComponent<MeshFilter>().sharedMesh = mesh;
            actor.GetComponent<MeshRenderer>().sharedMaterial = material;
            var agent = actor.AddComponent<NavMeshAgent>();
            agent.speed = 3.5f;
            agent.obstacleAvoidanceType = ObstacleAvoidanceType.LowQualityObstacleAvoidance;
            actor.SetActive(true);
            return agent;
        }

        private static bool TryCrowdSpawn(Rect bounds, Vector2 offset, ref int index, out Vector3 position)
        {
            const int columns = 70;
            for (; index < columns * columns;)
            {
                int cell = index++;
                float x = bounds.xMin + (cell % columns + offset.x) / columns * bounds.width;
                float z = bounds.yMin + (cell / columns + offset.y) / columns * bounds.height;
                if (!NavMesh.SamplePosition(new Vector3(x, 0, z), out var site, 4, NavMesh.AllAreas)) continue;
                position = site.position;
                return true;
            }
            position = default;
            return false;
        }

        private static string CrowdStopReason(string folder, int count, double realSeconds)
        {
            if (File.Exists(Path.Combine(folder, "stop.request"))) return "stop_requested";
            if (Profiler.GetTotalAllocatedMemoryLong() > AllocationCeiling) return "unity_memory_ceiling";
            return realSeconds > 60 + count / 16d ? "stage_time_budget" : null;
        }

        private static void UpdateCrowdReport(PerformanceTrace.Summary report, List<NavMeshAgent> pool,
            double start, int gc0, int gc1, int gc2)
        {
            report.realSeconds = Time.realtimeSinceStartupAsDouble - start;
            report.instantiatedLoad = pool.Count;
            report.agentsOnNavMesh = report.rendererObjects = 0;
            foreach (var agent in pool)
            {
                if (!agent.isActiveAndEnabled) continue;
                if (agent.isOnNavMesh) report.agentsOnNavMesh++;
                if (agent.GetComponent<MeshRenderer>().enabled) report.rendererObjects++;
            }
            report.activeNpc = report.rendererObjects;
            report.allocatedBytes = Profiler.GetTotalAllocatedMemoryLong();
            report.managedBytes = Profiler.GetMonoUsedSizeLong();
            report.gen0Collections = GC.CollectionCount(0) - gc0;
            report.gen1Collections = GC.CollectionCount(1) - gc1;
            report.gen2Collections = GC.CollectionCount(2) - gc2;
            report.graphicsAtEnd = report.graphicsAtStart;
            report.cameraSceneAtEnd = report.cameraSceneAtStart;
        }
    }
}
