using System;
using System.Collections.Generic;
using UnityEngine;

namespace TaskForce.Rts
{
    internal enum RevealSource { General, InventoryIllumination }

    internal sealed partial class FlareVision
    {
        internal readonly struct RevealArea
        {
            public Vector3 Center { get; }
            public float Radius { get; }
            public double ExpiresAt { get; }
            internal bool Planar { get; }
            internal System.Guid Id { get; }
            internal string Owner { get; }
            internal RevealSource Source { get; }
            internal float MovementSlow { get; }

            internal RevealArea(Vector3 center, float radius, double expiresAt, bool planar, string owner = null, System.Guid? id = null,
                RevealSource source = RevealSource.General, float movementSlow = 0)
            {
                Center = center;
                Radius = radius;
                ExpiresAt = expiresAt;
                Planar = planar;
                Owner = owner;
                Source = source;
                MovementSlow = movementSlow;
                Id = id ?? System.Guid.NewGuid();
            }

            internal bool Covers(Vector3 point, double now)
            {
                Vector3 offset = point - Center;
                if (Planar) offset.y = 0;
                return now < ExpiresAt && offset.sqrMagnitude <= Radius * Radius;
            }
        }

        private readonly List<RevealArea> active = new();
        private readonly Func<Vector3, bool> suppressInventoryIllumination;
        internal IReadOnlyList<RevealArea> Areas => active;

        internal FlareVision(Func<Vector3, bool> suppressInventoryIllumination = null) =>
            this.suppressInventoryIllumination = suppressInventoryIllumination;

        internal bool IsActive(RevealArea area, double now) => now < area.ExpiresAt &&
            (area.Source != RevealSource.InventoryIllumination || suppressInventoryIllumination?.Invoke(area.Center) != true);

        internal void Add(Vector3 center, double now, VisionSettings.FlareSettings settings, bool planar = false,
            string owner = null, RevealSource source = RevealSource.General, float movementSlow = 0)
        {
            settings.Validate();
            active.Add(new RevealArea(center, settings.radius, now + settings.durationSeconds, planar, owner,
                source: source, movementSlow: movementSlow));
        }

        internal void Add(RevealArea area) => active.Add(area);
        internal void Remove(System.Guid id) => active.RemoveAll(area => area.Id == id);

        internal bool Covers(Vector3 point, double now, RevealSource? source = null)
        {
            foreach (var area in active)
                if ((!source.HasValue || area.Source == source.Value) && area.Covers(point, now) && IsActive(area, now))
                    return true;
            return false;
        }

        internal float MovementSlowAt(Vector3 point, double now)
        {
            float strongest = 0;
            foreach (var area in active)
                if (area.MovementSlow > strongest && area.Covers(point, now) && IsActive(area, now))
                    strongest = area.MovementSlow;
            return strongest;
        }

        internal void RemoveExpired(double now)
        {
            for (int index = active.Count - 1; index >= 0; index--)
                if (now >= active[index].ExpiresAt)
                    active.RemoveAt(index);
        }
    }
}
