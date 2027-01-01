using System;

namespace TaskForce.Rts
{
    internal sealed class DevelopmentDemolition
    {
        internal const string RoleId = "demolition-specialist";
        private static readonly int[] WValues = { 2000, 2500, 3000, 3500 };
        private static readonly int[] EValues = { 1500, 2000, 2500, 3000 };
        private static readonly int[] RValues = { 9000, 12000, 15000, 17000 };
        private readonly int baseHealth, baseEnergy;
        private readonly float baseMove;
        private const int ChargeCapacity = 2;
        private const int ChargeEnergyCost = 40;
        private const double LegacyRechargeSeconds = 60;
        private static RoleSkillLoadoutsAsset.DemolitionTrainingRules TrainingRules => SkillCatalog.DemolitionTraining;
        private const string ResourceExerciseId = "qa16-resource-exercise";
        private SkillRecharge selfAid = new();
        private SkillRecharge resourceExercise = new();
        private double clock;

        internal UnitProgression Progression { get; }
        internal int MaximumHealth => baseHealth + HealthEnhancement + Progression.CapacityBonus(GrowthAttribute.Health);
        internal int MaximumEnergy => baseEnergy + energyGear.Capacity + Progression.CapacityBonus(GrowthAttribute.Energy) +
            TrainingRules.EnergyBonusesAt(Training).Capacity;
        internal float Move => baseMove + Progression.MovementBonus;
        internal double HealthRecovery => MatchCoreRules.RecoveryPerSecond +
            Progression.RecoveryBonus(GrowthAttribute.Health);
        internal double EnergyRecovery => MatchCoreRules.RecoveryPerSecond + energyGear.Recovery +
            Progression.RecoveryBonus(GrowthAttribute.Energy) + TrainingRules.EnergyBonusesAt(Training).Recovery;
        internal double SelfAidRemaining => CheckpointNumber.Remaining(selfAid.ReadyAt, clock);
        internal double Health { get; private set; }
        private int HealthEnhancement { get; set; }
        internal void SetHealthEnhancement(int value)
        {
            HealthEnhancement = value;
            Health = Math.Min(Health, MaximumHealth);
        }
        internal void RestoreHealth(double amount) => Health = Math.Min(MaximumHealth, Health + amount);
        internal void RestoreEnergy(double amount) => Energy = Math.Min(MaximumEnergy, Energy + amount);
        private DevelopmentEnergyGear energyGear;
        internal double Energy { get; private set; }

        internal void ApplyEnergyGear(DevelopmentEnergyGear gear)
        {
            energyGear = gear;
            Energy = Math.Min(Energy, MaximumEnergy);
        }
        internal double AreaEffectBonusPercent => TrainingRules.AreaPercentAt(Progression.SkillRank(GrowthSkill.Q));
        internal int InstallationEffectBonus => TrainingRules.InstallationBonusAt(Training);
        internal double InstallationRechargeSeconds => TrainingRules.RechargeAt(Training);

        internal (int Charges, int Maximum, int EnergyCost, double Recharge, double Remaining, SkillResult Block) ResourceExerciseStatus =>
            (resourceExercise.Count, ChargeCapacity, ChargeEnergyCost, InstallationRechargeSeconds,
                CheckpointNumber.Remaining(resourceExercise.ReadyAt, clock),
                Health <= 0 ? SkillResult.Blocked :
                Energy < ChargeEnergyCost ? SkillResult.Energy :
                resourceExercise.CanSpend(clock) ? SkillResult.None : SkillResult.Cooldown);

        internal SkillResult TryResourceExercise()
        {
            var block = ResourceExerciseStatus.Block;
            if (block != SkillResult.None) return block;
            resourceExercise.Spend(clock, InstallationRechargeSeconds);
            Energy -= ChargeEnergyCost;
            return SkillResult.Applied;
        }
        internal static (bool AvailableByDesign, bool RequiresSkillPoint) RecoveryPreview(string role) =>
            (role is RoleId or "engineer", false);
        private int Training => Progression.SkillRank(GrowthSkill.Training);

        internal DevelopmentDemolition(double now = 0) : this(MatchCoreRules.NewProgression(), now) { }

        internal DevelopmentDemolition(UnitProgression progress, double now)
        {
            if (!CheckpointNumber.Time(now)) throw new ArgumentOutOfRangeException(nameof(now));
            var stats = MatchCoreRules.FindPreReleaseRole(RoleId).TrainingBaseStats;
            baseHealth = stats.Health;
            baseEnergy = stats.Energy;
            baseMove = stats.MoveStat;
            Progression = progress;
            clock = now;
            Health = MaximumHealth;
            Energy = MaximumEnergy;
            resourceExercise.Update(clock, ChargeCapacity, InstallationRechargeSeconds);
        }

        internal bool AdvanceTo(double now, double energyRecoveryBonus = 0)
        {
            if (!CheckpointNumber.Time(now) || now < clock) return false;
            if (Health > 0)
            {
                Health = Math.Min(MaximumHealth, Health + (now - clock) * HealthRecovery);
                Energy = Math.Min(MaximumEnergy, Energy + (now - clock) * (EnergyRecovery + energyRecoveryBonus));
            }
            clock = now;
            resourceExercise.Update(clock, ChargeCapacity, InstallationRechargeSeconds);
            return true;
        }

