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

        private bool AtEscapeHealthThreshold(double hitPoints) =>
            hitPoints <= Maximum * ApprovedCommonTraits.Value(CommonTrait.Escape, 0) / 100d;

        internal void ObserveTraitHealth(double now)
        {
            if (traits == null || !EligibleForSupport) return;
            if (traits.ObserveLowHealth(AtEscapeHealthThreshold(health), !ActionBlocked && navigation.CanRestoreStamina, now))
                navigation.RestoreStamina(navigation.StaminaCapacity * ApprovedCommonTraits.Value(CommonTrait.Escape, 1) / 100);
        }
    }
}
