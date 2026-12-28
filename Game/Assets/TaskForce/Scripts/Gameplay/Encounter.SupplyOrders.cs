using UnityEngine;

namespace TaskForce.Rts
{
    public sealed partial class Encounter
    {
        private SupplyMarkerVisibility SupplyVisibility(SupplyCrate crate)
        {
            if (supportFloors != null && supportFloors.FloorAt(crate.Position) > supportFloors.DisplayedFloor)
                return SupplyMarkerVisibility.Hidden;
            if (!CoreMatch || VisibleSupply(crate)) return SupplyMarkerVisibility.Normal;
            return DetectsSupplyWithRadar(crate) ? SupplyMarkerVisibility.Radar : SupplyMarkerVisibility.Hidden;
        }

        internal SupplyCrate PickSupply(Camera camera, Vector2 pointer) =>
            SupplyMarkers.Pick(camera, supplyCrates, pointer, SupplyVisibility);

        internal SupplyActionResult TakeTargetedSupply(SquadUnit receiver, SupplyCrate crate, int expectedRevision)
        {
            if (!CanHandleInventory(receiver)) return SupplyActionResult.ActionBlocked;
            if (crate == null || !supplyCrates.Contains(crate) || crate.IsEmpty || crate.Revision != expectedRevision)
                return SupplyActionResult.EmptyCrate;

            Vector3 position = receiver.transform.position;
            if (!OnSameSupplyFloor(position, crate.Position) || !crate.InRange(position))
                return SupplyActionResult.NoCrateInRange;

            return crate.Take(receiver.Inventory, true, position);
        }
    }
}
