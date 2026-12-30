using UnityEngine;

namespace TaskForce.Rts
{
    internal static class FlareMarkers
    {
        internal static void Draw(Camera camera, FlareVision flares, double now, bool radar = false)
        {
            Color previous = GUI.color;
            GUI.color = radar ? new Color(.45f, .86f, 1f) : new Color(1f, .83f, .35f);
            foreach (var area in flares.Areas)
            {
                if (!flares.IsActive(area, now)) continue;
                double remaining = area.ExpiresAt - now;
                Vector3 point = camera.WorldToScreenPoint(area.Center + Vector3.up * .4f);
                if (point.z <= 0 || point.x < 0 || point.x > Screen.width || point.y < 0 || point.y > Screen.height)
                    continue;
                float y = Screen.height - point.y;
                GUI.DrawTexture(new Rect(point.x - 4, y - 4, 8, 8), Texture2D.whiteTexture);
                var label = new Rect(point.x + 8, y - 12, 120, 24);
                if (radar) UiText.DrawMarker(label, "ReconRadarMarker", System.Math.Ceiling(remaining));
                else GUI.Label(label, $"Test flare  {System.Math.Ceiling(remaining)}s");
            }
            GUI.color = previous;
        }
    }
}
