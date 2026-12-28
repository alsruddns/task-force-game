using System.Collections;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UI;

namespace TaskForce.Rts.Tests
{
    public sealed class Map01CombatPassiveTests
    {
        private static readonly Vector3 Origin = new(-1050, 0, -1200);
        private UnitSelection selection;
        private UnitCommand command;

        [UnitySetUp]
        public IEnumerator Deploy()
        {
            yield return SceneManager.LoadSceneAsync("Map01Floors");
            yield return null;
            GameObject.Find("Team Name").GetComponent<InputField>().text = "Combat passives test";
            Press("Add Machine Gunner (4 max)");
            Press("Add Sniper (4 max)");
            Press("Add Riot Control (4 max)");
            Press("Add Rifleman (3 max)");
            Press("Leader 1");
            Press("Start combat");
            yield return null;
            selection = Object.FindFirstObjectByType<UnitSelection>();
            command = Object.FindFirstObjectByType<UnitCommand>();
            Assert.That(selection.Units.Count, Is.EqualTo(4));
        }

        [UnityTest]
        public IEnumerator SuppressionRequiresHitPreservesStrongestAndExpiresOrClearsOnPooling()
        {
            var machine = Actor(0);
            var riot = Actor(2);
            Invest(0, GrowthSkill.Q, 1);
            Invest(2, GrowthSkill.Q, 1);
            var encounter = command.ActiveEncounter;
            var foe = encounter.SpawnResolved(Origin, 10000);
            foe.SetOrder(Order.Stop);
            var agent = foe.GetComponent<NavMeshAgent>();
            float original = agent.speed;

            Assert.That(machine.Strike(foe, 1, 0, 1, 1, 1).Hit, Is.False);
            Assert.That(agent.speed, Is.EqualTo(original));
            Assert.That(machine.Strike(foe, 0, 0, 1, 1, 1).Hit, Is.True);
            Assert.That(agent.speed, Is.EqualTo(original * .95f).Within(.001));
            riot.Strike(foe, 0, 0, 1, 1, 1);
            machine.Strike(foe, 0, 0, 1, 1, 1);
            Assert.That(agent.speed, Is.EqualTo(original * .90f).Within(.001));
            yield return new WaitForSeconds(1.1f);
            riot.Strike(foe, 0, 0, 1, 1, 1);
            yield return new WaitForSeconds(1.1f);
            Assert.That(agent.speed, Is.EqualTo(original * .90f).Within(.001));
            yield return new WaitForSeconds(1.05f);
            Assert.That(agent.speed, Is.EqualTo(original));

            riot.Strike(foe, 0, 0, 1, 1, 1);
            Assert.That(agent.speed, Is.LessThan(original));
            foe.ReceiveFixedAreaDamage(20000);
            var reused = encounter.SpawnResolved(Origin, 10000);
            Assert.That(reused, Is.SameAs(foe));
            Assert.That(agent.speed, Is.EqualTo(original));
        }

        [UnityTest]
        public IEnumerator TrainingChangesLiveStatsAndFirepowerUsesGameTimeAndResources()
        {
            var machine = Actor(0);
            var riot = Actor(2);
            var rifle = Actor(3);
            var member = selection.Units[0];
            float walk = machine.WalkSpeed;
            float rifleWalk = rifle.WalkSpeed;
            float stamina = member.Navigation.StaminaCapacity;
            double critical = machine.AttackProfile.CriticalMultiplier;
            double shield = riot.MaximumShield;

            Invest(0, GrowthSkill.Training, 3);
            Invest(2, GrowthSkill.Training, 2);
            Invest(3, GrowthSkill.Training, 3);
            Assert.That(machine.WalkSpeed, Is.EqualTo(walk + 1).Within(.001));
            Assert.That(rifle.WalkSpeed, Is.EqualTo(rifleWalk + 1).Within(.001));
            Assert.That(member.Navigation.StaminaCapacity, Is.EqualTo(stamina + 20));
            Assert.That(member.Navigation.Agent.speed, Is.EqualTo(walk + 1).Within(.001));
            Assert.That(riot.MaximumShield, Is.EqualTo(shield + 20));
            Assert.That(riot.Shield, Is.EqualTo(shield).Within(.01));
            Assert.That(machine.ToggleProne(), Is.True);
            Assert.That(machine.AttackProfile.CriticalMultiplier, Is.EqualTo(critical + .5));
            Assert.That(machine.ToggleProne(), Is.True);
            Assert.That(machine.AttackProfile.CriticalMultiplier, Is.EqualTo(critical));

            Invest(0, GrowthSkill.E, 4);
            Invest(0, GrowthSkill.W, 4);
            Assert.That(machine.ReloadDuration(2), Is.EqualTo(1.2).Within(.001));
            double attack = machine.AttackProfile.Minimum;
            selection.SelectSingle(member, false);
            yield return new WaitForSeconds(.15f);
            double energy = machine.Energy;
            Press("Skill E");
            double now = Time.timeAsDouble;
            Assert.That(member.SkillOrders.Result, Is.EqualTo(SkillResult.Applied));
            Assert.That(machine.AttackProfile.Minimum, Is.EqualTo(attack * 1.4).Within(.001));
            Assert.That(machine.Energy, Is.EqualTo(energy - 30));
            Assert.That(member.SkillOrders.Read(ClassSkills.Firepower, now).Seconds, Is.EqualTo(45).Within(.01));
            Assert.That(machine.FirepowerSeconds(now + 10), Is.Zero);

            float scale = Time.timeScale;
            try
            {
                Time.timeScale = 0;
                yield return new WaitForSecondsRealtime(.15f);
                Assert.That(Time.timeAsDouble, Is.EqualTo(now));
                Assert.That(machine.FirepowerSeconds(Time.timeAsDouble), Is.EqualTo(10));
                member.HasExtracted = true;
                Assert.That(machine.AttackProfile.Minimum, Is.EqualTo(attack));
                member.HasExtracted = false;
                Time.timeScale = 15;
                yield return new WaitForSeconds(10.1f);
                Assert.That(machine.AttackProfile.Minimum, Is.EqualTo(attack));
            }
            finally { Time.timeScale = scale; }

            Assert.That(ClassSkills.Firepower.TryRank(member.Progression, out var rank), Is.True);
            machine.ApplyFirepower(rank, Time.timeAsDouble);
            machine.ReceiveFixedAreaDamage(20000);
            Assert.That(machine.FirepowerSeconds(Time.timeAsDouble), Is.Zero);
        }

