using System;
using System.Collections.Generic;
using UnityEngine;

namespace TaskForce.Rts
{
    internal enum SupplyMarkerVisibility { Hidden, Normal, Radar }

    internal static class SupplyMarkers
    {
        internal static int Draw(Camera camera, IReadOnlyList<SupplyCrate> crates,
            Func<SupplyCrate, SupplyMarkerVisibility> visibility, bool countPickups = false)
        {
            int pickups = 0;
            int screenHeight = Screen.height;
            var projection = new DrawProjection(camera, Screen.width, screenHeight);
            Color previous = GUI.color;
            foreach (var crate in crates)
            {
                if (!projection.TryProject(crate, out Vector2 point)) continue;
                SupplyMarkerVisibility kind = visibility(crate);
                if (kind == SupplyMarkerVisibility.Hidden) continue;

                if (countPickups && !crate.IsEmpty) pickups++;
                bool radarOnly = kind == SupplyMarkerVisibility.Radar;
                GUI.color = radarOnly ? new Color(.35f, .85f, 1f) :
                    crate.IsEmpty ? Color.gray : new Color(1f, .71f, .26f);
                float y = screenHeight - point.y;
                GUI.DrawTexture(Icon(new Vector2(point.x, y)), Texture2D.whiteTexture);
                UiText.DrawMarker(Label(new Vector2(point.x, y)),
                    radarOnly ? "RadarItemMarker" : crate.IsEmpty ? "EmptyCrate" : crate.Equipment?.LabelKey ??
                        (crate.ContainsInfectionCure ? "CureCrate" : "SupplyCrate"));
            }
            GUI.color = previous;
            return pickups;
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
            SupplyCrate picked = null;
            float best = float.PositiveInfinity;
            foreach (var crate in crates)
            {
                if (!TryProject(camera, crate, out Vector2 point)) continue;
                if (!Icon(point).Contains(pointer) && !Label(point).Contains(pointer)) continue;

                float distance = (point - pointer).sqrMagnitude;
                if (distance >= best || visibility(crate) == SupplyMarkerVisibility.Hidden) continue;
                best = distance;
                picked = crate;
            }
            return picked;
        }

        private static bool TryProject(Camera camera, SupplyCrate crate, out Vector2 point)
        {
            Vector3 screen = camera.WorldToScreenPoint(crate.Position + Vector3.up * .5f);
            return TryVisiblePoint(crate, screen, Screen.width, Screen.height, out point);
        }

        private static bool TryVisiblePoint(SupplyCrate crate, Vector3 screen, int width, int height, out Vector2 point)
        {
            point = screen;
            if (crate.Source == SupplySource.RadioSupport)
            {
                if (crate.IsEmpty) return false;
                point.y -= crate.Equipment?.Kind switch
                {
                    ItemKind.Treatment => 25,
                    ItemKind.InfectionCure => 50,
                    _ => 0
                };
            }
            return screen.z > 0 && screen.x >= 0 && screen.x <= width && screen.y >= 0 && screen.y <= height;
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

            internal bool TryProject(SupplyCrate crate, out Vector2 point)
            {
                // Read the camera state once per draw pass instead of crossing into Unity for every marker.
                Vector3 position = crate.Position + Vector3.up * .5f;
                if (!orthographic) return TryVisiblePoint(crate, camera.WorldToScreenPoint(position), width, height, out point);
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
                return TryVisiblePoint(crate, screen, width, height, out point);
            }
        }

        private static Rect Icon(Vector2 point) => new(point.x - 5, point.y - 5, 10, 10);
        private static Rect Label(Vector2 point) => new(point.x + 8, point.y - 12, 120, 24);
    }
}
