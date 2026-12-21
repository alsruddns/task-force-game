using UnityEngine;

namespace TaskForce.Rts
{
    public static class SelectionGeometry
    {
        public static bool IsDrag(Vector2 start, Vector2 end, float thresholdPixels)
        {
            return (end - start).sqrMagnitude >= thresholdPixels * thresholdPixels;
        }

        public static Rect ScreenRect(Vector2 start, Vector2 end)
        {
            return Rect.MinMaxRect(
                Mathf.Min(start.x, end.x), Mathf.Min(start.y, end.y),
                Mathf.Max(start.x, end.x), Mathf.Max(start.y, end.y));
        }

        public static bool Contains(Rect rectangle, Vector2 point)
        {
            return point.x >= rectangle.xMin && point.x <= rectangle.xMax &&
                   point.y >= rectangle.yMin && point.y <= rectangle.yMax;
        }
    }
}
