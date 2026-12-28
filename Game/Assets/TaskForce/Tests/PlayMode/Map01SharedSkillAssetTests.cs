using System.Collections;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UI;

namespace TaskForce.Rts.Tests
{
    public sealed class Map01SharedSkillAssetTests
    {
        [UnityTest]
        public IEnumerator SharedSelfAidUsesEachUsersRankChargeCooldownAndQueue()
        {
            yield return SceneManager.LoadSceneAsync("Map01Floors");
            yield return null;
            GameObject.Find("Team Name").GetComponent<InputField>().text = "Shared asset test";
            Press("Add Rifleman (3 max)");
            Press("Add Scout (4 max)");
            Press("Leader 1");
            Press("Start combat");
            yield return null;

            var command = Object.FindFirstObjectByType<UnitCommand>();
            var selection = Object.FindFirstObjectByType<UnitSelection>();
            var input = Object.FindFirstObjectByType<RtsInputController>();
            var rifle = selection.Units[0];
            var scout = selection.Units[1];
            var first = rifle.GetComponent<Combatant>();
            var second = scout.GetComponent<Combatant>();
            var origin = new Vector3(-1050, 0, -1200);
            Assert.That(rifle.Navigation.Agent.Warp(origin), Is.True);
            Assert.That(scout.Navigation.Agent.Warp(origin + Vector3.right * 8), Is.True);
            first.ReceiveDirectHealthDamage(60);
            second.ReceiveDirectHealthDamage(60);
            selection.SelectSingle(rifle, false);
            yield return new WaitForSeconds(.15f);

            Press("Toggle Skills");
            var skill = command.ActiveDefinition(GrowthSkill.Q);
            Assert.That(skill, Is.SameAs(SkillCatalog.SelfAid));
            Assert.That(rifle.Progression.InvestSkill(GrowthSkill.Training, 0), Is.EqualTo(InvestmentResult.Applied));
            Assert.That(scout.SkillOrders.Read(skill, Time.timeAsDouble).Status, Is.EqualTo(SkillResult.Locked));
            command.QueueSelectedMove(origin + Vector3.left * 45);
            input.PressSkill(GrowthSkill.Q, append: true);
            Assert.That(rifle.SkillOrders.Pending, Is.EqualTo(2));
            Assert.That(scout.SkillOrders.Pending, Is.Zero);

            selection.SelectSingle(scout, false);
            Assert.That(command.ActiveDefinition(GrowthSkill.Q), Is.SameAs(skill));
            Assert.That(scout.Progression.InvestSkill(GrowthSkill.Training, 0), Is.EqualTo(InvestmentResult.Applied));
            double secondHealth = second.CurrentHealth;
            Press("Skill Q");
            Assert.That(second.CurrentHealth - secondHealth, Is.EqualTo(25).Within(.001));
            Assert.That(scout.SkillOrders.Read(skill, Time.timeAsDouble).Charges, Is.Zero);
            Assert.That(scout.SkillOrders.Read(skill, Time.timeAsDouble).Seconds, Is.EqualTo(30).Within(.001));
            Assert.That(rifle.SkillOrders.Read(skill, Time.timeAsDouble).Charges, Is.EqualTo(1));
            Assert.That(rifle.SkillOrders.Pending, Is.EqualTo(2));

            selection.SelectSingle(rifle, false);
            Assert.That(command.CancelSelectedSkills(), Is.True);
            double firstHealth = first.CurrentHealth;
            Press("Skill Q");
            Assert.That(first.CurrentHealth - firstHealth, Is.EqualTo(25).Within(.001));
            Assert.That(rifle.SkillOrders.Pending, Is.Zero);
            Assert.That(rifle.SkillOrders.Read(skill, Time.timeAsDouble).Charges, Is.Zero);
            Assert.That(scout.SkillOrders.Read(skill, Time.timeAsDouble).Charges, Is.Zero);
        }

        private static void Press(string name) => GameObject.Find(name).GetComponent<Button>().onClick.Invoke();
    }
}
