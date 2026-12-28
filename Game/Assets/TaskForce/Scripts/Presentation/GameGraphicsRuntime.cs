using System;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using Object = UnityEngine.Object;

namespace TaskForce.Rts
{
    internal static class GameGraphicsRuntime
    {
        private static UniversalRenderPipelineAsset runtime;
        private static UniversalRenderPipelineAsset source;
        private static RenderPipelineAsset previousOverride;

        internal static bool UsesUniversalPipeline => GraphicsSettings.currentRenderPipeline is UniversalRenderPipelineAsset;

        internal static void Apply(GameGraphicsOptions options)
        {
            QualitySettings.vSyncCount = options.VSyncCount;
            Application.targetFrameRate = options.TargetFrameRate;

            if (runtime != null && QualitySettings.renderPipeline != runtime) ReleasePipeline();
            var active = runtime != null ? source : GraphicsSettings.currentRenderPipeline as UniversalRenderPipelineAsset;
            if (active == null) return;
            if (Mathf.Approximately(active.renderScale, options.RenderScale) &&
                Mathf.Approximately(active.shadowDistance, options.ShadowDistance))
            {
                ReleasePipeline();
                return;
            }
            if (runtime == null)
            {
                source = active;
                previousOverride = QualitySettings.renderPipeline;
                runtime = Object.Instantiate(source);
                runtime.name = source.name + " (runtime graphics options)";
                runtime.hideFlags = HideFlags.DontSave;
            }
            runtime.renderScale = options.RenderScale;
            runtime.shadowDistance = options.ShadowDistance;
            if (QualitySettings.renderPipeline != runtime)
                QualitySettings.renderPipeline = runtime;
        }

        internal static void ReleasePipeline()
        {
            if (runtime == null) return;
            if (QualitySettings.renderPipeline == runtime) QualitySettings.renderPipeline = previousOverride;
            Object.Destroy(runtime);
            runtime = source = null;
            previousOverride = null;
        }

        internal static GraphicsObservation Observe(GameGraphicsOptions selected)
        {
            var urp = GraphicsSettings.currentRenderPipeline as UniversalRenderPipelineAsset;
            return new GraphicsObservation
            {
                preset = selected.preset.ToString(),
                shadows = selected.shadows.ToString(),
                selectedFrameLimit = (int)selected.frameLimit,
                vSyncCount = QualitySettings.vSyncCount,
                targetFrameRate = Application.targetFrameRate,
                renderScale = urp != null ? urp.renderScale : -1,
                shadowDistance = urp != null ? urp.shadowDistance : -1
            };
        }

        [Serializable]
        internal struct GraphicsObservation
        {
            public string preset, shadows;
            public int selectedFrameLimit, vSyncCount, targetFrameRate;
            public float renderScale, shadowDistance;
        }
    }
}
