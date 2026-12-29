using System.Linq;
using NUnit.Framework;

namespace TaskForce.Rts.Tests
{
    public sealed class TreeVariantRollTests
    {
        [TestCase(0f, false)]
        [TestCase(100f, true)]
        public void EndpointsAreExact(float percent, bool infected)
        {
            var random = new CheckpointRandom(17);
            for (int i = 0; i < 32; i++)
                Assert.That(Encounter.RollTreeVariant(random, percent),
                    Is.EqualTo(infected ? TreeVariant.Infected : TreeVariant.Normal));
        }

        [Test]
        public void ApprovedTenPercentUsesIndependentRolls()
        {
            const int seed = 123;
            var reference = new System.Random(seed);
            var actual = new CheckpointRandom(seed);
            var replay = new CheckpointRandom(seed);
            int infected = 0;

            for (int i = 0; i < 100; i++)
            {
                var variant = Encounter.RollTreeVariant(actual, 10);
                var expected = reference.NextDouble() < .10 ? TreeVariant.Infected : TreeVariant.Normal;
                Assert.That(variant, Is.EqualTo(expected), $"roll {i}");
                Assert.That(Encounter.RollTreeVariant(replay, 10), Is.EqualTo(variant), $"replay {i}");
                if (variant == TreeVariant.Infected) infected++;
            }

            Assert.That(infected, Is.GreaterThan(0).And.LessThan(100));
        }

        [Test]
        public void MixedSeedIsReproducible()
        {
            var first = Sequence(123);
            Assert.That(Sequence(123), Is.EqualTo(first));
            Assert.That(Sequence(456), Is.Not.EqualTo(first));
            Assert.That(first.Distinct().Count(), Is.EqualTo(2));

            static TreeVariant[] Sequence(int seed)
            {
                var random = new CheckpointRandom(seed);
                return Enumerable.Range(0, 24).Select(_ => Encounter.RollTreeVariant(random, 50)).ToArray();
            }
        }
    }
}
