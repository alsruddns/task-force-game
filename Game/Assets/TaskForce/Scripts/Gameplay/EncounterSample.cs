using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Profiling;
using UnityEngine.AI;

namespace TaskForce.Rts
{
    public sealed class EncounterSample : MonoBehaviour
    {
        public void Begin(List<Combatant> actors)
        {
            Application.runInBackground = true;
            StartCoroutine(Measure(actors));
        }

        private IEnumerator Measure(List<Combatant> actors)
        {
            yield return new WaitForSecondsRealtime(2);
            var agents = GetComponentsInChildren<NavMeshAgent>();
            int requests = 0, pending = 0, frames = 0;
            foreach (var actor in actors) requests -= actor.Requests;
            int gc = System.GC.CollectionCount(0);
            long managed = Profiler.GetMonoUsedSizeLong();
            double start = Time.realtimeSinceStartupAsDouble;
            while (Time.realtimeSinceStartupAsDouble - start < 6)
            {
                foreach (var agent in agents) if (agent.pathPending) pending++;
                frames++;
                yield return null;
            }
            double elapsed = Time.realtimeSinceStartupAsDouble - start;
            foreach (var actor in actors) requests += actor.Requests;
            Debug.Log($"TFBENCH {Screen.width}x{Screen.height} enemies={agents.Length} activeEnd={GetComponentsInChildren<NavMeshAgent>().Length} frames={frames} seconds={elapsed:F3} meanMs={elapsed*1000/frames:F3} allocatedBytes={Profiler.GetTotalAllocatedMemoryLong()} managedBytes={Profiler.GetMonoUsedSizeLong()} managedDelta={Profiler.GetMonoUsedSizeLong()-managed} gc={System.GC.CollectionCount(0)-gc} paths={requests} meanPending={(double)pending/frames:F3}");
            Application.Quit();
        }
    }
}
