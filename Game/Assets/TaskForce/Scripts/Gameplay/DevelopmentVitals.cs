using System;
using System.Linq;

namespace TaskForce.Rts
{
    // Isolated RPG resources for the two development roles, with no match actor or weapon bindings.
    internal sealed class DevelopmentVitals
    {
        internal int HeavyEquipmentAdaptation => pyro ? ClassSkills.PyroAdaptationPoints(Training) : 0;
        private static readonly int[] BurnValues = { 20, 25, 30, 40 };
        private static readonly int[] PyroUltimateValues = { 1000, 1500, 2000, 2500 };
        private static readonly int[] BioUltimateValues = { 2000, 3000, 4000, 5000 };
        private static readonly int[] BioUltimateCounts = { 5, 7, 9, 12 };
        private readonly bool pyro;
        private readonly int baseEnergy;
        private readonly float baseMove;
        private SkillRecharge w = new(), e = new(), selfAid = new(), bioExercise = new(), pyroExercise = new();
        internal int PyroExerciseCharges => pyroExercise.Maximum == 0 ? PyroCharges : pyroExercise.Count;
        internal double PyroExerciseRemaining => CheckpointNumber.Remaining(pyroExercise.ReadyAt, clock);
        private const int PyroCharges = 2, PyroRechargeSeconds = 60;
        internal static double BioExerciseHealth => BioUltimateValues[^1];
        internal double BioExerciseRemaining => CheckpointNumber.Remaining(bioExercise.ReadyAt, clock);
        private double clock, shield, recoveryRate, recoveryDuration;
        private ShieldSupportTuning shieldTuning;
        private SupportEffectWindow shieldWindow, recoveryWindow, movementWindow;
        private float movementBonus;
        private BioProtectionTuning protectionTuning;

        internal UnitProgression Progression { get; }
        private readonly int baseHealth;
        internal int MaximumHealth => baseHealth + HealthEnhancement;
        internal int MaximumEnergy => baseEnergy + energyGear.Capacity + RolePassives.EnergyCapacity;
        internal double Health { get; private set; }
        private int HealthEnhancement { get; set; }
        internal void SetHealthEnhancement(int value)
        {
            HealthEnhancement = value;
            Health = Math.Min(Health, MaximumHealth);
        }
        internal void RestoreHealth(double amount) => Health = Math.Min(MaximumHealth, Health + amount);
        internal void RestoreEnergy(double amount)
        {
            Energy = Math.Clamp(Energy + amount, 0, MaximumEnergy);
            if (Energy == 0) protectionTuning = default;
        }
        private DevelopmentEnergyGear energyGear;
        internal double Energy { get; private set; }

        internal void ApplyEnergyGear(DevelopmentEnergyGear gear)
        {
            energyGear = gear;
            Energy = Math.Min(Energy, MaximumEnergy);
        }
        internal double Shield => shieldWindow.IsActive(clock) ? shield : 0;
        internal bool ProtectionActive => protectionTuning.Present;
        internal bool ImmuneToGameInfection => MatchCoreRules.HasGameInfectionImmunity(
            pyro ? MatchCoreRules.PyroSpecialistId : MatchCoreRules.BioEnhancedOperativeId,
            Progression.SkillRank(GrowthSkill.Q), vaccine: false);

        internal double ActionLockDuration(double duration) => MatchCoreRules.GameActionLockDuration(
            pyro ? MatchCoreRules.PyroSpecialistId : MatchCoreRules.BioEnhancedOperativeId, Training, duration);
        internal float StaminaBonus => pyro && ClassSkills.HasEliteTraining(MatchCoreRules.PyroSpecialistId, Training)
            ? ClassSkills.EliteStaminaBonus : 0;
        internal float Move => MoveWithBonus(0);
        internal float MoveWithBonus(float bonus) => (baseMove + (StaminaBonus > 0 ? ClassSkills.EliteMoveBonus : 0) +
            (movementWindow.IsActive(clock) ? movementBonus : 0) + bonus) * (ProtectionActive ? protectionTuning.moveMultiplier : 1);
        private int Training => Progression.SkillRank(GrowthSkill.Training);
        internal double WRemaining => CheckpointNumber.Remaining(w.ReadyAt, clock);
        internal double ERemaining => CheckpointNumber.Remaining(e.ReadyAt, clock);
        internal double SelfAidRemaining => CheckpointNumber.Remaining(selfAid.ReadyAt, clock);
        internal bool MovementActive => movementWindow.IsActive(clock);
        internal bool RecoveryActive => recoveryWindow.IsActive(clock);
        private (double HealthRecovery, double EnergyRecovery, float Move, int EnergyCapacity) RolePassives =>
            pyro ? default : MatchCoreRules.RolePassiveStats(MatchCoreRules.BioEnhancedOperativeId,
                Progression.SkillRank(GrowthSkill.Q), Training);
        internal double HealthTrainingBonus => RolePassives.HealthRecovery;
        internal double HealthRecovery => MatchCoreRules.RecoveryPerSecond + HealthTrainingBonus;
        internal double EnergyRecovery => MatchCoreRules.RecoveryPerSecond + energyGear.Recovery + RolePassives.EnergyRecovery;

