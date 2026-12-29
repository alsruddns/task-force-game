using NUnit.Framework;

namespace TaskForce.Rts.Tests
{
    public sealed class ClassSkillDataTests
    {
        [Test]
        public void RifleAndScoutBonusesAndRadarRangeFollowAllFourRanks()
        {
            double[] sharedAccuracy = { 0, .05, .05, .10 };
            var shared = ClassSkills.Resolve(ClassSkills.Rifleman, GrowthSkill.Q);
            Assert.That(ClassSkills.Resolve(ClassSkills.Scout, GrowthSkill.Q), Is.SameAs(shared));
            Assert.That(ClassSkills.Resolve(ClassSkills.Radio, GrowthSkill.Q), Is.SameAs(shared));
            Assert.That(SkillCatalog.Find("scout-marksmanship"), Is.SameAs(shared));
            Assert.That(SkillCatalog.Find("radio-marksmanship"), Is.SameAs(shared));
            var sniperTraining = ClassSkills.Resolve(ClassSkills.Sniper, GrowthSkill.Q);
            Assert.That(sniperTraining.Id, Is.EqualTo("sniper-marksmanship"));
            Assert.That(sniperTraining.LabelKey, Is.EqualTo("SkillSniperTraining"));
            Assert.That(sniperTraining, Is.Not.SameAs(shared));
            for (int rank = 1; rank <= 4; rank++)
            {
                var rifle = ClassSkills.Marksmanship(ClassSkills.Rifleman, rank);
                var scout = ClassSkills.Marksmanship(ClassSkills.Scout, rank);
                Assert.That(rifle.Accuracy, Is.EqualTo(sharedAccuracy[rank - 1]));
                Assert.That(rifle.Critical, Is.EqualTo(.05 * rank).Within(.0001));
                Assert.That(GrowthInvestment.CriticalDamageAt(0) + rifle.CriticalDamage, Is.EqualTo(1.5 + 2 * rank));
                Assert.That(scout, Is.EqualTo(rifle));
                var sniper = ClassSkills.Marksmanship(ClassSkills.Sniper, rank);
                Assert.That(sniper.Accuracy, Is.EqualTo(.05 * rank).Within(.0001));
                Assert.That(sniper.Critical, Is.EqualTo(.05 * rank).Within(.0001));
                Assert.That(GrowthInvestment.CriticalDamageAt(0) + sniper.CriticalDamage, Is.EqualTo(1.5 + 3 * rank));
                Assert.That(ClassSkills.RadarRadius(rank), Is.EqualTo(200 + 50 * rank));
            }
        }

        [Test]
        public void BarricadeRanksUseApprovedBuildTimeCostCooldownAndHealth()
        {
            var progress = MatchCoreRules.NewProgression();
            progress.AwardExperience(100000);
            for (int i = 0; i < 4; i++)
            {
                Assert.That(progress.InvestSkill(GrowthSkill.Q, i), Is.EqualTo(InvestmentResult.Applied));
                Assert.That(ClassSkills.EngineerBarricade.TryRank(progress, out var rank), Is.True);
                Assert.That((rank.InstallationHealth, rank.Preparation, rank.Energy, rank.Cooldown, rank.Charges),
                    Is.EqualTo((500 + 250 * i, 1.5d, 40, 15d, 1)));
            }
        }

        [Test]
        public void ReconSkillRanksKeepPlacedRadarItemRadarAndLeapSeparate()
        {
            var progress = MatchCoreRules.NewProgression();
            Assert.That(ClassSkills.ReconLeap.TryRank(progress, out _), Is.False);
            Assert.That(progress.InvestSkill(GrowthSkill.R, 0), Is.EqualTo(InvestmentResult.LevelLocked));
            progress.AwardExperience(100000);
            double[] durations = { 120, 130, 150, 180 };
            for (int i = 0; i < 4; i++)
            {
                Assert.That(progress.InvestSkill(GrowthSkill.W, i), Is.EqualTo(InvestmentResult.Applied));
                Assert.That(progress.InvestSkill(GrowthSkill.R, i), Is.EqualTo(InvestmentResult.Applied));
                Assert.That(ClassSkills.ReconRadar.TryRank(progress, out var radar), Is.True);
                Assert.That(ClassSkills.ReconLeap.TryRank(progress, out var leap), Is.True);
                Assert.That((radar.AreaRadius, radar.Duration, radar.Energy, radar.Cooldown), Is.EqualTo((300f + 100 * i, durations[i], 30, 60d)));
                Assert.That((leap.Range, leap.Energy, leap.Cooldown), Is.EqualTo((50f + 10 * i, 40, 45d)));
                Assert.That(progress.InvestSkill(GrowthSkill.Training, i), Is.EqualTo(InvestmentResult.Applied));
                Assert.That(ClassSkills.ReconStealth.TryRank(progress, out _), Is.EqualTo(i >= 1));
                Assert.That(ClassSkills.ReconBinoculars.TryRank(progress, out _), Is.EqualTo(i >= 2));
            }
            Assert.That(ClassSkills.Resolve(ClassSkills.Scout, GrowthSkill.E), Is.SameAs(ClassSkills.ItemRadar));
            Assert.That(ClassSkills.HasEliteTraining(ClassSkills.Scout, 4), Is.True);
        }