        [UnityTest]
        public IEnumerator SniperMarksmanshipAndAuxiliaryBinocularsUseTheExistingReveal()
        {
            var actor = Actor(1);
            var sniper = selection.Units[1];
            Assert.That(sniper.Navigation.Agent.Warp(Origin), Is.True);
            var profile = actor.AttackProfile;
            Invest(1, GrowthSkill.Q, 4);
            Invest(1, GrowthSkill.Training, 2);
            Assert.That(actor.AttackProfile.Accuracy - profile.Accuracy, Is.EqualTo(.20).Within(.001));
            Assert.That(actor.AttackProfile.CriticalChance - profile.CriticalChance, Is.EqualTo(.20).Within(.001));
            Assert.That(actor.AttackProfile.CriticalMultiplier - profile.CriticalMultiplier, Is.EqualTo(12));

            selection.SelectSingle(sniper, false);
            yield return new WaitForSeconds(.15f);
            var input = Object.FindFirstObjectByType<RtsInputController>();
            var encounter = command.ActiveEncounter;
            var flares = encounter.FlareVision;
            double mp = actor.Energy;
            Press("Toggle Skills");
            Assert.That(command.ActiveDefinition(GrowthSkill.W), Is.SameAs(ClassSkills.TrainingBinoculars));
            Press("Skill W");
            Assert.That(input.SubmitAimedSkill(new SkillTarget(Origin + Vector3.forward * 601)), Is.EqualTo(SkillResult.Moving));
            command.Issue(Order.Stop);
            Assert.That(actor.Energy, Is.EqualTo(mp));
            Assert.That(flares.Areas, Is.Empty);

            var point = Origin + Vector3.forward * 600;
            Press("Skill W");
            Assert.That(input.SubmitAimedSkill(new SkillTarget(point)), Is.EqualTo(SkillResult.Applied));
            double now = Time.timeAsDouble;
            Assert.That(actor.Energy, Is.EqualTo(mp - 20));
            Assert.That(sniper.SkillOrders.Read(ClassSkills.TrainingBinoculars, now).Seconds, Is.EqualTo(20).Within(.01));
            Assert.That(flares.Areas.Count, Is.EqualTo(1));
            Assert.That(flares.Covers(point + Vector3.right * 200, now), Is.True);
            Assert.That(flares.Covers(point + Vector3.right * 201, now), Is.False);
            Assert.That(flares.Covers(point, now + 5), Is.False);
        }

        private Combatant Actor(int index) => selection.Units[index].GetComponent<Combatant>();

        private void Invest(int index, GrowthSkill skill, int count)
        {
            var slot = selection.Units[index];
            slot.Progression.AwardExperience(100000);
            for (int rank = 0; rank < count; rank++)
                Assert.That(slot.Progression.InvestSkill(skill, rank), Is.EqualTo(InvestmentResult.Applied));
        }

        private static void Press(string name) => GameObject.Find(name).GetComponent<Button>().onClick.Invoke();
    }
}
