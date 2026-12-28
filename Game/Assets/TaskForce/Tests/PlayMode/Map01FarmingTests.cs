using System.Collections;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UI;

namespace TaskForce.Rts.Tests
{
    public sealed class Map01FarmingTests
    {
        [UnityTest]
        public IEnumerator Map01FixedAndGeneratedSuppliesUseRealNavigationAndPickupWithoutExpiry()
        {
            yield return SceneManager.LoadSceneAsync("Map01Floors");
            yield return null;
            GameObject.Find("Use default squad").GetComponent<Button>().onClick.Invoke();
            yield return null;
            var command = Object.FindFirstObjectByType<UnitCommand>();
            var selection = Object.FindFirstObjectByType<UnitSelection>();
            var encounter = command.ActiveEncounter;
            var farm = encounter.Farming;
            Assert.That(farm, Is.Not.Null);
            Assert.That(farm.Cycles, Is.EqualTo(1));
            Assert.That(farm.GuaranteedRolls, Is.EqualTo(100));
            Assert.That(farm.Spawned, Is.GreaterThan(0));
            Assert.That(farm.MissingDefinitions, Is.GreaterThan(0));
            Assert.That(encounter.SupplyCrates.Count - farm.Spawned, Is.EqualTo(7));
            var layout = Resources.FindObjectsOfTypeAll<Map01Layout>().First(item => item.name == "Map01Layout");
            var placement = new MapSupplyPlacement(layout);
            Vector3 fixedPoint = encounter.SupplyCrates[0].Position;
            Assert.That(placement.TryResolve(fixedPoint, 1, out _), Is.True);
            Assert.That(placement.TryResolve(fixedPoint, 2, out _), Is.False);
            Assert.That(placement.TryResolve(new Vector3(-1000, 0, 180), 1, out _), Is.False);
            Assert.That(placement.TryResolve(new Vector3(-1133, 0, -1079), 1, out _), Is.False);
            Assert.That(placement.TryResolve(new Vector3(1501, 0, 0), 1, out _), Is.False);

            var first = selection.Units[0];
            var pickup = encounter.SupplyCrates.Skip(7).First(crate => crate.Equipment == ItemDefinition.MagazineBox);
            Assert.That(first.Navigation.Agent.Warp(pickup.Position), Is.True);
            selection.SelectSingle(first, false);
            GameObject.Find("Take Treatment Button").GetComponent<Button>().onClick.Invoke();
            Assert.That(pickup.IsEmpty, Is.True);
            Assert.That(first.Inventory.At(0).BoxCount, Is.EqualTo(4));

            var untouched = encounter.SupplyCrates.Skip(7).First(crate => !crate.IsEmpty);
            float previous = Time.timeScale;
            try
            {
                Time.timeScale = 0;
                yield return new WaitForSecondsRealtime(.15f);
                Assert.That(farm.Cycles, Is.EqualTo(1));
            }
            finally { Time.timeScale = previous; }
            encounter.AdvanceFarm(209.99);
            Assert.That(farm.Cycles, Is.EqualTo(1));
            encounter.AdvanceFarm(210);
            Assert.That(farm.Cycles, Is.EqualTo(2));
            Assert.That(farm.GuaranteedRolls, Is.EqualTo(175));
            Assert.That(untouched.IsEmpty, Is.False);
            Assert.That(encounter.SupplyCrates, Contains.Item(untouched));
        }
    }
}