        [Test]
        public void RevivalUsesOneWorldMeterAndTheApprovedUltimateRanks()
        {
            var progress = MatchCoreRules.NewProgression();
            var skill = ClassSkills.Resurrection;
            Assert.That(skill.TryRank(progress, out _), Is.False);
            Assert.That(progress.InvestSkill(GrowthSkill.R, 0), Is.EqualTo(InvestmentResult.LevelLocked));
            progress.AwardExperience(100000m);
            int[] hp = { 25, 40, 55, 70 };
            for (int rank = 0; rank < 4; rank++)
            {
                Assert.That(progress.InvestSkill(GrowthSkill.R, rank), Is.EqualTo(InvestmentResult.Applied));
                Assert.That(skill.TryRank(progress, out var data), Is.True);
                Assert.That(data.Range, Is.EqualTo(1));
                Assert.That(data.Energy, Is.EqualTo(80 + 10 * rank));
                Assert.That(data.Cooldown, Is.EqualTo(new[] { 180d, 160, 120, 90 }[rank]));
                Assert.That(data.Preparation, Is.EqualTo(new[] { 4d, 3, 2, 1.5 }[rank]));
                Assert.That(data.RevivalPercent, Is.EqualTo(hp[rank]));
            }
        }

        [TestCase(false, "Reveal radius 100m")]
        [TestCase(true, "공개 반경 100m")]
        public void BinocularTooltipUsesTheAuthoredValues(bool korean, string radiusText)
        {
            var skill = SkillCatalog.Resolve(ClassSkills.Sniper, GrowthSkill.E, true);
            Assert.That(skill.TryGetRank(2, out var rank), Is.True);
            string tooltip = UiText.Format("SkillBinocularsTooltip", korean, "Binoculars",
                rank.Range, rank.AreaRadius, rank.Duration, rank.Energy, rank.Cooldown);
            Assert.That(tooltip, Does.Contain(radiusText).And.Contain("600m").And.Contain("20"));
        }

        [Test]
        public void MedicEMovementRanksReuseRiflemanValuesWithSupportCostAndRange()
        {
            var medic = ClassSkills.Resolve(ClassSkills.Medic, GrowthSkill.E);
            var rifleman = ClassSkills.Resolve(ClassSkills.Rifleman, GrowthSkill.E);
            Assert.That(medic.Target, Is.EqualTo(SkillTargetKind.Support));
            for (int level = 1; level <= 4; level++)
            {
                Assert.That(medic.TryGetRank(level, out var support), Is.True);
                Assert.That(rifleman.TryGetRank(level, out var self), Is.True);
                Assert.That((support.Range, support.Energy, support.Cooldown, support.Duration),
                    Is.EqualTo((1f, 30, 45d, 7d)));
                Assert.That(support.MovementBonus, Is.EqualTo(.05f * level).Within(.0001));
                Assert.That(support.MovementBonus, Is.EqualTo(self.MovementBonus));
                Assert.That(support.Duration, Is.EqualTo(self.Duration));
            }
        }

        [Test]
        public void RankDataKeepsTreatmentAndStimulantSeparate()
        {
            var progress = MatchCoreRules.NewProgression();
            progress.AwardExperience(100000);
            for (int rank = 0; rank < 4; rank++)
            {
                Assert.That(progress.InvestSkill(GrowthSkill.Q, rank), Is.EqualTo(InvestmentResult.Applied));
                Assert.That(progress.InvestSkill(GrowthSkill.W, rank), Is.EqualTo(InvestmentResult.Applied));
                Assert.That(progress.InvestSkill(GrowthSkill.E, rank), Is.EqualTo(InvestmentResult.Applied));
                Assert.That(ClassSkills.FirstAid.TryRank(progress, out var firstAid), Is.True);
                Assert.That(ClassSkills.InfectionTreatment.TryRank(progress, out var infectionAid), Is.True);
                Assert.That(ClassSkills.Resolve(ClassSkills.Medic, GrowthSkill.E).TryRank(progress, out var stimulant), Is.True);
                Assert.That((firstAid.Healing, firstAid.Energy, firstAid.Cooldown), Is.EqualTo((150 + 50 * rank, 60 + 10 * rank, 20d)));
                Assert.That((infectionAid.Range, infectionAid.Healing, infectionAid.HealthRecovery, infectionAid.Duration,
                    infectionAid.Energy, infectionAid.Cooldown), Is.EqualTo((1f, 0, 2 + rank, 60d + 10 * rank, 60 + 10 * rank, 25d)));
                Assert.That((stimulant.Duration, stimulant.Energy, stimulant.Cooldown), Is.EqualTo((7d, 30, 45d)));
                Assert.That(ClassSkills.Resolve(ClassSkills.Rifleman, GrowthSkill.E).TryRank(progress, out var rifle), Is.True);
                Assert.That((rifle.Duration, rifle.Energy, rifle.Cooldown), Is.EqualTo((7d, 80 + 10 * rank, 45d)));
                Assert.That(stimulant.MovementBonus, Is.EqualTo(.05 * (rank + 1)).Within(.0001));
                Assert.That(stimulant.IntervalReduction, Is.EqualTo(new[] { .05, .075, .1, .15 }[rank]).Within(.0001));
            }
        }
    }
}
