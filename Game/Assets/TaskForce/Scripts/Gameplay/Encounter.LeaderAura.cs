using System.Collections.Generic;
using UnityEngine;

namespace TaskForce.Rts
{
    public sealed partial class Encounter
    {
        private Combatant squadLeader;
        private LeaderAura isolatedLeaderAura;

        private void SetSquadLeader(Combatant leader)
        {
            squadLeader = leader;
            if (IsolatedRoleRoster)
                isolatedLeaderAura = LeaderAura.ForDevelopmentRole(leader?.ClassRole);
        }

        internal bool TryChangeIsolatedRosterLeader(SquadUnit member)
        {
            if (!IsolatedRoleRoster || MatchEnded || member == null || member.HasExtracted ||
                !member.TryGetComponent<Combatant>(out var actor) || !actor.Alive ||
                actor == squadLeader || !squadCombatants.Contains(actor)) return false;

            if (squadLeader != null) squadLeader.InstallationOwner.IsLeader = false;
            member.IsLeader = true;
            SetSquadLeader(actor);
            RefreshIsolatedLeaderMovement();
            return true;
        }

        private void RefreshIsolatedLeaderMovement()
        {
            if (!IsolatedRoleRoster) return;
            foreach (var actor in squadCombatants) actor.RefreshIsolatedLeaderMovement();
        }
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
                (IsolatedRoleRoster && MatchEnded) ||
                WaveDemo?.Status.Phase == WavePhase.Cleared || !LeaderAura.Covers(squadLeader.transform.position, point))
                return default;
            return IsolatedRoleRoster ? isolatedLeaderAura : LeaderAura.ForRole(squadLeader.ClassRole);
        }
    }
}
