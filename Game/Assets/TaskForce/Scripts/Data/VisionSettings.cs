using System;
using UnityEngine;

namespace TaskForce.Rts
{
    [Serializable]
    public sealed class VisionSettings
    {
        [Min(0.01f)] public float groundFloorRange = 20f;
        [Min(0)] public float extraRangePerFloor = 5f;
        [Min(0.01f)] public float scanInterval = .2f;

        public float RangeAtFloor(int floor)
        {
            if (floor < 1) throw new ArgumentOutOfRangeException(nameof(floor));
            return groundFloorRange + (floor - 1) * extraRangePerFloor;
        }

        internal void Validate()
        {
            if (!float.IsFinite(groundFloorRange) || groundFloorRange <= 0 ||
                !float.IsFinite(extraRangePerFloor) || extraRangePerFloor < 0 ||
                !float.IsFinite(scanInterval) || scanInterval <= 0)
                throw new ArgumentException("Invalid squad vision settings.");
        }

        internal bool Covers(Vector3 source, int floor, Vector3 point)
        {
            float range = RangeAtFloor(floor);
            return (point - source).sqrMagnitude <= range * range;
        }
    }
}
