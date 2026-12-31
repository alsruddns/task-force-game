using System.Collections;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace TaskForce.Rts.Tests
{
    public sealed class Map01DevelopmentShieldCapacityExerciseTests
    {
        [UnityTest]
        public IEnumerator B2ShieldExerciseRestoresItsOwnResourceAndCannotCombineWithArmor()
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
                Assert.That(panel.Roster.Add("advanced-weapons-specialist"), Is.EqualTo(FormationIssue.None));
                var member = panel.Roster.Selected;
                member.Progression.AwardExperience(1000);
                Assert.That(member.Invest(GrowthSkill.Training), Is.EqualTo(InvestmentResult.Applied));
                Assert.That(panel.TryStartTraining(), Is.True);
                Assert.That(member.StartShieldCapacityExercise(), Is.False);
                Assert.That(member.Invest(GrowthSkill.Training), Is.EqualTo(InvestmentResult.Applied));

                double health = member.Health;
                double energy = member.Energy;
                Assert.That(member.ShieldCapacityBonus, Is.EqualTo(50));
                Assert.That(member.ShieldCapacityExercise, Is.Null);
                member.Inventory.Unequip(UnitInventory.ArmorSlot);
                Assert.That(member.StartShieldCapacityExercise(), Is.True);
                Assert.That(member.ShieldCapacityExercise, Is.EqualTo(50));
                Assert.That(member.ReduceShieldCapacityExercise(17), Is.True);
                Assert.That(member.StartShieldCapacityExercise(), Is.False);
                Assert.That(member.ShieldCapacityExercise, Is.EqualTo(33));
                Assert.That(member.Health, Is.EqualTo(health));
                Assert.That(member.Energy, Is.EqualTo(energy));

                var bytes = DevelopmentTrainingStore.Encode(command.CaptureDevelopmentCheckpoint());
                var invalid = DevelopmentTrainingStore.Decode(bytes);
                invalid.Members[0].ShieldCapacityExercise = 51;
                Assert.That(command.RestoreDevelopmentCheckpoint(invalid), Is.Null);
                Assert.That(command.RestoreDevelopmentCheckpoint(DevelopmentTrainingStore.Decode(bytes)), Is.Not.Null);
                member = command.DevelopmentSkillMember;
                Assert.That(member.ShieldCapacityExercise, Is.EqualTo(33));
                Assert.That(member.ReduceShieldCapacityExercise(99), Is.True);
                Assert.That(member.ShieldCapacityExercise, Is.Zero);
                member.Advance(10);
                Assert.That(member.ShieldCapacityExercise, Is.Zero);

                var armor = new ItemInstance(InventoryCatalog.FindPickup("armor.light"));
                Assert.That(member.Inventory.TryEquip(armor, out _), Is.True);
                Assert.That(member.ShieldCapacityExercise, Is.Null);
                Assert.That(member.StartShieldCapacityExercise(), Is.False);
                Assert.That(member.MaximumArmorShield, Is.EqualTo(30));
                Assert.That(member.Inventory.Unequip(UnitInventory.ArmorSlot), Is.SameAs(armor));
                Assert.That(member.ShieldCapacityExercise, Is.Null);
                Assert.That(member.StartShieldCapacityExercise(), Is.True);
                member.ClearShieldCapacityExercise();
                Assert.That(member.ShieldCapacityExercise, Is.Null);
            }
            finally
            {
                command.EndDevelopmentTraining();
                Object.Destroy(panel);
            }
        }
    }
}
