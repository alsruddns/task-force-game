using UnityEngine;
using UnityEngine.AI;

namespace TaskForce.Rts
{
    internal sealed class CreatureNavigation : MonoBehaviour
    {
        private NavMeshAgent groundAgent;
        private NavMeshPath groundRefreshPath;
        private readonly Vector3[] firstGroundSegment = new Vector3[2];
        private float earlyRefreshDeadline = -1;
        private Rect bounds;
        private float speed;
        private NeutralCreatureCheckpoint direct;
        private MonsterDefinition directDefinition;

        internal double Health { get; private set; }
        internal int MaximumHealth { get; private set; }

        internal MonsterHabitat Habitat => direct.habitat;
        internal NeutralCreatureCheckpoint Snapshot => direct;
        internal bool HasDestination => groundAgent != null
            ? groundAgent.isOnNavMesh && (groundAgent.hasPath || groundAgent.pathPending) && CheckpointNumber.Vector(groundAgent.destination)
            : direct.moving;
        internal Vector3 Destination => groundAgent != null ? groundAgent.destination : direct.destination;

        internal void BindGround(NavMeshAgent agent) => groundAgent = agent;

        internal void BindDirect(MonsterCheckpoint saved, Rect mapBounds, MonsterDefinition definition)
        {
            Health = saved.health;
            MaximumHealth = (int)saved.maximum;
            BindDirectMovement(saved.DirectMovement, mapBounds, definition);
        }

        internal void BindDirectMovement(NeutralCreatureCheckpoint state, Rect mapBounds, MonsterDefinition definition)
        {
            directDefinition = definition;
            bounds = mapBounds;
            speed = definition.Speed;
            RestoreDirectMovement(state);
        }

        internal void RestoreDirectMovement(NeutralCreatureCheckpoint state)
        {
            direct = state;
            transform.position = direct.PositionAt(direct.anchor);
        }

        internal MonsterCheckpoint CaptureDirectMonster() =>
            MonsterCheckpoint.FromDirectMovement(direct, directDefinition, Health, MaximumHealth);

        // The destination refers to the map anchor. Direct movement retains the creature's saved height offset.
        internal bool SetDestination(Vector3 point)
        {
            if (groundAgent != null) return SetGroundDestination(point);
            if (!direct.ValidDestination(point) || !bounds.Contains(MapRoute.Flat(point))) return false;

            direct.moving = !direct.anchor.Equals(point);
            direct.destination = direct.moving ? point : Vector3.zero;
            return true;
        }

        internal bool TryRefreshMovingGroundGoal(Vector3 point, float now, float scheduledRefresh)
        {
            if (!HasCompleteGroundPath || now >= scheduledRefresh || earlyRefreshDeadline == scheduledRefresh) return false;
            float stopDistance = groundAgent.stoppingDistance;
            float minimumChange = Mathf.Max(stopDistance, groundAgent.radius);
            var previous = groundAgent.destination;
            bool nearingArrival = groundAgent.remainingDistance <= GroundRefreshHorizon(stopDistance, groundAgent.speed,
                scheduledRefresh - now, MapRoute.Flat(groundAgent.velocity).sqrMagnitude, groundAgent.acceleration);
            bool changedFloorHeight = Mathf.Abs(point.y - previous.y) > minimumChange;
            if (!(nearingArrival && changedFloorHeight) &&
                !NeedsEarlyGroundRefresh(MapRoute.Flat(transform.position), MapRoute.Flat(previous),
                    MapRoute.Flat(point), minimumChange, nearingArrival)) return false;

            // Try at most once before the next scheduled refresh. A failed replacement leaves the valid route in place.
            earlyRefreshDeadline = scheduledRefresh;
            return SetMovingGroundDestination(point);
        }

        internal static bool NeedsEarlyGroundRefresh(Vector2 position, Vector2 previousGoal, Vector2 nextGoal,
            float minimumChange, bool nearingArrival)
        {
            Vector2 change = nextGoal - previousGoal;
            float changeSquared = change.sqrMagnitude;
            float minimumSquared = minimumChange * minimumChange;
            if (changeSquared <= minimumSquared) return false;
            if (nearingArrival) return true;

            Vector2 previousHeading = (previousGoal - position).normalized;
            float along = Vector2.Dot(change, previousHeading);
            float acrossSquared = changeSquared - along * along;
            return along < -minimumChange || (acrossSquared > minimumSquared && acrossSquared >= along * along);
        }

