using System;
using UnityEngine;

namespace TaskForce.Rts
{
    public sealed partial class UnitCommand
    {
        private DevelopmentRosterMember developmentJumpOwner;
        internal bool DevelopmentJumpAiming => developmentJumpOwner != null && developmentJumpOwner == DevelopmentSkillMember;

        internal double DevelopmentJumpRemaining => DevelopmentSkillMember is { } member
            ? selection.Selected[0].Navigation.GeneralJumpRemaining(member.Clock) : 0;

        internal bool BeginDevelopmentJump()
        {
            var member = DevelopmentSkillMember;
            if (DevelopmentTrainingPaused || member == null || !member.CanDevelopmentJump ||
                DevelopmentSupplyFloors == null || selection.Selected[0].HasExtracted ||
                DevelopmentJumpRemaining > 0) return false;
            ClearDevelopmentPointAim();
            developmentJumpOwner = member;
            return true;
        }

        internal bool CancelDevelopmentJump()
        {
            if (!DevelopmentJumpAiming) return false;
            developmentJumpOwner = null;
            return true;
        }

        internal bool ConfirmDevelopmentJump(Vector3 point, Func<int> rollPercent = null)
        {
            if (DevelopmentTrainingPaused || !DevelopmentJumpAiming) return false;
            var member = developmentJumpOwner;
            developmentJumpOwner = null;
            var unit = selection.Selected[0];
            var navigation = unit.Navigation;
            var floors = DevelopmentSupplyFloors;
            if (unit.HasExtracted || !member.CanDevelopmentJump || !navigation.IsReady ||
                !navigation.GeneralJumpReady(member.Clock) || floors == null ||
                !floors.TryResolveGeneralJump(navigation, point, out var landing, out int floor, out var connection))
                return false;

            (long BaseHpPenalty, int LegFracturePercent) fall = default;
            if (connection.HasValue &&
                (!GeneralJumpFallRules.TryEvaluateForMember(connection, member.Member.RoleId,
                    member.Progression.SkillRank(GrowthSkill.Training), out fall) ||
                 (fall.BaseHpPenalty > 0 && !member.CanExerciseRecovery))) return false;
            if (!navigation.Agent.Warp(landing)) return false;

            OnDevelopmentMovementAccepted(unit);
            navigation.Stop();
            unit.SetSightFloor(floor);
            navigation.StartGeneralJumpCooldown(member.Clock);
            member.ApplyDevelopmentFall(fall.BaseHpPenalty, fall.LegFracturePercent, rollPercent);
            return true;
        }
    }

    internal sealed partial class DevelopmentRosterMember
    {
        internal double DevelopmentFallInjuryRemaining => DevelopmentInjuryRemaining(Injury.LegFracture);
        internal bool CanDevelopmentJump => Health > 0 && !Inventory.IsUsing && !DevelopmentActionLocked &&
            DevelopmentFallInjuryRemaining == 0;

        internal void ApplyDevelopmentFall(long healthLoss, int fracturePercent, Func<int> rollPercent)
        {
            (healthLoss, fracturePercent) = GeneralJumpFallRules.ApplyTraitProtection((healthLoss, fracturePercent), developmentTraits);
            if (healthLoss <= 0) return;
            ApplyDevelopmentDirectHealthLoss(healthLoss);
            if (Health > 0 && (rollPercent?.Invoke() ?? UnityEngine.Random.Range(0, 100)) < fracturePercent)
            {
                developmentInjuries.Apply(Injury.LegFracture, clock);
                navigation?.CancelSprint();
            }
            ApplyNavigationStats();
        }
    }
}
