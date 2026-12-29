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

        internal const float AutomaticPickupRange = 6;
        internal static bool WithinAutomaticPickupRange(float squaredDistance) =>
            squaredDistance <= AutomaticPickupRange * AutomaticPickupRange;

        internal void CollectAlongRoute(SquadUnit receiver, uint allowed)
        {
            if (!CanHandleInventory(receiver) || receiver.Inventory.IsUsing) return;
            Vector3 origin = receiver.transform.position;
            SupplyCrate nearest = null;
            float closest = float.PositiveInfinity;
            foreach (var crate in supplyCrates)
            {
                float distance = (origin - crate.Position).sqrMagnitude;
                if (!WithinAutomaticPickupRange(distance) || distance >= closest ||
                    !crate.MatchesAutomaticPickup(allowed) ||
                    !OnSameSupplyFloor(origin, crate.Position) || !VisibleSupply(crate) ||
                    !receiver.Navigation.CanReachDirectly(crate.Position) || HasManualPickup(crate)) continue;
                nearest = crate;
                closest = distance;
            }
            // The same atomic loose-bundle transfer used by manual pickup owns capacity,
            // stack limits, and IDs. A full bag leaves the pile and current route intact.
            if (nearest?.TakeLoose(receiver.Inventory) == SupplyActionResult.InventoryFull)
                receiver.Navigation.CancelAutomaticPickupTravel();
        }

        private bool HasManualPickup(SupplyCrate crate)
        {
            foreach (var member in squad)
                if (member != null && member.SkillOrders?.ReservesSupply(crate) == true) return true;
            return false;
        }

        internal SupplyActionResult? CheckTargetedSupply(SquadUnit receiver, SupplyCrate crate, int expectedRevision)
        {
            if (!CanHandleInventory(receiver)) return SupplyActionResult.ActionBlocked;
            return crate == null || !supplyCrates.Contains(crate) || crate.IsEmpty || crate.Revision != expectedRevision
                ? SupplyActionResult.EmptyCrate : null;
        }

        private bool CanContactSupply(SquadUnit receiver, SupplyCrate crate, Vector3 origin) =>
            crate.InRange(origin) && OnSameSupplyFloor(origin, crate.Position) &&
            (!crate.RequiresGroundContact || receiver.Navigation.CanReachDirectly(crate.Position));

        internal SupplyActionResult TakeTargetedSupply(SquadUnit receiver, SupplyCrate crate, int expectedRevision)
        {
            if (CheckTargetedSupply(receiver, crate, expectedRevision) is { } rejected) return rejected;

            Vector3 position = receiver.transform.position;
            if (!CanContactSupply(receiver, crate, position))
                return SupplyActionResult.NoCrateInRange;

            return crate.Take(receiver.Inventory, true, position);
        }
    }
}
