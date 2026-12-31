namespace TaskForce.Rts
{
    public sealed partial class Combatant
    {
        private TraitRun traits;
        internal TraitRun RunTraits => traits;

        internal int SkillEnergyCost(int normalCost, double now)
        {
            return new SupportEnergyQuote(EffectiveSkillEnergy(normalCost), traits, now).Cost;
        }

        internal bool PaySkillEnergy(int normalCost, double now)
        {
            if (normalCost <= 0) return true;
            var quote = new SupportEnergyQuote(EffectiveSkillEnergy(normalCost), traits, now);
            if (quote.Cost == 0) return true;
            if (!TrySpendEnergy(quote.Cost)) return false;
            quote.Commit();
            return true;
        }

        internal void ObserveTraitHealth(double now)
        {
            if (traits == null || !EligibleForSupport) return;
            bool low = health <= Maximum * ApprovedCommonTraits.Value(CommonTrait.Escape, 0) / 100d;
            if (traits.ObserveLowHealth(low, !ActionBlocked && navigation.CanRestoreStamina, now))
                navigation.RestoreStamina(navigation.StaminaCapacity * ApprovedCommonTraits.Value(CommonTrait.Escape, 1) / 100);
        }
    }
}
