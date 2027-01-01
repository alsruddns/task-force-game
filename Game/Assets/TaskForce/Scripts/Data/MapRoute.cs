using System.Collections.Generic;
using UnityEngine;
using UnityEngine.AI;

namespace TaskForce.Rts
{
    public static class MapRoute
    {
        public static Vector2 Flat(Vector3 point) => new(point.x, point.z);

        internal static bool TryAreaCorridor(Vector3 origin, Vector3 cursor, float length, float width,
            out Vector3 end, out Vector3 side)
        {
            Vector3 direction = cursor - origin;
            direction.y = 0;
            direction.Normalize();
            end = origin + direction * length;
            side = Vector3.Cross(Vector3.up, direction) * (width * .5f);
            return direction != Vector3.zero;
        }

        public static IEnumerable<Vector2> SectorSamples(Rect sector)
        {
            for (int x = 1; x <= 3; x++)
            for (int z = 1; z <= 3; z++)
                yield return new Vector2(sector.xMin + sector.width * x / 4, sector.yMin + sector.height * z / 4);
        }

        public static bool TryGround(Vector2 point, out Vector3 grounded)
        {
            grounded = default;
            if (!float.IsFinite(point.x) || !float.IsFinite(point.y) ||
                !NavMesh.SamplePosition(new Vector3(point.x, 0, point.y), out var hit, 2.5f, NavMesh.AllAreas))
                return false;
            grounded = hit.position;
            return true;
        }

        public static bool TryMeasure(Vector2 start, Vector2 end, out float meters, out string failure)
        {
            meters = 0;
            if (!TryGround(start, out var from))
            {
                failure = "Start outside the baked NavMesh sample radius";
                return false;
            }
            if (!TryGround(end, out var to))
            {
                failure = "Destination outside the baked NavMesh sample radius";
                return false;
            }

            var path = new NavMeshPath();
            if (!NavMesh.CalculatePath(from, to, NavMesh.AllAreas, path) || path.status != NavMeshPathStatus.PathComplete)
            {
                failure = "No complete path";
                return false;
            }

            Vector3[] corners = path.corners;
            for (int i = 1; i < corners.Length; i++)
                meters += Vector3.Distance(corners[i - 1], corners[i]);
            failure = null;
            return true;
        }
    }
}
