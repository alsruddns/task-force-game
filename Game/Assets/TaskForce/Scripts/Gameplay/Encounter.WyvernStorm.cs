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
        private MapEnvironmentExposure mapEnvironmentExposure;
        private readonly List<WyvernStormArea> wyvernEnvironmentAreas = new();
        private readonly HashSet<SquadUnit> wyvernWeatherContacts = new();
        private readonly Dictionary<SquadUnit, WyvernExposureState> wyvernExposureStates = new();

        internal MapExposure ReadMapExposure(Vector3 point) => mapEnvironmentExposure?.Read(point) ?? MapExposure.Unknown;

        internal bool ReceivesWyvernStorm(Combatant actor) =>
            !MatchEnded && CanReceiveWyvernEnvironment(actor) &&
            wyvernExposureStates.TryGetValue(actor.InstallationOwner, out var exposure) &&
            exposure == WyvernExposureState.Active;

        private void AdvanceWyvernEnvironment(double seconds)
        {
            wyvernExposureStates.Clear();
            CopyWyvernStormAreas(wyvernEnvironmentAreas);
            if (wyvernEnvironmentAreas.Count == 0) return;

            Rect bounds = default;
            bool activeTornado = Weather != null && Weather.Active.Kind == WeatherKind.Tornado &&
                RegionalWeather?.TryBounds(Weather.Active.RegionId, out bounds) == true;
            foreach (var unit in squad)
            {
                if (unit == null || !unit.TryGetComponent<Combatant>(out var actor) ||
                    !CanReceiveWyvernEnvironment(actor)) continue;
                Vector3 point = unit.transform.position;
                bool weatherContact = wyvernWeatherContacts.Contains(unit) ||
                    (activeTornado && RegionalWeather.ContactDamage(MapRoute.Flat(point), bounds, 1) > 0);
                var exposure = ApplyWyvernEnvironment(actor, wyvernEnvironmentAreas, weatherContact, seconds);
                if (exposure.State != WyvernExposureState.None) wyvernExposureStates[unit] = exposure.State;
            }
        }

        internal WyvernExposure ApplyWyvernEnvironment(Combatant actor, IReadOnlyList<WyvernStormArea> areas,
            bool weatherContact, double seconds)
        {
            if (!CanReceiveWyvernEnvironment(actor)) return default;
            Vector3 point = actor.transform.position;
            bool covered = false;
            foreach (var area in areas)
            {
                if (!area.ContainsHorizontalPoint(point)) continue;
                covered = true;
                break;
            }
            if (!covered) return default;
            bool? indoors = MapEnvironmentExposure.IsIndoor(ReadMapExposure(point));
            var exposure = WyvernExposure.Read(areas, point, true, indoors, weatherContact);
            if (Time.timeScale > 0) exposure.Advance(seconds, actor.ReceiveTornadoDamage);
            return exposure;
        }

        private bool CanReceiveWyvernEnvironment(Combatant actor) =>
            actor != null && !actor.Enemy && actor.CanReceiveMatchEffects &&
            actor.InstallationOwner is { isActiveAndEnabled: true, HasExtracted: false } member && squad.Contains(member);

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
