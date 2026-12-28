using System;

namespace TaskForce.Rts
{
    internal sealed class InjuryState
    {
        private readonly double[] expires = new double[InjuryRules.Count];
        private readonly double[] nextTick = new double[InjuryRules.Count];
        private int active;
        internal bool HasAny => active != 0;
        internal int ActiveCount
        {
            get
            {
                int count = 0;
                for (int index = 0; index < InjuryRules.Count; index++)
                    if (Has((Injury)index)) count++;
                return count;
            }
        }
        internal bool Has(Injury injury) => (active & (1 << (int)injury)) != 0;
        internal double Remaining(Injury injury, double now) =>
            Has(injury) ? Math.Max(0, expires[(int)injury] - now) : 0;

        internal bool CanApply(Injury injury) => !(injury == Injury.Critical && Has(injury)) &&
            !(injury == Injury.Infection && Has(Injury.AdvancedInfection)) &&
            !(injury == Injury.Bleeding && Has(Injury.AdvancedBleeding));

        internal bool Apply(Injury injury, double now)
        {
            if (!CanApply(injury)) return false;
            bool alreadyActive = Has(injury);
            if (injury == Injury.AdvancedInfection) Remove(Injury.Infection);
            if (injury == Injury.AdvancedBleeding) Remove(Injury.Bleeding);
            int index = (int)injury;
            expires[index] = now + InjuryRules.Seconds(injury);
            if (!alreadyActive) nextTick[index] = now + 1;
            active |= 1 << index;
            return true;
        }

        internal (int Damage, bool Changed, bool ExpiredCritical) Advance(double now)
        {
            int damage = 0;
            int previous = active;
            bool expiredCritical = false;
            for (int i = 0; i < InjuryRules.Count; i++)
            {
                var injury = (Injury)i;
                if (!Has(injury)) continue;
                if (InjuryRules.Ticks(injury))
                {
                    double until = Math.Min(now, expires[i]);
                    if (until >= nextTick[i])
                    {
                        int count = (int)Math.Floor(until - nextTick[i]) + 1;
                        damage += count;
                        nextTick[i] += count;
                    }
                }
                if (now < expires[i]) continue;
                expiredCritical |= injury == Injury.Critical;
                Remove(injury);
            }
            return (damage, active != previous, expiredCritical);
        }

        internal bool CanTreat(InjuryTreatment treatment)
        {
            for (int i = 0; i < InjuryRules.Count; i++)
                if (Has((Injury)i) && InjuryRules.Treats(treatment, (Injury)i)) return true;
            return false;
        }

        internal bool Treat(InjuryTreatment treatment)
        {
            int previous = active;
            for (int i = 0; i < InjuryRules.Count; i++)
                if (InjuryRules.Treats(treatment, (Injury)i)) Remove((Injury)i);
            return active != previous;
        }

        private void Remove(Injury injury) => active &= ~(1 << (int)injury);
        internal void Clear() => active = 0;
    }
}
