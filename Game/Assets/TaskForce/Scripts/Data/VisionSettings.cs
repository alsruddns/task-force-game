using System;
using UnityEngine;

namespace TaskForce.Rts
{
    [Serializable]
    public sealed class VisionSettings
    {
        [Min(0.01f)] public float groundFloorRange = 20f;
        [Min(0.01f)] public float nightGroundFloorRange = 20f;
        [Min(0)] public float extraRangePerFloor = 5f;
        [Min(0.01f)] public float scanInterval = .2f;

        [Serializable]
        public sealed class FlareSettings
        {
            [Min(0.01f)] public float radius = 8f;
            [Min(0.01f)] public float durationSeconds = 8f;

            internal void Validate()
            {
                if (!float.IsFinite(radius) || radius <= 0 ||
                    !float.IsFinite(durationSeconds) || durationSeconds <= 0)
                    throw new ArgumentException("Invalid flare vision settings.");
            }
        }

        public FlareSettings testFlare = new();

        public float RangeAtFloor(int floor, bool isNight = false)
        {
            if (floor < 1) throw new ArgumentOutOfRangeException(nameof(floor));
            return (isNight ? nightGroundFloorRange : groundFloorRange) + (floor - 1) * extraRangePerFloor;
        }

        internal float ExplorationRangeAtFloor(int floor, WorldClock clock)
        {
            if (clock == null) return RangeAtFloor(floor);
            if (clock.Snapshot.permanentNight)
                return MatchCoreRules.PermanentNightExplorationVision + (RangeAtFloor(floor) - groundFloorRange);
            double seconds = clock.Snapshot.cycleSeconds;
            double distanceFromMidnight = Math.Min(seconds, clock.DayLengthSeconds - seconds);
            float dayFraction = (float)Math.Min(1, distanceFromMidnight / clock.SecondsAtHour(6));
            return RangeAtFloor(floor) - (groundFloorRange - MatchCoreRules.MidnightExplorationVision) * (1 - dayFraction);
        }

        internal void Validate()
        {
            if (!float.IsFinite(groundFloorRange) || groundFloorRange <= 0 ||
                !float.IsFinite(nightGroundFloorRange) || nightGroundFloorRange <= 0 ||
                !float.IsFinite(extraRangePerFloor) || extraRangePerFloor < 0 ||
                !float.IsFinite(scanInterval) || scanInterval <= 0)
                throw new ArgumentException("Invalid squad vision settings.");
            testFlare.Validate();
        }

        internal bool Covers(Vector3 source, int floor, Vector3 point)
        {
            float range = RangeAtFloor(floor);
            return (point - source).sqrMagnitude <= range * range;
        }
    }
}
