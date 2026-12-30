using NUnit.Framework;
using UnityEngine;

namespace TaskForce.Rts.Tests
{
    public sealed class DevelopmentVitalsTests
    {
        [Test]
        public void SharedNoncombatPassivesDriveTrainingResourcesAndMovementWithoutRegisteringRoles()
        {
            var energy = new DevelopmentSupportState(MatchCoreRules.EnergySpecialistId);
            var mobility = new DevelopmentSupportState(MatchCoreRules.InfiltrationSpecialistId);
            var bio = new DevelopmentVitals(MatchCoreRules.BioEnhancedOperativeId);
            var baselineMovement = mobility.Move;
            var hpBonus = new[] { .5, .75, 1, 1.5 };
            var moveBonus = new[] { .05f, .10f, .15f, .20f };
            foreach (var progress in new[] { energy.Progression, mobility.Progression, bio.Progression })
                progress.AwardExperience(1000);

            for (int rank = 1; rank <= 4; rank++)
            {
                foreach (var progress in new[] { energy.Progression, mobility.Progression, bio.Progression })
                    Assert.That(progress.InvestSkill(GrowthSkill.Q, rank - 1), Is.EqualTo(InvestmentResult.Applied));
                energy.RestoreEnergy(-10);
                bio.RestoreHealth(-10);
                double mpBefore = energy.Energy;
                double hpBefore = bio.Health;
                Assert.That(energy.AdvanceTo(rank), Is.True);
                Assert.That(bio.AdvanceTo(rank), Is.True);
                Assert.That(energy.Energy - mpBefore, Is.EqualTo(.5 + .5 * rank));
                Assert.That(bio.Health - hpBefore, Is.EqualTo(.5 + hpBonus[rank - 1]));
                Assert.That(mobility.Move - baselineMovement, Is.EqualTo(moveBonus[rank - 1]).Within(.00001));
            }

            int oldCapacity = bio.MaximumEnergy;
            double oldEnergy = bio.Energy;
            Assert.That(bio.Progression.InvestSkill(GrowthSkill.Training, 0), Is.EqualTo(InvestmentResult.Applied));
            Assert.That(bio.Progression.InvestSkill(GrowthSkill.Training, 1), Is.EqualTo(InvestmentResult.Applied));
            Assert.That(bio.MaximumEnergy, Is.EqualTo(oldCapacity + 50));
            Assert.That(bio.Energy, Is.EqualTo(oldEnergy));
            Assert.That(bio.AdvanceTo(5), Is.True);
            Assert.That(bio.Energy, Is.EqualTo(oldEnergy + 1));

            Assert.That(MatchCoreRules.RolePassiveStats("medic", 4, 4), Is.EqualTo((0d, 0d, 0f, 0)));
            Assert.That(MatchCoreRules.HasRole(MatchCoreRules.EnergySpecialistId), Is.False);
            Assert.That(MatchCoreRules.HasRole(MatchCoreRules.InfiltrationSpecialistId), Is.False);
            Assert.That(MatchCoreRules.HasRole(MatchCoreRules.BioEnhancedOperativeId), Is.False);
            Assert.That(MatchCoreRules.RoleCount, Is.EqualTo(9));
        }

        [Test]
        public void BioRecoveryRestoreKeepsTheCastRateAndRejectsUnapprovedRates()
        {
            var state = new DevelopmentVitals("bio-enhanced-operative");
            Train(state, GrowthSkill.W, 1);
            state.ApplyDirectHealthLoss(325);
            Assert.That(state.TryUseW(0), Is.True);
            state.AdvanceTo(1);
            Train(state, GrowthSkill.Training, 3);

            string json = JsonUtility.ToJson(state.Capture());
            var saved = JsonUtility.FromJson<DevelopmentVitalsCheckpoint>(json);
            var restored = DevelopmentVitals.Restore(saved, 50);
            Assert.That(restored, Is.Not.Null);
            Assert.That(restored.WRemaining, Is.EqualTo(state.WRemaining));
            Assert.That(restored.TryUseW(50), Is.False);
            restored.AdvanceTo(52);
            Assert.That(restored.RecoveryActive, Is.False);
            Assert.That(restored.Health, Is.EqualTo(75 + 200 + 3 * MatchCoreRules.RecoveryPerSecond).Within(.0001));
            double endedHealth = restored.Health;
            restored.AdvanceTo(53);
            Assert.That(restored.Health, Is.EqualTo(endedHealth + MatchCoreRules.RecoveryPerSecond).Within(.0001));

            saved.recoveryRate = 100; // W2 has not been learned.
            Assert.That(DevelopmentVitals.Restore(saved, 50), Is.Null);
            saved.recoveryRate = 73;
            Assert.That(DevelopmentVitals.Restore(saved, 50), Is.Null);
            saved.recoveryRate = 0;
            Assert.That(DevelopmentVitals.Restore(saved, 50), Is.Null);
        }

