namespace TaskForce.Rts
{
    public sealed partial class Encounter
    {
        internal int DiagnosticSeed => matchSeed;

        internal bool StartBoundedDiagnosticRoaming()
        {
            if (!UnityEngine.Application.isBatchMode || Roaming == null || Roaming.Created != 0 ||
                supportMap.roaming.slotsPerFrame is < 1 or > 16) return false;
            AdvanceRoaming(.1);
            Roaming.Stop();
            return Roaming.Created > 0;
        }

        internal void ReadDiagnosticPopulation(out int activeSquad, out int activeNpc, out int pooledNpc)
        {
            activeSquad = activeNpc = 0;
            foreach (var actor in Actors)
            {
                if (actor == null || !actor.isActiveAndEnabled || !actor.Alive) continue;
                if (actor.Enemy) activeNpc++;
                else activeSquad++;
            }
            pooledNpc = pool.Count;
        }
    }
}
