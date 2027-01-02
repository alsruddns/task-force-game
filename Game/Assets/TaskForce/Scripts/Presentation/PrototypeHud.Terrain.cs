using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.UI;

namespace TaskForce.Rts
{
    public sealed partial class PrototypeHud
    {
        private const double TerrainPreviewSeconds = 10;
        private static readonly Color SafeTerrainTint = new(.28f, .65f, .39f);
        private static readonly Color CriticalTerrainTint = new(.92f, .29f, .20f);
        private readonly Plane[] terrainFrustum = new Plane[6];
        private readonly List<Vector3> terrainVertices = new();
        private readonly List<Color> terrainColors = new();
        private readonly List<Vector3> terrainMarkerUvs = new();
        private readonly List<int> terrainTriangles = new();
        private Mesh terrainMesh;
        private Material terrainMaterial;
        private Text terrainPreviewLabel, terrainHoverLabel;
        private RectTransform terrainHoverPanel;
        private Encounter terrainPreviewEncounter;
        private double terrainPreviewUntil;

        private void CreateTerrainDisplay(Transform canvas, float width, float top, float rowHeight)
        {
            var button = CreateHudButton(quickDisplayRows, "Preview Terrain Contamination", top,
                out terrainPreviewLabel, 4, width - 8);
            ((RectTransform)button.transform).SetSizeWithCurrentAnchors(RectTransform.Axis.Vertical, rowHeight - 2);
            terrainPreviewLabel.fontSize = 13;
            button.onClick.AddListener(() =>
            {
                if (!ShowsQuickDisplays) return;
                terrainPreviewEncounter = command.ActiveEncounter;
                terrainPreviewUntil = Time.unscaledTimeAsDouble + TerrainPreviewSeconds;
                UnityEngine.EventSystems.EventSystem.current?.SetSelectedGameObject(null);
            });

            terrainHoverPanel = CreatePanel("Terrain Contamination Hover", canvas, new Vector2(.5f, .5f),
                Vector2.zero, new Vector2(324, 54));
            terrainHoverPanel.GetComponent<Image>().raycastTarget = false;
            terrainHoverLabel = CreateLabel("Terrain Contamination Hover Text", terrainHoverPanel, 10, 6, 304);
            terrainHoverLabel.rectTransform.SetSizeWithCurrentAnchors(RectTransform.Axis.Vertical, 42);
            terrainHoverLabel.horizontalOverflow = HorizontalWrapMode.Wrap;
            terrainHoverPanel.gameObject.SetActive(false);
        }

        internal bool TerrainOverlayRequested(double now) => command.ActiveEncounter != null &&
            (command.Display.Shows(HudDisplay.TerrainContamination) ||
                (terrainPreviewEncounter == command.ActiveEncounter && now < terrainPreviewUntil));

        internal bool ShowsTerrainOverlay(double now) => ShowsQuickDisplays && TerrainOverlayRequested(now);

        private void RefreshTerrainDisplay()
        {
            if (terrainHoverPanel == null) return;
            var encounter = command.ActiveEncounter;
            var camera = input.CameraController?.ViewCamera;
            if (!ShowsTerrainOverlay(Time.unscaledTimeAsDouble) || camera == null)
            {
                terrainHoverPanel.gameObject.SetActive(false);
                return;
            }

            if (BuildTerrainDisplay(encounter, camera) && EnsureTerrainMaterial())
                Graphics.DrawMesh(terrainMesh, Matrix4x4.identity, terrainMaterial, 0, camera,
                    0, null, ShadowCastingMode.Off, false);

            bool hovering = input.TryTerrainInspectionPoint(out var screen, out var point) &&
                ShowTerrainHover(encounter, point, screen);
            terrainHoverPanel.gameObject.SetActive(hovering);
        }

        private bool ShowTerrainHover(Encounter encounter, Vector3 point, Vector2 screen)
        {
            if (!encounter.TryReadVisibleTerrainContamination(point, out var cell)) return false;
            var canvasRect = (RectTransform)terrainHoverPanel.parent;
            var canvas = GameplayCanvas;
            var eventCamera = canvas.renderMode == RenderMode.ScreenSpaceOverlay ? null : canvas.worldCamera;
            if (!RectTransformUtility.ScreenPointToLocalPointInRectangle(canvasRect, screen, eventCamera, out var local))
                return false;

            terrainHoverLabel.text = UiText.Get("TerrainContaminationStatus", cell.Value,
                UiText.Get("TerrainContaminationTier" + cell.Tier), cell.HealthLossPerSecond, cell.MovementSlow * 100);
            var half = terrainHoverPanel.sizeDelta / 2;
            var bounds = canvasRect.rect;
            terrainHoverPanel.anchoredPosition = new Vector2(
                Mathf.Clamp(local.x + half.x + 14, bounds.xMin + half.x, bounds.xMax - half.x),
                Mathf.Clamp(local.y + half.y + 14, bounds.yMin + half.y, bounds.yMax - half.y));
            return true;
        }

