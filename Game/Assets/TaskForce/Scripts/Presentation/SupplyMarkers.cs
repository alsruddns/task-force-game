using System;
using System.Collections.Generic;
using UnityEngine;

namespace TaskForce.Rts
{
    internal enum SupplyMarkerVisibility { Hidden, Normal, Radar }

    internal static class SupplyMarkers
    {
        private static GUIStyle supportPreviewStyle;

        internal static (int Pickups, SupplyCrate Hovered) Draw(Camera camera, IReadOnlyList<SupplyCrate> crates, Layout layout,
            Func<SupplyCrate, SupplyMarkerVisibility> visibility, bool countPickups = false, Vector2? pointer = null,
            SupplyCrate selected = null, int removalRevision = 0)
        {
            int pickups = 0;
            SupplyCrate hovered = null;
            float nearest = float.PositiveInfinity;
            int screenHeight = Screen.height;
            layout.Refresh(camera, crates, Screen.width, screenHeight, removalRevision);
            Color previous = GUI.color;
            var candidates = layout.Candidates;
            for (int i = 0; i < candidates.Count; i++)
            {
                var (crate, projected) = candidates[i];
                if (!TryMarkerPoint(crate, projected, out var point)) continue;
                SupplyMarkerVisibility kind = visibility(crate);
                if (kind == SupplyMarkerVisibility.Hidden) continue;

                if (countPickups) pickups++;
                bool radarOnly = kind == SupplyMarkerVisibility.Radar;
                if (pointer is Vector2 screen && HitsMarker(point, screen))
                {
                    float distance = (point - screen).sqrMagnitude;
                    if (distance < nearest)
                    {
                        nearest = distance;
                        hovered = radarOnly ? null : crate;
                    }
                }
                GUI.color = radarOnly ? new Color(.35f, .85f, 1f) :
                    crate == selected ? Color.white : new Color(1f, .71f, .26f);
                float y = screenHeight - point.y;
                GUI.DrawTexture(Icon(new Vector2(point.x, y)), Texture2D.whiteTexture);
                UiText.DrawMarkerCaption(Label(new Vector2(point.x, y)),
                    radarOnly ? UiText.Get("RadarItemMarker") : ItemCaption(crate));
            }
            GUI.color = previous;
            return (pickups, hovered);
        }

        internal static string ItemCaption(SupplyCrate crate)
        {
            var item = crate.IsLooseSupply ? crate.MarkerItem?.Definition : crate.Equipment;
            return item != null ? UiText.ItemName(item) : UiText.Get(crate.ContainsInfectionCure ? "CureCrate" : "SupplyCrate");
        }

        internal static void DrawSupportPreview(Vector2 cursor, string caption)
        {
            if (caption == null) return;
            supportPreviewStyle ??= new GUIStyle(GUI.skin.box)
            {
                alignment = TextAnchor.UpperLeft, wordWrap = true, richText = false,
                padding = new RectOffset(10, 10, 8, 8), fontSize = 14
            };
            supportPreviewStyle.font = UiText.DisplayFont;
            var content = new GUIContent(caption);
            float width = Mathf.Min(320, Screen.width);
            float height = supportPreviewStyle.CalcHeight(content, width);
            float x = Mathf.Clamp(cursor.x + 16, 0, Screen.width - width);
            float y = Mathf.Clamp(cursor.y + 18, 0, Mathf.Max(0, Screen.height - height));
            GUI.Box(new Rect(x, y, width, height), content, supportPreviewStyle);
        }

