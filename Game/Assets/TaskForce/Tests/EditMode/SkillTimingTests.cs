using NUnit.Framework;
using UnityEngine;

namespace TaskForce.Rts.Tests
{
    public sealed class SkillTimingTests
    {
        [Test]
        public void RestoredSustainedSkillDoesNotRepeatPastTicks()
        {
            var rank = new SkillRankData(5, 20, duration: 6, tick: 2);
            var live = new SkillTiming(SkillDelivery.Sustained, rank, 10, UnityEngine.Vector3.zero, UnityEngine.Vector3.one);
            int ticks = 0;
            live.Advance(13, () => ticks++);
            Assert.That(ticks, Is.EqualTo(1));

            var saved = new PendingSquadAction();
            live.Capture(saved, 13);
            var restored = SkillTiming.Restore(SkillDelivery.Sustained, rank, saved, 100);
            restored.Advance(100, () => ticks++);
            Assert.That(ticks, Is.EqualTo(1));
            restored.Advance(101, () => ticks++);
            restored.Advance(103, () => ticks++);
            restored.Advance(104, () => ticks++);
            Assert.That(ticks, Is.EqualTo(3));
            Assert.That(restored.Complete, Is.True);
        }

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

        [TestCase("rifleman")]
        [TestCase("medic")]
        [TestCase("scout")]
        [TestCase("radio-operator")]
        [TestCase("machine-gunner")]
        [TestCase("javelin")]
        [TestCase("engineer")]
        [TestCase("riot-control")]
        [TestCase("sniper")]
        public void SelfAidBindingAndApprovedBaseValuesRemainStable(string role)
        {
            var aid = SkillCatalog.Resolve(role, GrowthSkill.Q, auxiliary: true);
            Assert.That(aid, Is.SameAs(SkillCatalog.SelfAid));
            Assert.That(aid.Investment, Is.EqualTo(GrowthSkill.Training));
            Assert.That(aid.Target, Is.EqualTo(SkillTargetKind.Self));
            Assert.That(aid.TryGetRank(0, out _), Is.False);
            Assert.That(aid.TryGetRank(1, out var data), Is.True);
            Assert.That(data.Healing, Is.EqualTo(25));
            Assert.That(data.Energy, Is.EqualTo(20));
            Assert.That(data.Cooldown, Is.EqualTo(30));
            Assert.That(SkillCatalog.Resolve(role, GrowthSkill.Q, auxiliary: false), Is.Not.SameAs(aid));
        }

        [Test]
        public void SelfAidOnlyOccupiesTheTrainingSlotForApprovedRoles()
        {
            Assert.That(SkillCatalog.Resolve("rifleman", GrowthSkill.Q, true), Is.SameAs(SkillCatalog.SelfAid));
            Assert.That(SkillCatalog.Resolve("medic", GrowthSkill.W, true), Is.SameAs(SkillCatalog.Find("group-first-aid")));
            Assert.That(SkillCatalog.Resolve("medic", GrowthSkill.Q, false), Is.SameAs(ClassSkills.FirstAid));
            Assert.That(SkillCatalog.Resolve("unknown", GrowthSkill.Q, true), Is.Null);
        }
    }
}
