using UnityEngine;

namespace TaskForce.Rts
{
    internal static class RescueMarker
    {
        private static Rect LabelRect(Vector3 screenPoint) => new(screenPoint.x - 48, screenPoint.y - 12, 124, 24);

        internal static bool Contains(Camera camera, Vector3 center, Vector2 screenPosition)
        {
            var point = camera.WorldToScreenPoint(center + Vector3.up);
            return point.z > 0 && LabelRect(point).Contains(screenPosition);
        }

        internal static void Draw(Camera camera, Vector3 center, float radius, bool cleared, string labelKey = null)
        {
            Color previous = GUI.color;
            GUI.color = new Color(.35f, 1f, .85f);
            const int samples = 32;
            for (int index = 0; index < samples; index++)
            {
                float angle = index * Mathf.PI * 2 / samples;
                Vector3 offset = new(Mathf.Cos(angle) * radius, .08f, Mathf.Sin(angle) * radius);
                Vector3 point = camera.WorldToScreenPoint(center + offset);
                if (point.z > 0)
                    GUI.DrawTexture(new Rect(point.x - 2, Screen.height - point.y - 2, 4, 4), Texture2D.whiteTexture);
            }

            Vector3 label = camera.WorldToScreenPoint(center + Vector3.up);
            if (label.z > 0)
            {
                var rect = LabelRect(label);
                rect.y = Screen.height - rect.yMax;
                UiText.DrawMarker(rect, labelKey ?? (cleared ? "Boarded" : "RescueBoat"));
            }
            GUI.color = previous;
        }
    }
}
