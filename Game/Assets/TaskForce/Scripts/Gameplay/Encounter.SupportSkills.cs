using System.Collections.Generic;
using UnityEngine;

namespace TaskForce.Rts
{
    public sealed partial class Encounter
    {
        private Map01Layout supportMap;

        internal IEnumerable<Combatant> SupportUnits(Combatant caster, float radius)
        {
            Vector3 center = caster.transform.position;
            float limit = radius * radius;
            foreach (var member in squad)
            {
                if (member == null || member.HasExtracted || !member.TryGetComponent<Combatant>(out var target) ||
                    !target.Alive || (member.transform.position - center).sqrMagnitude > limit) continue;
                yield return target;
            }
        }

        internal bool CanPlaceTrainingFlare(Vector3 point) => squadVision != null && supportMap != null &&
            float.IsFinite(point.y) && supportMap.Bounds.Contains(new Vector2(point.x, point.z));

        internal bool PlaceTrainingFlare(Vector3 point, float radius, float seconds)
        {
            if (!CanPlaceTrainingFlare(point)) return false;
            AddPlanarReveal(point, radius, seconds);
            return true;
        }

        private void AddPlanarReveal(Vector3 point, float radius, float seconds)
        {
            FlareVision.Add(point, Time.timeAsDouble, new VisionSettings.FlareSettings
            {
                radius = radius,
                durationSeconds = seconds
            }, planar: true);
            nextMarkerScan = 0;
        }
    }
}
