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
        public void UpgradeAndIndependentDamageCatchUpWithoutRefreshingHigherTierFromLowerTier()
        {
            var state = new InjuryState();
            state.Apply(Injury.Infection, 0);
            state.Apply(Injury.Bleeding, 0);
            Assert.That(state.Advance(3.4).Damage, Is.EqualTo(6));
            Assert.That(state.Apply(Injury.Infection, 4), Is.True);
            Assert.That(state.Remaining(Injury.Infection, 4), Is.EqualTo(60));
            Assert.That(state.Apply(Injury.AdvancedInfection, 4), Is.True);
            Assert.That(state.Apply(Injury.Infection, 5), Is.False);
            Assert.That(state.Remaining(Injury.AdvancedInfection, 5), Is.EqualTo(599));
            Assert.That(state.Has(Injury.Infection), Is.False);
            Assert.That(state.Has(Injury.Bleeding), Is.True);
            Assert.That(state.Advance(6.1).Damage, Is.EqualTo(5));
            Assert.That(state.Advance(60).Damage, Is.EqualTo(108));
            Assert.That(state.Has(Injury.Bleeding), Is.False);
        }

        [TestCase(Injury.Infection, 60)]
        [TestCase(Injury.AdvancedInfection, 600)]
        [TestCase(Injury.Bleeding, 60)]
        [TestCase(Injury.AdvancedBleeding, 300)]
        [TestCase(Injury.ArmFracture, 120)]
        [TestCase(Injury.LegFracture, 120)]
        [TestCase(Injury.Concussion, 60)]
        [TestCase(Injury.Minor, 40)]
        public void SameInjuryRefreshesExpiryWithoutAddingEffectsOrResettingTicks(object kind, int duration)
        {
            var injury = (Injury)kind;
            var state = new InjuryState();
            Assert.That(state.Apply(injury, 0), Is.True);
            state.Advance(5.25);
            Assert.That(state.Apply(injury, 5.25), Is.True);
            Assert.That(state.Remaining(injury, 5.25), Is.EqualTo(duration));
            Assert.That(state.Advance(6).Damage, Is.EqualTo(InjuryRules.Ticks(injury) ? 1 : 0));
            state.Advance(duration);
            Assert.That(state.Has(injury), Is.True);
            Assert.That(state.Advance(duration + 5.25).Changed, Is.True);
            Assert.That(state.Has(injury), Is.False);
        }

        [Test]
        public void CreeperBleedingUsesApprovedSplitAndRejectsInvalidRolls()
        {
            int lower = 0, higher = 0;
            for (int ticket = 0; ticket < 100; ticket++)
            {
                var injury = InjuryRules.RollCreeperBleeding(ticket / 100d);
                if (injury == Injury.Bleeding) lower++;
                if (injury == Injury.AdvancedBleeding) higher++;
            }
            Assert.That((lower, higher), Is.EqualTo((70, 30)));
            Assert.That(InjuryRules.RollCreeperBleeding(.6999), Is.EqualTo(Injury.Bleeding));
            Assert.That(InjuryRules.RollCreeperBleeding(.70), Is.EqualTo(Injury.AdvancedBleeding));
            Assert.That(InjuryRules.RollCreeperBleeding(1), Is.EqualTo(Injury.AdvancedBleeding));
            foreach (double invalid in new[] { -.001, 1.001, double.NaN, double.PositiveInfinity })
                Assert.That(InjuryRules.RollCreeperBleeding(invalid), Is.Null);
        }

        [Test]
        public void CreeperBleedingUsesSharedPriorityAndExpiresAfterRestore()
        {
            var state = new InjuryState();
            var lower = InjuryRules.RollCreeperBleeding(.69).Value;
            var higher = InjuryRules.RollCreeperBleeding(.70).Value;
            Assert.That(state.Apply(lower, 0), Is.True);
            Assert.That(state.Apply(lower, 5), Is.True);
            Assert.That(state.ActiveCount, Is.EqualTo(1));
            Assert.That(state.Remaining(lower, 5), Is.EqualTo(60));
            Assert.That(state.Apply(higher, 10), Is.True);
            Assert.That(state.Apply(lower, 20), Is.False);

            var restored = InjuryState.FromCheckpoint(state.CaptureInjuries(20), 100);
            Assert.That(restored.ActiveCount, Is.EqualTo(1));
            Assert.That(restored.Remaining(higher, 100), Is.EqualTo(290));
            Assert.That(restored.Treat(InjuryTreatment.SelfAid), Is.False);
            Assert.That(restored.Advance(389.99).Changed, Is.False);
            Assert.That(restored.Advance(390).Changed, Is.True);
            Assert.That(restored.HasAny, Is.False);
        }

        [Test]
        public void LowerBleedingDoesNotExtendAdvancedBleeding()
        {
            var state = new InjuryState();
            state.Apply(Injury.Bleeding, 0);
            state.Apply(Injury.AdvancedBleeding, 10);
            Assert.That(state.Has(Injury.Bleeding), Is.False);
            Assert.That(state.Apply(Injury.Bleeding, 20), Is.False);
            Assert.That(state.Remaining(Injury.AdvancedBleeding, 20), Is.EqualTo(290));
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
            Assert.That(state.Remaining(Injury.Critical, 60), Is.EqualTo(120));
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
