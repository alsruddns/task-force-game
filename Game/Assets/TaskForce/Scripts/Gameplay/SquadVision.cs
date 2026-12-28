using UnityEngine;

namespace TaskForce.Rts
{
    internal sealed class SquadVision
    {
        private readonly UnitSelection selection;
        private readonly VisionSettings settings;
        private readonly SightOcclusion occlusion = new();
        private readonly MapFloorRules floors;
        internal FlareVision Flares { get; } = new();

        internal SquadVision(UnitSelection selection, VisionSettings settings, MapFloorRules floors = null)
        {
            settings.Validate();
            this.selection = selection;
            this.settings = settings;
            this.floors = floors;
        }

        internal void AddFlare(Vector3 point, double now) =>
            Flares.Add(point, now, settings.testFlare, planar: floors != null);

        internal bool CanSee(Vector3 point, double now, bool isNight = false, float weatherSight = 0)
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
                float range = observer.SightRange(settings.RangeAtFloor(floor, isNight) + weatherSight);
                if (targetFloor > floor || (point - origin).sqrMagnitude > range * range) continue;
                if (!occlusion.Blocks(origin, point, includeGround: floors != null) &&
                    (floors == null || !floors.BlocksSight(origin, point))) return true;
            }

            return false;
        }
    }
}
