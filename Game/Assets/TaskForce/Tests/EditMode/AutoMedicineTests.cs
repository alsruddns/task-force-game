using NUnit.Framework;

namespace TaskForce.Rts.Tests
{
    public sealed class AutoMedicineTests
    {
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
