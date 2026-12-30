using UnityEngine;

namespace TaskForce.Rts
{
    internal sealed class SightOcclusion
    {
        private readonly int obstacleCandidates = LayerMask.GetMask("Obstacle");
        private readonly int layeredCandidates = LayerMask.GetMask("Obstacle", "Ground");
        private readonly RaycastHit[] hits = new RaycastHit[8];

        internal bool Blocks(Vector3 source, Vector3 point, bool includeGround = false,
            System.Func<Ray, float, bool> additionalBlocker = null)
        {
            Vector3 delta = point - source;
            float distance = delta.magnitude;
            if (distance <= Mathf.Epsilon) return false;

            Ray ray = new(source + Vector3.up, delta / distance);
            if (additionalBlocker?.Invoke(ray, distance) == true) return true;

            // The fixed buffer handles the usual case without allocating.
            int mask = includeGround ? layeredCandidates : obstacleCandidates;
            int count = Physics.RaycastNonAlloc(ray, hits, distance, mask, QueryTriggerInteraction.Ignore);
            if (count == hits.Length)
            {
                // A full buffer may have omitted a tagged collider. Check all hits in that case.
                foreach (var hit in Physics.RaycastAll(ray, distance, mask, QueryTriggerInteraction.Ignore))
                    if (IsOccluder(hit)) return true;
                return false;
            }

            for (int index = 0; index < count; index++)
                if (IsOccluder(hits[index])) return true;
            return false;
        }

        private static bool IsOccluder(RaycastHit hit) =>
            hit.collider.TryGetComponent<SightOccluder>(out var blocker) && blocker.isActiveAndEnabled;
    }
}
