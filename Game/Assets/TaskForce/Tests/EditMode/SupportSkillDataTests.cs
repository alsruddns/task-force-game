using NUnit.Framework;

namespace TaskForce.Rts.Tests
{
    public sealed class SupportSkillDataTests
    {
        [TestCase(1, 500)]
        [TestCase(2, 600)]
        [TestCase(3, 700)]
        [TestCase(4, 800)]
        public void RadioSurveyUsesApprovedMapSupportRanks(int level, float radius)
        {
            var definition = SkillCatalog.Resolve(ClassSkills.Radio, GrowthSkill.E, auxiliary: false);
            Assert.That(definition, Is.SameAs(ClassSkills.RadioSurvey));
            Assert.That(definition.Target, Is.EqualTo(SkillTargetKind.MapPoint));
            Assert.That(definition.TryGetRank(level, out var rank), Is.True);
            Assert.That(rank.AreaRadius, Is.EqualTo(radius));
            Assert.That(rank.Energy, Is.EqualTo(40));
            Assert.That(rank.Duration, Is.EqualTo(30));
            Assert.That(rank.Cooldown, Is.EqualTo(60));
            Assert.That(Encounter.ValidRadioSurveyRadius(radius, level), Is.True);
            Assert.That(Encounter.ValidRadioSurveyRadius(radius, level - 1), Is.False);
        }

        [TestCase(ClassSkills.Rifleman, 3)]
        [TestCase(ClassSkills.Scout, 4)]
        [TestCase(ClassSkills.MachineGunner, 3)]
        [TestCase("javelin", 3)]
        [TestCase(ClassSkills.Riot, 3)]
        [TestCase(ClassSkills.Medic, 0)]
        [TestCase(ClassSkills.Radio, 0)]
        [TestCase(ClassSkills.Engineer, 0)]
        [TestCase("sniper", 0)]
        [TestCase("draft-role", 0)]
        public void EliteTrainingIsLimitedToApprovedRolesAndRanks(string role, int required)
        {
            Assert.That(ClassSkills.EliteTrainingRank(role), Is.EqualTo(required));
            for (int rank = 0; rank <= 4; rank++)
                Assert.That(ClassSkills.HasEliteTraining(role, rank), Is.EqualTo(required > 0 && rank >= required));
            Assert.That(ClassSkills.EliteStaminaBonus, Is.EqualTo(20));
            Assert.That(ClassSkills.EliteMoveBonus, Is.EqualTo(.1f));
        }

        [TestCase(ClassSkills.Medic, 100, .5)]
        [TestCase(ClassSkills.Radio, 0, .5)]
        [TestCase(ClassSkills.Rifleman, 0, 0)]
        public void EnergyTrainingStartsAtRankThreeAndDoesNotDoubleAtFour(string role, int capacity, double recovery)
        {
            for (int rank = 0; rank <= 4; rank++)
            {
                Assert.That(ClassSkills.TrainingEnergyCapacity(role, rank), Is.EqualTo(rank >= 3 ? capacity : 0));
                Assert.That(ClassSkills.RecoveryBonus(role, rank), Is.EqualTo(rank >= 3 ? recovery : 0));
            }
        }

