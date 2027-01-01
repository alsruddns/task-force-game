using System.Collections.Generic;
using UnityEngine;

namespace TaskForce.Rts
{
    internal sealed class SquadVision
    {
        private readonly UnitSelection selection;
        private readonly VisionSettings settings;
        private readonly SightOcclusion occlusion = new();
        private readonly MapFloorRules floors;
        private readonly System.Func<Ray, float, bool> blocksExploration;
        internal FlareVision Flares { get; }

        internal SquadVision(UnitSelection selection, VisionSettings settings, MapFloorRules floors = null,
            System.Func<Vector3, bool> suppressInventoryIllumination = null,
            System.Func<Ray, float, bool> blocksExploration = null)
        {
            settings.Validate();
            this.selection = selection;
            this.settings = settings;
            this.floors = floors;
            this.blocksExploration = blocksExploration;
            Flares = new FlareVision(suppressInventoryIllumination);
        }

        internal void AddFlare(Vector3 point, double now) =>
            Flares.Add(point, now, settings.testFlare, planar: floors != null);

        internal readonly struct ObserverSight
        {
            internal readonly Vector3 Origin;
            internal readonly int Floor;
            internal readonly float Radius;
            private readonly float rangeSquared;

            internal ObserverSight(Vector3 origin, int floor, float range)
            {
                Origin = origin;
                Floor = floor;
                Radius = range;
                rangeSquared = range * range;
            }

            internal bool InRange(Vector3 point) => (point - Origin).sqrMagnitude <= rangeSquared;
        }

        internal bool CanSee(Vector3 point, double now, bool isNight = false, float weatherSight = 0,
            WorldClock explorationClock = null)
        {
            if (Flares.Covers(point, now)) return true;

            int targetFloor = floors != null ? floors.FloorAt(point) : 1;
            foreach (var unit in selection.Units)
                if (TryReadObserver(unit, isNight, weatherSight, explorationClock, out var sight) &&
                    targetFloor <= sight.Floor && sight.InRange(point) &&
                    HasSightLine(sight.Origin, point, explorationClock != null)) return true;

            return false;
        }

        internal void CopyObservers(List<ObserverSight> observers, float weatherSight, bool isNight = false,
            WorldClock explorationClock = null)
        {
            observers.Clear();
            foreach (var unit in selection.Units)
                if (TryReadObserver(unit, isNight, weatherSight, explorationClock, out var sight)) observers.Add(sight);
        }

        internal bool CanSeeDuringPresentation(Vector3 point, double now, List<ObserverSight> observers) =>
            Flares.Covers(point, now) || CanSeeFromObservers(point, observers, exploration: false);

        internal bool CanSeeExplorationSample(Vector3 point, List<ObserverSight> observers) =>
            CanSeeFromObservers(point, observers, exploration: true);

        private bool CanSeeFromObservers(Vector3 point, List<ObserverSight> observers, bool exploration)
        {
            int? targetFloor = null;
            foreach (var sight in observers)
            {
                if (!sight.InRange(point)) continue;
                targetFloor ??= floors != null ? floors.FloorAt(point) : 1;
                if (targetFloor <= sight.Floor && HasSightLine(sight.Origin, point, exploration)) return true;
            }
            return false;
        }

        internal bool CanSeeFromExplorationObserver(Vector3 point, ObserverSight sight) =>
            sight.InRange(point) && (floors?.FloorAt(point) ?? 1) <= sight.Floor &&
            HasSightLine(sight.Origin, point, exploration: true);

        private bool TryReadObserver(SquadUnit unit, bool isNight, float weatherSight, WorldClock explorationClock,
            out ObserverSight sight)
        {
            sight = default;
            if (unit == null || !unit.isActiveAndEnabled || !unit.TryGetComponent<Combatant>(out var observer) ||
                !observer.Alive || unit.HasExtracted) return false;

            Vector3 origin = unit.transform.position;
            int floor = floors != null ? floors.FloorAt(origin) : unit.SightFloor;
            float baseRange = explorationClock == null ? settings.RangeAtFloor(floor, isNight) :
                settings.ExplorationRangeAtFloor(floor, explorationClock);
            sight = new ObserverSight(origin, floor, observer.SightRange(baseRange + weatherSight,
                nightExploration: explorationClock?.IsNight == true));
            return true;
        }

        private bool HasSightLine(Vector3 origin, Vector3 point, bool exploration) =>
            !occlusion.Blocks(origin, point, includeGround: floors != null,
                additionalBlocker: exploration ? blocksExploration : null) &&
            (floors == null || !floors.BlocksSight(origin, point));
    }
}
