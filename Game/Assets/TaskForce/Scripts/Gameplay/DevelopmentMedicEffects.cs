using System;
using UnityEngine;

namespace TaskForce.Rts
{
    [Serializable]
    internal sealed class DevelopmentMedicEffectsCheckpoint
    {
        internal double RecoveryCooldown, MovementCooldown, MovementRemaining;
        internal double[] RecoveryRemaining;
        [System.Runtime.Serialization.OptionalField] internal RecoveryTuning[] RecoveryTunings;
        internal int MovementRank;
    }

    internal sealed partial class DevelopmentRosterMember
    {
        private MedicRecoveryEffect[] medicRecovery;
        private double medicRecoveryReadyAt, medicMovementReadyAt, medicMovementEnds;
        private int medicMovementRank;

        internal static SkillDefinition MedicSupportSkill(GrowthSkill slot) => slot switch
        {
            GrowthSkill.Q => ClassSkills.FirstAid,
            GrowthSkill.W => ClassSkills.InfectionTreatment,
            GrowthSkill.E => ClassSkills.Resolve(ClassSkills.Medic, GrowthSkill.E),
            _ => null
        };

        internal (double Rate, double Remaining) DevelopmentMedicRecovery =>
            MedicRecoveryEffect.StrongestAt(medicRecovery, clock);

        internal (float Bonus, double Remaining) DevelopmentMedicMovement =>
            medicMovementEnds > clock && MedicSupportSkill(GrowthSkill.E).TryGetRank(medicMovementRank, out var rank)
                ? (rank.MovementBonus, medicMovementEnds - clock) : default;

        private double MedicRecoveryCooldown => CheckpointNumber.Remaining(medicRecoveryReadyAt, clock);
        private double MedicMovementCooldown => CheckpointNumber.Remaining(medicMovementReadyAt, clock);

        private double MedicRecoveryThrough(double seconds)
        {
            if (medicRecovery == null || seconds <= 0) return 0;
            double healing = 0, coveredUntil = clock, end = clock + seconds;
            while (coveredUntil < end)
            {
                var effect = MedicRecoveryEffect.StrongestAt(medicRecovery, coveredUntil);
                if (effect.Rate == 0) break;
                double expires = Math.Min(end, coveredUntil + effect.Remaining);
                healing += (expires - coveredUntil) * effect.Rate;
                coveredUntil = expires;
            }
            return healing;
        }

        internal SkillResult UseDevelopmentMedicEffect(GrowthSkill slot, DevelopmentRosterMember target)
        {
            var status = ReadSkill(slot);
            if (status.Action is not (DevelopmentAction.MedicRecovery or DevelopmentAction.MedicMovement)) return SkillResult.Unsupported;
            if (status.Block != SkillResult.None) return status.Block;
            if (target == null || target.Health <= 0 || target.PracticeInactive ||
                (!target.CanExerciseRecovery && !target.HasLegacySupportResources)) return SkillResult.InvalidTarget;

            if (!MedicSupportSkill(slot).TryRank(Progression, out var rank)) return SkillResult.Locked;
            int learnedRank = Progression.SkillRank(slot);
            var result = slot == GrowthSkill.W
                ? target.ReceiveDevelopmentMedicRecovery(learnedRank,
                    ClassSkills.MedicRecoveryTuning(Member.RoleId, Progression.SkillRank(GrowthSkill.Training), rank))
                : target.ReceiveDevelopmentMovementBoost(learnedRank, rank);
            if (result != SkillResult.Applied) return result;

            SpendDevelopmentSupport(rank.Energy);
            double readyAt = clock + LegacySupportCooldownDuration(rank);
            if (slot == GrowthSkill.W) medicRecoveryReadyAt = readyAt;
            else medicMovementReadyAt = readyAt;
            return result;
        }

        private SkillResult ReceiveDevelopmentMedicRecovery(int learnedRank, RecoveryTuning tuning)
        {
            if (vitals?.RecoveryActive == true) return SkillResult.Blocked;
            bool canRemoveTag = developmentInjuries.CanTreat(InjuryTreatment.InfectionCure);
            double expires = clock + tuning.duration;
            int index = learnedRank - 1;
            if ((uint)index >= GrowthInvestment.Limit || !MedicRecoveryEffect.Valid(tuning, tuning.duration))
                return SkillResult.InvalidTarget;
            if (!canRemoveTag && (medicRecovery?[index].ExpiresAt ?? 0) >= expires) return SkillResult.NoBenefit;

            if (canRemoveTag) developmentInjuries.Treat(InjuryTreatment.InfectionCure);
            medicRecovery ??= new MedicRecoveryEffect[GrowthInvestment.Limit];
            MedicRecoveryEffect.Refresh(medicRecovery, index, tuning, clock);
            return SkillResult.Applied;
        }