        [Test]
        public void PyroShieldAndMovementExpireAtTheirRestoredDeadlines()
        {
            var state = new DevelopmentVitals("pyro-specialist");
            Train(state, GrowthSkill.W, 1);
            Train(state, GrowthSkill.E, 1);
            Train(state, GrowthSkill.Training, 3);

            Assert.That(state.TryUseW(0), Is.True);
            Assert.That(state.Shield, Is.EqualTo(500));
            Assert.That(state.Energy, Is.EqualTo(90));
            state.ApplyResolvedHealthLoss(100, 0);
            Assert.That(state.Health, Is.EqualTo(350));
            Assert.That(state.TryUseE(0), Is.True);
            Assert.That(state.Move, Is.EqualTo(3.05).Within(.0001));
            Assert.That(state.StaminaBonus, Is.EqualTo(20));

            state.AdvanceTo(2);
            var saved = JsonUtility.FromJson<DevelopmentVitalsCheckpoint>(JsonUtility.ToJson(state.Capture()));
            state = DevelopmentVitals.Restore(saved, 100);
            Assert.That(state, Is.Not.Null);
            Assert.That(state.TryUseW(100), Is.False);
            Assert.That(state.Shield, Is.EqualTo(400));
            state.AdvanceTo(105);
            Assert.That(state.Move, Is.EqualTo(3).Within(.0001));
            Assert.That(state.Shield, Is.EqualTo(400));
            state.AdvanceTo(106);
            Assert.That(state.Shield, Is.Zero);
        }

        [Test]
        public void PyroBurnCapsStacksRefreshesTheWholeTimerAndRestores()
        {
            var state = new DevelopmentVitals("pyro-specialist");
            Train(state, GrowthSkill.Q, 4);
            var burn = new DevelopmentBurn();
            Assert.That(state.ApplyBurnState(burn, 0), Is.True);
            Assert.That(burn.Read(0), Is.EqualTo((1, 40, 15d)));
            Train(state, GrowthSkill.Training, 4);
            for (int i = 1; i <= 10; i++) Assert.That(state.ApplyBurnState(burn, i), Is.True);
            Assert.That(burn.Read(10), Is.EqualTo((9, 360, 20d)));

            burn = DevelopmentBurn.Restore(JsonUtility.FromJson<DevelopmentBurnCheckpoint>(
                JsonUtility.ToJson(burn.Capture(15))), 100);
            Assert.That(burn, Is.Not.Null);
            Assert.That(burn.Read(100), Is.EqualTo((9, 360, 15d)));
            Assert.That(burn.Read(115).Stacks, Is.Zero);
        }

        [Test]
        public void BioPreservesRemainingRecoveryAndProtectionWithoutGrantingTrainingMp()
        {
            var state = new DevelopmentVitals("bio-enhanced-operative");
            Train(state, GrowthSkill.Q, 1);
            Train(state, GrowthSkill.W, 1);
            Train(state, GrowthSkill.E, 1);
            Train(state, GrowthSkill.R, 1);
            Train(state, GrowthSkill.Training, 4);
            Assert.That(state.MaximumEnergy, Is.EqualTo(300));
            Assert.That(state.Energy, Is.EqualTo(250));
            Assert.That(state.ImmuneToGameInfection, Is.True);
            Assert.That(state.ActionLockDuration(16), Is.EqualTo(8));
            Assert.That(state.UltimatePreview().Value.Cooldown, Is.EqualTo(75));

            state.ApplyResolvedHealthLoss(300, 0);
            Assert.That(state.TryUseW(0), Is.True);
            Assert.That(state.TryUseE(0), Is.True);
            Assert.That(state.Move, Is.EqualTo(1.55).Within(.0001));
            state.ApplyResolvedHealthLoss(20, 1);
            Assert.That(state.Health, Is.EqualTo(171).Within(.0001));
            Assert.That(state.Energy, Is.EqualTo(179.5).Within(.0001));

            var saved = JsonUtility.FromJson<DevelopmentVitalsCheckpoint>(JsonUtility.ToJson(state.Capture()));
            state = DevelopmentVitals.Restore(saved, 100);
            Assert.That(state, Is.Not.Null);
            Assert.That(state.TryUseW(100), Is.False);
            Assert.That(state.ProtectionActive, Is.True);
            state.AdvanceTo(102);
            Assert.That(state.Health, Is.EqualTo(333).Within(.0001));
            Assert.That(state.TryUseE(102), Is.True);
            Assert.That(state.Move, Is.EqualTo(3.1).Within(.0001));
            state.AdvanceTo(103);
            Assert.That(state.Health, Is.EqualTo(334).Within(.0001));
        }

        private static void Train(DevelopmentVitals state, GrowthSkill skill, int rank)
        {
            state.Progression.AwardExperience(100000);
            for (int i = 0; i < rank; i++)
                Assert.That(state.Progression.InvestSkill(skill, i), Is.EqualTo(InvestmentResult.Applied));
        }
    }
}
