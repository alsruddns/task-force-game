namespace TaskForce.Rts
{
    public sealed partial class Encounter
    {
        internal int DiagnosticSeed => matchSeed;
        internal bool CapturePickupMarkers { get; set; }
        private int drawnPickupMarkers, pickupMarkerFrame = -1;

        internal void ReadDiagnosticPickups(out int pickups, out long units, out int markers, out int markerAge)
        {
            pickups = 0;
            units = 0;
            foreach (var crate in supplyCrates)
            {
                int count = crate.ItemCount;
                if (count <= 0) continue;
                pickups++;
                units += count;
            }
            int age = UnityEngine.Time.frameCount - pickupMarkerFrame;
            bool hasRecentDraw = pickupMarkerFrame >= 0 && age <= 1;
            markers = hasRecentDraw ? drawnPickupMarkers : -1;
            markerAge = hasRecentDraw ? age : -1;
        }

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
