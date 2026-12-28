using NUnit.Framework;

namespace TaskForce.Rts.Tests
{
    public sealed class InjuryRulesTests
    {
        [TestCase(1, .10)] [TestCase(2, .15)] [TestCase(3, .20)] [TestCase(4, .30)]
        public void GradeAndApBoundary(int grade, double threshold)
        {
            Assert.That(InjuryRules.Roll(grade, null, threshold, 0, 0), Is.Null);
            Assert.That(InjuryRules.Roll(grade, null, threshold - .001, 0, 0), Is.EqualTo(Injury.Infection));
            Assert.That(InjuryRules.Roll(grade, null, threshold - .024, 0, .025f), Is.Null);
            Assert.That(InjuryRules.Roll(grade, null, threshold - .026, 0, .025f), Is.EqualTo(Injury.Infection));
        }

        [TestCase(.1999, Injury.Infection)] [TestCase(.20, Injury.AdvancedInfection)]
        [TestCase(.30, Injury.Bleeding)] [TestCase(.50, Injury.AdvancedBleeding)]
        [TestCase(.60, Injury.ArmFracture)] [TestCase(.65, Injury.LegFracture)]
        [TestCase(.70, Injury.Concussion)] [TestCase(.85, Injury.Minor)]
        [TestCase(.97, Injury.Critical)] [TestCase(1, Injury.Critical)]
        public void WeightBoundaries(double roll, object expected)
        {
            Assert.That(InjuryRules.Roll(1, null, 0, roll, 0), Is.EqualTo(expected));
        }

        [Test]
        public void DefinitionMayOverrideChanceAndWeights()
        {
            var profile = new InjuryProfile { overrideChance = true, chance = 1, weights = new float[9] };
            profile.weights[(int)Injury.Concussion] = 4;
            profile.Validate();
            Assert.That(InjuryRules.Roll(1, profile, .99, 1, 0), Is.EqualTo(Injury.Concussion));
            Assert.That(InjuryRules.Roll(1, profile, .99, 1, .025f), Is.Null);
        }

        [Test]
        public void UpgradeAndIndependentDamageCatchUpWithoutRefreshingSameOrLowerTier()
        {
            var state = new InjuryState();
            state.Apply(Injury.Infection, 0);
            state.Apply(Injury.Bleeding, 0);
            Assert.That(state.Advance(3.4).Damage, Is.EqualTo(6));
            Assert.That(state.Apply(Injury.Infection, 4), Is.False);
            Assert.That(state.Remaining(Injury.Infection, 4), Is.EqualTo(56));
            Assert.That(state.Apply(Injury.AdvancedInfection, 4), Is.True);
            Assert.That(state.Apply(Injury.Infection, 5), Is.False);
            Assert.That(state.Has(Injury.Infection), Is.False);
            Assert.That(state.Has(Injury.Bleeding), Is.True);
            Assert.That(state.Advance(6.1).Damage, Is.EqualTo(5));
            Assert.That(state.Advance(60).Damage, Is.EqualTo(108));
            Assert.That(state.Has(Injury.Bleeding), Is.False);
        }

        [Test]
        public void TreatmentIsScopedAndCriticalNeverResetsAndExpiresAtExactBoundary()
        {
            var state = new InjuryState();
            state.Apply(Injury.AdvancedBleeding, 0);
            state.Apply(Injury.ArmFracture, 0);
            state.Apply(Injury.Infection, 0);
            state.Apply(Injury.Critical, 0);
            Assert.That(state.Apply(Injury.Critical, 60), Is.False);
            Assert.That(state.Treat(InjuryTreatment.SelfAid), Is.False);
            Assert.That(state.Treat(InjuryTreatment.FirstAidItem), Is.True);
            Assert.That(state.Has(Injury.ArmFracture), Is.False);
            Assert.That(state.Has(Injury.Infection), Is.True);
            Assert.That(state.Advance(179.99).ExpiredCritical, Is.False);
            Assert.That(state.Advance(180).ExpiredCritical, Is.True);
            state.Apply(Injury.AdvancedInfection, 181);
            state.Apply(Injury.Critical, 181);
            Assert.That(state.Treat(InjuryTreatment.MedicAid), Is.True);
            Assert.That(state.Has(Injury.AdvancedInfection), Is.True);
            Assert.That(state.Treat(InjuryTreatment.InfectionCure), Is.True);
            Assert.That(state.HasAny, Is.False);
        }
    }
}
