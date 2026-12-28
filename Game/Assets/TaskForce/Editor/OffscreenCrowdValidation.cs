using System;
using System.Diagnostics;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Profiling;
using UnityEngine.Rendering;
using Debug = UnityEngine.Debug;

namespace TaskForce.Rts.Editor
{
    internal sealed class OffscreenCrowdValidation : IDisposable
    {
        private const int Columns = 50, WarmupFrames = 12, MeasuredFrames = 80;
        private const double StageSecondsLimit = 12, RunSecondsLimit = 75;
        private const long MemoryCeiling = 4L * 1024 * 1024 * 1024;
        private readonly string folder, build;
        private readonly Vector2Int size;
        private readonly Stopwatch runTime = Stopwatch.StartNew();
        private readonly Stopwatch stageTime = new();
        private readonly FrameTiming[] timings = new FrameTiming[1];
        private readonly bool hasGraphics;
        private readonly GameObject root;
        private readonly MeshRenderer[] renderers = new MeshRenderer[Map01Probe.LoadStages[^1]];
        private Camera camera;
        private RenderTexture target;
        private Material material;
        private PerformanceTrace stage;
        private int stageIndex, submitted;
        private ulong lastTiming;
        private double lastUpdateMs, gpuTotalMs;
        private bool disposed;

        public static void Run()
        {
            var args = Environment.GetCommandLineArgs();
            if (!Application.isBatchMode || EditorApplication.isPlayingOrWillChangePlaymode ||
                !TryResolution(Map01Probe.PerformanceArg(args, "-tfOffscreenResolution"), out var size) ||
                !Map01Probe.TryPerformanceDirectory(args, out string folder, out string build))
                throw new InvalidOperationException("Offscreen diagnostics require Editor batch mode, FHD or QHD, and a new isolated output.");

            var diagnostic = new OffscreenCrowdValidation(folder, build, size);
            EditorApplication.update += diagnostic.Tick;
        }

        internal static bool TryResolution(string text, out Vector2Int size)
        {
            size = text switch
            {
                "1920x1080" => new Vector2Int(1920, 1080),
                "2560x1440" => new Vector2Int(2560, 1440),
                _ => default
            };
            return size.x > 0;
        }

        internal static Vector3 PositionFor(int index) =>
            new(2 * (index % Columns) - Columns + 1, 0, 2 * (index / Columns) - Columns + 1);

        private OffscreenCrowdValidation(string folder, string build, Vector2Int size)
        {
            this.folder = folder;
            this.build = build;
            this.size = size;
            hasGraphics = SystemInfo.graphicsDeviceType != GraphicsDeviceType.Null;
            EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            root = new GameObject("Offscreen noncombat proxies") { hideFlags = HideFlags.HideAndDontSave };
        }

        private void CreateRenderTarget()
        {
            var shader = Shader.Find("Universal Render Pipeline/Unlit");
            if (shader == null || !shader.isSupported) throw new InvalidOperationException("URP Unlit is unavailable.");
            material = new Material(shader);
            material.SetColor("_BaseColor", Color.white);
            target = new RenderTexture(size.x, size.y, 24, RenderTextureFormat.ARGB32)
            {
                name = "Offscreen crowd color and depth",
                antiAliasing = 1,
                useMipMap = false,
                autoGenerateMips = false
            };
            if (!target.Create()) throw new InvalidOperationException("Could not create offscreen RenderTexture.");

            var cameraObject = new GameObject("Offscreen diagnostic camera", typeof(Camera));
            cameraObject.transform.SetParent(root.transform);
            cameraObject.transform.SetPositionAndRotation(new Vector3(0, 20, 0), Quaternion.Euler(90, 0, 0));
            camera = cameraObject.GetComponent<Camera>();
            camera.enabled = false;
            camera.orthographic = true;
            camera.orthographicSize = Columns + 1;
            camera.aspect = size.x / (float)size.y;
            camera.clearFlags = CameraClearFlags.SolidColor;
            camera.backgroundColor = Color.black;
            camera.allowHDR = camera.allowMSAA = camera.allowDynamicResolution = false;
            camera.targetTexture = target;
        }

