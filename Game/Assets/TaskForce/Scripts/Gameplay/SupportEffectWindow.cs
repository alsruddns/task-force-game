using System;

namespace TaskForce.Rts
{
    internal struct AlphaPredatorFrenzy
    {
        internal const double Duration = 10;
        internal const float MovementBonus = .2f, AttackSpeedBonus = .30f;

        private SupportEffectWindow effect;
        private double readyAt;

        internal float MovementAt(double now) => effect.IsActive(now) ? MovementBonus : 0;
        internal float AttackSpeedAt(double now) => effect.IsActive(now) ? AttackSpeedBonus : 0;
        internal double Remaining(double now) => effect.Remaining(now);
        internal double CooldownRemaining(double now) => CheckpointNumber.Remaining(readyAt, now);

        internal bool OnHealthDecreased(ref MonsterMana mana, double now, double previousHealth, double currentHealth) =>
            currentHealth > 0 && currentHealth < previousHealth && TryActivate(ref mana, now);

        internal bool TryActivate(ref MonsterMana mana, double now)
        {
            if (!CheckpointNumber.Time(now) || now < readyAt || effect.IsActive(now) || !mana.TrySpend()) return false;
            effect = SupportEffectWindow.Start(now, Duration);
            readyAt = now + mana.Profile.Cooldown;
            return true;
        }

        internal bool Advance(double now)
        {
            if (effect.ExpiresAt == 0 || effect.IsActive(now)) return false;
            effect = default;
            return true;
        }

        internal static bool ValidSnapshot(double remaining, double cooldown) =>
            CheckpointNumber.Time(remaining) && CheckpointNumber.Time(cooldown) && remaining <= Duration + .000001 &&
            cooldown <= MonsterManaProfile.For(Map01MonsterDesignCatalog.AlphaPredatorId).Cooldown + .000001 &&
            remaining <= cooldown;

        internal bool Restore(double now, double remaining, double cooldown)
        {
            if (!ValidSnapshot(remaining, cooldown)) return false;
            effect = SupportEffectWindow.Restore(now, remaining);
            readyAt = CheckpointNumber.Deadline(cooldown, now);
            return true;
        }
    }

    internal enum AbyssWormEmergencePhase { Underground, Warning, Exposed }

    internal struct AbyssWormEmergence
    {
        internal const double WarningSeconds = 1;
        internal const double ExposureSeconds = 1.5;
        internal const double TotalSeconds = WarningSeconds + ExposureSeconds;
        private SupportEffectWindow window;

        internal bool TryStart(double now)
        {
            if (!CheckpointNumber.Time(now) || window.IsActive(now)) return false;
            window = SupportEffectWindow.Start(now, TotalSeconds);
            return true;
        }

        internal double Remaining(double now) => window.Remaining(now);

        internal AbyssWormEmergencePhase PhaseAt(double now)
        {
            double remaining = Remaining(now);
            if (remaining <= 0) return AbyssWormEmergencePhase.Underground;
            return remaining > ExposureSeconds ? AbyssWormEmergencePhase.Warning : AbyssWormEmergencePhase.Exposed;
        }

        internal void Restore(double now, double remaining, bool legacySurfaced) =>
            window = SupportEffectWindow.Restore(now, remaining == 0 && legacySurfaced ? ExposureSeconds : remaining);

        internal static bool ValidSnapshot(double remaining, bool surfaced) =>
            CheckpointNumber.Time(remaining) && remaining <= TotalSeconds &&
            (remaining == 0 || surfaced == (remaining <= ExposureSeconds));
    }

    [System.Serializable]
    internal struct BioProtectionTuning
    {
        public double reduction, upkeep;
        public float moveMultiplier;

        internal BioProtectionTuning(double reduction, double upkeep, float moveMultiplier)
        {
            this.reduction = reduction;
            this.upkeep = upkeep;
            this.moveMultiplier = moveMultiplier;
        }

