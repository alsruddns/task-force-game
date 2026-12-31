using System;
using UnityEngine;

namespace TaskForce.Rts
{
    // This transient completion is consumed during landing. Saves only capture the resulting actor state.
    internal sealed class GeneralJumpLanding
    {
        private Combatant member;
        private readonly long hpPenalty;
        private readonly int fracturePercent;

        private GeneralJumpLanding(Combatant member, long hpPenalty, int fracturePercent)
        {
            this.member = member;
            this.hpPenalty = hpPenalty;
            this.fracturePercent = fracturePercent;
        }

        internal static bool TryPrepare(Combatant member, GeneralJumpFallRules.FloorConnection? connection,
            out GeneralJumpLanding landing)
        {
            landing = null;
            if (member == null || member.InstallationOwner == null || !member.CanReceiveMatchEffects ||
                !member.CanSprintOrJump || connection is not GeneralJumpFallRules.FloorConnection floors ||
                !GeneralJumpFallRules.TryEvaluateForMember(floors, member.InstallationOwner.DeploymentMember?.RoleId,
                    member.InstallationOwner.Progression?.SkillRank(GrowthSkill.Training) ?? 0, out var effect) ||
                floors.DepartureFloor <= floors.LandingFloor) return false;

            var protectedEffect = GeneralJumpFallRules.ApplyTraitProtection(effect, member.RunTraits);
            landing = new GeneralJumpLanding(member, protectedEffect.BaseHpPenalty, protectedEffect.LegFracturePercent);
            return true;
        }

        internal bool TryComplete(Func<int> rollPercent = null)
        {
            var landedMember = member;
            member = null;
            if (landedMember == null || !landedMember.CanReceiveMatchEffects) return false;

            if (hpPenalty == 0) return true;
            landedMember.ReceiveDirectHealthDamage(hpPenalty);
            if (landedMember.CanReceiveMatchEffects &&
                (rollPercent?.Invoke() ?? UnityEngine.Random.Range(0, 100)) < fracturePercent)
                landedMember.TryApplyInjury(Injury.LegFracture, Time.timeAsDouble);
            return true;
        }
    }
}