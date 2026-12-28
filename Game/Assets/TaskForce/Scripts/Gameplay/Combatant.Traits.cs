namespace TaskForce.Rts
{
    public sealed partial class Combatant
    {
        private TraitRun traits;
        internal TraitRun RunTraits => traits;

        internal int SkillEnergyCost(int normalCost, double now)
        {
            int baseCost = EffectiveSkillEnergy(normalCost);
            return baseCost > 0 && traits?.Ready(CommonTrait.EnergyCycle, now) == true
                ? baseCost / 2 + baseCost % 2 : baseCost;
        }

        internal bool PaySkillEnergy(int normalCost, double now)
        {
            if (normalCost <= 0) return true;
            int cost = SkillEnergyCost(normalCost, now);
            if (cost == 0) return true;
            if (!TrySpendEnergy(cost)) return false;
            traits?.TrySpend(CommonTrait.EnergyCycle, now);
            return true;
        }

        internal void ObserveTraitHealth(double now)
        {
            if (traits == null || !EligibleForSupport) return;
            bool low = health <= Maximum * .20;
            if (traits.ObserveLowHealth(low, !ActionBlocked && navigation.CanRestoreStamina, now))
                navigation.RestoreStamina(navigation.StaminaCapacity);
        }
    }
}