        internal static string DescribeSupportPickup(SupplyCrate crate, UnitInventory inventory)
        {
            if (crate?.IsLooseSupply != true || crate.MarkerItem?.Definition is not ItemDefinition item || inventory == null)
                return null;
            string effect = item.Kind switch
            {
                ItemKind.Treatment => UiText.Get("EncyclopediaTreatment", item.TreatmentHealing),
                ItemKind.InfectionCure => UiText.Get("EncyclopediaCure"),
                _ => item.Effect switch
                {
                    ItemEffect.Energy => UiText.Get("EncyclopediaEnergy", item.Magnitude),
                    ItemEffect.Stamina => UiText.Get("EncyclopediaStamina", item.Magnitude),
                    ItemEffect.HealthUp => UiText.Get("EncyclopediaHealthUp", item.Magnitude, item.Duration),
                    ItemEffect.Mobility => UiText.Get("EncyclopediaMobility", item.Magnitude, item.Duration),
                    ItemEffect.Medical => UiText.Get("EncyclopediaMedicalKit", item.Magnitude, item.Duration, item.Cooldown),
                    ItemEffect.EnergyPack => UiText.Get("EncyclopediaEnergyPack", item.BonusCapacity, item.Magnitude),
                    ItemEffect.Backpack => UiText.Get("EncyclopediaBackpackGear", item.Magnitude),
                    ItemEffect.Fuel => UiText.Get("EncyclopediaFuel"),
                    _ => null
                }
            };
            if (effect == null) return null;

            string counts = UiText.Get("SupplyPreviewCounts", crate.ItemCount, inventory.Count(item.Id), inventory.GeneralStackLimit(item));
            int fits = crate.PickupCapacity(inventory);
            string capacity = fits == 0 ? UiText.Get("InventoryFull") : fits < crate.ItemCount
                ? UiText.Get("SupplyPreviewPartial", fits) : UiText.Get("SupplyPreviewFits");
            return UiText.ItemName(item) + "\n" + counts + "\n" + effect + "\n" + capacity;
        }

        internal static void DrawIncoming(Camera camera, Vector3 landing, double remaining)
        {
            var point = camera.WorldToScreenPoint(landing);
            if (point.z <= 0) return;
            Color previous = GUI.color;
            GUI.color = new Color(.55f, .88f, 1f);
            float y = Screen.height - point.y;
            GUI.DrawTexture(new Rect(point.x - 8, y - 27, 16, 4), Texture2D.whiteTexture);
            GUI.DrawTexture(new Rect(point.x - 11, y - 23, 22, 3), Texture2D.whiteTexture);
            GUI.DrawTexture(new Rect(point.x - 6, y - 20, 2, 7), Texture2D.whiteTexture);
            GUI.DrawTexture(new Rect(point.x + 4, y - 20, 2, 7), Texture2D.whiteTexture);
            GUI.DrawTexture(new Rect(point.x - 4, y - 13, 8, 5), Texture2D.whiteTexture);
            UiText.DrawMarker(new Rect(point.x + 14, y - 30, 170, 24), "SupplyDropIncoming", Math.Ceiling(remaining));
            GUI.color = previous;
        }

        internal static SupplyCrate Pick(Camera camera, IReadOnlyList<SupplyCrate> crates, Vector2 pointer,
            Func<SupplyCrate, SupplyMarkerVisibility> visibility)
        {
            int width = Screen.width, height = Screen.height;
            SupplyCrate picked = null;
            float best = float.PositiveInfinity;
            for (int i = 0; i < crates.Count; i++)
            {
                var crate = crates[i];
                var native = camera.WorldToScreenPoint(crate.Position + Vector3.up * .5f);
                if (!InScreen(native, width, height) || !TryMarkerPoint(crate, native, out var point)) continue;
                if (!HitsMarker(point, pointer)) continue;

                float distance = (point - pointer).sqrMagnitude;
                if (distance >= best || visibility(crate) == SupplyMarkerVisibility.Hidden) continue;
                best = distance;
                picked = crate;
            }
            return picked;
        }

        private static bool InScreen(Vector3 screen, int width, int height) =>
            screen.z > 0 && screen.x >= 0 && screen.x <= width && screen.y >= 0 && screen.y <= height;

        internal static bool TryMarkerPoint(SupplyCrate crate, Vector2 screen, out Vector2 point)
        {
            point = screen;
            if (crate.IsEmpty) return false;
            if (crate.Source == SupplySource.RadioSupport)
            {
                point.y -= crate.Equipment?.Kind switch
                {
                    ItemKind.Treatment => 25,
                    ItemKind.InfectionCure => 50,
                    _ => 0
                };
            }
            return true;
        }

