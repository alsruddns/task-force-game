using System;
using UnityEngine;

namespace TaskForce.Rts
{
    internal sealed partial class DevelopmentRosterMember
    {
        private double tankSummonReadyAt, tankRepairReadyAt;
        internal double TankSummonCooldown => CheckpointNumber.Remaining(tankSummonReadyAt, clock);
        private double TankRepairCooldown => CheckpointNumber.Remaining(tankRepairReadyAt, clock);
        internal InstalledStructure TrainingTankSupport { get; set; }

        internal int TankSupportCost(GrowthSkill slot) => slot == GrowthSkill.W
            ? Design.TankSupport.summonCost : Design.TankSupport.repairCost;

        internal double TankSupportCooldownDuration(GrowthSkill slot)
        {
            return Design.TankSupport.CooldownAtTrainingRank(slot, Progression.SkillRank(GrowthSkill.Training)) *
                SupportCooldownFactor;
        }

        private DevelopmentSkillStatus ReadTankSupportSkill(GrowthSkill slot, DevelopmentAction action)
        {
            if (Progression.SkillRank(slot) == 0) return new(action, SkillResult.Locked);
            bool summon = slot == GrowthSkill.W;
            bool present = TrainingTankSupport is { Active: true };
            double cooldown = summon ? TankSummonCooldown : TankRepairCooldown;
            var block = Health <= 0 || PracticeInactive || DevelopmentActionLocked || Inventory.IsUsing ? SkillResult.Blocked :
                NewSkillsSuppressed ? SkillResult.Silenced : cooldown > 0 ? SkillResult.Cooldown :
                summon && present ? SkillResult.Blocked : !summon && !present ? SkillResult.InvalidTarget :
                !summon && TrainingTankSupport.Health >= TrainingTankSupport.MaximumHealth ? SkillResult.NoBenefit :
                Energy < QuoteDevelopmentSupport(TankSupportCost(slot)).Cost ? SkillResult.Energy : SkillResult.None;
            return new(action, block, cooldown, summon && present);
        }

        internal void CommitTankSupport(GrowthSkill slot)
        {
            SpendDevelopmentSupport(TankSupportCost(slot));
            if (slot == GrowthSkill.E) tankRepairReadyAt = clock + TankSupportCooldownDuration(slot);
            Inventory.CancelAutomaticRecovery();
        }

        internal void ReleaseTrainingTankSupport(InstalledStructure site)
        {
            if (TrainingTankSupport != site) return;
            TrainingTankSupport = null;
            if (site.WasDestroyed) tankSummonReadyAt = clock + TankSupportCooldownDuration(GrowthSkill.W);
        }

        private bool RestoreTankSupportCooldowns(double summon, double repair)
        {
            if (!CheckpointNumber.Time(summon) || !CheckpointNumber.Time(repair)) return false;
            var rules = Design?.TankSupport;
            if ((summon > 0 && (rules == null || Progression.SkillRank(GrowthSkill.W) == 0 || summon > rules.summonCooldown)) ||
                (repair > 0 && (rules == null || Progression.SkillRank(GrowthSkill.E) == 0 || repair > rules.repairCooldown)))
                return false;
            tankSummonReadyAt = clock + summon;
            tankRepairReadyAt = clock + repair;
            return true;
        }
    }

    internal sealed partial class InstalledStructure
    {
        private DevelopmentTankSupportRules tankSupport;
        private SupportEffectWindow tankRepair;
        private RecoveryTuning tankRepairTuning;
        private int tankRepairRank;
        private double tankManaRecovery;

        internal void InitializeTrainingTankSupport(DevelopmentTankSupportRules rules, double now, InstallationCheckpoint saved)
        {
            tankSupport = rules;
            MaximumEnergy = rules.mana;
            tankManaRecovery = rules.manaRecovery;
            Energy = MaximumEnergy;
            if (saved == null) return;
            tankRepairRank = saved.tankRepairRank;
            tankRepair = SupportEffectWindow.Restore(now, saved.tankRepairRemaining);
            if (tankRepairRank > 0)
                tankRepairTuning = saved.tankRecovery.Present ? saved.tankRecovery : TankRecoveryFor(tankRepairRank);
        }