        internal DevelopmentVitals(string role, double now = 0) : this(role, MatchCoreRules.NewProgression(), now) { }

        internal DevelopmentVitals(string role, UnitProgression progression, double now)
        {
            if (role is not ("pyro-specialist" or "bio-enhanced-operative") || !CheckpointNumber.Time(now))
                throw new ArgumentOutOfRangeException(nameof(role));
            pyro = role == "pyro-specialist";
            var stats = MatchCoreRules.FindPreReleaseRole(role).TrainingBaseStats;
            baseHealth = stats.Health;
            baseEnergy = stats.Energy;
            baseMove = stats.MoveStat;
            Progression = progression;
            clock = now;
            Health = MaximumHealth;
            Energy = MaximumEnergy;
        }

        internal bool AdvanceTo(double now, double energyRecoveryBonus = 0)
        {
            if (!double.IsFinite(now) || now < clock) return false;
            double seconds = now - clock;
            if (Health > 0)
            {
                double timedRecovery = recoveryWindow.RecoveryDuring(clock, now, recoveryDuration, recoveryRate);
                Health = Math.Min(MaximumHealth, Health + HealthRecovery * seconds + timedRecovery);

                double energyRecovery = EnergyRecovery + energyRecoveryBonus;
                var upkeep = EnergyUpkeep.Advance(Energy, MaximumEnergy, energyRecovery,
                    protectionTuning.upkeep, seconds, ProtectionActive);
                Energy = upkeep.Energy;
                if (!upkeep.Active) protectionTuning = default;
            }
            clock = now;
            if (pyroExercise.Maximum > 0) pyroExercise.Update(clock, PyroCharges, PyroRechargeSeconds);
            return true;
        }

        internal (int Energy, double Cooldown, double Duration, int Shield, int Recovery)? WPreview
        {
            get
            {
                var skill = pyro ? ClassSkills.PlasmaProtection : ClassSkills.BioRegeneration;
                if (!skill.TryRank(Progression, out var rank)) return null;
                return (rank.Energy, rank.Cooldown, rank.Duration, rank.ShieldCapacity,
                    ClassSkills.BioRecoveryTotal(rank, Training >= ClassSkills.BioRecoveryTrainingRank));
            }
        }

        private bool ValidSavedRecovery(double rate, double remaining, double duration)
        {
            if (remaining == 0) return rate == 0 && duration == 0;
            if (pyro || Progression.SkillRank(GrowthSkill.W) == 0) return false;
            if (duration != 0) return new RecoveryTuning(duration, rate).ValidFor(remaining);
            if (remaining > ClassSkills.LegacyBioRecoveryDuration) return false;
            int learnedRank = Progression.SkillRank(GrowthSkill.W);
            for (int rank = 1; rank <= learnedRank; rank++)
            {
                // An effect keeps its cast value when W or B is invested during the recovery.
                if (rate == ClassSkills.LegacyBioRecoveryRate(rank, false) ||
                    (Training >= 3 && rate == ClassSkills.LegacyBioRecoveryRate(rank, true))) return true;
            }
            return false;
        }

        internal SkillRankData? MovementPreview => pyro && ClassSkills.PyroMovement
            .TryGetRank(Progression.SkillRank(GrowthSkill.E), out var rank) ? rank : null;

        internal (double Reduction, double Drain, float MoveMultiplier)? ProtectionPreview
        {
            get
            {
                if (pyro || !ClassSkills.BioProtection.TryRank(Progression, out var rank)) return null;
                var protection = ProtectionActive ? protectionTuning : rank.BioProtection;
                return (protection.reduction, protection.upkeep, protection.moveMultiplier);
            }
        }

