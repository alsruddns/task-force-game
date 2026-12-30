using System.Collections;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace TaskForce.Rts.Tests
{
    public sealed class Map01DevelopmentGearRequestTests
    {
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
            Assert.That(command.SelectDevelopmentGearRequest("gear.backpack"), Is.True);
            Assert.That(command.ConfirmDevelopmentSupply(origin + Vector3.forward * 301), Is.False);
            Assert.That(command.ConfirmDevelopmentSupply(origin), Is.True);
            Assert.That(command.ConfirmDevelopmentSupply(origin), Is.False);
            Assert.That(command.CancelDevelopmentSupply(), Is.True);
            Assert.That(member.Energy, Is.EqualTo(250));
            Assert.That(member.ReadSkill(GrowthSkill.R).Cooldown, Is.Zero);

            panel.Roster.Advance(900.01 - environment.Elapsed);
            Assert.That(command.BeginDevelopmentSupply(GrowthSkill.R), Is.True);
            Assert.That(command.SelectDevelopmentGearRequest("armor.special-suit"), Is.False);
            Assert.That(command.SelectDevelopmentGearRequest("gear.energy"), Is.True);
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
