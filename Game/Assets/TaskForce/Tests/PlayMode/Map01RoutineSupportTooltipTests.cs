using System.Collections;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UI;

namespace TaskForce.Rts.Tests
{
    public sealed class Map01RoutineSupportTooltipTests
    {
        [UnityTest]
        public IEnumerator TooltipsFollowEquippedCooldownAndPendingSupplyOnTheSelectedUnit()
        {
            yield return SceneManager.LoadSceneAsync("Map01");
            yield return null;
            var command = Object.FindFirstObjectByType<UnitCommand>();
            Assert.That(Map01Probe.PrepareRosterProbe(command, new TraitProfile(), 1), Is.True);
            Click("Add Radio Operator (4 max)");
            Click("Start combat");
            yield return null;

            var rifle = command.SquadMembers.Single(unit => unit.DeploymentMember.RoleId == ClassSkills.Rifleman);
            var radio = command.SquadMembers.Single(unit => unit.DeploymentMember.RoleId == ClassSkills.Radio);
            var stimulant = ClassSkills.Resolve(ClassSkills.Rifleman, GrowthSkill.E);
            var supply = ClassSkills.RadioSupply;
            rifle.Progression.AwardExperience(3000);
            radio.Progression.AwardExperience(3000);
            for (int rank = 0; rank < 2; rank++)
                Assert.That(rifle.Progression.InvestSkill(GrowthSkill.E, rank), Is.EqualTo(InvestmentResult.Applied));
            for (int rank = 0; rank < 4; rank++)
                Assert.That(radio.Progression.InvestSkill(GrowthSkill.Training, rank), Is.EqualTo(InvestmentResult.Applied));
            Assert.That(stimulant.TryRank(rifle.Progression, out var stimulantRank), Is.True);
            Assert.That(supply.TryRank(radio.Progression, out var supplyRank), Is.True);

            var rifleActor = rifle.GetComponent<Combatant>();
            var radioActor = radio.GetComponent<Combatant>();
            string label = UiText.Get(stimulant.LabelKey);
            var gear = InventoryCatalog.FindPickup("gear.communications");
            double now = Time.timeAsDouble;
            Assert.That(PrototypeHud.FormatRoutineSupportTooltip(rifleActor, stimulant, stimulantRank, now),
                Is.EqualTo(UiText.Get("SkillMovementBuffTooltip", label, .1f, 7, 90, 45)));
            Assert.That(rifle.Inventory.TryStore(new ItemInstance(gear)), Is.True);
            Assert.That(PrototypeHud.FormatRoutineSupportTooltip(rifleActor, stimulant, stimulantRank, now),
                Is.EqualTo(UiText.Get("SkillMovementBuffTooltip", label, .1f, 7, 90, 40.5)));

            Assert.That(radio.Inventory.TryStore(new ItemInstance(gear)), Is.True);
            command.GetComponent<UnitSelection>().SelectSingle(radio, false);
            Assert.That(Map01Probe.SetSupplyWeather(command.ActiveEncounter, WeatherKind.Clear, 0), Is.True);
            string ready = UiText.Get("SkillRadioSupplyTooltip", UiText.Get(supply.LabelKey), 5, 50, 108);
            Assert.That(PrototypeHud.FormatRoutineSupportTooltip(radioActor, supply, supplyRank, now), Is.EqualTo(ready));
            double energy = radioActor.Energy;
            Assert.That(command.UseSkill(radio, supply, new SkillTarget(Map01Probe.CampfirePad), append: false),
                Is.EqualTo(SkillResult.Preparing));
            Assert.That(PrototypeHud.FormatRoutineSupportTooltip(radioActor, supply, supplyRank, now + 1.25),
                Is.EqualTo(ready + "\n" + UiText.Get("SkillRadioSupplyCountdown", 3.75)));

            Assert.That(radio.SkillOrders.Cancel(), Is.True);
            Assert.That(PrototypeHud.FormatRoutineSupportTooltip(radioActor, supply, supplyRank, now + 1.25),
                Is.EqualTo(ready));
            Assert.That(radioActor.Energy, Is.EqualTo(energy));
        }

        private static void Click(string name)
        {
            var button = GameObject.Find(name)?.GetComponent<Button>();
            Assert.That(button, Is.Not.Null, name);
            button.onClick.Invoke();
        }
    }
}
