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
        public IEnumerator EquipmentTransferRejectsBlockedRecipientsAndRestoresPassiveOwnership()
        {
            yield return SceneManager.LoadSceneAsync("Map01");
            yield return null;
            var command = Object.FindFirstObjectByType<UnitCommand>();
            var normal = command.GetComponent<FormationPanel>();
            if (normal != null) Object.Destroy(normal);
            yield return null;

            var panel = command.OpenDevelopmentRoster();
            Assert.That(panel.Roster.Add(DevelopmentRoleCatalog.LogisticsRoleId), Is.EqualTo(FormationIssue.None));
            var source = panel.Roster.Selected;
            Assert.That(panel.Roster.Add("bio-enhanced-operative"), Is.EqualTo(FormationIssue.None));
            var recipient = panel.Roster.Selected;
            Assert.That(panel.TryStartTraining(), Is.True);
            command.SelectDevelopmentMember(source.Member);

            var from = command.DevelopmentTrainingUnits[0];
            var to = command.DevelopmentTrainingUnits[1];
            Vector3 origin = from.transform.position;
            Assert.That(to.Navigation.TrySpawnPosition(origin + Vector3.right * 2, .3f, out var nearby), Is.True);
            Assert.That(to.Navigation.Agent.Warp(nearby), Is.True);
            Assert.That(from.Navigation.CanReachDirectly(nearby), Is.True);
            int sourceBaseEnergy = source.MaximumEnergy;
            int recipientBaseEnergy = recipient.MaximumEnergy;
            double sourceBaseRecovery = source.EnergyRecovery.Value;
            double recipientBaseRecovery = recipient.EnergyRecovery.Value;
            float recipientBaseMove = recipient.Move;
            var comms = new ItemInstance(InventoryCatalog.FindPickup("gear.communications"));
            var pack = new ItemInstance(InventoryCatalog.FindPickup("gear.energy"));
            var spare = new ItemInstance(pack.Definition);
            Assert.That(source.Inventory.TryStore(comms), Is.True);
            Assert.That(source.Inventory.TryStore(pack), Is.True);
            Assert.That(source.Inventory.TryStore(spare), Is.True);
            Assert.That(source.Inventory.EnergyPackBonuses, Is.EqualTo((100, 1.5f)));
            Assert.That(source.MaximumEnergy, Is.EqualTo(sourceBaseEnergy + 100));
            Assert.That(source.EnergyRecovery, Is.EqualTo(sourceBaseRecovery + 1.5));

            int commsSlot = FindSlot(source.Inventory, comms.Definition.Id);
            var obstacle = new GameObject("Equipment transfer path fixture") { layer = LayerMask.NameToLayer("Obstacle") };
            try
            {
                obstacle.transform.position = (origin + nearby) * .5f + Vector3.up * .45f;
                obstacle.AddComponent<BoxCollider>().size = new Vector3(.3f, 1, 1.5f);
                Physics.SyncTransforms();
                Assert.That(command.CanShareDevelopmentItem(commsSlot, recipient.Member.Id), Is.False);
                Assert.That(comms.Owner, Is.SameAs(source.Inventory));
            }
            finally
            {
                Object.DestroyImmediate(obstacle);
                Physics.SyncTransforms();
            }

            Assert.That(command.ShareDevelopmentItem(commsSlot, recipient.Member.Id), Is.True);
            Assert.That(source.SupportCooldownFactor, Is.EqualTo(1));
            Assert.That(recipient.SupportCooldownFactor, Is.EqualTo(.9).Within(.0001));
            Assert.That(command.ShareDevelopmentItem(FindSlot(source.Inventory, pack.Definition.Id), recipient.Member.Id), Is.True);
            Assert.That(source.MaximumEnergy, Is.EqualTo(sourceBaseEnergy + 100));
            Assert.That(recipient.MaximumEnergy, Is.EqualTo(recipientBaseEnergy + 100));
            Assert.That(recipient.EnergyRecovery, Is.EqualTo(recipientBaseRecovery + 1.5));
            Assert.That(recipient.Energy, Is.EqualTo(recipientBaseEnergy));

            var light = new ItemInstance(InventoryCatalog.FindPickup("armor.light"));
            var bulky = new ItemInstance(InventoryCatalog.FindPickup("armor.heavy"));
            Assert.That(source.Inventory.TryEquip(light, out _), Is.True);
            Assert.That(recipient.Inventory.TryEquip(bulky, out _), Is.True);
            Assert.That(command.CanShareDevelopmentItem(UnitInventory.ArmorSlot, recipient.Member.Id), Is.False);
            command.SelectDevelopmentMember(recipient.Member);
            Assert.That(command.DropDevelopmentArmor(), Is.True);
            command.SelectDevelopmentMember(source.Member);
            Assert.That(command.ShareDevelopmentItem(UnitInventory.ArmorSlot, recipient.Member.Id), Is.True);
            Assert.That(recipient.Move, Is.EqualTo(recipientBaseMove + light.Definition.Armor.MoveStat).Within(.001));

            command.SelectDevelopmentMember(recipient.Member);
            panel.Roster.LockerPoint = nearby;
            Assert.That(command.MoveDevelopmentLockerItem(FindSlot(recipient.Inventory, comms.Definition.Id), deposit: true), Is.True);
            Assert.That(recipient.SupportCooldownFactor, Is.EqualTo(1));
            Assert.That(panel.SaveSessionCheckpoint(), Is.True);
            Assert.That(panel.LoadSessionCheckpoint(), Is.True);

            recipient = command.DevelopmentSkillMember;
            Assert.That(recipient.Inventory.At(UnitInventory.ArmorSlot).InstanceId, Is.EqualTo(light.InstanceId));
            Assert.That(recipient.MaximumEnergy, Is.EqualTo(recipientBaseEnergy + 100));
            Assert.That(recipient.EnergyRecovery, Is.EqualTo(recipientBaseRecovery + 1.5));
            Assert.That(recipient.Move, Is.EqualTo(recipientBaseMove + light.Definition.Armor.MoveStat).Within(.001));
            int storedSlot = FindSlot(command.DevelopmentLocker, comms.Definition.Id);
            Assert.That(command.DevelopmentLocker.At(storedSlot).InstanceId, Is.EqualTo(comms.InstanceId));
            Assert.That(command.MoveDevelopmentLockerItem(storedSlot, deposit: false), Is.True);
            Assert.That(recipient.SupportCooldownFactor, Is.EqualTo(.9).Within(.0001));
        }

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
