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

        internal bool CanSee(Vector3 point, double now, bool isNight = false, float weatherSight = 0,
            WorldClock explorationClock = null)
        {
            if (Flares.Covers(point, now)) return true;

            // Query live roster entries only for a candidate in range, a shot, or the periodic HUD refresh.
            int targetFloor = floors != null ? floors.FloorAt(point) : 1;
            foreach (var unit in selection.Units)
            {
                if (unit == null || !unit.isActiveAndEnabled ||
                    !unit.TryGetComponent<Combatant>(out var observer) || !observer.Alive || unit.HasExtracted) continue;
                Vector3 origin = unit.transform.position;
                int floor = floors != null ? floors.FloorAt(origin) : unit.SightFloor;
                float baseRange = explorationClock == null ? settings.RangeAtFloor(floor, isNight) :
                    settings.ExplorationRangeAtFloor(floor, explorationClock);
                float range = observer.SightRange(baseRange + weatherSight);
                if (targetFloor > floor || (point - origin).sqrMagnitude > range * range) continue;
                if (!occlusion.Blocks(origin, point, includeGround: floors != null,
                        additionalBlocker: explorationClock != null ? blocksExploration : null) &&
                    (floors == null || !floors.BlocksSight(origin, point))) return true;
            }

            return false;
        }
    }
}
