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
            private readonly bool planar;

            internal RevealArea(Vector3 center, float radius, double expiresAt, bool planar)
            {
                Center = center;
                Radius = radius;
                ExpiresAt = expiresAt;
                this.planar = planar;
            }

            internal bool Covers(Vector3 point, double now)
            {
                Vector3 offset = point - Center;
                if (planar) offset.y = 0;
                return now < ExpiresAt && offset.sqrMagnitude <= Radius * Radius;
            }
        }

        private readonly List<RevealArea> active = new();
        internal IReadOnlyList<RevealArea> Areas => active;

        internal void Add(Vector3 center, double now, VisionSettings.FlareSettings settings, bool planar = false)
        {
            settings.Validate();
            active.Add(new RevealArea(center, settings.radius, now + settings.durationSeconds, planar));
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
