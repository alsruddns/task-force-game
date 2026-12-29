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

        internal string DescribeSupportPickup(SquadUnit receiver, SupplyCrate crate) =>
            crate != null && CanHandleInventory(receiver) && SupplyVisibility(crate) == SupplyMarkerVisibility.Normal
                ? SupplyMarkers.DescribeSupportPickup(crate, receiver.Inventory) : null;

        internal SupplyActionResult? CheckTargetedSupply(SquadUnit receiver, SupplyCrate crate, int expectedRevision)
        {
            if (!CanHandleInventory(receiver)) return SupplyActionResult.ActionBlocked;
            return crate == null || !supplyCrates.Contains(crate) || crate.IsEmpty || crate.Revision != expectedRevision
                ? SupplyActionResult.EmptyCrate : null;
        }

        internal SupplyActionResult TakeTargetedSupply(SquadUnit receiver, SupplyCrate crate, int expectedRevision)
        {
            if (CheckTargetedSupply(receiver, crate, expectedRevision) is { } rejected) return rejected;

            Vector3 position = receiver.transform.position;
            if (!OnSameSupplyFloor(position, crate.Position) || !crate.InRange(position))
                return SupplyActionResult.NoCrateInRange;

            return crate.Take(receiver.Inventory, true, position);
        }
    }
}
