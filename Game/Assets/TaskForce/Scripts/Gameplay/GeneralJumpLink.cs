using UnityEngine;

namespace TaskForce.Rts
{
    // An authored one-way corridor. Endpoints are snapped to existing walkable surfaces at execution.
    public sealed class GeneralJumpLink : MonoBehaviour
    {
        internal const float Range = 9f;
        private const float EndpointTolerance = .5f;
        [SerializeField] internal Transform departure, landing;
        [SerializeField] internal MapFloorSurface departureSurface, landingSurface;

        internal bool TryGetConnection(out GeneralJumpFallRules.FloorConnection connection)
        {
            connection = default;
            if (!isActiveAndEnabled || departure == null || landing == null ||
                departureSurface == null || landingSurface == null ||
                departureSurface.LogicalFloorTag is not int upper ||
                landingSurface.LogicalFloorTag is not int lower || upper <= lower ||
                landing.position.y >= departure.position.y || !WithinRange(departure.position, landing.position) ||
                !Supports(departureSurface, departure.position) || !Supports(landingSurface, landing.position)) return false;

            connection = new GeneralJumpFallRules.FloorConnection(upper, lower);
            return true;
        }

        internal bool Matches(Vector3 from, Vector3 clicked) =>
            (from - departure.position).sqrMagnitude <= EndpointTolerance * EndpointTolerance &&
            (clicked - landing.position).sqrMagnitude <= EndpointTolerance * EndpointTolerance &&
            Supports(departureSurface, from) && Supports(landingSurface, clicked);

        internal static bool WithinRange(Vector3 from, Vector3 to, float range = Range) =>
            new Vector2(to.x - from.x, to.z - from.z).sqrMagnitude <= range * range;

        internal static bool Supports(MapFloorSurface surface, Vector3 point)
        {
            return surface.TryGetComponent<Collider>(out var collider) && collider.enabled && !collider.isTrigger &&
                collider.gameObject.layer == LayerMask.NameToLayer("Ground") &&
                collider.Raycast(new Ray(point + Vector3.up * .25f, Vector3.down), out var hit, .5f) &&
                hit.normal.y >= .98f;
        }

        [ContextMenu("Validate General Jump Link")]
        private void ValidateLink()
        {
            if (!TryGetConnection(out _))
                Debug.LogWarning("General jump link needs two supported endpoints on tagged floors, lower physically and logically, within 9 m.", this);
            else
                Debug.Log("General jump endpoints passed validation. Play Mode also checks walkable NavMesh and corridor clearance.", this);
        }

        private void OnDrawGizmosSelected()
        {
            if (departure == null || landing == null) return;
            Gizmos.color = Color.cyan;
            Vector3 aboveLanding = new(landing.position.x, departure.position.y, landing.position.z);
            Gizmos.DrawLine(departure.position, aboveLanding);
            Gizmos.DrawLine(aboveLanding, landing.position);
        }
    }
}