using System;
using System.Collections.Generic;
using UnityEngine;

namespace TaskForce.Rts
{
    internal readonly struct WyvernStormArea
    {
        internal Guid SourceId { get; }
        internal Vector3 Center { get; }
        internal float Radius => Map01MonsterDesignCatalog.StormWyvernAuraRadius;
        internal int PendingHealthPerSecond => Map01MonsterDesignCatalog.StormWyvernHealthPerSecond;

        internal WyvernStormArea(Guid sourceId, Vector3 center)
        {
            SourceId = sourceId;
            Center = center;
        }

        internal bool ContainsHorizontalPoint(Vector3 point) =>
            (MapRoute.Flat(point) - MapRoute.Flat(Center)).sqrMagnitude <= Radius * Radius;
    }

    public sealed partial class Encounter
    {
        internal void CopyWyvernStormAreas(List<WyvernStormArea> destination)
        {
            destination.Clear();
            if (MatchEnded) return;

            // Passive areas follow the saved creature identity and position rather than separate checkpoint rows.
            foreach (var actor in Actors)
            {
                if (actor != null && actor.SpawnWave > 0 && actor.CanReceiveMatchEffects &&
                    actor.Monster?.Id == Map01MonsterDesignCatalog.StormWyvernId && actor.WorldEntityId != Guid.Empty)
                    destination.Add(new WyvernStormArea(actor.WorldEntityId, actor.transform.position));
            }
        }
    }
}
