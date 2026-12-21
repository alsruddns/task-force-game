using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.Profiling;

namespace TaskForce.Rts
{
    public sealed class EncounterSample : MonoBehaviour
    {
        internal void Begin(List<Combatant> actors, int requestedEnemies)
        {
            Application.runInBackground = true;
            StartCoroutine(Measure(actors, requestedEnemies));
        }

        private IEnumerator Measure(List<Combatant> actors, int requestedEnemies)
        {
            yield return new WaitForSecondsRealtime(2);
            var agents = GetComponentsInChildren<NavMeshAgent>();
            int activeAtStart = CountActive(agents);
            var frameTimes = new List<double>(65536);
            int initialRequests = CountRequests(actors);
            int initialCollections = GC.CollectionCount(0);
            long initialManaged = Profiler.GetMonoUsedSizeLong();
            long pending = 0;
            double start = Time.realtimeSinceStartupAsDouble;
            double now = start;

            while (now - start < 6)
            {
                foreach (var agent in agents)
                    if (agent.isActiveAndEnabled && agent.isOnNavMesh && agent.pathPending)
                        pending++;
                yield return null;
                double next = Time.realtimeSinceStartupAsDouble;
                frameTimes.Add((next - now) * 1000);
                now = next;
            }

            double elapsed = now - start;
            int frames = frameTimes.Count;
            int activeAtEnd = CountActive(agents);
            int requests = CountRequests(actors) - initialRequests;
            int collections = GC.CollectionCount(0) - initialCollections;
            long allocated = Profiler.GetTotalAllocatedMemoryLong();
            long managed = Profiler.GetMonoUsedSizeLong();
            frameTimes.Sort();
            double p95 = frameTimes[(int)Math.Ceiling(frames * .95) - 1];
            Debug.Log(FormattableString.Invariant(
                $"TFBENCH {Screen.width}x{Screen.height} requested={requestedEnemies} activeStart={activeAtStart} activeEnd={activeAtEnd} frames={frames} seconds={elapsed:F3} meanMs={elapsed * 1000 / frames:F3} p95Ms={p95:F3} allocatedBytes={allocated} managedBytes={managed} managedDelta={managed - initialManaged} gc={collections} paths={requests} meanPending={(double)pending / frames:F3}"));
            bool valid = activeAtStart == requestedEnemies && activeAtEnd == requestedEnemies;
            if (!valid)
                Debug.LogError("Benchmark did not sustain the requested active NavMesh agent count.");
            Application.Quit(valid ? 0 : 1);
        }

        private static int CountActive(NavMeshAgent[] agents)
        {
            int active = 0;
            foreach (var agent in agents)
                if (agent.isActiveAndEnabled && agent.isOnNavMesh)
                    active++;
            return active;
        }

        private static int CountRequests(List<Combatant> actors)
        {
            int total = 0;
            foreach (var actor in actors)
                total += actor.Requests;
            return total;
        }
    }
}
