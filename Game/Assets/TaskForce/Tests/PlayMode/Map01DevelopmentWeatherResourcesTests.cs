using System.Collections;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace TaskForce.Rts.Tests
{
    public sealed class Map01DevelopmentWeatherResourcesTests
    {
        [UnityTest]
        public IEnumerator WeatherUsesDirectResourcesAndResumesWithExistingSkillTimers()
        {
            yield return SceneManager.LoadSceneAsync("Map01");
            yield return null;
            var command = Object.FindFirstObjectByType<UnitCommand>();
            var normal = command.GetComponent<FormationPanel>();
            if (normal != null) Object.Destroy(normal);
            yield return null;

            var panel = command.OpenDevelopmentRoster();
            var pyro = AddTrained("pyro-specialist", GrowthSkill.W);
            var bio = AddTrained("bio-enhanced-operative", GrowthSkill.E);
            Assert.That(panel.TryStartTraining(), Is.True);
            command.SelectDevelopmentMember(pyro.Member);
            FixWeather(command.TrainingEnvironment, WeatherKind.Snow);

            var armor = new ItemInstance(InventoryCatalog.FindPickup("armor.special-suit"));
            Assert.That(pyro.Inventory.TryEquip(armor, out _), Is.True);
            Assert.That(pyro.EquippedArmorShield, Is.GreaterThan(0));
            Assert.That(pyro.UseSkill(GrowthSkill.W), Is.EqualTo(SkillResult.Applied));
            Assert.That(bio.UseSkill(GrowthSkill.E), Is.EqualTo(SkillResult.Applied));
            panel.Roster.Advance(2);
            Assert.That(pyro.Health, Is.EqualTo(pyro.MaximumHealth - .5).Within(.001));
            Assert.That(bio.Health, Is.EqualTo(bio.MaximumHealth - .5).Within(.001));
            Assert.That(pyro.Shield, Is.EqualTo(500));
            Assert.That(pyro.ReadSkill(GrowthSkill.W).Cooldown, Is.EqualTo(88).Within(.001));
            Assert.That(bio.Move, Is.EqualTo(1.55).Within(.001));
            Assert.That(command.TrainingEnvironment.WalkSpeed(20, Vector3.zero), Is.EqualTo(19).Within(.001));

            command.SetDevelopmentTrainingPaused(true);
            var frozen = command.TrainingEnvironment.Elapsed;
            Assert.That(panel.SaveSessionCheckpoint(), Is.True);
            yield return null;
            Assert.That(command.TrainingEnvironment.Elapsed, Is.EqualTo(frozen));
            Assert.That(pyro.Shield, Is.EqualTo(500));

            command.SetDevelopmentTrainingPaused(false);
            panel.Roster.Advance(6.01);
            Assert.That(pyro.Shield, Is.Zero);
            Assert.That(panel.LoadSessionCheckpoint(), Is.True);
            Assert.That(command.DevelopmentTrainingPaused, Is.True);
            Assert.That(command.TrainingEnvironment.Elapsed, Is.EqualTo(frozen));
            pyro = command.DevelopmentSkillMember;
            bio = panel.Roster.StateFor(panel.Roster.Formation.Members.Single(row => row.Id == bio.Member.Id));
            Assert.That(pyro.Inventory.At(UnitInventory.ArmorSlot).InstanceId, Is.EqualTo(armor.InstanceId));
            Assert.That(pyro.Shield, Is.EqualTo(500));
            Assert.That(pyro.ReadSkill(GrowthSkill.W).Cooldown, Is.EqualTo(88).Within(.001));
            Assert.That(bio.ReadSkill(GrowthSkill.E).Active, Is.True);
            command.SetDevelopmentTrainingPaused(false);

            FixWeather(command.TrainingEnvironment, WeatherKind.Thunderstorm);
            bio.ApplyWeatherExposure(0, bio.Energy - .25);
            panel.Roster.Advance(.5);
            Assert.That(bio.Energy, Is.Zero);
            Assert.That(bio.ReadSkill(GrowthSkill.E).Active, Is.False);
            Assert.That(bio.Move, Is.EqualTo(3.1).Within(.001));
            Assert.That(bio.UseSkill(GrowthSkill.E), Is.EqualTo(SkillResult.Energy));
            Assert.That(bio.Inventory.TryStore(new ItemInstance(InventoryCatalog.FindPickup("gear.energy"))), Is.True);
            panel.Roster.Advance(1);
            Assert.That(bio.Energy, Is.EqualTo(1).Within(.001));
            Assert.That(bio.MaximumEnergy, Is.EqualTo(350));

            FixWeather(command.TrainingEnvironment, WeatherKind.Clear);
            panel.Roster.Advance(1);
            Assert.That(bio.Energy, Is.EqualTo(3).Within(.001));
            Assert.That(bio.Health, Is.EqualTo(bio.MaximumHealth).Within(.001));
            Assert.That(pyro.Shield, Is.EqualTo(500));
            Assert.That(command.DropDevelopmentArmor(), Is.True);
            Assert.That(pyro.EquippedArmorShield, Is.Zero);
            Assert.That(pyro.Shield, Is.EqualTo(500));
            Assert.That(command.ActiveEncounter, Is.Null);
            Object.Destroy(panel);
            yield return null;

            DevelopmentRosterMember AddTrained(string role, GrowthSkill skill)
            {
                Assert.That(panel.Roster.Add(role), Is.EqualTo(FormationIssue.None));
                var member = panel.Roster.Selected;
                member.Progression.AwardExperience(3000);
                Assert.That(member.Invest(skill), Is.EqualTo(InvestmentResult.Applied));
                return member;
            }
        }

        private static void FixWeather(DevelopmentEnvironment environment, WeatherKind kind)
        {
            var weather = environment.Weather.Snapshot;
            weather.options.fixedKind = kind;
            weather.options.fixedLevel = 0;
            Assert.That(environment.Weather.TryRestore(weather), Is.True);
            Assert.That(environment.Weather.ActiveKind, Is.EqualTo(kind));
        }
    }
}
