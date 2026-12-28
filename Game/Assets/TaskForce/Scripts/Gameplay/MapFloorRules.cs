using System.Collections.Generic;
using UnityEngine;
using UnityEngine.AI;

namespace TaskForce.Rts
{
    public enum MapPlacementResult { Placed, OutsideMap, ForbiddenTerrain, UnsupportedFloor, Occupied }

    public sealed class MapFloorRules : MonoBehaviour
    {
        [SerializeField] private Map01Layout layout;
        [SerializeField] private UnitSelection selection;
        [SerializeField] private GameObject placementMarker;
        internal sealed class Footprint
        {
            internal int Floor;
            internal Rect Area;
            internal double Expires;
        }
        private readonly List<Footprint> placements = new();
        internal float PlacementWidth => layout.previewPlacementWidth;
        private readonly RaycastHit[] hits = new RaycastHit[8];
        private MapFloorSurface[] surfaces;
        [SerializeField] internal GeneralJumpLink[] generalJumpLinks;
        internal bool HasGeneralJumpLinks => generalJumpLinks is { Length: > 0 };
        private int groundMask;
        private int displayedFloor;
        private int manualFloor;

        internal bool AutomaticDisplay => manualFloor == 0;
        internal int DisplayedFloor => displayedFloor;

        internal void BindLayout(Map01Layout map, UnitSelection units)
        {
            layout = map;
            selection = units;
        }

        private void Awake()
        {
            groundMask = LayerMask.GetMask("Ground");
            surfaces = FindObjectsByType<MapFloorSurface>(FindObjectsSortMode.None);
            SetDisplay(1);
        }

        private void LateUpdate()
        {
            int floor = manualFloor > 0 ? manualFloor :
                selection.Selected.Count == 0 ? 1 : FloorAt(selection.Selected[0].transform.position);
            SetDisplay(floor);
        }

        internal void CycleFloor()
        {
            manualFloor = (manualFloor + 1) % (layout.regions[0].floors + 1);
            LateUpdate();
        }

        private void SetDisplay(int floor)
        {
            if (displayedFloor == floor) return;
            displayedFloor = floor;
            foreach (var surface in surfaces) surface.Display(floor);
        }

        internal int FloorAt(Vector3 point)
        {
            if (TrySurface(point, out var hit))
                return hit.collider.TryGetComponent<MapFloorSurface>(out var surface)
                    ? surface.FloorAt(hit.point, layout.floorHeight) : 1;
            return 1;
        }

        private bool TrySurface(Vector3 point, out RaycastHit hit) =>
            Physics.Raycast(point + Vector3.up * .75f, Vector3.down, out hit, 1.5f, groundMask, QueryTriggerInteraction.Ignore);

        internal bool TryGeneralJump(SquadUnit unit, Vector3 clicked, double now)
        {
            if (!HasGeneralJumpLinks || unit == null || unit.HasExtracted || !unit.Navigation.IsReady ||
                !unit.Navigation.GeneralJumpReady(now) || !unit.TryGetComponent<Combatant>(out var member)) return false;

            Vector3 from = unit.transform.position;
            GeneralJumpLink chosen = null;
            GeneralJumpFallRules.FloorConnection connection = default;
            foreach (var link in generalJumpLinks)
            {
                if (link == null || !link.TryGetConnection(out var candidate) || !link.Matches(from, clicked)) continue;
                if (chosen != null) return false;
                chosen = link;
                connection = candidate;
            }
            if (chosen == null || !layout.Bounds.Contains(new Vector2(from.x, from.z)) ||
                !unit.Navigation.TrySpawnPosition(chosen.landing.position, .2f, out var landing) ||
                !layout.Bounds.Contains(new Vector2(landing.x, landing.z)) || landing.y >= from.y ||
                !GeneralJumpLink.WithinRange(from, landing) || !GeneralJumpLink.Supports(chosen.landingSurface, landing) ||
                !HasJumpClearance(unit.Navigation.Agent, from, landing) ||
                !GeneralJumpLanding.TryPrepare(member, connection, out var completion) ||
                !unit.Navigation.Agent.Warp(landing)) return false;

            member.ApplyOrder(Order.Stop, null, replaceSkillOrders: true);
            unit.SetSightFloor(connection.LandingFloor.Value);
            unit.Navigation.StartGeneralJumpCooldown(now);
            return completion.TryComplete();
        }

        private static bool HasJumpClearance(NavMeshAgent agent, Vector3 from, Vector3 landing)
        {
            int mask = LayerMask.GetMask("Ground", "Obstacle", "Unit");
            float radius = agent.radius;
            float offset = .05f; // Keep the sweep clear of the supporting ground at each endpoint.
            Vector3 bottom = Vector3.up * (radius + offset);
            Vector3 top = Vector3.up * (Mathf.Max(radius, agent.height - radius) + offset);
            Vector3 aboveLanding = new(landing.x, from.y, landing.z);
            return !Blocked(from, aboveLanding) && !Blocked(aboveLanding, landing) &&
                !Physics.CheckCapsule(landing + bottom, landing + top, radius, mask, QueryTriggerInteraction.Ignore);

            bool Blocked(Vector3 start, Vector3 end)
            {
                Vector3 delta = end - start;
                return delta.sqrMagnitude > 0 && Physics.CapsuleCast(start + bottom, start + top, radius,
                    delta.normalized, delta.magnitude, mask, QueryTriggerInteraction.Ignore);
            }
        }

        internal bool AllowsMoveSnap(Vector3 requested, Vector3 sampled)
        {
            return Mathf.Abs(requested.y - sampled.y) <= .7f && FloorAt(requested) == FloorAt(sampled);
        }

