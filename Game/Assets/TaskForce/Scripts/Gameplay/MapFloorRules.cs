using System.Collections.Generic;
using Unity.Collections;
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
        internal float FacilityWorkReach => float.IsFinite(layout.facilityWorkReach) && layout.facilityWorkReach >= .1f
            ? layout.facilityWorkReach : Encounter.PlacementReach;
        private readonly RaycastHit[] hits = new RaycastHit[8];
        private MapFloorSurface[] surfaces;
        [SerializeField] internal GeneralJumpLink[] generalJumpLinks;
        internal bool HasGeneralJumpLinks => generalJumpLinks is { Length: > 0 };
        private int groundMask, barricadeObstacles;
        private int displayedFloor;
        private int manualFloor;

        internal bool HasPlacementMarker => placementMarker != null;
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
            barricadeObstacles = LayerMask.GetMask("Default", "Obstacle", "Unit", "Water");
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

        internal bool TryGetLayeredExplorationArea(out Rect area)
        {
            area = default;
            bool found = false;
            foreach (var surface in surfaces)
            {
                if ((surface.DisplayFloor == 1 && surface.LogicalFloorTag.HasValue) ||
                    (groundMask & (1 << surface.gameObject.layer)) == 0 ||
                    !surface.TryGetComponent<Collider>(out var collider) || !collider.enabled) continue;

                var bounds = collider.bounds;
                var next = Rect.MinMaxRect(bounds.min.x, bounds.min.z, bounds.max.x, bounds.max.z);
                area = found ? Rect.MinMaxRect(Mathf.Min(area.xMin, next.xMin), Mathf.Min(area.yMin, next.yMin),
                    Mathf.Max(area.xMax, next.xMax), Mathf.Max(area.yMax, next.yMax)) : next;
                found = true;
            }
            return found;
        }

        internal Vector3 DisplayedExplorationPoint(Vector3 point) =>
            TryDisplayedExplorationSurface(point, out var hit) ? hit.point : point;

        internal bool TryDisplayedTerrainSurface(Vector2 flat, out Vector3 point, out int floor)
        {
            point = default;
            floor = 0;
            if (!layout.Bounds.Contains(flat) ||
                !TryDisplayedExplorationSurface(new Vector3(flat.x, 0, flat.y), out var hit)) return false;
            point = hit.point;
            floor = SurfaceFloor(hit);
            return true;
        }

        internal bool IsExplorationFloorDisplayed(Vector3 point) => IsExplorationFloorDisplayed(point, FloorAt(point));

        internal bool IsExplorationFloorDisplayed(Vector3 point, int floor) =>
            floor <= DisplayedFloor && TryDisplayedExplorationSurface(point, out var hit) && SurfaceFloor(hit) == floor;

        private bool TryDisplayedExplorationSurface(Vector3 point, out RaycastHit hit)
        {
            float height = layout.floorHeight * (DisplayedFloor + 1);
            var ray = new Ray(point + Vector3.up * height, Vector3.down);
            return Pick(ray, height + layout.floorHeight, groundMask, out hit);
        }

        internal int FloorAt(Vector3 point) =>
            TrySurface(point, out var hit) ? SurfaceFloor(hit) : 1;

        internal void CullMarkersAboveDisplayedFloor(List<Vector3> points)
        {
            // Small lists are cheaper to query on the main thread. Dense minimap lists use the same rays in a batch.
            const int batchThreshold = 384;
            int count = points.Count;
            int write = 0;
            if (count < batchThreshold)
            {
                for (int i = 0; i < count; i++)
                    if (FloorAt(points[i]) <= DisplayedFloor) points[write++] = points[i];
            }
            else
            {
                using var commandStorage = new NativeArray<RaycastCommand>(count, Allocator.TempJob, NativeArrayOptions.UninitializedMemory);
                using var results = new NativeArray<RaycastHit>(count, Allocator.TempJob);
                var commands = commandStorage;
                var query = new QueryParameters(groundMask, false, QueryTriggerInteraction.Ignore, Physics.queriesHitBackfaces);
                for (int i = 0; i < count; i++)
                    commands[i] = new RaycastCommand(SurfaceRayOrigin(points[i]), Vector3.down, query, SurfaceRayDistance);
                RaycastCommand.ScheduleBatch(commands, results, minCommandsPerJob: 32, maxHits: 1).Complete();

                for (int i = 0; i < count; i++)
                {
                    var hit = results[i];
                    int floor = hit.colliderEntityId == default ? 1 : SurfaceFloor(hit);
                    if (floor <= DisplayedFloor) points[write++] = points[i];
                }
            }

            points.RemoveRange(write, count - write);
        }

        internal bool TryResolveAreaFloor(Vector3 point, out int floor) =>
            TryResolveAreaFloor(layout, point, groundMask, out floor);

        // Checkpoint preflight can run before the training scene has bound its floor controller.
        internal static bool TryResolveAreaFloor(Map01Layout map, Vector3 point, out int floor) =>
            TryResolveAreaFloor(map, point, LayerMask.GetMask("Ground"), out floor);

        private static bool TryResolveAreaFloor(Map01Layout map, Vector3 point, int mask, out int floor)
        {
            floor = 0;
            if (!CheckpointNumber.Vector(point) || !map.Bounds.Contains(MapRoute.Flat(point)) ||
                !TrySurface(point, mask, out var hit)) return false;
            floor = SurfaceFloor(hit, map.floorHeight);
            return true;
        }

        private int SurfaceFloor(RaycastHit hit) => SurfaceFloor(hit, layout.floorHeight);

        private static int SurfaceFloor(RaycastHit hit, float floorHeight) =>
            hit.collider.TryGetComponent<MapFloorSurface>(out var surface)
                ? surface.FloorAt(hit.point, floorHeight) : 1;

        private bool TrySurface(Vector3 point, out RaycastHit hit) => TrySurface(point, groundMask, out hit);

        private const float SurfaceRayDistance = 1.5f;
        private static Vector3 SurfaceRayOrigin(Vector3 point) => point + Vector3.up * (SurfaceRayDistance * .5f);

        private static bool TrySurface(Vector3 point, int mask, out RaycastHit hit) =>
            Physics.Raycast(SurfaceRayOrigin(point), Vector3.down, out hit, SurfaceRayDistance, mask, QueryTriggerInteraction.Ignore);

        internal static bool CanPrepareGeneralJump(SquadUnit unit, out Combatant member)
        {
            member = null;
            return unit != null && !unit.HasExtracted && unit.Navigation.IsReady &&
                unit.TryGetComponent(out member) && member.CanReceiveMatchEffects && !member.IsProne && member.CanSprintOrJump;
        }

        internal bool TryGeneralJump(SquadUnit unit, Vector3 clicked, double now)
        {
            if (!CanPrepareGeneralJump(unit, out var member) || !unit.Navigation.GeneralJumpReady(now)) return false;

            GeneralJumpLanding completion = null;
            if (!TryResolveGeneralJump(unit.Navigation, clicked, out var landing, out int floor, out var connection) ||
                (connection.HasValue && !GeneralJumpLanding.TryPrepare(member, connection, out completion))) return false;
            if (!unit.Navigation.Agent.Warp(landing)) return false;

            member.ApplyOrder(Order.Stop, null, replaceSkillOrders: true);
            unit.SetSightFloor(floor);
            unit.Navigation.StartGeneralJumpCooldown(now);
            return completion?.TryComplete() ?? true;
        }

        internal bool TryRiotBreakthrough(UnitNavigation navigation, Vector3 directionPoint, float distance)
        {
            if (!navigation.IsReady || !InMap(directionPoint)) return false;
            var from = navigation.transform.position;
            var direction = MapRoute.Flat(directionPoint) - MapRoute.Flat(from);
            if (direction.sqrMagnitude == 0) return false;
            var offset = direction.normalized * distance;
            var destination = from + new Vector3(offset.x, 0, offset.y);
            return TrySameFloorDirectMove(navigation, from, destination, distance, out var landing, out _) &&
                navigation.Agent.Warp(landing);
        }

        internal bool TryPushRiotContact(NavMeshAgent agent, Vector2 direction, int floor) =>
            TryPushAlongFloor(agent, direction, floor, ClassSkills.RiotBreakthroughPush);

        internal bool TryPushAlongFloor(NavMeshAgent agent, Vector2 direction, int floor, float limit)
        {
            if (agent == null || !agent.isOnNavMesh) return false;
            Vector3 origin = agent.transform.position;
            if (!InMap(origin) || !TryJumpFloor(origin, out int originFloor) || originFloor != floor) return false;

            var filter = new NavMeshQueryFilter { agentTypeID = agent.agentTypeID, areaMask = agent.areaMask };
            var vector = new Vector3(direction.x, 0, direction.y);
            int steps = Mathf.CeilToInt(limit / .5f);
            float clear = 0;
            Vector3 destination = origin;
            for (int step = 1; step <= steps; step++)
            {
                float distance = limit * step / steps;
                if (CanLand(distance, out var landing))
                {
                    clear = distance;
                    destination = landing;
                    continue;
                }

                // Refine the last clear point without crossing the first obstruction.
                float blocked = distance;
                for (int attempt = 0; attempt < 6; attempt++)
                {
                    float probe = (clear + blocked) * .5f;
                    if (CanLand(probe, out landing))
                    {
                        clear = probe;
                        destination = landing;
                    }
                    else blocked = probe;
                }
                break;
            }

            return clear > 0 && agent.Warp(destination);

            bool CanLand(float distance, out Vector3 landing)
            {
                landing = default;
                var requested = origin + vector * distance;
                if (!InMap(requested) || !NavMesh.SamplePosition(requested, out var hit, .3f, filter) ||
                    !InMap(hit.position) || (MapRoute.Flat(hit.position) - MapRoute.Flat(requested)).sqrMagnitude > .0001f ||
                    !TryJumpFloor(hit.position, out int landingFloor) || landingFloor != floor ||
                    NavMesh.Raycast(origin, hit.position, out _, filter) ||
                    !HasJumpClearance(agent, origin, hit.position, sameFloor: true)) return false;
                landing = hit.position;
                return true;
            }
        }

        private bool TrySameFloorDirectMove(UnitNavigation navigation, Vector3 from, Vector3 clicked, float range,
            out Vector3 landing, out int floor)
        {
            landing = default;
            floor = 0;
            if (!InMap(from) || !InMap(clicked) || !GeneralJumpLink.WithinRange(from, clicked, range) ||
                // The production NavMesh is baked .25 m above this ground collider.
                !navigation.TrySpawnPosition(clicked, .3f, out landing) || !InMap(landing) ||
                (landing - from).sqrMagnitude < .0001f || !GeneralJumpLink.WithinRange(from, landing, range) ||
                !TryJumpFloor(from, out floor) || !TryJumpFloor(clicked, out int requestedFloor) ||
                requestedFloor != floor || !navigation.CanReachDirectly(landing)) return false;

            return HasSameFloorJumpCorridor(navigation.Agent, from, landing, floor);
        }

        internal bool TryPrepareCreatureLeap(NavMeshAgent agent, Vector3 from, Vector3 requested, float range,
            out Vector3 landing, bool requireFloorChange = false)
        {
            landing = default;
            if (!InMap(from) || !InMap(requested) || !TryJumpFloor(from, out int floor) || !TryJumpFloor(requested, out int requestedFloor)) return false;

            bool sameFloor = floor == requestedFloor;
            if (requireFloorChange && sameFloor) return false;
            var filter = new NavMeshQueryFilter { agentTypeID = agent.agentTypeID, areaMask = agent.areaMask };
            if (!NavMesh.SamplePosition(requested, out var hit, .3f, filter) || !InMap(hit.position) ||
                !TryJumpFloor(hit.position, out int landingFloor) || landingFloor != requestedFloor ||
                (hit.position - from).sqrMagnitude < .0001f || (hit.position - from).sqrMagnitude > range * range)
                return false;

            bool clear = sameFloor
                ? !NavMesh.Raycast(from, hit.position, out _, filter) && HasSameFloorJumpCorridor(agent, from, hit.position, floor)
                : SupportsLanding(hit.position) && HasJumpClearance(agent, from, hit.position);
            if (!clear) return false;

            landing = hit.position;
            return true;
        }

        private bool HasSameFloorJumpCorridor(NavMeshAgent agent, Vector3 from, Vector3 landing, int floor)
        {
            // Check support along the direct corridor, including the snapped destination.
            int steps = Mathf.CeilToInt(Vector3.Distance(from, landing) / .5f);
            for (int step = 1; step <= steps; step++)
                if (!TryJumpFloor(Vector3.Lerp(from, landing, (float)step / steps), out int along) || along != floor)
                    return false;
            return HasJumpClearance(agent, from, landing, sameFloor: true);
        }

        private bool TryJumpFloor(Vector3 point, out int floor)
        {
            floor = 0;
            if (!TrySurface(point, out var hit) || Mathf.Abs(hit.point.y - point.y) > .25f) return false;
            if (!hit.collider.TryGetComponent<MapFloorSurface>(out var surface))
            {
                floor = 1; // Existing Map01 ground is untagged and belongs to floor 1.
                return true;
            }
            if (surface.LogicalFloorTag is not int taggedFloor) return false;
            floor = taggedFloor;
            return true;
        }

        private bool InMap(Vector3 point) => layout.Bounds.Contains(new Vector2(point.x, point.z));

        internal bool TryResolveGeneralJump(UnitNavigation navigation, Vector3 clicked,
            out Vector3 landing, out int floor, out GeneralJumpFallRules.FloorConnection? connection)
        {
            connection = null;
            Vector3 from = navigation.transform.position;
            if (TrySameFloorDirectMove(navigation, from, clicked, GeneralJumpLink.Range, out landing, out floor))
                return true;
            if (!TryLinkedDrop(navigation, from, clicked, out landing, out var drop)) return false;
            floor = drop.LandingFloor.Value;
            connection = drop;
            return true;
        }

        private bool TryLinkedDrop(UnitNavigation navigation, Vector3 from, Vector3 clicked,
            out Vector3 landing, out GeneralJumpFallRules.FloorConnection connection)
        {
            landing = default;
            connection = default;
            if (!HasGeneralJumpLinks || !InMap(from)) return false;
            GeneralJumpLink chosen = null;
            foreach (var link in generalJumpLinks)
            {
                if (link == null || !link.TryGetConnection(out var candidate) || !link.Matches(from, clicked)) continue;
                if (chosen != null) return false;
                chosen = link;
                connection = candidate;
            }
            if (chosen == null || !navigation.TrySpawnPosition(chosen.landing.position, .2f, out landing) ||
                !InMap(landing) || landing.y >= from.y || !GeneralJumpLink.WithinRange(from, landing) ||
                !GeneralJumpLink.Supports(chosen.landingSurface, landing) ||
                !HasJumpClearance(navigation.Agent, from, landing)) return false;

            return true;
        }

        private static bool HasJumpClearance(NavMeshAgent agent, Vector3 from, Vector3 landing, bool sameFloor = false)
        {
            int mask = LayerMask.GetMask("Ground", "Obstacle", "Unit");
            float radius = agent.radius;
            float offset = .05f; // Keep the sweep clear of the supporting ground at each endpoint.
            Vector3 bottom = Vector3.up * (radius + offset);
            Vector3 top = Vector3.up * (Mathf.Max(radius, agent.height - radius) + offset);
            // Move across at the higher endpoint's elevation so the sweep can clear a deck edge.
            Vector3 corner = landing.y > from.y ? new(from.x, landing.y, from.z) : new(landing.x, from.y, landing.z);
            bool blocked = sameFloor ? Blocked(from, landing) : Blocked(from, corner) || Blocked(corner, landing);
            if (blocked) return false;
            foreach (var collider in Physics.OverlapCapsule(landing + bottom, landing + top, radius, mask, QueryTriggerInteraction.Ignore))
                if (!collider.transform.IsChildOf(agent.transform)) return false;
            return true;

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
                if (hit.distance >= best || IsAboveDisplay(hit)) continue;
                best = hit.distance;
                nearest = hit;
            }

            return best < float.PositiveInfinity;
        }

        private bool IsAboveDisplay(RaycastHit hit)
        {
            // A ramp is rendered as one piece, but its lower and upper halves belong to different floors.
            if (hit.collider.TryGetComponent<MapFloorSurface>(out var piece))
                return piece.FloorAt(hit.point, layout.floorHeight) > displayedFloor;
            var unit = hit.collider.GetComponentInParent<SquadUnit>();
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

        internal MapPlacementResult ReservePlacement(Vector3 point, double now, double expires, out Footprint reservation,
            bool barricade = false, float yaw = 0, bool restoring = false, bool trainingLandSupport = false)
        {
            var result = CheckPlacement(point, now, out reservation, barricade, yaw, restoring, trainingLandSupport);
            if (result != MapPlacementResult.Placed) return result;
            placements.RemoveAll(placed => now >= placed.Expires);
            reservation.Expires = expires;
            placements.Add(reservation);
            return result;
        }

        internal void ReleasePlacement(Footprint reservation) => placements.Remove(reservation);

        internal MapPlacementResult CheckPlacement(Vector3 point, double now) => CheckPlacement(point, now, out _);

        internal MapPlacementResult CheckTrainingLandSupportPlacement(Vector3 point, double now) =>
            CheckPlacement(point, now, out _, trainingLandSupport: true);

        internal bool TryFrontSupportPlacement(Transform owner, double now, out Vector3 point)
        {
            point = default;
            Vector3 forward = owner.forward;
            forward.y = 0;
            if (forward.sqrMagnitude < .0001f) return false;
            var requested = owner.position + forward.normalized * (PlacementWidth + FacilityWorkReach);
            if (!TrySurface(requested, out var surface) || FloorAt(owner.position) != FloorAt(surface.point) ||
                CheckPlacement(surface.point, now) != MapPlacementResult.Placed ||
                Physics.Linecast(owner.position + Vector3.up * .45f, surface.point + Vector3.up * .45f,
                    LayerMask.GetMask("Obstacle"), QueryTriggerInteraction.Ignore)) return false;
            Vector3 half = new(PlacementWidth * .325f, .5f, PlacementWidth * .325f);
            if (Physics.CheckBox(surface.point + Vector3.up * .5f, half, Quaternion.identity,
                barricadeObstacles, QueryTriggerInteraction.Ignore)) return false;
            point = surface.point;
            return true;
        }

        internal MapPlacementResult CheckBarricadePlacement(Vector3 point, float yaw, double now) =>
            CheckPlacement(point, now, out _, barricade: true, yaw: yaw);

        private MapPlacementResult CheckPlacement(Vector3 point, double now, out Footprint reservation,
            bool barricade = false, float yaw = 0, bool restoring = false, bool trainingLandSupport = false)
        {
            reservation = null;
            if (!float.IsFinite(point.x) || !float.IsFinite(point.y) || !float.IsFinite(point.z))
                return MapPlacementResult.OutsideMap;

            float half = layout.previewPlacementWidth * .5f;
            Rect footprint = new(point.x - half, point.z - half, half * 2, half * 2);
            if (!Contains(layout.Bounds, footprint)) return MapPlacementResult.OutsideMap;
            int floor = FloorAt(point);
            if (!AllowsPlacement(layout, floor, footprint, barricade || trainingLandSupport))
                return MapPlacementResult.ForbiddenTerrain;

            if (barricade)
            {
                if (!float.IsFinite(yaw) || !HasLandPlacementSurface(point, floor, yaw, PlacementWidth * .45f, PlacementWidth * .2f)) return MapPlacementResult.UnsupportedFloor;
                var halfExtents = new Vector3(PlacementWidth * .45f, .5f, PlacementWidth * .2f);
                if (!restoring && Physics.CheckBox(point + Vector3.up * .5f, halfExtents,
                        Quaternion.Euler(0, yaw, 0), barricadeObstacles, QueryTriggerInteraction.Ignore))
                    return MapPlacementResult.Occupied;
            }
            else if (trainingLandSupport)
            {
                if (!HasLandPlacementSurface(point, floor, 0, half, half))
                    return MapPlacementResult.UnsupportedFloor;
            }
            else
            {
                float y = point.y;
                if (!Supported(point) ||
                    !Supported(new Vector3(footprint.xMin, y, footprint.yMin)) ||
                    !Supported(new Vector3(footprint.xMin, y, footprint.yMax)) ||
                    !Supported(new Vector3(footprint.xMax, y, footprint.yMin)) ||
                    !Supported(new Vector3(footprint.xMax, y, footprint.yMax)))
                    return MapPlacementResult.UnsupportedFloor;
            }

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

        private bool HasLandPlacementSurface(Vector3 point, int floor, float yaw, float halfWidth, float halfDepth)
        {
            if (!TrySurface(point, out var center) || Mathf.Abs(point.y - center.point.y) > .25f ||
                !OnNavMesh(center) || center.normal.y <= 0) return false;

            var rotation = Quaternion.Euler(0, yaw, 0);
            for (int x = -1; x <= 1; x += 2)
                for (int z = -1; z <= 1; z += 2)
                {
                    Vector3 offset = rotation * new Vector3(x * halfWidth, 0, z * halfDepth);
                    offset.y = -Vector3.Dot(offset, center.normal) / center.normal.y;
                    if (!TrySurface(center.point + offset, out var hit) || !OnNavMesh(hit) ||
                        (hit.collider != center.collider && SurfaceFloor(hit) != floor)) return false;
                }
            return true;

            static bool OnNavMesh(RaycastHit hit) => NavMesh.SamplePosition(hit.point, out var nav, .5f, NavMesh.AllAreas) &&
                Mathf.Abs(hit.point.y - nav.position.y) <= .5f;
        }

        internal static bool AllowsPlacement(Map01Layout map, int floor, Rect footprint, bool barricade = false)
        {
            bool allowed = false;
            foreach (var zone in map.terrainZones)
            {
                if (zone.floor != floor || !zone.bounds.Overlaps(footprint)) continue;
                if (!zone.allowsPlacement || !zone.walkable) return false;
                if (Contains(zone.bounds, footprint)) allowed = true;
            }
            if (!barricade) return allowed;
            return floor > 1 || (map.GroundTraversable(footprint.center) &&
                map.GroundTraversable(footprint.min) && map.GroundTraversable(footprint.max) &&
                map.GroundTraversable(new Vector2(footprint.xMin, footprint.yMax)) &&
                map.GroundTraversable(new Vector2(footprint.xMax, footprint.yMin)));
        }

        private static bool Contains(Rect outer, Rect inner) =>
            inner.xMin >= outer.xMin && inner.xMax <= outer.xMax &&
            inner.yMin >= outer.yMin && inner.yMax <= outer.yMax;
    }
}
