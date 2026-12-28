using System.Collections;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UI;

namespace TaskForce.Rts.Tests
{
    public sealed class Map01CombatBalanceTests
    {
        [UnityTest]
        public IEnumerator NightChangesPlayerAccuracyAndHudWithoutChangingEnemiesOrSharingRanks()
        {
            yield return SceneManager.LoadSceneAsync("Map01Floors");
            yield return null;
            GameObject.Find("Team Name").GetComponent<InputField>().text = "Combat balance test";
            foreach (string button in new[] { "Add Rifleman (3 max)", "Add Scout (4 max)", "Leader 1", "Start combat" })
                GameObject.Find(button).GetComponent<Button>().onClick.Invoke();
            yield return null;

            var command = Object.FindFirstObjectByType<UnitCommand>();
            Assert.That(command.AcceptsWorldInput, Is.True);
            var selection = Object.FindFirstObjectByType<UnitSelection>();
            var rifle = selection.Units[0];
            var scout = selection.Units[1];
            selection.SelectSingle(rifle, false);
            var actor = rifle.GetComponent<Combatant>();
            var scoutCombat = scout.GetComponent<Combatant>();
            var encounter = command.ActiveEncounter;
            Map01WeatherTests.SetWeather(encounter);
            Assert.That(encounter.WorldTime.TryRestore(new WorldTimeState(0)), Is.True);
            var enemy = encounter.Spawn(rifle.transform.position + Vector3.forward * 15);
            enemy.SetOrder(Order.Stop);
            var enemyDay = enemy.AttackProfile;

            Assert.That((actor.AttackProfile.Accuracy, actor.AttackProfile.CriticalChance, actor.AttackProfile.CriticalMultiplier),
                Is.EqualTo((.90, .05, 1.5)));
            var day = actor.Strike(enemy, .875, 0, .05, 0, 0);
            Assert.That(day.Hit, Is.True);
            Assert.That(day.Critical, Is.False);
            encounter.WorldTime.TryRestore(new WorldTimeState(180));
            Assert.That(actor.AttackProfile.Accuracy, Is.EqualTo(.85).Within(.0001));
            Assert.That(actor.Strike(enemy, .875, 0, 0, 0, 0).Hit, Is.False);
            Assert.That(enemy.AttackProfile, Is.EqualTo(enemyDay));

            rifle.Progression.AwardExperience(100000);
            for (int i = 0; i < 4; i++)
            {
                Assert.That(command.InvestSkill(rifle, GrowthSkill.Q, i), Is.EqualTo(InvestmentResult.Applied));
                Assert.That(actor.AttackProfile.CriticalMultiplier, Is.EqualTo(3.5 + 2 * i));
                Assert.That(scoutCombat.AttackProfile.CriticalMultiplier, Is.EqualTo(1.5));
                Assert.That(scoutCombat.MarksmanshipRank, Is.Zero);
            }
            yield return new WaitForSeconds(.2f);
            var qButton = GameObject.Find("Skill Q");
            Assert.That(qButton, Is.Not.Null);
            Assert.That(command.ActiveDefinition(GrowthSkill.Q)?.IsMarksmanship, Is.True);
            EventSystem.current.SetSelectedGameObject(qButton);
            yield return new WaitForSeconds(.2f);
            var tooltip = GameObject.Find("Training Tooltip");
            Assert.That(tooltip, Is.Not.Null);
            Assert.That(tooltip.GetComponent<Text>().text, Is.EqualTo(
                UiText.Get("TrainingTooltip", UiText.Get("SkillMarksmanship"), 4, 10, 20, 800)));
            Assert.That(GameObject.Find("Combat Stats").GetComponent<Text>().text, Is.EqualTo(
                UiText.Get("CombatStatsNight", .95, .25, 9.5)));

            EventSystem.current.SetSelectedGameObject(null);
            encounter.WorldTime.TryRestore(new WorldTimeState(0));
            yield return new WaitForSeconds(.2f);
            Assert.That(GameObject.Find("Training Tooltip"), Is.Null);
            Assert.That(GameObject.Find("Combat Stats").GetComponent<Text>().text, Is.EqualTo(
                UiText.Get("CombatStatsDay", 1d, .25, 9.5)));
            var guaranteed = CombatDamage.Attack(actor.AttackProfile, 1, 0, 1, 1, 0, 0, 0, 300);
            Assert.That(guaranteed.Hit, Is.True);
        }
    }
}
