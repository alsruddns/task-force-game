using System;
using System.Linq;

namespace TaskForce.Rts
{
    public sealed partial class UnitCommand
    {
        internal bool ApplyDevelopmentInjury(Injury injury) =>
            DevelopmentTrainingActive && !DevelopmentTrainingPaused && ActiveEncounter == null &&
            DevelopmentSkillMember is { Health: > 0 } member && member.TryApplyDevelopmentInjury(injury);

        internal bool ApplyDevelopmentActionLock()
        {
            if (ActiveEncounter?.IsolatedRoleRoster == true && AcceptsWorldInput && ActiveSkillUnit != null)
                return ActiveSkillUnit.GetComponent<Combatant>().TryApplyIsolatedGameActionLock(UnityEngine.Time.timeAsDouble);
            if (!DevelopmentTrainingActive || DevelopmentTrainingPaused || ActiveEncounter != null ||
                DevelopmentSkillMember is not { Health: > 0, CanExerciseRecovery: true } member) return false;
            ClearDevelopmentPointAim();
            CancelSelectedDevelopmentItems();
            CancelDevelopmentBoarding(stop: true);
            member.ApplyDevelopmentActionLock();
            return true;
        }
    }

    internal sealed partial class DevelopmentRosterMember
    {
        private InjuryState developmentInjuries = new();
        private double developmentActionLockUntil;
        internal double DevelopmentActionLockRemaining => CheckpointNumber.Remaining(developmentActionLockUntil, clock);
        internal bool DevelopmentActionLocked => DevelopmentActionLockRemaining > 0;
        internal double DevelopmentInjuryRemaining(Injury injury) => developmentInjuries.Remaining(injury, clock);

        internal bool SupportsDevelopmentInjuries => CanExerciseRecovery || HasLegacySupportResources;

        private bool CanApplyManualDevelopmentInjury(Injury injury) =>
            injury is Injury.Infection or Injury.AdvancedInfection or Injury.Bleeding or Injury.AdvancedBleeding ||
            (injury == Injury.Minor && Design?.Qa21SourceOnly == true);

        internal bool TryApplyDevelopmentInjury(Injury injury)
        {
            if (!SupportsDevelopmentInjuries || Health <= 0 ||
                !CanApplyManualDevelopmentInjury(injury))
                return false;
            if ((injury is Injury.Infection or Injury.AdvancedInfection) && ImmuneToGameInfection) return false;
            if (!developmentInjuries.CanApply(injury) ||
                developmentTraits?.TrySpend(CommonTrait.SurvivalInstinct, clock) == true) return false;
            return developmentInjuries.Apply(injury, clock);
        }

        internal void ApplyDevelopmentActionLock()
        {
            double duration = vitals?.ActionLockDuration(DevelopmentSupportState.TrainingActionLockSeconds)
                ?? DevelopmentSupportState.TrainingActionLockSeconds;
            developmentActionLockUntil = Math.Max(developmentActionLockUntil, clock + duration);
            navigation?.Stop();
            navigation?.CancelSprint();
            ApplyNavigationStats();
        }

        private void AdvanceDevelopmentInjuries()
        {
            if (!developmentInjuries.HasAny) return;
            var outcome = developmentInjuries.Advance(clock);
            if (Health > 0 && outcome.Damage > 0) ApplyDevelopmentDirectHealthLoss(outcome.Damage, outcome.Classification);
        }

        private bool RestoreDevelopmentStatuses(DevelopmentMemberSnapshot row)
        {
            if (row.Injuries == null || !CheckpointNumber.Time(row.ActionLockRemaining) ||
                row.ActionLockRemaining > DevelopmentSupportState.TrainingActionLockSeconds ||
                (!SupportsDevelopmentInjuries && row.Injuries.Length > 0) ||
                (!CanExerciseRecovery && row.ActionLockRemaining > 0) ||
                (row.ActionLockRemaining > 0 && (row.Moving || row.Sprint || Inventory.IsUsing)) ||
                row.Injuries.Any(value => value.kind != Injury.LegFracture && !CanApplyManualDevelopmentInjury(value.kind)))
                return false;
            developmentInjuries = InjuryState.FromCheckpoint(row.Injuries, clock);
            if (developmentInjuries == null || (row.Sprint && developmentInjuries.Has(Injury.LegFracture))) return false;
            developmentActionLockUntil = row.ActionLockRemaining;
            return true;
        }
    }
}
