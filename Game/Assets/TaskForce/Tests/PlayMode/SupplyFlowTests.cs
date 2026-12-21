using System.Collections;
using NUnit.Framework;
using TaskForce.Rts;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UI;

namespace TaskForce.Tests.PlayMode
{
    public sealed class SupplyFlowTests
    {
        [UnityTest]
        public IEnumerator HudCollectsAndHealsOnlyTheSelectedMember()
        {
            yield return SceneManager.LoadSceneAsync("Phase1Rts");
            yield return null;
            GameObject.Find("Use default squad").GetComponent<Button>().onClick.Invoke();
            yield return null;
            var command = Object.FindFirstObjectByType<UnitCommand>();
            var selection = Object.FindFirstObjectByType<UnitSelection>();
            var encounter = command.ActiveEncounter;
            var first = selection.Units[0];
            var second = selection.Units[1];
            var firstActor = first.GetComponent<Combatant>();
            var secondActor = second.GetComponent<Combatant>();
            var crates = encounter.SupplyCrates;
            Assert.That(crates, Has.Count.EqualTo(2));
            string id = command.TreatmentId;
            var take = GameObject.Find("Take Treatment Button").GetComponent<Button>();
            var use = GameObject.Find("Use Treatment Button").GetComponent<Button>();
            var hud = GameObject.Find("Selected Treatment Status").GetComponent<Text>();

            Assert.That(first.Navigation.Agent.Warp(crates[0].Position), Is.True);
            selection.SelectSingle(first, false);
            selection.SelectSingle(second, true);
            take.onClick.Invoke();
            Assert.That(crates[0].IsEmpty, Is.False);

            selection.SelectSingle(first, false);
            take.onClick.Invoke();
            take.onClick.Invoke();
            Assert.That(crates[0].IsEmpty, Is.True);
            Assert.That(first.Inventory.Count(id), Is.EqualTo(1));
            Assert.That(second.Inventory.Count(id), Is.Zero);
            Assert.That(hud.text, Does.Contain("Treatment 1/5"));
            Assert.That(use.interactable, Is.False);
            use.onClick.Invoke();
            Assert.That(first.Inventory.Count(id), Is.EqualTo(1), "Full HP cannot consume treatment.");

            secondActor.Damage(12);
            Assert.That(first.Inventory.UseTreatment(secondActor, id), Is.EqualTo(SupplyActionResult.SelectOneLivingMember));
            selection.SelectSingle(second, false);
            use.onClick.Invoke();
            Assert.That(secondActor.Health, Is.EqualTo(secondActor.Maximum - 12));
            Assert.That(first.Inventory.Count(id), Is.EqualTo(1));

            selection.SelectSingle(first, false);
            firstActor.Damage(10);
            Assert.That(use.interactable, Is.True);
            use.onClick.Invoke();
            Assert.That(firstActor.Health, Is.EqualTo(firstActor.Maximum));
            Assert.That(secondActor.Health, Is.EqualTo(secondActor.Maximum - 12));
            Assert.That(first.Inventory.Count(id), Is.Zero);
            Assert.That(hud.text, Does.Contain("Treatment 0/5").And.Contain($"HP {firstActor.Maximum}/"));
            Assert.That(use.interactable, Is.False);

            Assert.That(first.Navigation.Agent.Warp(crates[1].Position), Is.True);
            take.onClick.Invoke();
            firstActor.Damage(int.MaxValue);
            Assert.That(first.Inventory.UseTreatment(firstActor, id), Is.EqualTo(SupplyActionResult.SelectOneLivingMember));
            Assert.That(first.Inventory.Count(id), Is.EqualTo(1));
            Assert.That(firstActor.Health, Is.Zero);
        }
    }
}
