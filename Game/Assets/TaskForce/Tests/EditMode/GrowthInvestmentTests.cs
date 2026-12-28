
using NUnit.Framework;

namespace TaskForce.Rts.Tests
{
    public sealed class GrowthInvestmentTests
    {
        [Test]
        public void InvestmentsRespectPerUnitBalancesCapsAndStaleRequests()
        {
            var unit = MatchCoreRules.NewProgression();
            var other = MatchCoreRules.NewProgression();
            Assert.That(unit.InvestAttribute(GrowthAttribute.Health, 0), Is.EqualTo(InvestmentResult.Applied));
            Assert.That(unit.InvestAttribute(GrowthAttribute.Health, 0), Is.EqualTo(InvestmentResult.StaleRank));
            Assert.That(unit.InvestAttribute(GrowthAttribute.Energy, 0), Is.EqualTo(InvestmentResult.InsufficientPoints));
            Assert.That(unit.InvestAttribute((GrowthAttribute)99, 0), Is.EqualTo(InvestmentResult.InvalidTarget));
            Assert.That(unit.InvestSkill(GrowthSkill.Training, 0), Is.EqualTo(InvestmentResult.Applied));
            Assert.That(unit.InvestSkill(GrowthSkill.Training, 0), Is.EqualTo(InvestmentResult.StaleRank));
            Assert.That(unit.InvestSkill(GrowthSkill.Q, 0), Is.EqualTo(InvestmentResult.InsufficientPoints));
            Assert.That(unit.AttributePoints, Is.Zero);
            Assert.That(unit.SkillPoints, Is.Zero);
            RaiseTo(unit, 5);
            for (int rank = 1; rank < 4; rank++)
            {
                Assert.That(unit.InvestAttribute(GrowthAttribute.Health, rank), Is.EqualTo(InvestmentResult.Applied));
                Assert.That(unit.InvestSkill(GrowthSkill.Training, rank), Is.EqualTo(InvestmentResult.Applied));
            }
            Assert.That(unit.InvestAttribute(GrowthAttribute.Health, 4), Is.EqualTo(InvestmentResult.MaximumRank));
            Assert.That(unit.InvestSkill(GrowthSkill.Training, 4), Is.EqualTo(InvestmentResult.MaximumRank));
            Assert.That(unit.AttributePoints, Is.EqualTo(1));
            Assert.That(unit.SkillPoints, Is.EqualTo(1));
            Assert.That(other.AttributeRank(GrowthAttribute.Health), Is.Zero);
            Assert.That(other.SkillRank(GrowthSkill.Training), Is.Zero);
        }

        [Test]
        public void UltimateRequiresEveryGateAndCanBeFundedAtMatchLevelCap()
        {
            var unit = MatchCoreRules.NewProgression();
            int[] gates = { 6, 11, 16, 20 };
            for (int rank = 0; rank < gates.Length; rank++)
            {
                RaiseTo(unit, gates[rank] - 1);
                long before = unit.SkillPoints;
                Assert.That(unit.InvestSkill(GrowthSkill.R, rank), Is.EqualTo(InvestmentResult.LevelLocked));
                Assert.That(unit.SkillPoints, Is.EqualTo(before));
                RaiseTo(unit, gates[rank]);
                Assert.That(unit.InvestSkill(GrowthSkill.R, rank), Is.EqualTo(InvestmentResult.Applied));
                Assert.That(unit.SkillRank(GrowthSkill.R), Is.EqualTo(rank + 1));
                Assert.That(unit.SkillPoints, Is.EqualTo(before));
            }
            Assert.That(unit.AtMaximumLevel, Is.True);
            Assert.That(unit.InvestSkill(GrowthSkill.R, 4), Is.EqualTo(InvestmentResult.MaximumRank));
        }

        [Test]
        public void DeferredAttributesUseGddValuesAtBaseAndCap()
        {
            Assert.That(GrowthInvestment.AccuracyAt(0), Is.EqualTo(.90d).Within(.0001f));
            Assert.That(GrowthInvestment.AccuracyAt(4), Is.EqualTo(1d).Within(.0001f));
            Assert.That(GrowthInvestment.CriticalChanceAt(0), Is.EqualTo(.05d).Within(.0001f));
            Assert.That(GrowthInvestment.CriticalChanceAt(4), Is.EqualTo(.25d).Within(.0001f));
            Assert.That(GrowthInvestment.CriticalDamageAt(0), Is.EqualTo(1.5d));
            Assert.That(GrowthInvestment.CriticalDamageAt(4), Is.EqualTo(2.5d));
            Assert.That(GrowthInvestment.CooldownReductionAt(4), Is.EqualTo(.20f).Within(.0001f));
        }

        [Test]
        public void InfectionChanceReductionUsesPercentagePointsAndClampsAtZero()
        {
            var settings = new InfectionSettings { hitChance = .2f };
            var infection = new InfectionState();
            Assert.That(infection.TryApply(settings, 1, .18, .025f), Is.False);
            Assert.That(infection.TryApply(settings, 1, .17, .025f), Is.True);
            infection.Clear();
            Assert.That(infection.TryApply(settings, 1, 0, .2f), Is.False);
        }

        private static void RaiseTo(UnitProgression unit, int level)
        {
            while (unit.Level < level) unit.AwardExperience(unit.NextLevelExperience);
        }
    }
}