        internal InvestmentResult InvestSkill(GrowthSkill skill, int expectedRank, double now) =>
            AdvanceTo(now) && Health > 0 ? Progression.InvestSkill(skill, expectedRank) : InvestmentResult.Inactive;

        internal InvestmentResult InvestAttribute(GrowthAttribute attribute, int expectedRank, double now)
        {
            if (!AdvanceTo(now) || Health <= 0) return InvestmentResult.Inactive;
            var result = Progression.InvestAttribute(attribute, expectedRank);
            if (result != InvestmentResult.Applied) return result;
            if (attribute == GrowthAttribute.Health) Health = Math.Min(MaximumHealth, Health + Progression.AttributeGrowth.healthCapacityPerRank);
            if (attribute == GrowthAttribute.Energy) Energy = Math.Min(MaximumEnergy, Energy + Progression.AttributeGrowth.energyCapacityPerRank);
            Progression.PublishInvestment();
            return result;
        }

        internal void ApplyResolvedHealthLoss(double amount, double now)
        {
            if (double.IsFinite(amount) && amount > 0 && AdvanceTo(now))
                Health = Math.Max(0, Health - amount);
        }

        internal Func<double> SupportCooldownFactor { get; set; }

        internal Func<int, SupportEnergyQuote> QuoteSupportEnergy { get; set; }

        internal bool TrySelfAid(double now, bool clearsStatus = false, int? healing = null)
        {
            if (!AdvanceTo(now) || Training < 1 || Health <= 0 || (Health >= MaximumHealth && !clearsStatus) ||
                !SkillCatalog.SelfAid.TryRank(Progression, out var data)) return false;
            double cooldown = data.Cooldown * (SupportCooldownFactor?.Invoke() ?? 1d);
            selfAid.Update(clock, 1, cooldown);
            var quote = QuoteSupportEnergy?.Invoke(data.Energy) ?? new SupportEnergyQuote(data.Energy);
            if (Energy < quote.Cost || !selfAid.CanSpend(clock)) return false;
            Energy -= quote.Cost;
            selfAid.Spend(clock, cooldown);
            quote.Commit();
            Health = Math.Min(MaximumHealth, Health + (healing ?? data.Healing));
            return true;
        }

        // Read-only game definitions. No placement, recovery, or effect command is registered.
        internal (SkillRankData Rank, int InitialCharges, GameDamageType? Type)? Preview(GrowthSkill skill)
        {
            int rank = Progression.SkillRank(skill);
            if (rank <= 0) return null;
            return skill switch
            {
                GrowthSkill.Q => (new SkillRankData(0, 0, passiveEffectBonus: AreaEffectBonusPercent / 100d), 0, null),
                GrowthSkill.W => (InstallationRank(WValues[rank - 1]), ChargeCapacity, DevelopmentRole.InstallationClassification.Type),
                GrowthSkill.E => (InstallationRank(EValues[rank - 1]), ChargeCapacity, DevelopmentRole.InstallationClassification.Type),
                GrowthSkill.R => (new SkillRankData(100, 300, areaRadius: 70, areaHealthLoss: RValues[rank - 1]), 0, null),
                _ => null
            };
        }

        private SkillRankData InstallationRank(int hpValue) =>
            new(ChargeEnergyCost, InstallationRechargeSeconds, charges: ChargeCapacity, areaHealthLoss: hpValue);

        internal DevelopmentDemolitionCheckpoint Capture() => new()
        {
            Progress = Progression.CaptureProgress(), Health = Health, Energy = Energy,
            SelfAid = selfAid.Capture("self-aid", clock), ResourceExercise = resourceExercise.Capture(ResourceExerciseId, clock)
        };

        internal static DevelopmentDemolition Restore(DevelopmentDemolitionCheckpoint saved, double now, int healthEnhancement = 0, DevelopmentEnergyGear gear = default, MatchGrowthPolicy? growth = null)
        {
            if (saved == null || !CheckpointNumber.Time(now) || !CheckpointNumber.Time(saved.Health) ||
                !CheckpointNumber.Time(saved.Energy)) return null;
            var progress = UnitProgression.FromCheckpoint(saved.Progress, growth);
            if (progress == null) return null;
            var state = new DevelopmentDemolition(progress, now) { HealthEnhancement = healthEnhancement, energyGear = gear };
            if (saved.Health > state.MaximumHealth || saved.Energy > state.MaximumEnergy) return null;
            state.selfAid = saved.SelfAid is { maximum: 0, count: 0, remaining: 0, useLockRemaining: 0 }
                ? new SkillRecharge() : saved.SelfAid?.maximum == 1 ? SkillRecharge.FromCheckpoint(saved.SelfAid, now) : null;
            if (state.selfAid == null || saved.ResourceExercise is not
                { id: ResourceExerciseId, maximum: ChargeCapacity, useLockRemaining: 0 } ||
                saved.ResourceExercise.remaining > Math.Max(LegacyRechargeSeconds, TrainingRules.baseRechargeSeconds))
                return null;
            state.resourceExercise = SkillRecharge.FromCheckpoint(saved.ResourceExercise, now);
            if (state.resourceExercise == null) return null;
            state.Health = saved.Health;
            state.Energy = saved.Energy;
            return state;
        }
    }

    [Serializable]
    internal sealed class DevelopmentDemolitionCheckpoint
    {
        public ProgressCheckpoint Progress;
        public double Health, Energy;
        public RechargeCheckpoint SelfAid, ResourceExercise;
    }
}
