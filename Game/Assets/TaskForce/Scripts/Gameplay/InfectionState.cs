namespace TaskForce.Rts
{
    internal struct InfectionState
    {
        private double expiresAt;
        private double nextTick;
        private float period;
        private int damage;

        internal void Capture(SquadMemberCheckpoint saved, double now)
        {
            if (!ActiveAt(now)) return;
            saved.infection = CheckpointNumber.Remaining(expiresAt, now);
            saved.infectionTick = CheckpointNumber.Remaining(nextTick, now);
            saved.infectionPeriod = period;
            saved.infectionDamage = damage;
        }

        internal static InfectionState FromCheckpoint(SquadMemberCheckpoint saved, double now) => saved.infection == 0 ? default :
            new InfectionState { expiresAt = now + saved.infection, nextTick = now + saved.infectionTick,
                period = (float)saved.infectionPeriod, damage = saved.infectionDamage };

        internal bool ActiveAt(double now) => now < expiresAt;

        internal bool TryApply(InfectionSettings settings, double now, double roll, float reduction = 0)
        {
            float chance = UnityEngine.Mathf.Clamp01(settings.hitChance - reduction);
            if (ActiveAt(now) || chance <= 0 || (chance < 1 && roll >= chance)) return false;
            expiresAt = now + settings.durationSeconds;
            period = settings.tickSeconds;
            nextTick = now + period;
            damage = settings.tickDamage;
            return true;
        }

        internal int Tick(double now)
        {
            if (!ActiveAt(now) || now < nextTick) return 0;
            nextTick = now + period;
            return damage;
        }

        internal void Clear() => this = default;
    }
}
