using System;

namespace TaskForce.Rts
{
    internal static class EnergyUpkeep
    {
        internal static (double Energy, bool Active) Advance(double energy, double maximum, double recovery,
            double drain, double seconds, bool active)
        {
            if (!active || energy <= 0)
                return (Math.Min(maximum, energy + recovery * seconds), false);

            double netRate = recovery - drain;
            if (netRate >= 0 || seconds < energy / -netRate)
                return (Math.Min(maximum, energy + netRate * seconds), true);

            // After depletion, the toggle stays off and only recovery runs for the rest of the interval.
            double remaining = seconds - energy / -netRate;
            return (Math.Min(maximum, recovery * remaining), false);
        }
    }
}
