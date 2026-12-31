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

    // The caller owns the game clock, effect magnitude, and activation rules.
    [System.Serializable]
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
