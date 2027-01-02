using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.AI;

namespace TaskForce.Rts
{
    public sealed partial class Combatant
    {
        private double nextWaveSelection;
        private double creatureLeapReadyAt, creatureLeapRetryAt;

        internal bool TryAdvanceCreatureLeap(double now)
        {
            var id = Monster?.Id;
            if (Map01MonsterDesignCatalog.LeapMovement(id) is not { } leap ||
                !CanReceiveMatchEffects || !CanSpendMonsterMana || ActionBlocked || IsStunned(now) ||
                (Current != Order.Move && (id != Map01MonsterDesignCatalog.ReaperId || Current != Order.Hunt)) ||
                now < creatureLeapReadyAt || now < creatureLeapRetryAt ||
                encounter?.PlacementFloors is not MapFloorRules floors || !creatureNavigation.HasLeapPath) return false;

            if (!creatureNavigation.TryLeapAlongPath(floors, leap.Range))
            {
                creatureLeapRetryAt = now + encounter.Config.repath;
                return false;
            }
            TrySpendMonsterMana();
            creatureLeapReadyAt = now + leap.Cooldown;
            if (id == Map01MonsterDesignCatalog.ColossusId)
                encounter.PresentCreatureTerrainCue(this, TerrainCue.ColossusLanding, now);
            return true;
        }
        private Dictionary<Combatant, double> wavePathRetries;
        private Combatant wavePathRequestedFor;
        private Vector3 wavePathGoal;
        private int wavePathRequestFrame;
        private bool retainedGroundRouteAfterRejection;
        private int waveDetectionFrame = -1;
        private bool visibleToWaveDetectors;

        private InstalledStructure installationDestination;
        private Dictionary<InstalledStructure, double> installationRetries;
        private NavMeshPath installationPath;
        private Vector3 installationGoal;
        internal InstalledStructure InstallationMovementDestination => installationDestination;

        private bool RefreshMapPursuit(double now, bool wave)
        {
            float radius = Mathf.Max(encounter.Config.detection, StealthDetectionRadius);
            float limit = radius * radius;
            if (!ReferenceEquals(installationDestination, null) && !IsActiveDestination(installationDestination, now))
            {
                ClearInstallationDestination();
                nextWaveSelection = 0;
            }

            if (now >= nextWaveSelection)
            {
                if (installationDestination != null &&
                    (!agent.isOnNavMesh || (!agent.pathPending &&
                        (transform.position - installationGoal).sqrMagnitude > agent.stoppingDistance * agent.stoppingDistance &&
                        (agent.isPathStale || agent.pathStatus != NavMeshPathStatus.PathComplete))))
                {
                    DelayInstallationRetry(installationDestination, now);
                    ClearInstallationDestination();
                }

                var nearby = FindVisibleInstallation(now, limit);
                if (nearby != installationDestination)
                {
                    ClearInstallationDestination();
                    if (nearby != null && !TryApproachInstallation(nearby))
                        DelayInstallationRetry(nearby, now);
                    else if (nearby != null)
                    {
                        installationDestination = nearby;
                        Target = null;
                        targetGeneration = 0;
                        wavePathRequestedFor = null;
                    }
                }
                if (installationDestination != null)
                    nextWaveSelection = now + Math.Max(.2, encounter.Config.repath);
            }

            return installationDestination == null && RefreshWavePursuit(now, wave, limit);
        }

        private void ClearInstallationDestination()
        {
            if (ReferenceEquals(installationDestination, null)) return;
            installationDestination = null;
            if (agent.isOnNavMesh && (agent.hasPath || agent.pathPending)) Halt();
            nextWaveSelection = 0;
        }

