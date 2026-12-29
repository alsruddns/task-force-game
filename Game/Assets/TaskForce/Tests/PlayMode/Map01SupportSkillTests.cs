using System.Collections;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UI;

namespace TaskForce.Rts.Tests
{
    public sealed class Map01SupportSkillTests
    {
        private UnitCommand command;
        private UnitSelection selection;
        private RtsInputController input;
        private static readonly Vector3 Origin = new(-1050, 0, -1200);

        [UnitySetUp]
        public IEnumerator Deploy()
        {
            yield return SceneManager.LoadSceneAsync("Map01Floors");
            yield return null;
            GameObject.Find("Team Name").GetComponent<InputField>().text = "Support Test";
            Press("Add Medic (2 max)");
            Press("Add Radio Operator (4 max)");
            Press("Add Rifleman (3 max)");
            Press("Add Scout (4 max)");
            Press("Leader 1");
            Press("Start combat");
            yield return null;
            command = Object.FindFirstObjectByType<UnitCommand>();
            selection = Object.FindFirstObjectByType<UnitSelection>();
            input = Object.FindFirstObjectByType<RtsInputController>();
        }

        [UnityTest]
        public IEnumerator GroupAidHealsAtThirtyMetersAndClearsOnlyTheTwoApprovedInjuries()
        {
            var medic = selection.Units[0];
            var caster = medic.GetComponent<Combatant>();
            Assert.That(medic.Navigation.Agent.Warp(Origin), Is.True);
            var near = Warp(1, Origin + Vector3.left * 30);
            var far = Warp(2, Origin + Vector3.forward * 31);
            var extracted = Warp(3, Origin + Vector3.back * 5);
            selection.Units[3].HasExtracted = true;
            selection.SelectSingle(medic, false);
            yield return new WaitForSeconds(.15f);
            Press("Toggle Skills");
            Press("Skill W");
            Assert.That(medic.SkillOrders.Result, Is.EqualTo(SkillResult.Locked));
            Train(medic, 4);
            near.ReceiveDirectHealthDamage(90);
            foreach (var injury in new[] { Injury.Bleeding, Injury.Minor, Injury.ArmFracture, Injury.Infection })
                Assert.That(near.TryApplyInjury(injury, Time.timeAsDouble), Is.True, injury.ToString());
            far.ReceiveDirectHealthDamage(90);
            extracted.ReceiveDirectHealthDamage(90);
            double hp = near.CurrentHealth, distantHp = far.CurrentHealth, extractedHp = extracted.CurrentHealth;
            double mp = caster.Energy;
            Press("Skill W");
            Assert.That(medic.SkillOrders.Result, Is.EqualTo(SkillResult.Applied));
            Assert.That(near.CurrentHealth, Is.EqualTo(hp + 48));
            Assert.That(far.CurrentHealth, Is.EqualTo(distantHp));
            Assert.That(extracted.CurrentHealth, Is.EqualTo(extractedHp));
            Assert.That(near.HasInjury(Injury.Bleeding), Is.False);
            Assert.That(near.HasInjury(Injury.Minor), Is.False);
            Assert.That(near.HasInjury(Injury.ArmFracture), Is.True);
            Assert.That(near.HasInjury(Injury.Infection), Is.True);
            Assert.That(caster.Energy, Is.EqualTo(mp - 60));
            Assert.That(medic.SkillOrders.Read(SkillCatalog.Find("group-first-aid"), Time.timeAsDouble).Seconds, Is.EqualTo(90).Within(.01));
            Assert.That(command.AuxiliarySkills, Is.True);
            Assert.That(command.ActiveDefinition(GrowthSkill.Q), Is.SameAs(SkillCatalog.SelfAid));
        }

