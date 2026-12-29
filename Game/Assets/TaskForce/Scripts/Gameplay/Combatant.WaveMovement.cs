using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.AI;

namespace TaskForce.Rts
{
    public sealed partial class Combatant
    {
        private double nextWaveSelection;
        private Dictionary<Combatant, double> wavePathRetries;
        private Combatant wavePathRequestedFor;
        private Vector3 wavePathGoal;
        private int wavePathRequestFrame;
        private int waveDetectionFrame = -1;
        private bool visibleToWaveDetectors;

        private bool IsWaveDestination(double now)
        {
            if (!CanReceiveMatchEffects || InstallationOwner?.HasExtracted != false) return false;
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
            wavePathRequestedFor = null;
            wavePathRetries?.Clear();
            waveDetectionFrame = -1;
        }

        private bool RefreshWavePursuit(double now)
        {
            if (targetGeneration != 0 && (Target == null || Target.generation != targetGeneration || !Target.IsWaveDestination(now)))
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
                Combatant nearest = Target;
                float best = nearest != null
                    ? (nearest.transform.position - transform.position).sqrMagnitude : float.PositiveInfinity;
                var squadActors = encounter.SquadCombatants;
                for (int i = 0; i < squadActors.Count; i++)
                {
                    var candidate = squadActors[i];
                    if (candidate == null ||
                        (wavePathRetries?.TryGetValue(candidate, out double retry) == true && now < retry)) continue;
                    float distance = (candidate.transform.position - transform.position).sqrMagnitude;
                    if (distance >= best || !candidate.IsWaveDestination(now)) continue;
                    nearest = candidate;
                    best = distance;
                }
                if (nearest != Target) SetWaveDestinationUnit(nearest);
            }
            if (Target == null && agent.isOnNavMesh && (agent.hasPath || agent.pathPending)) Halt();
            return Target != null;
        }

        private void SetWaveDestinationUnit(Combatant next)
        {
            if (agent.isOnNavMesh && (agent.hasPath || agent.pathPending)) Halt();
            Target = next;
            targetGeneration = next != null ? next.generation : 0;
            wavePathRequestedFor = null;
            nextPath = 0;
            if (next == null) nextWaveSelection = 0;
        }

        private void RequestWaveDestination(double now)
        {
            wavePathGoal = Target.transform.position;
            if (!agent.SetDestination(wavePathGoal))
            {
                DelayWavePathRetry(Target, now);
                return;
            }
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