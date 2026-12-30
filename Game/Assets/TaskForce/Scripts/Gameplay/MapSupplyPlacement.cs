using UnityEngine;
using UnityEngine.AI;

namespace TaskForce.Rts
{
    public sealed class MapSupplyPlacement
    {
        private readonly Map01Layout layout;
        private readonly NavMeshPath path = new();
        private readonly Vector3 start;
        private readonly bool hasStart;
        private readonly int solid = LayerMask.GetMask("Obstacle");
        private readonly int ground = LayerMask.GetMask("Ground");

        public static bool CanConfigureObjectivePoint(Map01Layout layout, Map01Layout.ObjectivePoint point) =>
            SurvivalObjectives.ValidPoint(layout, point);

        public static bool CanConfigureFixedItem(SupplySettings settings, SupplySettings.EquipmentPlacement item) =>
            FixedItem(settings, item) != null;

        internal static ItemDefinition FixedItem(SupplySettings settings, SupplySettings.EquipmentPlacement item)
        {
            if (settings == null || item == null || item.floor < 1 || item.quantity < 1) return null;
            var definition = item.equipmentId switch
            {
                "aid" => ItemDefinition.ForSupply(settings.treatment),
                "cure" => ItemDefinition.ForSupply(settings.infectionCure),
                _ => InventoryCatalog.FindPickup(item.equipmentId)
            };
            return item.quantity != 1 && definition?.Kind is ItemKind.Primary or ItemKind.Armor ? null : definition;
        }

        public MapSupplyPlacement(Map01Layout layout)
        {
            this.layout = layout;
            hasStart = NavMesh.SamplePosition(layout.formationStart, out var origin, 2, NavMesh.AllAreas);
            start = origin.position;
        }

        internal bool TryResolveLanding(Vector3 point, out Vector3 position)
        {
            position = default;
            return CheckpointNumber.Vector(point) && FindFloor(point, out int floor) && TryResolve(point, floor, out position);
        }

        public bool TryResolve(Vector3 point, int floor, out Vector3 position) =>
            Resolve(point, floor, out position) == RoamingBlock.None;

        internal RoamingBlock Resolve(Vector3 point, int floor, out Vector3 position)
        {
            position = default;
            if (!hasStart) return RoamingBlock.Unreachable;
            if (floor < 1 || !float.IsFinite(point.y) || !layout.Bounds.Contains(new Vector2(point.x, point.z)) ||
                !NavMesh.SamplePosition(point, out var hit, .7f, NavMesh.AllAreas)) return RoamingBlock.Terrain;

            var sample = hit.position;
            var flat = new Vector2(sample.x, sample.z);
            if (!layout.Bounds.Contains(flat) || Mathf.Abs(point.y - sample.y) > .6f ||
                !FindFloor(sample, out int actualFloor) || floor != actualFloor ||
                (floor == 1 && (!layout.GroundTraversable(new Vector2(point.x, point.z)) || !layout.GroundTraversable(flat))))
                return RoamingBlock.Terrain;
            if (Physics.CheckSphere(sample + Vector3.up * .4f, .25f, solid, QueryTriggerInteraction.Ignore))
                return RoamingBlock.Collision;
            foreach (var zone in layout.terrainZones)
                if (zone.floor == floor && !zone.walkable && zone.bounds.Contains(flat)) return RoamingBlock.Terrain;
            if (!NavMesh.CalculatePath(start, sample, NavMesh.AllAreas, path) || path.status != NavMeshPathStatus.PathComplete)
                return RoamingBlock.Unreachable;
            position = sample;
            return RoamingBlock.None;
        }

        public bool FindFloor(Vector3 position, out int floor)
        {
            floor = 1;
            if (!Physics.Raycast(position + Vector3.up * .55f, Vector3.down, out var hit, 1.1f,
                ground, QueryTriggerInteraction.Ignore) || hit.normal.y < .65f) return false;
            if (hit.collider.TryGetComponent<MapFloorSurface>(out var surface))
                floor = surface.FloorAt(hit.point, layout.floorHeight);
            return true;
        }
    }
}