        [UnityTest]
        public IEnumerator RadioNetworkFollowsInstalledRangeAndKeepsExistingCooldowns()
        {
            var medic = selection.Units[0];
            var radio = selection.Units[1];
            var rifle = selection.Units[2];
            var scout = selection.Units[3];
            var target = Warp(0, Origin + Vector3.left * 60);
            var caster = Warp(1, Origin);
            var outside = Warp(2, Origin + Vector3.forward * 61);
            var dead = Warp(3, Origin + Vector3.right * 10);
            dead.Damage(10000);
            Train(radio, 3);
            Assert.That(caster.RecoveryRate(GrowthAttribute.Energy), Is.EqualTo(1));
            radio.Progression.AwardExperience(250);
            Assert.That(radio.Progression.InvestSkill(GrowthSkill.W, 0), Is.EqualTo(InvestmentResult.Applied));
            var attack = caster.AttackProfile;
            Assert.That(radio.Progression.InvestSkill(GrowthSkill.Q, 0), Is.EqualTo(InvestmentResult.Applied));
            Assert.That(caster.AttackProfile.Accuracy, Is.EqualTo(attack.Accuracy).Within(.0001));
            Assert.That(caster.AttackProfile.CriticalChance, Is.EqualTo(attack.CriticalChance + .05).Within(.0001));

            Train(medic, 1);
            medic.Progression.AwardExperience(150);
            Assert.That(medic.Progression.InvestSkill(GrowthSkill.Q, 0), Is.EqualTo(InvestmentResult.Applied));
            Assert.That(medic.Progression.InvestAttribute(GrowthAttribute.Mastery, 0), Is.EqualTo(InvestmentResult.Applied));
            var gear = InventoryCatalog.FindPickup("gear.communications");
            Assert.That(medic.Inventory.TryStore(new ItemInstance(gear)), Is.True);
            selection.SelectSingle(medic, false);
            target.ReceiveDirectHealthDamage(120);
            Assert.That(command.UseSkill(medic, SkillCatalog.SelfAid, default, false), Is.EqualTo(SkillResult.Applied));
            double before = Time.timeAsDouble + medic.SkillOrders.Read(SkillCatalog.SelfAid, Time.timeAsDouble).Seconds;

            selection.SelectSingle(radio, false);
            yield return new WaitForSeconds(.15f);
            Press("Skill W");
            Assert.That(input.AimingSkill, Is.True);
            Assert.That(input.SubmitAimedSkill(new SkillTarget(Origin)), Is.EqualTo(SkillResult.Applied));
            double now = Time.timeAsDouble;
            Assert.That(radio.SkillOrders.Result, Is.EqualTo(SkillResult.Applied));
            Assert.That(radio.SkillOrders.Read(ClassSkills.RadioNetwork, now).Seconds, Is.EqualTo(60).Within(.01));
            Assert.That(now + medic.SkillOrders.Read(SkillCatalog.SelfAid, now).Seconds, Is.EqualTo(before).Within(.01));
            Assert.That(target.SkillCooldownFactorAt(now), Is.EqualTo(.8).Within(.0001));
            Assert.That(outside.RadioNetworkSeconds(now), Is.Zero);
            Assert.That(dead.RadioNetworkSeconds(now), Is.Zero);

            selection.SelectSingle(medic, false);
            Assert.That(command.UseSkill(medic, ClassSkills.FirstAid, default, false), Is.EqualTo(SkillResult.Applied));
            Assert.That(medic.SkillOrders.Read(ClassSkills.FirstAid, now).Seconds, Is.EqualTo(16).Within(.01));
            Assert.That(medic.Navigation.Agent.Warp(Origin + Vector3.left * 75), Is.True);
            Assert.That(target.RadioNetworkSeconds(now), Is.Zero, "Leaving the area removes the effect immediately.");
            Assert.That(medic.Navigation.Agent.Warp(Origin + Vector3.left * 40), Is.True);
            Assert.That(rifle.Navigation.Agent.Warp(Origin + Vector3.forward * 40), Is.True);
            Assert.That(outside.RadioNetworkSeconds(now), Is.GreaterThan(0), "Entering the area grants the effect.");
            Assert.That(target.RadioNetworkSeconds(now + 29.99), Is.GreaterThan(0));
            Assert.That(target.RadioNetworkSeconds(now + 30), Is.Zero);
            Assert.That(target.SkillCooldownFactorAt(now + 30), Is.EqualTo(.9).Within(.0001));
            Assert.That(scout.gameObject.activeSelf, Is.False);
        }

