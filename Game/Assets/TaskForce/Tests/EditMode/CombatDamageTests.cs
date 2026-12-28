using NUnit.Framework;

namespace TaskForce.Rts.Tests
{
    public sealed class CombatDamageTests
    {
        [Test]
        public void MissNormalAndCriticalUseIndependentRollsAndExclusiveDefense()
        {
            var attack = new AttackProfile(100, 101, .85, .10, 2);
            Assert.That(CombatDamage.Attack(attack, .85, .5, 0, 1, 50, .2, 0, 300).Hit, Is.False);

            var normal = CombatDamage.Attack(attack, .8, .5, .10, 1, 50, .2, 0, 300);
            Assert.That(normal.Critical, Is.False);
            Assert.That(normal.HealthLoss, Is.EqualTo(50.5));

            var critical = CombatDamage.Attack(attack, .8, .5, .09, 1, 50, .2, 0, 300);
            Assert.That(critical.Critical, Is.True);
            Assert.That(critical.HealthLoss, Is.EqualTo(160.8).Within(.00001));
            Assert.That(CombatDamage.Attack(new AttackProfile(0, 0, 9, 9), 1, 0, 1,
                0, 999, 1, 0, 300).HealthLoss, Is.EqualTo(1));
            Assert.That(CombatDamage.Attack(new AttackProfile(10, 10, -2), 0, 0, 0,
                1, 0, 0, 0, 300).Hit, Is.False);
        }

        [Test]
        public void ShieldStopsAttackOverflowWhileFixedAreaPassesItAndDirectHealthBypassesShield()
        {
            var normal = CombatDamage.Attack(new AttackProfile(300, 300), 0, 0, 0, 1, 0, 0, 50, 300);
            Assert.That(normal.ShieldLoss, Is.EqualTo(50));
            Assert.That(300 - normal.HealthLoss, Is.EqualTo(300));
            var critical = CombatDamage.Attack(new AttackProfile(150, 150, 1, 1), 0, 0, 0, 1, 0, 0, 50, 300);
            Assert.That(critical.Critical, Is.True);
            Assert.That(critical.HealthLoss, Is.Zero);
            var fixedArea = CombatDamage.Route(DamageKind.FixedArea, 300, 50, 300);
            Assert.That(fixedArea.ShieldLoss, Is.EqualTo(50));
            Assert.That(300 - fixedArea.HealthLoss, Is.EqualTo(50));
            Assert.That(CombatDamage.Route(DamageKind.FixedArea, 300, 50, 300, fixedAreaReduction: .25).HealthLoss, Is.EqualTo(175));
            var direct = CombatDamage.Route(DamageKind.DirectHealth, 12.5, 50, 300);
            Assert.That(direct.HealthLoss, Is.EqualTo(12.5));
            Assert.That(direct.ShieldLoss, Is.Zero);
        }

        [Test]
        public void ShieldRecoversImmediatelyWhilePositiveAndWaitsTwoSecondsAfterBreaking()
        {
            var shield = new CombatShield();
            shield.Reset(40);
            shield.Reduce(15, 9);
            shield.Recover(9.5, .5);
            Assert.That(shield.Current, Is.EqualTo(25.5));
            shield.Reduce(30, 10);
            shield.Recover(11.99, 1.99);
            Assert.That(shield.Current, Is.Zero);
            shield.Recover(12.25, .26);
            Assert.That(shield.Current, Is.EqualTo(.25));
            shield.Recover(100, 87.75);
            Assert.That(shield.Current, Is.EqualTo(40));
        }

        [Test]
        public void AffinitiesUseIndependentStableIdsBeforeCriticalAndDoNotReadGrade()
        {
            var defender = new CombatSettings.Stats
            {
                sizeTypeId = CombatTypeId.Large, defenseTypeId = CombatTypeId.HeavyArmor, monsterGrade = 4
            };
            var attacker = new CombatSettings.Stats();
            Assert.That(attacker.AffinityAgainst(defender), Is.EqualTo(1));
            attacker.sizeAffinities = new[] { new DamageAffinity { typeId = CombatTypeId.Large, multiplier = .7f } };
            attacker.defenseAffinities = new[] { new DamageAffinity { typeId = CombatTypeId.HeavyArmor, multiplier = 1.5f } };
            Assert.That(attacker.AffinityAgainst(defender), Is.EqualTo(1.05).Within(.00001));
            var hit = CombatDamage.Attack(new AttackProfile(100, 100, 1, 1), 0, 0, 0,
                attacker.AffinityAgainst(defender), 999, 0, 0, 300);
            Assert.That(hit.HealthLoss, Is.EqualTo(210).Within(.00001));
            defender.sizeTypeId = CombatTypeId.Small;
            Assert.That(attacker.AffinityAgainst(defender), Is.EqualTo(1.5));
        }
    }
}
