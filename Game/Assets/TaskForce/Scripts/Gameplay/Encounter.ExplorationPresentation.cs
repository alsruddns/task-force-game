using UnityEngine;

namespace TaskForce.Rts
{
    public sealed partial class Encounter
    {
        private static readonly Color32 UnseenMapTint = new(8, 13, 17, 188);
        private Texture2D explorationShade;
        private Texture2D layeredShade;
        private bool[] shadeSamples, layeredSamples;
        private Color32[] shadePixels, layeredPixels;
        private Vector3[] layeredPoints;
        private int sampledDisplayFloor;
        private double nextShadeRefresh;

        internal Rect ExplorationShadeBounds => supportMap.Bounds;
        internal Rect LayeredExplorationShadeBounds { get; private set; }
        internal Texture2D LayeredExplorationShade => layeredShade;

        internal Vector4 WorldExplorationStyle => new(
            WorldStyleValue(supportMap.worldExplorationOpacity, Map01Layout.DefaultWorldExplorationOpacity),
            WorldStyleValue(supportMap.worldExplorationFeather, Map01Layout.DefaultWorldExplorationFeather),
            255f / UnseenMapTint.a, 0);

        private static float WorldStyleValue(float value, float fallback) =>
            float.IsFinite(value) ? Mathf.Clamp01(value) : fallback;

        internal void InvalidateExplorationShade() => nextShadeRefresh = 0;

        internal void InvalidateCarriedSight()
        {
            InvalidateExplorationShade();
            nextMarkerScan = 0;
        }

        internal bool TryReadAbyssWormMarker(Combatant actor, double now, out Vector3 point)
        {
            point = default;
            if (MatchEnded || actor == null || !actor.isActiveAndEnabled || !actor.Alive || !actor.IsAbyssWorm ||
                squadVision == null) return false;

            if (!IsCreaturePresented(actor, now)) return false;
            point = actor.CreatureMarkerPosition;
            return true;
        }

        internal void ReadAbyssWormMarkers(System.Collections.Generic.List<Vector3> markers, double now)
        {
            markers.Clear();
            foreach (var actor in Actors)
                if (TryReadAbyssWormMarker(actor, now, out var point)) markers.Add(point);
        }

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
            int displayFloor = supportFloors?.DisplayedFloor ?? 1;
            bool floorChanged = displayFloor != sampledDisplayFloor;
            double now = Time.timeAsDouble;
            ActiveRadioSurveys(now);
            double refreshClock = Time.unscaledTimeAsDouble;
            if (!resize && !floorChanged && refreshClock < nextShadeRefresh) return explorationShade;

            nextShadeRefresh = refreshClock + Mathf.Max(.2f, supportMap.explorationShadeRefreshSeconds);
            if (resize)
            {
                if (explorationShade != null) Destroy(explorationShade);
                explorationShade = CreateShade(size, "Map01 ground exploration shade");
                shadeSamples = new bool[size * size];
                shadePixels = new Color32[size * size];
                InitializeLayeredShade(size);
            }

            if (layeredPoints != null && (resize || floorChanged))
                for (int i = 0; i < layeredPoints.Length; i++)
                    layeredPoints[i] = supportFloors.DisplayedExplorationPoint(
                        GroundExplorationSamplePoint(LayeredExplorationShadeBounds, size, i % size, i / size));

            sampledDisplayFloor = displayFloor;
            SampleExploration(ExplorationShadeBounds, size, shadeSamples, LayeredExplorationShadeBounds,
                layeredPoints, layeredSamples, now);
            UploadShade(explorationShade, shadeSamples, shadePixels, resize);
            if (layeredShade != null) UploadShade(layeredShade, layeredSamples, layeredPixels, resize);
            return explorationShade;
        }

        private void InitializeLayeredShade(int size)
        {
            if (layeredShade != null) Destroy(layeredShade);
            layeredShade = null;
            layeredPoints = null;
            layeredSamples = null;
            layeredPixels = null;
            LayeredExplorationShadeBounds = default;
            if (supportFloors == null || !supportFloors.TryGetLayeredExplorationArea(out var area)) return;

            // Align the detail patch to whole coarse cells so the two minimap images never overlap.
            var map = ExplorationShadeBounds;
            Vector2 cell = map.size / size;
            var min = area.min - map.min;
            var max = area.max - map.min;
            var lower = new Vector2(Mathf.Floor(min.x / cell.x), Mathf.Floor(min.y / cell.y));
            var upper = new Vector2(Mathf.Ceil(max.x / cell.x), Mathf.Ceil(max.y / cell.y));
            lower = Vector2.Max(Vector2.zero, lower);
            upper = Vector2.Min(Vector2.one * size, upper);
            if (lower.x >= upper.x || lower.y >= upper.y) return;

            LayeredExplorationShadeBounds = new Rect(map.min + Vector2.Scale(lower, cell),
                Vector2.Scale(upper - lower, cell));
            layeredShade = CreateShade(size, "Map01 displayed floor exploration shade");
            layeredSamples = new bool[size * size];
            layeredPixels = new Color32[size * size];
            layeredPoints = new Vector3[size * size];
        }

        private static Texture2D CreateShade(int size, string label) =>
            new(size, size, TextureFormat.RGBA32, mipChain: false)
            {
                name = label, filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp
            };

        private static void UploadShade(Texture2D texture, bool[] samples, Color32[] pixels, bool fresh)
        {
            bool changed = fresh;
            for (int i = 0; i < samples.Length; i++)
            {
                var color = samples[i] ? new Color32(0, 0, 0, 0) : UnseenMapTint;
                changed |= color.a != pixels[i].a;
                pixels[i] = color;
            }

            if (!changed) return;
            texture.SetPixels32(pixels);
            texture.Apply(updateMipmaps: false);
        }
    }
}