        internal bool BuildTerrainDisplay(Encounter encounter, Camera camera)
        {
            var cells = encounter.ReadTerrainDisplayCells();
            int cellCount = cells.Count;
            if (cellCount == 0) return false;
            GeometryUtility.CalculateFrustumPlanes(camera, terrainFrustum);
            terrainVertices.Clear();
            terrainColors.Clear();
            terrainMarkerUvs.Clear();
            terrainTriangles.Clear();
            bool showTierMarkers = command.Display.UsesColorVisionCues;
            var layout = command.MinimapLayout;
            if (layout == null) return false;
            int displayedFloor = command.FloorRules?.DisplayedFloor ?? 1;
            for (int i = 0; i < cellCount; i++)
            {
                var cell = cells[i];
                var area = cell.Area;
                var center = new Vector3(area.center.x, 0, area.center.y);
                // Broad height bounds keep stacked and sloped surfaces eligible for the precise surface query.
                var bounds = new Bounds(center, new Vector3(area.width, layout.Bounds.width, area.height));
                if (cell.Floor > displayedFloor || !GeometryUtility.TestPlanesAABB(terrainFrustum, bounds)) continue;
                if (!encounter.TryVisibleTerrainSurface(area.center, cell.Floor, out var middle)) continue;
                var tint = TerrainDisplayTint(cell.Tier, cell.Strength);
                float marker = showTierMarkers ? cell.Tier + 1 : 0;
                if (TryAddTerrainPatch(encounter, area, cell.Floor, middle, tint, showTierMarkers, marker)) continue;

                // At a terrace edge, a visible cell can straddle another floor. Check smaller pieces
                // against the same terrain and visibility rules before drawing any of them.
                Vector2 halfSize = area.size * .5f;
                for (int part = 0; part < 4; part++)
                {
                    var offset = new Vector2(part % 2 * halfSize.x, part / 2 * halfSize.y);
                    var patch = new Rect(area.min + offset, halfSize);
                    if (encounter.TryVisibleTerrainSurface(patch.center, cell.Floor, out var patchMiddle) &&
                        TryAddTerrainPatch(encounter, patch, cell.Floor, patchMiddle, tint, showTierMarkers, marker))
                        marker = 0;
                }
            }

            if (terrainVertices.Count == 0) return false;
            if (terrainMesh == null)
            {
                terrainMesh = new Mesh { name = "Visible terrain contamination", indexFormat = IndexFormat.UInt32 };
                terrainMesh.MarkDynamic();
            }
            bool hadTierMarkers = terrainMesh.HasVertexAttribute(VertexAttribute.TexCoord0);
            terrainMesh.Clear(keepVertexLayout: hadTierMarkers == showTierMarkers);
            terrainMesh.SetVertices(terrainVertices);
            terrainMesh.SetColors(terrainColors);
            if (showTierMarkers) terrainMesh.SetUVs(0, terrainMarkerUvs);
            terrainMesh.SetTriangles(terrainTriangles, 0);
            return true;
        }

        private bool TryAddTerrainPatch(Encounter encounter, Rect area, int floor, Vector3 middle, Color tint,
            bool showTierMarkers, float marker)
        {
            float inset = Mathf.Min(.18f, Mathf.Min(area.width, area.height) * .05f);
            var bottomLeft = area.min + Vector2.one * inset;
            var topRight = area.max - Vector2.one * inset;
            if (!encounter.TryVisibleTerrainSurface(bottomLeft, floor, out var a) ||
                !encounter.TryVisibleTerrainSurface(new Vector2(bottomLeft.x, topRight.y), floor, out var b) ||
                !encounter.TryVisibleTerrainSurface(topRight, floor, out var c) ||
                !encounter.TryVisibleTerrainSurface(new Vector2(topRight.x, bottomLeft.y), floor, out var d)) return false;

            int index = terrainVertices.Count;
            AddVertex(a, tint);
            AddVertex(b, tint);
            AddVertex(c, tint);
            AddVertex(d, tint);
            AddVertex(middle, tint);
            if (showTierMarkers)
            {
                // Zero in the shader means no marker. Show the existing tier once per cell.
                terrainMarkerUvs.Add(new Vector3(0, 0, marker));
                terrainMarkerUvs.Add(new Vector3(0, 1, marker));
                terrainMarkerUvs.Add(new Vector3(1, 1, marker));
                terrainMarkerUvs.Add(new Vector3(1, 0, marker));
                terrainMarkerUvs.Add(new Vector3(.5f, .5f, marker));
            }
            for (int corner = 0; corner < 4; corner++)
            {
                terrainTriangles.Add(index + corner);
                terrainTriangles.Add(index + (corner + 1) % 4);
                terrainTriangles.Add(index + 4);
            }
            return true;
        }

        private void AddVertex(Vector3 point, Color tint)
        {
            terrainVertices.Add(point + Vector3.up * .045f);
            terrainColors.Add(tint);
        }

        private Color TerrainDisplayTint(int tier, float strength)
        {
            Color low = SafeTerrainTint, high = CriticalTerrainTint;
            if (command.Display.UsesColorVisionCues)
            {
                var palette = ColorVisionPalette.For(command.Display.ColorVision);
                low = palette.Friend;
                high = palette.Effect;
            }
            var tint = Color.Lerp(low, high, tier / 6f);
            tint.a = strength * .48f;
            return tint;
        }

        private bool EnsureTerrainMaterial()
        {
            if (terrainMaterial != null) return true;
            var shader = Resources.Load<Shader>("Map01TerrainContamination");
            if (shader == null || !shader.isSupported) return false;
            terrainMaterial = new Material(shader) { hideFlags = HideFlags.HideAndDontSave };
            return true;
        }

        private void ReleaseTerrainDisplay()
        {
            if (terrainMesh != null) Destroy(terrainMesh);
            if (terrainMaterial != null) Destroy(terrainMaterial);
            terrainMesh = null;
            terrainMaterial = null;
            if (terrainHoverPanel != null) terrainHoverPanel.gameObject.SetActive(false);
        }
    }
}
