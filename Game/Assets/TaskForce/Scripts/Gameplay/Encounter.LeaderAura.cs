using UnityEngine;

namespace TaskForce.Rts
{
    public sealed partial class Encounter
    {
        private Combatant squadLeader;

        internal LeaderAura AuraFor(Combatant recipient)
        {
            if (recipient == squadLeader && !LeaderAura.IncludeLeaderInPreview) return default;
            var aura = AuraAt(recipient.transform.position);
            return aura.InstallationHealth > 0 ? default : aura;
        }

        internal LeaderAura AuraAt(Vector3 point)
        {
            if (squadLeader == null || !squadLeader.Alive || squadLeader.InstallationOwner.HasExtracted ||
                WaveDemo?.Status.Phase == WavePhase.Cleared || !LeaderAura.Covers(squadLeader.transform.position, point))
                return default;
            return LeaderAura.ForRole(squadLeader.ClassRole);
        }
    }
}
