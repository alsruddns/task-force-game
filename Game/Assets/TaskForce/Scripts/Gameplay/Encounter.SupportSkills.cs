using System.Collections.Generic;
using UnityEngine;

namespace TaskForce.Rts
{
    public sealed partial class Encounter
    {
        private Map01Layout supportMap;
        private readonly FlareVision reconRadar = new();
        private readonly List<Combatant> illuminationSuppressors = new();

        internal bool ChangeCreatureDisruption(Vector3 origin, float radius, SkillRankData rank, bool apply)
        {
            double now = Time.timeAsDouble;
            var center = MapRoute.Flat(origin);
            bool changed = false;
            foreach (var creature in Actors)
            {
                if (creature == null || !creature.CanReceiveCreatureDisruption(rank.CreatureActionSpeedBonus, now) ||
                    (MapRoute.Flat(creature.transform.position) - center).sqrMagnitude > radius * radius ||
                    !SameSupportFloor(origin, creature.transform.position)) continue;

                if (!apply) return true;
                double duration = ClassSkills.CreatureDisruptionRules.DurationAtGrade(rank.Duration, creature.MonsterGrade);
                creature.ApplyCreatureDisruption(duration, rank.CreatureActionSpeedBonus, now);
                changed = true;
            }
            return changed;
        }

        private bool SuppressesInventoryIlluminationAt(Vector3 center)
        {
            var point = MapRoute.Flat(center);
            foreach (var creature in illuminationSuppressors)
            {
                if (creature == null || !creature.isActiveAndEnabled || !creature.CanReceiveMatchEffects) continue;

                float radius = creature.Monster.IlluminationSuppressionRadius;
                if ((MapRoute.Flat(creature.transform.position) - point).sqrMagnitude <= radius * radius) return true;
            }
            return false;
        }
        private readonly HashSet<Combatant> enemyDetectors = new();

        internal bool EnemiesDetect(Vector3 point)
        {
            foreach (var detector in enemyDetectors)
            {
                if (!detector.Alive) continue;
                float range = detector.StealthDetectionRadius;
                if ((detector.transform.position - point).sqrMagnitude <= range * range) return true;
            }
            return false;
        }

        internal bool CanEnemyTarget(Combatant target, double now) =>
            !target.IsConcealed(now) || EnemiesDetect(target.transform.position);

        private int? waveSightObstacles;

        internal bool HasNpcMovementSight(Vector3 origin, Vector3 point) =>
            (supportFloors == null || !supportFloors.BlocksSight(origin, point)) &&
            !Physics.Linecast(origin + Vector3.up, point + Vector3.up,
                waveSightObstacles ??= LayerMask.GetMask("Obstacle"), QueryTriggerInteraction.Ignore);

        internal bool WaveDetectorsSee(Vector3 point)
        {
            foreach (var detector in enemyDetectors)
            {
                if (!detector.Alive) continue;
                Vector3 origin = detector.transform.position;
                float range = detector.StealthDetectionRadius;
                if ((origin - point).sqrMagnitude <= range * range &&
                    (supportFloors == null || !supportFloors.BlocksSight(origin, point)) &&
                    !Physics.Linecast(origin + Vector3.up, point + Vector3.up,
                        waveSightObstacles ??= LayerMask.GetMask("Obstacle"), QueryTriggerInteraction.Ignore)) return true;
            }
            return false;
        }

        internal FlareVision ReconRadar => reconRadar;

        // Retained for pre-09C checkpoint fixtures. New casts create an installation.
        internal bool InstallLegacyReconReveal(Vector3 point, SkillRankData rank, double now, string owner = null)
        {
            if (supportFloors == null ||
                supportFloors.ReservePlacement(point, now, now + rank.Duration) != MapPlacementResult.Placed)
                return false;
            reconRadar.Add(point, now, new VisionSettings.FlareSettings
            {
                radius = rank.AreaRadius,
                durationSeconds = (float)rank.Duration
            }, planar: true, owner: owner);
            nextMarkerScan = 0;
            return true;
        }

        internal bool TryResolveReconLeapLanding(SquadUnit unit, Vector3 point, float range, out Vector3 landing, out int floor)
        {
            landing = default;
            floor = default;
            // Map01 has walkable NavMesh surfaces baked .25 m above the clicked ground.
            return unit != null && supportMap != null && supportMap.Bounds.Contains(MapRoute.Flat(point)) &&
                unit.Navigation.TryResolveSkillDestination(supportFloors, point, range, .3f, out landing) &&
                supportMap.Bounds.Contains(MapRoute.Flat(landing)) &&
                supportFloors.TryResolveAreaFloor(landing, out floor) && supportFloors.SupportsLanding(landing);
        }

        internal bool TryLandReconLeap(SquadUnit unit, Vector3 point, float range)
        {
            if (!TryResolveReconLeapLanding(unit, point, range, out var landing, out int floor) ||
                !unit.Navigation.Agent.Warp(landing)) return false;

            unit.Navigation.Stop();
            unit.SetSightFloor(floor);
            InvalidateExplorationShade();
            nextMarkerScan = 0;
            return true;
        }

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

        private void AddPlanarReveal(Vector3 point, float radius, float seconds, RevealSource source = RevealSource.General,
            float movementSlow = 0)
        {
            FlareVision.Add(point, Time.timeAsDouble, new VisionSettings.FlareSettings
            {
                radius = radius,
                durationSeconds = seconds
            }, planar: true, source: source, movementSlow: movementSlow);
            InvalidateExplorationShade();
            nextMarkerScan = 0;
        }
    }
}