        internal static float GroundRefreshHorizon(float stopDistance, float speed, float remainingSeconds,
            float velocitySquared, float acceleration)
        {
            float brakingDistance = acceleration > 0 ? velocitySquared / (2 * acceleration) : 0;
            return stopDistance + speed * remainingSeconds + brakingDistance;
        }

        internal static bool CoastsAwayFromGroundSegment(Vector2 velocity, Vector2 heading) =>
            heading.sqrMagnitude > .0001f && Vector2.Dot(velocity, heading.normalized) < -.05f;

        internal bool HasUsableGroundRoute => HasCompleteGroundPath && !groundAgent.isPathStale;

        internal bool SetMovingGroundDestination(Vector3 point) => SetGroundDestination(point, brakeOnReversal: true);

        private bool SetGroundDestination(Vector3 point, bool brakeOnReversal = false)
        {
            bool hasRoute = HasCompleteGroundPath;
            bool checkMomentum = brakeOnReversal && groundAgent.isOnNavMesh && !groundAgent.isOnOffMeshLink &&
                !groundAgent.pathPending && MapRoute.Flat(groundAgent.velocity).sqrMagnitude > .0025f;
            if (!hasRoute && !checkMomentum) return groundAgent.SetDestination(point);
            if (hasRoute && !groundAgent.isPathStale && groundAgent.destination.Equals(point)) return true;

            // A stale route can still carry the walker while its replacement is validated.
            groundRefreshPath ??= new NavMeshPath();
            if (!groundAgent.CalculatePath(point, groundRefreshPath) ||
                groundRefreshPath.status != NavMeshPathStatus.PathComplete) return false;

            bool coastingAway = false;
            if (checkMomentum && groundRefreshPath.GetCornersNonAlloc(firstGroundSegment) >= 2)
                coastingAway = CoastsAwayFromGroundSegment(MapRoute.Flat(groundAgent.velocity),
                    MapRoute.Flat(firstGroundSegment[1] - firstGroundSegment[0]));

            if (!groundAgent.SetPath(groundRefreshPath)) return false;
            // Cancel only the stale momentum that points away from the accepted first segment.
            // The agent still owns movement, turning and avoidance on the next step.
            if (coastingAway) groundAgent.velocity = Vector3.zero;
            return true;
        }

        internal bool HasLeapPath => HasCompleteGroundPath;

        private bool HasCompleteGroundPath => groundAgent != null && groundAgent.isOnNavMesh && !groundAgent.isStopped &&
            !groundAgent.pathPending && groundAgent.hasPath && groundAgent.pathStatus == NavMeshPathStatus.PathComplete;

        internal bool TryLeapAlongPath(MapFloorRules floors, float range)
        {
            var from = transform.position;
            var goal = groundAgent.destination;
            // The next walking corner may still be downstairs even when the assigned goal is just above.
            if (!floors.TryPrepareCreatureLeap(groundAgent, from, goal, range, out var landing, requireFloorChange: true))
            {
                var requested = from + Vector3.ClampMagnitude(groundAgent.steeringTarget - from, range);
                if (!floors.TryPrepareCreatureLeap(groundAgent, from, requested, range, out landing)) return false;
            }

            if ((goal - landing).sqrMagnitude < .0001f)
            {
                if (!groundAgent.Warp(landing)) return false;
                groundAgent.ResetPath();
                return true;
            }

            var filter = new NavMeshQueryFilter { agentTypeID = groundAgent.agentTypeID, areaMask = groundAgent.areaMask };
            var remainingPath = new NavMeshPath();
            if (!NavMesh.CalculatePath(landing, goal, filter, remainingPath) ||
                remainingPath.status != NavMeshPathStatus.PathComplete || !groundAgent.Warp(landing)) return false;

            // Commit the continuation immediately so a save on the landing frame keeps the goal.
            if (groundAgent.SetPath(remainingPath)) return true;
            if (groundAgent.Warp(from)) groundAgent.SetDestination(goal);
            return false;
        }

        internal void StopDirect() { direct.moving = false; direct.destination = Vector3.zero; }

        internal void Advance(float delta, float speedBonus = 0)
        {
            if (!direct.moving) return;
            direct.anchor = Vector3.MoveTowards(direct.anchor, direct.destination, (speed + speedBonus) * delta);
            transform.position = direct.PositionAt(direct.anchor);
            if (!direct.anchor.Equals(direct.destination)) return;
            direct.moving = false;
            direct.destination = Vector3.zero;
        }
    }
}
