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
        public IEnumerator FixedLootFixtureUsesMapPlacementAndOrdinaryPickupWithoutActivatingTheSchedule()
        {
            yield return SceneManager.LoadSceneAsync("Map01Floors");
            yield return null;
            var layout = Resources.FindObjectsOfTypeAll<Map01Layout>().First(item => item.name == "Map01Layout");
            var positions = new MapSupplyPlacement(layout);
            var command = Object.FindFirstObjectByType<UnitCommand>();
            Assert.That(command.ActiveEncounter, Is.Null, "The fixed-bundle fixture must leave normal deployment untouched.");
            var reachable = layout.formationStart;
            var outside = new Vector3(layout.Bounds.xMax + 5, reachable.y, reachable.z);
            Assert.That(positions.TryResolve(reachable, 1, out _), Is.True);
            Assert.That(positions.TryResolve(outside, 1, out _), Is.False);

            var session = new ScheduledLootSession(new[] { new LootCandidate("fixture-recovery", LootGroup.Basic) },
                7, 5, 9135);
            var definition = ItemDefinition.ForSupply(new TreatmentDefinition { id = "fixture-recovery", healthRestored = 20 });
            var supply = new System.Collections.Generic.List<SupplyCrate>();
            AdvanceFixture(0);
            Assert.That(session.Tally(LootGroup.Basic).PlacementAttempts, Is.EqualTo(70));
            Assert.That(session.Tally(LootGroup.Basic).noPosition, Is.EqualTo(69));
            Assert.That(session.Tally(LootGroup.Special).PlacementAttempts, Is.Zero);
            var retained = supply.Single();
            AdvanceFixture(210);
            Assert.That(retained.IsEmpty, Is.False);
            Assert.That(supply.Count, Is.EqualTo(2));
            var bag = new UnitInventory(5);
            Assert.That(retained.Take(bag, alive: true, retained.Position), Is.EqualTo(SupplyActionResult.Collected));
            Assert.That(bag.At(0).Definition.Id, Is.EqualTo(definition.Id));
            Assert.That(session.Tally(LootGroup.Basic).succeeded, Is.EqualTo(2));

            void AdvanceFixture(double seconds)
            {
                bool placed = false;
                session.Advance(seconds, (_, _) =>
                {
                    var point = placed ? outside : reachable;
                    if (!positions.TryResolve(point, 1, out var position)) return FarmPlacement.NoPosition;
                    supply.Add(new SupplyCrate(position, new[] { new ItemInstance(definition) }, 3.5f));
                    placed = true;
                    return FarmPlacement.Spawned;
                });
            }
        }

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
            int fixedCount = command.EncyclopediaEquipment.Supplies.FixedPlacementCount;
            Assert.That(encounter.SupplyCrates.Count - farm.Spawned, Is.EqualTo(fixedCount));
            var layout = Resources.FindObjectsOfTypeAll<Map01Layout>().First(item => item.name == "Map01Layout");
            var placement = new MapSupplyPlacement(layout);
            Vector3 fixedPoint = encounter.SupplyCrates[0].Position;
            Assert.That(placement.TryResolve(fixedPoint, 1, out _), Is.True);
            Assert.That(placement.TryResolve(fixedPoint, 2, out _), Is.False);
            Assert.That(placement.TryResolve(new Vector3(-1000, 0, 180), 1, out _), Is.False);
            Assert.That(placement.TryResolve(new Vector3(-1133, 0, -1079), 1, out _), Is.False);
            Assert.That(placement.TryResolve(new Vector3(1501, 0, 0), 1, out _), Is.False);

            var first = selection.Units[0];
            var pickup = encounter.SupplyCrates.Skip(fixedCount).First(crate => crate.Equipment == ItemDefinition.MagazineBox);
            Assert.That(first.Navigation.Agent.Warp(pickup.Position), Is.True);
            selection.SelectSingle(first, false);
            GameObject.Find("Take Treatment Button").GetComponent<Button>().onClick.Invoke();
            Assert.That(pickup.IsEmpty, Is.True);
            Assert.That(first.Inventory.At(0).BoxCount, Is.EqualTo(4));

            var untouched = encounter.SupplyCrates.Skip(fixedCount).First(crate => !crate.IsEmpty);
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
