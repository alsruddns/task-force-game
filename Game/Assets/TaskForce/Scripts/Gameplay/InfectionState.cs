namespace TaskForce.Rts
{
    internal struct InfectionState
    {
        private double expiresAt;
        private double nextTick;
        private float period;
        private int damage;

        internal bool ActiveAt(double now) => now < expiresAt;

        internal bool TryApply(InfectionSettings settings, double now, double roll)
        {
            if (ActiveAt(now) || settings.hitChance <= 0 || (settings.hitChance < 1 && roll >= settings.hitChance)) return false;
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
