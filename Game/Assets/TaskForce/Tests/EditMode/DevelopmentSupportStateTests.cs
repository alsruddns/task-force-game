using NUnit.Framework;
using UnityEngine;

namespace TaskForce.Rts.Tests
{
    public sealed class DevelopmentSupportStateTests
    {
        [Test]
        public void MarksmanPersistsFocusAuraAndBinocularTimers()
        {
            var state = new DevelopmentSupportState("designated-marksman");
            Train(state, GrowthSkill.Q, 4);
            Train(state, GrowthSkill.E, 1);
            Train(state, GrowthSkill.R, 2);
            Train(state, GrowthSkill.Training, 4);
            var expected = ClassSkills.Marksmanship(ClassSkills.Rifleman, 4);
            Assert.That(state.StatSheet.Accuracy, Is.EqualTo(expected.Accuracy));
            Assert.That(state.StatSheet.CriticalDamage, Is.EqualTo(expected.CriticalDamage));
            Assert.That(state.TryFocus(0), Is.True);
            Assert.That(state.TryAura(0), Is.True);
            Assert.That(state.TryBinoculars(Vector3.zero, new Vector3(601, 0, 0), 0), Is.False);
            Assert.That(state.TryBinoculars(Vector3.zero, new Vector3(600, 0, 0), 0), Is.True);
            Assert.That(state.Energy, Is.EqualTo(80));
            Assert.That(state.StatSheet.Critical, Is.EqualTo(expected.Critical + .20).Within(.00001));
            Assert.That(state.AuraBonusAt(Vector3.zero, new Vector3(60, 0, 0)), Is.EqualTo(.15));
            Assert.That(state.AuraBonusAt(Vector3.zero, new Vector3(60.01f, 0, 0)), Is.Zero);

            state.AdvanceTo(2);
            state = RoundTrip(state);
            Assert.That(state.RangeBonus, Is.EqualTo(100));
            Assert.That(state.ActionRateBonus, Is.EqualTo(.10).Within(.00001));
            Assert.That(state.BinocularArea.Value.Radius, Is.EqualTo(100));
            Assert.That(state.TryFocus(100), Is.False);
            state.AdvanceTo(103);
            Assert.That(state.BinocularArea, Is.Null);
            state.AdvanceTo(113);
            Assert.That(state.RangeBonus, Is.EqualTo(50));
            Assert.That(state.ActionRateBonus, Is.Zero);
            Assert.That(state.AuraBonusAt(Vector3.zero, Vector3.zero), Is.Zero);
        }

        [Test]
        public void EnergyAndInfiltrationKeepGenericResourcesAndPreviewBoundaries()
        {
            var energy = new DevelopmentSupportState("advanced-weapons-specialist");
            Train(energy, GrowthSkill.Q, 1);
            Train(energy, GrowthSkill.W, 1);
            Train(energy, GrowthSkill.E, 1);
            Train(energy, GrowthSkill.Training, 4);
            Assert.That(energy.EnergyRecovery, Is.EqualTo(1));
            Assert.That(energy.ShieldCapacityBonus, Is.EqualTo(50));
            Assert.That(energy.TogglePreview().Value.Ratio, Is.EqualTo(.80));
            Assert.That(energy.SkillPreview(GrowthSkill.E).Value.Cooldown, Is.EqualTo(110));
            Assert.That(energy.Toggle(0), Is.True);
            energy.AdvanceTo(10);
            energy = RoundTrip(energy);
            Assert.That(energy.ToggleActive, Is.True);
            Assert.That(energy.Energy, Is.EqualTo(280));

            var infiltration = new DevelopmentSupportState("infiltration-specialist");
            Train(infiltration, GrowthSkill.Q, 4);
            Train(infiltration, GrowthSkill.E, 4);
            Train(infiltration, GrowthSkill.Training, 4);
            Assert.That(infiltration.Move, Is.EqualTo(3.5).Within(.00001));
            Assert.That(infiltration.SkillPreview(GrowthSkill.E).Value.Range, Is.EqualTo(300));
            Assert.That(infiltration.ProposedMovementTrainingRangeBonus, Is.EqualTo(50));
            Assert.That(infiltration.TryFallPreview(new GeneralJumpFallRules.FloorConnection(4, 1), out var fall), Is.True);
            Assert.That(fall, Is.EqualTo((100d, 30d)));
            Assert.That(infiltration.Toggle(0), Is.True);
            infiltration.AdvanceTo(10);
            infiltration = RoundTrip(infiltration);
            Assert.That(infiltration.Concealed, Is.True);
            Assert.That(infiltration.Energy, Is.EqualTo(245));
            infiltration.AdvanceTo(590);
            Assert.That(infiltration.Concealed, Is.False);
            Assert.That(infiltration.Energy, Is.Zero);
        }

        private static DevelopmentSupportState RoundTrip(DevelopmentSupportState state)
        {
            var json = JsonUtility.ToJson(state.Capture());
            var restored = DevelopmentSupportState.Restore(JsonUtility.FromJson<DevelopmentSupportCheckpoint>(json), 100);
            Assert.That(restored, Is.Not.Null);
            return restored;
        }

        private static void Train(DevelopmentSupportState state, GrowthSkill skill, int rank)
        {
            state.Progression.AwardExperience(100000);
            for (int i = 0; i < rank; i++)
                Assert.That(state.Progression.InvestSkill(skill, i), Is.EqualTo(InvestmentResult.Applied));
        }
    }
}
