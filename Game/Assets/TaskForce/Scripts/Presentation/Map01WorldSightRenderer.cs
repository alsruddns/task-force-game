using UnityEngine;
using UnityEngine.Rendering.Universal;

namespace TaskForce.Rts
{
    public sealed class Map01WorldSightRenderer : FullScreenPassRendererFeature
    {
        private static readonly int Shade = Shader.PropertyToID("_ExplorationShade");
        private static readonly int Bounds = Shader.PropertyToID("_ExplorationBounds");
        private Material runtimeMaterial;

        public override void Create()
        {
            injectionPoint = InjectionPoint.AfterRenderingPostProcessing;
            requirements = ScriptableRenderPassInput.Depth;
            fetchColorBuffer = false;
            base.Create();
        }

        public override void AddRenderPasses(ScriptableRenderer renderer, ref RenderingData renderingData)
        {
            var camera = renderingData.cameraData.camera;
            if (renderingData.cameraData.cameraType != CameraType.Game ||
                !camera.TryGetComponent<Map01ExplorationCamera>(out var binding) ||
                binding.Encounter is not { isActiveAndEnabled: true, MatchEnded: false } encounter ||
                encounter.ReadExplorationShade() is not { } texture) return;

            if (runtimeMaterial == null)
            {
                var shader = Resources.Load<Shader>("Map01WorldExplorationShade");
                if (shader == null || !shader.isSupported) return;
                runtimeMaterial = new Material(shader) { hideFlags = HideFlags.HideAndDontSave };
            }

            var bounds = encounter.ExplorationShadeBounds;
            runtimeMaterial.SetTexture(Shade, texture);
            runtimeMaterial.SetVector(Bounds, new Vector4(bounds.xMin, bounds.yMin, 1 / bounds.width, 1 / bounds.height));
            passMaterial = runtimeMaterial;
            base.AddRenderPasses(renderer, ref renderingData);
        }

        protected override void Dispose(bool disposing)
        {
            if (runtimeMaterial != null)
            {
                if (Application.isPlaying) Destroy(runtimeMaterial);
                else DestroyImmediate(runtimeMaterial);
                runtimeMaterial = null;
                passMaterial = null;
            }
            base.Dispose(disposing);
        }
    }
}
