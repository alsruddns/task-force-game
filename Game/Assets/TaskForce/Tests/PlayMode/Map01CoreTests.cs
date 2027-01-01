using System.Collections;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UI;

namespace TaskForce.Rts.Tests
{
    public sealed class Map01CoreTests
    {
        [UnityTest]
        public IEnumerator MapDeploysGddStatsAndKeepsCombatRewardsPerEnemyLife()
        {
            yield return SceneManager.LoadSceneAsync("Map01Floors");
            yield return null;
            var command = Object.FindFirstObjectByType<UnitCommand>();
            var selection = Object.FindFirstObjectByType<UnitSelection>();
            Assert.That(command.AcceptsWorldInput, Is.False);
            GameObject.Find("Team Name").GetComponent<InputField>().text = "Core";
            Button("Add Rifleman (3 max)").onClick.Invoke();
            Button("Add Medic (2 max)").onClick.Invoke();
            Button("Add Rifleman (3 max)").onClick.Invoke();
            Button("Add Rifleman (3 max)").onClick.Invoke();
            Button("Leader 1").onClick.Invoke();
            Button("Start combat").onClick.Invoke();
            yield return null;
            Assert.That(command.AcceptsWorldInput, Is.True);

            var rifle = selection.Units[0];
            var medic = selection.Units[1];
            var dead = selection.Units[2];
            var extracted = selection.Units[3];
            var actor = rifle.GetComponent<Combatant>();
            var medicActor = medic.GetComponent<Combatant>();
            Assert.That(actor.Maximum, Is.EqualTo(300));
            Assert.That(actor.MaximumEnergy, Is.EqualTo(200));
            Assert.That(medicActor.Maximum, Is.EqualTo(280));
            Assert.That(medicActor.MaximumEnergy, Is.EqualTo(250));
            Assert.That(medic.Navigation.Agent.speed, Is.EqualTo(30));
            actor.Damage(2);
            Assert.That(actor.TrySpendEnergy(2), Is.True);
            actor.Recover(1);
            Assert.That(actor.CurrentHealth, Is.EqualTo(298.5).Within(.01));
            Assert.That(actor.Energy, Is.EqualTo(198.5).Within(.01));
            actor.Recover(100);
            Assert.That(actor.CurrentHealth, Is.EqualTo(300));
            Assert.That(actor.Energy, Is.EqualTo(200));
            dead.GetComponent<Combatant>().Damage(int.MaxValue);
            extracted.HasExtracted = true;

            var encounter = command.ActiveEncounter;
            Assert.That(encounter.VisionSettings.RangeAtFloor(1), Is.EqualTo(200));
            Assert.That(encounter.VisionSettings.RangeAtFloor(3), Is.EqualTo(300));
            Vector3 position = rifle.transform.position + Vector3.forward * 15;
            var enemy = encounter.Spawn(position);
            Assert.That(enemy, Is.Not.Null);
            enemy.Damage(int.MaxValue);
            enemy.Damage(int.MaxValue);
            Assert.That(rifle.Progression.Experience, Is.EqualTo(1.425m));
            Assert.That(medic.Progression.Experience, Is.EqualTo(1.425m));
            Assert.That(dead.Progression.Experience, Is.Zero);
            Assert.That(extracted.Progression.Experience, Is.Zero);

            medic.Progression.AwardExperience(100000m);
            decimal before = medic.Progression.PostCapExperience;
            var recycled = encounter.Spawn(position);
            Assert.That(recycled, Is.SameAs(enemy));
            recycled.Damage(int.MaxValue);
            Assert.That(rifle.Progression.Experience, Is.EqualTo(2.925m));
            Assert.That(medic.Progression.PostCapExperience, Is.EqualTo(before + 1.5m));
            selection.SelectSingle(rifle, false);
            Button("Unit Details Button").onClick.Invoke();
            Assert.That(GameObject.Find("Selected Unit Progression").GetComponent<Text>().text, Does.Contain("2.925"));
        }

        private static Button Button(string name) => GameObject.Find(name).GetComponent<Button>();
    }
}