        [Test]
        public void AuxiliarySlotsFollowTrainingAndShareTheFlareDefinition()
        {
            var progress = MatchCoreRules.NewProgression();
            var aid = SkillCatalog.Resolve(ClassSkills.Medic, GrowthSkill.W, true);
            var flare = SkillCatalog.Resolve(ClassSkills.Radio, GrowthSkill.W, true);
            Assert.That(SkillCatalog.Resolve(ClassSkills.Rifleman, GrowthSkill.W, true), Is.SameAs(flare));
            Assert.That(aid.TryRank(progress, out _), Is.False);
            Assert.That(flare.TryRank(progress, out _), Is.False);
            progress.AwardExperience(450);
            for (int rank = 0; rank < 4; rank++)
            {
                Assert.That(progress.InvestSkill(GrowthSkill.Training, rank), Is.EqualTo(InvestmentResult.Applied));
                Assert.That(flare.TryRank(progress, out _), Is.EqualTo(rank >= 1));
                Assert.That(aid.TryRank(progress, out _), Is.EqualTo(rank == 3));
            }

            Assert.That(aid.TryRank(progress, out var firstAid), Is.True);
            Assert.That((firstAid.Energy, firstAid.Cooldown, firstAid.Healing, firstAid.AreaRadius), Is.EqualTo((60, 90d, 40, 30f)));
            Assert.That(firstAid.Range, Is.Zero);
            Assert.That(flare.TryRank(progress, out var reveal), Is.True);
            Assert.That((reveal.Energy, reveal.Cooldown, reveal.Range, reveal.AreaRadius, reveal.Duration),
                Is.EqualTo((20, 40d, 300f, 300f, 20d)));
        }

        [Test]
        public void RadioSupportPlacementUsesAuthoredRangeDurationAndCooldownBonus()
        {
            var support = ClassSkills.RadioNetwork;
            Assert.That(support.Target, Is.EqualTo(SkillTargetKind.Placement));
            for (int tier = 1; tier <= 4; tier++)
            {
                Assert.That(support.TryGetRank(tier, out var data), Is.True);
                Assert.That((data.Range, data.AreaRadius, data.Duration, data.CooldownReduction, data.Energy, data.Cooldown),
                    Is.EqualTo((1f, 30f * (tier + 1), 20d + 10d * tier, .1f, 30, 60d)));
                Assert.That(data.Preparation, Is.EqualTo(1.5));
                Assert.That(data.InstallationHealth, Is.EqualTo(250));
            }
        }

        [Test]
        public void RadioTowerCheckpointAcceptsLegacyAndBoundsSavedHealth()
        {
            var row = new RadioNetworkCheckpoint { rank = 1, floor = 1, remaining = 30 };
            Assert.That(row.Valid, Is.True);
            row.maximumHealth = 250;
            Assert.That(row.Valid, Is.False);
            row.health = 175;
            Assert.That(row.Valid, Is.True);
            row.health = 251;
            Assert.That(row.Valid, Is.False);
        }

        [Test]
        public void RadioInvestmentsExposeApprovedPassivesAndRadiusCurve()
        {
            var progress = MatchCoreRules.NewProgression();
            progress.AwardExperience(100000);
            for (int rank = 1; rank <= 4; rank++)
            {
                Assert.That(progress.InvestSkill(GrowthSkill.W, rank - 1), Is.EqualTo(InvestmentResult.Applied));
                Assert.That(ClassSkills.RadioNetwork.TryRank(progress, out var data), Is.True);
                Assert.That(data.AreaRadius, Is.EqualTo(30 * (rank + 1)));
                Assert.That(data.CooldownReduction, Is.EqualTo(.1f));
                Assert.That(ClassSkills.RadioNetwork.Target, Is.EqualTo(SkillTargetKind.Placement));
                Assert.That((data.Energy, data.Cooldown, data.Duration, data.Range),
                    Is.EqualTo((30, 60d, 20d + 10d * rank, 1f)));
                var passive = ClassSkills.Marksmanship(ClassSkills.Radio, rank);
                Assert.That(passive.Accuracy, Is.EqualTo(new[] { 0d, .05, .05, .10 }[rank - 1]).Within(.0001));
                Assert.That(passive.Critical, Is.EqualTo(.05 * rank).Within(.0001));
                Assert.That(passive.CriticalDamage, Is.EqualTo(2 * rank));
            }
            Assert.That(ClassSkills.RecoveryBonus(ClassSkills.Radio, 2), Is.Zero);
            Assert.That(ClassSkills.RecoveryBonus(ClassSkills.Radio, 3), Is.EqualTo(.5));
        }
    }
}
