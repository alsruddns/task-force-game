using System;

namespace TaskForce.Rts
{
    internal sealed class WaveSchedule
    {
        private readonly double interval;
        private double nextAt;

        internal int Number { get; private set; }

        internal WaveSchedule(double start, double interval)
        {
            if (!double.IsFinite(interval) || interval <= 0)
                throw new ArgumentOutOfRangeException(nameof(interval));
            this.interval = interval;
            nextAt = start + interval;
        }

        internal bool TryAdvance(double now)
        {
            if (now < nextAt) return false;

            Number++;
            nextAt += interval;
            return true;
        }

        internal double SecondsUntilNext(double now) => Math.Max(0, nextAt - now);
    }
}
