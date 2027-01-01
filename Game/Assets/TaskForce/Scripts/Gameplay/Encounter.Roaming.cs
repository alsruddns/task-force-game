using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.AI;

namespace TaskForce.Rts
{
    public sealed partial class Encounter
    {
        private readonly List<Combatant> squadCombatants = new();
        internal IReadOnlyList<Combatant> SquadCombatants => squadCombatants;
        internal RoamingRun Roaming { get; private set; }
        private readonly Dictionary<string, Rect> roamingRegions = new(StringComparer.Ordinal);
        private MapSupplyPlacement roamingPlacement;
        private Func<RoamingRun.Request, RoamingBlock> spawnRoaming;
        private float roamingProximitySquared;
        private int roamingAttempts;
        private readonly Collider[] roamingOverlap = new Collider[16];
        private readonly List<Vector3> roamingFrameSpawns = new();
        private NavMeshPath roamingPatrolPath;
        private int roamingPhysicsFrame = -1, patrolFrame = -1, patrolChecks;

        private void StartRoaming(Map01Layout map, RoamingSettings savedSettings = null)
        {
            try
            {
                var settings = savedSettings ?? map.roaming;
                var run = new RoamingRun(settings, matchSeed ^ RoamingSeedSalt, MonsterCatalog.Live);
                roamingPlacement = new MapSupplyPlacement(map);
                roamingPatrolPath = new NavMeshPath();
                roamingProximitySquared = settings.minimumSquadDistance * settings.minimumSquadDistance;
                roamingAttempts = settings.attemptsPerSlot;
                var half = Vector2.one * (settings.regionWidth * .5f);
                foreach (var region in map.regions)
                {
                    Vector2 min = Vector2.Max(map.Bounds.min, region.center - half);
                    Vector2 max = Vector2.Min(map.Bounds.max, region.center + half);
                    if (!string.IsNullOrWhiteSpace(region.id) && max.x > min.x && max.y > min.y)
                        roamingRegions.TryAdd(region.id, Rect.MinMaxRect(min.x, min.y, max.x, max.y));
                }
                spawnRoaming = SpawnRoamingMonster;
                Roaming = run;
            }
            catch (ArgumentException error)
            {
                Debug.LogWarning("Map01 roaming: " + error.Message);
            }
        }

        internal void AdvanceRoaming(double seconds) => Roaming?.Advance(seconds, spawnRoaming);

        internal RoamingBlock CheckRoamingSpawn(Vector2 candidate, Rect region, out Vector3 point)
        {
            point = default;
            if (!region.Contains(candidate)) return RoamingBlock.OutsideRegion;
            var terrain = roamingPlacement.Resolve(new Vector3(candidate.x, 0, candidate.y), 1, out var ground);
            if (terrain != RoamingBlock.None) return terrain;
            Vector2 actual = MapRoute.Flat(ground);
            if (!region.Contains(actual)) return RoamingBlock.OutsideRegion;
            foreach (var ally in squadCombatants)
                if (ally.Alive && ally.InstallationOwner?.HasExtracted == false &&
                    (actual - MapRoute.Flat(ally.transform.position)).sqrMagnitude <= roamingProximitySquared)
                    return RoamingBlock.NearSquad;
            if (CanSquadSee(ground) || reconRadar.Covers(ground, Time.timeAsDouble)) return RoamingBlock.Visible;
            if (RoamingSiteOccupied(ground)) return RoamingBlock.Collision;
            point = ground;
            return RoamingBlock.None;
        }

        private bool RoamingSiteOccupied(Vector3 point)
        {
            foreach (var spawned in roamingFrameSpawns)
                if ((point - spawned).sqrMagnitude < 1) return true;
            int count = Physics.OverlapCapsuleNonAlloc(point + Vector3.up * .51f, point + Vector3.up * 1.5f,
                .5f, roamingOverlap, Physics.AllLayers, QueryTriggerInteraction.Ignore);
            if (count == roamingOverlap.Length) return true;
            for (int i = 0; i < count; i++)
            {
                var item = roamingOverlap[i];
                if (item.GetComponentInParent<Combatant>()?.Alive == true ||
                    item.GetComponentInParent<InstalledStructure>()?.Active == true ||
                    item.gameObject.layer == LayerMask.NameToLayer("Obstacle")) return true;
            }
            return false;
        }

        private RoamingBlock SpawnRoamingMonster(RoamingRun.Request request)
        {
            if (!roamingRegions.TryGetValue(request.Region, out var region)) return RoamingBlock.OutsideRegion;
            if (Time.frameCount != roamingPhysicsFrame)
            {
                roamingPhysicsFrame = Time.frameCount;
                roamingFrameSpawns.Clear();
                Physics.SyncTransforms();
            }
            var random = new CheckpointRandom(request.SiteSeed);
            var outcome = RoamingBlock.Terrain;
            for (int i = 0; i < roamingAttempts; i++)
            {
                var candidate = RandomPoint(region, random);
                outcome = CheckRoamingSpawn(candidate, region, out var point);
                if (outcome != RoamingBlock.None) continue;
                var enemy = SpawnResolved(point, monster: request.Monster);
                if (enemy == null) return RoamingBlock.Unreachable;
                if (!CreatureLives.TryRegister(enemy.WorldEntityId, request.Monster.Grade, enemy.CurrentHealth,
                    MonsterSpawnSource.Roaming))
                {
                    enemy.gameObject.SetActive(false);
                    Recycle(enemy);
                    return RoamingBlock.Collision;
                }
                enemy.BeginRoaming(request.Region, region, random);
                roamingFrameSpawns.Add(point);
                return RoamingBlock.None;
            }
            return outcome;
        }

        internal bool TryRoamingPatrol(NavMeshAgent agent, Rect region, System.Random random)
        {
            if (!agent.isOnNavMesh || agent.pathPending) return false;
            if (patrolFrame != Time.frameCount)
            {
                patrolFrame = Time.frameCount;
                patrolChecks = 0;
            }
            if (patrolChecks >= 8) return false;
            patrolChecks++;

            if (!MapRoute.TryGround(RandomPoint(region, random), out var goal) ||
                !region.Contains(MapRoute.Flat(goal)) || !supportMap.GroundTraversable(MapRoute.Flat(goal)) ||
                !agent.CalculatePath(goal, roamingPatrolPath) ||
                roamingPatrolPath.status != NavMeshPathStatus.PathComplete) return false;
            if (region.Contains(MapRoute.Flat(agent.transform.position)))
                foreach (var corner in roamingPatrolPath.corners)
                    if (!region.Contains(MapRoute.Flat(corner))) return false;
            agent.isStopped = false;
            return agent.SetPath(roamingPatrolPath);
        }

        private static Vector2 RandomPoint(Rect region, System.Random random) => new(
            region.xMin + (float)random.NextDouble() * region.width,
            region.yMin + (float)random.NextDouble() * region.height);
    }
}
