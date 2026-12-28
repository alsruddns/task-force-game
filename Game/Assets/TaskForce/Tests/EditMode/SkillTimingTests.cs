using NUnit.Framework;
using UnityEngine;

namespace TaskForce.Rts.Tests
{
    public sealed class SkillTimingTests
    {
        [Test]
        public void ChargesRecoverSequentiallyWithFixedStartedInterval()
        {
            var state = new SkillRecharge();
            state.Update(10, 2, 8);
            Assert.That(state.Count, Is.EqualTo(2));
            state.Spend(10, 8);
            state.Spend(11, 8);
            state.Update(15, 3, 4);
            Assert.That(state.Count, Is.Zero);
            Assert.That(state.ReadyAt, Is.EqualTo(18));
            state.Update(18, 3, 4);
            Assert.That(state.Count, Is.EqualTo(1));
            Assert.That(state.ReadyAt, Is.EqualTo(22));
            state.Update(30, 3, 4);
            Assert.That(state.Count, Is.EqualTo(3));
            Assert.That(state.ReadyAt, Is.Zero);
        }

        [Test]
        public void VisualCueReachesGamePointBeforeOneEffect()
        {
            var timing = new SkillTiming(SkillDelivery.VisualTravel, new SkillRankData(0, 0, visualSpeed: 300), 10,
                Vector3.zero, Vector3.right * 600);
            int applied = 0;
            timing.Advance(11.99, () => applied++);
            Assert.That(applied, Is.Zero);
            Assert.That(timing.VisualPosition(11).x, Is.EqualTo(300));
            timing.Advance(12, () => applied++);
            timing.Advance(15, () => applied++);
            Assert.That(applied, Is.EqualTo(1));
        }

        [Test]
        public void DelayAndSustainedEffectsStopAtCancellationOrDuration()
        {
            var delayed = new SkillTiming(SkillDelivery.Delayed, new SkillRankData(0, 0, delay: 2), 10, default, default);
            int applied = 0;
            delayed.Advance(11, () => applied++);
            delayed.Cancel();
            delayed.Advance(12, () => applied++);
            Assert.That(applied, Is.Zero);
            var ticks = new SkillTiming(SkillDelivery.Sustained, new SkillRankData(0, 0, duration: 2, tick: .5), 10, default, default);
            ticks.Advance(11, () => applied++);
            ticks.Advance(11, () => applied++);
            Assert.That(applied, Is.EqualTo(2));
            ticks.Advance(20, () => applied++);
            Assert.That(applied, Is.EqualTo(4));
        }

        [Test]
        public void SelfAidOnlyOccupiesTheTrainingSlotForApprovedRoles()
        {
            Assert.That(SkillCatalog.Resolve("rifleman", GrowthSkill.Q, true), Is.SameAs(SkillCatalog.SelfAid));
            Assert.That(SkillCatalog.Resolve("medic", GrowthSkill.W, true), Is.SameAs(ClassSkills.GroupFirstAid));
            Assert.That(SkillCatalog.Resolve("medic", GrowthSkill.Q, false), Is.SameAs(ClassSkills.FirstAid));
            Assert.That(SkillCatalog.Resolve("unknown", GrowthSkill.Q, true), Is.Null);
        }
    }
}