        [UnityTest]
        public IEnumerator FlareTargetsGroundThroughAuxiliaryUiAndExpiresOnGameClock()
        {
            var radio = selection.Units[1];
            var rifle = selection.Units[2];
            var caster = Warp(1, Origin);
            Warp(2, Origin + Vector3.left * 10);
            Train(radio, 2);
            Train(rifle, 2);
            selection.SelectSingle(radio, false);
            yield return new WaitForSeconds(.15f);
            Press("Toggle Skills");
            Assert.That(command.ActiveDefinition(GrowthSkill.W), Is.SameAs(ClassSkills.TrainingFlare));
            var ground = Origin + Vector3.forward * 300;
            var encounter = command.ActiveEncounter;
            var flares = encounter.FlareVision;
            double mp = caster.Energy;

            Press("Skill W");
            Assert.That(input.AimingSkill, Is.True);
            Assert.That(input.SubmitAimedSkill(new SkillTarget(Origin + Vector3.forward * 315)), Is.EqualTo(SkillResult.Moving));
            command.Issue(Order.Stop);
            Assert.That(flares.Areas.Count, Is.Zero);
            Assert.That(caster.Energy, Is.EqualTo(mp));

            Press("Skill W");
            Assert.That(input.SubmitAimedSkill(new SkillTarget(ground)), Is.EqualTo(SkillResult.Applied));
            Assert.That(caster.Energy, Is.EqualTo(mp - 20));
            Assert.That(flares.Areas.Count, Is.EqualTo(1));
            double now = Time.timeAsDouble;
            var first = flares.Areas[0];
            Assert.That(first.Center, Is.EqualTo(ground));
            Assert.That(first.Radius, Is.EqualTo(300));
            Assert.That(first.ExpiresAt - now, Is.EqualTo(20).Within(.01));
            Assert.That(flares.Covers(ground + new Vector3(300, 10, 0), now), Is.True);
            Assert.That(flares.Covers(ground + new Vector3(300.01f, 10, 0), now), Is.False);

            float scale = Time.timeScale;
            try
            {
                Time.timeScale = 0;
                yield return new WaitForSecondsRealtime(.15f);
                Assert.That(Time.timeAsDouble, Is.EqualTo(now));
                Assert.That(flares.Covers(ground, Time.timeAsDouble), Is.True);
            }
            finally { Time.timeScale = scale; }

            selection.SelectSingle(rifle, false);
            Press("Skill W");
            Assert.That(input.SubmitAimedSkill(new SkillTarget(ground - Vector3.forward * 5)), Is.EqualTo(SkillResult.Applied));
            Assert.That(flares.Areas.Count, Is.EqualTo(2));
            flares.RemoveExpired(first.ExpiresAt + .01);
            Assert.That(flares.Covers(ground, first.ExpiresAt + .01), Is.False);
        }

        private Combatant Warp(int index, Vector3 position)
        {
            var unit = selection.Units[index];
            Assert.That(unit.Navigation.Agent.Warp(position), Is.True);
            return unit.GetComponent<Combatant>();
        }

        private static void Train(SquadUnit unit, int rank)
        {
            unit.Progression.AwardExperience(450);
            for (int i = 0; i < rank; i++) Assert.That(unit.Progression.InvestSkill(GrowthSkill.Training, i), Is.EqualTo(InvestmentResult.Applied));
        }

        private static void Press(string name) => GameObject.Find(name).GetComponent<Button>().onClick.Invoke();
    }
}
