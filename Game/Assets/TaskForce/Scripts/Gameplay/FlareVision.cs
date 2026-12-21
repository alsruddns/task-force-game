using System.Collections.Generic;
using UnityEngine;

namespace TaskForce.Rts
{
    internal sealed class FlareVision
    {
        internal readonly struct RevealArea
        {
            public Vector3 Center { get; }
            public float Radius { get; }
            public double ExpiresAt { get; }

            internal RevealArea(Vector3 center, float radius, double expiresAt)
            {
                Center = center;
                Radius = radius;
                ExpiresAt = expiresAt;
            }

            internal bool Covers(Vector3 point, double now) =>
                now < ExpiresAt && (point - Center).sqrMagnitude <= Radius * Radius;
        }

        private readonly List<RevealArea> active = new();
        internal IReadOnlyList<RevealArea> Areas => active;

        internal void Add(Vector3 center, double now, VisionSettings.FlareSettings settings)
        {
            settings.Validate();
            active.Add(new RevealArea(center, settings.radius, now + settings.durationSeconds));
        }

        internal bool Covers(Vector3 point, double now)
        {
            foreach (var area in active)
                if (area.Covers(point, now))
                    return true;
            return false;
        }

        internal void RemoveExpired(double now)
        {
            for (int index = active.Count - 1; index >= 0; index--)
                if (now >= active[index].ExpiresAt)
                    active.RemoveAt(index);
        }
    }
}
