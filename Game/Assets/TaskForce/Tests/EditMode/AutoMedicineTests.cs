using NUnit.Framework;

namespace TaskForce.Rts.Tests
{
    public sealed class AutoMedicineTests
    {
        [TestCase(25)]
        [TestCase(50)]
        [TestCase(75)]
        public void RecoveryThresholdsAreInclusiveAndRequireAnExplicitSelection(int exact)
        {
            var threshold = (RecoveryThreshold)exact;
            var options = new AutomaticRecoveryItems();
            Assert.That(options.Valid, Is.True);
            Assert.That(options.enabled, Is.EqualTo(RecoveryItem.None));
            Assert.That(AutomaticRecoveryItems.Reached(exact, 100, options.hp), Is.False);
            options.enabled = RecoveryItem.Hp;
            Assert.That(options.Valid, Is.False);
            options.SetThreshold(RecoveryItem.Hp, threshold);
            Assert.That(options.Valid, Is.True);
            Assert.That(AutomaticRecoveryItems.Reached(exact, 100, options.hp), Is.True);
            Assert.That(AutomaticRecoveryItems.Reached(exact + .01, 100, options.hp), Is.False);
            Assert.That(AutomaticRecoveryItems.Reached(0, 0, options.hp), Is.False);
            options.SetThreshold(RecoveryItem.Hp, RecoveryThreshold.Unset);
            Assert.That(options.enabled, Is.EqualTo(RecoveryItem.None));
        }

        [Test]
        public void FirstAidSortsByInjuryBeforeHealthRatio()
        {
            var critical = AutoMedicineRules.FirstAidPriority(true, true, 1);
            var injury = AutoMedicineRules.FirstAidPriority(false, true, .9);
            var lowHealth = AutoMedicineRules.FirstAidPriority(false, false, .2);
            var higherHealth = AutoMedicineRules.FirstAidPriority(false, false, .6);
            Assert.That(critical.CompareTo(injury), Is.LessThan(0));
            Assert.That(injury.CompareTo(lowHealth), Is.LessThan(0));
            Assert.That(lowHealth.CompareTo(higherHealth), Is.LessThan(0));
        }

        [Test]
        public void ReserveIsOptionalAndExplicitBoundaryProtectsResources()
        {
            Assert.That(AutoMedicineRules.CanSpend(MedicalReserve.Unset, 60, 240, 60), Is.True);
            Assert.That(AutoMedicineRules.CanSpend(MedicalReserve.Unset, 59, 240, 60), Is.False);
            Assert.That(AutoMedicineRules.CanSpend(MedicalReserve.Zero, 60, 240, 60), Is.False);
            Assert.That(AutoMedicineRules.CanSpend(MedicalReserve.Quarter, 120, 240, 60), Is.False);
            Assert.That(AutoMedicineRules.CanSpend(MedicalReserve.Quarter, 120.01, 240, 60), Is.True);
        }
    }
}
