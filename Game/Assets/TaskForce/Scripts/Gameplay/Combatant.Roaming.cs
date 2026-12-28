using UnityEngine;

namespace TaskForce.Rts
{
    public sealed partial class Combatant
    {
        private Rect roamingRegionBounds;
        private CheckpointRandom roamingRandom;
        private double nextPatrol;
        internal string RoamingRegion { get; private set; }
        internal bool IsRoaming => RoamingRegion != null;

        internal void BeginRoaming(string regionId, Rect region, CheckpointRandom random)
        {
            RoamingRegion = regionId;
            roamingRegionBounds = region;
            roamingRandom = random;
            nextPatrol = Time.timeAsDouble + .5 + random.NextDouble() * 4;
        }

        private void ClearRoaming()
        {
            RoamingRegion = null;
            roamingRandom = null;
            nextPatrol = 0;
        }

        private bool AdvanceRoamingPatrol(double now)
        {
            if (!IsRoaming || Current != Order.Hunt || encounter.Roaming.Stopped) return false;
            if (now < nextPatrol || agent.pathPending || (agent.hasPath && agent.remainingDistance > agent.stoppingDistance))
                return true;
            bool started = encounter.TryRoamingPatrol(agent, roamingRegionBounds, roamingRandom);
            nextPatrol = now + (started ? 2 + roamingRandom.NextDouble() * 3 : .5 + roamingRandom.NextDouble());
            return true;
        }
    }
}
