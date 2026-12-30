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

        internal InjuryCheckpoint[] CaptureInjuries(double now)
        {
            var values = new System.Collections.Generic.List<InjuryCheckpoint>();
            for (int i = 0; i < InjuryRules.Count; i++)
                if (Has((Injury)i)) values.Add(new InjuryCheckpoint { kind = (Injury)i,
                    remaining = CheckpointNumber.Remaining(expires[i], now), nextTick = CheckpointNumber.Remaining(nextTick[i], now) });
            return values.ToArray();
        }

        internal static InjuryState FromCheckpoint(InjuryCheckpoint[] values, double now)
        {
            var state = new InjuryState();
            if (values == null) return null;
            foreach (var value in values)
            {
                int i = (int)value.kind;
                if ((uint)i >= InjuryRules.Count || state.Has(value.kind) || !CheckpointNumber.Time(value.remaining) ||
                    !CheckpointNumber.Time(value.nextTick) || value.remaining > InjuryRules.Seconds(value.kind)) return null;
                state.active |= 1 << i;
                state.expires[i] = now + value.remaining;
                state.nextTick[i] = now + value.nextTick;
            }
            if ((state.Has(Injury.Infection) && state.Has(Injury.AdvancedInfection)) ||
                (state.Has(Injury.Bleeding) && state.Has(Injury.AdvancedBleeding))) return null;
            return state;
        }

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

        internal (int Damage, bool Changed, bool ExpiredCritical, GameDamageClassification Classification) Advance(double now)
        {
            int damage = 0;
            GameDamageClassification classification = default;
            bool mixed = false;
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
                        var tick = InjuryRules.DamageClassification(injury);
                        if (damage == 0) classification = tick;
                        else if (classification.Type != tick.Type) mixed = true;
                        damage += count;
                        nextTick[i] += count;
                    }
                }
                if (now < expires[i]) continue;
                expiredCritical |= injury == Injury.Critical;
                Remove(injury);
            }
            // The caller resolves one combined HP change, so a mixed tick has no single representative type.
            return (damage, active != previous, expiredCritical,
                mixed ? new GameDamageClassification(null, GameDamageSource.Status) : classification);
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
