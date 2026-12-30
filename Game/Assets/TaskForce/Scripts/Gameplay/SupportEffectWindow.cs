using System;

namespace TaskForce.Rts
{
    // The caller owns the game clock, effect magnitude, and activation rules.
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