        internal bool TryUseW(double now)
        {
            if (!AdvanceTo(now) || WPreview is not { } rank || Health <= 0 ||
                (!pyro && Health >= MaximumHealth) || !Spend(w, rank.Energy, rank.Cooldown)) return false;
            if (pyro)
            {
                shieldTuning = new ShieldSupportTuning(rank.Shield, rank.Duration);
                shield = shieldTuning.capacity;
                shieldWindow = SupportEffectWindow.Start(clock, shieldTuning.duration);
            }
            else
            {
                recoveryDuration = rank.Duration;
                recoveryRate = rank.Recovery / recoveryDuration;
                recoveryWindow = SupportEffectWindow.Start(clock, recoveryDuration);
            }
            return true;
        }

        internal bool TryUseE(double now)
        {
            int rank = Progression.SkillRank(GrowthSkill.E);
            if (!AdvanceTo(now) || rank == 0 || Health <= 0) return false;
            if (!pyro)
            {
                if (!ClassSkills.BioProtection.TryRank(Progression, out var protection) || (!ProtectionActive && Energy <= 0))
                    return false;
                protectionTuning = ProtectionActive ? default : protection.BioProtection;
                return true;
            }

            if (MovementPreview is not SkillRankData stimulant || !Spend(e, stimulant.Energy, stimulant.Cooldown))
                return false;
            movementBonus = stimulant.MovementBonus;
            movementWindow = SupportEffectWindow.Start(clock, stimulant.Duration);
            return true;
        }

        internal bool TryUseSelfAid(double now, bool clearsStatus = false, int? healing = null)
        {
            if (!AdvanceTo(now) || !pyro || Training < 1 || Health <= 0 || (Health >= MaximumHealth && !clearsStatus) ||
                !SkillCatalog.SelfAid.TryGetRank(1, out var aid) || !Spend(selfAid, aid.Energy, aid.Cooldown)) return false;
            Health = Math.Min(MaximumHealth, Health + (healing ?? aid.Healing));
            return true;
        }

        internal void ApplyResolvedHealthLoss(double amount, double now)
        {
            if (!double.IsFinite(amount) || amount <= 0 || !AdvanceTo(now) || Health <= 0) return;
            if (ProtectionActive) amount *= 1 - protectionTuning.reduction;
            double absorbed = Math.Min(Shield, amount);
            shield -= absorbed;
            ApplyDirectHealthLoss(amount - absorbed);
        }

        internal void ApplyDirectHealthLoss(double amount)
        {
            Health = Math.Max(0, Health - amount);
            if (Health == 0) protectionTuning = default;
        }

        internal void ClearRevivalEffects()
        {
            shield = recoveryRate = 0;
            shieldWindow = recoveryWindow = movementWindow = default;
            protectionTuning = default;
        }


        internal bool ApplyBurnState(DevelopmentBurn target, double now, double? statusClock = null, int stacks = 1)
        {
            int rank = Progression.SkillRank(GrowthSkill.Q);
            return target != null && pyro && rank > 0 && AdvanceTo(now) && Health > 0 &&
                target.RefreshOrAdd(BurnValues[rank - 1], 15 + ClassSkills.PyroBurnTrainingExtension(Training), statusClock ?? now, stacks);
        }

        internal bool CommitBioExercise(double now)
        {
            return !pyro && AdvanceTo(now) && Health > 0 && UltimatePreview() is SkillRankData data &&
                Spend(bioExercise, data.Energy, data.Cooldown, ordinarySupport: false);
        }

        internal bool CommitPyroExercise(double now) =>
            pyro && AdvanceTo(now) && Health > 0 && Progression.SkillRank(GrowthSkill.Q) > 0 &&
            UltimatePreview() is SkillRankData data && Spend(pyroExercise, data.Energy, data.Cooldown, data.Charges, ordinarySupport: false);

        // Shared definition for the neutral exercises and their previews.
        internal SkillRankData? UltimatePreview()
        {
            int rank = Progression.SkillRank(GrowthSkill.R);
            if (rank == 0) return null;
            return pyro
                ? new SkillRankData(50 + rank * 10, PyroRechargeSeconds, charges: PyroCharges, range: 30, areaHealthLoss: PyroUltimateValues[rank - 1])
                : new SkillRankData(100, Training >= 4 ? 75 : 90, range: 100,
                    areaHealthLoss: BioUltimateValues[rank - 1], areaEventCount: BioUltimateCounts[rank - 1]);
        }

        internal Func<float> RadioCooldownReduction { get; set; }
        internal Func<double> SupportCooldownFactor { get; set; }

