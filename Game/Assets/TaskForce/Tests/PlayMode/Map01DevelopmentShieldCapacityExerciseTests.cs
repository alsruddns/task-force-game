using System.Collections;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace TaskForce.Rts.Tests
{
    public sealed class Map01DevelopmentShieldCapacityExerciseTests
    {
        [UnityTest]
        public IEnumerator TrainingShieldAndStartingItemOwnershipResumeInTheirOwnRosterModes()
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
                foreach (var role in DevelopmentRoleCatalog.Qa16Roles)
                    Assert.That(panel.Roster.Add(role.Id), Is.EqualTo(FormationIssue.None));

                var members = panel.Roster.Formation.Members.Select(panel.Roster.StateFor).ToArray();
                var energy = members.Single(member => member.Member.RoleId == "advanced-weapons-specialist");
                var pyro = members.Single(member => member.Member.RoleId == "pyro-specialist");
                Assert.That(panel.Roster.SetDevelopmentTrait(energy, 0, CommonTrait.SteelHeart), Is.True);
                Assert.That(panel.TryStartTraining(), Is.True);
                Assert.That(energy.MaximumArmorShield, Is.EqualTo(70));
                Assert.That(energy.ArmorShield, Is.EqualTo(70));
                Assert.That(pyro.HeavyEquipmentAdaptation, Is.Zero);
                Assert.That(energy.ReduceDevelopmentArmorShield(25), Is.True);
                foreach (var member in new[] { energy, pyro })
                {
                    member.Progression.AwardExperience(1000);
                    Assert.That(member.Invest(GrowthSkill.Training), Is.EqualTo(InvestmentResult.Applied));
                    Assert.That(member.Invest(GrowthSkill.Training), Is.EqualTo(InvestmentResult.Applied));
                }
                Assert.That(pyro.HeavyEquipmentAdaptation, Is.EqualTo(10));
                Assert.That(energy.MaximumArmorShield, Is.EqualTo(120));
                Assert.That(energy.ArmorShield, Is.EqualTo(45));
                Assert.That(energy.Inventory.Unequip(UnitInventory.ArmorSlot), Is.Not.Null);
                Assert.That(energy.MaximumArmorShield, Is.EqualTo(80));
                Assert.That(energy.ArmorShield, Is.EqualTo(45));
                var light = new ItemInstance(InventoryCatalog.FindPickup("armor.light"));
                Assert.That(energy.Inventory.TryEquip(light, out _), Is.True);
                Assert.That(energy.MaximumArmorShield, Is.EqualTo(110));
                Assert.That(energy.ArmorShield, Is.EqualTo(45));

                var ids = members.Select(CheckStarter).ToArray();
                Assert.That(ids.Distinct().Count(), Is.EqualTo(7));
                Assert.That(panel.SaveSessionCheckpoint(), Is.True);
                Assert.That(panel.LoadSessionCheckpoint(), Is.True);
                var restored = panel.Roster.Formation.Members.Select(panel.Roster.StateFor).ToArray();
                Assert.That(restored.Select(CheckStarter), Is.EqualTo(ids));
                var resumedEnergy = restored.Single(member => member.Member.RoleId == "advanced-weapons-specialist");
                Assert.That(resumedEnergy.MaximumArmorShield, Is.EqualTo(110));
                Assert.That(resumedEnergy.ArmorShield, Is.EqualTo(45));
                Assert.That(restored.Single(state => state.Member.RoleId == "pyro-specialist").HeavyEquipmentAdaptation, Is.EqualTo(10));

                Assert.That(resumedEnergy.Inventory.Unequip(UnitInventory.ArmorSlot), Is.Not.Null);
                var legacy = command.CaptureDevelopmentCheckpoint();
                var legacyEnergy = legacy.Members.Single(row => row.Role == "advanced-weapons-specialist");
                legacyEnergy.ArmorShield = null;
                legacyEnergy.ShieldCapacityExercise = 33;
                legacyEnergy.DevelopmentStartingItem = null;
                var migrated = command.RestoreDevelopmentCheckpoint(DevelopmentTrainingStore.Decode(DevelopmentTrainingStore.Encode(legacy)));
                Assert.That(migrated, Is.Not.Null);
                resumedEnergy = migrated.StateFor(migrated.Formation.Members.Single(member => member.RoleId == "advanced-weapons-specialist"));
                Assert.That(resumedEnergy.MaximumArmorShield, Is.EqualTo(80));
                Assert.That(resumedEnergy.ArmorShield, Is.EqualTo(33));
                Assert.That(resumedEnergy.Inventory.DevelopmentStartingItem, Is.Null);
                Assert.That(resumedEnergy.ReduceDevelopmentArmorShield(33), Is.True);
                resumedEnergy.Advance(2.5);
                Assert.That(resumedEnergy.ArmorShield, Is.EqualTo(0.5).Within(0.001));
            }
            finally
            {
                command.EndDevelopmentTraining();
                Object.Destroy(panel);
                Time.timeScale = 1;
            }

            yield return null;
            panel = command.OpenDevelopmentRoster(expandedRoster: true);
            try
            {
                foreach (var role in DevelopmentRoleCatalog.Roles.Where(role => role.Qa21SourceOnly))
                    Assert.That(panel.Roster.Add(role.Id), Is.EqualTo(FormationIssue.None));
                Assert.That(panel.TryStartTraining(), Is.True);
                Assert.That(panel.Roster.Formation.Members.Select(panel.Roster.StateFor).Select(CheckStarter).Distinct().Count(),
                    Is.EqualTo(5));
                Assert.That(ApprovedEquipmentCatalog.TryGet("primary.mortar-basic", out var mortar), Is.True);
                Assert.That(mortar.Tier, Is.EqualTo(1));
                Assert.That(InventoryCatalog.FindPickup(mortar.Id), Is.Null);
            }
            finally
            {
                command.EndDevelopmentTraining();
                Object.Destroy(panel);
                Time.timeScale = 1;
            }
        }

        private static System.Guid CheckStarter(DevelopmentRosterMember member)
        {
            var record = member.Inventory.DevelopmentStartingItem;
            Assert.That(record, Is.Not.Null);
            Assert.That(record.Definition.Id, Is.EqualTo(member.Design.ApprovedStartingItem.CatalogId));
            Assert.That(record.Definition.Level, Is.EqualTo(1));
            Assert.That(record.Owner, Is.SameAs(member.Inventory));
            Assert.That(record.Definition.Weapon, Is.Null);
            Assert.That(member.Inventory.At(UnitInventory.PrimarySlot), Is.Null);
            return record.InstanceId;
        }
    }
}
