using NUnit.Framework;
using UnityEngine;

namespace TaskForce.Rts.Tests
{
    public sealed class LeaderAuraTests
    {
        [Test]
        public void ApprovedRolesHaveTheirOwnAuraAndRangeIsInclusive()
        {
            Assert.That(LeaderAura.ForRole("rifleman").BasicDamage, Is.EqualTo(.20f));
            Assert.That(LeaderAura.ForRole("medic").HealthRecovery, Is.EqualTo(1.5f));
            Assert.That(LeaderAura.ForRole("javelin").SkillDamage, Is.EqualTo(.20f));
            Assert.That(LeaderAura.ForRole("engineer").InstallationHealth, Is.EqualTo(.10));
            Assert.That(LeaderAura.ForRole("sniper").CriticalChance, Is.EqualTo(.05f));
            Assert.That(LeaderAura.ForRole("sniper").CriticalDamage, Is.EqualTo(.20f));
            Assert.That(LeaderAura.ForRole("scout").Sight, Is.EqualTo(50f));
            Assert.That(LeaderAura.ForRole("radio-operator").CooldownReduction, Is.EqualTo(.05f));
            Assert.That(LeaderAura.ForRole("machine-gunner").ReloadReduction, Is.EqualTo(.10f));
            Assert.That(LeaderAura.ForRole("riot-control").Defense, Is.EqualTo(5f));
            Assert.That(LeaderAura.ForRole("unknown").Role, Is.Null);
            Assert.That(LeaderAura.Covers(Vector3.zero, Vector3.right * 200), Is.True);
            Assert.That(LeaderAura.Covers(Vector3.zero, Vector3.right * 200.01f), Is.False);
        }
    }
}