        private InstalledStructure FindVisibleInstallation(double now, float limit)
        {
            InstalledStructure best = null;
            float distance = limit;
            int rank = 2;
            foreach (var item in encounter.Installations)
            {
                if (item == null) continue;
                int priority = item.Kind == InstallationKind.Barricade ? 0 : 1;
                float squared = (transform.position - item.transform.position).sqrMagnitude;
                if (priority > rank || (priority == rank && squared >= distance) ||
                    (installationRetries?.TryGetValue(item, out double retry) == true && now < retry) ||
                    !CanSeeInstallation(item, now, limit)) continue;
                best = item;
                rank = priority;
                distance = squared;
            }
            return best;
        }

        private void DelayInstallationRetry(InstalledStructure item, double now)
        {
            installationRetries ??= new Dictionary<InstalledStructure, double>();
            installationRetries[item] = now + 4 * Math.Max(.2, encounter.Config.repath);
        }

        private bool IsActiveDestination(InstalledStructure item, double now) =>
            item != null && item.isActiveAndEnabled && item.Active && !item.WasDestroyed && item.ExpiresAt > now;

        private bool CanSeeInstallation(InstalledStructure item, double now, float limit) =>
            IsActiveDestination(item, now) &&
            !encounter.IsNpcDestinationExcluded(item) &&
            (transform.position - item.transform.position).sqrMagnitude <= limit &&
            encounter.HasNpcMovementSight(transform.position, item.transform.position);


        private bool TryApproachInstallation(InstalledStructure item)
        {
            if (!agent.isOnNavMesh) return false;
            Vector3 point = item.transform.position;
            Vector3 offset = transform.position - point;
            offset.y = 0;
            float clearance = (encounter.PlacementFloors?.PlacementWidth ?? 2) * .5f + agent.radius;
            installationPath ??= new NavMeshPath();
            return TrySide(offset.normalized) || TrySide(Vector3.right) || TrySide(Vector3.left) ||
                TrySide(Vector3.forward) || TrySide(Vector3.back);

            bool TrySide(Vector3 direction)
            {
                var filter = new NavMeshQueryFilter { agentTypeID = agent.agentTypeID, areaMask = agent.areaMask };
                if (direction == Vector3.zero || !NavMesh.SamplePosition(point + direction * clearance, out var hit, agent.radius, filter) ||
                    !agent.CalculatePath(hit.position, installationPath) || installationPath.status != NavMeshPathStatus.PathComplete ||
                    !agent.SetPath(installationPath)) return false;
                installationGoal = hit.position;
                agent.isStopped = false;
                return true;
            }
        }

        private bool IsWaveDestination(double now) =>
            CanReceiveMatchEffects && InstallationOwner?.HasExtracted == false && IsVisibleToWaveObservers(now);

        internal bool IsVisibleToWaveObservers(double now)
        {
            if (!IsConcealed(now)) return true;
            if (waveDetectionFrame != Time.frameCount)
            {
                waveDetectionFrame = Time.frameCount;
                visibleToWaveDetectors = encounter.WaveDetectorsSee(transform.position);
            }
            return visibleToWaveDetectors;
        }

        private void ClearWavePursuit()
        {
            nextWaveSelection = 0;
            installationDestination = null;
            installationRetries?.Clear();
            wavePathRequestedFor = null;
            retainedGroundRouteAfterRejection = false;
            wavePathRetries?.Clear();
            waveDetectionFrame = -1;
        }

        private void AdvanceDirectWaveMovement(double now)
        {
            if (Time.deltaTime <= 0) return;
            if (Current == Order.Hunt)
            {
                float radius = Mathf.Max(encounter.Config.detection, StealthDetectionRadius);
                if (RefreshWavePursuit(now, wave: true, radius * radius) && now >= nextPath)
                {
                    nextPath = (float)(now + encounter.Config.repath);
                    RequestWaveDestination(now);
                    Requests++;
                }
            }
            float slow = Mathf.Max(suppression, encounter.InventoryLightSlowAt(transform.position, now));
            creatureNavigation.Advance(Time.deltaTime * (1 - slow), nearbyMonsterMoveSpeedBonus);
        }

        private bool HasWaveMovement => UsesDirectCreatureMovement ? creatureNavigation.HasDestination :
            agent.isOnNavMesh && (agent.hasPath || agent.pathPending);