        private SkillResult ReceiveDevelopmentMovementBoost(int learnedRank, SkillRankData rank)
        {
            if (vitals?.MovementActive == true || RifleMovementOverlapPending) return SkillResult.Blocked;
            if (medicMovementEnds > clock && medicMovementRank > learnedRank) return SkillResult.NoBenefit;
            medicMovementRank = learnedRank;
            medicMovementEnds = clock + rank.Duration;
            ApplyNavigationStats();
            return SkillResult.Applied;
        }

        private DevelopmentMedicEffectsCheckpoint CaptureMedicEffects()
        {
            double[] recovery = null;
            RecoveryTuning[] tunings = null;
            if (DevelopmentMedicRecovery.Rate > 0)
            {
                recovery = new double[GrowthInvestment.Limit];
                tunings = new RecoveryTuning[GrowthInvestment.Limit];
                for (int i = 0; i < recovery.Length; i++)
                {
                    recovery[i] = CheckpointNumber.Remaining(medicRecovery[i].ExpiresAt, clock);
                    if (recovery[i] > 0) tunings[i] = medicRecovery[i].Tuning;
                }
            }
            double movement = DevelopmentMedicMovement.Remaining;
            if (recovery == null && movement == 0 && MedicRecoveryCooldown == 0 && MedicMovementCooldown == 0) return null;
            return new DevelopmentMedicEffectsCheckpoint
            {
                RecoveryCooldown = MedicRecoveryCooldown, MovementCooldown = MedicMovementCooldown,
                RecoveryRemaining = recovery, RecoveryTunings = tunings, MovementRemaining = movement,
                MovementRank = movement > 0 ? medicMovementRank : 0
            };
        }

        private bool RestoreMedicEffects(DevelopmentMedicEffectsCheckpoint saved)
        {
            if (saved == null) return true;
            if (!ValidMedicCooldown(GrowthSkill.W, saved.RecoveryCooldown) ||
                !ValidMedicCooldown(GrowthSkill.E, saved.MovementCooldown) ||
                !CheckpointNumber.Time(saved.MovementRemaining)) return false;

            var tunings = saved.RecoveryTunings;
            if (tunings != null && (saved.RecoveryRemaining == null || tunings.Length != GrowthInvestment.Limit)) return false;
            if (saved.RecoveryRemaining is { } recovery)
            {
                if (PracticeInactive || Health <= 0 || (!CanExerciseRecovery && !HasLegacySupportResources) ||
                    recovery.Length != GrowthInvestment.Limit || vitals?.RecoveryActive == true) return false;
                medicRecovery = new MedicRecoveryEffect[GrowthInvestment.Limit];
                for (int i = 0; i < recovery.Length; i++)
                {
                    var tuning = tunings == null ? MedicRecoveryEffect.LegacyTuning(i) : tunings[i];
                    if (recovery[i] == 0)
                    {
                        if (tunings != null && tuning.Present) return false;
                        continue;
                    }
                    if (!MedicRecoveryEffect.Valid(tuning, recovery[i])) return false;
                    medicRecovery[i] = new MedicRecoveryEffect(clock + recovery[i], tuning);
                }
            }

            if (saved.MovementRemaining > 0)
            {
                if (Health <= 0 || PracticeInactive || (!CanExerciseRecovery && !HasLegacySupportResources) ||
                    saved.MovementRank > GrowthInvestment.Limit || !MedicSupportSkill(GrowthSkill.E).TryGetRank(saved.MovementRank, out var rank) ||
                    saved.MovementRemaining > rank.Duration || vitals?.MovementActive == true || RifleMovementOverlapPending) return false;
                medicMovementRank = saved.MovementRank;
                medicMovementEnds = clock + saved.MovementRemaining;
            }
            else if (saved.MovementRank != 0) return false;

            medicRecoveryReadyAt = clock + saved.RecoveryCooldown;
            medicMovementReadyAt = clock + saved.MovementCooldown;
            return true;
        }

        private bool ValidMedicCooldown(GrowthSkill slot, double remaining) => CheckpointNumber.Time(remaining) &&
            (remaining == 0 || (Member.RoleId == ClassSkills.Medic &&
                MedicSupportSkill(slot).TryRank(Progression, out var rank) && remaining <= rank.Cooldown));

        private void ClearReceivedMedicEffects()
        {
            medicRecovery = null;
            medicMovementRank = 0;
            medicMovementEnds = 0;
        }
    }
}
