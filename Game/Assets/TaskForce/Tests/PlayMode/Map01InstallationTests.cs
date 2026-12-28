using System.Collections;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UI;

namespace TaskForce.Rts.Tests
{
    public sealed class Map01InstallationTests
    {
        private static readonly Vector3 Pad = new(-1096, 0, -1165);
        private UnitCommand command;
        private Encounter encounter;
        private SquadUnit engineer, partner;
        private Combatant actor, ally;
        private RtsInputController input;

        [UnitySetUp]
        public IEnumerator Deploy()
        {
            yield return SceneManager.LoadSceneAsync("Map01Floors");
            yield return null;
            GameObject.Find("Team Name").GetComponent<InputField>().text = "Installation test";
            Press("Add Engineer (4 max)");
            Press("Add Scout (4 max)");
            // These tests isolate installation rules from the engineer leader aura.
            Press("Leader 2");
            Press("Start combat");
            yield return null;
            command = Object.FindFirstObjectByType<UnitCommand>();
            encounter = command.ActiveEncounter;
            input = Object.FindFirstObjectByType<RtsInputController>();
            var selection = Object.FindFirstObjectByType<UnitSelection>();
            engineer = selection.Units[0];
            partner = selection.Units[1];
            actor = engineer.GetComponent<Combatant>();
            ally = partner.GetComponent<Combatant>();
            Assert.That(engineer.Navigation.Agent.Warp(Pad + Vector3.back * .8f), Is.True);
            Assert.That(partner.Navigation.Agent.Warp(Pad + Vector3.forward * 4), Is.True);
            selection.SelectSingle(engineer, false);
            yield return new WaitForSeconds(.15f);
        }

        [Test]
        public void ItemPlacementCancellationRecoveryAndDestructionPreserveResources()
        {
            var item = new ItemInstance(InventoryCatalog.FindPickup("barricade"));
            Assert.That(engineer.Inventory.TryStore(item), Is.True);
            double now = Time.timeAsDouble;
            Assert.That(command.PlaceInventoryFlare(engineer, 0, item, Pad, 90), Is.EqualTo(SupplyActionResult.Installing));
            encounter.AdvanceInstallations(now + 1.99, .01f);
            Assert.That(encounter.Installations, Is.Empty);
            Assert.That(command.CancelSelectedTreatment(), Is.True);
            encounter.AdvanceInstallations(now + 2, .01f);
            Assert.That(engineer.Inventory.At(0), Is.SameAs(item));

            var built = Install(item, Pad, 90);
            Assert.That(engineer.Inventory.At(0), Is.Null);
            Assert.That(built.transform.eulerAngles.y, Is.EqualTo(90).Within(.01f));
            Assert.That(encounter.CanPlaceInstallation(actor, Pad), Is.False);
            Assert.That(encounter.CanPlaceInstallation(actor, Pad + Vector3.right * 10000), Is.False);
            float original = (float)built.Health;
            built.Damage(original * .51);
            Assert.That(encounter.BeginRecovery(actor, built, now), Is.False);
            built.Heal(original * .02);
            Assert.That(encounter.BeginRecovery(actor, built, now), Is.True);
            actor.SetOrder(Order.Hold);
            encounter.AdvanceInstallations(now + 2, .01f);
            Assert.That(built.Active, Is.True);
            Assert.That(encounter.BeginRecovery(actor, built, now), Is.True);
            double preserved = built.Health;
            encounter.AdvanceInstallations(now + 2, .01f);
            Assert.That(engineer.Inventory.At(0), Is.SameAs(item));
            Assert.That(item.InstallationHealth, Is.EqualTo(preserved));
            Assert.That(encounter.Installations, Is.Empty);
            Assert.That(encounter.CanPlaceInstallation(actor, Pad), Is.True);
            var rebuilt = Install(item, Pad, 0);
            Assert.That(rebuilt.Health, Is.EqualTo(preserved).Within(.011));
            rebuilt.Damage(500);
            Assert.That(rebuilt.Active, Is.False);
            Assert.That(encounter.Installations, Is.Empty);
            Assert.That(encounter.CanPlaceInstallation(actor, Pad), Is.True);
        }

