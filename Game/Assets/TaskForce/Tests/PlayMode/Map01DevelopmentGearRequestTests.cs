using System.Collections;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace TaskForce.Rts.Tests
{
    public sealed class Map01DevelopmentGearRequestTests
    {
        private sealed class GearDraw : System.Random
        {
            private readonly int tierRoll, itemRoll;

            internal GearDraw(int tierRoll, int itemRoll)
            {
                this.tierRoll = tierRoll;
                this.itemRoll = itemRoll;
            }

            public override int Next(int maxValue) => maxValue == 100 ? tierRoll : itemRoll;
        }

        [UnityTest]
        public IEnumerator ApprovedGearDrawUsesMapTiersAndRestoresItsGustAdjustedLanding()
        {
            Assert.That(DevelopmentSupplySchedule.RollGearRequest(DevelopmentGearGroup.Armor, 899.99, new GearDraw(99, 1)),
                Is.EqualTo("armor.light"));
            Assert.That(DevelopmentSupplySchedule.RollGearRequest(DevelopmentGearGroup.Armor, 900, new GearDraw(69, 1)),
                Is.EqualTo("armor.light"));
            Assert.That(DevelopmentSupplySchedule.RollGearRequest(DevelopmentGearGroup.Armor, 900, new GearDraw(70, 0)),
                Is.EqualTo("armor.reinforced"));
            Assert.That(DevelopmentSupplySchedule.RollGearRequest(DevelopmentGearGroup.Armor, 1799.99, new GearDraw(99, 0)),
                Is.EqualTo("armor.reinforced"));
            Assert.That(DevelopmentSupplySchedule.RollGearRequest(DevelopmentGearGroup.Armor, 1800, new GearDraw(69, 0)),
                Is.EqualTo("armor.reinforced"));
            Assert.That(DevelopmentSupplySchedule.RollGearRequest(DevelopmentGearGroup.Armor, 1800, new GearDraw(70, 0)),
                Is.EqualTo("armor.special-suit"));
            Assert.That(DevelopmentSupplySchedule.RollGearRequest(DevelopmentGearGroup.Armor, 1800, new GearDraw(70, 2)), Is.Null);
            Assert.That(DevelopmentSupplySchedule.RollGearRequest((DevelopmentGearGroup)99, 900, new GearDraw(70, 1)), Is.Null);
            Assert.That(DevelopmentSupplySchedule.RollGearRequest((DevelopmentGearGroup)99, 1800, new GearDraw(70, 0)), Is.Null);

            yield return SceneManager.LoadSceneAsync("Map01");
            yield return null;
            var command = Object.FindFirstObjectByType<UnitCommand>();
            var normal = command.GetComponent<FormationPanel>();
            if (normal != null) Object.Destroy(normal);
            yield return null;

            var panel = command.OpenDevelopmentRoster();
            Assert.That(panel.Roster.Add(DevelopmentRoleCatalog.LogisticsRoleId), Is.EqualTo(FormationIssue.None));
            var member = panel.Roster.Selected;
            member.Progression.AwardExperience(100000);
            Assert.That(member.Invest(GrowthSkill.R), Is.EqualTo(InvestmentResult.Applied));
            Assert.That(panel.TryStartTraining(), Is.True);
            command.SelectDevelopmentMember(member.Member);

            var environment = command.TrainingEnvironment;
            var weather = environment.Weather.Snapshot;
            weather.options.fixedKind = WeatherKind.Clear;
            Assert.That(environment.Weather.TryRestore(weather), Is.True);
            panel.Roster.Advance(1800.01 - environment.Elapsed);
            weather = environment.Weather.Snapshot;
            weather.options.fixedKind = WeatherKind.Gust;
            weather.options.fixedLevel = 2;
            Assert.That(environment.Weather.TryRestore(weather), Is.True);

            Assert.That(command.BeginDevelopmentSupply(GrowthSkill.R), Is.True);
            Assert.That(command.SelectDevelopmentGearRequestGroup(DevelopmentGearGroup.Armor), Is.True);
            Vector3 point = command.DevelopmentTrainingUnits[0].transform.position;
            Assert.That(command.ConfirmDevelopmentSupply(point + Vector3.forward * 301, new GearDraw(70, 0)), Is.False);
            bool accepted = false;
            for (int yaw = 0; yaw < 360 && !accepted; yaw += 90)
                accepted = command.ConfirmDevelopmentSupply(point, new GearDraw(70, 0), yaw);
            Assert.That(accepted, Is.True);
            var order = member.Logistics.Capture(member.Clock).Pending;
            Assert.That(order.Contents[0], Is.EqualTo(("armor.special-suit", 1)));
            Assert.That(order.Remaining, Is.EqualTo(5).Within(.001));
            Assert.That(Vector2.Distance(MapRoute.Flat(order.Landing), MapRoute.Flat(point)), Is.EqualTo(30).Within(.8));
            Assert.That(panel.SaveSessionCheckpoint(), Is.True);

            panel.Roster.Advance(5.01);
            command.AdvanceDevelopmentSupply();
            Assert.That(command.DevelopmentSupplies.Count, Is.EqualTo(1));
            Assert.That(panel.LoadSessionCheckpoint(), Is.True);
            member = command.DevelopmentSkillMember;
            var restored = member.Logistics.Capture(member.Clock).Pending;
            Assert.That(restored.Contents, Is.EqualTo(order.Contents));
            Assert.That(restored.Landing, Is.EqualTo(order.Landing));
            Assert.That(command.DevelopmentSupplies, Is.Empty);
            panel.Roster.Advance(5.01);
            command.AdvanceDevelopmentSupply();
            command.AdvanceDevelopmentSupply();
            Assert.That(command.DevelopmentSupplies.Count, Is.EqualTo(1));
            Assert.That(command.DevelopmentSupplies[0].Position, Is.EqualTo(order.Landing));
            Assert.That(member.Energy, Is.EqualTo(150));
        }

        private sealed class CatalogDraw : System.Random
        {
            private int ticket;
            public override int Next(int maxValue) => maxValue == 100 && ticket++ == 0 ? 90 : 0;
        }

        [UnityTest]
        public IEnumerator CatalogDeliveryPreservesInventoryOwnershipAndSkipsInactiveTransferRecipient()
        {
            yield return SceneManager.LoadSceneAsync("Map01");
            yield return null;
            var command = Object.FindFirstObjectByType<UnitCommand>();
            var normal = command.GetComponent<FormationPanel>();
            if (normal != null) Object.Destroy(normal);
            yield return null;
            var panel = command.OpenDevelopmentRoster();
            try
            {
                Assert.That(panel.Roster.Add(DevelopmentRoleCatalog.LogisticsRoleId), Is.EqualTo(FormationIssue.None));
                var supplier = panel.Roster.Selected;
                supplier.Progression.AwardExperience(100000);
                foreach (var slot in new[] { GrowthSkill.E, GrowthSkill.R, GrowthSkill.Training, GrowthSkill.Training })
                    Assert.That(supplier.Invest(slot), Is.EqualTo(InvestmentResult.Applied));
                Assert.That(panel.Roster.Add("bio-enhanced-operative"), Is.EqualTo(FormationIssue.None));
                var recipient = panel.Roster.Selected;
                Assert.That(panel.TryStartTraining(), Is.True);
                command.SelectDevelopmentMember(supplier.Member);
                var point = command.DevelopmentTrainingUnits[0].transform.position;
                command.DevelopmentTrainingUnits[1].transform.position = point + Vector3.right;

                Assert.That(DevelopmentRosterPanel.TrainingStarterLine(supplier, false), Does.Contain("Light rifle"));
                Assert.That(DevelopmentRosterPanel.TrainingStarterLine(recipient, false), Does.Contain("grenade launcher").IgnoreCase);
                for (int index = 0; index < 4; index++)
                    Assert.That(supplier.Inventory.TryStore(new ItemInstance(ItemDefinition.Magazine)), Is.True);
                Assert.That(recipient.MarkInactiveForPractice(), Is.True);
                Assert.That(supplier.Logistics.SetAutoTransfer(true, supplier.Clock), Is.True);
                panel.Roster.Advance(1);
                command.AdvanceDevelopmentSupply();
                Assert.That(supplier.Inventory.ReserveCount, Is.EqualTo(4));
                Assert.That(recipient.Inventory.ReserveCount, Is.Zero);
                Assert.That(recipient.ReviveTrainingMember(50), Is.True);
                panel.Roster.Advance(1);
                command.AdvanceDevelopmentSupply();
                Assert.That(supplier.Inventory.ReserveCount, Is.EqualTo(3));
                Assert.That(recipient.Inventory.ReserveCount, Is.EqualTo(1));

                var environment = command.TrainingEnvironment;
                var weather = environment.Weather.Snapshot;
                weather.options.fixedKind = WeatherKind.Clear;
                Assert.That(environment.Weather.TryRestore(weather), Is.True);
                panel.Roster.Advance(1800.01 - environment.Elapsed);

                for (int delivery = 0; delivery < 3; delivery++)
                {
                    Assert.That(command.BeginDevelopmentSupply(GrowthSkill.R), Is.True);
                    Assert.That(command.SelectDevelopmentGearRequestGroup(DevelopmentGearGroup.CatalogRecords), Is.True);
                    Assert.That(command.ConfirmDevelopmentSupply(point, new CatalogDraw()), Is.True);
                    var order = supplier.Logistics.Capture(supplier.Clock).Pending;
                    Assert.That(order.Contents[0].Id, Is.EqualTo(delivery < 2 ? "primary.aegis" : "primary.swift"));
                    if (delivery == 0)
                    {
                        Assert.That(panel.SaveSessionCheckpoint(), Is.True);
                        Assert.That(panel.LoadSessionCheckpoint(), Is.True);
                        supplier = command.DevelopmentSkillMember;
                    }
                    panel.Roster.Advance(5.01);
                    command.AdvanceDevelopmentSupply();
                    Assert.That(command.DevelopmentSupplies.Count, Is.EqualTo(delivery + 1));
                    if (delivery < 2) panel.Roster.Advance(300.01);
                }

                var record = command.DevelopmentSupplies[0].MarkerItem;
                Assert.That(record.Definition.Kind, Is.EqualTo(ItemKind.InventoryOnly));
                Assert.That(command.TakeDevelopmentSupply(), Is.EqualTo(SupplyActionResult.Collected));
                Assert.That(record.Owner, Is.SameAs(supplier.Inventory));
                Assert.That(supplier.Inventory.At(UnitInventory.PrimarySlot), Is.Null);
                Assert.That(panel.SaveSessionCheckpoint(), Is.True);
                Assert.That(panel.LoadSessionCheckpoint(), Is.True);
                supplier = command.DevelopmentSkillMember;
                Assert.That(supplier.Inventory.At(0)?.InstanceId, Is.EqualTo(record.InstanceId));
                Assert.That(command.DevelopmentSupplies.Count, Is.EqualTo(2));
                Assert.That(panel.Roster.SupplySchedule.GeneratedTierThree("primary.aegis"), Is.EqualTo(2));
                Assert.That(DevelopmentRosterPanel.TrainingStarterLine(supplier, false), Does.Contain("Light rifle"));

                environment = command.TrainingEnvironment;
                weather = environment.Weather.Snapshot;
                weather.options.fixedKind = WeatherKind.Gust;
                weather.options.fixedLevel = 2;
                Assert.That(environment.Weather.TryRestore(weather), Is.True);
                Assert.That(command.BeginDevelopmentSupply(GrowthSkill.E), Is.True);
                bool accepted = false;
                for (int yaw = 0; yaw < 360 && !accepted; yaw += 90)
                    accepted = command.ConfirmDevelopmentSupply(point, new GearDraw(95, 0), yaw);
                Assert.That(accepted, Is.True);
                var special = supplier.Logistics.Capture(supplier.Clock).Pending;
                Assert.That(special.Contents, Is.EqualTo(new[] { ("fuel", 1), ("fuel", 1) }));
                Assert.That(Vector2.Distance(MapRoute.Flat(special.Landing), MapRoute.Flat(point)), Is.EqualTo(30).Within(.8));
                Assert.That(command.ActiveEncounter, Is.Null);
            }
            finally
            {
                command.EndDevelopmentTraining();
                Object.Destroy(panel);
            }
        }

        [UnityTest]
        public IEnumerator ExplicitGearUsesTimeTierAndRestoresOneDelivery()
        {
            yield return SceneManager.LoadSceneAsync("Map01");
            yield return null;
            var command = Object.FindFirstObjectByType<UnitCommand>();
            var normal = command.GetComponent<FormationPanel>();
            if (normal != null) Object.Destroy(normal);
            yield return null;

            var panel = command.OpenDevelopmentRoster();
            Assert.That(panel.Roster.Add(DevelopmentRoleCatalog.LogisticsRoleId), Is.EqualTo(FormationIssue.None));
            var member = panel.Roster.Selected;
            member.Progression.AwardExperience(100000);
            foreach (int cooldown in new[] { 300, 280, 260, 240 })
            {
                Assert.That(member.Invest(GrowthSkill.R), Is.EqualTo(InvestmentResult.Applied));
                Assert.That(member.SkillPreview(GrowthSkill.R).Value.Cooldown, Is.EqualTo(cooldown));
            }
            for (int rank = 0; rank < 4; rank++)
                Assert.That(member.Invest(GrowthSkill.Training), Is.EqualTo(InvestmentResult.Applied));
            var skill = member.SkillPreview(GrowthSkill.R).Value;
            Assert.That(skill.Cooldown, Is.EqualTo(204).Within(.001));
            Assert.That(skill.Energy, Is.EqualTo(100));
            Assert.That(skill.Delay, Is.EqualTo(5));
            Assert.That(skill.Range, Is.EqualTo(300));

            Assert.That(panel.TryStartTraining(), Is.True);
            command.SelectDevelopmentMember(member.Member);
            var origin = command.DevelopmentTrainingUnits[0].transform.position;
            var environment = command.TrainingEnvironment;
            var clear = environment.Weather.Snapshot;
            clear.options.fixedKind = WeatherKind.Clear;
            clear.options.fixedLevel = 0;
            Assert.That(environment.Weather.TryRestore(clear), Is.True);

            Assert.That(command.ReadDevelopmentSkillInput(false, false, GrowthSkill.R), Is.True);
            Assert.That(command.DevelopmentGearRequestChoosing, Is.True);
            Assert.That(command.ConfirmDevelopmentSupply(origin), Is.False);
            Assert.That(command.SelectDevelopmentGearRequest("invalid-gear"), Is.False);
            Assert.That(command.SelectDevelopmentGearRequest("gear.energy"), Is.False);
            Assert.That(command.SelectDevelopmentGearRequest("gear.backpack"), Is.False);
            Assert.That(command.SelectDevelopmentGearRequest("armor.light"), Is.True);
            Assert.That(command.ConfirmDevelopmentSupply(origin + Vector3.forward * 301), Is.False);
            Assert.That(command.ConfirmDevelopmentSupply(origin), Is.True);
            Assert.That(command.ConfirmDevelopmentSupply(origin), Is.False);
            Assert.That(command.CancelDevelopmentSupply(), Is.True);
            Assert.That(member.Energy, Is.EqualTo(250));
            Assert.That(member.ReadSkill(GrowthSkill.R).Cooldown, Is.Zero);

            panel.Roster.Advance(900.01 - environment.Elapsed);
            Assert.That(command.BeginDevelopmentSupply(GrowthSkill.R), Is.True);
            Assert.That(command.SelectDevelopmentGearRequest("armor.special-suit"), Is.False);
            Assert.That(command.SelectDevelopmentGearRequest("gear.energy"), Is.False);
            Assert.That(command.SelectDevelopmentGearRequest("armor.reinforced"), Is.True);
            Assert.That(command.CancelDevelopmentSupply(), Is.True);

            panel.Roster.Advance(1800.01 - environment.Elapsed);
            Assert.That(command.BeginDevelopmentSupply(GrowthSkill.R), Is.True);
            Assert.That(command.SelectDevelopmentGearRequest("armor.special-suit"), Is.True);
            Assert.That(command.ConfirmDevelopmentSupply(origin), Is.True);
            panel.Roster.Advance(2);
            command.SetDevelopmentTrainingPaused(true);
            Assert.That(panel.SaveSessionCheckpoint(), Is.True);
            yield return null;
            Assert.That(member.Logistics.SupplyRemaining(member.Clock), Is.EqualTo(3).Within(.001));
            Assert.That(command.DevelopmentSupplies, Is.Empty);

            command.SetDevelopmentTrainingPaused(false);
            panel.Roster.Advance(3.01);
            command.AdvanceDevelopmentSupply();
            Assert.That(command.DevelopmentSupplies.Count, Is.EqualTo(1));
            Assert.That(panel.LoadSessionCheckpoint(), Is.True);
            Assert.That(command.DevelopmentTrainingPaused, Is.True);
            Assert.That(command.DevelopmentSupplies, Is.Empty);
            member = command.DevelopmentSkillMember;
            Assert.That(member.Logistics.PendingGearId, Is.EqualTo("armor.special-suit"));
            Assert.That(member.Logistics.SupplyRemaining(member.Clock), Is.EqualTo(3).Within(.001));
            Assert.That(member.Energy, Is.EqualTo(250));
            command.SetDevelopmentTrainingPaused(false);

            panel.Roster.Advance(2.99);
            command.AdvanceDevelopmentSupply();
            Assert.That(command.DevelopmentSupplies, Is.Empty);
            panel.Roster.Advance(.02);
            command.AdvanceDevelopmentSupply();
            command.AdvanceDevelopmentSupply();
            Assert.That(command.DevelopmentSupplies.Count, Is.EqualTo(1));
            var item = command.DevelopmentSupplies[0].MarkerItem;
            Assert.That(item.Definition.Id, Is.EqualTo("armor.special-suit"));
            Assert.That(member.Energy, Is.EqualTo(150));
            Assert.That(member.ReadSkill(GrowthSkill.R).Cooldown, Is.EqualTo(204).Within(.001));
            Assert.That(command.BeginDevelopmentSupply(GrowthSkill.R), Is.False);
            Assert.That(panel.SaveSessionCheckpoint(), Is.True);
            Assert.That(panel.LoadSessionCheckpoint(), Is.True);
            Assert.That(command.DevelopmentSupplies[0].MarkerItem.InstanceId, Is.EqualTo(item.InstanceId));
            Assert.That(command.TakeDevelopmentSupply(), Is.EqualTo(SupplyActionResult.Collected));
            member = command.DevelopmentSkillMember;
            Assert.That(member.Inventory.At(UnitInventory.ArmorSlot).InstanceId, Is.EqualTo(item.InstanceId));
            Assert.That(member.ReadSkill(GrowthSkill.R).Cooldown, Is.EqualTo(204).Within(.001));
            Assert.That(command.DevelopmentSupplies, Is.Empty);
            Assert.That(command.ActiveEncounter, Is.Null);

            Object.Destroy(panel);
            yield return null;
        }
    }
}
