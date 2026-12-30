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
        // A caller with authoritative indoor classification can apply a single environmental source.
        // Unknown interior state and source overlaps do not resolve to an HP change.
        internal WyvernExposure AdvanceWyvernEnvironment(Combatant actor, bool? indoors, bool weatherContact, double seconds)
        {
            if (actor == null || actor.Enemy || !actor.CanReceiveMatchEffects || actor.InstallationOwner == null ||
                actor.InstallationOwner.HasExtracted || !squad.Contains(actor.InstallationOwner)) return default;
            CopyWyvernStormAreas(wyvernEnvironmentAreas);
            var exposure = WyvernExposure.Read(wyvernEnvironmentAreas, actor.transform.position, true, indoors, weatherContact);
            exposure.Advance(seconds, actor.ReceiveTornadoDamage);
            return exposure;
        }

        private readonly List<WyvernStormArea> wyvernEnvironmentAreas = new();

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