        [Test]
        public void EngineerBuildRepairAndRecoveryUseTimingChargeAndSlotLimit()
        {
            engineer.Progression.AwardExperience(100000);
            Assert.That(engineer.Progression.InvestSkill(GrowthSkill.Q, 0), Is.EqualTo(InvestmentResult.Applied));
            for (int i = 0; i < 3; i++)
                Assert.That(engineer.Progression.InvestSkill(GrowthSkill.Training, i), Is.EqualTo(InvestmentResult.Applied));

            Press("Skill Q");
            Assert.That(input.SubmitAimedSkill(new SkillTarget(Pad)), Is.EqualTo(SkillResult.Preparing));
            double now = Time.timeAsDouble;
            double mp = actor.Energy;
            engineer.SkillOrders.Advance(now + 1.99);
            Assert.That(actor.Energy, Is.EqualTo(mp));
            Assert.That(command.CancelSelectedSkills(), Is.True);
            engineer.SkillOrders.Advance(now + 2);
            Assert.That(encounter.Installations, Is.Empty);
            Assert.That(actor.Energy, Is.EqualTo(mp));

            Press("Skill Q");
            Assert.That(input.SubmitAimedSkill(new SkillTarget(Pad, yaw: 45)), Is.EqualTo(SkillResult.Preparing));
            engineer.SkillOrders.Advance(now + 2);
            var built = encounter.Installations[0];
            Assert.That(built.MaximumHealth, Is.EqualTo(600));
            Assert.That(actor.Energy, Is.EqualTo(mp - 25));
            Assert.That(engineer.SkillOrders.Read(ClassSkills.EngineerBarricade, now + 2).Seconds, Is.EqualTo(15).Within(.001));
            Assert.That(!encounter.PlaceSkillBarricade(actor, Pad + Vector3.forward * 3, 0, 500), Is.True);
            Assert.That(engineer.Navigation.Agent.Warp(Pad + Vector3.forward * 3 + Vector3.right * .8f), Is.True);
            Assert.That(encounter.PlaceSkillBarricade(actor, Pad + Vector3.forward * 3, 0, 500), Is.True);
            Assert.That(engineer.Navigation.Agent.Warp(Pad + Vector3.back * 3 + Vector3.right * .8f), Is.True);
            Assert.That(encounter.PlaceSkillBarricade(actor, Pad + Vector3.back * 3, 0, 500), Is.True);
            Assert.That(engineer.Navigation.Agent.Warp(Pad + Vector3.forward * 6 + Vector3.right * .8f), Is.True);
            Assert.That(encounter.CanPlaceSkillBarricade(actor, Pad + Vector3.forward * 6), Is.False);
            Assert.That(engineer.Navigation.Agent.Warp(Pad + Vector3.back * .8f), Is.True);

            built.Damage(100);
            Assert.That(command.UseSkill(engineer, ClassSkills.InstallationRepair,
                new SkillTarget(default, structure: built), false), Is.EqualTo(SkillResult.Applied));
            encounter.AdvanceInstallations(now + 3, 1);
            Assert.That(built.Health, Is.EqualTo(551));
            Assert.That(actor.Energy, Is.EqualTo(mp - 26));
            actor.SetOrder(Order.Hold);
            encounter.AdvanceInstallations(now + 4, 1);
            Assert.That(built.Health, Is.EqualTo(552));
            Assert.That(encounter.BeginRecovery(actor, built, now + 4), Is.True);
            encounter.AdvanceInstallations(now + 6, .01f);
            Assert.That(actor.Energy, Is.EqualTo(mp - 26));
            Assert.That(encounter.CanPlaceSkillBarricade(actor, Pad), Is.True);
        }

        [Test]
        public void GeneratorSharesTenPerSecondAndLightOpensForwardSightUntilEmpty()
        {
            var generator = new ItemInstance(InventoryCatalog.FindPickup("generator"));
            Assert.That(engineer.Inventory.TryStore(generator), Is.True);
            var built = Install(generator, Pad, 0);
            actor.TrySpendEnergy(40);
            ally.TrySpendEnergy(40);
            Assert.That(encounter.BeginCharging(actor, built), Is.True);
            Assert.That(encounter.BeginCharging(ally, built), Is.True);
            double a = actor.Energy, b = ally.Energy, fuel = built.Energy;
            encounter.AdvanceInstallations(Time.timeAsDouble, 1);
            Assert.That(actor.Energy, Is.EqualTo(a + 5));
            Assert.That(ally.Energy, Is.EqualTo(b + 5));
            Assert.That(built.Energy, Is.EqualTo(fuel - 8.5));
            actor.SetOrder(Order.Hold);
            encounter.AdvanceInstallations(Time.timeAsDouble, 1);
            Assert.That(ally.Energy, Is.EqualTo(b + 15));

            var item = new ItemInstance(InventoryCatalog.FindPickup("placed-light"));
            Assert.That(engineer.Inventory.TryStore(item), Is.True);
            var light = Install(item, Pad + Vector3.forward * 3, 90);
            var forward = light.transform.position + light.transform.forward * 390;
            var back = light.transform.position - light.transform.forward * 390;
            Assert.That(encounter.CanSquadSee(forward), Is.False);
            light.ToggleLight();
            Assert.That(encounter.CanSquadSee(forward), Is.True);
            Assert.That(encounter.CanSquadSee(back), Is.False);
            light.Advance(300);
            Assert.That(light.LightOn, Is.False);
            Assert.That(light.Energy, Is.Zero);
            Assert.That(encounter.CanSquadSee(forward), Is.False);
            light.Advance(2);
            Assert.That(light.Energy, Is.EqualTo(3));
            actor.ReceiveFixedAreaDamage(20000);
            Assert.That(light.Active && built.Active, Is.True);
        }

        private InstalledStructure Install(ItemInstance item, Vector3 point, float yaw)
        {
            int count = encounter.Installations.Count;
            Assert.That(engineer.Navigation.Agent.Warp(point + Vector3.right * .8f), Is.True);
            double now = Time.timeAsDouble;
            Assert.That(command.PlaceInventoryFlare(engineer, 0, item, point, yaw), Is.EqualTo(SupplyActionResult.Installing));
            encounter.AdvanceInstallations(now + item.Definition.Duration, .01f);
            Assert.That(encounter.Installations.Count, Is.EqualTo(count + 1));
            return encounter.Installations[count];
        }

        private static void Press(string name) => GameObject.Find(name).GetComponent<Button>().onClick.Invoke();
    }
}