        internal bool Present => reduction != 0 || upkeep != 0 || moveMultiplier != 0;
        internal bool Valid => double.IsFinite(reduction) && reduction is >= 0 and <= 1 &&
            CheckpointNumber.Time(upkeep) && upkeep > 0 &&
            float.IsFinite(moveMultiplier) && moveMultiplier is >= 0 and <= 1;

        internal static BioProtectionTuning Restore(bool enabled, BioProtectionTuning saved, int learnedRank)
        {
            if (!enabled) return default;
            if (saved.Present) return saved;
            // Old checkpoints recorded the toggle and learned rank only.
            double reduction = learnedRank switch { 1 => .50, 2 => .60, 3 or 4 => .70, _ => 0 };
            return new BioProtectionTuning(reduction, 1.5, .5f);
        }
    }

    // The caller owns the game clock, effect magnitude, and activation rules.
    [System.Serializable]
    internal struct ShieldSupportTuning
    {
        public int capacity;
        public double duration;

        internal ShieldSupportTuning(int capacity, double duration)
        {
            this.capacity = capacity;
            this.duration = duration;
        }

        internal bool Present => capacity != 0 || duration != 0;
        internal bool ValidFor(double remaining, double shield) => capacity > 0 && CheckpointNumber.Time(duration) &&
            CheckpointNumber.Time(remaining) && remaining > 0 && remaining <= duration + .000001 &&
            CheckpointNumber.Time(shield) && shield <= capacity;
    }

    [Serializable]
    internal struct RecoveryTuning
    {
        public double duration, rate;

        internal RecoveryTuning(double duration, double rate)
        {
            this.duration = duration;
            this.rate = rate;
        }

        internal bool Present => duration != 0 || rate != 0;
        internal bool ValidFor(double remaining) => CheckpointNumber.Time(duration) &&
            CheckpointNumber.Time(rate) && duration > 0 && rate > 0 &&
            CheckpointNumber.Time(remaining) && remaining > 0 && remaining <= duration + .000001;
    }

    [Serializable]
    internal struct LastStandTuning
    {
        public double duration, recovery;
        public float movement;

        internal LastStandTuning(double duration, double recovery, float movement)
        {
            this.duration = duration;
            this.recovery = recovery;
            this.movement = movement;
        }

        internal static LastStandTuning Legacy => new(30, 5, .5f);
        internal bool Present => duration != 0 || recovery != 0 || movement != 0;
        internal bool ValidFor(double remaining) => CheckpointNumber.Time(duration) && remaining <= duration + .000001 &&
            CheckpointNumber.Time(recovery) && CheckpointNumber.Time(movement);
    }