        internal Func<int, SupportEnergyQuote> QuoteSupportEnergy { get; set; }

        private bool Spend(SkillRecharge recharge, int cost, double cooldown, int maximum = 1, bool ordinarySupport = true)
        {
            double radioFactor = 1d - (RadioCooldownReduction?.Invoke() ?? 0);
            cooldown *= ordinarySupport ? SupportCooldownFactor?.Invoke() ?? radioFactor : radioFactor;
            recharge.Update(clock, maximum, cooldown);
            var quote = (ordinarySupport ? QuoteSupportEnergy?.Invoke(cost) : null) ?? new SupportEnergyQuote(cost);
            if (Energy < quote.Cost || !recharge.CanSpend(clock)) return false;
            RestoreEnergy(-quote.Cost);
            recharge.Spend(clock, cooldown);
            quote.Commit();
            return true;
        }

        internal DevelopmentVitalsCheckpoint Capture() => new()
        {
            role = pyro ? "pyro-specialist" : "bio-enhanced-operative", progress = Progression.CaptureProgress(),
            health = Health, energy = Energy, protection = ProtectionActive, protectionTuning = protectionTuning, shield = Shield,
            shieldRemaining = shieldWindow.Remaining(clock),
            shieldTuning = shieldWindow.IsActive(clock) ? shieldTuning : default,
            recoveryRate = recoveryWindow.IsActive(clock) ? recoveryRate : 0,
            recoveryDuration = recoveryWindow.IsActive(clock) ? recoveryDuration : 0,
            recoveryRemaining = recoveryWindow.Remaining(clock),
            movementBonus = movementWindow.IsActive(clock) ? movementBonus : 0,
            movementRemaining = movementWindow.Remaining(clock),
            w = w.Capture("w", clock), e = e.Capture("e", clock), selfAid = selfAid.Capture("self-aid", clock),
            bioExercise = bioExercise.Capture("bio-exercise", clock),
            pyroExercise = pyroExercise.Capture("pyro-exercise", clock)
        };

        internal static DevelopmentVitals Restore(DevelopmentVitalsCheckpoint saved, double now, int healthEnhancement = 0, DevelopmentEnergyGear gear = default, MatchGrowthPolicy? growth = null)
        {
            if (saved == null || saved.role is not ("pyro-specialist" or "bio-enhanced-operative") ||
                !CheckpointNumber.Time(now) || !CheckpointNumber.Time(saved.health) || !CheckpointNumber.Time(saved.energy) ||
                !CheckpointNumber.Time(saved.shield) || !CheckpointNumber.Time(saved.shieldRemaining) ||
                !CheckpointNumber.Time(saved.recoveryRate) || !CheckpointNumber.Time(saved.recoveryRemaining) ||
                !CheckpointNumber.Time(saved.movementBonus) || !CheckpointNumber.Time(saved.movementRemaining)) return null;
            var progress = UnitProgression.FromCheckpoint(saved.progress, growth);
            if (progress == null) return null;
            var state = new DevelopmentVitals(saved.role, progress, now) { HealthEnhancement = healthEnhancement, energyGear = gear };
            var shieldTuning = saved.shieldTuning.Present ? saved.shieldTuning :
                new ShieldSupportTuning(ClassSkills.LegacyPlasmaCapacity(4), ClassSkills.LegacyPlasmaDuration);
            if (saved.health > state.MaximumHealth || saved.energy > state.MaximumEnergy ||
                ((saved.shieldTuning.Present || saved.shield > 0 || saved.shieldRemaining > 0) &&
                    (!state.pyro || !shieldTuning.ValidFor(saved.shieldRemaining, saved.shield))) ||
                !state.ValidSavedRecovery(saved.recoveryRate, saved.recoveryRemaining, saved.recoveryDuration) ||
                saved.movementBonus > .2f || saved.movementRemaining > 7 ||
                (state.pyro ? saved.protection :
                    saved.shieldRemaining > 0 || saved.movementRemaining > 0) ||
                (!saved.protection && saved.protectionTuning.Present) ||
                (saved.protection && (saved.health <= 0 || saved.energy <= 0 || progress.SkillRank(GrowthSkill.E) == 0 ||
                    (saved.protectionTuning.Present && !saved.protectionTuning.Valid)))) return null;

            state.w = RestoreRecharge(saved.w, now);
            state.e = RestoreRecharge(saved.e, now);
            state.selfAid = RestoreRecharge(saved.selfAid, now);
            state.bioExercise = RestoreRecharge(saved.bioExercise, now);
            state.pyroExercise = RestoreRecharge(saved.pyroExercise, now, PyroCharges);
            if (state.pyroExercise == null || (!state.pyro && state.pyroExercise.Maximum != 0) ||
                saved.pyroExercise.useLockRemaining != 0 || state.PyroExerciseRemaining > PyroRechargeSeconds) return null;
            if (state.w == null || state.e == null || state.selfAid == null || state.bioExercise == null ||
                (state.pyro && state.bioExercise.Maximum != 0) || state.bioExercise.ReadyAt - now > 90) return null;
            state.Health = saved.health;
            state.Energy = saved.energy;
            state.protectionTuning = BioProtectionTuning.Restore(saved.protection, saved.protectionTuning, progress.SkillRank(GrowthSkill.E));
            state.shield = saved.shield;
            state.shieldTuning = saved.shieldRemaining > 0 ? shieldTuning : default;
            state.shieldWindow = SupportEffectWindow.Restore(now, saved.shieldRemaining);
            state.recoveryRate = saved.recoveryRate;
            state.recoveryDuration = saved.recoveryRemaining == 0 ? 0 :
                saved.recoveryDuration > 0 ? saved.recoveryDuration : ClassSkills.LegacyBioRecoveryDuration;
            state.recoveryWindow = SupportEffectWindow.Restore(now, saved.recoveryRemaining);
            state.movementBonus = saved.movementBonus;
            state.movementWindow = SupportEffectWindow.Restore(now, saved.movementRemaining);
            return state;
        }

