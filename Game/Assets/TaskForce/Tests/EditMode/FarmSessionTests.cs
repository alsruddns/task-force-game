using System;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;

namespace TaskForce.Rts.Tests
{
    public sealed class FarmSessionTests
    {
        [Test]
        public void SeededRollsRepeatAndEveryRegionGetsFiveUnweightedConsumableDraws()
        {
            var first = Snapshot(3103);
            CollectionAssert.AreEqual(first, Snapshot(3103));
            CollectionAssert.AreNotEqual(first, Snapshot(3104));
            foreach (int second in new[] { 0, 210 })
            {
                var batch = first.Where(roll => roll.Seconds == second && roll.Group == "consumables").ToArray();
                Assert.That(batch.Length, Is.EqualTo(second == 0 ? 100 : 75));
                for (int region = 0; region < 7; region++)
                    Assert.That(batch.Count(roll => roll.Region == region), Is.EqualTo(5));
                Assert.That(batch.Count(roll => roll.Region < 0), Is.EqualTo(batch.Length - 35));
            }
        }

        [Test]
        public void ScheduledTimeSetsIndependentGroupsAndTierGates()
        {
            var policy = new FarmPolicy { intervalSeconds = 30 };
            policy.extraGroups[0].earlyChance = 0;
            policy.extraGroups[1].earlyChance = 100;
            policy.extraGroups[1].lateChance = 100;
            var rolls = new List<FarmSession.Roll>();
            var session = new FarmSession(policy, 7, 0);
            session.Advance(1800, Capture, (_, _) => FarmPlacement.Spawned);
            Assert.That(rolls.Count(r => r.Seconds == 0 && r.Group == "gear"), Is.EqualTo(10));
            Assert.That(rolls.Count(r => r.Seconds == 0 && r.Group == "parts"), Is.Zero);
            Assert.That(rolls.Count(r => r.Seconds == 1800 && r.Group == "parts"), Is.EqualTo(10));
            Assert.That(rolls.First(r => r.Seconds == 870).Level, Is.EqualTo(1));
            Assert.That(rolls.First(r => r.Seconds == 900).Level, Is.EqualTo(2));
            Assert.That(rolls.First(r => r.Seconds == 1770).Level, Is.EqualTo(2));
            Assert.That(rolls.First(r => r.Seconds == 1800).Level, Is.EqualTo(3));

            FarmSession.Candidate? Capture(FarmSession.Roll roll, int level, Random random)
            {
                rolls.Add(roll);
                return new FarmSession.Candidate(null, 1);
            }
        }

        [Test]
        public void TierAndGeneratorCapsCountSuccessfulMaterializationAcrossCycles()
        {
            var policy = new FarmPolicy { intervalSeconds = 10, levelTwoAt = 10, levelThreeAt = 20 };
            foreach (var group in policy.extraGroups) group.earlyChance = group.lateChance = 100;
            policy.extraGroups[2].entries = new[] { new FarmPolicy.Entry("generator", 100) };
            var session = new FarmSession(policy, 7, 73);
            int rejectedGenerators = 0;
            session.Advance(0, Resolve, (roll, selected) =>
            {
                if (roll.Category != "generator") return FarmPlacement.Spawned;
                rejectedGenerators++;
                return FarmPlacement.NoPosition;
            });
            Assert.That(rejectedGenerators, Is.EqualTo(10));
            Assert.That(session.GeneratorCount, Is.Zero);
            session.Advance(60, Resolve, (_, _) => FarmPlacement.Spawned);
            Assert.That(session.GeneratorCount, Is.EqualTo(2));
            Assert.That(session.LevelThreeCount, Is.EqualTo(2));
            Assert.That(session.Unplaced, Is.EqualTo(10));

            FarmSession.Candidate? Resolve(FarmSession.Roll roll, int tier, Random random) =>
                new FarmSession.Candidate(null, roll.Group is "gear" or "parts" ? tier : 1);
        }

        [Test]
        public void FixedGeneratorsShareTheMatchCapWithRandomPlacements()
        {
            var policy = new FarmPolicy();
            var group = policy.extraGroups[2];
            group.earlyChance = group.lateChance = 100;
            group.entries = new[] { new FarmPolicy.Entry("generator", 100) };
            var session = new FarmSession(policy, 7, 81, fixedGenerators: 1);
            int placed = 0;
            session.Advance(630, (_, _, _) => new FarmSession.Candidate(null, 1), (roll, _) =>
            {
                if (roll.Category == "generator") placed++;
                return FarmPlacement.Spawned;
            });
            Assert.That(placed, Is.EqualTo(1));
            Assert.That(session.GeneratorCount, Is.EqualTo(2));
        }

        [Test]
        public void DefaultPolicyKeepsApprovedVacanciesAndWeights()
        {
            var policy = new FarmPolicy();
            Assert.That(policy.ValidFor(7), Is.True);
            CollectionAssert.AreEqual(new[] { 22, 15, 15, 10, 4, 2, 6, 4, 2, 8, 3, 3, 3, 3 },
                policy.consumables.Select(entry => entry.weight).ToArray());
            CollectionAssert.AreEqual(new[] { 2, 1, 2, 2, 2, 1, 2, 2, 1, 2, 1, 1, 1, 2 },
                policy.consumables.Select(entry => entry.quantity).ToArray());
            var session = new FarmSession(policy, 7, 42);
            Assert.That(session.Advance(0, (_, _, _) => null, (_, _) => FarmPlacement.Spawned), Is.True);
            Assert.That(session.Spawned, Is.Zero);
            Assert.That(session.MissingDefinitions, Is.GreaterThanOrEqualTo(100));
            Assert.That(session.Advance(209.99, (_, _, _) => null, (_, _) => FarmPlacement.Spawned), Is.False);
            Assert.That(session.Advance(210, (_, _, _) => null, (_, _) => FarmPlacement.Spawned), Is.True);
            Assert.That(session.GuaranteedRolls, Is.EqualTo(175));
        }

        [Test]
        public void FixedSuppliesCanCarryQuantitiesButGearRemainsIndividuallyPlaced()
        {
            var supplies = new SupplySettings();
            var row = new SupplySettings.EquipmentPlacement { equipmentId = "aid", quantity = 2, floor = 3 };
            Assert.That(MapSupplyPlacement.CanConfigureFixedItem(supplies, row), Is.True);
            row.equipmentId = "armor.light";
            Assert.That(MapSupplyPlacement.CanConfigureFixedItem(supplies, row), Is.False);
            row.quantity = 1;
            Assert.That(MapSupplyPlacement.CanConfigureFixedItem(supplies, row), Is.True);
            row.equipmentId = "not-yet-defined";
            Assert.That(MapSupplyPlacement.CanConfigureFixedItem(supplies, row), Is.False);
        }

        private static FarmSession.Roll[] Snapshot(int seed)
        {
            var rolls = new List<FarmSession.Roll>();
            new FarmSession(new FarmPolicy(), 7, seed).Advance(210, (roll, _, _) =>
            {
                rolls.Add(roll);
                return null;
            }, (_, _) => FarmPlacement.Spawned);
            return rolls.ToArray();
        }
    }
}
