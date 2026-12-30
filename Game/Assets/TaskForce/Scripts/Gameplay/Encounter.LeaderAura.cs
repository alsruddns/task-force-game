using System.Collections.Generic;
using UnityEngine;

namespace TaskForce.Rts
{
    public sealed partial class Encounter
    {
        private Combatant squadLeader;
        private readonly List<Combatant> monsterAuraSources = new();

        internal MonsterAura NearbyMonsterAuraFor(Combatant recipient)
        {
            if (monsterAuraSources.Count == 0 || !recipient.Enemy || recipient.Monster == null ||
                !recipient.CanReceiveMatchEffects) return default;

            Vector2 point = MapRoute.Flat(recipient.transform.position);
            foreach (var source in monsterAuraSources)
            {
                if (source == null || source == recipient || !source.CanReceiveMatchEffects) continue;
                var aura = source.Monster.NearbyAura;
                // All Carrier auras share one definition. One covering source is sufficient.
                if ((MapRoute.Flat(source.transform.position) - point).sqrMagnitude <= aura.Radius * aura.Radius)
                    return aura;
            }
            return default;
        }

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
