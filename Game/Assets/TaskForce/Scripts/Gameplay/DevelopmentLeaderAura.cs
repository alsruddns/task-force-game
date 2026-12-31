using UnityEngine;

namespace TaskForce.Rts
{
    internal sealed partial class DevelopmentRosterMember
    {
        private System.Func<LeaderAura> developmentLeaderAura;
        internal LeaderAura DevelopmentLeaderAura => developmentLeaderAura?.Invoke() ?? default;

        internal void BindDevelopmentLeaderAura(System.Func<LeaderAura> read) => developmentLeaderAura = read;
    }

    public sealed partial class UnitCommand
    {
        internal bool CanMakeDevelopmentLeader => !DevelopmentTrainingPaused &&
            DevelopmentSkillMember is { Health: > 0, PracticeInactive: false } member &&
            member.Member != trainingRoster.Formation.Leader &&
            !selection.Selected[0].HasExtracted && selection.Selected[0].isActiveAndEnabled;

        internal bool MakeDevelopmentLeader()
        {
            if (!CanMakeDevelopmentLeader || !trainingRoster.Formation.SetLeader(DevelopmentSkillMember.Member))
                return false;
            foreach (var unit in trainingUnits)
                unit.IsLeader = unit.DeploymentMember == trainingRoster.Formation.Leader;
            RefreshDevelopmentNavigationStats();
            return true;
        }

        private void RefreshDevelopmentNavigationStats()
        {
            foreach (var unit in trainingUnits)
                trainingRoster.StateFor(unit.DeploymentMember).ApplyNavigationStats();
        }

        private LeaderAura ReadDevelopmentLeaderAura(SquadUnit recipient)
        {
            var leader = trainingUnits.Find(unit => unit.DeploymentMember == trainingRoster.Formation.Leader);
            if (!CanReceiveDevelopmentLeaderAura(recipient) || !CanReceiveDevelopmentLeaderAura(leader) ||
                (leader == recipient && !LeaderAura.IncludeLeaderInPreview) ||
                !LeaderAura.Covers(leader.transform.position, recipient.transform.position)) return default;
            var aura = LeaderAura.ForDevelopmentRole(leader.DeploymentMember.RoleId);
            return aura.HealthRecovery > 0 || aura.Sight > 0 || aura.CooldownReduction > 0 ||
                aura.EnergyRecovery > 0 || aura.Movement > 0 ? aura : default;
        }

        private bool CanReceiveDevelopmentLeaderAura(SquadUnit unit) =>
            unit != null && unit.isActiveAndEnabled && !unit.HasExtracted &&
            trainingRoster?.StateFor(unit.DeploymentMember) is { Health: > 0, PracticeInactive: false };
    }
}
