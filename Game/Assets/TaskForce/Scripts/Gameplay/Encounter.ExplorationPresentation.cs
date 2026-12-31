using UnityEngine;

namespace TaskForce.Rts
{
    public sealed partial class Encounter
    {
        private static readonly Color32 UnseenMapTint = new(8, 13, 17, 188);
        private Texture2D explorationShade;
        private bool[] shadeSamples;
        private Color32[] shadePixels;
        private double nextShadeRefresh;

        internal Rect ExplorationShadeBounds => supportMap.Bounds;

        internal void BindExplorationCamera(Camera camera)
        {
            if (camera == null || !CoreMatch || supportMap == null) return;
            if (!camera.TryGetComponent<Map01ExplorationCamera>(out var binding))
                binding = camera.gameObject.AddComponent<Map01ExplorationCamera>();
            binding.Encounter = this;
        }

        internal Texture2D ReadExplorationShade()
        {
            if (!CoreMatch || supportMap == null || squadVision == null) return null;

            int size = Mathf.Clamp(supportMap.explorationShadeCells, 24, 96);
            bool resize = explorationShade == null || explorationShade.width != size;
            double refreshClock = Time.unscaledTimeAsDouble;
            if (!resize && refreshClock < nextShadeRefresh) return explorationShade;

            nextShadeRefresh = refreshClock + Mathf.Max(.2f, supportMap.explorationShadeRefreshSeconds);
            if (resize)
            {
                if (explorationShade != null) Destroy(explorationShade);
                explorationShade = new Texture2D(size, size, TextureFormat.RGBA32, mipChain: false)
                {
                    name = "Map01 ground exploration shade", filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp
                };
                shadeSamples = new bool[size * size];
                shadePixels = new Color32[size * size];
            }

            SampleGroundExploration(ExplorationShadeBounds, size, shadeSamples, Time.timeAsDouble);
            bool changed = resize;
            for (int i = 0; i < shadeSamples.Length; i++)
            {
                var color = shadeSamples[i] ? new Color32(0, 0, 0, 0) : UnseenMapTint;
                changed |= color.a != shadePixels[i].a;
                shadePixels[i] = color;
            }
            if (changed)
            {
                explorationShade.SetPixels32(shadePixels);
                explorationShade.Apply(updateMipmaps: false);
            }
            return explorationShade;
        }
    }
}
