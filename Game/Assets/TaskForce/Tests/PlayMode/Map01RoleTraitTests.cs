using System.Collections;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UI;

namespace TaskForce.Rts.Tests
{
    public sealed class Map01RoleTraitTests
    {
        private static readonly Vector3 Origin = new(-1050, 0, -1200);
        private const string RifleLabel = "Rifleman (3 max)";
        private SquadUnit unit;
        private Combatant actor;
        private UnitCommand command;

        [UnityTest]
        public IEnumerator KillAndStunUseTheExistingBasicAttackEvents()
        {
            yield return Deploy(ClassSkills.Rifleman, RifleLabel, CommonTrait.CombatInstinct);
            var enemy = command.ActiveEncounter.SpawnResolved(Origin + Vector3.right * 12, 1000);
            enemy.SetOrder(Order.Stop);
            enemy.ReceiveDirectHealthDamage(enemy.CurrentHealth - 1);
            double damage = actor.AttackProfile.Minimum;
            Assert.That(actor.Strike(enemy, 0, 0, 1, 1, 1).Hit, Is.True);
            Assert.That(enemy.Alive, Is.False);
            Assert.That(actor.AttackProfile.Minimum, Is.EqualTo(damage * 1.01).Within(.01));
            actor.Strike(enemy, 0, 0, 1, 1, 1);
            Assert.That(actor.AttackProfile.Minimum, Is.EqualTo(damage * 1.01).Within(.01), "A defeated target cannot grant another stack.");

            yield return Deploy(ClassSkills.Riot, "Riot Control (4 max)", CommonTrait.RiotStun);
            enemy = command.ActiveEncounter.SpawnResolved(Origin + Vector3.right * 12, 1000);
            enemy.SetOrder(Order.Stop);
            double now = Time.timeAsDouble;
            actor.Strike(enemy, 1, 0, 1, 1, 1);
            Assert.That(enemy.IsStunned(now), Is.False);
            Assert.That(actor.Strike(enemy, 0, 0, 1, 1, 1).Hit, Is.True);
            Assert.That(enemy.IsStunned(now + .49), Is.True);
            Assert.That(enemy.IsStunned(now + .5), Is.False);
            enemy.ReceiveDirectHealthDamage(enemy.CurrentHealth);
            var reused = command.ActiveEncounter.SpawnResolved(Origin + Vector3.right * 12, 1000);
            Assert.That(reused, Is.SameAs(enemy));
            Assert.That(reused.IsStunned(now), Is.False);
        }

        [UnityTest]
        public IEnumerator ExistingMedicSkillUsesTwoChargesAndJavelinCostsReachZeroWithoutConsumingEnergyCycle()
        {
            yield return Deploy(ClassSkills.Medic, "Medic (2 max)", CommonTrait.HealingCharges);
            Assert.That(unit.Progression.InvestSkill(GrowthSkill.Q, 0), Is.EqualTo(InvestmentResult.Applied));
            actor.ReceiveDirectHealthDamage(140);
            double now = Time.timeAsDouble;
            Assert.That(unit.SkillOrders.Read(ClassSkills.FirstAid, now).Charges, Is.EqualTo(2));
            Assert.That(command.UseSkill(unit, ClassSkills.FirstAid, default, false), Is.EqualTo(SkillResult.Applied));
            Assert.That(unit.SkillOrders.Read(ClassSkills.FirstAid, now).Charges, Is.EqualTo(1));
            actor.ReceiveDirectHealthDamage(20);
            Assert.That(command.UseSkill(unit, ClassSkills.FirstAid, default, false), Is.EqualTo(SkillResult.Applied));
            Assert.That(unit.SkillOrders.Read(ClassSkills.FirstAid, now).Charges, Is.Zero);
            Assert.That(unit.SkillOrders.Read(ClassSkills.FirstAid, now + 20.01).Charges, Is.EqualTo(1));

            yield return Deploy("javelin", "Javelin (4 max)", CommonTrait.JavelinEfficiency, CommonTrait.EnergyCycle);
            Assert.That(unit.Progression.InvestSkill(GrowthSkill.Training, 0), Is.EqualTo(InvestmentResult.Applied));
            actor.ReceiveDirectHealthDamage(50);
            now = Time.timeAsDouble;
            double mp = actor.Energy;
            Assert.That(unit.SkillOrders.Read(SkillCatalog.SelfAid, now).Energy, Is.Zero);
            Assert.That(command.UseSkill(unit, SkillCatalog.SelfAid, default, false), Is.EqualTo(SkillResult.Applied));
            Assert.That(actor.Energy, Is.EqualTo(mp));
            Assert.That(unit.SkillOrders.Read(SkillCatalog.SelfAid, now).Seconds, Is.EqualTo(20).Within(.001));
            Assert.That(actor.RunTraits.Ready(CommonTrait.EnergyCycle, now), Is.True);
        }