        private void Tick()
        {
            try
            {
                if (File.Exists(Path.Combine(folder, "stop.request"))) { End("stop_requested", false); return; }
                if (runTime.Elapsed.TotalSeconds > RunSecondsLimit ||
                    Profiler.GetTotalAllocatedMemoryLong() > MemoryCeiling) { End("resource_limit", false); return; }
                if (stage == null) { BeginStage(); return; }
                if (stageTime.Elapsed.TotalSeconds > StageSecondsLimit) { End("stage_time_budget", false); return; }

                if (hasGraphics)
                {
                    long before = Stopwatch.GetTimestamp();
                    RenderPipeline.SubmitRenderRequest(camera, new RenderPipeline.StandardRequest { destination = target });
                    long cpuNs = (long)((Stopwatch.GetTimestamp() - before) * (1_000_000_000d / Stopwatch.Frequency));
                    if (submitted >= WarmupFrames) stage.Frame(cpuNs, -1);
                    ReadGpuTiming(submitted >= WarmupFrames);
                }
                else
                {
                    double now = stageTime.Elapsed.TotalMilliseconds;
                    if (submitted >= WarmupFrames) stage.Frame((long)((now - lastUpdateMs) * 1_000_000d), -1);
                    lastUpdateMs = now;
                }

                submitted++;
                if (submitted == WarmupFrames && hasGraphics)
                {
                    stage.Report.verifiedRenderedObjects = CountRenderedCenters(stage.Report.requestedLoad);
                    if (stage.Report.verifiedRenderedObjects != stage.Report.requestedLoad)
                    {
                        End("offscreen_pixel_verification_failed", false);
                        return;
                    }
                }
                if (submitted < WarmupFrames + MeasuredFrames) return;
                FinishStage(hasGraphics ? "stage_complete" : "stage_complete_null_graphics");
                if (++stageIndex == Map01Probe.LoadStages.Length) End(null, true);
            }
            catch (Exception error)
            {
                Debug.LogException(error);
                End("diagnostic_error", false);
            }
        }

        private void BeginStage()
        {
            int count = Map01Probe.LoadStages[stageIndex];
            stageTime.Restart();
            submitted = 0;
            lastUpdateMs = gpuTotalMs = 0;
            stage = new PerformanceTrace(Path.Combine(folder, "crowd-" + count), new PerformanceTrace.Summary
            {
                build = build, version = Application.version, unity = Application.unityVersion,
                os = SystemInfo.operatingSystem, cpu = SystemInfo.processorType, logicalProcessors = SystemInfo.processorCount,
                systemMemoryMiB = SystemInfo.systemMemorySize, graphicsApi = SystemInfo.graphicsDeviceType.ToString(),
                gpu = hasGraphics ? SystemInfo.graphicsDeviceName : "N/A",
                mode = hasGraphics ? "editor_batch_offscreen_capsules" : "editor_batch_null_capsules",
                cpuMetric = hasGraphics ? "Elapsed CPU wall time around each URP render request"
                    : "Elapsed Editor update interval without a render request",
                startedUtc = DateTime.UtcNow.ToString("O"),
                width = size.x, height = size.y, requestedLoad = count
            });
            if (hasGraphics && camera == null) CreateRenderTarget();

            for (int index = stageIndex == 0 ? 0 : Map01Probe.LoadStages[stageIndex - 1]; index < count; index++)
            {
                var proxy = GameObject.CreatePrimitive(PrimitiveType.Capsule);
                proxy.transform.SetParent(root.transform, false);
                proxy.transform.position = PositionFor(index);
                UnityEngine.Object.DestroyImmediate(proxy.GetComponent<Collider>());
                var renderer = proxy.GetComponent<MeshRenderer>();
                if (hasGraphics) renderer.sharedMaterial = material;
                renderer.shadowCastingMode = ShadowCastingMode.Off;
                renderer.receiveShadows = false;
                renderers[index] = renderer;
            }

            foreach (var renderer in renderers)
            {
                if (renderer == null) break;
                stage.Report.instantiatedLoad++;
                if (renderer.gameObject.activeInHierarchy) stage.Report.activeVisualObjects++;
                if (renderer.gameObject.activeInHierarchy && renderer.enabled) stage.Report.rendererObjects++;
            }
            if (stage.Report.activeVisualObjects != count || stage.Report.rendererObjects != count)
                throw new InvalidOperationException("Offscreen diagnostic proxy count mismatch.");
            stage.Event("activated", count.ToString());
            stage.Sample();
        }

