using System;
using UnityEngine;

namespace TaskForce.Rts
{
    internal enum WindDirection { North, East, South, West }
    internal enum WindTier { Normal, Advisory, Warning, Storm, Extreme }

    [Serializable]
    internal struct WindState
    {
        internal const int CurrentVersion = 1;
        public int version, interval, speed;
        public WindDirection direction;

        internal WindTier Tier => speed switch
        {
            <= 14 => WindTier.Normal,
            <= 21 => WindTier.Advisory,
            <= 30 => WindTier.Warning,
            <= 40 => WindTier.Storm,
            _ => WindTier.Extreme
        };

        internal Vector3 IncomingDirection => direction switch
        {
            WindDirection.North => Vector3.forward,
            WindDirection.East => Vector3.right,
            WindDirection.South => Vector3.back,
            _ => Vector3.left
        };

        internal float HeadwindWalkPenalty => (int)Tier * .05f;

        internal float MovementPenalty(Vector3 travel)
        {
            if (Tier == WindTier.Normal) return 0;
            var incoming = IncomingDirection;
            float along = travel.x * incoming.x + travel.z * incoming.z;
            float across = travel.x * incoming.z - travel.z * incoming.x;
            // Only cardinal travel into the incoming direction is approved. The tolerance is for coordinate noise.
            if (along <= .0001f || Mathf.Abs(across) > along * .0001f) return 0;
            return HeadwindWalkPenalty;
        }

        internal bool Matches(WindState expected) =>
            version == CurrentVersion && interval == expected.interval &&
            direction == expected.direction && speed == expected.speed;
    }

    internal sealed class WindCycle
    {
        internal const int IntervalSeconds = 180;
        private const int WindSeedSalt = 0x68570f;
        private readonly int seed;
        private WindState state;

        internal WindCycle(int matchSeed) => seed = matchSeed ^ WindSeedSalt;

        internal static double SecondsUntilChange(double elapsed) => IntervalSeconds - Math.Max(0, elapsed) % IntervalSeconds;

        internal WindState At(double elapsed)
        {
            int interval = (int)Math.Min(int.MaxValue, Math.Max(0, Math.Floor(elapsed / IntervalSeconds)));
            if (state.version == WindState.CurrentVersion && state.interval == interval) return state;
            // Indexing the independent stream by interval also reconstructs older saves without reading another system's RNG.
            var random = new System.Random(unchecked(seed ^ (interval * 0x5bd1e995)));
            state = new WindState
            {
                version = WindState.CurrentVersion, interval = interval,
                direction = (WindDirection)random.Next(4), speed = random.Next(56)
            };
            return state;
        }
    }
}