        [UnityTest]
        public IEnumerator BandolierAndRadarUseTheExistingInventoryAndToggle()
        {
            yield return Deploy(ClassSkills.MachineGunner, "Machine Gunner (4 max)", CommonTrait.Bandolier);
            Assert.That(actor.GameMagazineCapacity, Is.EqualTo(150));
            Assert.That(actor.LoadedRounds, Is.EqualTo(150));
            Assert.That(unit.Inventory.ReserveLimit, Is.EqualTo(20));
            for (int i = 0; i < 12; i++) Assert.That(unit.Inventory.TryStore(new ItemInstance(ItemDefinition.Magazine)), Is.True);
            Assert.That(unit.Inventory.Overload, Is.Zero);
            Assert.That(unit.Inventory.TryStore(new ItemInstance(ItemDefinition.Magazine)), Is.True);
            Assert.That(unit.Inventory.Overload, Is.EqualTo(1));

            yield return Deploy(ClassSkills.Scout, "Scout (4 max)", CommonTrait.EfficientRadar);
            Assert.That(unit.Progression.InvestSkill(GrowthSkill.E, 0), Is.EqualTo(InvestmentResult.Applied));
            Press("Skill E");
            Assert.That(actor.ItemRadarActive, Is.True);
            double mp = actor.Energy;
            actor.AdvanceClassSkills(Time.timeAsDouble, 2);
            Assert.That(mp - actor.Energy, Is.EqualTo(1).Within(.001));
        }

        [UnityTest]
        public IEnumerator OnlyDestructionHalvesEngineerBarricadeRemainingCooldown()
        {
            yield return Deploy(ClassSkills.Engineer, "Engineer (4 max)", CommonTrait.EngineerRebuild);
            Assert.That(unit.Progression.InvestSkill(GrowthSkill.Q, 0), Is.EqualTo(InvestmentResult.Applied));
            var pad = new Vector3(-1096, 0, -1165);
            Assert.That(unit.Navigation.Agent.Warp(pad + Vector3.back * .8f), Is.True);
            var skill = ClassSkills.EngineerBarricade;
            double now = Time.timeAsDouble;
            Assert.That(command.UseSkill(unit, skill, new SkillTarget(pad), false), Is.EqualTo(SkillResult.Preparing));
            unit.SkillOrders.Advance(now + 2);
            var encounter = command.ActiveEncounter;
            double before = unit.SkillOrders.Read(skill, now).Seconds;

            Assert.That(unit.Navigation.Agent.Warp(pad + Vector3.forward * 4 + Vector3.right * .8f), Is.True);
            Assert.That(encounter.PlaceSkillBarricade(actor, pad + Vector3.forward * 4, 0, 500), Is.True);
            encounter.Installations[1].Remove();
            Assert.That(unit.SkillOrders.Read(skill, now).Seconds, Is.EqualTo(before).Within(.001));
            encounter.Installations[0].Damage(10000);
            Assert.That(unit.SkillOrders.Read(skill, now).Seconds, Is.EqualTo(before * .5).Within(.001));
        }

        private IEnumerator Deploy(string role, string label, CommonTrait specialization, CommonTrait common = CommonTrait.None)
        {
            yield return SceneManager.LoadSceneAsync("Map01Floors");
            yield return null;
            var profile = new TraitProfile(200);
            Assert.That(profile.RecordRoleClear(new TraitClearResult(role, TraitClearDifficulty.Hell, true)), Is.True);
            Object.FindFirstObjectByType<FormationPanel>().UseTraitProfile(profile);
            GameObject.Find("Team Name").GetComponent<InputField>().text = "Role trait test";
            Press("Add " + label);
            Press("Formation Traits 1");
            Press("Equip " + CommonTraits.Id(specialization));
            if (common != CommonTrait.None)
            {
                Press("Unlock " + CommonTraits.Id(common));
                Press("Equip " + CommonTraits.Id(common));
            }
            Press("Close Traits");
            Press("Leader 1");
            Press("Start combat");
            yield return null;
            command = Object.FindFirstObjectByType<UnitCommand>();
            var selection = Object.FindFirstObjectByType<UnitSelection>();
            unit = selection.Units[0];
            actor = unit.GetComponent<Combatant>();
            Assert.That(actor.HasTrait(specialization), Is.True);
            selection.SelectSingle(unit, false);
            Assert.That(unit.Navigation.Agent.Warp(Origin), Is.True);
            yield return new WaitForSeconds(.15f);
        }

        private static void Press(string name) => GameObject.Find(name).GetComponent<Button>().onClick.Invoke();
    }
}
