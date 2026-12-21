using System.Collections;
using System.Linq;
using NUnit.Framework;
using TaskForce.Rts;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UI;

namespace TaskForce.Tests.PlayMode
{
    public sealed class InfectionFlowTests
    {
        [UnityTest]
        public IEnumerator EnemyHitInfectsAndMedicineUsesOnlyTheMatchingItem()
        {
            yield return SceneManager.LoadSceneAsync("Phase1Rts");
            yield return null;
            GameObject.Find("Use default squad").GetComponent<Button>().onClick.Invoke();
            yield return null;
            var command = Object.FindFirstObjectByType<UnitCommand>();
            var encounter = command.ActiveEncounter;
            var selection = Object.FindFirstObjectByType<UnitSelection>();
            var soldier = selection.Units[0];
            var actor = soldier.GetComponent<Combatant>();
            var settings = encounter.InfectionSettings;
            foreach (var other in encounter.Actors)
                if (other.Enemy) other.SetOrder(Order.Stop);

            var cure = GameObject.Find("Use Infection Cure Button").GetComponent<Button>();
            var hud = GameObject.Find("Selected Infection Status").GetComponent<Text>();
            var take = GameObject.Find("Take Treatment Button").GetComponent<Button>();
            var treatment = GameObject.Find("Use Treatment Button").GetComponent<Button>();
            float chance = settings.hitChance;
            float duration = settings.durationSeconds;
            float period = settings.tickSeconds;
            try
            {
                var treatmentCrate = encounter.SupplyCrates.First(crate => !crate.ContainsInfectionCure);
                var cureCrate = encounter.SupplyCrates.Single(crate => crate.ContainsInfectionCure);
                selection.SelectSingle(soldier, false);
                Assert.That(soldier.Navigation.Agent.Warp(treatmentCrate.Position), Is.True);
                take.onClick.Invoke();
                Assert.That(soldier.Navigation.Agent.Warp(cureCrate.Position), Is.True);
                take.onClick.Invoke();
                Assert.That(soldier.Inventory.Count(command.InfectionCureId), Is.EqualTo(1));
                Assert.That(cure.interactable, Is.False);
                cure.onClick.Invoke();
                Assert.That(soldier.Inventory.Count(command.InfectionCureId), Is.EqualTo(1));

                settings.hitChance = 1;
                actor.Damage(1);
                actor.ReceiveEnemyHit(0);
                Assert.That(actor.IsInfected, Is.False);

                var enemy = encounter.Spawn(actor.transform.position + Vector3.right * 1.25f);
                enemy.SetOrder(Order.Hunt, actor);
                yield return null;
                yield return null;
                enemy.SetOrder(Order.Stop);
                Assert.That(actor.IsInfected, Is.True);
                Assert.That(actor.Health, Is.LessThan(actor.Maximum - 1));
                Assert.That(hud.text, Does.Contain("Active"));
                treatment.onClick.Invoke();
                Assert.That(actor.IsInfected, Is.True);
                Assert.That(soldier.Inventory.Count(command.TreatmentId), Is.Zero);
                Assert.That(cure.interactable, Is.True);
                cure.onClick.Invoke();
                Assert.That(actor.IsInfected, Is.False);
                Assert.That(hud.text, Does.Contain("None").And.Contain("Cure 0"));

                settings.hitChance = 0;
                actor.ReceiveEnemyHit(1);
                Assert.That(actor.IsInfected, Is.False);
                settings.hitChance = 1;
                settings.durationSeconds = .4f;
                settings.tickSeconds = .12f;
                actor.ReceiveEnemyHit(1);
                int beforeTick = actor.Health;
                yield return new WaitForSeconds(.18f);
                Assert.That(actor.Health, Is.LessThan(beforeTick));
                yield return new WaitForSeconds(.35f);
                Assert.That(actor.IsInfected, Is.False);
                Assert.That(hud.text, Does.Contain("None"));

                actor.ReceiveEnemyHit(1);
                Assert.That(actor.IsInfected, Is.True);
                actor.Damage(int.MaxValue);
                soldier.gameObject.SetActive(true);
                Assert.That(actor.IsInfected, Is.False);
            }
            finally
            {
                settings.hitChance = chance;
                settings.durationSeconds = duration;
                settings.tickSeconds = period;
            }
        }
    }
}
