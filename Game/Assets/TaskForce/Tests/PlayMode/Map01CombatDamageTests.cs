using System.Collections;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UI;

namespace TaskForce.Rts.Tests
{
    public sealed class Map01CombatDamageTests
    {
        [UnityTest]
        public IEnumerator Map01ApAndShieldsAffectCombatAndHpChangesGateInfection()
        {
            yield return SceneManager.LoadSceneAsync("Map01Floors");
            yield return null;
            GameObject.Find("Use default squad").GetComponent<Button>().onClick.Invoke();
            yield return null;
            var selection = Object.FindFirstObjectByType<UnitSelection>();
            var command = Object.FindFirstObjectByType<UnitCommand>();
            Assert.That(command.AcceptsWorldInput, Is.True);
            var unit = selection.Units[0];
            var actor = unit.GetComponent<Combatant>();
            var other = selection.Units[1].GetComponent<Combatant>();
            var encounter = command.ActiveEncounter;
            Map01WeatherTests.SetWeather(encounter);
            encounter.WorldTime.TryRestore(new WorldTimeState(0));

            Assert.That(actor.Defense, Is.EqualTo(45));
            Assert.That(actor.Shield, Is.EqualTo(40));
            var lowChance = new InjuryProfile { overrideChance = true, chance = .025f };
            selection.SelectSingle(unit, false);
            unit.Progression.AwardExperience(700);
            Assert.That(command.InvestAttribute(unit, GrowthAttribute.Accuracy, 0), Is.EqualTo(InvestmentResult.Applied));
            Assert.That(command.InvestAttribute(unit, GrowthAttribute.CriticalChance, 0), Is.EqualTo(InvestmentResult.Applied));
            Assert.That(command.InvestAttribute(unit, GrowthAttribute.CriticalDamage, 0), Is.EqualTo(InvestmentResult.Applied));
            Assert.That(command.InvestAttribute(unit, GrowthAttribute.Defense, 0), Is.EqualTo(InvestmentResult.Applied));
            Assert.That(actor.Defense, Is.EqualTo(55));
            var enemy = encounter.Spawn(unit.transform.position + Vector3.forward * 15);
            Assert.That(enemy.SizeTypeId, Is.EqualTo(CombatTypeId.Medium));
            Assert.That(enemy.DefenseTypeId, Is.EqualTo(CombatTypeId.Standard));
            enemy.SetOrder(Order.Stop);
            var baseHit = enemy.ReceiveAttack(other.AttackProfile, 1, .91, 0, .075, 0);
            var profile = actor.AttackProfile;
            Assert.That(profile.Minimum, Is.EqualTo(90));
            // Use a controlled hit so the target survives for the real attack and XP path below.
            var upgraded = enemy.ReceiveAttack(new AttackProfile(12, 12, profile.Accuracy, profile.CriticalChance,
                profile.CriticalMultiplier), 1, .91, 0, .075, 0);
            Assert.That(baseHit.Hit, Is.False);
            Assert.That(upgraded.Critical, Is.True);
            Assert.That(upgraded.HealthLoss, Is.EqualTo(21));

            var incoming = new AttackProfile(100, 100);
            var throughShield = actor.ReceiveAttack(incoming, 1, 0, 0, 1, 0, true);
            Assert.That(throughShield.Amount, Is.EqualTo(45));
            Assert.That(throughShield.HealthLoss, Is.Zero);
            Assert.That(actor.IsInfected, Is.False);
            actor.ReceiveAttack(incoming, 1, 0, 0, 1, 0, true, injuryProfile: lowChance);
            Assert.That(actor.CurrentHealth, Is.EqualTo(255));
            Assert.That(actor.IsInfected, Is.False);
            actor.ReceiveAttack(incoming, 1, 0, 0, 1, 0, true,
                injuryProfile: new InjuryProfile { overrideChance = true, chance = 1 });
            Assert.That(actor.IsInfected, Is.True);

            double previousHp = other.CurrentHealth;
            other.ReceiveDirectHealthDamage(.75);
            Assert.That(other.CurrentHealth, Is.EqualTo(previousHp - .75));
            Assert.That(other.Shield, Is.EqualTo(40));
            Assert.That(other.IsInfected, Is.False);
            var area = other.ReceiveFixedAreaDamage(45.5);
            Assert.That(area.HealthLoss, Is.EqualTo(5.5));
            Assert.That(other.Shield, Is.Zero);

            yield return null;
            command.Issue(Order.Attack, enemy);
            Assert.That(actor.Target, Is.SameAs(enemy));
            float deadline = Time.time + 4;
            while (enemy.Alive && Time.time < deadline) yield return null;
            Assert.That(enemy.Alive, Is.False);
            Assert.That(unit.Progression.Experience, Is.EqualTo(.425m));
            enemy.Damage(int.MaxValue);
            Assert.That(unit.Progression.Experience, Is.EqualTo(.425m));
        }
    }
}
