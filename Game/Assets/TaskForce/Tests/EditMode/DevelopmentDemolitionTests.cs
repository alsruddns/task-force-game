using NUnit.Framework;
using UnityEngine;

namespace TaskForce.Rts.Tests
{
    public sealed class DevelopmentDemolitionTests
    {
        [Test]
        public void GrowthAndSelfAidRestoreWhileEffectDefinitionsRemainReadOnly()
        {
            var state = new DevelopmentDemolition();
            Assert.That((state.MaximumHealth, state.MaximumEnergy, state.Move), Is.EqualTo((300, 250, 3f)));
            state.Progression.AwardExperience(100000);
            for (int rank = 0; rank < 4; rank++)
            {
                Assert.That(state.InvestSkill(GrowthSkill.Training, rank, 0), Is.EqualTo(InvestmentResult.Applied));
                Assert.That(state.InvestSkill(GrowthSkill.Q, rank, 0), Is.EqualTo(InvestmentResult.Applied));
            }
            Assert.That(state.InvestSkill(GrowthSkill.W, 0, 0), Is.EqualTo(InvestmentResult.Applied));
            Assert.That(state.InvestSkill(GrowthSkill.E, 0, 0), Is.EqualTo(InvestmentResult.Applied));
            Assert.That(state.InvestSkill(GrowthSkill.R, 0, 0), Is.EqualTo(InvestmentResult.Applied));
            Assert.That(state.MaximumEnergy, Is.EqualTo(300));
            Assert.That(state.Energy, Is.EqualTo(250));
            Assert.That(state.EnergyRecovery, Is.EqualTo(1));
            Assert.That(state.InvestAttribute(GrowthAttribute.Energy, 0, 0), Is.EqualTo(InvestmentResult.Applied));
            Assert.That(state.MaximumEnergy, Is.EqualTo(325));
            Assert.That(state.Energy, Is.EqualTo(275));
            Assert.That(state.AreaEffectBonusPercent, Is.EqualTo(20));
            Assert.That(state.InstallationEffectBonus, Is.EqualTo(500));
            var w = state.Preview(GrowthSkill.W).Value;
            Assert.That((w.Rank.Energy, w.Rank.Cooldown, w.Rank.Charges, w.InitialCharges), Is.EqualTo((40, 45d, 2, 2)));
            Assert.That(w.Type, Is.EqualTo(GameDamageType.Explosive));
            Assert.That(state.Preview(GrowthSkill.E).Value.Rank.AreaHealthLoss, Is.EqualTo(1500));
            Assert.That(state.Preview(GrowthSkill.R).Value.Rank.AreaRadius, Is.EqualTo(70));
            Assert.That(DevelopmentDemolition.RecoveryPreview("engineer"), Is.EqualTo((true, false)));
            Assert.That(DevelopmentDemolition.RecoveryPreview("rifleman"), Is.EqualTo((false, false)));

            state.ApplyResolvedHealthLoss(180, 0);
            var aid = SkillCatalog.SelfAid;
            Assert.That(aid.TryRank(state.Progression, out var aidRank), Is.True);
            Assert.That(state.TrySelfAid(0), Is.True);
            Assert.That(state.Health, Is.EqualTo(System.Math.Min(300, 120 + aidRank.Healing)));
            Assert.That(state.Energy, Is.EqualTo(275 - aidRank.Energy));
            state.AdvanceTo(2);

            var saved = JsonUtility.FromJson<DevelopmentDemolitionCheckpoint>(JsonUtility.ToJson(state.Capture()));
            var restored = DevelopmentDemolition.Restore(saved, 100);
            Assert.That(restored, Is.Not.Null);
            Assert.That(restored.Progression.SkillPoints, Is.EqualTo(state.Progression.SkillPoints));
            Assert.That(restored.Progression.AttributePoints, Is.EqualTo(state.Progression.AttributePoints));
            Assert.That(restored.Energy, Is.EqualTo(state.Energy));
            Assert.That(restored.Health, Is.EqualTo(state.Health));
            Assert.That(restored.TrySelfAid(100), Is.False);
            Assert.That(restored.Energy, Is.EqualTo(state.Energy));
        }
    }
}