        private bool RefreshWavePursuit(double now, bool wave, float limit)
        {
            if (targetGeneration != 0 && (Target == null || Target.generation != targetGeneration || !IsPursuitUnitAvailable(Target, now, wave)))
                SetWaveDestinationUnit(null);

            if (wavePathRequestedFor != null && wavePathRequestFrame != Time.frameCount && !agent.pathPending)
            {
                var requested = wavePathRequestedFor;
                wavePathRequestedFor = null;
                if (requested == Target && (!agent.isOnNavMesh || agent.pathStatus == NavMeshPathStatus.PathPartial ||
                    (agent.pathStatus == NavMeshPathStatus.PathInvalid &&
                        (transform.position - wavePathGoal).sqrMagnitude > agent.stoppingDistance * agent.stoppingDistance &&
                        !InRange(requested))))
                    DelayWavePathRetry(requested, now);
            }

            if (now >= nextWaveSelection)
            {
                nextWaveSelection = now + Math.Max(.2, encounter.Config.repath);
                Combatant nearest = null;
                float best = float.PositiveInfinity;
                bool bestVisible = false;
                var squadActors = encounter.SquadCombatants;
                for (int i = 0; i < squadActors.Count; i++)
                {
                    var candidate = squadActors[i];
                    if (candidate == null ||
                        (wavePathRetries?.TryGetValue(candidate, out double retry) == true && now < retry) ||
                        !IsPursuitUnitAvailable(candidate, now, wave)) continue;
                    float distance = (candidate.transform.position - transform.position).sqrMagnitude;
                    bool visible = distance <= limit &&
                        encounter.HasNpcMovementSight(transform.position, candidate.transform.position);
                    if ((!wave && !visible) || (bestVisible && !visible) || (bestVisible == visible && distance >= best))
                        continue;
                    nearest = candidate;
                    best = distance;
                    bestVisible = visible;
                }
                if (nearest != Target) SetWaveDestinationUnit(nearest);
            }
            if (Target == null && !IsRoaming && HasWaveMovement) Halt();
            return Target != null;
        }

        private bool IsPursuitUnitAvailable(Combatant unit, double now, bool wave) => wave
            ? unit.IsWaveDestination(now)
            : unit.CanReceiveMatchEffects && encounter.CanEnemyTarget(unit, now);

        private void SetWaveDestinationUnit(Combatant next)
        {
            // Keep the current route until the replacement is validated.
            if (next == null && HasWaveMovement) Halt();
            Target = next;
            targetGeneration = next != null ? next.generation : 0;
            wavePathRequestedFor = null;
            retainedGroundRouteAfterRejection = false;
            nextPath = 0;
            if (next == null) nextWaveSelection = 0;
        }

        private void RequestWaveDestination(double now)
        {
            wavePathGoal = Target.transform.position;
            bool accepted = UsesDirectCreatureMovement || IsAbyssWorm
                ? creatureNavigation.SetDestination(wavePathGoal)
                : creatureNavigation.SetMovingGroundDestination(wavePathGoal);
            if (!accepted)
            {
                // A game unit may briefly cross an edge while the walker still has a complete route.
                if (!IsAbyssWorm && !retainedGroundRouteAfterRejection && creatureNavigation.HasUsableGroundRoute)
                {
                    retainedGroundRouteAfterRejection = true;
                    wavePathRequestedFor = null;
                    return;
                }
                DelayWavePathRetry(Target, now);
                return;
            }
            retainedGroundRouteAfterRejection = false;
            if (UsesDirectCreatureMovement) return;
            wavePathRequestedFor = Target;
            wavePathRequestFrame = Time.frameCount;
        }

        private void DelayWavePathRetry(Combatant unreachable, double now)
        {
            wavePathRetries ??= new Dictionary<Combatant, double>();
            wavePathRetries[unreachable] = now + 4 * Math.Max(.2, encounter.Config.repath);
            SetWaveDestinationUnit(null);
        }
    }
}