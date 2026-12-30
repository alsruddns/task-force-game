using System.Collections;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace TaskForce.Rts.Tests
{
    public sealed class Map01DevelopmentEquipmentTests
    {
        [UnityTest]
        public IEnumerator GearFollowsInventoryAndMedicalTimerSurvivesTransferAndRestore()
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
            for (int rank = 0; rank < 3; rank++)
            {
                Assert.That(member.Invest(GrowthSkill.Q), Is.EqualTo(InvestmentResult.Applied));
                Assert.That(member.Invest(GrowthSkill.Training), Is.EqualTo(InvestmentResult.Applied));
            }
            Assert.That(member.Invest(GrowthAttribute.Health), Is.EqualTo(InvestmentResult.Applied));
            Assert.That(member.Invest(GrowthAttribute.Mobility), Is.EqualTo(InvestmentResult.Applied));
            Assert.That(panel.Roster.Add("pyro-specialist"), Is.EqualTo(FormationIssue.None));
            Assert.That(panel.TryStartTraining(), Is.True);
            command.SelectDevelopmentMember(member.Member);

            var origin = command.DevelopmentTrainingUnits[0].transform.position;
            Assert.That(command.DevelopmentTrainingUnits[1].Navigation.Agent.Warp(origin), Is.True);
            float initialMove = member.Move;
            int initialEnergy = member.MaximumEnergy;
            Assert.That(member.MaximumHealth, Is.EqualTo(325));
            Assert.That(initialMove, Is.EqualTo(3.15).Within(.001));
            Assert.That(member.StaminaCapacity, Is.EqualTo(command.DevelopmentTrainingUnits[1].Navigation.StaminaCapacity + 20));
            Assert.That(member.ExerciseRecovery(), Is.True);
            Assert.That(member.UseSkill(GrowthSkill.Training, selfAid: true), Is.EqualTo(SkillResult.Applied));
            var energyBeforePack = member.Energy;

            foreach (string id in new[] { "gear.energy", "gear.energy", "gear.backpack", "gear.night-vision", "gear.medical" })
                Assert.That(member.Inventory.TryStore(new ItemInstance(InventoryCatalog.FindPickup(id))), Is.True, id);
            Assert.That(member.MaximumEnergy, Is.EqualTo(initialEnergy + 100));
            Assert.That(member.Energy, Is.EqualTo(energyBeforePack));
            Assert.That(member.EnergyRecovery, Is.EqualTo(2));
            Assert.That(member.Inventory.ReserveLimit, Is.EqualTo(UnitInventory.StandardReserveLimit + 10 + 5));

            var environment = command.TrainingEnvironment;
            Assert.That(environment.World.TryRestore(WorldTimeState.At(WorldClock.AtHour(12))), Is.True);
            Assert.That(command.DevelopmentExplorationRange, Is.EqualTo(environment.ExplorationRange(1)).Within(.001));
            Assert.That(environment.World.TryRestore(WorldTimeState.At(WorldClock.AtHour(0))), Is.True);
            Assert.That(command.DevelopmentExplorationRange, Is.EqualTo(environment.ExplorationRange(1) + 100).Within(.001));

            var armor = new ItemInstance(InventoryCatalog.FindPickup("armor.special-suit"));
            Assert.That(member.Inventory.TryEquip(armor, out _), Is.True);
            Assert.That(member.Move, Is.EqualTo(initialMove + armor.Definition.Armor.MoveStat).Within(.001));
            Assert.That(member.EquippedArmorShield, Is.EqualTo(armor.Definition.Armor.Shield));
            Assert.That(command.DropDevelopmentArmor(), Is.True);
            Assert.That(member.Move, Is.EqualTo(initialMove).Within(.001));

            Assert.That(member.ExerciseRecovery(), Is.True);
            int medSlot = FindSlot(member.Inventory, "gear.medical");
            var kitId = member.Inventory.At(medSlot).InstanceId;
            var injuredHealth = member.Health;
            Assert.That(command.UseDevelopmentItem(medSlot), Is.EqualTo(SupplyActionResult.ItemApplied));
            panel.Roster.Advance(2);
            Assert.That(member.Health, Is.EqualTo(injuredHealth + 2 * (.75 + 3)).Within(.001));
            Assert.That(command.UseDevelopmentItem(medSlot), Is.EqualTo(SupplyActionResult.ItemUnavailable));
            panel.Roster.Advance(30);
            Assert.That(member.Energy, Is.GreaterThan(initialEnergy));
            Assert.That(panel.SaveSessionCheckpoint(), Is.True);
            Assert.That(panel.LoadSessionCheckpoint(), Is.True);
            member = command.DevelopmentSkillMember;
            Assert.That(member.Energy, Is.GreaterThan(initialEnergy));
            Assert.That(member.MedicalRemaining, Is.EqualTo(28).Within(.001));
            Assert.That(member.MedicalKitCooldown(medSlot), Is.EqualTo(148).Within(.001));
            Assert.That(member.Inventory.At(medSlot).InstanceId, Is.EqualTo(kitId));

            var dropped = command.DevelopmentDroppedGear.Single();
            Assert.That(dropped.MarkerItem.InstanceId, Is.EqualTo(armor.InstanceId));
            Assert.That(dropped.Take(member.Inventory, true, origin), Is.EqualTo(SupplyActionResult.Collected));
            Assert.That(member.Inventory.At(UnitInventory.ArmorSlot).InstanceId, Is.EqualTo(armor.InstanceId));

            int recipientId = command.DevelopmentTrainingUnits[1].DeploymentMember.Id;
            Assert.That(command.ShareDevelopmentItem(FindSlot(member.Inventory, "gear.energy"), recipientId), Is.True);
            Assert.That(member.MaximumEnergy, Is.EqualTo(initialEnergy + 100));
            Assert.That(command.ShareDevelopmentItem(FindSlot(member.Inventory, "gear.energy"), recipientId), Is.True);
            Assert.That(member.MaximumEnergy, Is.EqualTo(initialEnergy));
            Assert.That(member.Energy, Is.EqualTo(initialEnergy));
            Assert.That(command.ShareDevelopmentItem(medSlot, recipientId), Is.True);
            Assert.That(member.MedicalRemaining, Is.EqualTo(28).Within(.001));
            Assert.That(command.ShareDevelopmentItem(FindSlot(member.Inventory, "gear.night-vision"), recipientId), Is.True);
            Assert.That(command.DevelopmentExplorationRange, Is.EqualTo(command.TrainingEnvironment.ExplorationRange(1)).Within(.001));
            panel.Roster.Advance(28);
            Assert.That(member.MedicalRemaining, Is.Zero);
            command.SelectDevelopmentMember(command.DevelopmentTrainingUnits[1].DeploymentMember);
            var recipient = command.DevelopmentSkillMember;
            Assert.That(recipient.Inventory.At(FindSlot(recipient.Inventory, "gear.medical")).InstanceId, Is.EqualTo(kitId));
            Assert.That(recipient.MedicalKitCooldown(FindSlot(recipient.Inventory, "gear.medical")), Is.EqualTo(120).Within(.001));
            Assert.That(command.ActiveEncounter, Is.Null);
            Object.Destroy(panel);
            yield return null;
        }

        private static int FindSlot(UnitInventory inventory, string id) => Enumerable.Range(0, inventory.Capacity)
            .First(slot => inventory.At(slot)?.Definition.Id == id);
    }
}