        private RecoveryTuning TankRecoveryFor(int rank) =>
            new(tankSupport.repairDuration, (double)tankSupport.repair[rank - 1] / tankSupport.repairDuration);

        internal double TrainingTankRepairRemaining(double now) => tankRepair.Remaining(now);

        internal bool CanBeginTrainingTankRepair(double now) =>
            tankSupport != null && Active && Health < MaximumHealth && !tankRepair.IsActive(now);

        internal bool BeginTrainingTankRepair(double now, int rank)
        {
            if (!CanBeginTrainingTankRepair(now) || rank is < 1 or > GrowthInvestment.Limit) return false;
            tankRepairRank = rank;
            tankRepairTuning = TankRecoveryFor(rank);
            tankRepair = SupportEffectWindow.Start(now, tankRepairTuning.duration);
            return true;
        }

        internal void AdvanceTrainingTankSupport(double now, double seconds, int trainingRank)
        {
            ReleaseUnavailableOccupant();
            Energy = Math.Min(MaximumEnergy, Energy + tankManaRecovery * seconds);
            double recovery = trainingRank >= 2 ? tankSupport.b2HealthRecovery * seconds : 0;
            if (tankRepairRank > 0)
            {
                recovery += tankRepair.RecoveryDuring(now, now + seconds, tankRepairTuning.duration, tankRepairTuning.rate);
                if (!tankRepair.IsActive(now + seconds)) tankRepairRank = 0;
            }
            if (recovery > 0) Heal(recovery);
        }

        internal bool RemoveTrainingTankFixture()
        {
            if (tankSupport == null || !Active || encounter != null) return false;
            health = 0;
            WasDestroyed = true;
            Remove();
            return true;
        }
    }

    public sealed partial class UnitCommand
    {
        internal SkillResult UseDevelopmentTankSupport(GrowthSkill slot)
        {
            if (!DevelopmentTrainingActive || DevelopmentTrainingPaused || DevelopmentSkillMember is not { } member ||
                selection.Selected[0].HasExtracted) return SkillResult.Blocked;
            var status = member.ReadSkill(slot);
            if (status.Action is not (DevelopmentAction.TankSupportSummon or DevelopmentAction.TankSupportRepair))
                return SkillResult.Unsupported;
            if (status.Block != SkillResult.None) return status.Block;
            var unit = selection.Selected[0];
            if (slot == GrowthSkill.W)
            {
                Vector3 point = unit.transform.position;
                if (!DevelopmentPointInMap(point) || DevelopmentSupplyFloors?.TryResolveAreaFloor(point, out _) != true ||
                    !CreateDevelopmentInstallation(unit, null, point, 0, tankSupport: true)) return SkillResult.InvalidTarget;
            }
            else if (!member.TrainingTankSupport.BeginTrainingTankRepair(trainingRoster.Clock, member.Progression.SkillRank(slot)))
            {
                return SkillResult.Blocked;
            }

            ClearDevelopmentPointAim();
            member.CommitTankSupport(slot);
            return SkillResult.Applied;
        }

        internal bool PrepareDevelopmentTankSupportFixture() =>
            DevelopmentTrainingActive && !DevelopmentTrainingPaused &&
            DevelopmentSkillMember?.TrainingTankSupport?.SetDevelopmentRepairFixture() == true;

        internal bool RemoveDevelopmentTankSupport() =>
            DevelopmentTrainingActive && !DevelopmentTrainingPaused &&
            DevelopmentSkillMember?.TrainingTankSupport?.RemoveTrainingTankFixture() == true;
    }
}