        // Projection is cached independently of visibility and per-crate contents.
        // A removal can be followed by a replacement before the next draw with the same list count.
        internal sealed class Layout
        {
            private readonly List<(SupplyCrate Crate, Vector2 Point)> candidates = new();
            private IReadOnlyList<SupplyCrate> source;
            private int count, lastRemovalRevision;
            private DrawProjection previous;

            internal IReadOnlyList<(SupplyCrate Crate, Vector2 Point)> Candidates => candidates;

            internal bool Refresh(Camera camera, IReadOnlyList<SupplyCrate> crates, int width, int height, int removalRevision = 0)
            {
                var projection = new DrawProjection(camera, width, height);
                if (source == crates && count == crates.Count && lastRemovalRevision == removalRevision &&
                    projection.Matches(previous)) return false;
                lastRemovalRevision = removalRevision;
                source = crates;
                count = crates.Count;
                previous = projection;
                candidates.Clear();
                for (int i = 0; i < count; i++)
                {
                    var crate = crates[i];
                    if (projection.TryProjectAnchor(crate, out var point)) candidates.Add((crate, point));
                }
                return true;
            }
        }

        internal readonly struct DrawProjection
        {
            private readonly Camera camera;
            private readonly int width, height;
            private readonly bool orthographic;
            private readonly Rect viewport;
            private readonly Matrix4x4 worldToClip;
            private readonly Vector4 depth;

            internal DrawProjection(Camera camera, int width, int height)
            {
                this.camera = camera;
                this.width = width;
                this.height = height;
                orthographic = camera.orthographic && !camera.stereoEnabled;
                viewport = camera.pixelRect;
                var worldToCamera = camera.worldToCameraMatrix;
                worldToClip = camera.projectionMatrix * worldToCamera;
                depth = -worldToCamera.GetRow(2);
            }

            internal bool Matches(DrawProjection other) => orthographic && other.orthographic &&
                camera == other.camera && width == other.width && height == other.height &&
                viewport.Equals(other.viewport) && worldToClip.Equals(other.worldToClip) && depth.Equals(other.depth);

            internal bool TryProject(SupplyCrate crate, out Vector2 point) =>
                TryProjectAnchor(crate, out point) && TryMarkerPoint(crate, point, out point);

            internal bool TryProjectAnchor(SupplyCrate crate, out Vector2 point)
            {
                // Read the camera state once per draw pass instead of crossing into Unity for every marker.
                Vector3 position = crate.Position + Vector3.up * .5f;
                if (!orthographic)
                {
                    var native = camera.WorldToScreenPoint(position);
                    point = native;
                    return InScreen(native, width, height);
                }
                var clip = worldToClip.MultiplyPoint3x4(position);
                var screen = new Vector3(viewport.x + (clip.x + 1) * .5f * viewport.width,
                    viewport.y + (clip.y + 1) * .5f * viewport.height,
                    Vector4.Dot(depth, new Vector4(position.x, position.y, position.z, 1)));
                // Match Unity's boundary decision in the narrow region where float rounding can change it.
                const float pixelMargin = .02f;
                if (Mathf.Abs(screen.x) <= pixelMargin || Mathf.Abs(screen.x - width) <= pixelMargin ||
                    Mathf.Abs(screen.y) <= pixelMargin || Mathf.Abs(screen.y - height) <= pixelMargin ||
                    Mathf.Abs(screen.z) <= .002f)
                    screen = camera.WorldToScreenPoint(position);
                point = screen;
                return InScreen(screen, width, height);
            }
        }

        private static bool HitsMarker(Vector2 point, Vector2 pointer) => Icon(point).Contains(pointer) || Label(point).Contains(pointer);

        private static Rect Icon(Vector2 point) => new(point.x - 5, point.y - 5, 10, 10);
        private static Rect Label(Vector2 point) => new(point.x + 8, point.y - 12, 120, 24);
    }
}
