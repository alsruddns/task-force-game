using UnityEngine;

namespace TaskForce.Rts
{
    internal sealed class SquadVision
    {
        private readonly UnitSelection selection;
        private readonly VisionSettings settings;
        private readonly SightOcclusion occlusion = new();
        internal FlareVision Flares { get; } = new();

        internal SquadVision(UnitSelection selection, VisionSettings settings)
        {
            settings.Validate();
            this.selection = selection;
            this.settings = settings;
        }

        internal bool CanSee(Vector3 point, double now)
        {
            if (Flares.Covers(point, now)) return true;

            // Query live roster entries only for a candidate in range, a shot, or the periodic HUD refresh.
            foreach (var unit in selection.Units)
                if (unit != null && unit.isActiveAndEnabled &&
                    unit.TryGetComponent<Combatant>(out var observer) && observer.Alive &&
                    settings.Covers(unit.transform.position, unit.SightFloor, point) &&
                    !occlusion.Blocks(unit.transform.position, point))
                    return true;

            return false;
        }
    }
}