    internal readonly struct MedicRecoveryEffect
    {
        // Persisted IDs are rank keys. Their historical numeric suffixes are fixed for save compatibility.
        private static readonly string[] Ids =
            { "medic-recovery-2", "medic-recovery-3", "medic-recovery-4", "medic-recovery-5" };

        internal readonly double ExpiresAt;
        internal readonly RecoveryTuning Tuning;
        internal double Rate => Tuning.rate;

        internal readonly string SourceUnitId;

        internal MedicRecoveryEffect(double expiresAt, RecoveryTuning tuning, string sourceUnitId = null)
        {
            ExpiresAt = expiresAt;
            Tuning = tuning;
            SourceUnitId = sourceUnitId;
        }

        internal static string IdAt(int index) => Ids[index];
        internal static int IndexOf(string id) => System.Array.IndexOf(Ids, id);

        internal static RecoveryTuning LegacyTuning(int index) => new(60 + index * 10, 2 + index);

        internal static bool Valid(RecoveryTuning tuning, double remaining) =>
            tuning.ValidFor(remaining) && tuning.rate <= int.MaxValue;

        internal static (double Rate, double Remaining) StrongestAt(MedicRecoveryEffect[] effects, double now)
        {
            var strongest = StrongestEffectAt(effects, now);
            return strongest.Rate > 0 ? (strongest.Rate, strongest.ExpiresAt - now) : default;
        }

        internal static MedicRecoveryEffect StrongestEffectAt(MedicRecoveryEffect[] effects, double now)
        {
            if (effects == null) return default;
            MedicRecoveryEffect strongest = default;
            for (int index = effects.Length - 1; index >= 0; index--)
            {
                var effect = effects[index];
                if (effect.ExpiresAt <= now || effect.Rate <= strongest.Rate) continue;
                strongest = effect;
            }
            return strongest;
        }

        // End the interval at the next start or expiration so only the strongest active source heals.
        internal static MedicRecoveryEffect ReadInterval(MedicRecoveryEffect[] effects, double start, double end, out double next)
        {
            next = end;
            MedicRecoveryEffect strongest = default;
            for (int index = effects.Length - 1; index >= 0; index--)
            {
                var effect = effects[index];
                if (effect.ExpiresAt <= start || effect.Rate <= 0) continue;
                double activeFrom = effect.ExpiresAt - effect.Tuning.duration;
                if (activeFrom > start)
                {
                    next = Math.Min(next, activeFrom);
                    continue;
                }
                next = Math.Min(next, effect.ExpiresAt);
                if (effect.Rate > strongest.Rate) strongest = effect;
            }
            return strongest;
        }

        internal bool CanRefresh(RecoveryTuning tuning, double now) =>
            ExpiresAt <= now || tuning.rate > Rate ||
            (tuning.rate == Rate && now + tuning.duration > ExpiresAt);

        internal static void Refresh(MedicRecoveryEffect[] effects, int index, RecoveryTuning tuning, double now,
            string sourceUnitId = null)
        {
            if (effects[index].CanRefresh(tuning, now))
                effects[index] = new MedicRecoveryEffect(now + tuning.duration, tuning, sourceUnitId);
        }
    }

    [Serializable]
    internal struct CreatureDisruptionCheckpoint
    {
        public double remaining, duration, speedBonus;
        internal bool Present => remaining != 0 || duration != 0 || speedBonus != 0;
        internal bool Valid => !Present || (CheckpointNumber.Time(remaining) && remaining > 0 &&
            CheckpointNumber.Time(duration) && remaining <= duration + .000001 &&
            CheckpointNumber.Time(speedBonus));
    }

    [Serializable]
    internal struct TimedStatFraction
    {
        public double duration, remaining, fraction;
        internal bool Present => duration != 0 || remaining != 0 || fraction != 0;
        internal bool Valid => CheckpointNumber.Time(duration) && duration > 0 &&
            CheckpointNumber.Time(remaining) && remaining > 0 && remaining <= duration + .000001 &&
            CheckpointNumber.Time(fraction) && fraction > 0;

        internal TimedStatFraction Capture(SupportEffectWindow window, double now)
        {
            double left = window.Remaining(now);
            return left > 0 ? new TimedStatFraction { duration = duration, remaining = left, fraction = fraction } : default;
        }
    }

    internal readonly struct SupportEffectWindow
    {
        internal double ExpiresAt { get; }

        internal SupportEffectWindow(double expiresAt) => ExpiresAt = expiresAt;

        internal static SupportEffectWindow Start(double now, double duration) => new(now + duration);

        internal static SupportEffectWindow Restore(double now, double remaining) =>
            new(CheckpointNumber.Deadline(remaining, now));

        internal bool IsActive(double now) => now < ExpiresAt;

        internal double Remaining(double now) => CheckpointNumber.Remaining(ExpiresAt, now);

        internal double RecoveryDuring(double start, double end, double duration, double rate)
        {
            double activeSeconds = Math.Min(end, ExpiresAt) - Math.Max(start, ExpiresAt - duration);
            return Math.Max(0, activeSeconds) * rate;
        }
    }
}
