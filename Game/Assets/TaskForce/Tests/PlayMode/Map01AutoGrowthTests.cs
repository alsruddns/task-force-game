using System.Collections;
using System.IO;
using System.Linq;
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
        public IEnumerator Map01AttributePanelRejectsAStaleClickAfterChangingSelectedMember()
        {
            string folder = Path.Combine(Path.GetTempPath(), "TaskForce-AttributeSelection-" + System.Guid.NewGuid().ToString("N"));
            float originalScale = Time.timeScale;
            UnitCommand.Map01RosterTestDirectoryOverride = folder;
            UnitCommand.SelectMap01RosterTest(false);
            try
            {
                yield return SceneManager.LoadSceneAsync("Map01");
                yield return null;
                Click("Toggle Map01 roster test");
                yield return null;
                yield return null;
                var command = Object.FindFirstObjectByType<UnitCommand>();
                GameObject.Find("Team Name").GetComponent<InputField>().text = "Independent growth";
                Click("Map01 Test Add medic");
                Click("Map01 Test Add scout");
                Click("Leader 1");
                Click("Start combat");
                yield return null;
                yield return null;

                var first = command.SquadMembers[0];
                var second = command.SquadMembers[1];
                string firstId = first.UnitId, secondId = second.UnitId;
                first.Progression.AwardExperience(1.425m);
                second.Progression.AwardExperience(2.375m);
                var selection = command.GetComponent<UnitSelection>();
                selection.SelectSingle(first, false);
                yield return null;
                var hud = Object.FindFirstObjectByType<PrototypeHud>();
                Assert.That(hud.ToggleAttributeInvestment(), Is.True);
                var healthRow = GameObject.Find("Invest Health").GetComponent<Button>();
                Assert.That(healthRow.interactable, Is.True);

                selection.SelectSingle(second, false);
                healthRow.onClick.Invoke();
                Assert.That(first.Progression.AttributePoints, Is.EqualTo(1));
                Assert.That(second.Progression.AttributePoints, Is.EqualTo(1));
                Assert.That(first.Progression.AttributeRank(GrowthAttribute.Health), Is.Zero);
                Assert.That(second.Progression.AttributeRank(GrowthAttribute.Health), Is.Zero);

                yield return null;
                Assert.That(hud.AttributeInvestmentOpen, Is.True);
                Assert.That(healthRow.interactable, Is.True);
                healthRow.onClick.Invoke();
                Assert.That(second.Progression.AttributeRank(GrowthAttribute.Health), Is.EqualTo(1));
                Assert.That(second.Progression.AttributePoints, Is.Zero);
                Assert.That(second.Progression.SkillPoints, Is.EqualTo(1));
                Assert.That(hud.AttributeInvestmentOpen, Is.False);

                Click("Pause Match");
                Click("Save and End Match Session");
                Click("Confirm Match Save");
                yield return null;
                yield return null;
                command = Object.FindFirstObjectByType<UnitCommand>();
                Click("Match Save Browser");
                if (GameObject.Find("Open Manual Saves").GetComponent<Button>().interactable) Click("Open Manual Saves");
                Click("Continue Slot 0");
                yield return null;
                yield return null;

                first = command.SquadMembers.Single(member => member.UnitId == firstId);
                second = command.SquadMembers.Single(member => member.UnitId == secondId);
                Assert.That(first.Progression.TotalEarnedExperience, Is.EqualTo(1.425m));
                Assert.That(first.Progression.Experience, Is.EqualTo(1.425m));
                Assert.That(first.Progression.AttributePoints, Is.EqualTo(1));
                Assert.That(first.Progression.AttributeRank(GrowthAttribute.Health), Is.Zero);
                Assert.That(second.Progression.TotalEarnedExperience, Is.EqualTo(2.375m));
                Assert.That(second.Progression.Experience, Is.EqualTo(2.375m));
                Assert.That(second.Progression.AttributeRank(GrowthAttribute.Health), Is.EqualTo(1));
                Assert.That(second.Progression.AttributePoints, Is.Zero);
                Assert.That(second.Progression.SkillPoints, Is.EqualTo(1));
            }
            finally
            {
                Time.timeScale = originalScale;
                UnitCommand.SelectMap01RosterTest(false);
                UnitCommand.Map01RosterTestDirectoryOverride = null;
                if (Directory.Exists(folder)) Directory.Delete(folder, true);
            }

            static void Click(string name) => GameObject.Find(name).GetComponent<Button>().onClick.Invoke();
        }

        [UnityTest]
        public IEnumerator ManualSkillCreditsLaterEligiblePresetCellAcrossMainMatchResume()
        {
            string folder = Path.Combine(Path.GetTempPath(), "TaskForce-85L-" + System.Guid.NewGuid().ToString("N"));
            try
            {
                yield return SceneManager.LoadSceneAsync("Map01");
                yield return null;
                var command = Object.FindFirstObjectByType<UnitCommand>();
                var profile = new TraitProfile();
                command.UseIsolatedSaves(folder);
                Assert.That(Map01Probe.PrepareRosterProbe(command, profile, 1), Is.True);
                Click("Start combat");
                var roaming = command.ActiveEncounter.Roaming;
                for (int slot = 0; slot < roaming.Planned && roaming.Skipped < roaming.Planned; slot++)
                    roaming.Advance(.00001, _ => RoamingBlock.Terrain);
                yield return null;
                yield return null;

                var unit = command.SquadMembers.Single();
                var progress = unit.Progression;
                var plan = new GrowthPlan { Enabled = true };
                plan.SetChoice(true, 0, (int)GrowthSkill.R + 1);
                plan.SetChoice(true, 1, (int)GrowthSkill.Q + 1);
                plan.SetChoice(true, 2, (int)GrowthSkill.Q + 1);
                Assert.That(unit.AutoGrowth.ApplyPreset(plan), Is.True);
                progress.AwardExperience(100);
                Assert.That(progress.Level, Is.EqualTo(2));
                Assert.That(unit.AutoGrowth.SkillHold, Is.EqualTo((1, InvestmentResult.LevelLocked)));
                command.GetComponent<UnitSelection>().SelectSingle(unit, false);
                Assert.That(Object.FindFirstObjectByType<PrototypeHud>().ToggleSkillInvestment(), Is.True);
                yield return null;
                Click("Invest Q");

                Assert.That(progress.SkillRank(GrowthSkill.Q), Is.EqualTo(1));
                Assert.That(progress.SkillPoints, Is.EqualTo(1));
                Assert.That(unit.AutoGrowth.Spent(true, 0), Is.False);
                Assert.That(unit.AutoGrowth.Spent(true, 1), Is.True);
                Assert.That(unit.AutoGrowth.Spent(true, 2), Is.False, "A manual point only completes one reached row.");
                Assert.That(unit.AutoGrowth.SkillHold, Is.EqualTo((1, InvestmentResult.LevelLocked)));

                Click("Pause Match");
                Click("Save and End Match Session");
                Click("Confirm Match Save");
                yield return null;
                yield return null;
                command = Object.FindFirstObjectByType<UnitCommand>();
                command.UseIsolatedSaves(folder);
                command.GetComponent<FormationPanel>().UseTraitProfile(profile);
                yield return null;
                Click("Match Save Browser");
                if (Button("Open Manual Saves").interactable) Click("Open Manual Saves");
                Click("Continue Slot 0");
                yield return null;
                yield return null;

                unit = command.SquadMembers.Single();
                progress = unit.Progression;
                Assert.That(unit.AutoGrowth.Spent(true, 1), Is.True);
                Assert.That(unit.AutoGrowth.SkillHold, Is.EqualTo((1, InvestmentResult.LevelLocked)));
                progress.AwardExperience(900);
                Assert.That(progress.Level, Is.EqualTo(6));
                Assert.That(progress.SkillRank(GrowthSkill.R), Is.EqualTo(1));
                Assert.That(progress.SkillRank(GrowthSkill.Q), Is.EqualTo(2));
                Assert.That(progress.SkillPoints, Is.EqualTo(3));
                Assert.That(unit.AutoGrowth.SkillHold, Is.Null);
            }
            finally
            {
                if (Directory.Exists(folder))
                {
                    foreach (var category in Directory.GetDirectories(folder))
                    {
                        foreach (var file in Directory.GetFiles(category)) File.Delete(file);
                        Directory.Delete(category);
                    }
                    Directory.Delete(folder);
                }
            }
        }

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

        [UnityTest]
        public IEnumerator SoloEscDiscardsUnappliedGrowthDraftAndPreservesManualPoint() => VerifyGrowthEscape(1);

        [UnityTest]
        public IEnumerator EightMemberGrowthDraftClosesWithoutPausingOrChangingOtherPlans() => VerifyGrowthEscape(8);

        private static IEnumerator VerifyGrowthEscape(int members)
        {
            string suffix = System.Guid.NewGuid().ToString("N");
            string folder = Path.Combine(Path.GetTempPath(), "TaskForce-26A-" + suffix);
            string presetKey = "taskforce.qa-26a." + suffix;
            float scale = Time.timeScale;
            try
            {
                yield return SceneManager.LoadSceneAsync("Map01");
                yield return null;
                var command = Object.FindFirstObjectByType<UnitCommand>();
                var profile = new TraitProfile();
                command.UseIsolatedSaves(folder);
                command.GetComponent<FormationPanel>().GrowthPresetKey = presetKey;
                Assert.That(Map01Probe.PrepareRosterProbe(command, profile, members), Is.True);
                Click("Formation Plan 1");
                Assert.That(Button("Growth Plan Auto").GetComponentInChildren<Text>().text, Is.EqualTo(UiText.Get("PlanOff")));
                SetAttributeCell(1, GrowthAttribute.Health);
                SetAttributeCell(20, GrowthAttribute.Energy);
                ResetFirstCell("Growth Plan AP 2", GrowthInvestment.AttributeCount);
                ResetFirstCell("Growth Plan SP 1", GrowthInvestment.SkillCount);
                ResetFirstCell("Growth Plan SP 2", GrowthInvestment.SkillCount);
                Click("Growth Plan Close");
                if (members == 8)
                {
                    Click("Formation Plan 2");
                    SetAttributeCell(1, GrowthAttribute.Energy);
                    Click("Growth Plan Close");
                }
                Click("Save Squad Preset");
                Click("Load Squad Preset");
                Click("Start combat");
                var roaming = command.ActiveEncounter.Roaming;
                for (int slot = 0; slot < roaming.Planned && roaming.Skipped < roaming.Planned; slot++)
                    roaming.Advance(.00001, _ => RoamingBlock.Terrain);
                Assert.That(roaming.Skipped, Is.EqualTo(roaming.Planned));
                yield return null;
                yield return null;

                var ids = command.SquadMembers.Select(member => member.UnitId).ToArray();
                var unit = command.SquadMembers[0];
                var progress = unit.Progression;
                Assert.That(unit.AutoGrowth.Plan.Enabled, Is.False);
                Assert.That(progress.AttributePoints, Is.EqualTo(1));
                command.GetComponent<UnitSelection>().SelectSingle(unit, false);
                Click("Unit Details Button");
                Click("Growth Panel Button");
                Click("Invest Health");
                Assert.That(progress.AttributeRank(GrowthAttribute.Health), Is.EqualTo(1));
                Assert.That(progress.AttributePoints, Is.Zero);

                Click("Open Growth Plan");
                Assert.That(Button("Growth Plan AP 1").interactable, Is.False, "The manual investment completes the matching cell.");
                SetAttributeCell(2, GrowthAttribute.Energy);
                Assert.That(command.GetComponent<RtsInputController>().HandleEscape(), Is.True);
                Assert.That(GameObject.Find("Growth Plan Card"), Is.Null, "Escape must dismiss the growth plan.");
                Assert.That(Time.timeScale, Is.EqualTo(scale), "Closing the growth plan must leave the match running.");
                Assert.That(unit.AutoGrowth.Plan.Choice(false, 1), Is.EqualTo(GrowthPlan.Skip));

                Click("Pause Match");
                Click("Save and End Match Session");
                Click("Confirm Match Save");
                yield return null;
                yield return null;
                command = Object.FindFirstObjectByType<UnitCommand>();
                command.UseIsolatedSaves(folder);
                command.GetComponent<FormationPanel>().UseTraitProfile(profile);
                yield return null;
                Click("Match Save Browser");
                if (Button("Open Manual Saves").interactable) Click("Open Manual Saves");
                Click("Continue Slot 0");
                yield return null;
                yield return null;

                Assert.That(command.SquadMembers.Select(member => member.UnitId), Is.EqualTo(ids));
                unit = command.SquadMembers[0];
                progress = unit.Progression;
                Assert.That(unit.AutoGrowth.Plan.Enabled, Is.False);
                Assert.That(unit.AutoGrowth.Spent(false, 0), Is.True);
                Assert.That(unit.AutoGrowth.Plan.Choice(false, 1), Is.EqualTo(GrowthPlan.Skip));
                Assert.That(unit.AutoGrowth.Plan.Choice(false, 19), Is.EqualTo((int)GrowthAttribute.Energy + 1));
                Assert.That(progress.AttributePoints, Is.Zero);
                if (members == 8)
                {
                    var other = command.SquadMembers[1];
                    Assert.That(other.AutoGrowth.Plan.Choice(false, 0), Is.EqualTo((int)GrowthAttribute.Energy + 1));
                    Assert.That(other.Progression.AttributePoints, Is.EqualTo(1));
                }

                progress.AwardExperience(100);
                command.GetComponent<UnitSelection>().SelectSingle(unit, false);
                Click("Unit Details Button");
                Click("Growth Panel Button");
                Click("Open Growth Plan");
                Click("Growth Plan Auto");
                Assert.That(unit.AutoGrowth.Plan.Enabled, Is.True);
                Assert.That(progress.AttributeRank(GrowthAttribute.Health), Is.EqualTo(1));
                Assert.That(progress.AttributeRank(GrowthAttribute.Energy), Is.Zero);
                Assert.That(progress.AttributePoints, Is.EqualTo(1));
            }
            finally
            {
                Time.timeScale = scale;
                PlayerPrefs.DeleteKey(presetKey);
                if (Directory.Exists(folder))
                {
                    foreach (var category in Directory.GetDirectories(folder))
                    {
                        foreach (var file in Directory.GetFiles(category)) File.Delete(file);
                        Directory.Delete(category);
                    }
                    Directory.Delete(folder);
                }
            }
        }

        private static void SetAttributeCell(int level, GrowthAttribute attribute)
        {
            string name = $"Growth Plan AP {level}";
            string label = "AP " + UiText.Get("Plan" + attribute);
            for (int i = 0; i <= GrowthInvestment.AttributeCount; i++)
            {
                if (Button(name).GetComponentInChildren<Text>().text == label) return;
                Click(name);
            }
            Assert.Fail(label);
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