        internal bool SupportsLanding(Vector3 point) => TrySurface(point, out var hit) &&
            Mathf.Abs(point.y - hit.point.y) <= .25f && hit.normal.y >= .98f;

        internal bool Pick(Ray ray, float distance, int mask, out RaycastHit nearest)
        {
            int count = Physics.RaycastNonAlloc(ray, hits, distance, mask, QueryTriggerInteraction.Ignore);
            RaycastHit[] found = count == hits.Length
                ? Physics.RaycastAll(ray, distance, mask, QueryTriggerInteraction.Ignore) : hits;
            if (found != hits) count = found.Length;
            nearest = default;
            float best = float.PositiveInfinity;
            for (int i = 0; i < count; i++)
            {
                var hit = found[i];
                if (hit.distance >= best || IsAboveDisplay(hit.collider)) continue;
                best = hit.distance;
                nearest = hit;
            }

            return best < float.PositiveInfinity;
        }

        private bool IsAboveDisplay(Collider collider)
        {
            if (collider.TryGetComponent<MapFloorSurface>(out var piece))
                return piece.DisplayFloor > displayedFloor;
            var unit = collider.GetComponentInParent<SquadUnit>();
            return unit != null && FloorAt(unit.transform.position) > displayedFloor;
        }

        // Layout zones are world-space volumes. They supplement the existing tagged obstacle colliders.
        internal bool BlocksSight(Vector3 source, Vector3 target)
        {
            Vector3 delta = target - source;
            float distance = delta.magnitude;
            if (distance <= Mathf.Epsilon) return false;
            Ray ray = new(source + Vector3.up, delta / distance);
            foreach (var zone in layout.terrainZones)
            {
                if (!zone.blocksSight) continue;
                var center = zone.bounds.center;
                var box = new Bounds(new Vector3(center.x, (zone.floor - .5f) * layout.floorHeight, center.y),
                    new Vector3(zone.bounds.width, layout.floorHeight, zone.bounds.height));
                if (box.IntersectRay(ray, out float entry) && entry < distance) return true;
            }
            return false;
        }

        public MapPlacementResult RequestPlacement(Vector3 point)
        {
            var result = ReservePlacement(point, Time.timeAsDouble, double.PositiveInfinity);
            if (result == MapPlacementResult.Placed) Instantiate(placementMarker, point, Quaternion.identity, transform);
            return result;
        }

        internal MapPlacementResult ReservePlacement(Vector3 point, double now, double expires) =>
            ReservePlacement(point, now, expires, out _);

        internal MapPlacementResult ReservePlacement(Vector3 point, double now, double expires, out Footprint reservation)
        {
            var result = CheckPlacement(point, now, out reservation);
            if (result != MapPlacementResult.Placed) return result;
            placements.RemoveAll(placed => now >= placed.Expires);
            reservation.Expires = expires;
            placements.Add(reservation);
            return result;
        }

        internal void ReleasePlacement(Footprint reservation) => placements.Remove(reservation);

        internal MapPlacementResult CheckPlacement(Vector3 point, double now) => CheckPlacement(point, now, out _);

        private MapPlacementResult CheckPlacement(Vector3 point, double now, out Footprint reservation)
        {
            reservation = null;
            if (!float.IsFinite(point.x) || !float.IsFinite(point.y) || !float.IsFinite(point.z))
                return MapPlacementResult.OutsideMap;

            float half = layout.previewPlacementWidth * .5f;
            Rect footprint = new(point.x - half, point.z - half, half * 2, half * 2);
            if (!Contains(layout.Bounds, footprint)) return MapPlacementResult.OutsideMap;
            int floor = FloorAt(point);
            if (!AllowsPlacement(layout, floor, footprint)) return MapPlacementResult.ForbiddenTerrain;

            float y = point.y;
            if (!Supported(point) ||
                !Supported(new Vector3(footprint.xMin, y, footprint.yMin)) ||
                !Supported(new Vector3(footprint.xMin, y, footprint.yMax)) ||
                !Supported(new Vector3(footprint.xMax, y, footprint.yMin)) ||
                !Supported(new Vector3(footprint.xMax, y, footprint.yMax)))
                return MapPlacementResult.UnsupportedFloor;

            foreach (var placed in placements)
                if (now < placed.Expires && placed.Floor == floor && placed.Area.Overlaps(footprint))
                    return MapPlacementResult.Occupied;

            reservation = new Footprint { Floor = floor, Area = footprint };
            return MapPlacementResult.Placed;

            bool Supported(Vector3 sample) => TrySurface(sample, out var hit) &&
                Mathf.Abs(sample.y - hit.point.y) <= .25f && hit.normal.y >= .98f &&
                FloorAt(hit.point) == floor && NavMesh.SamplePosition(hit.point, out var nav, .5f, NavMesh.AllAreas) &&
                Mathf.Abs(hit.point.y - nav.position.y) <= .5f;
        }

        internal static bool AllowsPlacement(Map01Layout map, int floor, Rect footprint)
        {
            bool allowed = false;
            foreach (var zone in map.terrainZones)
            {
                if (zone.floor != floor || !zone.bounds.Overlaps(footprint)) continue;
                if (!zone.allowsPlacement || !zone.walkable) return false;
                if (Contains(zone.bounds, footprint)) allowed = true;
            }
            return allowed;
        }

        private static bool Contains(Rect outer, Rect inner) =>
            inner.xMin >= outer.xMin && inner.xMax <= outer.xMax &&
            inner.yMin >= outer.yMin && inner.yMax <= outer.yMax;
    }
}
