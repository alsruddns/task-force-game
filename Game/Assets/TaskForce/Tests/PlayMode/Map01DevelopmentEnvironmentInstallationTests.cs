using System.Collections;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace TaskForce.Rts.Tests
{
    public sealed class Map01DevelopmentEnvironmentInstallationTests
    {
        [UnityTest]
        public IEnumerator SortSupportSuppliesCoalescesStacksWithoutMovingOtherSlotsOrUsingItems()
        {
            yield return SceneManager.LoadSceneAsync("Map01");
            yield return null;
            var command = Object.FindFirstObjectByType<UnitCommand>();
            Object.Destroy(command.GetComponent<FormationPanel>());
            yield return null;

            var panel = command.OpenDevelopmentRoster();
            Assert.That(panel.Roster.Add(DevelopmentRoleCatalog.LogisticsRoleId), Is.EqualTo(FormationIssue.None));
            Assert.That(panel.TryStartTraining(), Is.True);
            var member = panel.Roster.Selected;
            var inventory = member.Inventory;
            var stamina = new ItemInstance(InventoryCatalog.FindPickup("stamina"));
            var frame = new ItemInstance(InventoryCatalog.FindPickup(EquipmentContent.LightFrameId));
            var energy = Enumerable.Range(0, 3)
                .Select(_ => new ItemInstance(InventoryCatalog.FindPickup("energy"))).ToArray();
            Assert.That(inventory.TryStore(stamina), Is.True);
            Assert.That(inventory.TryStore(frame), Is.True);
            foreach (var item in energy) Assert.That(inventory.TryStore(item), Is.True);
            Assert.That(inventory.MoveGeneral(2, 3, 1), Is.True);
            var fixedSlots = Enumerable.Range(UnitInventory.ReserveSlot, 3).Select(inventory.At).ToArray();

            member.ApplyWeatherExposure(0, member.Energy);
            Assert.That(command.UseDevelopmentItem(2), Is.EqualTo(SupplyActionResult.Treating));
            Assert.That(command.SortDevelopmentInventory(), Is.False);
            Assert.That(inventory.Quantity(2), Is.EqualTo(2));
            Assert.That(inventory.Quantity(3), Is.EqualTo(1));
            Assert.That(command.CancelDevelopmentItem(), Is.True);

            Assert.That(command.SortDevelopmentInventory(), Is.True);
            Assert.That(inventory.ItemsAt(0).Select(item => item.InstanceId),
                Is.EquivalentTo(energy.Select(item => item.InstanceId)));
            Assert.That(inventory.At(1), Is.SameAs(frame));
            Assert.That(inventory.At(2), Is.SameAs(stamina));
            Assert.That(inventory.Quantity(3), Is.Zero);
            Assert.That(Enumerable.Range(UnitInventory.ReserveSlot, 3).Select(inventory.At), Is.EqualTo(fixedSlots));
            Assert.That(energy.All(item => item.Owner == inventory), Is.True);
            Assert.That(command.DevelopmentDroppedGear, Is.Empty);
        }

        [UnityTest]
        public IEnumerator SplitConsumableDropPreservesIdsThroughResumeAndPickup()
        {
            yield return SceneManager.LoadSceneAsync("Map01");
            yield return null;
            var command = Object.FindFirstObjectByType<UnitCommand>();
            Object.Destroy(command.GetComponent<FormationPanel>());
            yield return null;

            var panel = command.OpenDevelopmentRoster();
            Assert.That(panel.Roster.Add(DevelopmentRoleCatalog.LogisticsRoleId), Is.EqualTo(FormationIssue.None));
            Assert.That(panel.TryStartTraining(), Is.True);
            var member = panel.Roster.Selected;
            var unit = command.DevelopmentTrainingUnits[0];
            Assert.That(Map01Probe.InstallationResumeFixture.WarpForPlacement(unit, Map01Probe.CampfirePad, Vector3.back), Is.True);

            var definition = InventoryCatalog.FindPickup("energy");
            var items = Enumerable.Range(0, 3).Select(_ => new ItemInstance(definition)).ToArray();
            foreach (var item in items) Assert.That(member.Inventory.TryStore(item), Is.True);
            var ids = items.Select(item => item.InstanceId).ToArray();

            Assert.That(command.DropDevelopmentItem(0, 4, ids[0]), Is.False);
            Assert.That(command.DropDevelopmentItem(0, 1, ids[1]), Is.False);
            member.ApplyWeatherExposure(0, member.Energy);
            Assert.That(command.UseDevelopmentItem(0), Is.EqualTo(SupplyActionResult.Treating));
            Assert.That(command.DropDevelopmentItem(0, 2, ids[0]), Is.False);
            Assert.That(command.CancelDevelopmentItem(), Is.True);
            Assert.That(member.Inventory.ItemsAt(0).Select(item => item.InstanceId), Is.EqualTo(ids));

            Assert.That(command.DropDevelopmentItem(0, 2, ids[0]), Is.True);
            Assert.That(member.Inventory.At(0).InstanceId, Is.EqualTo(ids[2]));
            var crate = command.DevelopmentDroppedGear.Single();
            Assert.That(crate.ItemCount, Is.EqualTo(2));
            Assert.That(panel.SaveSessionCheckpoint(), Is.True);
            Assert.That(panel.LoadSessionCheckpoint(), Is.True);
            Assert.That(command.DevelopmentDroppedGear.Single().EntityId, Is.EqualTo(crate.EntityId));
            Assert.That(command.TakeDevelopmentSupply(), Is.EqualTo(SupplyActionResult.Collected));
            Assert.That(command.DevelopmentDroppedGear, Is.Empty);
            Assert.That(command.DevelopmentSkillMember.Inventory.ItemsAt(0).Select(item => item.InstanceId), Is.EquivalentTo(ids));
        }

        [UnityTest]
        public IEnumerator MovingReservedKitBeforeSavingDoesNotInvalidateTheCheckpoint()
        {
            yield return SceneManager.LoadSceneAsync("Map01");
            yield return null;
            var command = Object.FindFirstObjectByType<UnitCommand>();
            Object.Destroy(command.GetComponent<FormationPanel>());
            yield return null;

            var panel = command.OpenDevelopmentRoster();
            Assert.That(panel.Roster.Add(DevelopmentRoleCatalog.LogisticsRoleId), Is.EqualTo(FormationIssue.None));
            Assert.That(panel.TryStartTraining(), Is.True);
            var member = panel.Roster.Selected;
            var unit = command.DevelopmentTrainingUnits[0];
            var kit = new ItemInstance(InventoryCatalog.FindPickup("rest-site"));
            Assert.That(member.Inventory.TryStore(kit), Is.True);
            var pad = Map01Probe.CampfirePad;
            Assert.That(Map01Probe.InstallationResumeFixture.WarpForPlacement(unit, pad, Vector3.back), Is.True);
            Assert.That(command.AimDevelopmentInstallation(0), Is.True);
            Assert.That(command.ConfirmDevelopmentInstallation(pad), Is.True);
            Assert.That(command.CaptureDevelopmentCheckpoint().InstallationOrders, Has.Length.EqualTo(1));

            Assert.That(member.Inventory.MoveGeneral(0, 1, 1), Is.True);
            Assert.That(panel.SaveSessionCheckpoint(), Is.True);
            Assert.That(panel.LoadSessionCheckpoint(), Is.True);
            Assert.That(command.CaptureDevelopmentCheckpoint().InstallationOrders, Is.Empty);
            Assert.That(command.DevelopmentSkillMember.Inventory.At(1).InstanceId, Is.EqualTo(kit.InstanceId));
        }

        [UnityTest]
        public IEnumerator EnvironmentKitsRestoreTheirVirtualResourcesAndLifetimes()
        {
            yield return SceneManager.LoadSceneAsync("Map01");
            yield return null;
            var command = Object.FindFirstObjectByType<UnitCommand>();
            var normal = command.GetComponent<FormationPanel>();
            if (normal != null) Object.Destroy(normal);
            yield return null;

            var panel = command.OpenDevelopmentRoster();
            Assert.That(panel.Roster.Add(DevelopmentRoleCatalog.LogisticsRoleId), Is.EqualTo(FormationIssue.None));
            Assert.That(panel.TryStartTraining(), Is.True);
            var member = panel.Roster.Selected;
            command.SelectDevelopmentMember(member.Member);
            var unit = command.DevelopmentTrainingUnits[0];
            FixWeather(WeatherKind.Clear);
            var pad = Map01Probe.CampfirePad;

            var lightKit = Add("placed-light");
            Aim(lightKit, pad);
            Advance(1);
            Assert.That(command.CancelDevelopmentInstallation(), Is.True);
            Assert.That(Find(lightKit), Is.GreaterThanOrEqualTo(0));
            Aim(lightKit, pad);
            Advance(2);
            var light = Site(InstallationKind.Light);
            Assert.That(Find(lightKit), Is.EqualTo(-1));
            Assert.That(light.MaximumHealth, Is.EqualTo(200));
            Assert.That(command.ToggleDevelopmentInstallationLight(light), Is.True);
            var lit = pad + Vector3.forward * 10;
            var unlit = pad + Vector3.back * 40;
            Assert.That(command.HasDevelopmentReveal(lit), Is.True);
            Assert.That(command.HasDevelopmentReveal(unlit), Is.False);

            var generatorPoint = pad + Vector3.forward * 6;
            Aim(Add("generator"), generatorPoint);
            Advance(3);
            var generator = Site(InstallationKind.Generator);
            Assert.That(generator.MaximumHealth, Is.EqualTo(400));
            Assert.That(generator.Energy, Is.EqualTo(100));
            Aim(Add("campfire"), pad + Vector3.forward * 12);
            Advance(2);
            var fire = Site(InstallationKind.Campfire);
            Assert.That(fire.MaximumHealth, Is.EqualTo(150));
            Assert.That(fire.ExpiresAt - panel.Roster.Clock, Is.EqualTo(180).Within(.001));
            Assert.That(fire.Recoverable, Is.False);

            WarpNear(generatorPoint);
            member.ApplyWeatherExposure(30, 100);
            FixWeather(WeatherKind.Snow);
            Assert.That(command.ToggleDevelopmentInstallationCharging(generator), Is.True);
            double beforeHealth = member.Health;
            double beforeEnergy = member.Energy;
            double beforeGenerator = generator.Energy;
            Advance(1);
            Assert.That(member.Health, Is.EqualTo(beforeHealth + 1.5).Within(.001));
            Assert.That(member.Energy, Is.EqualTo(beforeEnergy + 10.5).Within(.001));
            Assert.That(generator.Energy, Is.EqualTo(beforeGenerator + 1.5 - 10).Within(.001));

            var flare = Add("flare");
            Assert.That(command.AimDevelopmentInstallation(Find(flare)), Is.True);
            Assert.That(command.ConfirmDevelopmentInstallation(unlit + Vector3.back * 301), Is.False);
            Assert.That(command.ConfirmDevelopmentInstallation(unlit), Is.True);
            Assert.That(Find(flare), Is.EqualTo(-1));
            Assert.That(command.HasDevelopmentReveal(unlit), Is.True);
            var tool = Add("flare-tool");
            int toolCharges = tool.Charges;
            Assert.That(command.AimDevelopmentInstallation(Find(tool)), Is.True);
            Assert.That(command.ConfirmDevelopmentInstallation(unlit), Is.True);
            Assert.That(tool.Charges, Is.EqualTo(toolCharges - 1));
            Assert.That(command.DevelopmentReveals.Count, Is.EqualTo(2));

            var installedIds = command.DevelopmentInstallations.Select(site => site.EntityId).ToArray();
            var revealIds = command.DevelopmentReveals.Select(area => area.Id).ToArray();
            double fireRemaining = fire.ExpiresAt - panel.Roster.Clock;
            double lightEnergy = light.Energy;
            double generatorEnergy = generator.Energy;
            command.SetDevelopmentTrainingPaused(true);
            Assert.That(panel.SaveSessionCheckpoint(), Is.True);
            yield return null;
            Assert.That(fire.ExpiresAt - panel.Roster.Clock, Is.EqualTo(fireRemaining).Within(.001));
            Assert.That(panel.LoadSessionCheckpoint(), Is.True);
            Assert.That(command.DevelopmentTrainingPaused, Is.True);
            member = command.DevelopmentSkillMember;
            unit = command.DevelopmentTrainingUnits[0];
            generator = Site(InstallationKind.Generator);
            light = Site(InstallationKind.Light);
            fire = Site(InstallationKind.Campfire);
            Assert.That(command.DevelopmentInstallations.Select(site => site.EntityId), Is.EqualTo(installedIds));
            Assert.That(command.DevelopmentReveals.Select(area => area.Id), Is.EqualTo(revealIds));
            Assert.That(member.Inventory.At(Find(tool)).Charges, Is.EqualTo(toolCharges - 1));
            Assert.That(command.DevelopmentIsChargingAt(generator), Is.True);
            Assert.That(generator.Energy, Is.EqualTo(generatorEnergy));
            Assert.That(light.Energy, Is.EqualTo(lightEnergy));
            Assert.That(light.LightOn, Is.True);
            Assert.That(fire.ExpiresAt - panel.Roster.Clock, Is.EqualTo(fireRemaining).Within(.001));

            command.SetDevelopmentTrainingPaused(false);
            Assert.That(command.ToggleDevelopmentInstallationCharging(generator), Is.True);
            FixWeather(WeatherKind.Clear);
            beforeHealth = member.Health;
            Advance(1);
            Assert.That(member.Health, Is.EqualTo(beforeHealth + .5).Within(.001));
            Advance(fireRemaining - 1 + .01);
            Assert.That(command.DevelopmentInstallations.Any(site => site.Kind == InstallationKind.Campfire), Is.False);
            Assert.That(command.HasDevelopmentReveal(unlit), Is.False);
            Assert.That(command.HasDevelopmentReveal(lit), Is.True);
            Assert.That(command.ActiveEncounter, Is.Null);

            Object.Destroy(panel);
            yield return null;

            void Advance(double seconds)
            {
                panel.Roster.Advance(seconds);
                command.AdvanceDevelopmentInstallations();
            }

            ItemInstance Add(string id)
            {
                var item = new ItemInstance(InventoryCatalog.FindPickup(id));
                Assert.That(member.Inventory.TryStore(item), Is.True, id);
                return item;
            }

            int Find(ItemInstance item) => Enumerable.Range(0, member.Inventory.Capacity)
                .Where(slot => member.Inventory.At(slot)?.InstanceId == item.InstanceId).DefaultIfEmpty(-1).First();

            InstalledStructure Site(InstallationKind kind) =>
                command.DevelopmentInstallations.Single(site => site.Kind == kind);

            void WarpNear(Vector3 point) =>
                Assert.That(Map01Probe.InstallationResumeFixture.WarpForPlacement(unit, point, Vector3.back), Is.True);

            void Aim(ItemInstance item, Vector3 point)
            {
                WarpNear(point);
                Assert.That(command.AimDevelopmentInstallation(Find(item)), Is.True, item.Definition.Id);
                Assert.That(command.ConfirmDevelopmentInstallation(point), Is.True, item.Definition.Id);
            }

            void FixWeather(WeatherKind kind)
            {
                var weather = command.TrainingEnvironment.Weather.Snapshot;
                weather.options.fixedKind = kind;
                weather.options.fixedLevel = 0;
                Assert.That(command.TrainingEnvironment.Weather.TryRestore(weather), Is.True);
            }
        }
    }
}
