using System.Collections;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UI;

namespace TaskForce.Rts.Tests
{
    public sealed class Map01AutoGrowthTests
    {
        [UnityTest]
        public IEnumerator FormationPresetRestoresAndMatchEditsRemainIndependent()
        {
            string key = "taskforce.qa-tests." + System.Guid.NewGuid().ToString("N");
            try
            {
                yield return SceneManager.LoadSceneAsync("Map01Floors");
                yield return null;
                Object.FindFirstObjectByType<FormationPanel>().GrowthPresetKey = key;
                var team = GameObject.Find("Team Name").GetComponent<InputField>();
                team.text = "Planner";
                Click("Add Rifleman (3 max)");
                Click("Add Medic (2 max)");
                Click("Leader 1");
                Click("Formation Plan 1");
                var auto = Button("Growth Plan Auto").GetComponentInChildren<Text>();
                Assert.That(auto.text, Is.EqualTo(UiText.Get("PlanOff")));
                ResetFirstCell("Growth Plan AP 1", GrowthInvestment.AttributeCount);
                ResetFirstCell("Growth Plan SP 1", GrowthInvestment.SkillCount);
                for (int level = 2; level <= 4; level++)
                {
                    ResetFirstCell($"Growth Plan AP {level}", GrowthInvestment.AttributeCount);
                    ResetFirstCell($"Growth Plan SP {level}", GrowthInvestment.SkillCount);
                }
                Click("Growth Plan AP 1");
                Click("Growth Plan SP 1");
                Click("Growth Plan Auto");
                Click("Growth Plan Close");
                Click("Save Squad Preset");

                yield return SceneManager.LoadSceneAsync("Map01Floors");
                yield return null;
                Object.FindFirstObjectByType<FormationPanel>().GrowthPresetKey = key;
                Click("Load Squad Preset");
                Assert.That(GameObject.Find("Team Name").GetComponent<InputField>().text, Is.EqualTo("Planner"));
                Click("Start combat");
                yield return null;
                var selection = Object.FindFirstObjectByType<UnitSelection>();
                var unit = selection.Units[0];
                var other = selection.Units[1];
                Assert.That(unit.GetComponent<Combatant>().Maximum, Is.EqualTo(325));
                Assert.That(unit.Progression.SkillRank(GrowthSkill.Q), Is.EqualTo(1));
                Assert.That(other.Progression.SkillPoints, Is.EqualTo(1));

                selection.SelectSingle(unit, false);
                Click("Unit Details Button");
                Click("Growth Panel Button");
                Click("Open Growth Plan");
                Assert.That(Button("Growth Plan AP 1").interactable, Is.False);
                ResetFirstCell("Growth Plan AP 2", GrowthInvestment.AttributeCount);
                Click("Growth Plan AP 2");
                Click("Growth Plan Auto");
                unit.Progression.AwardExperience(100);
                Assert.That(unit.Progression.AttributePoints, Is.EqualTo(1));
                Click("Growth Plan Auto");
                Assert.That(unit.GetComponent<Combatant>().Maximum, Is.EqualTo(350));
                Assert.That(unit.Progression.AttributePoints, Is.Zero);

                unit.Progression.AwardExperience(150);
                ResetFirstCell("Growth Plan AP 3", GrowthInvestment.AttributeCount);
                Click("Growth Plan AP 3");
                Click("Growth Plan AP 3");
                Assert.That(unit.Progression.AttributePoints, Is.EqualTo(1));
                Click("Growth Plan Apply");
                Assert.That(unit.Progression.AttributeRank(GrowthAttribute.Energy), Is.EqualTo(1));
                Assert.That(unit.Progression.AttributePoints, Is.Zero);

                unit.HasExtracted = true;
                unit.AutoGrowth.Plan.SetChoice(false, 3, (int)GrowthAttribute.Mobility + 1);
                unit.Progression.AwardExperience(200);
                Assert.That(unit.AutoGrowth.AttributeHold, Is.EqualTo((4, InvestmentResult.Inactive)));
                Assert.That(unit.Progression.AttributePoints, Is.EqualTo(1));

                yield return SceneManager.LoadSceneAsync("Map01Floors");
                yield return null;
                Object.FindFirstObjectByType<FormationPanel>().GrowthPresetKey = key;
                Click("Load Squad Preset");
                Click("Start combat");
                yield return null;
                unit = Object.FindFirstObjectByType<UnitSelection>().Units[0];
                Assert.That(unit.GetComponent<Combatant>().Maximum, Is.EqualTo(325));
                Assert.That(unit.Progression.Level, Is.EqualTo(1));
                Assert.That(unit.AutoGrowth.Spent(false, 0), Is.True);
                Assert.That(unit.AutoGrowth.Plan.Choice(false, 1), Is.EqualTo(GrowthPlan.Skip));
            }
            finally
            {
                PlayerPrefs.DeleteKey(key);
                PlayerPrefs.Save();
            }
        }

        private static void ResetFirstCell(string name, int count)
        {
            var button = Button(name);
            for (int i = 0; i < count && !button.GetComponentInChildren<Text>().text.EndsWith("—"); i++)
                button.onClick.Invoke();
            Assert.That(button.GetComponentInChildren<Text>().text, Does.EndWith("—"));
        }

        private static Button Button(string name) => GameObject.Find(name).GetComponent<Button>();

        private static void Click(string name)
        {
            var control = Button(name);
            Assert.That(control.interactable, Is.True, name);
            control.onClick.Invoke();
        }
    }
}