        private void ReadGpuTiming(bool measure)
        {
            FrameTimingManager.CaptureFrameTimings();
            if (FrameTimingManager.GetLatestTimings(1, timings) != 1) return;
            var timing = timings[0];
            if (timing.frameStartTimestamp == 0 || timing.frameStartTimestamp <= lastTiming) return;
            lastTiming = timing.frameStartTimestamp;
            if (!measure || timing.gpuFrameTime <= 0 || !double.IsFinite(timing.gpuFrameTime)) return;
            stage.Report.gpuTimingSamples++;
            gpuTotalMs += timing.gpuFrameTime;
        }

        private int CountRenderedCenters(int count)
        {
            var previous = RenderTexture.active;
            var snapshot = new Texture2D(size.x, size.y, TextureFormat.RGBA32, false);
            try
            {
                RenderTexture.active = target;
                snapshot.ReadPixels(new Rect(0, 0, size.x, size.y), 0, 0, false);
                var pixels = snapshot.GetRawTextureData<Color32>();
                if (pixels[0].r > 20) return -1;
                int verified = 0;
                for (int index = 0; index < count; index++)
                {
                    Vector3 pixel = camera.WorldToScreenPoint(renderers[index].bounds.center);
                    int x = (int)pixel.x, y = (int)pixel.y;
                    if (x >= 0 && x < size.x && y >= 0 && y < size.y && pixels[y * size.x + x].r > 200)
                        verified++;
                }
                return verified;
            }
            finally
            {
                RenderTexture.active = previous;
                UnityEngine.Object.DestroyImmediate(snapshot);
            }
        }

        private void FinishStage(string ending)
        {
            if (stage == null) return;
            var report = stage.Report;
            report.realSeconds = stageTime.Elapsed.TotalSeconds;
            report.allocatedBytes = Profiler.GetTotalAllocatedMemoryLong();
            report.managedBytes = Profiler.GetMonoUsedSizeLong();
            if (report.gpuTimingSamples > 0)
                report.gpuFrameMs = FormattableString.Invariant($"{gpuTotalMs / report.gpuTimingSamples:F3}");
            stage.Finish(ending);
            stage.Dispose();
            stage = null;
            Debug.Log($"TFCORE16C {size.x}x{size.y}: active={report.activeVisualObjects}, " +
                $"verified={report.verifiedRenderedObjects}, CPU samples={report.cpuSamples}, GPU {report.gpuFrameMs} ms, {ending}.");
        }

        private void End(string ending, bool success)
        {
            try { if (ending != null) FinishStage(ending); }
            finally
            {
                Dispose();
                EditorApplication.Exit(success ? 0 : 2);
            }
        }

        public void Dispose()
        {
            if (disposed) return;
            disposed = true;
            EditorApplication.update -= Tick;
            stage?.Dispose();
            UnityEngine.Object.DestroyImmediate(root);
            if (target != null) UnityEngine.Object.DestroyImmediate(target);
            if (material != null) UnityEngine.Object.DestroyImmediate(material);
        }
    }
}