        private static SkillRecharge RestoreRecharge(RechargeCheckpoint saved, double now, int maximum = 1) =>
            saved is { maximum: 0, count: 0, remaining: 0, useLockRemaining: 0 } ? new SkillRecharge() :
            saved?.maximum == maximum ? SkillRecharge.FromCheckpoint(saved, now) : null;
    }

    [Serializable]
    internal sealed class DevelopmentVitalsCheckpoint
    {
        public string role;
        public ProgressCheckpoint progress;
        public double health, energy, shield, shieldRemaining, recoveryRate, recoveryRemaining, recoveryDuration, movementRemaining;
        public ShieldSupportTuning shieldTuning;
        public float movementBonus;
        public bool protection;
        [System.Runtime.Serialization.OptionalField] public BioProtectionTuning protectionTuning;
        public RechargeCheckpoint w, e, selfAid, bioExercise, pyroExercise;
    }

    internal sealed class DevelopmentBurn
    {
        internal const int MaximumStacks = 9;
        private readonly int[] values = new int[MaximumStacks];
        private int count;
        private double expires;
        private double lastApplied;

        internal bool RefreshOrAdd(int value, double duration, double now, int stacks = 1)
        {
            if (!double.IsFinite(now) || now < lastApplied) return false;
            if (now >= expires) count = 0;
            int added = Math.Min(stacks, MaximumStacks - count);
            Array.Fill(values, value, count, added);
            count += added;
            expires = now + duration;
            lastApplied = now;
            return true;
        }

        internal DevelopmentBurnCheckpoint Capture(double now)
        {
            var current = Read(now);
            return new DevelopmentBurnCheckpoint { values = values.Take(current.Stacks).ToArray(), remaining = current.Remaining };
        }

        internal static DevelopmentBurn Restore(DevelopmentBurnCheckpoint saved, double now)
        {
            if (saved?.values == null || saved.values.Length > MaximumStacks || !CheckpointNumber.Time(now) ||
                !CheckpointNumber.Time(saved.remaining) || saved.remaining > 20 ||
                (saved.remaining > 0) != (saved.values.Length > 0) ||
                saved.values.Any(value => value is not (20 or 25 or 30 or 40))) return null;
            var state = new DevelopmentBurn { count = saved.values.Length, lastApplied = now,
                expires = CheckpointNumber.Deadline(saved.remaining, now) };
            saved.values.CopyTo(state.values, 0);
            return state;
        }

        internal (int Stacks, int ValuePerSecond, double Remaining) Read(double now)
        {
            if (!double.IsFinite(now) || now < lastApplied || now >= expires) return default;
            int total = 0;
            for (int i = 0; i < count; i++) total += values[i];
            return (count, total, expires - now);
        }
    }

    [Serializable]
    internal sealed class DevelopmentBurnCheckpoint
    {
        public int[] values;
        public double remaining;
    }
}
