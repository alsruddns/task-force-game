using System.Collections;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace TaskForce.Rts.Tests
{
    public sealed class Map01DevelopmentArmorShieldTests
    {
        [UnityTest]
        public IEnumerator SevenNewRolesStartWithBasicArmorAndResumeSavedShieldWithoutReissuing()
        {
            yield return SceneManager.LoadSceneAsync("Map01");
            yield return null;
            var command = Object.FindFirstObjectByType<UnitCommand>();
            Object.Destroy(command.GetComponent<FormationPanel>());
            yield return null;

            var panel = command.OpenDevelopmentRoster();
            foreach (var role in MatchCoreRules.PreReleaseRoles)
                Assert.That(panel.Roster.Add(role.Id), Is.EqualTo(FormationIssue.None));
            Assert.That(panel.Roster.Add(ClassSkills.Medic), Is.EqualTo(FormationIssue.None));
            Assert.That(panel.TryStartTraining(), Is.True);

            var armorIds = new System.Collections.Generic.HashSet<System.Guid>();
            for (int i = 0; i < 7; i++)
            {
                var member = panel.Roster.StateFor(command.DevelopmentTrainingUnits[i].DeploymentMember);
                var item = member.Inventory.At(UnitInventory.ArmorSlot);
                Assert.That(item.Definition.Id, Is.EqualTo(InventoryCatalog.StartingArmorId));
                Assert.That(item.Definition.Armor.Defense, Is.EqualTo(40));
                Assert.That(member.MaximumArmorShield, Is.EqualTo(40));
                Assert.That(member.ArmorShield, Is.EqualTo(40));
                Assert.That(item.Owner, Is.SameAs(member.Inventory));
                Assert.That(armorIds.Add(item.InstanceId), Is.True);
                Assert.That(member.Inventory.At(UnitInventory.PrimarySlot), Is.Null);
            }
            var first = panel.Roster.StateFor(command.DevelopmentTrainingUnits[0].DeploymentMember);
            var second = panel.Roster.StateFor(command.DevelopmentTrainingUnits[1].DeploymentMember);
            var oldRole = panel.Roster.StateFor(command.DevelopmentTrainingUnits[7].DeploymentMember);
            Assert.That(oldRole.Inventory.At(UnitInventory.ArmorSlot), Is.Null);
            Assert.That(first.ReduceDevelopmentArmorShield(17), Is.True);
            var savedItem = first.Inventory.At(UnitInventory.ArmorSlot).InstanceId;
            // The old training format could legally contain a member without armor.
            Assert.That(second.Inventory.Unequip(UnitInventory.ArmorSlot), Is.Not.Null);
            Assert.That(panel.SaveSessionCheckpoint(), Is.True);
            Assert.That(panel.LoadSessionCheckpoint(), Is.True);

            first = panel.Roster.StateFor(command.DevelopmentTrainingUnits[0].DeploymentMember);
            second = panel.Roster.StateFor(command.DevelopmentTrainingUnits[1].DeploymentMember);
            Assert.That(first.Inventory.At(UnitInventory.ArmorSlot).InstanceId, Is.EqualTo(savedItem));
            Assert.That(first.ArmorShield, Is.EqualTo(23));
            Assert.That(second.Inventory.At(UnitInventory.ArmorSlot), Is.Null);
            Assert.That(second.ArmorShield, Is.Zero);
        }

        [UnityTest]
        public IEnumerator ArmorShieldRecoversClampsAndRestoresWithoutChangingTheOwnersHealth()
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
                var source = panel.Roster.Selected;
                Assert.That(panel.Roster.Add("bio-enhanced-operative"), Is.EqualTo(FormationIssue.None));
                var recipient = panel.Roster.Selected;
                Assert.That(panel.TryStartTraining(), Is.True);
                command.SelectDevelopmentMember(source.Member);
                var weather = command.TrainingEnvironment.Weather.Snapshot;
                weather.options.fixedKind = WeatherKind.Clear;
                weather.options.fixedLevel = 0;
                Assert.That(command.TrainingEnvironment.Weather.TryRestore(weather), Is.True);

                source.Inventory.Unequip(UnitInventory.ArmorSlot);
                recipient.Inventory.Unequip(UnitInventory.ArmorSlot);
                var high = new ItemInstance(InventoryCatalog.FindPickup("armor.special-suit"));
                var light = new ItemInstance(InventoryCatalog.FindPickup("armor.light"));
                Assert.That(source.Inventory.TryEquip(high, out _), Is.True);
                Assert.That(source.MaximumArmorShield, Is.EqualTo(100));
                Assert.That(source.ArmorShield, Is.Zero);
                panel.Roster.Advance(1.75);
                Assert.That(source.ArmorShield, Is.Zero);
                panel.Roster.Advance(5.25);
                Assert.That(source.ArmorShield, Is.EqualTo(5));
                double health = source.Health;
                Assert.That(source.ReduceDevelopmentArmorShield(2), Is.True);
                Assert.That(source.Health, Is.EqualTo(health));
                Assert.That(source.ArmorShield, Is.EqualTo(3));
                source.ApplyWeatherExposure(4, 0);
                Assert.That(source.Health, Is.EqualTo(health - 4));
                Assert.That(source.ArmorShield, Is.EqualTo(3));

                panel.Roster.Advance(101);
                Assert.That(source.ArmorShield, Is.EqualTo(100));
                Assert.That(source.Inventory.TryEquip(light, out var replaced), Is.True);
                Assert.That(replaced, Is.SameAs(high));
                Assert.That(source.ArmorShield, Is.EqualTo(30));
                Assert.That(source.Inventory.Count(light.Definition.Id), Is.EqualTo(1));
                Assert.That(source.ReduceDevelopmentArmorShield(12), Is.True);
                Assert.That(panel.SaveSessionCheckpoint(), Is.True);
                var invalid = command.CaptureDevelopmentCheckpoint();
                invalid.Members[0].ArmorShield.Current = 31;
                Assert.That(command.RestoreDevelopmentCheckpoint(invalid), Is.Null);
                Assert.That(panel.LoadSessionCheckpoint(), Is.True);
                source = command.DevelopmentSkillMember;
                recipient = panel.Roster.StateFor(panel.Roster.Formation.Members[1]);
                Assert.That(source.ArmorShield, Is.EqualTo(18));
                Assert.That(source.Inventory.At(UnitInventory.ArmorSlot).InstanceId, Is.EqualTo(light.InstanceId));

                Assert.That(command.ShareDevelopmentItem(UnitInventory.ArmorSlot, recipient.Member.Id), Is.True);
                Assert.That(source.ArmorShield, Is.Zero);
                Assert.That(source.MaximumArmorShield, Is.Zero);
                Assert.That(recipient.Inventory.At(UnitInventory.ArmorSlot).InstanceId, Is.EqualTo(light.InstanceId));
                Assert.That(recipient.MaximumArmorShield, Is.EqualTo(30));
                Assert.That(recipient.ArmorShield, Is.Zero);
                panel.Roster.Advance(1.25);
                command.SelectDevelopmentMember(recipient.Member);
                command.SetDevelopmentTrainingPaused(true);
                var saved = DevelopmentTrainingStore.Decode(DevelopmentTrainingStore.Encode(command.CaptureDevelopmentCheckpoint()));
                Assert.That(command.RestoreDevelopmentCheckpoint(saved), Is.Not.Null);
                recipient = command.DevelopmentSkillMember;
                Assert.That(command.DevelopmentTrainingPaused, Is.True);
                Assert.That(recipient.ArmorShield, Is.Zero);
                command.SetDevelopmentTrainingPaused(false);
                recipient.Advance(.75);
                Assert.That(recipient.ArmorShield, Is.Zero);
                recipient.Advance(1);
                Assert.That(recipient.ArmorShield, Is.EqualTo(1));
                Assert.That(command.DropDevelopmentArmor(), Is.True);
                Assert.That(recipient.ArmorShield, Is.Zero);
                Assert.That(recipient.MaximumArmorShield, Is.Zero);
            }
            finally
            {
                Object.Destroy(panel);
            }
            yield return null;
        }
    }
}
