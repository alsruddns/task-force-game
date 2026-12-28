using UnityEngine;

namespace TaskForce.Rts
{
    public sealed partial class Encounter
    {
        private MapFloorRules supportFloors;
        internal bool SameSupportFloor(Vector3 origin, Vector3 destination) =>
            supportFloors == null || supportFloors.FloorAt(origin) == supportFloors.FloorAt(destination);

        internal bool CanReachSupport(UnitNavigation navigation, Vector3 destination) =>
            SameSupportFloor(navigation.transform.position, destination) && navigation.CanReachDirectly(destination);

        private void AdvanceCorpseCooldowns(double now)
        {
            foreach (var unit in squad)
                if (unit != null && unit.TryGetComponent<Combatant>(out var actor) && actor.IsSquadCorpse)
                    unit.SkillOrders?.AdvanceCooldowns(now);
        }

        private const float CorpseMarkerWidth = 110, CorpseMarkerHeight = 24;

        private bool TryCorpseMarker(Camera camera, Combatant actor, out Rect screen)
        {
            screen = default;
            if (actor == null || !actor.IsSquadCorpse) return false;
            var point = actor.transform.position;
            if (supportFloors != null && supportFloors.FloorAt(point) > supportFloors.DisplayedFloor) return false;
            var anchor = camera.WorldToScreenPoint(point + Vector3.up * .25f);
            if (anchor.z <= 0) return false;
            screen = new Rect(anchor.x - CorpseMarkerWidth * .5f, anchor.y - CorpseMarkerHeight * .5f,
                CorpseMarkerWidth, CorpseMarkerHeight);
            return true;
        }

        internal Combatant PickCorpse(Camera camera, Vector2 pointer)
        {
            Combatant closest = null;
            float distance = float.PositiveInfinity;
            foreach (var unit in squad)
            {
                if (unit == null || !unit.TryGetComponent<Combatant>(out var actor)) continue;
                if (!TryCorpseMarker(camera, actor, out var marker) || !marker.Contains(pointer)) continue;
                float candidate = (marker.center - pointer).sqrMagnitude;
                if (candidate >= distance) continue;
                closest = actor;
                distance = candidate;
            }
            return closest;
        }

        private void DrawCorpses(Camera camera)
        {
            foreach (var unit in squad)
            {
                if (unit == null || !unit.TryGetComponent<Combatant>(out var actor)) continue;
                if (!TryCorpseMarker(camera, actor, out var marker)) continue;
                marker.y = Screen.height - marker.yMax;
                UiText.DrawMarker(marker, "CorpseMarker");
            }
        }

        internal SupplyActionResult RecoverCorpseItem(SquadUnit receiver, Combatant corpse)
        {
            if (!CanHandleInventory(receiver) || corpse == null || !corpse.IsSquadCorpse ||
                !corpse.TryGetComponent<SquadUnit>(out var unit) || !squad.Contains(unit))
                return SupplyActionResult.TransferUnavailable;
            if (!UnitInventory.InTransferRange(receiver.transform.position, corpse.transform.position) ||
                !CanReachSupport(receiver.Navigation, corpse.transform.position))
                return SupplyActionResult.TransferTooFar;

            for (int slot = 0; slot < UnitInventory.SlotCount; slot++)
                if (unit.Inventory.TransferTo(receiver.Inventory, slot, 1))
                    return SupplyActionResult.ItemsTransferred;
            return SupplyActionResult.TransferUnavailable;
        }
    }
}
