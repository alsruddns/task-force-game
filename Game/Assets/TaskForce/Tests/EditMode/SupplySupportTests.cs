using NUnit.Framework;
using UnityEngine;

namespace TaskForce.Rts.Tests
{
    public sealed class SupplySupportTests
    {
        [TestCase(1, 15)]
        [TestCase(2, 30)]
        [TestCase(3, 45)]
        [TestCase(4, 60)]
        public void GustOffsetIsReproducibleAndAlignedWithTheView(int level, int distance)
        {
            var weather = new WeatherCycle.WeatherEvent(WeatherKind.Gust, level, "", 100, 10, 1234);
            var point = new Vector3(20, 0, 100);
            var offset = Encounter.SupplyGustOffset(2026, weather, point, 0);
            Assert.That(offset.magnitude, Is.EqualTo(distance));
            Assert.That(offset.x == 0 || offset.z == 0, Is.True);
            Assert.That(Encounter.SupplyGustOffset(2026, weather, point, 0), Is.EqualTo(offset));
            var rotated = Encounter.SupplyGustOffset(2026, weather, point, 35);
            Assert.That(Vector3.Distance(rotated, Quaternion.Euler(0, 35, 0) * offset), Is.LessThan(.001f));
        }

        [Test]
        public void NoGustLeavesTheRequestedPositionAndTheSkillUsesApprovedTiming()
        {
            var weather = new WeatherCycle.WeatherEvent(WeatherKind.Snow, 4, "", 1, 1, 12);
            Assert.That(Encounter.SupplyGustOffset(27, weather, Vector3.one, 45), Is.EqualTo(Vector3.zero));
            var definition = SkillCatalog.Resolve(ClassSkills.Radio, GrowthSkill.E, auxiliary: true);
            Assert.That(definition.TryGetRank(3, out _), Is.False);
            Assert.That(definition.TryGetRank(4, out var skill), Is.True);
            Assert.That(skill.Energy, Is.EqualTo(50));
            Assert.That(skill.Cooldown, Is.EqualTo(120));
            Assert.That(skill.Preparation, Is.EqualTo(5));
        }
    }
}
