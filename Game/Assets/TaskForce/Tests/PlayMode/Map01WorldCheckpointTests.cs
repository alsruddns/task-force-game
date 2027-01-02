using System;
using System.Collections;
using System.IO;
using System.Linq;
using System.Reflection;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UI;

namespace TaskForce.Rts.Tests
{
    public sealed class Map01WorldCheckpointTests
    {
        [UnityTest]
        public IEnumerator Map01SameRoleTraitEditorIdentifiesTheMemberAndContinuePreservesTheirOrder()
        {
            string key = "TaskForce-SameRoleTraits-" + Guid.NewGuid().ToString("N");
            string folder = Path.Combine(Path.GetTempPath(), key);
            float scale = Time.timeScale;
            UnitCommand.SelectMap01RosterTest(false);
            UnitCommand.Map01RosterTestDirectoryOverride = folder;
            UnitCommand.Map01RosterTestShortcutPreferenceOverride = key;
            try
            {
                yield return SceneManager.LoadSceneAsync("Map01");
                yield return null;
                ClickRosterTestButton("Toggle Map01 roster test");
                yield return null;
                yield return null;

                var availableRoles = UnityEngine.Object.FindObjectsByType<Button>(FindObjectsSortMode.None)
                    .Where(button => button.name.StartsWith("Map01 Test Add ", StringComparison.Ordinal)).ToArray();
                Assert.That(availableRoles.Length, Is.EqualTo(21));
                Assert.That(availableRoles.All(button => button.interactable), Is.True);
                GameObject.Find("Team Name").GetComponent<InputField>().text = "Independent riflemen";
                for (int i = 0; i < 4; i++) ClickRosterTestButton("Map01 Test Add rifleman");
                GameObject.Find("Member name 1").GetComponent<InputField>().onEndEdit.Invoke("Ash");
                GameObject.Find("Member name 2").GetComponent<InputField>().onEndEdit.Invoke("Ash");
                GameObject.Find("Member name 3").GetComponent<InputField>().onEndEdit.Invoke("Birch");
                ClickRosterTestButton("Leader 3");

                ClickRosterTestButton("Formation Traits 1");
                Assert.That(TraitTitle(), Is.EqualTo(UiText.Get("FormationMemberTraitsTitle", 1, "Ash")));
                ClickRosterTestButton("Test trait physical");
                ClickVisibleTrait("energy-circulation");
                ClickRosterTestButton("Close Traits");
                ClickRosterTestButton("Formation Traits 2");
                Assert.That(TraitTitle(), Is.EqualTo(UiText.Get("FormationMemberTraitsTitle", 2, "Ash")));
                ClickVisibleTrait("steel-heart");
                ClickRosterTestButton("Close Traits");
                ClickRosterTestButton("Formation Traits 3");
                Assert.That(TraitTitle(), Is.EqualTo(UiText.Get("FormationMemberTraitsTitle", 3, "Birch")));
                ClickRosterTestButton("Close Traits");
                ClickRosterTestButton("Start combat");
                yield return null;
                yield return null;

                var command = UnityEngine.Object.FindFirstObjectByType<UnitCommand>();
                var ids = command.SquadMembers.Select(unit => unit.UnitId).ToArray();
                Assert.That(ids.Distinct().Count(), Is.EqualTo(4));
                AssertOrderAndTraits(command);
                command.GetComponent<UnitSelection>().SelectSingle(command.SquadMembers[0], false);
                AssertCycle(command, 1);

                ClickRosterTestButton("Pause Match");
                ClickRosterTestButton("Save and End Match Session");
                ClickRosterTestButton("Confirm Match Save");
                yield return null;
                yield return null;
                command = UnityEngine.Object.FindFirstObjectByType<UnitCommand>();
                ClickRosterTestButton("Match Save Browser");
                if (GameObject.Find("Open Manual Saves").GetComponent<Button>().interactable)
                    ClickRosterTestButton("Open Manual Saves");
                ClickRosterTestButton("Continue Slot 0");
                yield return null;
                yield return null;

                Assert.That(command.SquadMembers.Select(unit => unit.UnitId), Is.EqualTo(ids));
                AssertOrderAndTraits(command);
                Assert.That(command.GetComponent<UnitSelection>().Selected.Single().UnitId, Is.EqualTo(ids[1]));
                AssertCycle(command, 2);
                AssertCycle(command, 3);
                AssertCycle(command, 0);
            }
            finally
            {
                Time.timeScale = scale;
                UnitCommand.SelectMap01RosterTest(false);
                UnitCommand.Map01RosterTestDirectoryOverride = null;
                UnitCommand.Map01RosterTestShortcutPreferenceOverride = null;
                PlayerPrefs.DeleteKey(key);
                if (Directory.Exists(folder)) Directory.Delete(folder, true);
            }

            static string TraitTitle() => GameObject.Find("Trait member title").GetComponent<Text>().text;

            static void ClickVisibleTrait(string id)
            {
                for (var next = GameObject.Find("Next test traits").GetComponent<Button>();
                    GameObject.Find("Test trait " + id) == null && next.interactable;)
                    ClickRosterTestButton(next.name);
                ClickRosterTestButton("Test trait " + id);
            }

            static void AssertOrderAndTraits(UnitCommand command)
            {
                var members = command.SquadMembers.Select(unit => unit.DeploymentMember).ToArray();
                Assert.That(members.Select(member => member.Id), Is.EqualTo(new[] { 1, 2, 3, 4 }));
                Assert.That(members.Select(member => member.Name).Take(3), Is.EqualTo(new[] { "Ash", "Ash", "Birch" }));
                Assert.That(command.SquadMembers.Select(unit => unit.IsLeader), Is.EqualTo(new[] { false, false, true, false }));
                Assert.That(members.Select(member => member.TraitAt(0)), Is.EqualTo(new[]
                    { CommonTrait.Physical, CommonTrait.SteelHeart, CommonTrait.None, CommonTrait.None }));
                Assert.That(members.Select(member => member.TraitAt(1)), Is.EqualTo(new[]
                    { CommonTrait.EnergyCirculation, CommonTrait.None, CommonTrait.None, CommonTrait.None }));
            }

            static void AssertCycle(UnitCommand command, int index)
            {
                var input = command.GetComponent<RtsInputController>();
                Assert.That(command.Display.Shortcuts[ShortcutAction.CycleAndFocus], Is.EqualTo(Key.Tab));
                input.CycleAndFocusSquadMember();
                var next = command.SquadMembers[index];
                Assert.That(command.GetComponent<UnitSelection>().Selected.Single(), Is.SameAs(next));
                Assert.That(Vector2.Distance(input.CameraController.Focus, MapRoute.Flat(next.transform.position)), Is.LessThan(.01f));
            }
        }

        [UnityTest]
        public IEnumerator Map01ManualSkillInvestmentRejectsUnavailableSlotsAndSpendsOnlySelectedMemberPoints()
        {
            string folder = Path.Combine(Path.GetTempPath(), "TaskForce-SkillInvestment-" + Guid.NewGuid().ToString("N"));
            float scale = Time.timeScale;
            var inputSettings = InputSystem.settings;
            var background = inputSettings.backgroundBehavior;
            var editor = inputSettings.editorInputBehaviorInPlayMode;
            Keyboard keyboard = null;
            UnitCommand.Map01RosterTestDirectoryOverride = folder;
            UnitCommand.SelectMap01RosterTest(false);
            try
            {
                inputSettings.backgroundBehavior = InputSettings.BackgroundBehavior.IgnoreFocus;
                inputSettings.editorInputBehaviorInPlayMode =
                    InputSettings.EditorInputBehaviorInPlayMode.AllDeviceInputAlwaysGoesToGameView;
                yield return SceneManager.LoadSceneAsync("Map01");
                yield return null;
                ClickRosterTestButton("Toggle Map01 roster test");
                yield return null;
                yield return null;
                GameObject.Find("Team Name").GetComponent<InputField>().text = "Skill investment";
                ClickRosterTestButton("Map01 Test Add " + DevelopmentDemolition.RoleId);
                ClickRosterTestButton("Map01 Test Add " + DevelopmentRoleCatalog.LogisticsRoleId);
                ClickRosterTestButton("Leader 1");
                ClickRosterTestButton("Start combat");
                yield return null;
                yield return null;

                var command = UnityEngine.Object.FindFirstObjectByType<UnitCommand>();
                Assert.That(command.ActiveEncounter.IsolatedRoleRoster, Is.True);
                var demolition = command.SquadMembers[0];
                var logistics = command.SquadMembers[1];
                Assert.That(demolition.Progression.SkillPoints, Is.EqualTo(1));
                Assert.That(logistics.Progression.SkillPoints, Is.EqualTo(1));
                var menu = command.GetComponent<FormationPanel>();
                var input = command.GetComponent<RtsInputController>();
                input.enabled = false;
                keyboard = InputSystem.AddDevice<Keyboard>();
                var selection = command.GetComponent<UnitSelection>();
                selection.SelectSingle(demolition, false);
                yield return null;

                Press(Key.O);
                var preview = GameObject.Find("Invest Q").GetComponent<Button>();
                Assert.That(preview.interactable, Is.False);
                Assert.That(GameObject.Find("Invest W").GetComponent<Button>().interactable, Is.False);
                preview.onClick.Invoke();
                Press(Key.Q);
                Press(Key.W);
                Assert.That(demolition.Progression.SkillRank(GrowthSkill.Q), Is.Zero);
                Assert.That(demolition.Progression.SkillRank(GrowthSkill.W), Is.Zero);
                Assert.That(demolition.Progression.SkillPoints, Is.EqualTo(1));

                selection.SelectSingle(logistics, false);
                yield return null;
                Assert.That(GameObject.Find("Invest R").GetComponent<Button>().interactable, Is.False);
                Press(Key.R);
                Assert.That(logistics.Progression.SkillRank(GrowthSkill.R), Is.Zero);
                Assert.That(logistics.Progression.SkillPoints, Is.EqualTo(1));
                Press(Key.W);
                Assert.That(logistics.Progression.SkillRank(GrowthSkill.W), Is.EqualTo(1));
                Assert.That(logistics.Progression.SkillPoints, Is.Zero);
                Assert.That(demolition.Progression.SkillPoints, Is.EqualTo(1));
                Assert.That(GameObject.Find("Growth SP Tab"), Is.Null);

                void Press(Key key)
                {
                    InputSystem.QueueStateEvent(keyboard, new KeyboardState());
                    InputSystem.Update();
                    InputSystem.QueueStateEvent(keyboard, new KeyboardState(key));
                    InputSystem.Update();
                    Assert.That(input.ReadControlShortcuts(menu, keyboard, focused: true), Is.True, key.ToString());
                }
            }
            finally
            {
                if (keyboard != null) InputSystem.RemoveDevice(keyboard);
                inputSettings.backgroundBehavior = background;
                inputSettings.editorInputBehaviorInPlayMode = editor;
                Time.timeScale = scale;
                UnitCommand.SelectMap01RosterTest(false);
                UnitCommand.Map01RosterTestDirectoryOverride = null;
                if (Directory.Exists(folder)) Directory.Delete(folder, true);
            }
        }

        [UnityTest]
        public IEnumerator Map01MarksmanInvestsInTheSharedMarksmanshipPassiveAndResumes()
        {
            string folder = Path.Combine(Path.GetTempPath(), "TaskForce-MarksmanQ-" + Guid.NewGuid().ToString("N"));
            var settings = InputSystem.settings;
            var previousBackground = settings.backgroundBehavior;
            var previousEditor = settings.editorInputBehaviorInPlayMode;
            Keyboard keyboard = null;
            UnitCommand.Map01RosterTestDirectoryOverride = folder;
            UnitCommand.SelectMap01RosterTest(false);
            try
            {
                settings.backgroundBehavior = InputSettings.BackgroundBehavior.IgnoreFocus;
                settings.editorInputBehaviorInPlayMode =
                    InputSettings.EditorInputBehaviorInPlayMode.AllDeviceInputAlwaysGoesToGameView;
                yield return SceneManager.LoadSceneAsync("Map01");
                yield return null;
                ClickRosterTestButton("Toggle Map01 roster test");
                yield return null;
                yield return null;
                GameObject.Find("Team Name").GetComponent<InputField>().text = "Shared passive";
                ClickRosterTestButton("Map01 Test Add " + DevelopmentRoleCatalog.MarksmanRoleId);
                ClickRosterTestButton("Map01 Test Add rifleman");
                ClickRosterTestButton("Leader 1");
                ClickRosterTestButton("Start combat");
                yield return null;
                yield return null;

                var command = UnityEngine.Object.FindFirstObjectByType<UnitCommand>();
                var marksman = command.SquadMembers[0];
                var rifleman = command.SquadMembers[1];
                long marksmanId = marksman.DeploymentMember.Id;
                long riflemanId = rifleman.DeploymentMember.Id;
                var common = ClassSkills.Resolve(ClassSkills.Rifleman, GrowthSkill.Q);
                Assert.That(ClassSkills.Resolve(marksman.DeploymentMember.RoleId, GrowthSkill.Q), Is.SameAs(common));
                var actor = marksman.GetComponent<Combatant>();
                Assert.That(actor.MarksmanshipBonuses, Is.EqualTo((0d, 0d, 0d)));
                marksman.Progression.AwardExperience(450);
                var startingPoints = marksman.Progression.SkillPoints;
                var riflemanPoints = rifleman.Progression.SkillPoints;
                Assert.That(startingPoints, Is.GreaterThan(2));

                command.GetComponent<UnitSelection>().SelectSingle(marksman, false);
                var input = command.GetComponent<RtsInputController>();
                input.enabled = false;
                keyboard = InputSystem.AddDevice<Keyboard>();
                InputSystem.QueueStateEvent(keyboard, new KeyboardState(Key.O));
                InputSystem.Update();
                Assert.That(input.ReadControlShortcuts(command.GetComponent<FormationPanel>(), keyboard, focused: true), Is.True);
                Hover("Growth Q");
                yield return null;
                var preview = GameObject.Find("Investment Skill Tooltip").GetComponent<Text>();
                Assert.That(preview.text, Does.Contain(UiText.Get(common.LabelKey)));
                Assert.That(preview.text, Does.Contain(UiText.Get("SkillTooltipNext", 1)));
                Assert.That(preview.text, Does.Contain(UiText.Get("SkillTooltipRank", 4)));
                Assert.That(preview.text, Does.Contain(UiText.Get("SkillTooltipAccuracy", 10d)));
                ClickRosterTestButton("Invest Q");
                ClickRosterTestButton("Invest Q");
                Assert.That(marksman.Progression.SkillPoints, Is.EqualTo(startingPoints - 2));
                Assert.That(marksman.Progression.SkillRank(GrowthSkill.Q), Is.EqualTo(2));
                Assert.That(rifleman.Progression.SkillPoints, Is.EqualTo(riflemanPoints));
                Assert.That(actor.MarksmanshipBonuses, Is.EqualTo((.05d, .1d, 4d)));
                var hud = UnityEngine.Object.FindFirstObjectByType<PrototypeHud>();
                Assert.That(hud.CloseSkillInvestment(), Is.True);
                Hover("Skill Q");
                yield return null;
                var current = GameObject.Find("Training Tooltip").GetComponent<Text>().text;
                Assert.That(current, Is.EqualTo(UiText.Get("TrainingTooltip", UiText.Get(common.LabelKey),
                    2, 5d, 10d, 400d)));

                ClickRosterTestButton("Pause Match");
                ClickRosterTestButton("Save and End Match Session");
                ClickRosterTestButton("Confirm Match Save");
                yield return null;
                yield return null;
                command = UnityEngine.Object.FindFirstObjectByType<UnitCommand>();
                ClickRosterTestButton("Match Save Browser");
                if (GameObject.Find("Open Manual Saves").GetComponent<Button>().interactable)
                    ClickRosterTestButton("Open Manual Saves");
                ClickRosterTestButton("Continue Slot 0");
                yield return null;
                yield return null;

                marksman = command.SquadMembers.Single(member => member.DeploymentMember.Id == marksmanId);
                rifleman = command.SquadMembers.Single(member => member.DeploymentMember.Id == riflemanId);
                Assert.That(marksman.DeploymentMember.RoleId, Is.EqualTo(DevelopmentRoleCatalog.MarksmanRoleId));
                Assert.That(marksman.Progression.SkillRank(GrowthSkill.Q), Is.EqualTo(2));
                Assert.That(marksman.Progression.SkillPoints, Is.EqualTo(startingPoints - 2));
                Assert.That(marksman.GetComponent<Combatant>().MarksmanshipBonuses,
                    Is.EqualTo(ClassSkills.Marksmanship(ClassSkills.Rifleman, 2)));
                Assert.That(rifleman.Progression.SkillRank(GrowthSkill.Q), Is.Zero);
                Assert.That(rifleman.Progression.SkillPoints, Is.EqualTo(riflemanPoints));
            }
            finally
            {
                if (keyboard != null) InputSystem.RemoveDevice(keyboard);
                settings.backgroundBehavior = previousBackground;
                settings.editorInputBehaviorInPlayMode = previousEditor;
                UnitCommand.SelectMap01RosterTest(false);
                UnitCommand.Map01RosterTestDirectoryOverride = null;
                if (Directory.Exists(folder)) Directory.Delete(folder, true);
            }

            static void Hover(string name)
            {
                var trigger = GameObject.Find(name).GetComponent<UnityEngine.EventSystems.EventTrigger>();
                var data = new UnityEngine.EventSystems.PointerEventData(UnityEngine.EventSystems.EventSystem.current);
                trigger.triggers.Single(entry => entry.eventID == UnityEngine.EventSystems.EventTriggerType.PointerEnter)
                    .callback.Invoke(data);
            }
        }

        [UnityTest]
        public IEnumerator Map01AutoGrowthHoldsUnavailableSkillAcrossResumeUntilPlanIsEdited()
        {
            string folder = Path.Combine(Path.GetTempPath(), "TaskForce-AutoSkillInvestment-" + Guid.NewGuid().ToString("N"));
            float scale = Time.timeScale;
            UnitCommand.Map01RosterTestDirectoryOverride = folder;
            UnitCommand.SelectMap01RosterTest(false);
            try
            {
                yield return SceneManager.LoadSceneAsync("Map01");
                yield return null;
                ClickRosterTestButton("Toggle Map01 roster test");
                yield return null;
                yield return null;
                GameObject.Find("Team Name").GetComponent<InputField>().text = "Automatic growth";
                ClickRosterTestButton("Map01 Test Add " + DevelopmentDemolition.RoleId);
                ClickRosterTestButton("Map01 Test Add " + DevelopmentRoleCatalog.LogisticsRoleId);
                ClickRosterTestButton("Leader 1");
                ClickRosterTestButton("Formation Plan 1");
                ClickRosterTestButton("Growth Plan SP 1");
                Assert.That(GameObject.Find("Growth Plan SP 1").GetComponentInChildren<Text>().text,
                    Does.Contain(UiText.Get("GrowthSkillDisabledSlot", "Q")));
                for (int i = 0; i < 5; i++) ClickRosterTestButton("Growth Plan SP 2");
                ClickRosterTestButton("Growth Plan Auto");
                ClickRosterTestButton("Growth Plan Close");
                ClickRosterTestButton("Start combat");
                yield return null;
                yield return null;

                var command = UnityEngine.Object.FindFirstObjectByType<UnitCommand>();
                Assert.That(command.ActiveEncounter.IsolatedRoleRoster, Is.True);
                var unit = command.SquadMembers[0];
                string unitId = unit.UnitId;
                AssertHeld(unit, GrowthSkill.Q, 1);
                unit.Progression.AwardExperience(100);
                Assert.That(unit.Progression.Level, Is.EqualTo(2));
                AssertHeld(unit, GrowthSkill.Q, 2);

                OpenLivePlan(command, unit);
                ClickRosterTestButton("Growth Plan SP 1");
                Assert.That(GameObject.Find("Growth Plan SP 1").GetComponentInChildren<Text>().text,
                    Does.Contain(UiText.Get("GrowthSkillEmptySlot", "W")));
                ClickRosterTestButton("Growth Plan Apply");
                AssertHeld(unit, GrowthSkill.W, 2);
                ClickRosterTestButton("Growth Plan Close");
                ClickRosterTestButton("Pause Match");
                ClickRosterTestButton("Save and End Match Session");
                ClickRosterTestButton("Confirm Match Save");
                yield return null;
                yield return null;

                command = UnityEngine.Object.FindFirstObjectByType<UnitCommand>();
                ClickRosterTestButton("Match Save Browser");
                if (GameObject.Find("Open Manual Saves").GetComponent<Button>().interactable)
                    ClickRosterTestButton("Open Manual Saves");
                ClickRosterTestButton("Continue Slot 0");
                yield return null;
                yield return null;
                unit = command.SquadMembers[0];
                Assert.That(unit.UnitId, Is.EqualTo(unitId));
                AssertHeld(unit, GrowthSkill.W, 2);
                OpenLivePlan(command, unit);
                Assert.That(GameObject.Find("Growth Plan Holds").GetComponent<Text>().text,
                    Does.Contain(UiText.Get("PlanHold", "SP", 1, UiText.Get("PlanInvalidTarget"))));
                for (int i = 0; i < 4; i++) ClickRosterTestButton("Growth Plan SP 1");
                ClickRosterTestButton("Growth Plan Apply");
                Assert.That(unit.AutoGrowth.Spent(true, 0), Is.False);
                Assert.That(unit.AutoGrowth.Spent(true, 1), Is.True);
                Assert.That(unit.AutoGrowth.SkillHold, Is.Null);
                Assert.That(unit.Progression.SkillRank(GrowthSkill.Training), Is.EqualTo(1));
                Assert.That(unit.Progression.SkillPoints, Is.EqualTo(1));
                ClickRosterTestButton("Growth Plan Apply");
                Assert.That(unit.Progression.SkillPoints, Is.EqualTo(1));
            }
            finally
            {
                Time.timeScale = scale;
                UnitCommand.SelectMap01RosterTest(false);
                UnitCommand.Map01RosterTestDirectoryOverride = null;
                if (Directory.Exists(folder)) Directory.Delete(folder, true);
            }

            static void AssertHeld(SquadUnit unit, GrowthSkill skill, int points)
            {
                Assert.That(unit.AutoGrowth.SkillHold, Is.EqualTo((1, InvestmentResult.InvalidTarget)));
                Assert.That(unit.AutoGrowth.Spent(true, 0), Is.False);
                Assert.That(unit.AutoGrowth.Spent(true, 1), Is.False);
                Assert.That(unit.Progression.SkillRank(skill), Is.Zero);
                Assert.That(unit.Progression.SkillPoints, Is.EqualTo(points));
            }

            static void OpenLivePlan(UnitCommand command, SquadUnit unit)
            {
                command.GetComponent<UnitSelection>().SelectSingle(unit, false);
                var hud = UnityEngine.Object.FindFirstObjectByType<PrototypeHud>();
                if (!hud.SkillInvestmentOpen) Assert.That(hud.ToggleSkillInvestment(), Is.True);
                ClickRosterTestButton("Open Growth Plan");
            }
        }

        [UnityTest]
        public IEnumerator Map01TargetedRecoveryCreditsItemOwnerAndPersistsThroughContinue()
        {
            string folder = Path.Combine(Path.GetTempPath(), "TaskForce-ItemAid-" + Guid.NewGuid().ToString("N"));
            float scale = Time.timeScale;
            UnitCommand.Map01RosterTestDirectoryOverride = folder;
            UnitCommand.SelectMap01RosterTest(false);
            try
            {
                yield return SceneManager.LoadSceneAsync("Map01");
                yield return null;
                ClickRosterTestButton("Toggle Map01 roster test");
                yield return null;
                yield return null;
                GameObject.Find("Team Name").GetComponent<InputField>().text = "Recovery credit";
                ClickRosterTestButton("Map01 Test Add medic");
                ClickRosterTestButton("Map01 Test Add " + DevelopmentRoleCatalog.LogisticsRoleId);
                ClickRosterTestButton("Leader 1");
                ClickRosterTestButton("Start combat");
                yield return null;
                yield return null;

                var command = UnityEngine.Object.FindFirstObjectByType<UnitCommand>();
                Assert.That(command.ActiveEncounter.IsolatedRoleRoster, Is.True);
                var provider = command.SquadMembers[0];
                var recipient = command.SquadMembers[1];
                int providerId = provider.DeploymentMember.Id, recipientId = recipient.DeploymentMember.Id;
                var patient = recipient.GetComponent<Combatant>();
                Assert.That(provider.Navigation.Agent.Warp(recipient.transform.position), Is.True);
                command.GetComponent<UnitSelection>().SelectSingle(provider, false);
                patient.ReceiveDirectHealthDamage(50);
                Assert.That(patient.TryApplyInjury(Injury.Minor, Time.timeAsDouble), Is.True);
                Assert.That(patient.TryApplyInjury(Injury.Infection, Time.timeAsDouble), Is.True);

                var supplies = command.EncyclopediaEquipment.Supplies;
                var treatment = BeginAid(ItemDefinition.ForSupply(supplies.treatment));
                yield return new WaitForSeconds(.65f);
                Assert.That(treatment.Owner, Is.Null);
                Assert.That(patient.HasInjury(Injury.Minor), Is.False);
                Assert.That(patient.IsInfected, Is.True);
                var cure = BeginAid(ItemDefinition.ForSupply(supplies.infectionCure));
                yield return new WaitForSeconds(.65f);
                Assert.That(cure.Owner, Is.Null);
                Assert.That(patient.IsInfected, Is.False);
                double creditedHp = VerifyCredit();

                ClickRosterTestButton("Pause Match");
                ClickRosterTestButton("Save and End Match Session");
                ClickRosterTestButton("Confirm Match Save");
                yield return null;
                yield return null;
                command = UnityEngine.Object.FindFirstObjectByType<UnitCommand>();
                ClickRosterTestButton("Match Save Browser");
                if (GameObject.Find("Open Manual Saves").GetComponent<Button>().interactable)
                    ClickRosterTestButton("Open Manual Saves");
                ClickRosterTestButton("Continue Slot 0");
                yield return null;
                yield return null;
                Assert.That(VerifyCredit(), Is.EqualTo(creditedHp).Within(.001));

                ItemInstance BeginAid(ItemDefinition definition)
                {
                    var item = new ItemInstance(definition);
                    Assert.That(provider.Inventory.TryStore(item), Is.True);
                    int slot = Enumerable.Range(0, UnitInventory.GeneralSlots)
                        .Single(index => provider.Inventory.At(index) == item);
                    Assert.That(command.SelectManualInventorySlot(slot), Is.EqualTo(SupplyActionResult.AimItem));
                    Assert.That(command.ConfirmManualAid(provider, slot, item, recipient), Is.EqualTo(SupplyActionResult.Treating));
                    Assert.That(item.Owner, Is.SameAs(provider.Inventory));
                    return item;
                }

                double VerifyCredit()
                {
                    var encounter = command.ActiveEncounter;
                    var snapshot = MatchStatistics.Read(encounter.Statistics.Capture(encounter.StatisticsTime));
                    var given = snapshot.members.Single(row => row.id == providerId);
                    var received = snapshot.members.Single(row => row.id == recipientId);
                    Assert.That(given.allyHp, Is.GreaterThan(0).And.LessThan(supplies.treatment.healthRestored));
                    Assert.That(given.allyConditions, Is.EqualTo(2));
                    Assert.That(received.selfHp, Is.Zero);
                    Assert.That(received.selfConditions, Is.Zero);
                    Assert.That(received.receivedHp, Is.EqualTo(given.allyHp).Within(.001));
                    Assert.That(received.conditionsReceived, Is.EqualTo(2));
                    Assert.That(snapshot.team.allyHp, Is.EqualTo(given.allyHp).Within(.001));
                    return given.allyHp;
                }
            }
            finally
            {
                Time.timeScale = scale;
                UnitCommand.SelectMap01RosterTest(false);
                UnitCommand.Map01RosterTestDirectoryOverride = null;
                if (Directory.Exists(folder)) Directory.Delete(folder, true);
            }
        }

        [UnityTest]
        public IEnumerator Map01InfirmaryRecoveryCreditsOwnerBeforeAndAfterEvacuation()
        {
            string folder = Path.Combine(Path.GetTempPath(), "TaskForce-FacilityCredit-" + Guid.NewGuid().ToString("N"));
            float scale = Time.timeScale;
            UnitCommand.Map01RosterTestDirectoryOverride = folder;
            UnitCommand.SelectMap01RosterTest(false);
            try
            {
                yield return SceneManager.LoadSceneAsync("Map01");
                yield return null;
                ClickRosterTestButton("Toggle Map01 roster test");
                yield return null;
                yield return null;
                GameObject.Find("Team Name").GetComponent<InputField>().text = "Facility contribution";
                ClickRosterTestButton("Map01 Test Add engineer");
                ClickRosterTestButton("Map01 Test Add rifleman");
                ClickRosterTestButton("Leader 1");
                ClickRosterTestButton("Start combat");
                yield return null;
                yield return null;

                var command = UnityEngine.Object.FindFirstObjectByType<UnitCommand>();
                var encounter = command.ActiveEncounter;
                Assert.That(encounter.IsolatedRoleRoster, Is.True);
                var owner = command.SquadMembers[0];
                var recipient = command.SquadMembers[1];
                var patient = recipient.GetComponent<Combatant>();
                var originalPosition = recipient.transform.position;
                int ownerId = owner.DeploymentMember.Id, recipientId = recipient.DeploymentMember.Id;
                var pad = Map01Probe.CampfirePad;
                Assert.That(Map01Probe.InstallationResumeFixture.WarpForPlacement(owner, pad, Vector3.back), Is.True);
                command.GetComponent<UnitSelection>().SelectSingle(owner, false);
                var item = new ItemInstance(InventoryCatalog.FindPickup("field-infirmary"));
                Assert.That(owner.Inventory.TryStore(item), Is.True);
                int slot = Enumerable.Range(0, UnitInventory.GeneralSlots).Single(index => owner.Inventory.At(index) == item);
                Assert.That(command.UseInventorySlot(slot), Is.EqualTo(SupplyActionResult.AimItem));
                Assert.That(command.PlaceInventoryFlare(owner, slot, item, pad), Is.EqualTo(SupplyActionResult.Installing));
                encounter.AdvanceInstallations(Time.timeAsDouble + item.Definition.Duration + .1, .01f);
                var facility = encounter.Installations.Single(site => site.Item == item);
                Assert.That(recipient.Navigation.Agent.Warp(facility.transform.position + Vector3.right * 2), Is.True);

                double baseRate = patient.RecoveryRate(GrowthAttribute.Health) - facility.RecoveryRateAt(
                    InstallationKind.FieldInfirmary, patient.transform.position, Time.timeAsDouble);
                patient.ReceiveDirectHealthDamage(1);
                patient.Recover(1);
                Assert.That(patient.CurrentHealth, Is.EqualTo(patient.Maximum));
                double before = 1 - baseRate;
                VerifyCredit(before, 0);

                encounter.Evacuation.Advance(3000 - encounter.StatisticsTime);
                Assert.That(owner.Navigation.Agent.Warp(encounter.Evacuation.VisibleSite.Value), Is.True);
                Assert.That(command.BoardSelectedRescue(false), Is.EqualTo(SkillResult.Applied));
                Assert.That(owner.HasExtracted && !encounter.MatchEnded, Is.True);
                patient.ReceiveDirectHealthDamage(1);
                patient.Recover(1);
                patient.Recover(1);
                VerifyCredit(before, before);
                Assert.That(recipient.Navigation.Agent.Warp(originalPosition), Is.True);

                ClickRosterTestButton("Pause Match");
                ClickRosterTestButton("Save and End Match Session");
                ClickRosterTestButton("Confirm Match Save");
                yield return null;
                yield return null;
                command = UnityEngine.Object.FindFirstObjectByType<UnitCommand>();
                ClickRosterTestButton("Match Save Browser");
                if (GameObject.Find("Open Manual Saves").GetComponent<Button>().interactable)
                    ClickRosterTestButton("Open Manual Saves");
                ClickRosterTestButton("Continue Slot 0");
                yield return null;
                yield return null;
                encounter = command.ActiveEncounter;
                Assert.That(encounter, Is.Not.Null);
                Assert.That(command.SquadMembers.Single(unit => unit.DeploymentMember.Id == ownerId).HasExtracted, Is.True);
                VerifyCredit(before, before);

                encounter.Evacuation.Advance(3300 - encounter.StatisticsTime);
                encounter.ResolveMapEvacuation();
                Assert.That(encounter.MatchEnded, Is.True);
                yield return null;
                ClickRosterTestButton("Open Result Statistics");
                ClickRosterTestButton("Toggle Statistics Details");
                string value = before.ToString("0.##", System.Globalization.CultureInfo.InvariantCulture);
                string line = UiText.Get("StatisticsInstallationRecovery", value, "0", value, "0");
                Assert.That(GameObject.Find("Statistics Text").GetComponent<Text>().text, Does.Contain(line));
                ClickRosterTestButton("Statistics Next");
                Assert.That(GameObject.Find("Statistics Text").GetComponent<Text>().text, Does.Contain(line));

                void VerifyCredit(double beforeExtraction, double afterExtraction)
                {
                    var snapshot = MatchStatistics.Read(encounter.Statistics.Capture(encounter.StatisticsTime));
                    var ownerRow = snapshot.members.Single(row => row.id == ownerId);
                    var patientRow = snapshot.members.Single(row => row.id == recipientId);
                    double total = beforeExtraction + afterExtraction;
                    Assert.That(beforeExtraction, Is.Positive);
                    Assert.That(ownerRow.allyHp, Is.EqualTo(total).Within(.001));
                    Assert.That(ownerRow.installationHp, Is.EqualTo(total).Within(.001));
                    Assert.That(ownerRow.installationHpAfterExtraction, Is.EqualTo(afterExtraction).Within(.001));
                    Assert.That(patientRow.receivedHp, Is.EqualTo(total).Within(.001));
                    Assert.That(patientRow.selfHp, Is.Zero);
                    Assert.That(patientRow.naturalHp, Is.EqualTo(afterExtraction > 0 ? 2 * baseRate : baseRate).Within(.001));
                    Assert.That(snapshot.team.installationHp, Is.EqualTo(total).Within(.001));
                    Assert.That(snapshot.team.installationHpAfterExtraction, Is.EqualTo(afterExtraction).Within(.001));
                }
            }
            finally
            {
                Time.timeScale = scale;
                UnitCommand.SelectMap01RosterTest(false);
                UnitCommand.Map01RosterTestDirectoryOverride = null;
                if (Directory.Exists(folder)) Directory.Delete(folder, true);
            }
        }

        [UnityTest]
        public IEnumerator Map01SurvivalAndGrowthRecordsDriveResultViewsAndSorting()
        {
            string folder = Path.Combine(Path.GetTempPath(), "TaskForce-SurvivalStats-" + Guid.NewGuid().ToString("N"));
            float scale = Time.timeScale;
            UnitCommand.Map01RosterTestDirectoryOverride = folder;
            UnitCommand.SelectMap01RosterTest(false);
            try
            {
                yield return SceneManager.LoadSceneAsync("Map01");
                yield return null;
                ClickRosterTestButton("Toggle Map01 roster test");
                yield return null;
                yield return null;
                GameObject.Find("Team Name").GetComponent<InputField>().text = "Survival records";
                ClickRosterTestButton("Map01 Test Add rifleman");
                ClickRosterTestButton("Map01 Test Add medic");
                ClickRosterTestButton("Leader 1");
                ClickRosterTestButton("Start combat");
                yield return null;
                yield return null;

                var command = UnityEngine.Object.FindFirstObjectByType<UnitCommand>();
                var encounter = command.ActiveEncounter;
                Assert.That(encounter.IsolatedRoleRoster, Is.True);
                var first = command.SquadMembers[0];
                var second = command.SquadMembers[1];
                int firstId = first.DeploymentMember.Id, secondId = second.DeploymentMember.Id;
                var patient = first.GetComponent<Combatant>();
                first.Progression.AwardExperience(250);
                long firstLevel = first.Progression.Level;

                ClickRosterTestButton("Pause Match");
                double pausedAt = encounter.StatisticsTime;
                yield return new WaitForSecondsRealtime(.1f);
                Assert.That(encounter.StatisticsTime, Is.EqualTo(pausedAt));
                ClickRosterTestButton("Resume Match");
                yield return null;
                Assert.That(encounter.StatisticsTime, Is.GreaterThan(pausedAt));

                AdvanceTo(30);
                Assert.That(patient.TryApplyInjury(Injury.Critical, Time.timeAsDouble), Is.True);
                AdvanceTo(60);
                Assert.That(Snapshot().members[0].aliveSeconds, Is.EqualTo(60).Within(.001));
                AdvanceTo(90);
                patient.ReceiveDirectHealthDamage(patient.Maximum + 1, allowLastStand: false);
                Assert.That(patient.Alive, Is.False);
                AdvanceTo(120);
                Assert.That(Snapshot().members[0].aliveSeconds, Is.EqualTo(90).Within(.001));

                ClickRosterTestButton("Pause Match");
                ClickRosterTestButton("Save and End Match Session");
                ClickRosterTestButton("Confirm Match Save");
                yield return null;
                yield return null;
                command = UnityEngine.Object.FindFirstObjectByType<UnitCommand>();
                ClickRosterTestButton("Match Save Browser");
                if (GameObject.Find("Open Manual Saves").GetComponent<Button>().interactable)
                    ClickRosterTestButton("Open Manual Saves");
                ClickRosterTestButton("Continue Slot 0");
                yield return null;
                yield return null;

                encounter = command.ActiveEncounter;
                Assert.That(encounter, Is.Not.Null);
                first = command.SquadMembers[0];
                second = command.SquadMembers[1];
                patient = first.GetComponent<Combatant>();
                Assert.That(patient.Alive, Is.False);
                Assert.That(Snapshot().members[0].aliveSeconds, Is.EqualTo(90).Within(.001));
                AdvanceTo(150);
                Assert.That(patient.Revive(25, second.GetComponent<Combatant>()), Is.True);
                AdvanceTo(3000);
                Assert.That(first.Navigation.Agent.Warp(encounter.Evacuation.VisibleSite.Value), Is.True);
                command.GetComponent<UnitSelection>().SelectSingle(first, false);
                Assert.That(command.BoardSelectedRescue(false), Is.EqualTo(SkillResult.Applied));
                AdvanceTo(3300);
                encounter.ResolveMapEvacuation();

                var match = encounter.CompletedSurvival;
                Assert.That(match.elapsedMilliseconds, Is.EqualTo(3300000));
                var result = MatchStatistics.Read(match.detailedStatistics);
                Assert.That(result.members[0].aliveSeconds, Is.EqualTo(2940).Within(.001));
                Assert.That(result.members[1].aliveSeconds, Is.EqualTo(3300).Within(.001));
                Assert.That(result.members[0].earnedXp, Is.EqualTo("250"));
                Assert.That(match.members[0].level, Is.EqualTo(firstLevel));

                yield return null;
                ClickRosterTestButton("Open Result Statistics");
                Assert.That(Heading(), Is.EqualTo(UiText.Get("StatisticsTeam")));
                ClickRosterTestButton("Statistics Sort");
                ClickRosterTestButton("Statistics Next");
                Assert.That(Heading(), Does.Contain(MemberHeading(secondId)));
                ClickRosterTestButton("Statistics Previous");
                ClickRosterTestButton("Statistics Sort Direction");
                ClickRosterTestButton("Statistics Next");
                Assert.That(Heading(), Is.EqualTo(MemberHeading(firstId)));
                Assert.That(Body(), Does.Contain(UiText.Get("StatisticsMatchTime", "55:00")));
                Assert.That(Body(), Does.Contain(UiText.Get("ReturnCardSurvival", "49:00")));
                Assert.That(Body(), Does.Contain(UiText.Get("ReturnCardLevel", firstLevel)));
                Assert.That(Body(), Does.Contain(UiText.Get("StatisticsXp", "250", "0")));
                ClickRosterTestButton("Toggle Statistics Details");
                Assert.That(Body(), Does.Contain(UiText.Get("StatisticsMatchTime", "55:00")));
                Assert.That(Body(), Does.Contain(UiText.Get("ReturnCardLevel", firstLevel)));
                ClickRosterTestButton("Toggle Operation Return Card");
                Assert.That(Body(), Does.Contain(UiText.Get("ReturnCardLevel", firstLevel)));
                ClickRosterTestButton("Statistics Previous");
                ClickRosterTestButton("Statistics Sort");
                ClickRosterTestButton("Statistics Next");
                Assert.That(Heading(), Is.EqualTo(MemberHeading(secondId)));
                ClickRosterTestButton("Statistics Previous");
                ClickRosterTestButton("Statistics Sort");
                ClickRosterTestButton("Statistics Sort Direction");
                ClickRosterTestButton("Statistics Next");
                Assert.That(Heading(), Is.EqualTo(MemberHeading(firstId)));

                void AdvanceTo(double time) => encounter.Evacuation.Advance(time - encounter.StatisticsTime);
                MatchStatisticsSnapshot Snapshot() =>
                    MatchStatistics.Read(encounter.Statistics.Capture(encounter.StatisticsTime));
                string MemberHeading(int id)
                {
                    var row = match.members.Single(member => member.id == id);
                    return UiText.Get("StatisticsMember", row.id, SurvivalSettlementText.MemberName(row.role, row.label, row.name));
                }

                static string Heading() => GameObject.Find("Statistics Heading").GetComponent<Text>().text;
                static string Body() => GameObject.Find("Statistics Text").GetComponent<Text>().text;
            }
            finally
            {
                Time.timeScale = scale;
                UnitCommand.SelectMap01RosterTest(false);
                UnitCommand.Map01RosterTestDirectoryOverride = null;
                if (Directory.Exists(folder)) Directory.Delete(folder, true);
            }
        }

        [UnityTest]
        public IEnumerator Map01ManualRecoveryPreviewUsesPreparationDistanceAndClearsOnExit()
        {
            string folder = Path.Combine(Path.GetTempPath(), "TaskForce-RecoveryRange-" + Guid.NewGuid().ToString("N"));
            float scale = Time.timeScale;
            UnitCommand.Map01RosterTestDirectoryOverride = folder;
            UnitCommand.SelectMap01RosterTest(false);
            try
            {
                yield return SceneManager.LoadSceneAsync("Map01");
                yield return null;
                ClickRosterTestButton("Toggle Map01 roster test");
                yield return null;
                yield return null;
                GameObject.Find("Team Name").GetComponent<InputField>().text = "Recovery range";
                ClickRosterTestButton("Map01 Test Add medic");
                ClickRosterTestButton("Map01 Test Add " + DevelopmentRoleCatalog.LogisticsRoleId);
                ClickRosterTestButton("Leader 1");
                ClickRosterTestButton("Start combat");
                yield return null;
                yield return null;

                var command = UnityEngine.Object.FindFirstObjectByType<UnitCommand>();
                Assert.That(command.ActiveEncounter.IsolatedRoleRoster, Is.True);
                var medic = command.SquadMembers[0];
                var logistics = command.SquadMembers[1];
                var selection = command.GetComponent<UnitSelection>();
                var input = command.GetComponent<RtsInputController>();
                selection.SelectSingle(medic, false);
                var actor = medic.GetComponent<Combatant>();
                actor.ReceiveDirectHealthDamage(30);
                Assert.That(command.InvestSkill(medic, GrowthSkill.Q, 0), Is.EqualTo(InvestmentResult.Applied));
                Assert.That(ClassSkills.FirstAid.TryRank(medic.Progression, out var rank), Is.True);
                var item = new ItemInstance(ItemDefinition.ForSupply(command.EncyclopediaEquipment.Supplies.treatment));
                Assert.That(medic.Inventory.TryStore(item), Is.True);
                int slot = Enumerable.Range(0, UnitInventory.GeneralSlots).Single(index => medic.Inventory.At(index) == item);
                string itemButton = "Inventory F" + (slot + 1);
                input.OpenDetailedInventory();
                yield return null;

                Hover(itemButton);
                Assert.That(GameObject.Find("Inventory Damage Tooltip").GetComponent<Text>().text,
                    Does.Contain(UiText.Get("InventoryManualAidTooltip", UnitCommand.ManualAidRange, item.Definition.UseTime)));
                ClickRosterTestButton(itemButton);
                var preview = input.ReadManualAidRangePreview();
                Assert.That(preview.HasValue, Is.True);
                Assert.That(preview.Value.Origin, Is.EqualTo(medic.transform.position));
                Assert.That(preview.Value.Distance, Is.EqualTo(UnitCommand.ManualAidRange));
                Assert.That(preview.Value.Radius, Is.Zero);
                Assert.That(preview.Value.DistanceLabel, Is.EqualTo("RangePreviewAidPreparation"));
                Assert.That(input.HandleEscape(), Is.True);
                Assert.That(input.ReadManualAidRangePreview(), Is.Null);

                ClickRosterTestButton(itemButton);
                selection.SelectSingle(logistics, false);
                Assert.That(input.ReadManualAidRangePreview(), Is.Null);
                selection.SelectSingle(medic, false);
                yield return null;
                ClickRosterTestButton(itemButton);
                ClickRosterTestButton("Pause Match");
                Assert.That(input.ReadManualAidRangePreview(), Is.Null);
                ClickRosterTestButton("Resume Match");
                yield return null;
                Assert.That(input.ReadManualAidRangePreview(), Is.Null);

                ClickRosterTestButton(itemButton);
                input.ConfirmManualAidTarget(medic);
                Assert.That(medic.Inventory.HasManualAidReservation(item), Is.True);
                Assert.That(input.ReadManualAidRangePreview(), Is.Null);
                Assert.That(command.CancelManualAid(), Is.True);

                Hover("Skill Q");
                yield return null;
                Assert.That(GameObject.Find("Training Tooltip").GetComponent<Text>().text,
                    Does.Contain(UiText.Get("RangePreviewSkill", rank.Range)));
                ClickRosterTestButton("Skill Q");
                Assert.That(input.ReadRangePreview()?.Distance, Is.EqualTo(rank.Range));
                Assert.That(input.ReadRangePreview()?.Radius, Is.Zero);
            }
            finally
            {
                Time.timeScale = scale;
                UnitCommand.SelectMap01RosterTest(false);
                UnitCommand.Map01RosterTestDirectoryOverride = null;
                if (Directory.Exists(folder)) Directory.Delete(folder, true);
            }

            static void Hover(string name)
            {
                var button = GameObject.Find(name);
                Assert.That(button, Is.Not.Null, name);
                var system = UnityEngine.EventSystems.EventSystem.current;
                UnityEngine.EventSystems.ExecuteEvents.Execute(button,
                    new UnityEngine.EventSystems.PointerEventData(system), UnityEngine.EventSystems.ExecuteEvents.pointerEnterHandler);
            }
        }

        [UnityTest]
        public IEnumerator Map01IsolatedRosterLocalizesRoleAndGrowthAcrossLanguageChangesAndContinue()
        {
            string folder = Path.Combine(Path.GetTempPath(), "TaskForce-RosterLanguage-" + Guid.NewGuid().ToString("N"));
            string original = UiText.PreferredLanguage;
            string storedPreference = UiText.ReadLanguage();
            float scale = Time.timeScale;
            UnitCommand.Map01RosterTestDirectoryOverride = folder;
            UnitCommand.SelectMap01RosterTest(false);
            UiText.SetLanguage(UiText.EnglishCode, persist: false);
            try
            {
                yield return SceneManager.LoadSceneAsync("Map01");
                yield return null;
                ClickRosterTestButton("Toggle Map01 roster test");
                yield return null;
                yield return null;
                Assert.That(UiText.KoreanAvailable, Is.True, "Map01 requires an installed Hangul font for bilingual verification.");
                var role = DevelopmentRoleCatalog.Find(MatchCoreRules.BioEnhancedOperativeId);
                string addBio = "Map01 Test Add " + role.Id;
                Assert.That(Caption(addBio), Does.Contain(role.English));
                SwitchFormationLanguage();
                Assert.That(Caption(addBio), Does.Contain(role.Korean));
                SwitchFormationLanguage();

                GameObject.Find("Team Name").GetComponent<InputField>().text = "Bilingual roster";
                ClickRosterTestButton(addBio);
                ClickRosterTestButton("Map01 Test Add mortar-specialist");
                ClickRosterTestButton("Leader 1");
                ClickRosterTestButton("Start combat");
                yield return null;
                yield return null;

                var command = UnityEngine.Object.FindFirstObjectByType<UnitCommand>();
                var member = command.SquadMembers[0];
                string memberId = member.UnitId, storedName = member.name;
                Assert.That(storedName, Is.EqualTo(role.Korean));
                command.GetComponent<UnitSelection>().SelectSingle(member, false);
                Assert.That(command.InvestSkill(member, GrowthSkill.E, 0), Is.EqualTo(InvestmentResult.Applied));
                yield return null;
                Assert.That(Caption("Skill E"), Does.Contain(UiText.SkillToggleState(false)));
                if (GameObject.Find("Selected Unit Progression") == null) ClickRosterTestButton("Unit Details Button");
                Assert.That(TextOf("Selected Unit Progression"), Does.Contain(role.English));
                var mortar = command.SquadMembers[1].Inventory.DevelopmentStartingItem.Definition;
                Assert.That(ApprovedEquipmentCatalog.TryGet(mortar.Id, out var catalogItem), Is.True);
                Assert.That(UiText.ItemName(mortar), Is.EqualTo(catalogItem.English));

                ClickRosterTestButton("Pause Match");
                ClickRosterTestButton("Open Display Options");
                ClickRosterTestButton("Display Language");
                ClickRosterTestButton("Back from Display Options");
                ClickRosterTestButton("Resume Match");
                yield return null;
                Assert.That(UiText.IsKorean, Is.True);
                Assert.That(Caption("Skill E"), Does.Contain(UiText.SkillToggleState(false)).And.Not.Contain("OFF"));
                if (GameObject.Find("Selected Unit Progression") == null) ClickRosterTestButton("Unit Details Button");
                Assert.That(TextOf("Selected Unit Progression"), Does.Contain(role.Korean));
                Assert.That(UiText.ItemName(mortar), Is.EqualTo(catalogItem.Korean));
                Assert.That(UiText.ReadLanguage(), Is.EqualTo(storedPreference));

                ClickRosterTestButton("Pause Match");
                ClickRosterTestButton("Save and End Match Session");
                ClickRosterTestButton("Confirm Match Save");
                yield return null;
                yield return null;
                command = UnityEngine.Object.FindFirstObjectByType<UnitCommand>();
                Assert.That(Caption(addBio), Does.Contain(role.Korean));
                SwitchFormationLanguage();
                ClickRosterTestButton("Match Save Browser");
                if (GameObject.Find("Open Manual Saves").GetComponent<Button>().interactable)
                    ClickRosterTestButton("Open Manual Saves");
                ClickRosterTestButton("Continue Slot 0");
                yield return null;
                yield return null;
                Assert.That(command.ActiveEncounter, Is.Not.Null);
                member = command.SquadMembers[0];
                Assert.That((member.UnitId, member.name, member.Progression.SkillRank(GrowthSkill.E)),
                    Is.EqualTo((memberId, storedName, 1)));
                command.GetComponent<UnitSelection>().SelectSingle(member, false);
                var hud = UnityEngine.Object.FindFirstObjectByType<PrototypeHud>();
                Assert.That(hud.ToggleSkillInvestment(), Is.True);
                Assert.That(TextOf("Growth Points"), Does.Contain(role.English));
                Assert.That(UiText.ReadLanguage(), Is.EqualTo(storedPreference));
            }
            finally
            {
                Time.timeScale = scale;
                UnitCommand.SelectMap01RosterTest(false);
                UnitCommand.Map01RosterTestDirectoryOverride = null;
                UiText.SetLanguage(original, persist: false);
                if (Directory.Exists(folder)) Directory.Delete(folder, true);
            }

            static void SwitchFormationLanguage()
            {
                ClickRosterTestButton("Formation Display Options");
                ClickRosterTestButton("Display Language");
                ClickRosterTestButton("Back from Display Options");
            }

            static string TextOf(string name) => GameObject.Find(name).GetComponent<Text>().text;
            static string Caption(string name) => GameObject.Find(name).GetComponentInChildren<Text>().text;
        }

        [UnityTest]
        public IEnumerator MixedRoleResupplyResearchAndPartialEvacuationShareOneSavedRun()
        {
            string folder = Path.Combine(Path.GetTempPath(), "TaskForce-MixedSurvival-" + Guid.NewGuid().ToString("N"));
            float scale = Time.timeScale;
            UnitCommand.Map01RosterTestDirectoryOverride = folder;
            UnitCommand.SelectMap01RosterTest(false);
            try
            {
                yield return SceneManager.LoadSceneAsync("Map01");
                yield return null;
                ClickRosterTestButton("Toggle Map01 roster test");
                yield return null;
                yield return null;
                var command = UnityEngine.Object.FindFirstObjectByType<UnitCommand>();
                Assert.That(command.Map01RosterTest, Is.True);
                GameObject.Find("Team Name").GetComponent<InputField>().text = "Mixed survival";
                foreach (string role in new[] { "medic", "logistics-specialist", "bio-enhanced-operative",
                    "electronic-warfare-specialist", "tank-crew" })
                    ClickRosterTestButton("Map01 Test Add " + role);
                ClickRosterTestButton("Leader 1");
                ClickRosterTestButton("Start combat");
                yield return null;
                yield return null;
                var encounter = command.ActiveEncounter;
                Assert.That(encounter.IsProductionSurvival && encounter.IsolatedRoleRoster, Is.True);
                string run = encounter.RunId;
                string[] members = command.SquadMembers.Select(unit => unit.UnitId).ToArray();
                Assert.That(members.Length, Is.EqualTo(5));

                var research = encounter.SideObjectives.Sites.Single(site => site.Id == SurvivalObjectiveRules.Research);
                encounter.Evacuation.Advance(research.AvailableAt - encounter.StatisticsTime);
                Select(command, command.SquadMembers[0]);
                Assert.That(Map01Probe.ApproachObjective(command, research), Is.True);
                Assert.That(command.InteractWithObjective(research), Is.True);

                encounter.Evacuation.Advance(2695 - encounter.StatisticsTime);
                var logistics = command.SquadMembers[1];
                var skill = ClassSkills.LogisticsBasicSupply;
                Select(command, logistics);
                logistics.Progression.AwardExperience(10000);
                Assert.That(command.InvestSkill(logistics, GrowthSkill.W, 0), Is.EqualTo(InvestmentResult.Applied));
                Assert.That(Map01Probe.SetSupplyWeather(encounter, WeatherKind.Clear, 0), Is.True);
                Assert.That(command.UseSkill(logistics, skill, new SkillTarget(logistics.transform.position), false),
                    Is.EqualTo(SkillResult.Preparing));
                Assert.That(encounter.Evacuation.Phase, Is.EqualTo(EvacuationPhase.Hidden));
                Assert.That(GameObject.Find("Rescue ship marker"), Is.Null);

                ClickRosterTestButton("Pause Match");
                ClickRosterTestButton("Save and End Match Session");
                ClickRosterTestButton("Confirm Match Save");
                yield return null;
                yield return null;
                command = UnityEngine.Object.FindFirstObjectByType<UnitCommand>();
                OpenManualBrowser();
                ClickRosterTestButton("Continue Slot 0");
                yield return null;
                yield return null;
                encounter = command.ActiveEncounter;
                Assert.That(encounter?.RunId, Is.EqualTo(run));
                Assert.That(command.SquadMembers.Select(unit => unit.UnitId), Is.EqualTo(members));
                research = encounter.SideObjectives.Sites.Single(site => site.Id == SurvivalObjectiveRules.Research);
                Assert.That(research.Completed, Is.True);
                Assert.That(command.InteractWithObjective(research), Is.False);
                Assert.That(encounter.Evacuation.Phase, Is.EqualTo(EvacuationPhase.Hidden));

                logistics = command.SquadMembers[1];
                double now = Time.timeAsDouble;
                Assert.That(logistics.SkillOrders.TrySupplyPreview(now, out _, out double remaining), Is.True);
                var quartermaster = logistics.GetComponent<Combatant>();
                double energy = quartermaster.Energy;
                logistics.SkillOrders.Advance(now + remaining + .01);
                logistics.SkillOrders.Advance(now + remaining + .02);
                Assert.That(quartermaster.Energy, Is.EqualTo(energy - 60).Within(.01));
                var supplies = encounter.SupplyCrates.Where(crate => crate.Source == SupplySource.RadioSupport).ToArray();
                Assert.That(supplies.Length, Is.EqualTo(3));
                var crate = supplies[0];
                var carrier = command.SquadMembers[4];
                Assert.That(carrier.Navigation.Agent.Warp(crate.Position), Is.True);
                Select(command, carrier);
                string item = crate.MarkerItem.Definition.Id;
                int before = carrier.Inventory.Count(item);
                command.PickupSupply(crate, false);
                Assert.That(carrier.Inventory.Count(item), Is.GreaterThan(before));

                encounter.Evacuation.Advance(2700 - encounter.StatisticsTime);
                yield return null;
                Assert.That(encounter.Evacuation.Phase, Is.EqualTo(EvacuationPhase.Incoming));
                Assert.That(GameObject.Find("Rescue ship marker"), Is.Not.Null);
                Assert.That(encounter.Evacuation.CanBoard, Is.False);
                string boat = encounter.Evacuation.VisibleSiteId;
                encounter.Evacuation.Advance(3000 - encounter.StatisticsTime);
                Assert.That(encounter.Evacuation.CanBoard, Is.True);
                Assert.That(encounter.Evacuation.VisibleSiteId, Is.EqualTo(boat));
                Assert.That(carrier.Navigation.Agent.Warp(encounter.Evacuation.VisibleSite.Value), Is.True);
                Assert.That(command.BoardSelectedRescue(false), Is.EqualTo(SkillResult.Applied));
                Assert.That(carrier.HasExtracted, Is.True);
                encounter.Evacuation.Advance(3299 - encounter.StatisticsTime);
                encounter.ResolveMapEvacuation();
                Assert.That(encounter.MatchEnded, Is.False);

                encounter.Evacuation.Advance(3300 - encounter.StatisticsTime);
                encounter.ResolveMapEvacuation();
                var settlement = encounter.Settlement;
                Assert.That(settlement?.Valid, Is.True);
                Assert.That(settlement.match.runId, Is.EqualTo(run));
                Assert.That(settlement.match.members.Select(member => member.unitId), Is.EqualTo(members));
                Assert.That(settlement.match.members.Single(member => member.state == EvacuationMemberState.Extracted).unitId,
                    Is.EqualTo(members[4]));
                Assert.That(settlement.match.outcome, Is.EqualTo(EvacuationOutcome.Partial));
                Assert.That(settlement.match.completedObjectives, Is.EqualTo(new[] { SurvivalObjectiveRules.Research }));
                Assert.That(SurvivalRewards.Experience(settlement.mission), Is.EqualTo(40m));
                Assert.That(SurvivalRewards.Experience(settlement.boarding), Is.EqualTo(10m));
                Assert.That(settlement.after - settlement.before, Is.EqualTo(settlement.earned));
                encounter.ResolveMapEvacuation();
                Assert.That(encounter.Settlement, Is.SameAs(settlement));
                yield return null;
                Assert.That(GameObject.Find("Evacuation Result Roster"), Is.Not.Null);
                ClickRosterTestButton("Return to Formation");
                yield return null;
                yield return null;
                OpenManualBrowser();
                Assert.That(GameObject.Find("Continue Slot 0").GetComponent<Button>().interactable, Is.False);
            }
            finally
            {
                UnitCommand.SelectMap01RosterTest(false);
                UnitCommand.Map01RosterTestDirectoryOverride = null;
                Time.timeScale = scale;
                if (Directory.Exists(folder)) Directory.Delete(folder, true);
            }

            static void Select(UnitCommand command, SquadUnit unit) =>
                command.GetComponent<UnitSelection>().SelectSingle(unit, false);

            static void OpenManualBrowser()
            {
                ClickRosterTestButton("Match Save Browser");
                if (GameObject.Find("Open Manual Saves").GetComponent<Button>().interactable)
                    ClickRosterTestButton("Open Manual Saves");
            }
        }

        [UnityTest]
        public IEnumerator Map01RescueBoardingWaitsForTemporaryMemberAcrossContinue()
        {
            string folder = Path.Combine(Path.GetTempPath(), "TaskForce-RescueSettlement-" + Guid.NewGuid().ToString("N"));
            float scale = Time.timeScale;
            UnitCommand.Map01RosterTestDirectoryOverride = folder;
            UnitCommand.SelectMap01RosterTest(false);
            try
            {
                decimal allInitialEarned = 0;
                for (int scenario = 0; scenario < 5; scenario++)
                {
                    yield return SceneManager.LoadSceneAsync("Map01");
                    yield return null;
                    if (scenario == 0)
                    {
                        ClickRosterTestButton("Toggle Map01 roster test");
                        yield return null;
                        yield return null;
                    }

                    var command = UnityEngine.Object.FindFirstObjectByType<UnitCommand>();
                    Assert.That(command.Map01RosterTest, Is.True);
                    GameObject.Find("Team Name").GetComponent<InputField>().text = "Rescue settlement";
                    ClickRosterTestButton("Map01 Test Add rifleman");
                    ClickRosterTestButton("Map01 Test Add mortar-specialist");
                    ClickRosterTestButton("Leader 1");
                    ClickRosterTestButton("Start combat");
                    yield return null;
                    yield return null;

                    var encounter = command.ActiveEncounter;
                    Assert.That(encounter.IsProductionSurvival, Is.True);
                    var initial = command.SquadMembers.Select(unit => unit.UnitId).ToArray();
                    var site = encounter.SideObjectives.Sites.Single(item => item.Id == SurvivalObjectiveRules.Rescue);
                    encounter.Evacuation.Advance(site.AvailableAt - encounter.StatisticsTime);
                    Assert.That(Map01Probe.ApproachObjective(command, site), Is.True);
                    Assert.That(command.InteractWithObjective(site), Is.True);
                    var temporary = encounter.TemporaryRescueMember;
                    Assert.That(temporary.UnitId, Is.EqualTo(SurvivalObjectiveRules.RescueMemberId(encounter.RunId)));
                    encounter.Evacuation.Advance(3000 - encounter.StatisticsTime);
                    string runId = encounter.RunId;

                    if (scenario is 2 or 3)
                    {
                        Board(command, temporary);
                        Assert.That(encounter.MatchEnded, Is.False);
                    }
                    if (scenario == 4)
                        typeof(Combatant).GetField("health", BindingFlags.Instance | BindingFlags.NonPublic)
                            .SetValue(temporary.GetComponent<Combatant>(), 0d);

                    Board(command, command.SquadMembers.Single(unit => unit.UnitId == initial[0]));
                    Assert.That(encounter.MatchEnded, Is.False);
                    if (scenario != 3)
                        Board(command, command.SquadMembers.Single(unit => unit.UnitId == initial[1]));
                    Assert.That(encounter.MatchEnded, Is.EqualTo(scenario is 2 or 4));

                    if (scenario == 1)
                    {
                        Assert.That(encounter.CaptureCheckpoint(out var pending, isolatedRoster: true),
                            Is.EqualTo(CheckpointStatus.Ok));
                        Assert.That(pending.surviving, Is.Zero);
                        Assert.That(pending.extracted, Is.EqualTo(initial.Length));
                        Assert.That(pending.squad.TemporaryMember.life, Is.EqualTo(SquadLife.Active));
                        ClickRosterTestButton("Pause Match");
                        ClickRosterTestButton("Save and End Match Session");
                        ClickRosterTestButton("Confirm Match Save");
                        yield return null;
                        yield return null;
                        command = UnityEngine.Object.FindFirstObjectByType<UnitCommand>();
                        OpenManualSlots();
                        ClickRosterTestButton("Continue Slot 0");
                        yield return null;
                        yield return null;
                        encounter = command.ActiveEncounter;
                        temporary = encounter.TemporaryRescueMember;
                        Assert.That(encounter.RunId, Is.EqualTo(runId));
                        Assert.That(temporary.HasExtracted, Is.False);
                        Assert.That(encounter.MatchEnded, Is.False);
                        var boat = encounter.Evacuation.VisibleSite.Value;
                        Vector3 approach = default;
                        float range = encounter.Evacuation.BoardingRadius + 4;
                        var directions = new[] { Vector2.right, Vector2.left, Vector2.up, Vector2.down };
                        Assert.That(directions.Any(direction =>
                            MapRoute.TryGround(MapRoute.Flat(boat) + direction * range, out approach) &&
                            temporary.Navigation.CanReachDirectlyFrom(approach, boat)), Is.True);
                        Assert.That(temporary.Navigation.Agent.Warp(approach), Is.True);
                        command.GetComponent<UnitSelection>().SelectSingle(temporary, false);
                        Assert.That(command.BoardSelectedRescue(false), Is.EqualTo(SkillResult.Moving));
                        double deadline = Time.realtimeSinceStartupAsDouble + 5;
                        while (!encounter.MatchEnded && Time.realtimeSinceStartupAsDouble < deadline) yield return null;
                        Assert.That(temporary.HasExtracted, Is.True);
                        Assert.That(encounter.MatchEnded, Is.True);
                        Assert.That(encounter.StatisticsTime, Is.LessThan(3300));
                    }
                    if (scenario is 0 or 3)
                    {
                        encounter.Evacuation.Advance(3299 - encounter.StatisticsTime);
                        encounter.ResolveMapEvacuation();
                        Assert.That(encounter.MatchEnded, Is.False);
                        encounter.Evacuation.Advance(3300 - encounter.StatisticsTime);
                        encounter.ResolveMapEvacuation();
                    }

                    var settlement = encounter.Settlement;
                    Assert.That(settlement, Is.Not.Null);
                    Assert.That(settlement.Valid, Is.True);
                    Assert.That(settlement.match.members.Select(member => member.unitId), Is.EqualTo(initial));
                    Assert.That(settlement.match.outcome, Is.EqualTo(scenario == 3 ? EvacuationOutcome.Partial : EvacuationOutcome.All));
                    Assert.That(settlement.match.Extracted, Is.EqualTo(scenario == 3 ? 1 : 2));
                    Assert.That(settlement.match.RescueMember?.unitId, Is.EqualTo(SurvivalObjectiveRules.RescueMemberId(runId)));
                    var rescueState = scenario switch
                    {
                        0 => EvacuationMemberState.Missing,
                        4 => EvacuationMemberState.Dead,
                        _ => EvacuationMemberState.Extracted
                    };
                    Assert.That(settlement.match.RescueMember?.state, Is.EqualTo(rescueState));
                    Assert.That(SurvivalRewards.Experience(settlement.mission), Is.EqualTo(30m));
                    Assert.That(SurvivalRewards.Experience(settlement.rescueBoarding),
                        Is.EqualTo(rescueState == EvacuationMemberState.Extracted ? 10m : 0m));
                    decimal earnedWithoutTime = SurvivalRewards.Experience(settlement.earned - settlement.time);
                    if (scenario == 0)
                    {
                        allInitialEarned = earnedWithoutTime;
                        Assert.That(encounter.BoardRescue(temporary), Is.EqualTo(SkillResult.Blocked));
                    }
                    if (scenario is 1 or 2)
                        Assert.That(earnedWithoutTime - allInitialEarned, Is.EqualTo(10m));
                    encounter.ResolveMapEvacuation();
                    Assert.That(encounter.Settlement, Is.SameAs(settlement));

                    yield return null;
                    Assert.That(GameObject.Find("Evacuation Result Roster").GetComponent<Text>().text,
                        Does.Contain(SurvivalSettlementText.TemporaryRescue(rescueState)));
                    if (scenario == 1)
                    {
                        ClickRosterTestButton("Return to Formation");
                        yield return null;
                        yield return null;
                        command = UnityEngine.Object.FindFirstObjectByType<UnitCommand>();
                        Assert.That(command.PlayerSaves.List(MatchSaveType.Manual, out var slots), Is.EqualTo(CheckpointStatus.Ok));
                        Assert.That(command.PlayerSaves.Read(MatchSaveType.Manual, slots.Single().Id, false,
                            new TraitProfile(), out _), Is.EqualTo(CheckpointStatus.Ended));
                        OpenManualSlots();
                        Assert.That(GameObject.Find("Continue Slot 0").GetComponent<Button>().interactable, Is.False);
                    }
                }
            }
            finally
            {
                UnitCommand.SelectMap01RosterTest(false);
                UnitCommand.Map01RosterTestDirectoryOverride = null;
                Time.timeScale = scale;
                if (Directory.Exists(folder)) Directory.Delete(folder, true);
            }

            static void Board(UnitCommand command, SquadUnit unit)
            {
                var encounter = command.ActiveEncounter;
                Assert.That(unit.Navigation.Agent.Warp(encounter.Evacuation.VisibleSite.Value), Is.True);
                command.GetComponent<UnitSelection>().SelectSingle(unit, false);
                Assert.That(command.BoardSelectedRescue(false), Is.EqualTo(SkillResult.Applied));
                Assert.That(unit.HasExtracted, Is.True);
            }

            static void OpenManualSlots()
            {
                ClickRosterTestButton("Match Save Browser");
                if (GameObject.Find("Open Manual Saves").GetComponent<Button>().interactable)
                    ClickRosterTestButton("Open Manual Saves");
            }
        }

        [UnityTest]
        public IEnumerator Map01EmpChangesOnlyCreatureManaAndRestoresResources()
        {
            string folder = Path.Combine(Path.GetTempPath(), "TaskForce-Map01CreatureMana-" + Guid.NewGuid().ToString("N"));
            UnitCommand.SelectMap01RosterTest(false);
            UnitCommand.Map01RosterTestDirectoryOverride = folder;
            try
            {
                yield return SceneManager.LoadSceneAsync("Map01");
                yield return null;
                ClickRosterTestButton("Toggle Map01 roster test");
                yield return null;
                yield return null;
                var command = UnityEngine.Object.FindFirstObjectByType<UnitCommand>();
                GameObject.Find("Team Name").GetComponent<InputField>().text = "Creature mana";
                ClickRosterTestButton("Map01 Test Add rifleman");
                ClickRosterTestButton("Map01 Test Add electronic-warfare-specialist");
                ClickRosterTestButton("Leader 1");
                ClickRosterTestButton("Start combat");
                yield return null;
                yield return null;
                var encounter = command.ActiveEncounter;
                Assert.That(encounter.IsProductionSurvival && encounter.IsolatedRoleRoster, Is.True);
                var member = command.SquadMembers[1];
                var actor = member.GetComponent<Combatant>();
                var input = command.GetComponent<RtsInputController>();
                command.GetComponent<UnitSelection>().SelectSingle(member, false);
                var skill = command.ActiveDefinition(GrowthSkill.E);
                Assert.That(skill, Is.SameAs(ClassSkills.ManaPractice));
                input.PressSkill(GrowthSkill.E, false);
                Assert.That(input.SkillInputResult, Is.EqualTo(SkillResult.Locked));
                member.Progression.AwardExperience(3000);
                Assert.That(command.InvestSkill(member, GrowthSkill.Q, 0), Is.EqualTo(InvestmentResult.Applied));
                Assert.That(command.InvestSkill(member, GrowthSkill.Q, 1), Is.EqualTo(InvestmentResult.Applied));
                Assert.That(command.InvestSkill(member, GrowthSkill.E, 0), Is.EqualTo(InvestmentResult.Applied));
                for (int rank = 1; rank <= 4; rank++)
                {
                    Assert.That(skill.TryGetRank(rank, out var data), Is.True);
                    Assert.That((data.ManaReduction, data.AreaRadius, data.Energy, data.Cooldown),
                        Is.EqualTo((50 + 50 * rank, 100f, 60, 120d)));
                }

                yield return new WaitForSecondsRealtime(.15f);
                var hover = new UnityEngine.EventSystems.PointerEventData(UnityEngine.EventSystems.EventSystem.current);
                GameObject.Find("Skill E").GetComponent<UnityEngine.EventSystems.EventTrigger>().OnPointerEnter(hover);
                yield return new WaitForSecondsRealtime(.15f);
                Assert.That(GameObject.Find("Training Tooltip").GetComponent<Text>().text,
                    Does.Contain(UiText.Get("SkillManaPracticeTooltip", 100, 100, 54, 120)));

                Vector3 origin = member.transform.position;
                var otherFloor = SpawnGround(origin + Vector3.right * 40, Map01MonsterDesignCatalog.HunterId);
                // Supply a test-only logical floor tag while keeping the actual Map01 creature and NavMesh.
                var floorTag = new GameObject("EMP fixture upper floor") { layer = LayerMask.NameToLayer("Ground") };
                floorTag.transform.position = otherFloor.transform.position + Vector3.up * .15f;
                floorTag.AddComponent<BoxCollider>().size = new Vector3(.5f, .1f, .5f);
                var taggedSurface = floorTag.AddComponent<MapFloorSurface>();
                typeof(MapFloorSurface).GetField("floor", BindingFlags.Instance | BindingFlags.NonPublic).SetValue(taggedSurface, 2);
                Physics.SyncTransforms();
                Assert.That(encounter.SameSupportFloor(origin, otherFloor.transform.position), Is.False);
                Assert.That(Vector2.Distance(MapRoute.Flat(origin), MapRoute.Flat(otherFloor.transform.position)), Is.LessThan(100));
                var distant = SpawnGround(origin + Vector3.right * 140, Map01MonsterDesignCatalog.HunterId);
                var passive = SpawnGround(origin + Vector3.back * 34, "infected-standard");
                Assert.That(passive.MonsterManaStatus.Maximum, Is.Zero);
                double mp = actor.Energy;
                input.PressSkill(GrowthSkill.E, false);
                Assert.That(input.SkillInputResult, Is.EqualTo(SkillResult.NoBenefit));
                Assert.That(actor.Energy, Is.EqualTo(mp));
                Assert.That(member.SkillOrders.Read(skill, Time.timeAsDouble).Seconds, Is.Zero);

                var hunter = SpawnGround(origin + Vector3.back * 40, Map01MonsterDesignCatalog.HunterId);
                var titan = SpawnGround(origin + Vector3.right * 65, Map01MonsterDesignCatalog.TitanId);
                Assert.That(encounter.SameSupportFloor(origin, titan.transform.position), Is.True);
                titan.AdvanceMonsterMana(100);
                Assert.That(titan.MonsterManaStatus.Current, Is.EqualTo(150));
                double hunterHp = hunter.CurrentHealth, titanHp = titan.CurrentHealth;
                Guid hunterId = hunter.WorldEntityId, titanId = titan.WorldEntityId;
                input.PressSkill(GrowthSkill.E, false);
                Assert.That(input.SkillInputResult, Is.EqualTo(SkillResult.Applied));
                Assert.That(actor.Energy, Is.EqualTo(mp - 54));
                Assert.That(member.SkillOrders.Read(skill, Time.timeAsDouble).Seconds, Is.EqualTo(120).Within(.02));
                Assert.That((hunter.MonsterManaStatus.Current, titan.MonsterManaStatus.Current), Is.EqualTo((0d, 50d)));
                Assert.That((hunter.CurrentHealth, titan.CurrentHealth), Is.EqualTo((hunterHp, titanHp)));
                Assert.That((otherFloor.MonsterManaStatus.Current, distant.MonsterManaStatus.Current, passive.MonsterManaStatus.Current),
                    Is.EqualTo((50d, 50d, 0d)));
                floorTag.SetActive(false);
                UnityEngine.Object.Destroy(floorTag);
                Physics.SyncTransforms();
                Assert.That(encounter.CaptureCheckpoint(out var before, isolatedRoster: true), Is.EqualTo(CheckpointStatus.Ok));

                ClickRosterTestButton("Pause Match");
                ClickRosterTestButton("Save and End Match Session");
                ClickRosterTestButton("Confirm Match Save");
                yield return null;
                yield return null;
                command = UnityEngine.Object.FindFirstObjectByType<UnitCommand>();
                ClickRosterTestButton("Match Save Browser");
                if (GameObject.Find("Open Manual Saves").GetComponent<Button>().interactable)
                    ClickRosterTestButton("Open Manual Saves");
                ClickRosterTestButton("Continue Slot 0");
                yield return null;
                yield return null;

                encounter = command.ActiveEncounter;
                Assert.That(encounter.RunId, Is.EqualTo(before.runId));
                member = command.SquadMembers[1];
                actor = member.GetComponent<Combatant>();
                hunter = encounter.Actors.Single(value => value.WorldEntityId == hunterId);
                titan = encounter.Actors.Single(value => value.WorldEntityId == titanId);
                Assert.That(hunter.MonsterManaStatus.Current, Is.EqualTo(0).Within(.4));
                Assert.That(titan.MonsterManaStatus.Current, Is.EqualTo(50).Within(.4));
                Assert.That(actor.Energy, Is.EqualTo(mp - 54).Within(.4));
                Assert.That(member.SkillOrders.Read(skill, Time.timeAsDouble).Seconds, Is.EqualTo(120).Within(.4));
                double remainingMana = titan.MonsterManaStatus.Current;
                titan.AdvanceMonsterMana(1);
                Assert.That(titan.MonsterManaStatus.Current, Is.EqualTo(remainingMana + 1));

                Combatant SpawnGround(Vector3 point, string definition)
                {
                    Assert.That(MapRoute.TryGround(MapRoute.Flat(point), out var ground), Is.True);
                    return Spawn(ground, definition);
                }

                Combatant Spawn(Vector3 point, string definition)
                {
                    var creature = encounter.SpawnMonster(point, definition);
                    Assert.That(creature, Is.Not.Null, definition);
                    creature.SetOrder(Order.Stop);
                    return creature;
                }
            }
            finally
            {
                UnitCommand.SelectMap01RosterTest(false);
                UnitCommand.Map01RosterTestDirectoryOverride = null;
                if (Directory.Exists(folder)) Directory.Delete(folder, true);
            }
        }

        [UnityTest]
        public IEnumerator Map01GrenadierSlowAreaAndAccelerationResume()
        {
            string folder = Path.Combine(Path.GetTempPath(), "TaskForce-Map01Grenadier-" + Guid.NewGuid().ToString("N"));
            UnitCommand.SelectMap01RosterTest(false);
            UnitCommand.Map01RosterTestDirectoryOverride = folder;
            try
            {
                yield return SceneManager.LoadSceneAsync("Map01");
                yield return null;
                ClickRosterTestButton("Toggle Map01 roster test");
                yield return null;
                yield return null;
                var command = UnityEngine.Object.FindFirstObjectByType<UnitCommand>();
                GameObject.Find("Team Name").GetComponent<InputField>().text = "Grenadier support";
                ClickRosterTestButton("Map01 Test Add rifleman");
                ClickRosterTestButton("Map01 Test Add grenadier");
                ClickRosterTestButton("Map01 Test Add grenadier");
                ClickRosterTestButton("Leader 1");
                ClickRosterTestButton("Start combat");
                yield return null;
                yield return null;

                var encounter = command.ActiveEncounter;
                Assert.That(encounter.IsProductionSurvival && encounter.IsolatedRoleRoster, Is.True);
                var owner = command.SquadMembers[1];
                var second = command.SquadMembers[2];
                var actor = owner.GetComponent<Combatant>();
                var input = command.GetComponent<RtsInputController>();
                var selection = command.GetComponent<UnitSelection>();
                selection.SelectSingle(second, false);
                second.Progression.AwardExperience(100000);
                for (int rank = 0; rank < 4; rank++)
                    Assert.That(command.InvestSkill(second, GrowthSkill.W, rank), Is.EqualTo(InvestmentResult.Applied));
                selection.SelectSingle(owner, false);
                owner.Progression.AwardExperience(100000);
                Assert.That(command.InvestSkill(owner, GrowthSkill.W, 0), Is.EqualTo(InvestmentResult.Applied));
                for (int rank = 0; rank < 2; rank++)
                    Assert.That(command.InvestSkill(owner, GrowthSkill.E, rank), Is.EqualTo(InvestmentResult.Applied));
                var slow = command.ActiveDefinition(GrowthSkill.W);
                var acceleration = command.ActiveDefinition(GrowthSkill.E);
                Assert.That(slow.Id, Is.EqualTo(ClassSkills.GrenadierSlowAreaId));
                Assert.That(acceleration.Id, Is.EqualTo(ClassSkills.GrenadierAccelerationId));

                Vector3 origin = owner.transform.position;
                Assert.That(MapRoute.TryGround(MapRoute.Flat(origin + Vector3.right * 130), out var center), Is.True);
                Assert.That(MapRoute.TryGround(MapRoute.Flat(center + Vector3.right * 25), out var secondCenter), Is.True);
                Assert.That(MapRoute.TryGround(MapRoute.Flat(center + Vector3.left * 12), out var weakOnly), Is.True);
                Assert.That(MapRoute.TryGround(MapRoute.Flat(center + Vector3.left * 36), out var outside), Is.True);
                var creature = encounter.SpawnMonster(center, "infected-armored");
                Assert.That(creature, Is.Not.Null);
                creature.SetOrder(Order.Stop);
                var agent = creature.GetComponent<UnityEngine.AI.NavMeshAgent>();
                Guid creatureId = creature.WorldEntityId;
                float speed = agent.speed;
                double hp = creature.CurrentHealth, mp = actor.Energy;

                input.PressSkill(GrowthSkill.W, false);
                var preview = input.ReadRangePreview();
                Assert.That(preview.HasValue, Is.True);
                Assert.That((preview.Value.Distance, preview.Value.Radius), Is.EqualTo((350f, 30f)));
                Assert.That(input.HandleEscape(), Is.True);
                Assert.That(actor.Energy, Is.EqualTo(mp));
                Assert.That(Cast(owner, center), Is.EqualTo(SkillResult.Applied));
                Assert.That(Cast(second, secondCenter), Is.EqualTo(SkillResult.Applied));
                selection.SelectSingle(owner, false);
                input.PressSkill(GrowthSkill.E, false);
                Assert.That(input.SkillInputResult, Is.EqualTo(SkillResult.Applied));
                Assert.That(actor.Energy, Is.EqualTo(mp - 80));

                double now = Time.timeAsDouble;
                creature.AdvanceEnemyMovementStatuses(now);
                Assert.That(agent.speed, Is.EqualTo(speed * .50f).Within(.01f));
                Assert.That(agent.Warp(weakOnly), Is.True);
                creature.AdvanceEnemyMovementStatuses(now);
                Assert.That(agent.speed, Is.EqualTo(speed * .65f).Within(.01f));
                Assert.That(agent.Warp(outside), Is.True);
                creature.AdvanceEnemyMovementStatuses(now);
                Assert.That(agent.speed, Is.EqualTo(speed).Within(.01f));
                Assert.That(agent.Warp(center), Is.True);
                Assert.That(creature.CurrentHealth, Is.EqualTo(hp));
                Assert.That(actor.GrenadierAccelerationAt(now).fraction, Is.EqualTo(.30));
                yield return null;
                ClickRosterTestButton("Unit Details Button");
                yield return new WaitForSecondsRealtime(.15f);
                Assert.That(GameObject.Find("Support stat status").GetComponent<Text>().text,
                    Does.Contain(UiText.Get("GrenadierAccelerationStatus", 30, 15)));

                Assert.That(encounter.CaptureCheckpoint(out var before, isolatedRoster: true), Is.EqualTo(CheckpointStatus.Ok));
                var fields = before.entities.infiltrationFields;
                Assert.That(fields, Has.Length.EqualTo(2));
                Assert.That(fields.Select(field => field.tuning.slowFraction), Is.EqualTo(new[] { .35f, .50f }));
                ClickRosterTestButton("Pause Match");
                ClickRosterTestButton("Save and End Match Session");
                ClickRosterTestButton("Confirm Match Save");
                yield return null;
                yield return null;
                command = UnityEngine.Object.FindFirstObjectByType<UnitCommand>();
                ClickRosterTestButton("Match Save Browser");
                if (GameObject.Find("Open Manual Saves").GetComponent<Button>().interactable)
                    ClickRosterTestButton("Open Manual Saves");
                ClickRosterTestButton("Continue Slot 0");
                yield return null;
                yield return null;

                encounter = command.ActiveEncounter;
                owner = command.SquadMembers[1];
                actor = owner.GetComponent<Combatant>();
                creature = encounter.Actors.Single(value => value.WorldEntityId == creatureId);
                agent = creature.GetComponent<UnityEngine.AI.NavMeshAgent>();
                now = Time.timeAsDouble;
                Assert.That(encounter.CaptureCheckpoint(out var resumed, isolatedRoster: true), Is.EqualTo(CheckpointStatus.Ok));
                Assert.That(resumed.entities.infiltrationFields.Select(field => field.id), Is.EqualTo(fields.Select(field => field.id)));
                Assert.That(agent.speed, Is.EqualTo(speed * .50f).Within(.01f));
                Assert.That(actor.GrenadierAccelerationAt(now).remaining, Is.InRange(13.0, 15.0));
                Assert.That(actor.GrenadierAccelerationAt(now).fraction, Is.EqualTo(.30));
                Assert.That(actor.Energy, Is.EqualTo(mp - 80).Within(1));
                Assert.That(owner.SkillOrders.Read(slow, now).Seconds, Is.EqualTo(60).Within(2));
                Assert.That(owner.SkillOrders.Read(acceleration, now).Seconds, Is.EqualTo(60).Within(2));
                Assert.That(actor.GrenadierAccelerationAt(now + 15).Present, Is.False);
                encounter.AdvanceTimedCreatureAreas(now + 30);
                creature.AdvanceEnemyMovementStatuses(now + 30);
                Assert.That(agent.speed, Is.EqualTo(speed).Within(.01f));
                Assert.That(creature.CurrentHealth, Is.EqualTo(hp));

                SkillResult Cast(SquadUnit unit, Vector3 point)
                {
                    selection.SelectSingle(unit, false);
                    input.PressSkill(GrowthSkill.W, false);
                    return input.SubmitAimedSkill(new SkillTarget(point));
                }
            }
            finally
            {
                UnitCommand.SelectMap01RosterTest(false);
                UnitCommand.Map01RosterTestDirectoryOverride = null;
                if (Directory.Exists(folder)) Directory.Delete(folder, true);
            }
        }

        [UnityTest]
        public IEnumerator Map01MarksmanSupportStatsAndAuraResume()
        {
            string folder = Path.Combine(Path.GetTempPath(), "TaskForce-Map01Marksman-" + Guid.NewGuid().ToString("N"));
            UnitCommand.SelectMap01RosterTest(false);
            UnitCommand.Map01RosterTestDirectoryOverride = folder;
            try
            {
                yield return SceneManager.LoadSceneAsync("Map01");
                yield return null;
                ClickRosterTestButton("Toggle Map01 roster test");
                yield return null;
                yield return null;
                var command = UnityEngine.Object.FindFirstObjectByType<UnitCommand>();
                GameObject.Find("Team Name").GetComponent<InputField>().text = "Marksman support";
                ClickRosterTestButton("Map01 Test Add rifleman");
                ClickRosterTestButton("Map01 Test Add designated-marksman");
                ClickRosterTestButton("Map01 Test Add designated-marksman");
                ClickRosterTestButton("Leader 1");
                ClickRosterTestButton("Start combat");
                yield return null;
                yield return null;

                var encounter = command.ActiveEncounter;
                Assert.That(encounter.IsProductionSurvival && encounter.IsolatedRoleRoster, Is.True);
                var receiver = command.SquadMembers[0];
                var member = command.SquadMembers[1];
                var second = command.SquadMembers[2];
                var actor = member.GetComponent<Combatant>();
                var ally = receiver.GetComponent<Combatant>();
                var input = command.GetComponent<RtsInputController>();
                var selection = command.GetComponent<UnitSelection>();
                selection.SelectSingle(member, false);
                member.Progression.AwardExperience(100000);
                second.Progression.AwardExperience(100000);
                Assert.That(command.InvestSkill(member, GrowthSkill.E, 0), Is.EqualTo(InvestmentResult.Applied));
                Assert.That(command.InvestSkill(member, GrowthSkill.R, 0), Is.EqualTo(InvestmentResult.Applied));
                Assert.That(command.InvestSkill(member, GrowthSkill.R, 1), Is.EqualTo(InvestmentResult.Applied));
                selection.SelectSingle(second, false);
                Assert.That(command.InvestSkill(second, GrowthSkill.R, 0), Is.EqualTo(InvestmentResult.Applied));
                selection.SelectSingle(member, false);
                for (int rank = 0; rank < 3; rank++)
                    Assert.That(command.InvestSkill(member, GrowthSkill.Training, rank), Is.EqualTo(InvestmentResult.Applied));
                Assert.That(actor.MarksmanMastery, Is.EqualTo((0f, 0d)));
                Assert.That(command.InvestSkill(member, GrowthSkill.Training, 3), Is.EqualTo(InvestmentResult.Applied));
                Assert.That(actor.MarksmanMastery, Is.EqualTo((50f, .05)));

                var focusSkill = command.ActiveDefinition(GrowthSkill.E);
                var auraSkill = command.ActiveDefinition(GrowthSkill.R);
                Assert.That(focusSkill.Id, Is.EqualTo(ClassSkills.MarksmanFocusId));
                Assert.That(auraSkill.Id, Is.EqualTo(ClassSkills.MarksmanAuraId));
                double mp = actor.Energy;
                input.PressSkill(GrowthSkill.E, false);
                Assert.That(input.SkillInputResult, Is.EqualTo(SkillResult.Applied));
                input.PressSkill(GrowthSkill.R, false);
                Assert.That(input.SkillInputResult, Is.EqualTo(SkillResult.Applied));
                Assert.That(actor.Energy, Is.EqualTo(mp - 120));
                selection.SelectSingle(second, false);
                input.PressSkill(GrowthSkill.R, false);
                Assert.That(input.SkillInputResult, Is.EqualTo(SkillResult.Applied));
                double now = Time.timeAsDouble;
                Assert.That(actor.MarksmanFocusAt(now).range, Is.EqualTo(50f));
                Assert.That(actor.MarksmanFocusAt(now).fraction, Is.EqualTo(.10));
                Assert.That(actor.ReceivedMarksmanAuraAt(now), Is.EqualTo(.15));
                Assert.That(ally.ReceivedMarksmanAuraAt(now), Is.EqualTo(.15));

                var origin = receiver.transform.position;
                Assert.That(MapRoute.TryGround(MapRoute.Flat(origin + Vector3.right * 85), out var outside), Is.True);
                Assert.That(receiver.Navigation.Agent.Warp(outside), Is.True);
                Assert.That(ally.ReceivedMarksmanAuraAt(now), Is.Zero);
                Assert.That(receiver.Navigation.Agent.Warp(origin), Is.True);
                selection.SelectSingle(receiver, false);
                yield return null;
                ClickRosterTestButton("Unit Details Button");
                yield return new WaitForSecondsRealtime(.15f);
                Assert.That(ReceivedAuraIcons.ReadMatch(ally, receiver.Navigation, encounter, Time.timeAsDouble)
                    .HasFlag(ReceivedAura.MarksmanCritical), Is.True);
                Assert.That(GameObject.Find("Support stat status").GetComponent<Text>().text,
                    Is.EqualTo(UiText.Get("MarksmanStatusStats", 0, 0, 0, 15)));

                ClickRosterTestButton("Pause Match");
                ClickRosterTestButton("Save and End Match Session");
                ClickRosterTestButton("Confirm Match Save");
                yield return null;
                yield return null;
                command = UnityEngine.Object.FindFirstObjectByType<UnitCommand>();
                ClickRosterTestButton("Match Save Browser");
                if (GameObject.Find("Open Manual Saves").GetComponent<Button>().interactable)
                    ClickRosterTestButton("Open Manual Saves");
                ClickRosterTestButton("Continue Slot 0");
                yield return null;
                yield return null;

                member = command.SquadMembers[1];
                actor = member.GetComponent<Combatant>();
                ally = command.SquadMembers[0].GetComponent<Combatant>();
                now = Time.timeAsDouble;
                Assert.That(actor.MarksmanMastery, Is.EqualTo((50f, .05)));
                Assert.That(actor.MarksmanFocusAt(now).remaining, Is.InRange(13.0, 15.0));
                Assert.That(actor.MarksmanFocusAt(now).range, Is.EqualTo(50f));
                Assert.That(ally.ReceivedMarksmanAuraAt(now), Is.EqualTo(.15));
                Assert.That(actor.Energy, Is.EqualTo(mp - 120).Within(.5));
                Assert.That(member.SkillOrders.Read(focusSkill, now).Seconds, Is.EqualTo(60).Within(2));
                Assert.That(member.SkillOrders.Read(auraSkill, now).Seconds, Is.EqualTo(120).Within(2));
                Assert.That(actor.MarksmanFocusAt(now + 15).Present, Is.False);
                Assert.That(ally.ReceivedMarksmanAuraAt(now + 15), Is.Zero);
                member.HasExtracted = true;
                var extracted = actor.CaptureSquadMember(1, 0, now);
                Assert.That(extracted.marksmanFocus.Present || extracted.marksmanAura.Present, Is.False);
                Assert.That(ally.ReceivedMarksmanAuraAt(now), Is.EqualTo(.10));
                member.HasExtracted = false;
            }
            finally
            {
                UnitCommand.SelectMap01RosterTest(false);
                UnitCommand.Map01RosterTestDirectoryOverride = null;
                if (Directory.Exists(folder)) Directory.Delete(folder, true);
            }
        }

        [UnityTest]
        public IEnumerator Map01LeaderCriticalAndCapacityStatsRemainSeparateAndResume()
        {
            string folder = Path.Combine(Path.GetTempPath(), "TaskForce-Map01LeaderCharacterStats-" + Guid.NewGuid().ToString("N"));
            UnitCommand.SelectMap01RosterTest(false);
            UnitCommand.Map01RosterTestDirectoryOverride = folder;
            try
            {
                yield return SceneManager.LoadSceneAsync("Map01");
                yield return null;
                ClickRosterTestButton("Toggle Map01 roster test");
                yield return null;
                yield return null;
                var command = UnityEngine.Object.FindFirstObjectByType<UnitCommand>();
                GameObject.Find("Team Name").GetComponent<InputField>().text = "Leader character stats";
                ClickRosterTestButton("Map01 Test Add designated-marksman");
                ClickRosterTestButton("Map01 Test Add designated-marksman");
                ClickRosterTestButton("Map01 Test Add logistics-specialist");
                ClickRosterTestButton("Map01 Test Add rifleman");
                ClickRosterTestButton("Leader 1");
                ClickRosterTestButton("Start combat");
                yield return null;
                yield return null;

                var encounter = command.ActiveEncounter;
                Assert.That(encounter.IsProductionSurvival && encounter.IsolatedRoleRoster, Is.True);
                var marksmanLeader = command.SquadMembers[0];
                var marksman = command.SquadMembers[1];
                var logistics = command.SquadMembers[2];
                var rifleman = command.SquadMembers[3];
                var actor = marksman.GetComponent<Combatant>();
                var rifleActor = rifleman.GetComponent<Combatant>();
                var logisticsActor = logistics.GetComponent<Combatant>();
                var selection = command.GetComponent<UnitSelection>();

                selection.SelectSingle(marksman, false);
                marksman.Progression.AwardExperience(100000);
                Assert.That(command.InvestSkill(marksman, GrowthSkill.R, 0), Is.EqualTo(InvestmentResult.Applied));
                for (int rank = 0; rank < 4; rank++)
                    Assert.That(command.InvestSkill(marksman, GrowthSkill.Training, rank), Is.EqualTo(InvestmentResult.Applied));
                Assert.That(actor.LeaderCriticalChanceStatBonus, Is.EqualTo(.05));
                Assert.That(marksmanLeader.GetComponent<Combatant>().LeaderCriticalChanceStatBonus, Is.Zero);
                Assert.That(actor.MarksmanMastery.Critical, Is.EqualTo(.05));
                Vector3 start = marksman.transform.position;
                Assert.That(MapRoute.TryGround(MapRoute.Flat(marksmanLeader.transform.position + Vector3.right * 205),
                    out var outside), Is.True);
                Assert.That(marksman.Navigation.Agent.Warp(outside), Is.True);
                Assert.That(actor.LeaderCriticalChanceStatBonus, Is.Zero);
                Assert.That(marksman.Navigation.Agent.Warp(start), Is.True);

                var input = command.GetComponent<RtsInputController>();
                input.PressSkill(GrowthSkill.R, false);
                Assert.That(input.SkillInputResult, Is.EqualTo(SkillResult.Applied));
                Assert.That(actor.ReceivedMarksmanAuraAt(Time.timeAsDouble), Is.EqualTo(.10));
                Assert.That(actor.LeaderCriticalChanceStatBonus, Is.EqualTo(.05));
                Assert.That(actor.MarksmanMastery.Critical, Is.EqualTo(.05));
                yield return null;
                ClickRosterTestButton("Unit Details Button");
                yield return new WaitForSecondsRealtime(.15f);
                Assert.That(GameObject.Find("ReceivedAuraLeaderCriticalStat"), Is.Not.Null);
                Assert.That(GameObject.Find("ReceivedAuraMarksman"), Is.Not.Null);
                string stats = GameObject.Find("Support stat status").GetComponent<Text>().text;
                Assert.That(stats, Does.Contain(UiText.Get("LeaderCriticalStatStatus", 5)));
                Assert.That(stats, Does.Contain(UiText.Get("MarksmanStatusStats", 50, 0, 5, 10)));

                int capacity = rifleActor.GameMagazineCapacity;
                int loaded = rifleActor.LoadedRounds;
                int reserve = rifleman.Inventory.ReserveCount, reserveLimit = rifleman.Inventory.ReserveLimit;
                int spares = rifleActor.SpareMagazines;
                Assert.That(encounter.TryChangeIsolatedRosterLeader(logistics), Is.True);
                Assert.That(actor.LeaderCriticalChanceStatBonus, Is.Zero);
                Assert.That(logisticsActor.LeaderMagazineCapacityStatBonus, Is.Zero);
                Assert.That(rifleActor.LeaderMagazineCapacityStatBonus, Is.EqualTo(10));
                Assert.That(rifleActor.VirtualMagazineCapacityStat, Is.EqualTo(capacity + 10));
                AssertInventory();
                selection.SelectSingle(rifleman, false);
                yield return new WaitForSecondsRealtime(.15f);
                Assert.That(GameObject.Find("ReceivedAuraLeaderMagazineStat"), Is.Not.Null);
                Assert.That(GameObject.Find("ReceivedAuraLeaderCriticalStat"), Is.Null);
                Assert.That(GameObject.Find("Support stat status").GetComponent<Text>().text,
                    Does.Contain(UiText.Get("LeaderMagazineStatStatus", capacity + 10, 10)));

                logisticsActor.ReceiveDirectHealthDamage(logisticsActor.CurrentHealth, allowLastStand: false);
                Assert.That(logisticsActor.Alive, Is.False);
                Assert.That(rifleActor.VirtualMagazineCapacityStat, Is.EqualTo(capacity));
                Assert.That(logisticsActor.Revive(25), Is.True);
                Assert.That(rifleActor.VirtualMagazineCapacityStat, Is.EqualTo(capacity + 10));
                AssertInventory();

                ClickRosterTestButton("Pause Match");
                ClickRosterTestButton("Save and End Match Session");
                ClickRosterTestButton("Confirm Match Save");
                yield return null;
                yield return null;
                command = UnityEngine.Object.FindFirstObjectByType<UnitCommand>();
                ClickRosterTestButton("Match Save Browser");
                if (GameObject.Find("Open Manual Saves").GetComponent<Button>().interactable)
                    ClickRosterTestButton("Open Manual Saves");
                ClickRosterTestButton("Continue Slot 0");
                yield return null;
                yield return null;

                encounter = command.ActiveEncounter;
                rifleman = command.SquadMembers[3];
                rifleActor = rifleman.GetComponent<Combatant>();
                actor = command.SquadMembers[1].GetComponent<Combatant>();
                Assert.That(command.SquadMembers[2].IsLeader, Is.True);
                Assert.That(rifleActor.VirtualMagazineCapacityStat, Is.EqualTo(capacity + 10));
                AssertInventory();
                Assert.That(encounter.TryChangeIsolatedRosterLeader(command.SquadMembers[0]), Is.True);
                Assert.That(rifleActor.VirtualMagazineCapacityStat, Is.EqualTo(capacity));
                Assert.That(actor.LeaderCriticalChanceStatBonus, Is.EqualTo(.05));
                Assert.That(actor.ReceivedMarksmanAuraAt(Time.timeAsDouble), Is.EqualTo(.10));
                Assert.That(actor.MarksmanMastery.Critical, Is.EqualTo(.05));

                void AssertInventory() => Assert.That(
                    (rifleActor.GameMagazineCapacity, rifleActor.LoadedRounds, rifleActor.SpareMagazines,
                        rifleman.Inventory.ReserveCount, rifleman.Inventory.ReserveLimit),
                    Is.EqualTo((capacity, loaded, spares, reserve, reserveLimit)));
            }
            finally
            {
                UnitCommand.SelectMap01RosterTest(false);
                UnitCommand.Map01RosterTestDirectoryOverride = null;
                if (Directory.Exists(folder)) Directory.Delete(folder, true);
            }
        }

        [UnityTest]
        public IEnumerator Map01TypedHpBonusesAddAcrossSourcesAndPreserveCastSnapshots()
        {
            string folder = Path.Combine(Path.GetTempPath(), "TaskForce-Map01TypedHpBonuses-" + Guid.NewGuid().ToString("N"));
            UnitCommand.SelectMap01RosterTest(false);
            UnitCommand.Map01RosterTestDirectoryOverride = folder;
            try
            {
                yield return SceneManager.LoadSceneAsync("Map01");
                yield return null;
                ClickRosterTestButton("Toggle Map01 roster test");
                yield return null;
                yield return null;

                var command = UnityEngine.Object.FindFirstObjectByType<UnitCommand>();
                GameObject.Find("Team Name").GetComponent<InputField>().text = "Typed HP bonuses";
                ClickRosterTestButton("Map01 Test Add mortar-specialist");
                ClickRosterTestButton("Map01 Test Add mortar-specialist");
                ClickRosterTestButton("Map01 Test Add demolition-specialist");
                ClickRosterTestButton("Leader 1");
                ClickRosterTestButton("Formation Traits 1");
                while (GameObject.Find("Test trait explosive-affinity") == null)
                    ClickRosterTestButton("Next test traits");
                ClickRosterTestButton("Test trait explosive-affinity");
                ClickRosterTestButton("Test trait slot 2");
                Assert.That(GameObject.Find("Test trait explosive-affinity").GetComponent<Button>().interactable, Is.False);
                ClickRosterTestButton("Close Traits");
                Assert.That(CommonTraits.Find(CommonTrait.ExplosiveAffinity).RuntimeAvailable, Is.False);
                ClickRosterTestButton("Start combat");
                yield return null;
                yield return null;

                var encounter = command.ActiveEncounter;
                Assert.That(encounter.IsProductionSurvival && encounter.IsolatedRoleRoster, Is.True);
                var mortar = command.SquadMembers[0];
                var otherMortar = command.SquadMembers[1];
                var auraLeader = command.SquadMembers[2];
                var actor = mortar.GetComponent<Combatant>();
                var otherActor = otherMortar.GetComponent<Combatant>();
                var selection = command.GetComponent<UnitSelection>();
                var input = command.GetComponent<RtsInputController>();
                var classification = ClassSkills.MortarAreaStatus;

                Assert.That(actor.TypedSkillHpBonus(classification), Is.EqualTo(.20).Within(.00001));
                Assert.That(otherActor.TypedSkillHpBonus(classification), Is.Zero);
                Assert.That(encounter.TryChangeIsolatedRosterLeader(auraLeader), Is.True);
                Assert.That(otherActor.TypedSkillHpBonus(classification), Is.EqualTo(.10).Within(.00001));
                Assert.That(actor.TypedSkillHpBonus(Encounter.PyroFireStatus), Is.Zero);
                Assert.That(encounter.TryChangeIsolatedRosterLeader(mortar), Is.True);

                selection.SelectSingle(otherMortar, false);
                otherMortar.Progression.AwardExperience(100000);
                for (int rank = 0; rank < 4; rank++)
                    Assert.That(command.InvestSkill(otherMortar, GrowthSkill.Training, rank), Is.EqualTo(InvestmentResult.Applied));
                Assert.That(otherActor.TypedSkillHpBonus(classification), Is.EqualTo(.15).Within(.00001));

                selection.SelectSingle(mortar, false);
                mortar.Progression.AwardExperience(100000);
                for (int rank = 0; rank < 4; rank++)
                    Assert.That(command.InvestSkill(mortar, GrowthSkill.Training, rank), Is.EqualTo(InvestmentResult.Applied));
                Assert.That(command.InvestSkill(mortar, GrowthSkill.W, 0), Is.EqualTo(InvestmentResult.Applied));
                Assert.That(command.InvestSkill(mortar, GrowthSkill.R, 0), Is.EqualTo(InvestmentResult.Applied));
                Assert.That(encounter.TryChangeIsolatedRosterLeader(auraLeader), Is.True);
                Assert.That(actor.TypedSkillHpBonus(classification), Is.EqualTo(.45).Within(.00001));
                Assert.That(ReceivedAuraIcons.ReadMatch(actor, mortar.Navigation, encounter, Time.timeAsDouble)
                    .HasFlag(ReceivedAura.ExplosiveEffect), Is.True);
                yield return new WaitForSecondsRealtime(.15f);
                GameObject.Find("Skill W").GetComponent<UnityEngine.EventSystems.EventTrigger>().OnPointerEnter(
                    new UnityEngine.EventSystems.PointerEventData(UnityEngine.EventSystems.EventSystem.current));
                yield return new WaitForSecondsRealtime(.15f);
                Assert.That(GameObject.Find("Training Tooltip").GetComponentInChildren<Text>().text, Does.Contain("2900"));

                Vector3 start = mortar.transform.position;
                var point = Ground(start + Vector3.right * 140);
                var target = encounter.SpawnMonster(point, Map01MonsterDesignCatalog.TitanId);
                Assert.That(target, Is.Not.Null);
                target.SetOrder(Order.Stop);
                var targetId = target.WorldEntityId;
                double initialHp = target.CurrentHealth;
                input.PressSkill(GrowthSkill.R, false);
                Assert.That(input.SubmitAimedSkill(new SkillTarget(point)), Is.EqualTo(SkillResult.Applied));
                Assert.That(mortar.Navigation.Agent.Warp(Ground(auraLeader.transform.position + Vector3.right * 205)), Is.True);
                Assert.That(actor.TypedSkillHpBonus(classification), Is.EqualTo(.35).Within(.00001));
                Assert.That(ReceivedAuraIcons.ReadMatch(actor, mortar.Navigation, encounter, Time.timeAsDouble)
                    .HasFlag(ReceivedAura.ExplosiveEffect), Is.False);
                Assert.That(mortar.Navigation.Agent.Warp(start), Is.True);
                Assert.That(encounter.TryChangeIsolatedRosterLeader(mortar), Is.True);

                ClickRosterTestButton("Pause Match");
                ClickRosterTestButton("Save and End Match Session");
                ClickRosterTestButton("Confirm Match Save");
                yield return null;
                yield return null;
                command = UnityEngine.Object.FindFirstObjectByType<UnitCommand>();
                ClickRosterTestButton("Match Save Browser");
                if (GameObject.Find("Open Manual Saves").GetComponent<Button>().interactable)
                    ClickRosterTestButton("Open Manual Saves");
                ClickRosterTestButton("Continue Slot 0");
                yield return null;
                yield return null;

                encounter = command.ActiveEncounter;
                mortar = command.SquadMembers[0];
                actor = mortar.GetComponent<Combatant>();
                Assert.That(mortar.IsLeader, Is.True);
                Assert.That(actor.TypedSkillHpBonus(classification), Is.EqualTo(.35).Within(.00001));
                Assert.That(encounter.CaptureCheckpoint(out var resumed, isolatedRoster: true), Is.EqualTo(CheckpointStatus.Ok));
                var field = resumed.entities.infiltrationFields.Single();
                Assert.That(field.tuning.explosiveBonus, Is.EqualTo(.45).Within(.00001));
                target = encounter.Actors.Single(creature => creature.WorldEntityId == targetId);
                Assert.That(target.CurrentHealth, Is.EqualTo(initialHp).Within(.001));
                encounter.AdvanceTimedCreatureAreas(Time.timeAsDouble + field.nextTick + .02);
                Assert.That(target.CurrentHealth, Is.EqualTo(initialHp - 1450).Within(.001));

                command.GetComponent<UnitSelection>().SelectSingle(mortar, false);
                input = command.GetComponent<RtsInputController>();
                input.PressSkill(GrowthSkill.W, false);
                Assert.That(input.SubmitAimedSkill(new SkillTarget(point)), Is.EqualTo(SkillResult.Applied));
                Assert.That(target.CurrentHealth, Is.EqualTo(initialHp - 1450 - 2700).Within(.001));

                Vector3 Ground(Vector3 sample)
                {
                    Assert.That(MapRoute.TryGround(MapRoute.Flat(sample), out var ground), Is.True);
                    return ground;
                }
            }
            finally
            {
                UnitCommand.SelectMap01RosterTest(false);
                UnitCommand.Map01RosterTestDirectoryOverride = null;
                if (Directory.Exists(folder)) Directory.Delete(folder, true);
            }
        }

        [UnityTest]
        public IEnumerator Map01TypedLeaderAurasApplyToRpgStatusEffectsAndResume()
        {
            string folder = Path.Combine(Path.GetTempPath(), "TaskForce-Map01TypedLeaderAura-" + Guid.NewGuid().ToString("N"));
            UnitCommand.SelectMap01RosterTest(false);
            UnitCommand.Map01RosterTestDirectoryOverride = folder;
            try
            {
                yield return SceneManager.LoadSceneAsync("Map01");
                yield return null;
                ClickRosterTestButton("Toggle Map01 roster test");
                yield return null;
                yield return null;
                var command = UnityEngine.Object.FindFirstObjectByType<UnitCommand>();
                GameObject.Find("Team Name").GetComponent<InputField>().text = "Typed auras";
                ClickRosterTestButton("Map01 Test Add pyro-specialist");
                ClickRosterTestButton("Map01 Test Add pyro-specialist");
                ClickRosterTestButton("Map01 Test Add mortar-specialist");
                ClickRosterTestButton("Map01 Test Add demolition-specialist");
                ClickRosterTestButton("Leader 1");
                ClickRosterTestButton("Start combat");
                yield return null;
                yield return null;

                var encounter = command.ActiveEncounter;
                Assert.That(encounter.IsProductionSurvival && encounter.IsolatedRoleRoster, Is.True);
                var fireLeader = command.SquadMembers[0];
                var pyro = command.SquadMembers[1];
                var mortar = command.SquadMembers[2];
                var explosiveLeader = command.SquadMembers[3];
                var pyroActor = pyro.GetComponent<Combatant>();
                var mortarActor = mortar.GetComponent<Combatant>();
                var selection = command.GetComponent<UnitSelection>();
                var input = command.GetComponent<RtsInputController>();

                selection.SelectSingle(pyro, false);
                pyro.Progression.AwardExperience(100000);
                Assert.That(command.InvestSkill(pyro, GrowthSkill.Q, 0), Is.EqualTo(InvestmentResult.Applied));
                Assert.That(command.InvestSkill(pyro, GrowthSkill.R, 0), Is.EqualTo(InvestmentResult.Applied));
                Assert.That(pyroActor.TypedSkillHpBonus(Encounter.PyroFireStatus), Is.EqualTo(.1));
                Assert.That(fireLeader.GetComponent<Combatant>().TypedSkillHpBonus(Encounter.PyroFireStatus), Is.Zero);
                Assert.That(mortarActor.TypedSkillHpBonus(ClassSkills.MortarAreaStatus), Is.Zero);
                yield return new WaitForSecondsRealtime(.15f);
                Assert.That(GameObject.Find("ReceivedAuraFire"), Is.Not.Null);
                var hover = new UnityEngine.EventSystems.PointerEventData(UnityEngine.EventSystems.EventSystem.current);
                GameObject.Find("Skill R").GetComponent<UnityEngine.EventSystems.EventTrigger>().OnPointerEnter(hover);
                yield return new WaitForSecondsRealtime(.15f);
                Assert.That(GameObject.Find("Training Tooltip").GetComponent<Text>().text,
                    Does.Contain(UiText.Get("SkillPyroReleaseTooltip", 30, 60, 1100, 60, 2, 2, 60)));

                var origin = pyro.transform.position;
                var outside = Ground(fireLeader.transform.position + Vector3.right * 205);
                Assert.That(pyro.Navigation.Agent.Warp(outside), Is.True);
                Assert.That(pyroActor.TypedSkillHpBonus(Encounter.PyroFireStatus), Is.Zero);
                Assert.That(ReceivedAuraIcons.ReadMatch(pyroActor, pyro.Navigation, encounter, Time.timeAsDouble)
                    .HasFlag(ReceivedAura.FireEffect), Is.False);
                Assert.That(pyro.Navigation.Agent.Warp(origin), Is.True);
                pyro.transform.rotation = Quaternion.LookRotation(Vector3.right);
                var fireTarget = Spawn(origin + Vector3.right * 18);
                double fireHp = fireTarget.CurrentHealth;
                var fireId = fireTarget.WorldEntityId;
                input.PressSkill(GrowthSkill.R, false);
                Assert.That(input.SkillInputResult, Is.EqualTo(SkillResult.Applied));
                Assert.That(fireTarget.CurrentHealth, Is.EqualTo(fireHp - 1100).Within(.001));
                Assert.That(encounter.ReadPyroBurn(fireTarget, Time.timeAsDouble).PerSecond, Is.EqualTo(198).Within(.001));

                Assert.That(encounter.TryChangeIsolatedRosterLeader(explosiveLeader), Is.True);
                Assert.That(pyroActor.TypedSkillHpBonus(Encounter.PyroFireStatus), Is.Zero);
                Assert.That(encounter.ReadPyroBurn(fireTarget, Time.timeAsDouble).PerSecond, Is.EqualTo(198).Within(.001));
                selection.SelectSingle(mortar, false);
                yield return new WaitForSecondsRealtime(.15f);
                Assert.That(GameObject.Find("ReceivedAuraExplosive"), Is.Not.Null);
                Assert.That(mortarActor.TypedSkillHpBonus(ClassSkills.MortarAreaStatus), Is.EqualTo(.1));
                mortar.Progression.AwardExperience(100000);
                Assert.That(command.InvestSkill(mortar, GrowthSkill.W, 0), Is.EqualTo(InvestmentResult.Applied));
                Assert.That(command.InvestSkill(mortar, GrowthSkill.R, 0), Is.EqualTo(InvestmentResult.Applied));
                var point = Ground(mortar.transform.position + Vector3.right * 140);
                var explosiveTarget = Spawn(point);
                double explosiveHp = explosiveTarget.CurrentHealth;
                var explosiveId = explosiveTarget.WorldEntityId;
                input.PressSkill(GrowthSkill.W, false);
                Assert.That(input.SubmitAimedSkill(new SkillTarget(point)), Is.EqualTo(SkillResult.Applied));
                Assert.That(explosiveTarget.CurrentHealth, Is.EqualTo(explosiveHp - 2200).Within(.001));

                for (int rank = 0; rank < 4; rank++)
                    Assert.That(command.InvestSkill(mortar, GrowthSkill.Training, rank), Is.EqualTo(InvestmentResult.Applied));
                Assert.That(mortarActor.TypedSkillHpBonus(ClassSkills.MortarAreaStatus), Is.EqualTo(.25));
                Assert.That(ReceivedAuraIcons.ReadMatch(mortarActor, mortar.Navigation, encounter, Time.timeAsDouble)
                    .HasFlag(ReceivedAura.ExplosiveEffect), Is.True);
                input.PressSkill(GrowthSkill.R, false);
                Assert.That(input.SubmitAimedSkill(new SkillTarget(point)), Is.EqualTo(SkillResult.Applied));

                ClickRosterTestButton("Pause Match");
                ClickRosterTestButton("Save and End Match Session");
                ClickRosterTestButton("Confirm Match Save");
                yield return null;
                yield return null;
                command = UnityEngine.Object.FindFirstObjectByType<UnitCommand>();
                ClickRosterTestButton("Match Save Browser");
                if (GameObject.Find("Open Manual Saves").GetComponent<Button>().interactable)
                    ClickRosterTestButton("Open Manual Saves");
                ClickRosterTestButton("Continue Slot 0");
                yield return null;
                yield return null;

                encounter = command.ActiveEncounter;
                Assert.That(command.SquadMembers[3].IsLeader, Is.True);
                pyro = command.SquadMembers[1];
                Assert.That(pyro.GetComponent<Combatant>().ActiveLeaderAura.ExplosiveEffectBonus, Is.EqualTo(.1));
                fireTarget = encounter.Actors.Single(target => target.WorldEntityId == fireId);
                explosiveTarget = encounter.Actors.Single(target => target.WorldEntityId == explosiveId);
                Assert.That(encounter.CaptureCheckpoint(out var resumed, isolatedRoster: true), Is.EqualTo(CheckpointStatus.Ok));
                var field = resumed.entities.infiltrationFields.Single();
                var burn = resumed.entities.pyroBurns.Single();
                Assert.That(field.tuning.explosiveBonus, Is.EqualTo(.25));
                Assert.That(burn.typedHpBonus, Is.EqualTo(.1));
                double now = Time.timeAsDouble;
                double fireBeforeTick = fireTarget.CurrentHealth, explosiveBeforeTick = explosiveTarget.CurrentHealth;
                encounter.AdvancePyroBurns(now + burn.nextTick + .02);
                encounter.AdvanceTimedCreatureAreas(now + field.nextTick + .02);
                Assert.That(fireTarget.CurrentHealth, Is.EqualTo(fireBeforeTick - 198).Within(.001));
                Assert.That(explosiveTarget.CurrentHealth, Is.EqualTo(explosiveBeforeTick - 1250).Within(.001));

                Vector3 Ground(Vector3 sample)
                {
                    Assert.That(MapRoute.TryGround(MapRoute.Flat(sample), out var ground), Is.True);
                    return ground;
                }

                Combatant Spawn(Vector3 sample)
                {
                    var creature = encounter.SpawnMonster(Ground(sample), Map01MonsterDesignCatalog.TitanId);
                    Assert.That(creature, Is.Not.Null);
                    creature.SetOrder(Order.Stop);
                    return creature;
                }
            }
            finally
            {
                UnitCommand.SelectMap01RosterTest(false);
                UnitCommand.Map01RosterTestDirectoryOverride = null;
                if (Directory.Exists(folder)) Directory.Delete(folder, true);
            }
        }

        [UnityTest]
        public IEnumerator Map01AreaRoleTrainingStatsAndMasteryResume()
        {
            string folder = Path.Combine(Path.GetTempPath(), "TaskForce-Map01AreaRoleTraining-" + Guid.NewGuid().ToString("N"));
            UnitCommand.SelectMap01RosterTest(false);
            UnitCommand.Map01RosterTestDirectoryOverride = folder;
            try
            {
                yield return SceneManager.LoadSceneAsync("Map01");
                yield return null;
                ClickRosterTestButton("Toggle Map01 roster test");
                yield return null;
                yield return null;
                var command = UnityEngine.Object.FindFirstObjectByType<UnitCommand>();
                GameObject.Find("Team Name").GetComponent<InputField>().text = "Area role training";
                ClickRosterTestButton("Map01 Test Add rifleman");
                ClickRosterTestButton("Map01 Test Add mortar-specialist");
                ClickRosterTestButton("Map01 Test Add grenadier");
                ClickRosterTestButton("Leader 1");
                ClickRosterTestButton("Start combat");
                yield return null;
                yield return null;

                var encounter = command.ActiveEncounter;
                Assert.That(encounter.IsProductionSurvival && encounter.IsolatedRoleRoster, Is.True);
                var mortar = command.SquadMembers[1];
                var grenadier = command.SquadMembers[2];
                var mortarActor = mortar.GetComponent<Combatant>();
                var grenadierActor = grenadier.GetComponent<Combatant>();
                var selection = command.GetComponent<UnitSelection>();
                var input = command.GetComponent<RtsInputController>();
                float mortarSpeed = mortarActor.WalkSpeed, grenadierSpeed = grenadierActor.WalkSpeed;
                float mortarStamina = mortar.Navigation.StaminaCapacity, grenadierStamina = grenadier.Navigation.StaminaCapacity;
                foreach (var unit in new[] { mortar, grenadier })
                {
                    selection.SelectSingle(unit, false);
                    unit.Progression.AwardExperience(100000);
                    Assert.That(command.InvestSkill(unit, GrowthSkill.Training, 1), Is.EqualTo(InvestmentResult.StaleRank));
                    for (int rank = 0; rank < 2; rank++)
                        Assert.That(command.InvestSkill(unit, GrowthSkill.Training, rank), Is.EqualTo(InvestmentResult.Applied));
                    Assert.That(command.InvestSkill(unit, GrowthSkill.W, 0), Is.EqualTo(InvestmentResult.Applied));
                }
                Assert.That(mortarActor.MortarTrainingWaitSeconds, Is.EqualTo(.5f));
                Assert.That(grenadierActor.GrenadierTrainingRadiusBonus, Is.EqualTo(3f));
                Assert.That(mortar.Navigation.StaminaCapacity, Is.EqualTo(mortarStamina));
                Assert.That(grenadier.Navigation.StaminaCapacity, Is.EqualTo(grenadierStamina));
                var slow = command.ActiveDefinition(GrowthSkill.W);
                Assert.That(slow.TryRank(grenadier.Progression, out var beforeMastery), Is.True);
                Assert.That((beforeMastery.Duration, beforeMastery.AreaRadius), Is.EqualTo((30d, 30f)));

                foreach (var unit in new[] { mortar, grenadier })
                {
                    selection.SelectSingle(unit, false);
                    for (int rank = 2; rank < 4; rank++)
                        Assert.That(command.InvestSkill(unit, GrowthSkill.Training, rank), Is.EqualTo(InvestmentResult.Applied));
                }
                Assert.That(mortar.Navigation.StaminaCapacity, Is.EqualTo(mortarStamina + 20));
                Assert.That(grenadier.Navigation.StaminaCapacity, Is.EqualTo(grenadierStamina + 20));
                float speedBonus = .1f * Map01Layout.MetersPerSecondPerStat;
                Assert.That(mortarActor.WalkSpeed, Is.EqualTo(mortarSpeed + speedBonus).Within(.01f));
                Assert.That(grenadierActor.WalkSpeed, Is.EqualTo(grenadierSpeed + speedBonus).Within(.01f));
                Assert.That(slow.TryRank(grenadier.Progression, out var afterMastery), Is.True);
                Assert.That((afterMastery.Duration, afterMastery.AreaRadius), Is.EqualTo((40d, 30f)));

                yield return null;
                ClickRosterTestButton("Unit Details Button");
                yield return new WaitForSecondsRealtime(.15f);
                Assert.That(GameObject.Find("Support stat status").GetComponent<Text>().text,
                    Does.Contain(UiText.Get("GrenadierEquipmentTrainingStatus", 3)));
                selection.SelectSingle(mortar, false);
                yield return new WaitForSecondsRealtime(.15f);
                Assert.That(GameObject.Find("Support stat status").GetComponent<Text>().text,
                    Does.Contain(UiText.Get("MortarEquipmentTrainingStatus", .5)));

                Assert.That(command.InvestSkill(mortar, GrowthSkill.R, 0), Is.EqualTo(InvestmentResult.Applied));
                Assert.That(command.ActiveDefinition(GrowthSkill.W).DamageClassification.Type, Is.EqualTo(GameDamageType.Explosive));
                Assert.That(command.ActiveDefinition(GrowthSkill.R).DamageClassification.Type, Is.EqualTo(GameDamageType.Explosive));
                Assert.That(mortarActor.MortarExplosiveBonus(new GameDamageClassification(GameDamageType.Fire, GameDamageSource.Skill)), Is.Zero);
                var origin = mortar.transform.position;
                Assert.That(MapRoute.TryGround(MapRoute.Flat(origin + Vector3.right * 130), out var point), Is.True);
                Assert.That(MapRoute.TryGround(MapRoute.Flat(origin + Vector3.right * 220), out var smokePoint), Is.True);
                var creature = encounter.SpawnMonster(point, "experiment-giant");
                Assert.That(creature, Is.Not.Null);
                creature.SetOrder(Order.Stop);
                var targetId = creature.WorldEntityId;
                double hp = creature.CurrentHealth;
                Assert.That(Cast(mortar, GrowthSkill.W, point), Is.EqualTo(SkillResult.Applied));
                Assert.That(creature.CurrentHealth, Is.EqualTo(hp - 2300).Within(.001));
                Assert.That(Cast(mortar, GrowthSkill.R, point), Is.EqualTo(SkillResult.Applied));
                Assert.That(Cast(grenadier, GrowthSkill.W, smokePoint), Is.EqualTo(SkillResult.Applied));

                ClickRosterTestButton("Pause Match");
                ClickRosterTestButton("Save and End Match Session");
                ClickRosterTestButton("Confirm Match Save");
                yield return null;
                yield return null;
                command = UnityEngine.Object.FindFirstObjectByType<UnitCommand>();
                ClickRosterTestButton("Match Save Browser");
                if (GameObject.Find("Open Manual Saves").GetComponent<Button>().interactable)
                    ClickRosterTestButton("Open Manual Saves");
                ClickRosterTestButton("Continue Slot 0");
                yield return null;
                yield return null;

                encounter = command.ActiveEncounter;
                mortar = command.SquadMembers[1];
                grenadier = command.SquadMembers[2];
                Assert.That(mortar.Progression.SkillRank(GrowthSkill.Training), Is.EqualTo(4));
                Assert.That(grenadier.Progression.SkillRank(GrowthSkill.Training), Is.EqualTo(4));
                Assert.That(mortar.GetComponent<Combatant>().MortarTrainingWaitSeconds, Is.EqualTo(.5f));
                Assert.That(grenadier.GetComponent<Combatant>().GrenadierTrainingRadiusBonus, Is.EqualTo(3f));
                Assert.That(mortar.Navigation.StaminaCapacity, Is.EqualTo(mortarStamina + 20));
                Assert.That(grenadier.Navigation.StaminaCapacity, Is.EqualTo(grenadierStamina + 20));
                Assert.That(encounter.CaptureCheckpoint(out var snapshot, isolatedRoster: true), Is.EqualTo(CheckpointStatus.Ok));
                var mortarField = snapshot.entities.infiltrationFields.Single(area => area.SkillId == ClassSkills.MortarFieldId);
                var smoke = snapshot.entities.infiltrationFields.Single(area => area.SkillId == ClassSkills.GrenadierSlowAreaId);
                Assert.That(mortarField.tuning.explosive, Is.True);
                Assert.That(mortarField.tuning.explosiveBonus, Is.EqualTo(.15));
                Assert.That(smoke.tuning.duration, Is.EqualTo(40));

                double now = Time.timeAsDouble;
                Assert.That(encounter.CreatureAreaSlowAt(smokePoint, now + 31), Is.EqualTo(.35f));
                Assert.That(encounter.CreatureAreaSlowAt(smokePoint, now + 40.1), Is.Zero);
                creature = encounter.Actors.Single(target => target.WorldEntityId == targetId);
                double beforeTick = creature.CurrentHealth;
                encounter.AdvanceTimedCreatureAreas(now + mortarField.nextTick + .03);
                Assert.That(creature.CurrentHealth, Is.EqualTo(beforeTick - 1150).Within(.001));

                SkillResult Cast(SquadUnit unit, GrowthSkill slot, Vector3 target)
                {
                    selection.SelectSingle(unit, false);
                    input.PressSkill(slot, false);
                    return input.SubmitAimedSkill(new SkillTarget(target));
                }
            }
            finally
            {
                UnitCommand.SelectMap01RosterTest(false);
                UnitCommand.Map01RosterTestDirectoryOverride = null;
                if (Directory.Exists(folder)) Directory.Delete(folder, true);
            }
        }

        [UnityTest]
        public IEnumerator Map01GrenadierAreaSequenceResumesOnlyPendingPulses()
        {
            string folder = Path.Combine(Path.GetTempPath(), "TaskForce-Map01GrenadierSequence-" + Guid.NewGuid().ToString("N"));
            UnitCommand.SelectMap01RosterTest(false);
            UnitCommand.Map01RosterTestDirectoryOverride = folder;
            try
            {
                yield return SceneManager.LoadSceneAsync("Map01");
                yield return null;
                ClickRosterTestButton("Toggle Map01 roster test");
                yield return null;
                yield return null;
                var command = UnityEngine.Object.FindFirstObjectByType<UnitCommand>();
                GameObject.Find("Team Name").GetComponent<InputField>().text = "Independent areas";
                ClickRosterTestButton("Map01 Test Add rifleman");
                ClickRosterTestButton("Map01 Test Add grenadier");
                ClickRosterTestButton("Leader 1");
                ClickRosterTestButton("Start combat");
                yield return null;
                yield return null;

                var encounter = command.ActiveEncounter;
                Assert.That(encounter.IsProductionSurvival && encounter.IsolatedRoleRoster, Is.True);
                var member = command.SquadMembers[1];
                var actor = member.GetComponent<Combatant>();
                command.GetComponent<UnitSelection>().SelectSingle(member, false);
                member.Progression.AwardExperience(100000);
                Assert.That(command.InvestSkill(member, GrowthSkill.R, 0), Is.EqualTo(InvestmentResult.Applied));
                var skill = command.ActiveDefinition(GrowthSkill.R);
                Assert.That(skill.Id, Is.EqualTo(ClassSkills.GrenadierSequenceId));
                Assert.That(skill.Implemented, Is.True);
                Assert.That(skill.TryRank(member.Progression, out var rank), Is.True);
                Assert.That((rank.Range, rank.AreaRadius, rank.AreaSpacing, rank.AreaEventCount, rank.Tick),
                    Is.EqualTo((400f, 40f, 40f, 3, .5d)));
                Assert.That((rank.AreaHealthLoss, rank.Energy, rank.Cooldown), Is.EqualTo((1500, 100, 120d)));

                var input = command.GetComponent<RtsInputController>();
                yield return new WaitForSecondsRealtime(.15f);
                var hover = new UnityEngine.EventSystems.PointerEventData(UnityEngine.EventSystems.EventSystem.current);
                var rButton = GameObject.Find("Skill R");
                Assert.That(rButton, Is.Not.Null);
                rButton.GetComponent<UnityEngine.EventSystems.EventTrigger>().OnPointerEnter(hover);
                yield return new WaitForSecondsRealtime(.15f);
                Assert.That(GameObject.Find("Training Tooltip").GetComponent<Text>().text,
                    Does.Contain(UiText.Get("SkillGrenadierSequenceTooltip", 400, 3, 40, 40, .5, 1500, 100, 120)));
                var origin = member.transform.position;
                var anchor = Ground(130);
                Vector3[] centers = { anchor, Ground(170), Ground(210) };
                var targets = new[] { Spawn(150), Spawn(225), Spawn(265) };
                var ids = targets.Select(target => target.WorldEntityId).ToArray();
                var hp = targets.Select(target => target.CurrentHealth).ToArray();

                double mp = actor.Energy;
                input.PressSkill(GrowthSkill.R, false);
                var preview = input.ReadAreaSequencePreview(anchor);
                Assert.That(preview, Has.Length.EqualTo(3));
                for (int i = 0; i < centers.Length; i++)
                    Assert.That(Vector2.Distance(MapRoute.Flat(preview[i]), MapRoute.Flat(centers[i])), Is.LessThan(.001f));
                Assert.That(input.HandleEscape(), Is.True);
                Assert.That(actor.Energy, Is.EqualTo(mp));
                input.PressSkill(GrowthSkill.R, false);
                Assert.That(input.SubmitAimedSkill(new SkillTarget(origin)), Is.EqualTo(SkillResult.InvalidTarget));
                Assert.That(actor.Energy, Is.EqualTo(mp));
                Assert.That(encounter.CaptureCheckpoint(out var before, isolatedRoster: true), Is.EqualTo(CheckpointStatus.Ok));
                Assert.That(before.entities.infiltrationFields, Is.Null.Or.Empty);

                input.PressSkill(GrowthSkill.R, false);
                Assert.That(input.SubmitAimedSkill(new SkillTarget(anchor)), Is.EqualTo(SkillResult.Applied));
                double now = Time.timeAsDouble;
                Assert.That(actor.Energy, Is.EqualTo(mp - 100));
                Assert.That(member.SkillOrders.Read(skill, now).Seconds, Is.EqualTo(120).Within(.05));
                Assert.That(targets[0].CurrentHealth, Is.EqualTo(hp[0]));
                encounter.AdvanceTimedCreatureAreas(now + .51);
                Assert.That(targets[0].CurrentHealth, Is.EqualTo(hp[0] - 1500));
                Assert.That(targets[1].CurrentHealth, Is.EqualTo(hp[1]));
                Assert.That(encounter.CaptureCheckpoint(out var queued, isolatedRoster: true), Is.EqualTo(CheckpointStatus.Ok));
                var pending = queued.entities.infiltrationFields;
                Assert.That(pending, Has.Length.EqualTo(2));
                for (int i = 0; i < pending.Length; i++)
                    Assert.That(Vector2.Distance(MapRoute.Flat(pending[i].position), MapRoute.Flat(centers[i + 1])), Is.LessThan(.001f));
                Assert.That(pending.Select(pulse => pulse.id).Distinct().Count(), Is.EqualTo(2));

                ClickRosterTestButton("Pause Match");
                ClickRosterTestButton("Save and End Match Session");
                ClickRosterTestButton("Confirm Match Save");
                yield return null;
                yield return null;
                command = UnityEngine.Object.FindFirstObjectByType<UnitCommand>();
                ClickRosterTestButton("Match Save Browser");
                if (GameObject.Find("Open Manual Saves").GetComponent<Button>().interactable)
                    ClickRosterTestButton("Open Manual Saves");
                ClickRosterTestButton("Continue Slot 0");
                yield return null;
                yield return null;

                encounter = command.ActiveEncounter;
                member = command.SquadMembers[1];
                Assert.That(member.GetComponent<Combatant>().Energy, Is.EqualTo(mp - 100).Within(.5));
                Assert.That(member.SkillOrders.Read(skill, Time.timeAsDouble).Seconds, Is.EqualTo(120).Within(.5));
                targets = ids.Select(id => encounter.Actors.Single(target => target.WorldEntityId == id)).ToArray();
                Assert.That(targets[0].CurrentHealth, Is.EqualTo(hp[0] - 1500));
                Assert.That(encounter.CaptureCheckpoint(out var resumed, isolatedRoster: true), Is.EqualTo(CheckpointStatus.Ok));
                var pulses = resumed.entities.infiltrationFields;
                Assert.That(pulses.Select(pulse => pulse.id), Is.EqualTo(pending.Select(pulse => pulse.id)));
                now = Time.timeAsDouble;
                encounter.AdvanceTimedCreatureAreas(now + pulses[0].Remaining + .01);
                Assert.That(targets[0].CurrentHealth, Is.EqualTo(hp[0] - 3000));
                Assert.That(targets[1].CurrentHealth, Is.EqualTo(hp[1]));
                encounter.AdvanceTimedCreatureAreas(now + pulses[1].Remaining + .01);
                Assert.That(targets[1].CurrentHealth, Is.EqualTo(hp[1] - 1500));
                Assert.That(targets[2].CurrentHealth, Is.EqualTo(hp[2]));
                Assert.That(encounter.CaptureCheckpoint(out var ended, isolatedRoster: true), Is.EqualTo(CheckpointStatus.Ok));
                Assert.That(ended.entities.infiltrationFields, Is.Null.Or.Empty);

                Vector3 Ground(float offset)
                {
                    Assert.That(MapRoute.TryGround(MapRoute.Flat(origin + Vector3.right * offset), out var ground), Is.True);
                    return ground;
                }

                Combatant Spawn(float offset)
                {
                    var creature = encounter.SpawnMonster(Ground(offset), "experiment-giant");
                    Assert.That(creature, Is.Not.Null);
                    creature.SetOrder(Order.Stop);
                    return creature;
                }
            }
            finally
            {
                UnitCommand.SelectMap01RosterTest(false);
                UnitCommand.Map01RosterTestDirectoryOverride = null;
                if (Directory.Exists(folder)) Directory.Delete(folder, true);
            }
        }

        [UnityTest]
        public IEnumerator Map01PlacementMarkersApplyOnceThroughOverlapButtonAndArea()
        {
            string folder = Path.Combine(Path.GetTempPath(), "TaskForce-Map01PlacementEffects-" + Guid.NewGuid().ToString("N"));
            UnitCommand.SelectMap01RosterTest(false);
            UnitCommand.Map01RosterTestDirectoryOverride = folder;
            try
            {
                yield return SceneManager.LoadSceneAsync("Map01");
                yield return null;
                ClickRosterTestButton("Toggle Map01 roster test");
                yield return null;
                yield return null;
                GameObject.Find("Team Name").GetComponent<InputField>().text = "Placed RPG areas";
                ClickRosterTestButton("Map01 Test Add " + DevelopmentDemolition.RoleId);
                ClickRosterTestButton("Leader 1");
                ClickRosterTestButton("Start combat");
                yield return null;
                yield return null;

                var command = UnityEngine.Object.FindFirstObjectByType<UnitCommand>();
                var encounter = command.ActiveEncounter;
                var member = command.SquadMembers.Single();
                var actor = member.GetComponent<Combatant>();
                var input = command.GetComponent<RtsInputController>();
                command.GetComponent<UnitSelection>().SelectSingle(member, false);
                member.Progression.AwardExperience(100000);
                Assert.That(command.InvestSkill(member, GrowthSkill.W, 0), Is.EqualTo(InvestmentResult.Applied));
                Assert.That(command.InvestSkill(member, GrowthSkill.E, 0), Is.EqualTo(InvestmentResult.Applied));
                for (int rank = 0; rank < 4; rank++)
                    Assert.That(command.InvestSkill(member, GrowthSkill.Q, rank), Is.EqualTo(InvestmentResult.Applied));
                for (int rank = 0; rank < 3; rank++)
                    Assert.That(command.InvestSkill(member, GrowthSkill.Training, rank), Is.EqualTo(InvestmentResult.Applied));

                Vector3 pad = Map01Probe.CampfirePad;
                var w = ClassSkills.DemolitionPlacementW.Value;
                var e = ClassSkills.DemolitionPlacementE.Value;
                Place(w, pad);

                var small = Spawn(pad, "infected-standard");
                double smallHp = small.CurrentHealth;
                encounter.AdvancePlacementMarkerOverlaps();
                Assert.That(small.CurrentHealth, Is.EqualTo(smallHp));
                var large = Spawn(pad, "titan");
                var outsideW = Spawn(pad + Vector3.right * 21, "titan");
                double largeHp = large.CurrentHealth, outsideHp = outsideW.CurrentHealth;
                encounter.AdvancePlacementMarkerOverlaps();
                Assert.That(large.CurrentHealth, Is.EqualTo(largeHp - 3000).Within(.01));
                Assert.That(outsideW.CurrentHealth, Is.EqualTo(outsideHp));
                encounter.AdvancePlacementMarkerOverlaps();
                Assert.That(large.CurrentHealth, Is.EqualTo(largeHp - 3000).Within(.01));

                Place(e, pad);
                Assert.That(input.SelectPlacementMarker(pad), Is.True);
                yield return null;
                largeHp = large.CurrentHealth;
                outsideHp = outsideW.CurrentHealth;
                double mp = actor.Energy;
                var before = member.SkillOrders.Read(e, Time.timeAsDouble).Charges;
                ClickRosterTestButton("Operate installation");
                Assert.That(large.CurrentHealth, Is.EqualTo(largeHp - 2400).Within(.01));
                Assert.That(outsideW.CurrentHealth, Is.EqualTo(outsideHp - 2400).Within(.01));
                Assert.That(actor.Energy, Is.EqualTo(mp));
                Assert.That(member.SkillOrders.Read(e, Time.timeAsDouble).Charges, Is.EqualTo(before));
                Assert.That(input.SelectPlacementMarker(pad), Is.False);

                Place(e, pad);
                Vector3 neighbor = Ground(pad + Vector3.right * 7);
                Place(e, neighbor);
                outsideHp = outsideW.CurrentHealth;
                var effect = new GameDamageClassification(GameDamageType.Explosive, GameDamageSource.Skill,
                    shape: GameDamageShape.Area);
                actor.ApplyMonsterAreaHealthStatus(pad, encounter.PlacementFloors.FloorAt(pad), 1, 100, effect);
                Assert.That(outsideW.CurrentHealth, Is.EqualTo(outsideHp - 4800).Within(.01));
                Assert.That(input.SelectPlacementMarker(pad), Is.False);
                Assert.That(input.SelectPlacementMarker(neighbor), Is.False);
                Assert.That(encounter.CaptureCheckpoint(out var final, isolatedRoster: true), Is.EqualTo(CheckpointStatus.Ok));
                Assert.That(final.entities.demolitionPlacements, Is.Null.Or.Empty);

                Vector3 Ground(Vector3 point)
                {
                    Assert.That(MapRoute.TryGround(MapRoute.Flat(point), out var grounded), Is.True);
                    return grounded;
                }

                Combatant Spawn(Vector3 point, string kind)
                {
                    var creature = encounter.SpawnMonster(Ground(point), kind);
                    Assert.That(creature, Is.Not.Null);
                    creature.SetOrder(Order.Stop);
                    return creature;
                }

                void Place(SkillDefinition skill, Vector3 point)
                {
                    Assert.That(member.Navigation.TrySpawnPosition(point + Vector3.back * 8, .6f, out var start), Is.True);
                    Assert.That(member.Navigation.Agent.Warp(start), Is.True);
                    Physics.SyncTransforms();
                    Assert.That(command.TryInstallationApproach(member, point, null, 0), Is.True);
                    Assert.That(member.Navigation.Agent.Warp(member.Navigation.Destination), Is.True);
                    Physics.SyncTransforms();
                    Assert.That(actor.TryPlaceDemolitionMarker(skill.Id, point, 0), Is.True);
                }
            }
            finally
            {
                UnitCommand.SelectMap01RosterTest(false);
                UnitCommand.Map01RosterTestDirectoryOverride = null;
                if (Directory.Exists(folder)) Directory.Delete(folder, true);
            }
        }

        [UnityTest]
        public IEnumerator Map01DemolitionTrainingAddsToLeaderAuraOnCreatureLink()
        {
            string folder = Path.Combine(Path.GetTempPath(), "TaskForce-Map01DemolitionAreaTraining-" + Guid.NewGuid().ToString("N"));
            UnitCommand.SelectMap01RosterTest(false);
            UnitCommand.Map01RosterTestDirectoryOverride = folder;
            try
            {
                yield return SceneManager.LoadSceneAsync("Map01");
                yield return null;
                ClickRosterTestButton("Toggle Map01 roster test");
                yield return null;
                yield return null;
                GameObject.Find("Team Name").GetComponent<InputField>().text = "Area training amount";
                ClickRosterTestButton("Map01 Test Add " + DevelopmentDemolition.RoleId);
                ClickRosterTestButton("Map01 Test Add " + DevelopmentDemolition.RoleId);
                ClickRosterTestButton("Leader 1");
                ClickRosterTestButton("Start combat");
                yield return null;
                yield return null;

                var command = UnityEngine.Object.FindFirstObjectByType<UnitCommand>();
                var encounter = command.ActiveEncounter;
                var input = command.GetComponent<RtsInputController>();
                var selection = command.GetComponent<UnitSelection>();
                var leader = command.SquadMembers[0];
                var trained = command.SquadMembers[1];
                var actor = trained.GetComponent<Combatant>();
                Warp(leader, -1050, -1200);
                Warp(trained, -1052, -1200);
                foreach (var member in command.SquadMembers)
                {
                    selection.SelectSingle(member, false);
                    member.Progression.AwardExperience(100000);
                    Assert.That(command.InvestSkill(member, GrowthSkill.R, 0), Is.EqualTo(InvestmentResult.Applied));
                }

                Assert.That(leader.GetComponent<Combatant>().CreatureLinkAreaHpBonus(), Is.Zero);
                Assert.That(actor.CreatureLinkAreaHpBonus(), Is.EqualTo(.10).Within(.00001));
                selection.SelectSingle(trained, false);
                for (int rank = 0; rank < 4; rank++)
                {
                    Assert.That(command.InvestSkill(trained, GrowthSkill.Q, rank), Is.EqualTo(InvestmentResult.Applied));
                    Assert.That(actor.CreatureLinkAreaHpBonus(), Is.EqualTo(.10 + .05 * (rank + 1)).Within(.00001));
                }

                var untrainedTarget = Spawn(-1050, -1180);
                double untrainedHp = untrainedTarget.CurrentHealth;
                Apply(leader, untrainedTarget);
                Assert.That(untrainedHp - untrainedTarget.CurrentHealth, Is.EqualTo(9000).Within(.01));

                var trainedTarget = Spawn(-1030, -1180);
                double trainedHp = trainedTarget.CurrentHealth;
                Apply(trained, trainedTarget);
                Assert.That(trainedHp - trainedTarget.CurrentHealth, Is.EqualTo(11700).Within(.01));

                void Apply(SquadUnit member, Combatant creature)
                {
                    selection.SelectSingle(member, false);
                    encounter.FlareVision.Add(creature.transform.position, Time.timeAsDouble,
                        new VisionSettings.FlareSettings { radius = 5, durationSeconds = 20 }, planar: true);
                    input.PressSkill(GrowthSkill.R, false);
                    Assert.That(input.SubmitAimedSkill(new SkillTarget(default, monster: creature)), Is.EqualTo(SkillResult.Applied));
                    input.PressSkill(GrowthSkill.R, false);
                    Assert.That(input.SkillInputResult, Is.EqualTo(SkillResult.Applied));
                }

                void Warp(SquadUnit member, float x, float z)
                {
                    Assert.That(MapRoute.TryGround(new Vector2(x, z), out var point), Is.True);
                    Assert.That(member.Navigation.Agent.Warp(point), Is.True);
                }

                Combatant Spawn(float x, float z)
                {
                    Assert.That(MapRoute.TryGround(new Vector2(x, z), out var point), Is.True);
                    var creature = encounter.SpawnMonster(point, "titan");
                    Assert.That(creature, Is.Not.Null);
                    creature.SetOrder(Order.Stop);
                    return creature;
                }
            }
            finally
            {
                UnitCommand.SelectMap01RosterTest(false);
                UnitCommand.Map01RosterTestDirectoryOverride = null;
                if (Directory.Exists(folder)) Directory.Delete(folder, true);
            }
        }

        [UnityTest]
        public IEnumerator Map01CreatureLinkSharesSightAndEndsOnceThroughBothPaths()
        {
            string folder = Path.Combine(Path.GetTempPath(), "TaskForce-Map01CreatureLink-" + Guid.NewGuid().ToString("N"));
            UnitCommand.SelectMap01RosterTest(false);
            UnitCommand.Map01RosterTestDirectoryOverride = folder;
            try
            {
                yield return SceneManager.LoadSceneAsync("Map01");
                yield return null;
                ClickRosterTestButton("Toggle Map01 roster test");
                yield return null;
                yield return null;
                GameObject.Find("Team Name").GetComponent<InputField>().text = "Shared creature mark";
                ClickRosterTestButton("Map01 Test Add " + DevelopmentDemolition.RoleId);
                ClickRosterTestButton("Map01 Test Add " + DevelopmentDemolition.RoleId);
                ClickRosterTestButton("Leader 1");
                ClickRosterTestButton("Start combat");
                yield return null;
                yield return null;

                var command = UnityEngine.Object.FindFirstObjectByType<UnitCommand>();
                var encounter = command.ActiveEncounter;
                var selection = command.GetComponent<UnitSelection>();
                var input = command.GetComponent<RtsInputController>();
                var owner = command.SquadMembers[0];
                var other = command.SquadMembers[1];

                Vector3 origin = Ground(-1050, -1200);
                Assert.That(owner.Navigation.Agent.Warp(origin), Is.True);
                Assert.That(other.Navigation.Agent.Warp(Ground(-1052, -1200)), Is.True);
                foreach (var member in command.SquadMembers)
                {
                    selection.SelectSingle(member, false);
                    member.Progression.AwardExperience(100000);
                    Assert.That(command.InvestSkill(member, GrowthSkill.R, 0), Is.EqualTo(InvestmentResult.Applied));
                }

                var marked = Spawn(-1044, -1180);
                var nearby = Spawn(-1030, -940);
                var outside = Spawn(-950, -940);
                encounter.FlareVision.Add(marked.transform.position, Time.timeAsDouble,
                    new VisionSettings.FlareSettings { radius = 5, durationSeconds = 20 }, planar: true);
                double original = marked.CurrentHealth, nearHp = nearby.CurrentHealth, farHp = outside.CurrentHealth;
                var ownerActor = owner.GetComponent<Combatant>();
                double mp = ownerActor.Energy;
                selection.SelectSingle(owner, false);
                input.PressSkill(GrowthSkill.R, false);
                Assert.That(input.SubmitAimedSkill(new SkillTarget(default, monster: marked)), Is.EqualTo(SkillResult.Applied));
                Assert.That(ownerActor.Energy, Is.EqualTo(mp - 100));
                Assert.That(marked.CurrentHealth, Is.EqualTo(original));
                Assert.That(owner.SkillOrders.Read(ClassSkills.CreatureLink, Time.timeAsDouble).Seconds, Is.Zero);

                var newer = Ground(-1050, -940);
                Assert.That(marked.GetComponent<UnityEngine.AI.NavMeshAgent>().Warp(newer), Is.True);
                Assert.That(encounter.VisibleCreatureLinkPoint(owner), Is.EqualTo(marked.CreatureMarkerPosition));
                Assert.That(encounter.CanExploreMapPoint(newer), Is.True);
                Assert.That(encounter.CaptureCheckpoint(out var captured, isolatedRoster: true), Is.EqualTo(CheckpointStatus.Ok));
                Assert.That(captured.entities.creatureLinks.Single().creature, Is.EqualTo(marked.WorldEntityId.ToString("N")));
                Assert.That(encounter.PreviewCheckpoint(captured, out _), Is.EqualTo(CheckpointStatus.Ok));

                input.PressSkill(GrowthSkill.R, false);
                Assert.That(input.SkillInputResult, Is.EqualTo(SkillResult.Applied));
                Assert.That(encounter.HasCreatureLink(owner), Is.False);
                Assert.That(marked.CurrentHealth, Is.EqualTo(original - 9000));
                Assert.That(nearby.CurrentHealth, Is.EqualTo(nearHp - 9000));
                Assert.That(outside.CurrentHealth, Is.EqualTo(farHp));
                Assert.That(ownerActor.Energy, Is.EqualTo(mp - 100));
                Assert.That(owner.SkillOrders.Read(ClassSkills.CreatureLink, Time.timeAsDouble).Seconds, Is.EqualTo(300).Within(.05));
                input.PressSkill(GrowthSkill.R, false);
                Assert.That(marked.CurrentHealth, Is.EqualTo(original - 9000));

                selection.SelectSingle(other, false);
                Assert.That(other.Navigation.Agent.Warp(Ground(-1050, -960)), Is.True);
                encounter.FlareVision.Add(newer, Time.timeAsDouble,
                    new VisionSettings.FlareSettings { radius = 5, durationSeconds = 20 }, planar: true);
                input.PressSkill(GrowthSkill.R, false);
                Assert.That(input.SubmitAimedSkill(new SkillTarget(default, monster: marked)), Is.EqualTo(SkillResult.Applied));
                marked.ReceiveDirectHealthDamage(marked.CurrentHealth, origin: MatchDamageOrigin.Status);
                Assert.That(encounter.HasCreatureLink(other), Is.False);
                Assert.That(other.SkillOrders.Read(ClassSkills.CreatureLink, Time.timeAsDouble).Seconds, Is.EqualTo(300).Within(.05));
                Assert.That(nearby.CurrentHealth, Is.EqualTo(nearHp - 9000));
                Assert.That(encounter.CaptureCheckpoint(out var finished, isolatedRoster: true), Is.EqualTo(CheckpointStatus.Ok));
                Assert.That(finished.entities.creatureLinks, Is.Null.Or.Empty);

                Vector3 Ground(float x, float z)
                {
                    Assert.That(MapRoute.TryGround(new Vector2(x, z), out var point), Is.True);
                    return point;
                }

                Combatant Spawn(float x, float z)
                {
                    var creature = encounter.SpawnMonster(Ground(x, z), "titan");
                    Assert.That(creature, Is.Not.Null);
                    creature.SetOrder(Order.Stop);
                    return creature;
                }
            }
            finally
            {
                UnitCommand.SelectMap01RosterTest(false);
                UnitCommand.Map01RosterTestDirectoryOverride = null;
                if (Directory.Exists(folder)) Directory.Delete(folder, true);
            }
        }

        [UnityTest]
        public IEnumerator Map01BothSupportRolesRecoverInactiveMarkersWithBagSpace()
        {
            string folder = Path.Combine(Path.GetTempPath(), "TaskForce-Map01MarkerRecovery-" + Guid.NewGuid().ToString("N"));
            UnitCommand.SelectMap01RosterTest(false);
            UnitCommand.Map01RosterTestDirectoryOverride = folder;
            try
            {
                yield return SceneManager.LoadSceneAsync("Map01");
                yield return null;
                ClickRosterTestButton("Toggle Map01 roster test");
                yield return null;
                yield return null;
                GameObject.Find("Team Name").GetComponent<InputField>().text = "Inactive marker recovery";
                ClickRosterTestButton("Map01 Test Add " + ClassSkills.Engineer);
                ClickRosterTestButton("Map01 Test Add " + DevelopmentDemolition.RoleId);
                ClickRosterTestButton("Map01 Test Add rifleman");
                ClickRosterTestButton("Leader 1");
                ClickRosterTestButton("Start combat");
                yield return null;
                yield return null;

                var command = UnityEngine.Object.FindFirstObjectByType<UnitCommand>();
                var encounter = command.ActiveEncounter;
                var selection = command.GetComponent<UnitSelection>();
                var input = command.GetComponent<RtsInputController>();
                var engineer = command.SquadMembers[0];
                var specialist = command.SquadMembers[1];
                var rifleman = command.SquadMembers[2];
                var specialistActor = specialist.GetComponent<Combatant>();
                var first = Map01Probe.CampfirePad;
                Assert.That(MapRoute.TryGround(MapRoute.Flat(first + Vector3.right * 7), out var second), Is.True);
                selection.SelectSingle(specialist, false);
                specialist.Progression.AwardExperience(100000);
                Assert.That(command.InvestSkill(specialist, GrowthSkill.W, 0), Is.EqualTo(InvestmentResult.Applied));
                Assert.That(command.InvestSkill(specialist, GrowthSkill.E, 0), Is.EqualTo(InvestmentResult.Applied));
                PlaceFixture(ClassSkills.DemolitionPlacementWId, first);
                PlaceFixture(ClassSkills.DemolitionPlacementEId, second);
                Assert.That(encounter.CaptureCheckpoint(out var start, isolatedRoster: true), Is.EqualTo(CheckpointStatus.Ok));
                var markers = start.entities.demolitionPlacements;

                input.ToggleSkillPanel();
                selection.SelectSingle(rifleman, false);
                Assert.That(command.ActiveDefinition(GrowthSkill.E), Is.Not.SameAs(ClassSkills.MarkerRecovery));
                Assert.That(command.UseSkill(rifleman, ClassSkills.MarkerRecovery, new SkillTarget(first), false),
                    Is.EqualTo(SkillResult.InvalidTarget));

                selection.SelectSingle(engineer, false);
                Assert.That(engineer.Progression.SkillRank(GrowthSkill.Training), Is.Zero);
                Assert.That(command.ActiveDefinition(GrowthSkill.E), Is.SameAs(ClassSkills.MarkerRecovery));
                Warp(engineer, first + Vector3.back * 8);
                while (engineer.Inventory.TryStore(new ItemInstance(ItemDefinition.RecoveredPlacementE))) { }
                double engineerMp = engineer.GetComponent<Combatant>().Energy;
                Assert.That(Recover(first), Is.EqualTo(SkillResult.NoBenefit));
                Assert.That(encounter.CaptureCheckpoint(out var full, isolatedRoster: true), Is.EqualTo(CheckpointStatus.Ok));
                Assert.That(full.entities.demolitionPlacements.Select(row => row.id), Is.EqualTo(markers.Select(row => row.id)));

                int slot = Enumerable.Range(0, UnitInventory.GeneralSlots)
                    .First(index => engineer.Inventory.At(index)?.Definition == ItemDefinition.RecoveredPlacementE);
                Assert.That(engineer.Inventory.Drop(slot, 1), Is.Not.Null);
                Assert.That(Recover(first), Is.EqualTo(SkillResult.Moving));
                Assert.That(engineer.Inventory.At(slot), Is.Null);
                Assert.That(engineer.Navigation.Agent.Warp(engineer.Navigation.Destination), Is.True);
                Physics.SyncTransforms();
                engineer.SkillOrders.Advance(Time.timeAsDouble);
                Assert.That(engineer.SkillOrders.Result, Is.EqualTo(SkillResult.Applied));
                Assert.That(engineer.Inventory.At(slot).InstanceId.ToString("N"), Is.EqualTo(markers[0].id));
                Assert.That(engineer.Inventory.At(slot).Definition, Is.SameAs(ItemDefinition.RecoveredPlacementW));
                Assert.That(engineer.GetComponent<Combatant>().Energy, Is.EqualTo(engineerMp));
                Assert.That(Recover(first), Is.EqualTo(SkillResult.InvalidTarget));

                selection.SelectSingle(specialist, false);
                Assert.That(specialist.Progression.SkillRank(GrowthSkill.Training), Is.Zero);
                Warp(specialist, second + Vector3.back * .6f);
                double specialistMp = specialistActor.Energy;
                specialist.SkillOrders.BeginSupportCooldown(ClassSkills.DemolitionPlacementE.Value, Time.timeAsDouble);
                var charges = specialist.SkillOrders.Read(ClassSkills.DemolitionPlacementE.Value, Time.timeAsDouble).Charges;
                Assert.That(charges, Is.EqualTo(1));
                Assert.That(Recover(second), Is.EqualTo(SkillResult.Applied));
                Assert.That(Enumerable.Range(0, UnitInventory.GeneralSlots).Select(specialist.Inventory.At)
                    .Any(item => item?.InstanceId.ToString("N") == markers[1].id &&
                        item.Definition == ItemDefinition.RecoveredPlacementE), Is.True);
                Assert.That(specialistActor.Energy, Is.EqualTo(specialistMp));
                Assert.That(specialist.SkillOrders.Read(ClassSkills.DemolitionPlacementE.Value, Time.timeAsDouble).Charges,
                    Is.EqualTo(charges));
                Assert.That(encounter.CaptureCheckpoint(out var end, isolatedRoster: true), Is.EqualTo(CheckpointStatus.Ok));
                Assert.That(encounter.PreviewCheckpoint(end, out _), Is.EqualTo(CheckpointStatus.Ok));
                Assert.That(end.entities.demolitionPlacements, Is.Null.Or.Empty);

                SkillResult Recover(Vector3 point)
                {
                    input.PressSkill(GrowthSkill.E, false);
                    return input.SubmitAimedSkill(new SkillTarget(point));
                }

                void Warp(SquadUnit unit, Vector3 point)
                {
                    Assert.That(unit.Navigation.TrySpawnPosition(point, .3f, out var sample), Is.True);
                    Assert.That(unit.Navigation.Agent.Warp(sample), Is.True);
                    Physics.SyncTransforms();
                }

                void PlaceFixture(string id, Vector3 point)
                {
                    Warp(specialist, point + Vector3.back * 8);
                    Assert.That(command.TryInstallationApproach(specialist, point, null, 0), Is.True);
                    Assert.That(specialist.Navigation.Agent.Warp(specialist.Navigation.Destination), Is.True);
                    Physics.SyncTransforms();
                    Assert.That(specialistActor.TryPlaceDemolitionMarker(id, point, 0), Is.True);
                }
            }
            finally
            {
                UnitCommand.SelectMap01RosterTest(false);
                UnitCommand.Map01RosterTestDirectoryOverride = null;
                if (Directory.Exists(folder)) Directory.Delete(folder, true);
            }
        }

        [UnityTest]
        public IEnumerator Map01DemolitionMarkersUsePlacementChargesAndResume()
        {
            string folder = Path.Combine(Path.GetTempPath(), "TaskForce-Map01DemolitionMarkers-" + Guid.NewGuid().ToString("N"));
            UnitCommand.SelectMap01RosterTest(false);
            UnitCommand.Map01RosterTestDirectoryOverride = folder;
            try
            {
                yield return SceneManager.LoadSceneAsync("Map01");
                yield return null;
                ClickRosterTestButton("Toggle Map01 roster test");
                yield return null;
                yield return null;
                GameObject.Find("Team Name").GetComponent<InputField>().text = "Inactive placement markers";
                ClickRosterTestButton("Map01 Test Add " + DevelopmentDemolition.RoleId);
                ClickRosterTestButton("Leader 1");
                ClickRosterTestButton("Start combat");
                yield return null;
                yield return null;

                var command = UnityEngine.Object.FindFirstObjectByType<UnitCommand>();
                var encounter = command.ActiveEncounter;
                Assert.That(encounter.IsolatedRoleRoster, Is.True);
                var unit = command.SquadMembers.Single();
                var actor = unit.GetComponent<Combatant>();
                var input = command.GetComponent<RtsInputController>();
                command.GetComponent<UnitSelection>().SelectSingle(unit, false);
                unit.Progression.AwardExperience(100000);
                Assert.That(command.InvestSkill(unit, GrowthSkill.W, 0), Is.EqualTo(InvestmentResult.Applied));
                Assert.That(command.InvestSkill(unit, GrowthSkill.E, 0), Is.EqualTo(InvestmentResult.Applied));
                var w = command.ActiveDefinition(GrowthSkill.W);
                var e = command.ActiveDefinition(GrowthSkill.E);
                Assert.That(w.Id, Is.EqualTo(ClassSkills.DemolitionPlacementWId));
                Assert.That(e.Id, Is.EqualTo(ClassSkills.DemolitionPlacementEId));
                double now = Time.timeAsDouble;
                foreach (var skill in new[] { w, e })
                {
                    Assert.That(skill.TryRank(unit.Progression, out var rank), Is.True);
                    var ready = unit.SkillOrders.Read(skill, now);
                    Assert.That((ready.Charges, ready.Maximum, ready.Energy), Is.EqualTo((2, 2, 40)));
                    Assert.That(unit.SkillOrders.CooldownFor(skill, rank, now), Is.EqualTo(60));
                }
                Assert.That(command.InvestSkill(unit, GrowthSkill.Training, 0), Is.EqualTo(InvestmentResult.Applied));
                Assert.That(command.InvestSkill(unit, GrowthSkill.Training, 1), Is.EqualTo(InvestmentResult.Applied));

                var pad = Map01Probe.CampfirePad;
                Assert.That(MapRoute.TryGround(MapRoute.Flat(pad + Vector3.right * 7), out var second), Is.True);
                double mp = actor.Energy;
                Place(GrowthSkill.W, pad);
                Place(GrowthSkill.E, second);
                Assert.That(actor.Energy, Is.EqualTo(mp - 80));
                now = Time.timeAsDouble;
                foreach (var skill in new[] { w, e })
                {
                    var spent = unit.SkillOrders.Read(skill, now);
                    Assert.That((spent.Charges, spent.Maximum), Is.EqualTo((1, 2)));
                    Assert.That(spent.Seconds, Is.EqualTo(45).Within(.1));
                }
                Assert.That(encounter.CaptureCheckpoint(out var saved, isolatedRoster: true), Is.EqualTo(CheckpointStatus.Ok));
                var placements = saved.entities.demolitionPlacements;
                Assert.That(placements.Select(row => row.skill), Is.EqualTo(new[] { w.Id, e.Id }));
                Assert.That(placements.All(row => row.owner == unit.UnitId), Is.True);
                Assert.That(placements.Select(row => row.id).Distinct().Count(), Is.EqualTo(2));
                Assert.That(encounter.Installations.Any(site => placements.Any(row => row.id == site.EntityId.ToString("N"))),
                    Is.False);

                ClickRosterTestButton("Pause Match");
                ClickRosterTestButton("Save and End Match Session");
                ClickRosterTestButton("Confirm Match Save");
                yield return null;
                yield return null;
                ClickRosterTestButton("Match Save Browser");
                if (GameObject.Find("Open Manual Saves").GetComponent<Button>().interactable)
                    ClickRosterTestButton("Open Manual Saves");
                ClickRosterTestButton("Continue Slot 0");
                yield return null;
                yield return null;
                command = UnityEngine.Object.FindFirstObjectByType<UnitCommand>();
                encounter = command.ActiveEncounter;
                unit = command.SquadMembers.Single();
                Assert.That(encounter.CaptureCheckpoint(out var resumed, isolatedRoster: true), Is.EqualTo(CheckpointStatus.Ok));
                Assert.That(resumed.entities.demolitionPlacements.Select(row => (row.id, row.owner, row.position)),
                    Is.EqualTo(placements.Select(row => (row.id, row.owner, row.position))));
                Assert.That(unit.GetComponent<Combatant>().Energy, Is.EqualTo(mp - 80).Within(.5));
                now = Time.timeAsDouble;
                foreach (var skill in new[] { w, e })
                {
                    var restored = unit.SkillOrders.Read(skill, now);
                    Assert.That(restored.Charges, Is.EqualTo(1));
                    Assert.That(restored.Seconds, Is.EqualTo(45).Within(.5));
                    Assert.That(unit.SkillOrders.Read(skill, now + restored.Seconds + .01).Charges, Is.EqualTo(2));
                }

                void Place(GrowthSkill slot, Vector3 point)
                {
                    Assert.That(unit.Navigation.TrySpawnPosition(point + Vector3.back * 8, .6f, out var start), Is.True);
                    Assert.That(unit.Navigation.Agent.Warp(start), Is.True);
                    Physics.SyncTransforms();
                    double before = actor.Energy;
                    input.PressSkill(slot, false);
                    Assert.That(input.SubmitAimedSkill(new SkillTarget(point)), Is.EqualTo(SkillResult.Moving));
                    Assert.That(actor.Energy, Is.EqualTo(before));
                    Assert.That(unit.Navigation.Agent.Warp(unit.Navigation.Destination), Is.True);
                    Physics.SyncTransforms();
                    unit.SkillOrders.Advance(Time.timeAsDouble);
                    Assert.That(unit.SkillOrders.Result, Is.EqualTo(SkillResult.Applied));
                    Assert.That(actor.Energy, Is.EqualTo(before - 40));
                }
            }
            finally
            {
                UnitCommand.SelectMap01RosterTest(false);
                UnitCommand.Map01RosterTestDirectoryOverride = null;
                if (Directory.Exists(folder)) Directory.Delete(folder, true);
            }
        }

        [UnityTest]
        public IEnumerator Map01RifleFocusSpendsReserveAndScalesOneCreatureHealthResult()
        {
            string folder = Path.Combine(Path.GetTempPath(), "TaskForce-Map01RifleFocus-" + Guid.NewGuid().ToString("N"));
            UnitCommand.SelectMap01RosterTest(false);
            UnitCommand.Map01RosterTestDirectoryOverride = folder;
            try
            {
                yield return SceneManager.LoadSceneAsync("Map01");
                yield return null;
                ClickRosterTestButton("Toggle Map01 roster test");
                yield return null;
                yield return null;
                GameObject.Find("Team Name").GetComponent<InputField>().text = "Rifleman RPG result";
                ClickRosterTestButton("Map01 Test Add rifleman");
                ClickRosterTestButton("Leader 1");
                ClickRosterTestButton("Start combat");
                yield return null;
                yield return null;

                var command = UnityEngine.Object.FindFirstObjectByType<UnitCommand>();
                var encounter = command.ActiveEncounter;
                Assert.That(encounter.IsolatedRoleRoster, Is.True);
                var unit = command.SquadMembers.Single();
                var actor = unit.GetComponent<Combatant>();
                var input = command.GetComponent<RtsInputController>();
                command.GetComponent<UnitSelection>().SelectSingle(unit, false);
                unit.Progression.AwardExperience(100000);
                for (int rank = 0; rank < 3; rank++)
                    Assert.That(command.InvestSkill(unit, GrowthSkill.R, rank), Is.EqualTo(InvestmentResult.Applied));

                Assert.That(MapRoute.TryGround(new Vector2(-1050, -1200), out var origin), Is.True);
                Assert.That(unit.Navigation.Agent.Warp(origin), Is.True);
                var creature = encounter.SpawnMonster(origin + Vector3.forward * 16, "titan");
                var nearby = encounter.SpawnMonster(origin + Vector3.forward * 23, "experiment-giant");
                Assert.That(creature, Is.Not.Null);
                Assert.That(nearby, Is.Not.Null);
                creature.SetOrder(Order.Stop);
                nearby.SetOrder(Order.Stop);
                encounter.FlareVision.Add(creature.transform.position, Time.timeAsDouble,
                    new VisionSettings.FlareSettings { radius = 5, durationSeconds = 20 }, planar: true);

                var inventory = unit.Inventory;
                var hp = creature.CurrentHealth;
                var nearbyHp = nearby.CurrentHealth;
                var mp = actor.Energy;
                var skill = command.ActiveDefinition(GrowthSkill.R);
                Assert.That(skill, Is.SameAs(ClassSkills.RifleFocus));
                Assert.That(inventory.ReserveCount, Is.GreaterThanOrEqualTo(2));
                if (inventory.ReserveCount > 1)
                    Assert.That(inventory.Drop(UnitInventory.ReserveSlot, inventory.ReserveCount - 1), Is.Not.Null);

                input.PressSkill(GrowthSkill.R, false);
                Assert.That(input.SubmitAimedSkill(new SkillTarget(default, monster: creature)), Is.EqualTo(SkillResult.NoBenefit));
                Assert.That(creature.CurrentHealth, Is.EqualTo(hp));
                Assert.That(actor.Energy, Is.EqualTo(mp));
                Assert.That(inventory.ReserveCount, Is.EqualTo(1));
                Assert.That(unit.SkillOrders.Read(skill, Time.timeAsDouble).Seconds, Is.Zero);

                var supplies = UnitInventory.CreateDevelopmentPack("rifleman");
                Assert.That(supplies.TryStore(new ItemInstance(ItemDefinition.Magazine)), Is.True);
                Assert.That(supplies.TransferLooseMagazineTo(inventory), Is.True);
                var attack = actor.BasicAttackStat;
                int quantity = 2 * actor.GameMagazineCapacity;
                Assert.That(quantity, Is.GreaterThan(2));
                Assert.That(hp, Is.GreaterThan(attack.Maximum * quantity));

                input.PressSkill(GrowthSkill.R, false);
                Assert.That(input.SubmitAimedSkill(new SkillTarget(default, monster: creature)), Is.EqualTo(SkillResult.Applied));
                Assert.That(hp - creature.CurrentHealth, Is.InRange(attack.Minimum * quantity, attack.Maximum * quantity));
                Assert.That(nearby.CurrentHealth, Is.EqualTo(nearbyHp));
                Assert.That(inventory.ReserveCount, Is.Zero);
                Assert.That(actor.Energy, Is.EqualTo(mp - 70));
                Assert.That(unit.SkillOrders.Read(skill, Time.timeAsDouble).Seconds, Is.EqualTo(120).Within(.05));
            }
            finally
            {
                UnitCommand.SelectMap01RosterTest(false);
                UnitCommand.Map01RosterTestDirectoryOverride = null;
                if (Directory.Exists(folder)) Directory.Delete(folder, true);
            }
        }

        [UnityTest]
        public IEnumerator Map01RadioAreaSequenceAppliesAtAnchorAndThenOverlapsOnSchedule()
        {
            string folder = Path.Combine(Path.GetTempPath(), "TaskForce-Map01RadioAreas-" + Guid.NewGuid().ToString("N"));
            UnitCommand.SelectMap01RosterTest(false);
            UnitCommand.Map01RosterTestDirectoryOverride = folder;
            try
            {
                yield return SceneManager.LoadSceneAsync("Map01");
                yield return null;
                ClickRosterTestButton("Toggle Map01 roster test");
                yield return null;
                yield return null;
                GameObject.Find("Team Name").GetComponent<InputField>().text = "Radio area sequence";
                ClickRosterTestButton("Map01 Test Add rifleman");
                ClickRosterTestButton("Map01 Test Add " + ClassSkills.Radio);
                ClickRosterTestButton("Leader 1");
                ClickRosterTestButton("Start combat");
                yield return null;
                yield return null;

                var command = UnityEngine.Object.FindFirstObjectByType<UnitCommand>();
                var encounter = command.ActiveEncounter;
                Assert.That(encounter.IsProductionSurvival && encounter.IsolatedRoleRoster, Is.True);
                var member = command.SquadMembers[1];
                var actor = member.GetComponent<Combatant>();
                command.GetComponent<UnitSelection>().SelectSingle(member, false);
                member.Progression.AwardExperience(100000);
                Assert.That(command.InvestSkill(member, GrowthSkill.R, 0), Is.EqualTo(InvestmentResult.Applied));
                Assert.That(command.InvestSkill(member, GrowthSkill.R, 1), Is.EqualTo(InvestmentResult.Applied));
                Assert.That(command.ActiveDefinition(GrowthSkill.R), Is.SameAs(ClassSkills.RadioAreaSequence));

                Vector3 origin = member.transform.position;
                Vector3 anchor = Ground(130);
                var overlap = Spawn(145);
                var secondOnly = Spawn(195);
                var outside = Spawn(215);
                double overlapHp = overlap.CurrentHealth;
                double secondHp = secondOnly.CurrentHealth;
                double outsideHp = outside.CurrentHealth;
                double mp = actor.Energy;

                var input = command.GetComponent<RtsInputController>();
                input.PressSkill(GrowthSkill.R, false);
                var preview = input.ReadAreaSequencePreview(anchor);
                Assert.That(preview, Has.Length.EqualTo(2));
                Assert.That(preview[0], Is.EqualTo(anchor));
                Assert.That(Vector2.Distance(MapRoute.Flat(preview[1]), MapRoute.Flat(Ground(160))), Is.LessThan(.001f));
                Assert.That(input.SubmitAimedSkill(new SkillTarget(anchor)), Is.EqualTo(SkillResult.Applied));
                double now = Time.timeAsDouble;
                Assert.That(actor.Energy, Is.EqualTo(mp - 70));
                Assert.That(member.SkillOrders.Read(ClassSkills.RadioAreaSequence, now).Seconds, Is.EqualTo(120).Within(.05));
                Assert.That(overlap.CurrentHealth, Is.EqualTo(overlapHp - 2500));
                Assert.That(secondOnly.CurrentHealth, Is.EqualTo(secondHp));

                encounter.AdvanceTimedCreatureAreas(now + .49);
                Assert.That(overlap.CurrentHealth, Is.EqualTo(overlapHp - 2500));
                Assert.That(secondOnly.CurrentHealth, Is.EqualTo(secondHp));
                Assert.That(encounter.CaptureCheckpoint(out var checkpoint, isolatedRoster: true), Is.EqualTo(CheckpointStatus.Ok));
                Assert.That(checkpoint.entities.infiltrationFields, Has.Length.EqualTo(1));

                encounter.AdvanceTimedCreatureAreas(now + .51);
                Assert.That(overlap.CurrentHealth, Is.EqualTo(overlapHp - 5000));
                Assert.That(secondOnly.CurrentHealth, Is.EqualTo(secondHp - 2500));
                Assert.That(outside.CurrentHealth, Is.EqualTo(outsideHp));
                encounter.AdvanceTimedCreatureAreas(now + 1.1);
                Assert.That(overlap.CurrentHealth, Is.EqualTo(overlapHp - 5000));
                Assert.That(encounter.CaptureCheckpoint(out var finished, isolatedRoster: true), Is.EqualTo(CheckpointStatus.Ok));
                Assert.That(finished.entities.infiltrationFields, Is.Null.Or.Empty);

                Vector3 Ground(float offset)
                {
                    Assert.That(MapRoute.TryGround(MapRoute.Flat(origin + Vector3.right * offset), out var ground), Is.True);
                    return ground;
                }

                Combatant Spawn(float offset)
                {
                    var creature = encounter.SpawnMonster(Ground(offset), "experiment-giant");
                    Assert.That(creature, Is.Not.Null);
                    creature.SetOrder(Order.Stop);
                    return creature;
                }
            }
            finally
            {
                UnitCommand.SelectMap01RosterTest(false);
                UnitCommand.Map01RosterTestDirectoryOverride = null;
                if (Directory.Exists(folder)) Directory.Delete(folder, true);
            }
        }

        [UnityTest]
        public IEnumerator Map01MortarAreaAndCooldownProgressResume()
        {
            string folder = Path.Combine(Path.GetTempPath(), "TaskForce-Map01MortarArea-" + Guid.NewGuid().ToString("N"));
            UnitCommand.SelectMap01RosterTest(false);
            UnitCommand.Map01RosterTestDirectoryOverride = folder;
            try
            {
                yield return SceneManager.LoadSceneAsync("Map01");
                yield return null;
                ClickRosterTestButton("Toggle Map01 roster test");
                yield return null;
                yield return null;
                var command = UnityEngine.Object.FindFirstObjectByType<UnitCommand>();
                GameObject.Find("Team Name").GetComponent<InputField>().text = "Area cooldown recovery";
                ClickRosterTestButton("Map01 Test Add rifleman");
                ClickRosterTestButton("Map01 Test Add mortar-specialist");
                ClickRosterTestButton("Leader 1");
                ClickRosterTestButton("Start combat");
                yield return null;
                yield return null;

                var encounter = command.ActiveEncounter;
                Assert.That(encounter.IsProductionSurvival && encounter.IsolatedRoleRoster, Is.True);
                var member = command.SquadMembers[1];
                var actor = member.GetComponent<Combatant>();
                var input = command.GetComponent<RtsInputController>();
                command.GetComponent<UnitSelection>().SelectSingle(member, false);
                member.Progression.AwardExperience(100000);
                for (int rank = 0; rank < 2; rank++)
                    Assert.That(command.InvestSkill(member, GrowthSkill.Q, rank), Is.EqualTo(InvestmentResult.Applied));
                Assert.That(command.InvestSkill(member, GrowthSkill.W, 0), Is.EqualTo(InvestmentResult.Applied));
                Assert.That(command.InvestSkill(member, GrowthSkill.R, 0), Is.EqualTo(InvestmentResult.Applied));
                for (int rank = 0; rank < 4; rank++)
                    Assert.That(command.InvestSkill(member, GrowthSkill.E, rank), Is.EqualTo(InvestmentResult.Applied));
                var pulse = command.ActiveDefinition(GrowthSkill.W);
                var field = command.ActiveDefinition(GrowthSkill.R);
                var recovery = command.ActiveDefinition(GrowthSkill.E);
                Assert.That((pulse.Id, field.Id, recovery.Id),
                    Is.EqualTo((ClassSkills.MortarPulseId, ClassSkills.MortarFieldId, ClassSkills.MortarRecoveryId)));

                var origin = member.transform.position;
                Assert.That(MapRoute.TryGround(MapRoute.Flat(origin + Vector3.right * 180), out var center), Is.True);
                var creatures = new[] { Spawn(32), Spawn(64), Spawn(70) };
                var ids = creatures.Select(creature => creature.WorldEntityId).ToArray();
                var before = creatures.Select(creature => creature.CurrentHealth).ToArray();
                double energy = actor.Energy;

                input.PressSkill(GrowthSkill.W, false);
                var preview = input.ReadRangePreview();
                Assert.That(preview.HasValue, Is.True);
                Assert.That(preview.Value.Radius, Is.EqualTo(33f).Within(.001f));
                Assert.That(preview.Value.Distance, Is.EqualTo(600f));
                Assert.That(input.HandleEscape(), Is.True);
                Assert.That(actor.Energy, Is.EqualTo(energy));
                Assert.That(Cast(GrowthSkill.W), Is.EqualTo(SkillResult.Applied));
                Assert.That(creatures[0].CurrentHealth, Is.EqualTo(before[0] - 2000));
                Assert.That(creatures[1].CurrentHealth, Is.EqualTo(before[1]));
                Assert.That(Cast(GrowthSkill.R), Is.EqualTo(SkillResult.Applied));
                Assert.That(creatures[1].CurrentHealth, Is.EqualTo(before[1]));

                double started = Time.timeAsDouble;
                input.PressSkill(GrowthSkill.E, false);
                Assert.That(input.SkillInputResult, Is.EqualTo(SkillResult.Applied));
                Assert.That(actor.Energy, Is.EqualTo(energy - 220));
                Assert.That(member.SkillOrders.Read(pulse, started).Seconds, Is.EqualTo(60).Within(.05));
                Assert.That(member.SkillOrders.Read(field, started).Seconds, Is.EqualTo(180).Within(.05));
                Assert.That(member.SkillOrders.Read(recovery, started).Seconds, Is.EqualTo(90).Within(.05));
                yield return new WaitForSecondsRealtime(.15f);
                var hover = new UnityEngine.EventSystems.PointerEventData(UnityEngine.EventSystems.EventSystem.current);
                GameObject.Find("Skill R").GetComponent<UnityEngine.EventSystems.EventTrigger>().OnPointerEnter(hover);
                yield return new WaitForSecondsRealtime(.15f);
                Assert.That(GameObject.Find("Training Tooltip").GetComponent<Text>().text,
                    Does.Contain(UiText.Get("SkillMortarFieldTooltip", 800, 66f, 1000, 1, 5, 120, 180)));
                Assert.That(encounter.CaptureCheckpoint(out var checkpoint, isolatedRoster: true), Is.EqualTo(CheckpointStatus.Ok));
                var areaId = checkpoint.entities.infiltrationFields.Single().id;

                ClickRosterTestButton("Pause Match");
                ClickRosterTestButton("Save and End Match Session");
                ClickRosterTestButton("Confirm Match Save");
                yield return null;
                yield return null;
                command = UnityEngine.Object.FindFirstObjectByType<UnitCommand>();
                ClickRosterTestButton("Match Save Browser");
                if (GameObject.Find("Open Manual Saves").GetComponent<Button>().interactable)
                    ClickRosterTestButton("Open Manual Saves");
                ClickRosterTestButton("Continue Slot 0");
                yield return null;
                yield return null;

                encounter = command.ActiveEncounter;
                member = command.SquadMembers[1];
                actor = member.GetComponent<Combatant>();
                creatures = ids.Select(id => encounter.Actors.Single(creature => creature.WorldEntityId == id)).ToArray();
                Assert.That(encounter.CaptureCheckpoint(out var resumed, isolatedRoster: true), Is.EqualTo(CheckpointStatus.Ok));
                var savedArea = resumed.entities.infiltrationFields.Single();
                Assert.That(savedArea.id, Is.EqualTo(areaId));
                Assert.That(savedArea.tuning.radius, Is.EqualTo(66f).Within(.001f));
                Assert.That(actor.Energy, Is.EqualTo(energy - 220).Within(1));
                double now = Time.timeAsDouble;
                var active = actor.MortarRecoveryAt(now);
                Assert.That(active.fraction, Is.EqualTo(.5));
                Assert.That(active.remaining, Is.InRange(18d, 20d));
                double w = member.SkillOrders.Read(pulse, now).Seconds;
                double r = member.SkillOrders.Read(field, now).Seconds;
                double e = member.SkillOrders.Read(recovery, now).Seconds;
                Assert.That(w, Is.EqualTo(60).Within(2));
                Assert.That(r, Is.EqualTo(180).Within(2));
                Assert.That(e, Is.EqualTo(90).Within(2));
                Assert.That(member.SkillOrders.Read(pulse, now + 2).Seconds, Is.EqualTo(w - 3).Within(.01));
                Assert.That(member.SkillOrders.Read(field, now + 2).Seconds, Is.EqualTo(r - 3).Within(.01));
                Assert.That(member.SkillOrders.Read(recovery, now + 2).Seconds, Is.EqualTo(e - 2).Within(.01));

                double after = now + active.remaining + 2;
                Assert.That(member.SkillOrders.Read(pulse, after).Seconds, Is.EqualTo(w - 1.5 * active.remaining - 2).Within(.01));
                Assert.That(member.SkillOrders.Read(field, after).Seconds, Is.EqualTo(r - 1.5 * active.remaining - 2).Within(.01));
                Assert.That(actor.MortarRecoveryAt(after).Present, Is.False);

                encounter.AdvanceTimedCreatureAreas(now + savedArea.Remaining + .05);
                Assert.That(creatures[0].CurrentHealth, Is.EqualTo(0));
                Assert.That(creatures[1].CurrentHealth, Is.EqualTo(before[1] - 5000));
                Assert.That(creatures[2].CurrentHealth, Is.EqualTo(before[2]));

                SkillResult Cast(GrowthSkill slot)
                {
                    input.PressSkill(slot, false);
                    return input.SubmitAimedSkill(new SkillTarget(center));
                }

                Combatant Spawn(float offset)
                {
                    Assert.That(MapRoute.TryGround(MapRoute.Flat(center + Vector3.back * offset), out var ground), Is.True);
                    var creature = encounter.SpawnMonster(ground, "experiment-giant");
                    Assert.That(creature, Is.Not.Null);
                    creature.SetOrder(Order.Stop);
                    Assert.That(encounter.SameSupportFloor(center, creature.transform.position), Is.True);
                    return creature;
                }
            }
            finally
            {
                UnitCommand.SelectMap01RosterTest(false);
                UnitCommand.Map01RosterTestDirectoryOverride = null;
                if (Directory.Exists(folder)) Directory.Delete(folder, true);
            }
        }

        [UnityTest]
        public IEnumerator Map01RookieDefaultsAndBonusesRespectLevelAndSavedTraitSelections()
        {
            string folder = Path.Combine(Path.GetTempPath(), "TaskForce-RookieTrait-" + Guid.NewGuid().ToString("N"));
            UnitCommand.SelectMap01RosterTest(false);
            UnitCommand.Map01RosterTestDirectoryOverride = folder;
            try
            {
                Assert.That(new TraitProfile().IsUnlocked(CommonTrait.Rookie), Is.True);
                yield return SceneManager.LoadSceneAsync("Map01");
                yield return null;
                ClickRosterTestButton("Toggle Map01 roster test");
                yield return null;
                yield return null;
                GameObject.Find("Team Name").GetComponent<InputField>().text = "Rookie trait";
                ClickRosterTestButton("Map01 Test Add rifleman");
                ClickRosterTestButton("Map01 Test Add medic");
                ClickRosterTestButton("Map01 Test Add scout");
                ClickRosterTestButton("Leader 1");

                ClickRosterTestButton("Formation Traits 2");
                ClickRosterTestButton("Test trait slot 1");
                ClickRosterTestButton("Clear test trait slot");
                ClickRosterTestButton("Close Traits");
                ClickRosterTestButton("Formation Traits 3");
                ClickRosterTestButton("Test trait slot 1");
                while (GameObject.Find("Test trait physical") == null &&
                    GameObject.Find("Next test traits").GetComponent<Button>().interactable)
                    ClickRosterTestButton("Next test traits");
                ClickRosterTestButton("Test trait physical");
                ClickRosterTestButton("Close Traits");
                ClickRosterTestButton("Start combat");
                yield return null;
                yield return null;

                var command = UnityEngine.Object.FindFirstObjectByType<UnitCommand>();
                Assert.That(command.Map01RosterTest, Is.True);
                var rookie = command.SquadMembers[0];
                var cleared = command.SquadMembers[1];
                var replaced = command.SquadMembers[2];
                var ids = command.SquadMembers.Select(member => member.DeploymentMember.Id).ToArray();
                AssertSlots(rookie, cleared, replaced);

                while (rookie.Progression.Level < 11)
                    rookie.Progression.AwardExperience(rookie.Progression.NextLevelExperience - rookie.Progression.Experience);
                AssertAward(rookie, 120m);
                AssertHealthLoss(rookie, 90);
                rookie.Progression.AwardExperience(rookie.Progression.NextLevelExperience - rookie.Progression.Experience);
                Assert.That(rookie.Progression.Level, Is.EqualTo(12));
                AssertAward(rookie, 100m);
                AssertHealthLoss(rookie, 90);
                AssertAward(cleared, 100m);
                AssertHealthLoss(cleared, 100);

                ClickRosterTestButton("Pause Match");
                ClickRosterTestButton("Save and End Match Session");
                ClickRosterTestButton("Confirm Match Save");
                yield return null;
                yield return null;
                command = UnityEngine.Object.FindFirstObjectByType<UnitCommand>();
                ClickRosterTestButton("Match Save Browser");
                if (GameObject.Find("Open Manual Saves").GetComponent<Button>().interactable)
                    ClickRosterTestButton("Open Manual Saves");
                ClickRosterTestButton("Continue Slot 0");
                yield return null;
                yield return null;

                rookie = Restored(ids[0]);
                cleared = Restored(ids[1]);
                replaced = Restored(ids[2]);
                AssertSlots(rookie, cleared, replaced);
                Assert.That(rookie.Progression.Level, Is.EqualTo(12));
                AssertAward(rookie, 100m);
                AssertHealthLoss(rookie, 90);

                SquadUnit Restored(int id) => command.SquadMembers.Single(member => member.DeploymentMember.Id == id);
            }
            finally
            {
                UnitCommand.SelectMap01RosterTest(false);
                UnitCommand.Map01RosterTestDirectoryOverride = null;
                if (Directory.Exists(folder)) Directory.Delete(folder, true);
            }

            static void AssertSlots(SquadUnit rookie, SquadUnit cleared, SquadUnit replaced)
            {
                Assert.That(rookie.DeploymentMember.TraitAt(0), Is.EqualTo(CommonTrait.Rookie));
                Assert.That(rookie.DeploymentMember.TraitAt(1), Is.EqualTo(CommonTrait.None));
                Assert.That(cleared.DeploymentMember.TraitAt(0), Is.EqualTo(CommonTrait.None));
                Assert.That(replaced.DeploymentMember.TraitAt(0), Is.EqualTo(CommonTrait.Physical));
            }

            static void AssertAward(SquadUnit unit, decimal expected)
            {
                decimal before = unit.Progression.TotalEarnedExperience;
                unit.Progression.AwardMatchExperience(100m);
                Assert.That(unit.Progression.TotalEarnedExperience - before, Is.EqualTo(expected));
            }

            static void AssertHealthLoss(SquadUnit unit, double expected)
            {
                var actor = unit.GetComponent<Combatant>();
                double before = actor.Health;
                actor.ReceiveDirectHealthDamage(100, origin: MatchDamageOrigin.Environment);
                Assert.That(before - actor.Health, Is.EqualTo(expected).Within(.0001));
            }
        }

        [UnityTest]
        public IEnumerator Map01MarksmanWAppliesOwnedHealthResultOnlyInsideRearRectangle()
        {
            string folder = Path.Combine(Path.GetTempPath(), "TaskForce-MarksmanRearHealthResult-" + Guid.NewGuid().ToString("N"));
            UnitCommand.SelectMap01RosterTest(false);
            UnitCommand.Map01RosterTestDirectoryOverride = folder;
            try
            {
                yield return SceneManager.LoadSceneAsync("Map01");
                yield return null;
                ClickRosterTestButton("Toggle Map01 roster test");
                yield return null;
                yield return null;
                GameObject.Find("Team Name").GetComponent<InputField>().text = "Marksman rear HP effect";
                ClickRosterTestButton("Map01 Test Add rifleman");
                ClickRosterTestButton("Map01 Test Add " + DevelopmentRoleCatalog.MarksmanRoleId);
                ClickRosterTestButton("Leader 1");
                ClickRosterTestButton("Start combat");
                yield return null;
                yield return null;

                var command = UnityEngine.Object.FindFirstObjectByType<UnitCommand>();
                var encounter = command.ActiveEncounter;
                Assert.That(encounter.IsolatedRoleRoster, Is.True);
                var other = command.SquadMembers[0];
                var owner = command.SquadMembers[1];
                var actor = owner.GetComponent<Combatant>();
                command.GetComponent<UnitSelection>().SelectSingle(owner, false);
                owner.Progression.AwardExperience(100000);
                Assert.That(command.InvestSkill(owner, GrowthSkill.W, 0), Is.EqualTo(InvestmentResult.Applied));
                Assert.That(command.InvestSkill(owner, GrowthSkill.W, 1), Is.EqualTo(InvestmentResult.Applied));

                var center = owner.transform.position + Vector3.right * 60;
                var primary = Spawn(0, 0);
                var inside = Spawn(1.3f, .3f);
                var outside = Spawn(1.3f, .7f);
                var beyond = Spawn(3.3f, 0);
                var inFront = Spawn(-1, 0);
                double beyondHp = beyond.Health;
                double inFrontHp = inFront.Health;
                double original = inside.Health;
                double outsideHp = outside.Health;
                var results = new System.Collections.Generic.List<HealthEffectResult>();
                encounter.HealthEffectResolved += results.Add;

                encounter.PublishBasicCreatureHealthChange(primary, owner, -100, critical: false);
                Assert.That(inside.Health, Is.EqualTo(original));
                var input = command.GetComponent<RtsInputController>();
                input.PressSkill(GrowthSkill.W, false);
                Assert.That(input.SkillInputResult, Is.EqualTo(SkillResult.Applied));
                Assert.That(actor.MarksmanRearEffectActive, Is.True);

                encounter.PublishBasicCreatureHealthChange(primary, other, -100, critical: false);
                encounter.PublishBasicCreatureHealthChange(primary, owner, 0, critical: false, shieldDelta: -100);
                Assert.That(inside.Health, Is.EqualTo(original));

                results.Clear();
                encounter.PublishBasicCreatureHealthChange(primary, owner, -100, critical: false);
                Assert.That(inside.Health, Is.EqualTo(original - 60));
                Assert.That(outside.Health, Is.EqualTo(outsideHp));
                Assert.That(results.Count, Is.EqualTo(2));
                Assert.That(results[1].PrimaryEventId, Is.EqualTo(results[0].EventId));
                Assert.That(results[1].HealthDelta, Is.EqualTo(-60));
                Assert.That(beyond.Health, Is.EqualTo(beyondHp));
                Assert.That(inFront.Health, Is.EqualTo(inFrontHp));
                actor.ConsumeMarksmanRearEffect(results[1], inside.WorldEntityId, inside.transform.position);
                Assert.That(outside.Health, Is.EqualTo(outsideHp));
                Assert.That(results.Count, Is.EqualTo(2));

                input.PressSkill(GrowthSkill.W, false);
                Assert.That(actor.MarksmanRearEffectActive, Is.False);
                encounter.PublishBasicCreatureHealthChange(primary, owner, -100, critical: false);
                Assert.That(inside.Health, Is.EqualTo(original - 60));

                Combatant Spawn(float x, float z)
                {
                    Assert.That(MapRoute.TryGround(MapRoute.Flat(center + new Vector3(x, 0, z)), out var ground), Is.True);
                    var creature = encounter.SpawnMonster(ground, "infected-standard");
                    Assert.That(creature, Is.Not.Null);
                    creature.SetOrder(Order.Stop);
                    return creature;
                }
            }
            finally
            {
                UnitCommand.SelectMap01RosterTest(false);
                UnitCommand.Map01RosterTestDirectoryOverride = null;
                if (Directory.Exists(folder)) Directory.Delete(folder, true);
            }
        }

        [UnityTest]
        public IEnumerator Map01MachineWConsumesOnlyOwnedPrimaryHealthWhileToggled()
        {
            string folder = Path.Combine(Path.GetTempPath(), "TaskForce-MachineWHealthResult-" + Guid.NewGuid().ToString("N"));
            UnitCommand.SelectMap01RosterTest(false);
            UnitCommand.Map01RosterTestDirectoryOverride = folder;
            try
            {
                yield return SceneManager.LoadSceneAsync("Map01");
                yield return null;
                ClickRosterTestButton("Toggle Map01 roster test");
                yield return null;
                yield return null;
                GameObject.Find("Team Name").GetComponent<InputField>().text = "Machine W result";
                ClickRosterTestButton("Map01 Test Add rifleman");
                ClickRosterTestButton("Map01 Test Add " + ClassSkills.MachineGunner);
                ClickRosterTestButton("Leader 1");
                ClickRosterTestButton("Start combat");
                yield return null;
                yield return null;

                var command = UnityEngine.Object.FindFirstObjectByType<UnitCommand>();
                var encounter = command.ActiveEncounter;
                Assert.That(encounter.IsolatedRoleRoster, Is.True);
                var other = command.SquadMembers[0];
                var owner = command.SquadMembers[1];
                var actor = owner.GetComponent<Combatant>();
                command.GetComponent<UnitSelection>().SelectSingle(owner, false);
                owner.Progression.AwardExperience(100000);
                Assert.That(command.InvestSkill(owner, GrowthSkill.W, 0), Is.EqualTo(InvestmentResult.Applied));
                Assert.That(command.InvestSkill(owner, GrowthSkill.W, 1), Is.EqualTo(InvestmentResult.Applied));

                var primary = Spawn(0);
                var inside = Spawn(.8f);
                var outside = Spawn(1.5f);
                double original = inside.Health;
                double outsideHp = outside.Health;
                var results = new System.Collections.Generic.List<HealthEffectResult>();
                encounter.HealthEffectResolved += results.Add;

                encounter.PublishBasicCreatureHealthChange(primary, owner, -100, critical: false);
                Assert.That(inside.Health, Is.EqualTo(original));
                var input = command.GetComponent<RtsInputController>();
                input.PressSkill(GrowthSkill.W, false);
                Assert.That(input.SkillInputResult, Is.EqualTo(SkillResult.Applied));
                Assert.That(actor.MachineSecondaryHealthActive, Is.True);

                encounter.PublishBasicCreatureHealthChange(primary, other, -100, critical: false);
                encounter.PublishBasicCreatureHealthChange(primary, owner, 0, critical: false, shieldDelta: -100);
                Assert.That(inside.Health, Is.EqualTo(original));

                results.Clear();
                encounter.PublishBasicCreatureHealthChange(primary, owner, -100, critical: false);
                Assert.That(inside.Health, Is.EqualTo(original - 50));
                Assert.That(outside.Health, Is.EqualTo(outsideHp));
                Assert.That(results.Count, Is.EqualTo(2));
                Assert.That(results[1].PrimaryEventId, Is.EqualTo(results[0].EventId));
                Assert.That(results[1].HealthDelta, Is.EqualTo(-50));
                actor.ConsumeMachineSecondaryHealthResult(results[1], inside);
                Assert.That(outside.Health, Is.EqualTo(outsideHp));
                Assert.That(results.Count, Is.EqualTo(2));

                input.PressSkill(GrowthSkill.W, false);
                Assert.That(actor.MachineSecondaryHealthActive, Is.False);
                encounter.PublishBasicCreatureHealthChange(primary, owner, -100, critical: false);
                Assert.That(inside.Health, Is.EqualTo(original - 50));

                Combatant Spawn(float offset)
                {
                    Assert.That(MapRoute.TryGround(new Vector2(-1050 + offset, -1160), out var ground), Is.True);
                    var creature = encounter.SpawnMonster(ground, "infected-standard");
                    Assert.That(creature, Is.Not.Null);
                    creature.SetOrder(Order.Stop);
                    return creature;
                }
            }
            finally
            {
                UnitCommand.SelectMap01RosterTest(false);
                UnitCommand.Map01RosterTestDirectoryOverride = null;
                if (Directory.Exists(folder)) Directory.Delete(folder, true);
            }
        }

        [UnityTest]
        public IEnumerator Map01RiotQUsesOwnedShieldOnlyPrimaryResults()
        {
            string folder = Path.Combine(Path.GetTempPath(), "TaskForce-RiotShieldResult-" + Guid.NewGuid().ToString("N"));
            UnitCommand.SelectMap01RosterTest(false);
            UnitCommand.Map01RosterTestDirectoryOverride = folder;
            try
            {
                yield return SceneManager.LoadSceneAsync("Map01");
                yield return null;
                ClickRosterTestButton("Toggle Map01 roster test");
                yield return null;
                yield return null;
                GameObject.Find("Team Name").GetComponent<InputField>().text = "Riot shield result";
                ClickRosterTestButton("Map01 Test Add rifleman");
                ClickRosterTestButton("Map01 Test Add " + ClassSkills.Riot);
                ClickRosterTestButton("Leader 1");
                ClickRosterTestButton("Start combat");
                yield return null;
                yield return null;

                var command = UnityEngine.Object.FindFirstObjectByType<UnitCommand>();
                var encounter = command.ActiveEncounter;
                Assert.That(encounter.IsolatedRoleRoster, Is.True);
                var other = command.SquadMembers[0];
                var owner = command.SquadMembers[1];
                var actor = owner.GetComponent<Combatant>();
                command.GetComponent<UnitSelection>().SelectSingle(owner, false);
                owner.Progression.AwardExperience(100000);
                Assert.That(command.InvestSkill(owner, GrowthSkill.Q, 0), Is.EqualTo(InvestmentResult.Applied));
                Assert.That(command.InvestSkill(owner, GrowthSkill.Q, 1), Is.EqualTo(InvestmentResult.Applied));

                var point = owner.transform.position + Vector3.right * 100;
                Assert.That(MapRoute.TryGround(MapRoute.Flat(point), out var ground), Is.True);
                var creature = encounter.SpawnMonster(ground, "infected-standard");
                Assert.That(creature, Is.Not.Null);
                creature.SetOrder(Order.Stop);
                int floor = encounter.PlacementFloors.FloorAt(creature.transform.position);
                double hp = creature.Health;
                var shield = new CombatShield();
                shield.Reset(100);
                typeof(Combatant).GetField("shield", BindingFlags.Instance | BindingFlags.NonPublic).SetValue(creature, shield);

                var results = new System.Collections.Generic.List<HealthEffectResult>();
                encounter.HealthEffectResolved += results.Add;
                var submit = typeof(Combatant).GetMethod("ApplyDamage", BindingFlags.Instance | BindingFlags.NonPublic);
                Assert.That(submit, Is.Not.Null);

                ApplyResult(owner, default);
                Assert.That(results, Is.Empty);
                ApplyResult(other, new DamageResult(true, false, 10, 10, 0));
                Assert.That(creature.CaptureMonster(Time.timeAsDouble, floor).suppression, Is.Zero);
                actor.ConsumeRiotSuppressionResult(results[0], creature);
                Assert.That(creature.CaptureMonster(Time.timeAsDouble, floor).suppression, Is.Zero);

                var secondary = encounter.PublishHealthEffectResult(owner.UnitId, creature.WorldEntityId.ToString("N"),
                    null, GameDamageClassification.BasicPhysical, 0, primaryEventId: results[0].EventId, shieldDelta: -10);
                actor.ConsumeRiotSuppressionResult(secondary, creature);
                Assert.That(creature.CaptureMonster(Time.timeAsDouble, floor).suppression, Is.Zero);

                results.Clear();
                ApplyResult(owner, new DamageResult(true, false, 25, 25, 0));
                Assert.That(creature.Health, Is.EqualTo(hp));
                Assert.That(creature.Shield, Is.EqualTo(65));
                Assert.That(results.Count, Is.EqualTo(1));
                Assert.That(results[0].HealthDelta, Is.Zero);
                Assert.That(results[0].ShieldDelta, Is.EqualTo(-25));
                Assert.That(results[0].IsPrimaryBasicHealthLoss, Is.False);
                double now = Time.timeAsDouble;
                var state = creature.CaptureMonster(now, floor);
                Assert.That(state.suppressionFraction, Is.EqualTo(.15).Within(.00001));
                Assert.That(state.suppression, Is.EqualTo(2).Within(.01));
                Assert.That(creature.CaptureMonster(now + 2.01, floor).suppressionFraction, Is.Zero);

                // Feed an adjudicated RPG result into the common health layer.
                void ApplyResult(SquadUnit source, DamageResult result) =>
                    submit.Invoke(creature, new object[] { result, true, source, MatchDamageOrigin.Actor,
                        default(GameDamageClassification), false, true });
            }
            finally
            {
                UnitCommand.SelectMap01RosterTest(false);
                UnitCommand.Map01RosterTestDirectoryOverride = null;
                if (Directory.Exists(folder)) Directory.Delete(folder, true);
            }
        }

        [UnityTest]
        public IEnumerator Map01PyroQConsumesOwnedBasicResultsWithinTheApprovedRadius()
        {
            string folder = Path.Combine(Path.GetTempPath(), "TaskForce-PyroQBasicResult-" + Guid.NewGuid().ToString("N"));
            UnitCommand.SelectMap01RosterTest(false);
            UnitCommand.Map01RosterTestDirectoryOverride = folder;
            try
            {
                yield return SceneManager.LoadSceneAsync("Map01");
                yield return null;
                ClickRosterTestButton("Toggle Map01 roster test");
                yield return null;
                yield return null;
                GameObject.Find("Team Name").GetComponent<InputField>().text = "Pyro status results";
                ClickRosterTestButton("Map01 Test Add rifleman");
                ClickRosterTestButton("Map01 Test Add " + MatchCoreRules.PyroSpecialistId);
                ClickRosterTestButton("Leader 1");
                ClickRosterTestButton("Start combat");
                yield return null;
                yield return null;

                var command = UnityEngine.Object.FindFirstObjectByType<UnitCommand>();
                var encounter = command.ActiveEncounter;
                Assert.That(encounter.IsolatedRoleRoster, Is.True);
                var other = command.SquadMembers[0];
                var owner = command.SquadMembers[1];
                var center = owner.transform.position + Vector3.right * 100;
                var primary = Spawn(0);
                var inside = Spawn(2);
                var outside = Spawn(4);

                encounter.PublishBasicCreatureHealthChange(primary, owner, -20, critical: false);
                Assert.That(encounter.ReadPyroBurn(primary, Time.timeAsDouble).Stacks, Is.Zero);
                command.GetComponent<UnitSelection>().SelectSingle(owner, false);
                owner.Progression.AwardExperience(100000);
                Assert.That(command.InvestSkill(owner, GrowthSkill.Q, 0), Is.EqualTo(InvestmentResult.Applied));

                encounter.PublishBasicCreatureHealthChange(primary, other, -20, critical: false);
                Assert.That(encounter.ReadPyroBurn(primary, Time.timeAsDouble).Stacks, Is.Zero);
                encounter.PublishBasicCreatureHealthChange(primary, owner, -20, critical: false);
                var status = encounter.ReadPyroBurn(primary, Time.timeAsDouble);
                Assert.That(status.Stacks, Is.EqualTo(1));
                Assert.That(status.PerSecond, Is.EqualTo(20));
                Assert.That(status.Remaining, Is.EqualTo(15).Within(.01));
                Assert.That(encounter.ReadPyroBurn(inside, Time.timeAsDouble).Stacks, Is.EqualTo(1));
                Assert.That(encounter.ReadPyroBurn(outside, Time.timeAsDouble).Stacks, Is.Zero);

                yield return new WaitForSeconds(.25f);
                for (int i = 0; i < 10; i++)
                    encounter.PublishBasicCreatureHealthChange(primary, owner, -20, critical: false);
                var refreshed = encounter.ReadPyroBurn(inside, Time.timeAsDouble);
                Assert.That(refreshed.Stacks, Is.EqualTo(9));
                Assert.That(refreshed.PerSecond, Is.EqualTo(180));
                Assert.That(refreshed.Remaining, Is.EqualTo(15).Within(.01));
                Assert.That(encounter.ReadPyroBurn(outside, Time.timeAsDouble).Stacks, Is.Zero);

                Combatant Spawn(float offset)
                {
                    Assert.That(MapRoute.TryGround(MapRoute.Flat(center + Vector3.right * offset), out var ground), Is.True);
                    var creature = encounter.SpawnMonster(ground, "infected-standard");
                    Assert.That(creature, Is.Not.Null);
                    creature.SetOrder(Order.Stop);
                    return creature;
                }
            }
            finally
            {
                UnitCommand.SelectMap01RosterTest(false);
                UnitCommand.Map01RosterTestDirectoryOverride = null;
                if (Directory.Exists(folder)) Directory.Delete(folder, true);
            }
        }

        [UnityTest]
        public IEnumerator Map01ResonanceConsumesOnlyOwnedPrimaryHealthResults()
        {
            string folder = Path.Combine(Path.GetTempPath(), "TaskForce-ResonanceHealthResult-" + Guid.NewGuid().ToString("N"));
            UnitCommand.SelectMap01RosterTest(false);
            UnitCommand.Map01RosterTestDirectoryOverride = folder;
            try
            {
                yield return SceneManager.LoadSceneAsync("Map01");
                yield return null;
                ClickRosterTestButton("Toggle Map01 roster test");
                yield return null;
                yield return null;
                GameObject.Find("Team Name").GetComponent<InputField>().text = "Health results";
                ClickRosterTestButton("Map01 Test Add rifleman");
                ClickRosterTestButton("Map01 Test Add advanced-weapons-specialist");
                ClickRosterTestButton("Leader 1");
                ClickRosterTestButton("Start combat");
                yield return null;
                yield return null;

                var command = UnityEngine.Object.FindFirstObjectByType<UnitCommand>();
                var encounter = command.ActiveEncounter;
                Assert.That(encounter.IsolatedRoleRoster, Is.True);
                var other = command.SquadMembers[0];
                var owner = command.SquadMembers[1];
                other.GetComponent<Combatant>().ApplyOrder(Order.Stop, null, playerIssued: true);
                owner.GetComponent<Combatant>().ApplyOrder(Order.Stop, null, playerIssued: true);
                var origin = owner.transform.position;
                var primary = Spawn(100);
                var secondary = Spawn(104);
                var extra = Spawn(108);
                var initial = (primary.Health, secondary.Health, extra.Health);

                command.GetComponent<UnitSelection>().SelectSingle(owner, false);
                owner.Progression.AwardExperience(100000);
                Assert.That(command.InvestSkill(owner, GrowthSkill.W, 0), Is.EqualTo(InvestmentResult.Applied));
                for (int rank = 0; rank < 4; rank++)
                    Assert.That(command.InvestSkill(owner, GrowthSkill.Training, rank), Is.EqualTo(InvestmentResult.Applied));
                var input = command.GetComponent<RtsInputController>();
                input.PressSkill(GrowthSkill.W, false);
                Assert.That(input.SkillInputResult, Is.EqualTo(SkillResult.Applied));

                var results = new System.Collections.Generic.List<HealthEffectResult>();
                encounter.HealthEffectResolved += results.Add;
                var submitResult = typeof(Combatant).GetMethod("ApplyDamage", BindingFlags.Instance | BindingFlags.NonPublic);
                Assert.That(submitResult, Is.Not.Null);

                SubmitHealthLoss(other, 20);
                Assert.That(secondary.Health, Is.EqualTo(initial.Item2));
                Assert.That(results.Count, Is.EqualTo(1));

                results.Clear();
                SubmitHealthLoss(owner, 100);
                Assert.That(primary.Health, Is.EqualTo(initial.Item1 - 120));
                Assert.That(secondary.Health, Is.EqualTo(initial.Item2 - 80).Within(.001));
                Assert.That(extra.Health, Is.EqualTo(initial.Item3));
                Assert.That(results.Count, Is.EqualTo(2));
                Assert.That(results[0].IsCritical, Is.False);
                Assert.That(results[0].IsSecondary, Is.False);
                Assert.That(results[0].Classification.Source, Is.EqualTo(GameDamageSource.BasicAttack));
                Assert.That(results[0].SourceEntityId, Is.EqualTo(owner.UnitId));
                Assert.That(results[1].PrimaryEventId, Is.EqualTo(results[0].EventId));
                Assert.That(results[1].EffectId, Is.EqualTo(ClassSkills.ResonanceId));

                // Submit adjudicated RPG health changes without simulating any action that caused them.
                void SubmitHealthLoss(SquadUnit source, double amount) =>
                    submitResult.Invoke(primary, new object[] { new DamageResult(true, false, amount, 0, amount),
                        true, source, MatchDamageOrigin.Actor, default(GameDamageClassification), false, true });

                Combatant Spawn(float offset)
                {
                    Assert.That(MapRoute.TryGround(MapRoute.Flat(origin + Vector3.forward * offset), out var ground), Is.True);
                    var creature = encounter.SpawnMonster(ground, "infected-standard");
                    Assert.That(creature, Is.Not.Null);
                    creature.SetOrder(Order.Stop);
                    return creature;
                }
            }
            finally
            {
                UnitCommand.SelectMap01RosterTest(false);
                UnitCommand.Map01RosterTestDirectoryOverride = null;
                if (Directory.Exists(folder)) Directory.Delete(folder, true);
            }
        }

        [UnityTest]
        public IEnumerator Map01ResonanceUsesExplicitStatusResultsAndNeverRevisitsAnId()
        {
            string folder = Path.Combine(Path.GetTempPath(), "TaskForce-Map01Resonance-" + Guid.NewGuid().ToString("N"));
            UnitCommand.SelectMap01RosterTest(false);
            UnitCommand.Map01RosterTestDirectoryOverride = folder;
            try
            {
                yield return SceneManager.LoadSceneAsync("Map01");
                yield return null;
                ClickRosterTestButton("Toggle Map01 roster test");
                yield return null;
                yield return null;
                var command = UnityEngine.Object.FindFirstObjectByType<UnitCommand>();
                GameObject.Find("Team Name").GetComponent<InputField>().text = "Resonance";
                ClickRosterTestButton("Map01 Test Add rifleman");
                ClickRosterTestButton("Map01 Test Add advanced-weapons-specialist");
                ClickRosterTestButton("Leader 1");
                ClickRosterTestButton("Start combat");
                yield return null;
                yield return null;

                var encounter = command.ActiveEncounter;
                Assert.That(encounter.IsProductionSurvival && encounter.IsolatedRoleRoster, Is.True);
                var member = command.SquadMembers[1];
                var actor = member.GetComponent<Combatant>();
                var input = command.GetComponent<RtsInputController>();
                command.GetComponent<UnitSelection>().SelectSingle(member, false);
                member.Progression.AwardExperience(100000);
                Assert.That(command.InvestSkill(member, GrowthSkill.W, 0), Is.EqualTo(InvestmentResult.Applied));
                for (int rank = 0; rank < 3; rank++)
                    Assert.That(command.InvestSkill(member, GrowthSkill.Training, rank), Is.EqualTo(InvestmentResult.Applied));
                var skill = command.ActiveDefinition(GrowthSkill.W);
                Assert.That(skill.Id, Is.EqualTo(ClassSkills.ResonanceId));
                var origin = member.transform.position;
                var creatures = new[] { Spawn(100), Spawn(104), Spawn(108), Spawn(112), Spawn(118) };
                var ids = creatures.Select(creature => creature.WorldEntityId).ToArray();
                var health = creatures.Select(creature => creature.CurrentHealth).ToArray();

                creatures[0].ReceiveDirectHealthDamage(100, origin: MatchDamageOrigin.Status, statusSource: actor);
                AssertHealth(100, 0, 0, 0, 0);
                double mp = actor.Energy;
                input.PressSkill(GrowthSkill.W, false);
                Assert.That(input.SkillInputResult, Is.EqualTo(SkillResult.Applied));
                Assert.That(actor.ResonanceEnabled, Is.True);
                Assert.That(actor.Energy, Is.EqualTo(mp));
                creatures[0].ReceiveDirectHealthDamage(100, origin: MatchDamageOrigin.Status);
                AssertHealth(200, 0, 0, 0, 0);
                creatures[0].ReceiveDirectHealthDamage(100, origin: MatchDamageOrigin.Status, statusSource: actor);
                AssertHealth(300, 70, 0, 0, 0);

                actor.AdvanceClassSkills(Time.timeAsDouble, 2);
                Assert.That(actor.Energy, Is.EqualTo(mp - 2));
                Assert.That(command.InvestSkill(member, GrowthSkill.Training, 3), Is.EqualTo(InvestmentResult.Applied));
                for (int rank = 1; rank < 4; rank++)
                    Assert.That(command.InvestSkill(member, GrowthSkill.W, rank), Is.EqualTo(InvestmentResult.Applied));
                creatures[0].ReceiveDirectHealthDamage(100, origin: MatchDamageOrigin.Status, statusSource: actor);
                AssertHealth(400, 150, 80, 80, 0);
                Assert.That(actor.Energy, Is.EqualTo(mp - 2));
                Assert.That(member.SkillOrders.Read(skill, Time.timeAsDouble).Seconds, Is.Zero);
                yield return new WaitForSecondsRealtime(.15f);
                var hover = new UnityEngine.EventSystems.PointerEventData(UnityEngine.EventSystems.EventSystem.current);
                GameObject.Find("Skill W").GetComponent<UnityEngine.EventSystems.EventTrigger>().OnPointerEnter(hover);
                yield return new WaitForSecondsRealtime(.15f);
                Assert.That(GameObject.Find("Training Tooltip").GetComponent<Text>().text,
                    Does.Contain(UiText.Get("SkillResonanceTooltip", "ON", 4, 5, 80, 1)));
                double savedMp = actor.Energy;

                ClickRosterTestButton("Pause Match");
                ClickRosterTestButton("Save and End Match Session");
                ClickRosterTestButton("Confirm Match Save");
                yield return null;
                yield return null;
                command = UnityEngine.Object.FindFirstObjectByType<UnitCommand>();
                ClickRosterTestButton("Match Save Browser");
                if (GameObject.Find("Open Manual Saves").GetComponent<Button>().interactable)
                    ClickRosterTestButton("Open Manual Saves");
                ClickRosterTestButton("Continue Slot 0");
                yield return null;
                yield return null;

                encounter = command.ActiveEncounter;
                member = command.SquadMembers[1];
                actor = member.GetComponent<Combatant>();
                input = command.GetComponent<RtsInputController>();
                command.GetComponent<UnitSelection>().SelectSingle(member, false);
                creatures = ids.Select(id => encounter.Actors.Single(creature => creature.WorldEntityId == id)).ToArray();
                AssertHealth(400, 150, 80, 80, 0);
                Assert.That(actor.ResonanceEnabled, Is.True);
                Assert.That(actor.ResonanceFraction, Is.EqualTo(.8));
                Assert.That(actor.Energy, Is.EqualTo(savedMp).Within(.5));
                input.PressSkill(GrowthSkill.W, false);
                Assert.That(input.SkillInputResult, Is.EqualTo(SkillResult.Applied));
                Assert.That(actor.ResonanceEnabled, Is.False);
                creatures[0].ReceiveDirectHealthDamage(100, origin: MatchDamageOrigin.Status, statusSource: actor);
                AssertHealth(500, 150, 80, 80, 0);
                input.PressSkill(GrowthSkill.W, false);
                Assert.That(input.SkillInputResult, Is.EqualTo(SkillResult.Applied));
                Assert.That(actor.TrySpendEnergy(actor.Energy - .5), Is.True);
                actor.AdvanceClassSkills(Time.timeAsDouble, 1);
                Assert.That(actor.Energy, Is.Zero);
                Assert.That(actor.ResonanceEnabled, Is.False);
                input.PressSkill(GrowthSkill.W, false);
                Assert.That(input.SkillInputResult, Is.EqualTo(SkillResult.Energy));

                Combatant Spawn(float offset)
                {
                    Assert.That(MapRoute.TryGround(MapRoute.Flat(origin + Vector3.right * offset), out var ground), Is.True);
                    var creature = encounter.SpawnMonster(ground, "experiment-giant");
                    Assert.That(creature, Is.Not.Null);
                    creature.SetOrder(Order.Stop);
                    Assert.That(encounter.SameSupportFloor(origin, creature.transform.position), Is.True);
                    return creature;
                }

                void AssertHealth(params double[] losses)
                {
                    for (int i = 0; i < creatures.Length; i++)
                        Assert.That(creatures[i].CurrentHealth, Is.EqualTo(health[i] - losses[i]).Within(.001), $"Creature {i}");
                }
            }
            finally
            {
                UnitCommand.SelectMap01RosterTest(false);
                UnitCommand.Map01RosterTestDirectoryOverride = null;
                if (Directory.Exists(folder)) Directory.Delete(folder, true);
            }
        }

        [UnityTest]
        public IEnumerator Map01TimedSelfAndAllyRecoveryKeepsSeparateFrozenStatisticsAcrossContinue()
        {
            string folder = Path.Combine(Path.GetTempPath(), "TaskForce-RecoveryStatistics-" + Guid.NewGuid().ToString("N"));
            float scale = Time.timeScale;
            UnitCommand.SelectMap01RosterTest(false);
            UnitCommand.Map01RosterTestDirectoryOverride = folder;
            try
            {
                yield return SceneManager.LoadSceneAsync("Map01");
                yield return null;
                ClickRosterTestButton("Toggle Map01 roster test");
                yield return null;
                yield return null;
                var command = UnityEngine.Object.FindFirstObjectByType<UnitCommand>();
                Assert.That(command.Map01RosterTest, Is.True);
                GameObject.Find("Team Name").GetComponent<InputField>().text = "Recovery statistics";
                ClickRosterTestButton("Map01 Test Add medic");
                ClickRosterTestButton("Map01 Test Add bio-enhanced-operative");
                ClickRosterTestButton("Leader 1");
                ClickRosterTestButton("Start combat");
                yield return null;
                yield return null;

                var encounter = command.ActiveEncounter;
                var medic = command.SquadMembers[0];
                var bio = command.SquadMembers[1];
                var patient = bio.GetComponent<Combatant>();
                string medicId = medic.UnitId, bioId = bio.UnitId;
                int medicRow = medic.DeploymentMember.Id, bioRow = bio.DeploymentMember.Id;
                Assert.That(medic.Navigation.Agent.Warp(bio.transform.position), Is.True);
                patient.ReceiveDirectHealthDamage(180);
                Assert.That(patient.TryApplyInjury(Injury.Infection, Time.timeAsDouble), Is.True);
                var selection = command.GetComponent<UnitSelection>();
                selection.SelectSingle(medic, false);
                medic.Progression.AwardExperience(10000);
                Assert.That(command.InvestSkill(medic, GrowthSkill.W, 0), Is.EqualTo(InvestmentResult.Applied));
                var support = command.ActiveDefinition(GrowthSkill.W);
                Assert.That(support.Id, Is.EqualTo(ClassSkills.InfectionTreatmentId));
                Assert.That(command.UseSkill(medic, support, new SkillTarget(default, patient), false),
                    Is.EqualTo(SkillResult.Applied));
                Assert.That(patient.IsInfected, Is.False);

                selection.SelectSingle(bio, false);
                bio.Progression.AwardExperience(10000);
                Assert.That(command.InvestSkill(bio, GrowthSkill.W, 0), Is.EqualTo(InvestmentResult.Applied));
                Assert.That(command.UseSkill(bio, ClassSkills.BioRegeneration, default, false), Is.EqualTo(SkillResult.Applied));
                var initial = Snapshot();
                Assert.That(Row(initial, medicRow).allyConditions, Is.EqualTo(1));
                Assert.That(initial.team.receivedHp, Is.Zero);
                var amounts = new System.Collections.Generic.List<HealthEffectResult>();
                encounter.HealthEffectResolved += amounts.Add;
                double now = Time.timeAsDouble;
                double hp = patient.CurrentHealth;
                patient.Recover(.5f, now + .5);
                var beforeSave = Snapshot();
                AssertCredit(initial, beforeSave, hp);

                var field = typeof(Combatant).GetField("health", BindingFlags.Instance | BindingFlags.NonPublic);
                double beforeCap = patient.CurrentHealth;
                field.SetValue(patient, (double)patient.Maximum);
                patient.Recover(.25f, now + .75);
                Assert.That(amounts.Count, Is.EqualTo(2));
                Assert.That(Snapshot().team.receivedHp, Is.EqualTo(beforeSave.team.receivedHp));
                field.SetValue(patient, beforeCap);

                ClickRosterTestButton("Pause Match");
                ClickRosterTestButton("Save and End Match Session");
                ClickRosterTestButton("Confirm Match Save");
                yield return null;
                yield return null;
                command = UnityEngine.Object.FindFirstObjectByType<UnitCommand>();
                ClickRosterTestButton("Match Save Browser");
                if (GameObject.Find("Open Manual Saves").GetComponent<Button>().interactable)
                    ClickRosterTestButton("Open Manual Saves");
                ClickRosterTestButton("Continue Slot 0");

                encounter = command.ActiveEncounter;
                Assert.That(encounter, Is.Not.Null);
                Assert.That(command.SquadMembers.Select(unit => unit.UnitId), Is.EqualTo(new[] { medicId, bioId }));
                patient = command.SquadMembers[1].GetComponent<Combatant>();
                var restored = Snapshot();
                Assert.That(restored.team.receivedHp, Is.EqualTo(beforeSave.team.receivedHp).Within(.001));
                Assert.That(Row(restored, medicRow).allyConditions, Is.EqualTo(1));
                amounts.Clear();
                encounter.HealthEffectResolved += amounts.Add;
                hp = patient.CurrentHealth;
                now = Time.timeAsDouble;
                patient.Recover(.25f, now + .25);
                var afterResume = Snapshot();
                AssertCredit(restored, afterResume, hp);

                encounter.Evacuation.Advance(3300 - encounter.StatisticsTime);
                encounter.ResolveMapEvacuation();
                Assert.That(encounter.MatchEnded, Is.True);
                string frozen = encounter.CompletedSurvival.detailedStatistics;
                encounter.PublishHealthEffectResult(medicId, bioId, ClassSkills.InfectionTreatmentId,
                    new GameDamageClassification(GameDamageType.None, GameDamageSource.Skill), 1);
                Assert.That(encounter.Statistics.Capture(encounter.StatisticsTime), Is.EqualTo(frozen));
                Assert.That(MatchStatistics.Read(frozen).team.receivedHp, Is.EqualTo(afterResume.team.receivedHp));
                yield return null;
                ClickRosterTestButton("Open Result Statistics");
                ClickRosterTestButton("Statistics Next");
                ClickRosterTestButton("Toggle Statistics Details");
                var provider = Row(MatchStatistics.Read(frozen), medicRow);
                string hpLine = UiText.Get("StatisticsHp", Format(provider.selfHp), Format(provider.allyHp), Format(provider.receivedHp));
                Assert.That(GameObject.Find("Statistics Text").GetComponent<Text>().text, Does.Contain(hpLine));

                MatchStatisticsSnapshot Snapshot() => MatchStatistics.Read(encounter.Statistics.Capture(encounter.StatisticsTime));
                static MemberMatchStats Row(MatchStatisticsSnapshot snapshot, int id) => snapshot.members.Single(row => row.id == id);
                static string Format(double value) => value.ToString("0.##", System.Globalization.CultureInfo.InvariantCulture);
                void AssertCredit(MatchStatisticsSnapshot before, MatchStatisticsSnapshot after, double startingHp)
                {
                    var ally = amounts.Single(value => value.EffectId == ClassSkills.InfectionTreatmentId);
                    var self = amounts.Single(value => value.EffectId == ClassSkills.BioRegenerationId);
                    Assert.That((ally.SourceEntityId, ally.TargetEntityId), Is.EqualTo((medicId, bioId)));
                    Assert.That((self.SourceEntityId, self.TargetEntityId), Is.EqualTo((bioId, bioId)));
                    Assert.That(Row(after, medicRow).allyHp - Row(before, medicRow).allyHp, Is.EqualTo(ally.HealthDelta).Within(.001));
                    Assert.That(Row(after, bioRow).selfHp - Row(before, bioRow).selfHp, Is.EqualTo(self.HealthDelta).Within(.001));
                    Assert.That(after.team.receivedHp - before.team.receivedHp, Is.EqualTo(ally.HealthDelta + self.HealthDelta).Within(.001));
                    Assert.That(after.team.naturalHp - before.team.naturalHp + ally.HealthDelta + self.HealthDelta,
                        Is.EqualTo(patient.CurrentHealth - startingHp).Within(.001));
                }
            }
            finally
            {
                UnitCommand.SelectMap01RosterTest(false);
                UnitCommand.Map01RosterTestDirectoryOverride = null;
                Time.timeScale = scale;
                if (Directory.Exists(folder)) Directory.Delete(folder, true);
            }
        }

        [UnityTest]
        public IEnumerator Map01GiantSlayerTimedSkillResultsKeepCastBonusesAfterContinue()
        {
            string folder = Path.Combine(Path.GetTempPath(), "TaskForce-GiantSlayerSnapshots-" + Guid.NewGuid().ToString("N"));
            var trait = ApprovedCommonTraits.Find(CommonTrait.GiantSlayer);
            float originalPercent = trait.values[0];
            float scale = Time.timeScale;
            UnitCommand.SelectMap01RosterTest(false);
            UnitCommand.Map01RosterTestDirectoryOverride = folder;
            try
            {
                yield return SceneManager.LoadSceneAsync("Map01");
                yield return null;
                ClickRosterTestButton("Toggle Map01 roster test");
                yield return null;
                yield return null;
                var command = UnityEngine.Object.FindFirstObjectByType<UnitCommand>();
                GameObject.Find("Team Name").GetComponent<InputField>().text = "Giant Slayer snapshots";
                ClickRosterTestButton("Map01 Test Add pyro-specialist");
                ClickRosterTestButton("Map01 Test Add pyro-specialist");
                ClickRosterTestButton("Map01 Test Add advanced-weapons-specialist");
                ClickRosterTestButton("Map01 Test Add advanced-weapons-specialist");
                ClickRosterTestButton("Leader 1");
                Equip(2);
                Equip(3);
                ClickRosterTestButton("Start combat");
                yield return null;
                yield return null;

                var encounter = command.ActiveEncounter;
                var pyro = command.SquadMembers[1];
                var energy = command.SquadMembers[2];
                var control = command.SquadMembers[3];
                Vector3 origin = energy.transform.position;
                Assert.That(control.Navigation.Agent.Warp(origin), Is.True);
                var target = Spawn(origin + Vector3.right * 25);
                var results = new System.Collections.Generic.List<HealthEffectResult>();
                encounter.HealthEffectResolved += results.Add;
                Learn(control, GrowthSkill.E);
                PointCast(control, ClassSkills.Overcharge, Ground(origin + Vector3.right * 45));
                Learn(energy, GrowthSkill.E, GrowthSkill.R);
                PointCast(energy, ClassSkills.Overcharge, Ground(origin + Vector3.right * 45));
                Assert.That(results.Select(result => result.HealthDelta), Is.EqualTo(new[] { -1000d, -1100d }));
                Assert.That(results.Select(result => result.SourceEntityId), Is.EqualTo(new[] { control.UnitId, energy.UnitId }));
                PointCast(energy, ClassSkills.PlasmaStorm, target.transform.position);

                Vector3 fireOrigin = Ground(origin + Vector3.back * 65);
                Assert.That(pyro.Navigation.Agent.Warp(fireOrigin), Is.True);
                pyro.transform.rotation = Quaternion.LookRotation(Vector3.back);
                var fireTarget = Spawn(fireOrigin + Vector3.back * 18);
                Learn(pyro, GrowthSkill.Q, GrowthSkill.R);
                var input = command.GetComponent<RtsInputController>();
                Assert.That(pyro.GetComponent<Combatant>().TypedSkillHpBonus(Encounter.PyroFireStatus), Is.EqualTo(.1));
                input.PressSkill(GrowthSkill.R, false);
                Assert.That(input.SkillInputResult, Is.EqualTo(SkillResult.Applied));
                Assert.That(results.Last().EffectId, Is.EqualTo(ClassSkills.PyroReleaseId));
                Assert.That(results.Last().HealthDelta, Is.EqualTo(-1200).Within(.001));
                string energyId = energy.UnitId, fireId = pyro.UnitId;
                Guid targetId = target.WorldEntityId, fireTargetId = fireTarget.WorldEntityId;
                double targetHp = target.CurrentHealth, fireHp = fireTarget.CurrentHealth;

                ClickRosterTestButton("Pause Match");
                ClickRosterTestButton("Save and End Match Session");
                ClickRosterTestButton("Confirm Match Save");
                yield return null;
                yield return null;
                trait.values[0] = 35;
                command = UnityEngine.Object.FindFirstObjectByType<UnitCommand>();
                ClickRosterTestButton("Match Save Browser");
                if (GameObject.Find("Open Manual Saves").GetComponent<Button>().interactable)
                    ClickRosterTestButton("Open Manual Saves");
                ClickRosterTestButton("Continue Slot 0");

                encounter = command.ActiveEncounter;
                Assert.That(encounter, Is.Not.Null);
                Assert.That(command.SquadMembers[2].GetComponent<Combatant>().GiantSlayerTuning().fraction, Is.EqualTo(.35));
                target = encounter.Actors.Single(actor => actor.WorldEntityId == targetId);
                fireTarget = encounter.Actors.Single(actor => actor.WorldEntityId == fireTargetId);
                Assert.That(target.CurrentHealth, Is.EqualTo(targetHp).Within(.001));
                Assert.That(fireTarget.CurrentHealth, Is.EqualTo(fireHp).Within(.001));
                Assert.That(encounter.ReadPyroBurn(fireTarget, Time.timeAsDouble).PerSecond, Is.EqualTo(216).Within(.001));
                Assert.That(encounter.CaptureCheckpoint(out var resumed, isolatedRoster: true), Is.EqualTo(CheckpointStatus.Ok));

                results.Clear();
                encounter.HealthEffectResolved += results.Add;
                double now = Time.timeAsDouble;
                encounter.AdvanceTimedCreatureAreas(now + resumed.entities.infiltrationFields.Single().nextTick + .01);
                encounter.AdvancePyroBurns(now + resumed.entities.pyroBurns.Single().nextTick + .01);
                Assert.That(results.Select(result => (result.EffectId, result.SourceEntityId)),
                    Is.EqualTo(new[] { (ClassSkills.PlasmaStormId, energyId), (ClassSkills.PyroBurnTrainingId, fireId) }));
                Assert.That(results[0].HealthDelta, Is.EqualTo(-2200).Within(.001));
                Assert.That(results[1].HealthDelta, Is.EqualTo(-216).Within(.001));
                Assert.That(target.CurrentHealth, Is.EqualTo(targetHp - 2200).Within(.001));
                Assert.That(fireTarget.CurrentHealth, Is.EqualTo(fireHp - 216).Within(.001));

                void Learn(SquadUnit unit, params GrowthSkill[] slots)
                {
                    command.GetComponent<UnitSelection>().SelectSingle(unit, false);
                    unit.Progression.AwardExperience(10000);
                    foreach (var slot in slots)
                        Assert.That(command.InvestSkill(unit, slot, 0), Is.EqualTo(InvestmentResult.Applied));
                }

                void PointCast(SquadUnit unit, SkillDefinition skill, Vector3 point) =>
                    Assert.That(command.UseSkill(unit, skill, new SkillTarget(point), false), Is.EqualTo(SkillResult.Applied));

                Combatant Spawn(Vector3 point)
                {
                    var creature = encounter.SpawnMonster(Ground(point), Map01MonsterDesignCatalog.TitanId);
                    Assert.That(creature, Is.Not.Null);
                    creature.SetOrder(Order.Stop);
                    return creature;
                }

                static Vector3 Ground(Vector3 desired)
                {
                    Assert.That(MapRoute.TryGround(MapRoute.Flat(desired), out var ground), Is.True);
                    return ground;
                }

                static void Equip(int member)
                {
                    ClickRosterTestButton("Formation Traits " + member);
                    const string name = "Test trait giant-slayer";
                    for (int page = 0; page < 8 && GameObject.Find(name) == null; page++)
                        ClickRosterTestButton("Next test traits");
                    ClickRosterTestButton(name);
                    ClickRosterTestButton("Close Traits");
                }
            }
            finally
            {
                trait.values[0] = originalPercent;
                UnitCommand.SelectMap01RosterTest(false);
                UnitCommand.Map01RosterTestDirectoryOverride = null;
                Time.timeScale = scale;
                if (Directory.Exists(folder)) Directory.Delete(folder, true);
            }
        }

        [UnityTest]
        public IEnumerator Map01GiantSlayerOnlyIncreasesHighGradeSkillResultsAndResumesEquipped()
        {
            string folder = Path.Combine(Path.GetTempPath(), "TaskForce-GiantSlayer-" + Guid.NewGuid().ToString("N"));
            UnitCommand.SelectMap01RosterTest(false);
            UnitCommand.Map01RosterTestDirectoryOverride = folder;
            try
            {
                yield return SceneManager.LoadSceneAsync("Map01");
                yield return null;
                ClickRosterTestButton("Toggle Map01 roster test");
                yield return null;
                yield return null;
                var command = UnityEngine.Object.FindFirstObjectByType<UnitCommand>();
                GameObject.Find("Team Name").GetComponent<InputField>().text = "Giant slayer";
                ClickRosterTestButton("Map01 Test Add infiltration-specialist");
                ClickRosterTestButton("Map01 Test Add bio-enhanced-operative");
                ClickRosterTestButton("Leader 1");
                Equip(1, checkRemoval: true);
                Equip(2, checkRemoval: false);
                Assert.That(CommonTraits.Find(CommonTrait.GiantSlayer).RuntimeAvailable, Is.False);
                ClickRosterTestButton("Start combat");
                yield return null;
                yield return null;

                var encounter = command.ActiveEncounter;
                var infiltrator = command.SquadMembers[0];
                var bio = command.SquadMembers[1];
                var selection = command.GetComponent<UnitSelection>();
                selection.SelectSingle(infiltrator, false);
                infiltrator.Progression.AwardExperience(10000);
                Assert.That(command.InvestSkill(infiltrator, GrowthSkill.W, 0), Is.EqualTo(InvestmentResult.Applied));
                var phase = command.ActiveDefinition(GrowthSkill.W);
                Assert.That(phase.Id, Is.EqualTo(ClassSkills.InfiltrationPhaseId));
                Assert.That(MapRoute.TryGround(MapRoute.Flat(infiltrator.transform.position + Vector3.back * 40),
                    out var center), Is.True);

                Combatant low = Spawn(center + Vector3.left * 8, "infected-armored");
                Combatant high = Spawn(center, "experiment-giant");
                Combatant boss = Spawn(center + Vector3.right * 8, Map01MonsterDesignCatalog.TitanId);
                Assert.That(new[] { low.MonsterGrade, high.MonsterGrade, boss.MonsterGrade }, Is.EqualTo(new[] { 2, 3, 4 }));
                var events = new System.Collections.Generic.List<HealthEffectResult>();
                encounter.HealthEffectResolved += events.Add;
                Assert.That(command.UseSkill(infiltrator, phase, new SkillTarget(center), false), Is.EqualTo(SkillResult.Applied));
                Assert.That(LossFor(low, phase.Id), Is.EqualTo(1000 * (1 - low.Monster.HealthLossReduction)).Within(.001));
                Assert.That(LossFor(high, phase.Id), Is.EqualTo(1100).Within(.001));
                Assert.That(LossFor(boss, phase.Id), Is.EqualTo(1100).Within(.001));

                selection.SelectSingle(bio, false);
                bio.Progression.AwardExperience(10000);
                Assert.That(command.InvestSkill(bio, GrowthSkill.R, 0), Is.EqualTo(InvestmentResult.Applied));
                var mutation = command.ActiveDefinition(GrowthSkill.R);
                command.GetComponent<RtsInputController>().PressSkill(GrowthSkill.R, false);
                Assert.That(LossFor(boss, mutation.Id), Is.EqualTo(2200).Within(.001));
                string bossId = boss.WorldEntityId.ToString("N");
                double bossHealth = boss.CurrentHealth;

                ClickRosterTestButton("Pause Match");
                ClickRosterTestButton("Save and End Match Session");
                ClickRosterTestButton("Confirm Match Save");
                yield return null;
                yield return null;
                command = UnityEngine.Object.FindFirstObjectByType<UnitCommand>();
                ClickRosterTestButton("Match Save Browser");
                if (GameObject.Find("Open Manual Saves").GetComponent<Button>().interactable)
                    ClickRosterTestButton("Open Manual Saves");
                ClickRosterTestButton("Continue Slot 0");
                yield return null;
                yield return null;

                encounter = command.ActiveEncounter;
                Assert.That(encounter.Actors.Single(actor => actor.WorldEntityId.ToString("N") == bossId).CurrentHealth,
                    Is.EqualTo(bossHealth).Within(.001));
                bio = command.SquadMembers[1];
                Assert.That(bio.DeploymentMember.TraitAt(0), Is.EqualTo(CommonTrait.GiantSlayer));
                command.GetComponent<UnitSelection>().SelectSingle(bio, false);
                yield return new WaitForSecondsRealtime(.15f);
                GameObject.Find("Skill R").GetComponent<UnityEngine.EventSystems.EventTrigger>().OnPointerEnter(null);
                yield return new WaitForSecondsRealtime(.15f);
                Assert.That(GameObject.Find("Training Tooltip").GetComponent<Text>().text,
                    Does.Contain(ApprovedCommonTraits.Find(CommonTrait.GiantSlayer).Details(UiText.IsKorean)));

                double LossFor(Combatant creature, string effectId) => -events.First(value =>
                    value.TargetEntityId == creature.WorldEntityId.ToString("N") && value.EffectId == effectId).HealthDelta;

                Combatant Spawn(Vector3 desired, string id)
                {
                    Assert.That(MapRoute.TryGround(MapRoute.Flat(desired), out var point), Is.True);
                    var creature = encounter.SpawnMonster(point, id);
                    Assert.That(creature, Is.Not.Null, id);
                    creature.SetOrder(Order.Stop);
                    return creature;
                }
            }
            finally
            {
                UnitCommand.SelectMap01RosterTest(false);
                UnitCommand.Map01RosterTestDirectoryOverride = null;
                if (Directory.Exists(folder)) Directory.Delete(folder, true);
            }

            static void Equip(int member, bool checkRemoval)
            {
                ClickRosterTestButton("Formation Traits " + member);
                const string name = "Test trait giant-slayer";
                for (int page = 0; page < 8 && GameObject.Find(name) == null; page++)
                    ClickRosterTestButton("Next test traits");
                ClickRosterTestButton(name);
                if (checkRemoval)
                {
                    ClickRosterTestButton("Test trait slot 1");
                    ClickRosterTestButton("Clear test trait slot");
                    Assert.That(GameObject.Find(name).GetComponent<Button>().interactable, Is.True);
                    ClickRosterTestButton(name);
                }
                ClickRosterTestButton("Close Traits");
            }
        }

        [UnityTest]
        public IEnumerator Map01DamageBadgesMatchRpgResultAndCompactInventoryHover()
        {
            string folder = Path.Combine(Path.GetTempPath(), "TaskForce-DamageBadges-" + Guid.NewGuid().ToString("N"));
            string language = UiText.IsKorean ? UiText.KoreanCode : UiText.EnglishCode;
            UnitCommand.SelectMap01RosterTest(false);
            UnitCommand.Map01RosterTestDirectoryOverride = folder;
            try
            {
                yield return SceneManager.LoadSceneAsync("Map01");
                yield return null;
                ClickRosterTestButton("Toggle Map01 roster test");
                yield return null;
                yield return null;
                var command = UnityEngine.Object.FindFirstObjectByType<UnitCommand>();
                Assert.That(command.Map01RosterTest, Is.True);
                GameObject.Find("Team Name").GetComponent<InputField>().text = "Damage types";
                ClickRosterTestButton("Map01 Test Add bio-enhanced-operative");
                ClickRosterTestButton("Leader 1");
                ClickRosterTestButton("Start combat");
                yield return null;
                yield return null;
                UiText.SetLanguage(UiText.KoreanCode, persist: false);

                var member = command.SquadMembers.Single();
                var input = command.GetComponent<RtsInputController>();
                command.GetComponent<UnitSelection>().SelectSingle(member, false);
                member.Progression.AwardExperience(10000);
                Assert.That(command.InvestSkill(member, GrowthSkill.R, 0), Is.EqualTo(InvestmentResult.Applied));
                var skill = command.ActiveDefinition(GrowthSkill.R);
                Assert.That(skill.DamageClassification.Type, Is.EqualTo(GameDamageType.Physical));
                Assert.That(ClassSkills.Overcharge.DamageClassification.Type, Is.EqualTo(GameDamageType.Energy));
                Assert.That(input.InventoryShown, Is.False);
                var item = InventoryCatalog.FindPickup(EquipmentContent.GrenadeId);
                Assert.That(item?.DamageClassification.Type, Is.EqualTo(GameDamageType.Explosive));
                Assert.That(member.Inventory.TryStore(new ItemInstance(item)), Is.True);
                int slot = Enumerable.Range(0, UnitInventory.GeneralSlots)
                    .Single(index => member.Inventory.At(index)?.Definition.Id == item.Id);
                yield return new WaitForSecondsRealtime(.15f);

                var skillSlot = GameObject.Find("Skill R");
                Badge(skillSlot, GameDamageType.Physical);
                Badge(GameObject.Find("Skill W"), GameDamageType.None);
                Hover(skillSlot).OnPointerEnter(null);
                yield return new WaitForSecondsRealtime(.15f);
                Assert.That(GameObject.Find("Training Tooltip").GetComponent<Text>().text,
                    Does.Contain("\ud53c\ud574 \uc720\ud615: \uc77c\ubc18"));
                Hover(skillSlot).OnPointerExit(null);

                var itemSlot = GameObject.Find($"Inventory F{slot + 1}");
                Badge(itemSlot, GameDamageType.Explosive);
                Hover(itemSlot).OnPointerEnter(null);
                Assert.That(GameObject.Find("Inventory Damage Tooltip").GetComponent<Text>().text,
                    Does.Contain("\ud53c\ud574 \uc720\ud615: \ud3ed\ubc1c"));
                Hover(itemSlot).OnPointerExit(null);
                Assert.That(GameObject.Find("Inventory Damage Tooltip"), Is.Null);
                Assert.That(input.InventoryShown, Is.False);

                var encounter = command.ActiveEncounter;
                Assert.That(MapRoute.TryGround(MapRoute.Flat(member.transform.position + Vector3.back * 35),
                    out var point), Is.True);
                var monster = encounter.SpawnMonster(point, "infected-standard");
                Assert.That(monster, Is.Not.Null);
                monster.SetOrder(Order.Stop);
                HealthEffectResult result = default;
                encounter.HealthEffectResolved += value => result = value;
                input.PressSkill(GrowthSkill.R, false);
                Assert.That(input.SkillInputResult, Is.EqualTo(SkillResult.Applied));
                Assert.That(result.EventId, Is.Not.EqualTo(Guid.Empty));
                Assert.That(result.EffectId, Is.EqualTo(skill.Id));
                Assert.That(result.Classification, Is.EqualTo(skill.DamageClassification));
                Assert.That(result.TargetEntityId, Is.EqualTo(monster.WorldEntityId.ToString("N")));
            }
            finally
            {
                UnitCommand.SelectMap01RosterTest(false);
                UnitCommand.Map01RosterTestDirectoryOverride = null;
                UiText.SetLanguage(language, persist: false);
                if (Directory.Exists(folder)) Directory.Delete(folder, true);
            }

            static UnityEngine.EventSystems.EventTrigger Hover(GameObject slot) =>
                slot.GetComponent<UnityEngine.EventSystems.EventTrigger>();

            static void Badge(GameObject slot, GameDamageType type)
            {
                var badge = slot.transform.Find("Damage Type Badge").GetComponent<Text>();
                Assert.That(badge.gameObject.activeInHierarchy, Is.EqualTo(type != GameDamageType.None));
                Assert.That(badge.text, Is.EqualTo(UiText.DamageGlyph(type) ?? ""));
            }
        }

        [UnityTest]
        public IEnumerator Map01HealthEffectResultsReportResolvedChangesFromTwoRpgSkills()
        {
            string folder = Path.Combine(Path.GetTempPath(), "TaskForce-HealthEffectResults-" + Guid.NewGuid().ToString("N"));
            float scale = Time.timeScale;
            UnitCommand.SelectMap01RosterTest(false);
            UnitCommand.Map01RosterTestDirectoryOverride = folder;
            try
            {
                yield return SceneManager.LoadSceneAsync("Map01");
                yield return null;
                ClickRosterTestButton("Toggle Map01 roster test");
                yield return null;
                yield return null;
                var command = UnityEngine.Object.FindFirstObjectByType<UnitCommand>();
                Assert.That(command.Map01RosterTest, Is.True);
                GameObject.Find("Team Name").GetComponent<InputField>().text = "HP results";
                ClickRosterTestButton("Map01 Test Add bio-enhanced-operative");
                ClickRosterTestButton("Leader 1");
                ClickRosterTestButton("Start combat");
                yield return null;
                yield return null;

                var encounter = command.ActiveEncounter;
                var member = command.SquadMembers.Single();
                string caster = member.UnitId;
                var actor = member.GetComponent<Combatant>();
                var input = command.GetComponent<RtsInputController>();
                command.GetComponent<UnitSelection>().SelectSingle(member, false);
                member.Progression.AwardExperience(10000);
                Assert.That(command.InvestSkill(member, GrowthSkill.W, 0), Is.EqualTo(InvestmentResult.Applied));
                Assert.That(command.InvestSkill(member, GrowthSkill.R, 0), Is.EqualTo(InvestmentResult.Applied));

                var results = new System.Collections.Generic.List<HealthEffectResult>();
                encounter.HealthEffectResolved += results.Add;
                int hudChanges = 0;
                actor.HealthChanged += () => hudChanges++;
                input.PressSkill(GrowthSkill.W, false);
                Assert.That(input.SkillInputResult, Is.EqualTo(SkillResult.NoBenefit));
                Assert.That(results, Is.Empty);

                var healthField = typeof(Combatant).GetField("health", BindingFlags.Instance | BindingFlags.NonPublic);
                healthField.SetValue(actor, 50d);
                double ordinaryRecovery = actor.RecoveryRate(GrowthAttribute.Health);
                input.PressSkill(GrowthSkill.W, false);
                Assert.That(input.SkillInputResult, Is.EqualTo(SkillResult.Applied));
                Assert.That(results, Is.Empty, "Starting a recovery window does not itself change HP.");
                double now = Time.timeAsDouble;
                double beforeRecovery = actor.CurrentHealth;
                actor.Recover(.5f, now + .5);
                actor.Recover(.5f, now + 1);
                Assert.That(results.Count, Is.EqualTo(2));
                Assert.That(results.All(value => value.SourceEntityId == caster && value.TargetEntityId == caster &&
                    value.EffectId == ClassSkills.BioRegenerationId && value.HealthDelta > 0 && !value.Blocked &&
                    value.Classification.Type == GameDamageType.None &&
                    value.Classification.Application == GameDamageApplication.Sustained), Is.True);
                Assert.That(results.Sum(value => value.HealthDelta),
                    Is.EqualTo(actor.CurrentHealth - beforeRecovery - ordinaryRecovery).Within(.001));
                Assert.That(hudChanges, Is.Positive);

                input.PressSkill(GrowthSkill.R, false);
                Assert.That(input.SkillInputResult, Is.EqualTo(SkillResult.NoBenefit));
                Assert.That(results.Count, Is.EqualTo(2));
                Assert.That(MapRoute.TryGround(MapRoute.Flat(member.transform.position + Vector3.right * 68),
                    out var ground), Is.True);
                var monster = encounter.SpawnMonster(ground, Map01MonsterDesignCatalog.TitanId);
                Assert.That(monster, Is.Not.Null);
                monster.SetOrder(Order.Stop);
                double beforeLoss = monster.CurrentHealth;
                string target = monster.WorldEntityId.ToString("N");
                input.PressSkill(GrowthSkill.R, false);
                Assert.That(input.SkillInputResult, Is.EqualTo(SkillResult.Applied));
                var losses = results.Skip(2).ToArray();
                Assert.That(losses.Length, Is.GreaterThan(1));
                Assert.That(losses.All(value => value.SourceEntityId == caster && value.TargetEntityId == target &&
                    value.EffectId == ClassSkills.MutationFrenzyId && value.HealthDelta < 0 && !value.Blocked &&
                    value.Classification.Type == GameDamageType.Physical &&
                    value.Classification.Shape == GameDamageShape.Area), Is.True);
                Assert.That(losses.Sum(value => value.HealthDelta), Is.EqualTo(monster.CurrentHealth - beforeLoss));
                Assert.That(results.All(value => value.EventId != Guid.Empty && !value.IsSecondary &&
                    !value.PrimaryEventId.HasValue && value.Classification.Source == GameDamageSource.Skill), Is.True);
                var seen = results.Select(value => value.EventId).ToHashSet();
                Assert.That(seen.Count, Is.EqualTo(results.Count));

                ClickRosterTestButton("Pause Match");
                ClickRosterTestButton("Save and End Match Session");
                ClickRosterTestButton("Confirm Match Save");
                yield return null;
                yield return null;
                command = UnityEngine.Object.FindFirstObjectByType<UnitCommand>();
                ClickRosterTestButton("Match Save Browser");
                if (GameObject.Find("Open Manual Saves").GetComponent<Button>().interactable)
                    ClickRosterTestButton("Open Manual Saves");
                ClickRosterTestButton("Continue Slot 0");

                encounter = command.ActiveEncounter;
                Assert.That(encounter, Is.Not.Null);
                member = command.SquadMembers.Single();
                Assert.That(member.UnitId, Is.EqualTo(caster));
                actor = member.GetComponent<Combatant>();
                results.Clear();
                encounter.HealthEffectResolved += results.Add;
                now = Time.timeAsDouble;
                actor.Recover(.25f, now + .25);
                Assert.That(results.Count, Is.EqualTo(1));
                Assert.That(seen.Contains(results[0].EventId), Is.False);
                Assert.That(results[0].EffectId, Is.EqualTo(ClassSkills.BioRegenerationId));

                healthField.SetValue(actor, (double)actor.Maximum);
                actor.Recover(.25f, now + .5);
                Assert.That(results.Count, Is.EqualTo(1), "Recovery at the cap has no HP result.");
            }
            finally
            {
                UnitCommand.SelectMap01RosterTest(false);
                UnitCommand.Map01RosterTestDirectoryOverride = null;
                Time.timeScale = scale;
                if (Directory.Exists(folder)) Directory.Delete(folder, true);
            }
        }

        [UnityTest]
        public IEnumerator Map01MutationFrenzyRepeatsOnlyLivingRecipients()
        {
            string folder = Path.Combine(Path.GetTempPath(), "TaskForce-Map01MutationFrenzy-" + Guid.NewGuid().ToString("N"));
            UnitCommand.SelectMap01RosterTest(false);
            UnitCommand.Map01RosterTestDirectoryOverride = folder;
            try
            {
                yield return SceneManager.LoadSceneAsync("Map01");
                yield return null;
                ClickRosterTestButton("Toggle Map01 roster test");
                yield return null;
                yield return null;
                var command = UnityEngine.Object.FindFirstObjectByType<UnitCommand>();
                GameObject.Find("Team Name").GetComponent<InputField>().text = "Mutation frenzy";
                ClickRosterTestButton("Map01 Test Add rifleman");
                for (int i = 0; i < 4; i++) ClickRosterTestButton("Map01 Test Add bio-enhanced-operative");
                ClickRosterTestButton("Leader 1");
                ClickRosterTestButton("Start combat");
                yield return null;
                yield return null;

                var encounter = command.ActiveEncounter;
                Assert.That(encounter.IsProductionSurvival && encounter.IsolatedRoleRoster, Is.True);
                var member = command.SquadMembers[1];
                var actor = member.GetComponent<Combatant>();
                var input = command.GetComponent<RtsInputController>();
                command.GetComponent<UnitSelection>().SelectSingle(member, false);
                member.Progression.AwardExperience(100000);
                Assert.That(command.InvestSkill(member, GrowthSkill.R, 0), Is.EqualTo(InvestmentResult.Applied));
                var skill = command.ActiveDefinition(GrowthSkill.R);
                Assert.That(skill, Is.SameAs(ClassSkills.MutationFrenzy));
                int[] caps = { 5, 7, 9, 12 };
                for (int rank = 1; rank <= 4; rank++)
                {
                    Assert.That(skill.TryGetRank(rank, out var data), Is.True);
                    Assert.That((data.AreaRadius, data.AreaEventCount, data.AreaHealthLoss, data.Energy, data.Cooldown),
                        Is.EqualTo((100f, caps[rank - 1], 1000 + 1000 * rank, 100, 90d)));
                }
                Assert.That(skill.TryRank(member.Progression, out var learned), Is.True);
                for (int rank = 0; rank < 3; rank++)
                    Assert.That(command.InvestSkill(member, GrowthSkill.Training, rank), Is.EqualTo(InvestmentResult.Applied));
                Assert.That(member.SkillOrders.CooldownFor(skill, learned, Time.timeAsDouble), Is.EqualTo(90));
                Assert.That(command.InvestSkill(member, GrowthSkill.Training, 3), Is.EqualTo(InvestmentResult.Applied));
                yield return new WaitForSecondsRealtime(.15f);
                var hover = new UnityEngine.EventSystems.PointerEventData(UnityEngine.EventSystems.EventSystem.current);
                GameObject.Find("Skill R").GetComponent<UnityEngine.EventSystems.EventTrigger>().OnPointerEnter(hover);
                yield return new WaitForSecondsRealtime(.15f);
                Assert.That(GameObject.Find("Training Tooltip").GetComponent<Text>().text,
                    Does.Contain(UiText.Get("SkillMutationFrenzyTooltip", 100, 5, 2000, 100, 75)));

                Vector3 origin = member.transform.position;
                var oneCaster = command.SquadMembers[2];
                var twoCaster = command.SquadMembers[3];
                var skipCaster = command.SquadMembers[4];
                foreach (var caster in new[] { oneCaster, twoCaster, skipCaster })
                {
                    command.GetComponent<UnitSelection>().SelectSingle(caster, false);
                    caster.Progression.AwardExperience(100000);
                    Assert.That(command.InvestSkill(caster, GrowthSkill.R, 0), Is.EqualTo(InvestmentResult.Applied));
                }

                var oneActor = oneCaster.GetComponent<Combatant>();
                double oneMp = oneActor.Energy;
                command.GetComponent<UnitSelection>().SelectSingle(oneCaster, false);
                input.PressSkill(GrowthSkill.R, false);
                Assert.That(input.SkillInputResult, Is.EqualTo(SkillResult.NoBenefit));
                Assert.That(oneActor.Energy, Is.EqualTo(oneMp));
                Assert.That(oneCaster.SkillOrders.Read(skill, Time.timeAsDouble).Seconds, Is.Zero);

                var highFirst = SpawnGround(Vector3.right * 68, Map01MonsterDesignCatalog.TitanId);
                double initial = highFirst.CurrentHealth;
                CastOnce(oneCaster);
                Assert.That(highFirst.CurrentHealth, Is.EqualTo(initial - 5 * 2000));

                var highSecond = SpawnGround(Vector3.right * 81, Map01MonsterDesignCatalog.TitanId);
                double secondInitial = highSecond.CurrentHealth;
                CastOnce(twoCaster);
                Assert.That(highFirst.CurrentHealth, Is.EqualTo(initial - 8 * 2000));
                Assert.That(highSecond.CurrentHealth, Is.EqualTo(secondInitial - 2 * 2000));

                Assert.That(MapRoute.TryGround(MapRoute.Flat(origin + Vector3.right * 126), out var outsidePoint), Is.True);
                Assert.That(highSecond.GetComponent<UnityEngine.AI.NavMeshAgent>().Warp(outsidePoint), Is.True);
                var fragile = SpawnGround(Vector3.back * 28, "infected-armored");
                CastOnce(skipCaster);
                Assert.That(fragile == null || !fragile.Alive, Is.True);
                Assert.That(highFirst.CurrentHealth, Is.EqualTo(initial - 12 * 2000));
                Assert.That(highSecond.CurrentHealth, Is.EqualTo(secondInitial - 2 * 2000));

                command.GetComponent<UnitSelection>().SelectSingle(member, false);
                // Lower grades enter the encounter before the next grade-three creature.

                var first = SpawnGround(Vector3.back * 31, "infected-standard");
                var second = SpawnGround(Vector3.back * 39, "infected-standard");
                var third = SpawnGround(Vector3.back * 47, "infected-standard");
                var gradeTwo = SpawnGround(Vector3.right * 40, "infected-armored");
                var gradeThree = SpawnGround(Vector3.right * 52, Map01MonsterDesignCatalog.HunterId);
                var gradeFour = highFirst;
                var outside = highSecond;
                var creatures = new[] { first, second, third, gradeTwo, gradeThree, gradeFour, outside };
                Guid[] ids = creatures.Select(creature => creature.WorldEntityId).ToArray();
                Assert.That(ids.Distinct().Count(), Is.EqualTo(creatures.Length));
                Assert.That(creatures.Select(creature => creature.MonsterGrade), Is.EqualTo(new[] { 1, 1, 1, 2, 3, 4, 4 }));
                double[] expected = creatures.Select(creature => creature.CurrentHealth).ToArray();
                foreach (int index in new[] { 0, 1, 3, 4, 5 }) expected[index] = Math.Max(0, expected[index] - 2000);
                double mp = actor.Energy;
                input.PressSkill(GrowthSkill.R, false);
                Assert.That(input.SkillInputResult, Is.EqualTo(SkillResult.Applied));
                Assert.That(actor.Energy, Is.EqualTo(mp - 100));
                Assert.That(member.SkillOrders.Read(skill, Time.timeAsDouble).Seconds, Is.EqualTo(75).Within(.05));
                for (int i = 0; i < creatures.Length; i++)
                    Assert.That(creatures[i].CurrentHealth, Is.EqualTo(expected[i]), $"Creature {ids[i]} grade {creatures[i].MonsterGrade}");

                ClickRosterTestButton("Pause Match");
                ClickRosterTestButton("Save and End Match Session");
                ClickRosterTestButton("Confirm Match Save");
                yield return null;
                yield return null;
                command = UnityEngine.Object.FindFirstObjectByType<UnitCommand>();
                ClickRosterTestButton("Match Save Browser");
                if (GameObject.Find("Open Manual Saves").GetComponent<Button>().interactable)
                    ClickRosterTestButton("Open Manual Saves");
                ClickRosterTestButton("Continue Slot 0");
                yield return null;
                yield return null;

                encounter = command.ActiveEncounter;
                member = command.SquadMembers[1];
                Assert.That(member.Progression.SkillRank(GrowthSkill.Training), Is.EqualTo(4));
                Assert.That(member.GetComponent<Combatant>().Energy, Is.EqualTo(mp - 100).Within(.5));
                Assert.That(member.SkillOrders.Read(skill, Time.timeAsDouble).Seconds, Is.EqualTo(75).Within(.5));
                for (int i = 0; i < ids.Length; i++)
                {
                    var restored = encounter.Actors.SingleOrDefault(creature => creature.WorldEntityId == ids[i]);
                    if (expected[i] == 0) Assert.That(restored, Is.Null, ids[i].ToString());
                    else Assert.That(restored?.CurrentHealth, Is.EqualTo(expected[i]), ids[i].ToString());
                }

                void CastOnce(SquadUnit caster)
                {
                    command.GetComponent<UnitSelection>().SelectSingle(caster, false);
                    var castingActor = caster.GetComponent<Combatant>();
                    double energy = castingActor.Energy;
                    input.PressSkill(GrowthSkill.R, false);
                    Assert.That(input.SkillInputResult, Is.EqualTo(SkillResult.Applied));
                    Assert.That(castingActor.Energy, Is.EqualTo(energy - 100));
                    Assert.That(caster.SkillOrders.Read(skill, Time.timeAsDouble).Seconds, Is.EqualTo(90).Within(.05));
                    input.PressSkill(GrowthSkill.R, false);
                    Assert.That(input.SkillInputResult, Is.EqualTo(SkillResult.Cooldown));
                    Assert.That(castingActor.Energy, Is.EqualTo(energy - 100));
                }

                Combatant SpawnGround(Vector3 offset, string definition)
                {
                    Assert.That(MapRoute.TryGround(MapRoute.Flat(origin + offset), out var ground), Is.True);
                    var creature = encounter.SpawnMonster(ground, definition);
                    Assert.That(creature, Is.Not.Null);
                    creature.SetOrder(Order.Stop);
                    Assert.That(encounter.SameSupportFloor(origin, creature.transform.position), Is.True);
                    return creature;
                }
            }
            finally
            {
                UnitCommand.SelectMap01RosterTest(false);
                UnitCommand.Map01RosterTestDirectoryOverride = null;
                if (Directory.Exists(folder)) Directory.Delete(folder, true);
            }
        }

        [UnityTest]
        public IEnumerator Map01PyroMilitaryTrainingStatsAndLongerBurnResume()
        {
            string folder = Path.Combine(Path.GetTempPath(), "TaskForce-Map01PyroTraining-" + Guid.NewGuid().ToString("N"));
            UnitCommand.SelectMap01RosterTest(false);
            UnitCommand.Map01RosterTestDirectoryOverride = folder;
            try
            {
                yield return SceneManager.LoadSceneAsync("Map01");
                yield return null;
                ClickRosterTestButton("Toggle Map01 roster test");
                yield return null;
                yield return null;
                var command = UnityEngine.Object.FindFirstObjectByType<UnitCommand>();
                GameObject.Find("Team Name").GetComponent<InputField>().text = "Pyro military training";
                ClickRosterTestButton("Map01 Test Add rifleman");
                ClickRosterTestButton("Map01 Test Add pyro-specialist");
                ClickRosterTestButton("Leader 1");
                ClickRosterTestButton("Start combat");
                yield return null;
                yield return null;

                var encounter = command.ActiveEncounter;
                Assert.That(encounter.IsProductionSurvival && encounter.IsolatedRoleRoster, Is.True);
                var member = command.SquadMembers[1];
                var actor = member.GetComponent<Combatant>();
                var input = command.GetComponent<RtsInputController>();
                command.GetComponent<UnitSelection>().SelectSingle(member, false);
                member.Progression.AwardExperience(100000);
                Assert.That(command.InvestSkill(member, GrowthSkill.Q, 0), Is.EqualTo(InvestmentResult.Applied));
                Assert.That(command.InvestSkill(member, GrowthSkill.R, 0), Is.EqualTo(InvestmentResult.Applied));

                float initialStamina = member.Navigation.StaminaCapacity;
                float initialSpeed = actor.WalkSpeed;
                Assert.That(command.InvestSkill(member, GrowthSkill.Training, 1), Is.EqualTo(InvestmentResult.StaleRank));
                Assert.That(actor.PyroTrainingActionSpeedPoints, Is.Zero);
                Assert.That(command.InvestSkill(member, GrowthSkill.Training, 0), Is.EqualTo(InvestmentResult.Applied));
                Assert.That(command.InvestSkill(member, GrowthSkill.Training, 1), Is.EqualTo(InvestmentResult.Applied));
                Assert.That(actor.PyroTrainingActionSpeedPoints, Is.EqualTo(10));
                Assert.That(member.Navigation.StaminaCapacity, Is.EqualTo(initialStamina));
                Assert.That(actor.WalkSpeed, Is.EqualTo(initialSpeed).Within(.01f));
                Assert.That(command.InvestSkill(member, GrowthSkill.Training, 2), Is.EqualTo(InvestmentResult.Applied));
                Assert.That(member.Navigation.StaminaCapacity, Is.EqualTo(initialStamina + 20));
                Assert.That(actor.WalkSpeed, Is.EqualTo(initialSpeed + .1f * Map01Layout.MetersPerSecondPerStat).Within(.01f));

                yield return null;
                ClickRosterTestButton("Unit Details Button");
                yield return new WaitForSecondsRealtime(.15f);
                Assert.That(GameObject.Find("Support stat status").GetComponent<Text>().text,
                    Does.Contain(UiText.Get("PyroTrainingSpeedStatus", 10)));

                Vector3 origin = member.transform.position;
                member.transform.rotation = Quaternion.LookRotation(Vector3.right);
                Assert.That(MapRoute.TryGround(MapRoute.Flat(origin + Vector3.right * 19), out var ground), Is.True);
                var creature = encounter.SpawnMonster(ground, Map01MonsterDesignCatalog.TitanId);
                Assert.That(creature, Is.Not.Null);
                creature.SetOrder(Order.Stop);
                string id = creature.WorldEntityId.ToString("N");
                input.PressSkill(GrowthSkill.R, false);
                Assert.That(input.SkillInputResult, Is.EqualTo(SkillResult.Applied));
                Assert.That(encounter.CaptureCheckpoint(out var snapshot, isolatedRoster: true), Is.EqualTo(CheckpointStatus.Ok));
                var original = snapshot.entities.pyroBurns.Single(burn => burn.target == id);
                Assert.That((original.duration, original.stacks, original.perStack), Is.EqualTo((15d, 9, 20)));

                Assert.That(command.InvestSkill(member, GrowthSkill.Training, 3), Is.EqualTo(InvestmentResult.Applied));
                Assert.That(command.InvestSkill(member, GrowthSkill.Q, 1), Is.EqualTo(InvestmentResult.Applied));
                Assert.That(encounter.ReadPyroBurn(creature, Time.timeAsDouble).Remaining, Is.LessThanOrEqualTo(15));
                input.PressSkill(GrowthSkill.R, false);
                Assert.That(input.SkillInputResult, Is.EqualTo(SkillResult.Applied));
                Assert.That(encounter.CaptureCheckpoint(out snapshot, isolatedRoster: true), Is.EqualTo(CheckpointStatus.Ok));
                var extended = snapshot.entities.pyroBurns.Single(burn => burn.target == id);
                Assert.That((extended.duration, extended.stacks, extended.perStack), Is.EqualTo((20d, 9, 20)));
                Assert.That(extended.owner, Is.EqualTo(original.owner));
                Assert.That(extended.nextTick, Is.EqualTo(original.nextTick).Within(.05));
                Assert.That(ClassSkills.PyroBurnTraining.TryRank(member.Progression, out var learned), Is.True);
                Assert.That((learned.Duration, learned.AreaHealthLoss), Is.EqualTo((20d, 25)));

                ClickRosterTestButton("Pause Match");
                ClickRosterTestButton("Save and End Match Session");
                ClickRosterTestButton("Confirm Match Save");
                yield return null;
                yield return null;
                command = UnityEngine.Object.FindFirstObjectByType<UnitCommand>();
                ClickRosterTestButton("Match Save Browser");
                if (GameObject.Find("Open Manual Saves").GetComponent<Button>().interactable)
                    ClickRosterTestButton("Open Manual Saves");
                ClickRosterTestButton("Continue Slot 0");
                yield return null;
                yield return null;

                member = command.SquadMembers[1];
                actor = member.GetComponent<Combatant>();
                encounter = command.ActiveEncounter;
                creature = encounter.Actors.Single(target => target.WorldEntityId.ToString("N") == id);
                Assert.That(member.Progression.SkillRank(GrowthSkill.Training), Is.EqualTo(4));
                Assert.That(actor.PyroTrainingActionSpeedPoints, Is.EqualTo(10));
                Assert.That(member.Navigation.StaminaCapacity, Is.EqualTo(initialStamina + 20));
                Assert.That(actor.WalkSpeed, Is.EqualTo(initialSpeed + .1f * Map01Layout.MetersPerSecondPerStat).Within(.01f));
                Assert.That(encounter.CaptureCheckpoint(out snapshot, isolatedRoster: true), Is.EqualTo(CheckpointStatus.Ok));
                var resumed = snapshot.entities.pyroBurns.Single(burn => burn.target == id);
                Assert.That((resumed.owner, resumed.duration, resumed.stacks, resumed.perStack),
                    Is.EqualTo((extended.owner, 20d, 9, 20)));
                Assert.That(resumed.remaining, Is.EqualTo(extended.remaining).Within(.5));
                double now = Time.timeAsDouble;
                encounter.AdvancePyroBurns(now + 16);
                Assert.That(encounter.ReadPyroBurn(creature, now + 16).Stacks, Is.EqualTo(9));
                encounter.AdvancePyroBurns(now + resumed.remaining + .05);
                Assert.That(encounter.ReadPyroBurn(creature, now + resumed.remaining + .05).Stacks, Is.Zero);
            }
            finally
            {
                UnitCommand.SelectMap01RosterTest(false);
                UnitCommand.Map01RosterTestDirectoryOverride = null;
                if (Directory.Exists(folder)) Directory.Delete(folder, true);
            }
        }

        [UnityTest]
        public IEnumerator Map01PyroReleaseChargesAndBurnCadenceContinueAcrossSave()
        {
            string folder = Path.Combine(Path.GetTempPath(), "TaskForce-Map01PyroRelease-" + Guid.NewGuid().ToString("N"));
            UnitCommand.SelectMap01RosterTest(false);
            UnitCommand.Map01RosterTestDirectoryOverride = folder;
            try
            {
                yield return SceneManager.LoadSceneAsync("Map01");
                yield return null;
                ClickRosterTestButton("Toggle Map01 roster test");
                yield return null;
                yield return null;
                var command = UnityEngine.Object.FindFirstObjectByType<UnitCommand>();
                GameObject.Find("Team Name").GetComponent<InputField>().text = "Pyro release";
                ClickRosterTestButton("Map01 Test Add rifleman");
                ClickRosterTestButton("Map01 Test Add pyro-specialist");
                ClickRosterTestButton("Map01 Test Add pyro-specialist");
                ClickRosterTestButton("Leader 1");
                ClickRosterTestButton("Start combat");
                yield return null;
                yield return null;

                var encounter = command.ActiveEncounter;
                Assert.That(encounter.IsProductionSurvival && encounter.IsolatedRoleRoster, Is.True);
                var ally = command.SquadMembers[0];
                var first = command.SquadMembers[1];
                var second = command.SquadMembers[2];
                var actor = first.GetComponent<Combatant>();
                var input = command.GetComponent<RtsInputController>();
                foreach (var member in new[] { first, second })
                {
                    Select(member);
                    member.Progression.AwardExperience(100000);
                    Assert.That(command.InvestSkill(member, GrowthSkill.R, 0), Is.EqualTo(InvestmentResult.Applied));
                }
                Select(first);
                var skill = command.ActiveDefinition(GrowthSkill.R);
                Assert.That(skill, Is.SameAs(ClassSkills.PyroRelease));
                for (int rank = 1; rank <= 4; rank++)
                {
                    Assert.That(skill.TryGetRank(rank, out var data), Is.True);
                    Assert.That((data.Range, data.AreaAngle, data.AreaHealthLoss, data.Energy, data.Charges, data.Cooldown),
                        Is.EqualTo((30f, 60f, 500 + 500 * rank, 50 + 10 * rank, 2, 60d)));
                    Assert.That(ClassSkills.PyroBurnTraining.TryGetRank(rank, out var burnRank), Is.True);
                    Assert.That(burnRank.AreaHealthLoss, Is.EqualTo(new[] { 20, 25, 30, 40 }[rank - 1]));
                    Assert.That(burnRank.Duration, Is.EqualTo(15));
                }
                double startingMp = actor.Energy;
                Assert.That(Cast(first), Is.EqualTo(SkillResult.Locked));
                Assert.That(actor.Energy, Is.EqualTo(startingMp));
                LearnQ(first, 2);
                LearnQ(second, 4);
                yield return new WaitForSecondsRealtime(.15f);
                Select(first);
                var hover = new UnityEngine.EventSystems.PointerEventData(UnityEngine.EventSystems.EventSystem.current);
                GameObject.Find("Skill R").GetComponent<UnityEngine.EventSystems.EventTrigger>().OnPointerEnter(hover);
                yield return new WaitForSecondsRealtime(.15f);
                Assert.That(GameObject.Find("Training Tooltip").GetComponent<Text>().text,
                    Does.Contain(UiText.Get("SkillPyroReleaseTooltip", 30, 60, 1000, 60, 2, 2, 60)));

                Vector3 origin = first.transform.position;
                WarpFacing(first, origin);
                WarpFacing(second, origin + Vector3.back * 2);
                WarpFacing(ally, origin + Vector3.right * 10);
                double allyHp = ally.GetComponent<Combatant>().CurrentHealth;
                var inside = SpawnGround(origin + Vector3.right * 19);
                var beside = SpawnGround(origin + Vector3.right * 13 + Vector3.forward * 17);
                double hp = inside.CurrentHealth;
                Guid creatureId = inside.WorldEntityId;
                string firstId = first.UnitId;

                Assert.That(Cast(first), Is.EqualTo(SkillResult.Applied));
                Assert.That(inside.CurrentHealth, Is.EqualTo(hp - 1000));
                Assert.That(beside.CurrentHealth, Is.EqualTo(hp));
                Assert.That(ally.GetComponent<Combatant>().CurrentHealth, Is.EqualTo(allyHp));
                Assert.That(actor.Energy, Is.EqualTo(startingMp - 60));
                Assert.That(MemberCharges(), Is.EqualTo(1));
                var applied = encounter.ReadPyroBurn(inside, Time.timeAsDouble);
                Assert.That((applied.Stacks, applied.PerSecond), Is.EqualTo((9, 225d)));
                Assert.That(applied.Remaining, Is.EqualTo(15).Within(.05));

                yield return new WaitForSeconds(1.1f);
                Assert.That(inside.CurrentHealth, Is.EqualTo(hp - 1225));
                Assert.That(Cast(second), Is.EqualTo(SkillResult.Applied));
                var refreshed = encounter.ReadPyroBurn(inside, Time.timeAsDouble);
                Assert.That((refreshed.Stacks, refreshed.PerSecond), Is.EqualTo((9, 225d)));
                Assert.That(refreshed.Remaining, Is.EqualTo(15).Within(.05));
                Assert.That(Cast(first), Is.EqualTo(SkillResult.Applied));
                Assert.That(MemberCharges(), Is.Zero);
                Assert.That(Cast(first), Is.EqualTo(SkillResult.Cooldown));
                Assert.That(inside.CurrentHealth, Is.EqualTo(hp - 3225));

                Assert.That(encounter.CaptureCheckpoint(out var before, isolatedRoster: true), Is.EqualTo(CheckpointStatus.Ok));
                var saved = before.entities.pyroBurns.Single(burn => burn.target == creatureId.ToString("N"));
                Assert.That((saved.owner, saved.stacks, saved.perStack), Is.EqualTo((firstId, 9, 25)));
                Assert.That(saved.nextTick, Is.InRange(.1, 1));
                ClickRosterTestButton("Pause Match");
                ClickRosterTestButton("Save and End Match Session");
                ClickRosterTestButton("Confirm Match Save");
                yield return null;
                yield return null;
                command = UnityEngine.Object.FindFirstObjectByType<UnitCommand>();
                ClickRosterTestButton("Match Save Browser");
                if (GameObject.Find("Open Manual Saves").GetComponent<Button>().interactable)
                    ClickRosterTestButton("Open Manual Saves");
                ClickRosterTestButton("Continue Slot 0");
                yield return null;
                yield return null;

                encounter = command.ActiveEncounter;
                first = command.SquadMembers[1];
                inside = encounter.Actors.Single(creature => creature.WorldEntityId == creatureId);
                Assert.That(encounter.CaptureCheckpoint(out var restored, isolatedRoster: true), Is.EqualTo(CheckpointStatus.Ok));
                var burn = restored.entities.pyroBurns.Single(value => value.target == creatureId.ToString("N"));
                double now = Time.timeAsDouble;
                Assert.That((burn.owner, burn.stacks, burn.perStack), Is.EqualTo((firstId, 9, 25)));
                Assert.That(burn.remaining, Is.EqualTo(saved.remaining).Within(.5));
                Assert.That(burn.nextTick, Is.EqualTo(saved.nextTick).Within(.5));
                Assert.That(inside.CurrentHealth, Is.EqualTo(hp - 3225));
                Assert.That(MemberCharges(), Is.Zero);
                double recharge = first.SkillOrders.Read(skill, now).Seconds;
                Assert.That(recharge, Is.EqualTo(59).Within(.5));
                encounter.AdvancePyroBurns(now + burn.nextTick - .01);
                Assert.That(inside.CurrentHealth, Is.EqualTo(hp - 3225));
                encounter.AdvancePyroBurns(now + burn.nextTick + .01);
                Assert.That(inside.CurrentHealth, Is.EqualTo(hp - 3450));
                encounter.AdvancePyroBurns(now + burn.remaining + .02);
                Assert.That(encounter.ReadPyroBurn(inside, now + burn.remaining + .02).Stacks, Is.Zero);
                double finalHealth = inside.CurrentHealth;
                encounter.AdvancePyroBurns(now + burn.remaining + 2);
                Assert.That(inside.CurrentHealth, Is.EqualTo(finalHealth));
                Assert.That(first.SkillOrders.Read(skill, now + recharge + .01).Charges, Is.EqualTo(1));

                void Select(SquadUnit member) => command.GetComponent<UnitSelection>().SelectSingle(member, false);
                void LearnQ(SquadUnit member, int ranks)
                {
                    Select(member);
                    for (int rank = 0; rank < ranks; rank++)
                        Assert.That(command.InvestSkill(member, GrowthSkill.Q, rank), Is.EqualTo(InvestmentResult.Applied));
                }
                int MemberCharges() => first.SkillOrders.Read(skill, Time.timeAsDouble).Charges;

                SkillResult Cast(SquadUnit member)
                {
                    Select(member);
                    input.PressSkill(GrowthSkill.R, false);
                    return input.SkillInputResult;
                }

                void WarpFacing(SquadUnit member, Vector3 point)
                {
                    Assert.That(MapRoute.TryGround(MapRoute.Flat(point), out var ground), Is.True);
                    Assert.That(member.Navigation.Agent.Warp(ground), Is.True);
                    member.transform.rotation = Quaternion.LookRotation(Vector3.right);
                }

                Combatant SpawnGround(Vector3 point)
                {
                    Assert.That(MapRoute.TryGround(MapRoute.Flat(point), out var ground), Is.True);
                    var creature = encounter.SpawnMonster(ground, Map01MonsterDesignCatalog.TitanId);
                    Assert.That(creature, Is.Not.Null);
                    creature.SetOrder(Order.Stop);
                    return creature;
                }
            }
            finally
            {
                UnitCommand.SelectMap01RosterTest(false);
                UnitCommand.Map01RosterTestDirectoryOverride = null;
                if (Directory.Exists(folder)) Directory.Delete(folder, true);
            }
        }

        [UnityTest]
        public IEnumerator Map01OverchargeUsesRectangularAreaAndTrainedCooldown()
        {
            string folder = Path.Combine(Path.GetTempPath(), "TaskForce-Map01Overcharge-" + Guid.NewGuid().ToString("N"));
            UnitCommand.SelectMap01RosterTest(false);
            UnitCommand.Map01RosterTestDirectoryOverride = folder;
            try
            {
                yield return SceneManager.LoadSceneAsync("Map01");
                yield return null;
                ClickRosterTestButton("Toggle Map01 roster test");
                yield return null;
                yield return null;
                var command = UnityEngine.Object.FindFirstObjectByType<UnitCommand>();
                GameObject.Find("Team Name").GetComponent<InputField>().text = "Overcharge";
                ClickRosterTestButton("Map01 Test Add rifleman");
                ClickRosterTestButton("Map01 Test Add advanced-weapons-specialist");
                ClickRosterTestButton("Leader 1");
                ClickRosterTestButton("Start combat");
                yield return null;
                yield return null;

                var encounter = command.ActiveEncounter;
                Assert.That(encounter.IsProductionSurvival && encounter.IsolatedRoleRoster, Is.True);
                var member = command.SquadMembers[1];
                var actor = member.GetComponent<Combatant>();
                var input = command.GetComponent<RtsInputController>();
                command.GetComponent<UnitSelection>().SelectSingle(member, false);
                member.Progression.AwardExperience(100000);
                var skill = command.ActiveDefinition(GrowthSkill.E);
                Assert.That(skill, Is.SameAs(ClassSkills.Overcharge));
                int[] hpLoss = { 1000, 1500, 2000, 3000 };
                for (int rank = 1; rank <= 4; rank++)
                {
                    Assert.That(skill.TryGetRank(rank, out var data), Is.True);
                    Assert.That((data.Range, data.AreaWidth, data.AreaHealthLoss, data.Energy, data.Cooldown),
                        Is.EqualTo((150f, 5f, hpLoss[rank - 1], 60, 120d)));
                }
                for (int rank = 0; rank < 3; rank++)
                    Assert.That(command.InvestSkill(member, GrowthSkill.E, rank), Is.EqualTo(InvestmentResult.Applied));
                Assert.That(skill.TryRank(member.Progression, out var learned), Is.True);
                Assert.That(command.InvestSkill(member, GrowthSkill.Training, 2), Is.EqualTo(InvestmentResult.StaleRank));
                for (int rank = 0; rank < 2; rank++)
                    Assert.That(command.InvestSkill(member, GrowthSkill.Training, rank), Is.EqualTo(InvestmentResult.Applied));
                Assert.That(member.SkillOrders.CooldownFor(skill, learned, Time.timeAsDouble), Is.EqualTo(120));
                Assert.That(command.InvestSkill(member, GrowthSkill.Training, 2), Is.EqualTo(InvestmentResult.Applied));

                yield return new WaitForSecondsRealtime(.15f);
                var hover = new UnityEngine.EventSystems.PointerEventData(UnityEngine.EventSystems.EventSystem.current);
                GameObject.Find("Skill E").GetComponent<UnityEngine.EventSystems.EventTrigger>().OnPointerEnter(hover);
                yield return new WaitForSecondsRealtime(.15f);
                Assert.That(GameObject.Find("Training Tooltip").GetComponent<Text>().text,
                    Does.Contain(UiText.Get("SkillOverchargeTooltip", 150, 5, 2000, 60, 110)));

                Vector3 origin = member.transform.position;
                Assert.That(MapRoute.TryGround(MapRoute.Flat(origin + Vector3.right * 45), out var point), Is.True);
                Assert.That(MapRoute.TryGround(MapRoute.Flat(origin + Vector3.right * 166), out var tooFar), Is.True);
                var inside = SpawnGround(origin + Vector3.right * 124 + Vector3.back);
                var beside = SpawnGround(origin + Vector3.right * 121 + Vector3.forward * 4);
                var beyond = SpawnGround(origin + Vector3.right * 157);
                var above = SpawnGround(origin + Vector3.right * 94);
                var upper = new GameObject("Overcharge fixture upper floor") { layer = LayerMask.NameToLayer("Ground") };
                upper.transform.position = above.transform.position + Vector3.up * .15f;
                upper.AddComponent<BoxCollider>().size = new Vector3(.5f, .1f, .5f);
                var floorTag = upper.AddComponent<MapFloorSurface>();
                typeof(MapFloorSurface).GetField("floor", BindingFlags.Instance | BindingFlags.NonPublic).SetValue(floorTag, 2);
                Physics.SyncTransforms();
                Assert.That(encounter.SameSupportFloor(origin, above.transform.position), Is.False);
                Guid creatureId = inside.WorldEntityId;
                double hp = inside.CurrentHealth, mp = actor.Energy;

                input.PressSkill(GrowthSkill.E, false);
                var preview = input.ReadRangePreview();
                Assert.That(preview.HasValue, Is.True);
                Assert.That((preview.Value.Distance, preview.Value.Width), Is.EqualTo((150f, 5f)));
                Assert.That(input.HandleEscape(), Is.True);
                Assert.That(Cast(tooFar), Is.EqualTo(SkillResult.InvalidTarget));
                Assert.That(Cast(above.transform.position), Is.EqualTo(SkillResult.InvalidTarget));
                Assert.That(actor.Energy, Is.EqualTo(mp));
                Assert.That(member.SkillOrders.Read(skill, Time.timeAsDouble).Seconds, Is.Zero);

                Assert.That(Cast(point), Is.EqualTo(SkillResult.Applied));
                Assert.That(inside.CurrentHealth, Is.EqualTo(hp - 2000));
                Assert.That((beside.CurrentHealth, beyond.CurrentHealth, above.CurrentHealth), Is.EqualTo((hp, hp, hp)));
                Assert.That(actor.Energy, Is.EqualTo(mp - 60));
                Assert.That(member.SkillOrders.Read(skill, Time.timeAsDouble).Seconds, Is.EqualTo(110).Within(.05));

                upper.SetActive(false);
                UnityEngine.Object.Destroy(upper);
                Physics.SyncTransforms();
                ClickRosterTestButton("Pause Match");
                ClickRosterTestButton("Save and End Match Session");
                ClickRosterTestButton("Confirm Match Save");
                yield return null;
                yield return null;
                command = UnityEngine.Object.FindFirstObjectByType<UnitCommand>();
                ClickRosterTestButton("Match Save Browser");
                if (GameObject.Find("Open Manual Saves").GetComponent<Button>().interactable)
                    ClickRosterTestButton("Open Manual Saves");
                ClickRosterTestButton("Continue Slot 0");
                yield return null;
                yield return null;

                encounter = command.ActiveEncounter;
                member = command.SquadMembers[1];
                inside = encounter.Actors.Single(creature => creature.WorldEntityId == creatureId);
                Assert.That(inside.CurrentHealth, Is.EqualTo(hp - 2000));
                Assert.That(member.Progression.SkillRank(GrowthSkill.Training), Is.EqualTo(3));
                Assert.That(member.GetComponent<Combatant>().Energy, Is.EqualTo(mp - 60).Within(.5));
                Assert.That(member.SkillOrders.Read(skill, Time.timeAsDouble).Seconds, Is.EqualTo(110).Within(.5));

                SkillResult Cast(Vector3 target)
                {
                    input.PressSkill(GrowthSkill.E, false);
                    return input.SubmitAimedSkill(new SkillTarget(target));
                }

                Combatant SpawnGround(Vector3 target)
                {
                    Assert.That(MapRoute.TryGround(MapRoute.Flat(target), out var ground), Is.True);
                    var creature = encounter.SpawnMonster(ground, Map01MonsterDesignCatalog.TitanId);
                    Assert.That(creature, Is.Not.Null);
                    creature.SetOrder(Order.Stop);
                    return creature;
                }
            }
            finally
            {
                UnitCommand.SelectMap01RosterTest(false);
                UnitCommand.Map01RosterTestDirectoryOverride = null;
                if (Directory.Exists(folder)) Directory.Delete(folder, true);
            }
        }

        [UnityTest]
        public IEnumerator Map01PlasmaStormSharesAreaRulesWithoutAnInitialPulse()
        {
            string folder = Path.Combine(Path.GetTempPath(), "TaskForce-Map01PlasmaStorm-" + Guid.NewGuid().ToString("N"));
            UnitCommand.SelectMap01RosterTest(false);
            UnitCommand.Map01RosterTestDirectoryOverride = folder;
            try
            {
                yield return SceneManager.LoadSceneAsync("Map01");
                yield return null;
                ClickRosterTestButton("Toggle Map01 roster test");
                yield return null;
                yield return null;
                var command = UnityEngine.Object.FindFirstObjectByType<UnitCommand>();
                GameObject.Find("Team Name").GetComponent<InputField>().text = "Plasma storm";
                ClickRosterTestButton("Map01 Test Add rifleman");
                ClickRosterTestButton("Map01 Test Add advanced-weapons-specialist");
                ClickRosterTestButton("Map01 Test Add infiltration-specialist");
                ClickRosterTestButton("Leader 1");
                ClickRosterTestButton("Start combat");
                yield return null;
                yield return null;

                var encounter = command.ActiveEncounter;
                Assert.That(encounter.IsProductionSurvival && encounter.IsolatedRoleRoster, Is.True);
                var owner = command.SquadMembers[1];
                var other = command.SquadMembers[2];
                var actor = owner.GetComponent<Combatant>();
                var input = command.GetComponent<RtsInputController>();
                LearnUltimate(owner, 2);
                LearnUltimate(other, 1);
                Select(owner);
                var skill = command.ActiveDefinition(GrowthSkill.R);
                Assert.That(skill, Is.SameAs(ClassSkills.PlasmaStorm));
                for (int rank = 1; rank <= 4; rank++)
                {
                    Assert.That(skill.TryGetRank(rank, out var data), Is.True);
                    Assert.That((data.Range, data.AreaRadius, data.DirectHealthLoss, data.AreaHealthLoss,
                        data.Tick, data.Duration, data.Energy, data.Cooldown),
                        Is.EqualTo((250f + 50 * rank, 50f, 0, 1500 + 500 * rank, 1d, 3d, 100, 180d)));
                }
                yield return new WaitForSecondsRealtime(.15f);
                var hover = new UnityEngine.EventSystems.PointerEventData(UnityEngine.EventSystems.EventSystem.current);
                GameObject.Find("Skill R").GetComponent<UnityEngine.EventSystems.EventTrigger>().OnPointerEnter(hover);
                yield return new WaitForSecondsRealtime(.15f);
                Assert.That(GameObject.Find("Training Tooltip").GetComponent<Text>().text,
                    Does.Contain(UiText.Get("SkillPlasmaStormTooltip", 350, 50, 2500, 1, 3, 100, 180)));

                Vector3 origin = owner.transform.position;
                Assert.That(MapRoute.TryGround(MapRoute.Flat(origin + Vector3.right * 338), out var center), Is.True);
                Assert.That(MapRoute.TryGround(MapRoute.Flat(origin + Vector3.right * 366), out var tooFar), Is.True);
                Assert.That(MapRoute.TryGround(MapRoute.Flat(center + Vector3.back * 16), out var ground), Is.True);
                var creature = encounter.SpawnMonster(ground, Map01MonsterDesignCatalog.TitanId);
                Assert.That(creature, Is.Not.Null);
                creature.SetOrder(Order.Stop);
                Assert.That(encounter.SameSupportFloor(center, creature.transform.position), Is.True);
                Guid creatureId = creature.WorldEntityId;
                double hp = creature.CurrentHealth, mp = actor.Energy;
                double otherMp = other.GetComponent<Combatant>().Energy;

                input.PressSkill(GrowthSkill.R, false);
                var preview = input.ReadRangePreview();
                Assert.That(preview.HasValue, Is.True);
                Assert.That((preview.Value.Distance, preview.Value.Radius), Is.EqualTo((350f, 50f)));
                Assert.That(input.HandleEscape(), Is.True);
                Assert.That(Cast(owner, tooFar), Is.EqualTo(SkillResult.InvalidTarget));
                Assert.That(actor.Energy, Is.EqualTo(mp));
                Assert.That(owner.SkillOrders.Read(skill, Time.timeAsDouble).Seconds, Is.Zero);

                Assert.That(Cast(owner, center), Is.EqualTo(SkillResult.Applied));
                Assert.That(creature.CurrentHealth, Is.EqualTo(hp));
                Assert.That(actor.Energy, Is.EqualTo(mp - 100));
                Assert.That(Cast(other, center), Is.EqualTo(SkillResult.InvalidTarget));
                Assert.That(other.GetComponent<Combatant>().Energy, Is.EqualTo(otherMp));
                Assert.That(other.SkillOrders.Read(ClassSkills.InfiltrationField, Time.timeAsDouble).Seconds, Is.Zero);

                yield return new WaitForSeconds(1.1f);
                Assert.That(creature.CurrentHealth, Is.EqualTo(hp - 2500));
                Assert.That(encounter.CaptureCheckpoint(out var before, isolatedRoster: true), Is.EqualTo(CheckpointStatus.Ok));
                var saved = before.entities.infiltrationFields.Single();
                Assert.That((saved.SkillId, saved.owner, saved.ticksLeft), Is.EqualTo((skill.Id, owner.UnitId, 2)));
                saved.skill = null;
                Assert.That(before.Validate(isolatedRoster: true), Is.EqualTo(CheckpointStatus.Corrupt));
                saved.skill = skill.Id;

                ClickRosterTestButton("Pause Match");
                ClickRosterTestButton("Save and End Match Session");
                ClickRosterTestButton("Confirm Match Save");
                yield return null;
                yield return null;
                command = UnityEngine.Object.FindFirstObjectByType<UnitCommand>();
                ClickRosterTestButton("Match Save Browser");
                if (GameObject.Find("Open Manual Saves").GetComponent<Button>().interactable)
                    ClickRosterTestButton("Open Manual Saves");
                ClickRosterTestButton("Continue Slot 0");
                yield return null;
                yield return null;

                encounter = command.ActiveEncounter;
                owner = command.SquadMembers[1];
                creature = encounter.Actors.Single(value => value.WorldEntityId == creatureId);
                Assert.That(encounter.CaptureCheckpoint(out var resumed, isolatedRoster: true), Is.EqualTo(CheckpointStatus.Ok));
                var field = resumed.entities.infiltrationFields.Single();
                double restoredAt = Time.timeAsDouble;
                Assert.That((field.id, field.SkillId, field.owner, field.ticksLeft),
                    Is.EqualTo((saved.id, skill.Id, owner.UnitId, 2)));
                Assert.That(field.tuning.initialLoss, Is.Zero);
                Assert.That(field.tuning.tickLoss, Is.EqualTo(2500));
                Assert.That(creature.CurrentHealth, Is.EqualTo(hp - 2500));
                Assert.That(owner.GetComponent<Combatant>().Energy, Is.EqualTo(mp - 100).Within(1.5));
                Assert.That(owner.SkillOrders.Read(skill, restoredAt).Seconds, Is.EqualTo(179).Within(.5));
                encounter.AdvanceTimedCreatureAreas(restoredAt + field.nextTick + .01);
                Assert.That(creature.CurrentHealth, Is.EqualTo(hp - 5000));
                encounter.AdvanceTimedCreatureAreas(restoredAt + field.Remaining + .02);
                Assert.That(creature.CurrentHealth, Is.EqualTo(hp - 7500));
                Assert.That(encounter.CaptureCheckpoint(out var ended, isolatedRoster: true), Is.EqualTo(CheckpointStatus.Ok));
                Assert.That(ended.entities.infiltrationFields, Is.Null.Or.Empty);

                void Select(SquadUnit member) => command.GetComponent<UnitSelection>().SelectSingle(member, false);
                void LearnUltimate(SquadUnit member, int ranks)
                {
                    Select(member);
                    member.Progression.AwardExperience(100000);
                    for (int index = 0; index < ranks; index++)
                        Assert.That(command.InvestSkill(member, GrowthSkill.R, index), Is.EqualTo(InvestmentResult.Applied));
                }
                SkillResult Cast(SquadUnit member, Vector3 point)
                {
                    Select(member);
                    input.PressSkill(GrowthSkill.R, false);
                    return input.SubmitAimedSkill(new SkillTarget(point));
                }
            }
            finally
            {
                UnitCommand.SelectMap01RosterTest(false);
                UnitCommand.Map01RosterTestDirectoryOverride = null;
                if (Directory.Exists(folder)) Directory.Delete(folder, true);
            }
        }

        [UnityTest]
        public IEnumerator Map01InfiltrationEnergyFieldResumesOnlyOutstandingTicks()
        {
            string folder = Path.Combine(Path.GetTempPath(), "TaskForce-Map01EnergyField-" + Guid.NewGuid().ToString("N"));
            UnitCommand.SelectMap01RosterTest(false);
            UnitCommand.Map01RosterTestDirectoryOverride = folder;
            try
            {
                yield return SceneManager.LoadSceneAsync("Map01");
                yield return null;
                ClickRosterTestButton("Toggle Map01 roster test");
                yield return null;
                yield return null;
                var command = UnityEngine.Object.FindFirstObjectByType<UnitCommand>();
                GameObject.Find("Team Name").GetComponent<InputField>().text = "Energy field";
                ClickRosterTestButton("Map01 Test Add rifleman");
                ClickRosterTestButton("Map01 Test Add infiltration-specialist");
                ClickRosterTestButton("Map01 Test Add infiltration-specialist");
                ClickRosterTestButton("Leader 1");
                ClickRosterTestButton("Start combat");
                yield return null;
                yield return null;

                var encounter = command.ActiveEncounter;
                Assert.That(encounter.IsProductionSurvival && encounter.IsolatedRoleRoster, Is.True);
                var owner = command.SquadMembers[1];
                var other = command.SquadMembers[2];
                var actor = owner.GetComponent<Combatant>();
                var input = command.GetComponent<RtsInputController>();
                foreach (var member in new[] { owner, other })
                {
                    Select(member);
                    member.Progression.AwardExperience(100000);
                    for (int rank = 0; rank < GrowthInvestment.Limit; rank++)
                        Assert.That(command.InvestSkill(member, GrowthSkill.R, rank), Is.EqualTo(InvestmentResult.Applied));
                }

                Select(owner);
                var skill = command.ActiveDefinition(GrowthSkill.R);
                Assert.That(skill, Is.SameAs(ClassSkills.InfiltrationField));
                for (int rank = 1; rank <= 4; rank++)
                {
                    Assert.That(skill.TryGetRank(rank, out var data), Is.True);
                    Assert.That((data.DirectHealthLoss, data.AreaHealthLoss, data.Range, data.AreaRadius,
                        data.Duration, data.Tick, data.Energy, data.Cooldown),
                        Is.EqualTo((4000 + 1000 * rank, 500 + 500 * rank, 600f, 50f, 5d, 1d, 120, 300d)));
                }
                yield return new WaitForSecondsRealtime(.15f);
                var hover = new UnityEngine.EventSystems.PointerEventData(UnityEngine.EventSystems.EventSystem.current);
                GameObject.Find("Skill R").GetComponent<UnityEngine.EventSystems.EventTrigger>().OnPointerEnter(hover);
                yield return new WaitForSecondsRealtime(.15f);
                Assert.That(GameObject.Find("Training Tooltip").GetComponent<Text>().text,
                    Does.Contain(UiText.Get("SkillInfiltrationFieldTooltip", 600, 50, 8000, 2500, 1, 5, 120, 300)));

                Vector3 origin = owner.transform.position;
                Assert.That(MapRoute.TryGround(MapRoute.Flat(origin + Vector3.back * 82), out var center), Is.True);
                var inside = SpawnGround(center + Vector3.right * 40);
                var outside = SpawnGround(center + Vector3.right * 65);
                Guid insideId = inside.WorldEntityId, outsideId = outside.WorldEntityId;
                string ownerId = owner.UnitId;
                double hp = inside.CurrentHealth, mp = actor.Energy;
                double otherMp = other.GetComponent<Combatant>().Energy;
                input.PressSkill(GrowthSkill.R, false);
                var preview = input.ReadRangePreview();
                Assert.That(preview.HasValue, Is.True);
                Assert.That((preview.Value.Distance, preview.Value.Radius), Is.EqualTo((600f, 50f)));
                Assert.That(input.HandleEscape(), Is.True);
                Assert.That(Cast(owner, center + Vector3.up * 40), Is.EqualTo(SkillResult.InvalidTarget));
                Assert.That(Cast(owner, origin + Vector3.left * 601), Is.EqualTo(SkillResult.InvalidTarget));
                Assert.That(actor.Energy, Is.EqualTo(mp));
                Assert.That(owner.SkillOrders.Read(skill, Time.timeAsDouble).Seconds, Is.Zero);

                Assert.That(Cast(owner, center), Is.EqualTo(SkillResult.Applied));
                Assert.That(inside.CurrentHealth, Is.EqualTo(hp - 8000));
                Assert.That(outside.CurrentHealth, Is.EqualTo(hp));
                Assert.That(actor.Energy, Is.EqualTo(mp - 120));
                Assert.That(owner.SkillOrders.Read(skill, Time.timeAsDouble).Seconds, Is.EqualTo(300).Within(.05));
                Assert.That(Cast(other, center), Is.EqualTo(SkillResult.InvalidTarget));
                Assert.That(other.GetComponent<Combatant>().Energy, Is.EqualTo(otherMp));
                Assert.That(other.SkillOrders.Read(skill, Time.timeAsDouble).Seconds, Is.Zero);

                yield return new WaitForSeconds(1.1f);
                Assert.That(inside.CurrentHealth, Is.EqualTo(hp - 8000 - 2500));
                Assert.That(encounter.CaptureCheckpoint(out var before, isolatedRoster: true), Is.EqualTo(CheckpointStatus.Ok));
                var saved = before.entities.infiltrationFields.Single();
                Assert.That((saved.owner, saved.position, saved.ticksLeft), Is.EqualTo((ownerId, center, 4)));
                Assert.That(saved.nextTick, Is.InRange(0.1, 1));
                before.entities.infiltrationFields = new[] { saved, saved };
                Assert.That(before.Validate(isolatedRoster: true), Is.EqualTo(CheckpointStatus.Corrupt));

                ClickRosterTestButton("Pause Match");
                ClickRosterTestButton("Save and End Match Session");
                ClickRosterTestButton("Confirm Match Save");
                yield return null;
                yield return null;
                command = UnityEngine.Object.FindFirstObjectByType<UnitCommand>();
                ClickRosterTestButton("Match Save Browser");
                if (GameObject.Find("Open Manual Saves").GetComponent<Button>().interactable)
                    ClickRosterTestButton("Open Manual Saves");
                ClickRosterTestButton("Continue Slot 0");
                yield return null;
                yield return null;

                encounter = command.ActiveEncounter;
                owner = command.SquadMembers[1];
                inside = encounter.Actors.Single(creature => creature.WorldEntityId == insideId);
                outside = encounter.Actors.Single(creature => creature.WorldEntityId == outsideId);
                var restoredActor = owner.GetComponent<Combatant>();
                Assert.That(encounter.CaptureCheckpoint(out var resumed, isolatedRoster: true), Is.EqualTo(CheckpointStatus.Ok));
                double resumedAt = Time.timeAsDouble;
                var field = resumed.entities.infiltrationFields.Single();
                Assert.That((field.id, field.owner, field.position, field.ticksLeft),
                    Is.EqualTo((saved.id, ownerId, center, 4)));
                Assert.That(field.Remaining, Is.EqualTo(saved.Remaining).Within(.5));
                Assert.That((field.tuning.radius, field.tuning.initialLoss, field.tuning.tickLoss,
                    field.tuning.interval, field.tuning.duration), Is.EqualTo((50f, 8000, 2500, 1d, 5d)));
                Assert.That(inside.CurrentHealth, Is.EqualTo(hp - 8000 - 2500));
                Assert.That(restoredActor.Energy, Is.EqualTo(resumed.squad.members[1].energy));
                Assert.That(owner.SkillOrders.Read(skill, resumedAt).Seconds, Is.EqualTo(299).Within(.5));
                encounter.AdvanceTimedCreatureAreas(resumedAt + field.nextTick - .01);
                Assert.That(inside.CurrentHealth, Is.EqualTo(hp - 8000 - 2500));
                double next = resumedAt + field.nextTick + .01;
                encounter.AdvanceTimedCreatureAreas(next);
                encounter.AdvanceTimedCreatureAreas(next);
                Assert.That(inside.CurrentHealth, Is.EqualTo(hp - 8000 - 2 * 2500));
                encounter.AdvanceTimedCreatureAreas(resumedAt + field.Remaining + .02);
                encounter.AdvanceTimedCreatureAreas(resumedAt + field.Remaining + 3);
                Assert.That(inside.CurrentHealth, Is.EqualTo(hp - 8000 - 5 * 2500));
                Assert.That(outside.CurrentHealth, Is.EqualTo(hp));
                Assert.That(encounter.CaptureCheckpoint(out var ended, isolatedRoster: true), Is.EqualTo(CheckpointStatus.Ok));
                Assert.That(ended.entities.infiltrationFields, Is.Null.Or.Empty);

                void Select(SquadUnit member) => command.GetComponent<UnitSelection>().SelectSingle(member, false);
                SkillResult Cast(SquadUnit member, Vector3 point)
                {
                    Select(member);
                    input.PressSkill(GrowthSkill.R, false);
                    return input.SubmitAimedSkill(new SkillTarget(point));
                }

                Combatant SpawnGround(Vector3 point)
                {
                    Assert.That(MapRoute.TryGround(MapRoute.Flat(point), out var ground), Is.True);
                    var creature = encounter.SpawnMonster(ground, Map01MonsterDesignCatalog.TitanId);
                    Assert.That(creature, Is.Not.Null);
                    creature.SetOrder(Order.Stop);
                    return creature;
                }
            }
            finally
            {
                UnitCommand.SelectMap01RosterTest(false);
                UnitCommand.Map01RosterTestDirectoryOverride = null;
                if (Directory.Exists(folder)) Directory.Delete(folder, true);
            }
        }

        [UnityTest]
        public IEnumerator Map01NaturalRecoverySharesTuningAndResumesPausedHealth()
        {
            string folder = Path.Combine(Path.GetTempPath(), "TaskForce-NaturalRecovery-" + Guid.NewGuid().ToString("N"));
            Map01Layout tuning = null;
            UnitCommand.SelectMap01RosterTest(false);
            UnitCommand.Map01RosterTestDirectoryOverride = folder;
            try
            {
                yield return SceneManager.LoadSceneAsync("Map01");
                yield return null;
                ClickRosterTestButton("Toggle Map01 roster test");
                yield return null;
                yield return null;
                var command = UnityEngine.Object.FindFirstObjectByType<UnitCommand>();
                var baseline = NaturalRecoveryPolicy.Read(command.MinimapLayout);
                Assert.That((baseline.healthPerSecond, baseline.energyPerSecond), Is.EqualTo((.5f, .5f)));
                tuning = UnityEngine.Object.Instantiate(command.MinimapLayout);
                var policy = baseline;
                policy.healthPerSecond = 1.25f;
                policy.energyPerSecond = .75f;
                tuning.naturalRecovery = policy;
                typeof(UnitCommand).GetField("mapPreview", BindingFlags.Instance | BindingFlags.NonPublic).SetValue(command, tuning);
                GameObject.Find("Team Name").GetComponent<InputField>().text = "Natural recovery";
                ClickRosterTestButton("Map01 Test Add rifleman");
                ClickRosterTestButton("Map01 Test Add logistics-specialist");
                ClickRosterTestButton("Leader 1");
                ClickRosterTestButton("Start combat");
                yield return null;
                yield return null;

                var encounter = command.ActiveEncounter;
                foreach (var member in command.SquadMembers)
                {
                    var actor = member.GetComponent<Combatant>();
                    Assert.That(actor.RecoveryRate(GrowthAttribute.Health), Is.EqualTo(1.25));
                    Assert.That(actor.RecoveryRate(GrowthAttribute.Energy), Is.EqualTo(.75));
                    actor.ReceiveDirectHealthDamage(15);
                    Assert.That(actor.TrySpendEnergy(15), Is.True);
                    double hp = actor.CurrentHealth, mp = actor.Energy;
                    actor.Recover(2);
                    Assert.That(actor.CurrentHealth - hp, Is.EqualTo(2.5).Within(.001));
                    Assert.That(actor.Energy - mp, Is.EqualTo(1.5).Within(.001));
                }

                var rifle = command.SquadMembers[0];
                var rifleActor = rifle.GetComponent<Combatant>();
                Assert.That(rifleActor.TryApplyInjury(Injury.AdvancedInfection, Time.timeAsDouble), Is.True);
                Assert.That(rifleActor.NaturalHealthRecoveryBlocked, Is.True);
                double pausedHealth = rifleActor.CurrentHealth;
                rifleActor.Recover(2);
                Assert.That(rifleActor.CurrentHealth, Is.EqualTo(pausedHealth));
                command.GetComponent<UnitSelection>().SelectSingle(rifle, false);
                Assert.That(UnityEngine.Object.FindFirstObjectByType<PrototypeHud>().ToggleSkillInvestment(), Is.True);
                ClickRosterTestButton("Growth AP Tab");
                Assert.That(GameObject.Find("Growth Health").GetComponent<Text>().text,
                    Does.Contain(UiText.Get("GrowthVital", rifleActor.Maximum, 0)));

                tuning.naturalRecovery = baseline;
                Assert.That(encounter.MatchNaturalRecovery.energyPerSecond, Is.EqualTo(.75f));
                Assert.That(encounter.CaptureCheckpoint(out var snapshot, isolatedRoster: true), Is.EqualTo(CheckpointStatus.Ok));
                float savedHealthRate = snapshot.naturalRecovery.healthPerSecond;
                snapshot.naturalRecovery = default;
                Assert.That(snapshot.Validate(isolatedRoster: true), Is.EqualTo(CheckpointStatus.Ok));
                Assert.That(snapshot.naturalRecovery.TryRestore(out var legacy), Is.True);
                Assert.That((legacy.healthPerSecond, legacy.energyPerSecond), Is.EqualTo((.5f, .5f)));
                snapshot.naturalRecovery = policy;
                snapshot.naturalRecovery.healthPerSecond = 0;
                Assert.That(snapshot.Validate(isolatedRoster: true), Is.EqualTo(CheckpointStatus.Ok));
                snapshot.naturalRecovery.healthPerSecond = float.NaN;
                Assert.That(snapshot.Validate(isolatedRoster: true), Is.EqualTo(CheckpointStatus.Corrupt));
                Assert.That(savedHealthRate, Is.EqualTo(1.25f));

                double statusRemaining = rifleActor.InjuryRemaining(Injury.AdvancedInfection);
                ClickRosterTestButton("Pause Match");
                ClickRosterTestButton("Save and End Match Session");
                ClickRosterTestButton("Confirm Match Save");
                yield return null;
                yield return null;
                command = UnityEngine.Object.FindFirstObjectByType<UnitCommand>();
                ClickRosterTestButton("Match Save Browser");
                if (GameObject.Find("Open Manual Saves").GetComponent<Button>().interactable)
                    ClickRosterTestButton("Open Manual Saves");
                ClickRosterTestButton("Continue Slot 0");
                yield return null;
                yield return null;

                rifleActor = command.SquadMembers[0].GetComponent<Combatant>();
                var logisticActor = command.SquadMembers[1].GetComponent<Combatant>();
                Assert.That(rifleActor.NaturalHealthRecoveryBlocked, Is.True);
                Assert.That(rifleActor.RecoveryRate(GrowthAttribute.Health), Is.Zero);
                Assert.That(rifleActor.InjuryRemaining(Injury.AdvancedInfection), Is.EqualTo(statusRemaining).Within(.5));
                Assert.That(logisticActor.RecoveryRate(GrowthAttribute.Health), Is.EqualTo(1.25));
                Assert.That(logisticActor.RecoveryRate(GrowthAttribute.Energy), Is.EqualTo(.75));
            }
            finally
            {
                UnitCommand.SelectMap01RosterTest(false);
                UnitCommand.Map01RosterTestDirectoryOverride = null;
                if (tuning != null) UnityEngine.Object.Destroy(tuning);
                if (Directory.Exists(folder)) Directory.Delete(folder, true);
            }
        }

        [UnityTest]
        public IEnumerator Map01WalkingConversionUsesMatchSnapshotForSquadAndGroundCreature()
        {
            string folder = Path.Combine(Path.GetTempPath(), "TaskForce-WalkingConversion-" + Guid.NewGuid().ToString("N"));
            Map01Layout tuning = null;
            UnitCommand.SelectMap01RosterTest(false);
            UnitCommand.Map01RosterTestDirectoryOverride = folder;
            try
            {
                yield return SceneManager.LoadSceneAsync("Map01");
                yield return null;
                ClickRosterTestButton("Toggle Map01 roster test");
                yield return null;
                yield return null;
                var command = UnityEngine.Object.FindFirstObjectByType<UnitCommand>();
                var originalMap = command.MinimapLayout;
                Assert.That(originalMap.WalkingMetersPerSecondPerStat, Is.EqualTo(Map01Layout.MetersPerSecondPerStat));
                Assert.That(originalMap.WalkMetersPerSecond,
                    Is.EqualTo(originalMap.movementStat * Map01Layout.MetersPerSecondPerStat));
                tuning = UnityEngine.Object.Instantiate(originalMap);
                tuning.walkingMetersPerSecondPerStat = 8;
                typeof(UnitCommand).GetField("mapPreview", BindingFlags.Instance | BindingFlags.NonPublic).SetValue(command, tuning);
                GameObject.Find("Team Name").GetComponent<InputField>().text = "Walking conversion";
                ClickRosterTestButton("Map01 Test Add rifleman");
                ClickRosterTestButton("Leader 1");
                ClickRosterTestButton("Start combat");
                yield return null;
                yield return null;

                var encounter = command.ActiveEncounter;
                var member = command.SquadMembers.Single();
                var actor = member.GetComponent<Combatant>();
                Assert.That(encounter.WalkingMetersPerSecondPerStat, Is.EqualTo(8));
                Assert.That(actor.WalkSpeedAfterMobilityInvestment(.25f) - actor.WalkSpeed, Is.EqualTo(2).Within(.001));
                Assert.That(member.Navigation.Agent.speed, Is.EqualTo(actor.WalkSpeed).Within(.001));
                Assert.That(MapRoute.TryGround(MapRoute.Flat(member.transform.position + Vector3.back * 80), out var ground), Is.True);
                var creature = encounter.SpawnMonster(ground, "infected-dog");
                Assert.That(creature, Is.Not.Null);
                creature.SetOrder(Order.Stop);
                var creatureId = creature.WorldEntityId;
                float groundSpeed = creature.Monster.MovementStat * 8;
                Assert.That(creature.GetComponent<UnityEngine.AI.NavMeshAgent>().speed, Is.EqualTo(groundSpeed).Within(.001));
                Assert.That(FormationPanel.MonsterEncyclopediaDetail(creature.Monster, encounter.WalkingMetersPerSecondPerStat),
                    Does.Contain(UiText.Get("EncyclopediaMonsterStats", creature.Monster.Grade, creature.Monster.Health,
                        groundSpeed, creature.Monster.Defense, "0%", creature.Monster.Experience).Split('\n')[0]));

                command.GetComponent<UnitSelection>().SelectSingle(member, false);
                Assert.That(UnityEngine.Object.FindFirstObjectByType<PrototypeHud>().ToggleSkillInvestment(), Is.True);
                ClickRosterTestButton("Growth AP Tab");
                Assert.That(GameObject.Find("Growth Mobility").GetComponent<Text>().text,
                    Does.Contain(UiText.Get("GrowthMobilityValue", actor.WalkSpeed)));

                // Editing the map tuning cannot change the active run's snapshot.
                tuning.walkingMetersPerSecondPerStat = 12;
                Assert.That(encounter.WalkingMetersPerSecondPerStat, Is.EqualTo(8));
                Assert.That(encounter.CaptureCheckpoint(out var saved, isolatedRoster: true), Is.EqualTo(CheckpointStatus.Ok));
                Assert.That(saved.walkingMetersPerSecondPerStat, Is.EqualTo(8));
                saved.walkingMetersPerSecondPerStat = 0;
                Assert.That(saved.Validate(isolatedRoster: true), Is.EqualTo(CheckpointStatus.Ok));
                Assert.That(saved.WalkingMetersPerSecondPerStat, Is.EqualTo(10));
                saved.walkingMetersPerSecondPerStat = -1;
                Assert.That(saved.Validate(isolatedRoster: true), Is.EqualTo(CheckpointStatus.Corrupt));

                ClickRosterTestButton("Pause Match");
                ClickRosterTestButton("Save and End Match Session");
                ClickRosterTestButton("Confirm Match Save");
                yield return null;
                yield return null;
                command = UnityEngine.Object.FindFirstObjectByType<UnitCommand>();
                Assert.That(command.MinimapLayout.WalkingMetersPerSecondPerStat, Is.EqualTo(10));
                ClickRosterTestButton("Match Save Browser");
                if (GameObject.Find("Open Manual Saves").GetComponent<Button>().interactable)
                    ClickRosterTestButton("Open Manual Saves");
                ClickRosterTestButton("Continue Slot 0");
                yield return null;
                yield return null;

                encounter = command.ActiveEncounter;
                member = command.SquadMembers.Single();
                actor = member.GetComponent<Combatant>();
                creature = encounter.Actors.Single(unit => unit.WorldEntityId == creatureId);
                Assert.That(encounter.WalkingMetersPerSecondPerStat, Is.EqualTo(8));
                Assert.That(actor.WalkSpeedAfterMobilityInvestment(.25f) - actor.WalkSpeed, Is.EqualTo(2).Within(.001));
                Assert.That(member.Navigation.Agent.speed, Is.EqualTo(actor.WalkSpeed).Within(.001));
                Assert.That(creature.GetComponent<UnityEngine.AI.NavMeshAgent>().speed, Is.EqualTo(groundSpeed).Within(.001));
            }
            finally
            {
                UnitCommand.SelectMap01RosterTest(false);
                UnitCommand.Map01RosterTestDirectoryOverride = null;
                if (tuning != null) UnityEngine.Object.Destroy(tuning);
                if (Directory.Exists(folder)) Directory.Delete(folder, true);
            }
        }

        [UnityTest]
        public IEnumerator Map01EnergyAndPyroAreasResolveGroundBundlesInTheirOwnShapes()
        {
            string folder = Path.Combine(Path.GetTempPath(), "TaskForce-EnergyPyroGround-" + Guid.NewGuid().ToString("N"));
            UnitCommand.SelectMap01RosterTest(false);
            UnitCommand.Map01RosterTestDirectoryOverride = folder;
            try
            {
                yield return SceneManager.LoadSceneAsync("Map01");
                yield return null;
                ClickRosterTestButton("Toggle Map01 roster test");
                yield return null;
                yield return null;
                var command = UnityEngine.Object.FindFirstObjectByType<UnitCommand>();
                GameObject.Find("Team Name").GetComponent<InputField>().text = "Area ground supplies";
                ClickRosterTestButton("Map01 Test Add rifleman");
                ClickRosterTestButton("Map01 Test Add advanced-weapons-specialist");
                ClickRosterTestButton("Map01 Test Add pyro-specialist");
                ClickRosterTestButton("Leader 1");
                ClickRosterTestButton("Start combat");
                yield return null;
                yield return null;
                var encounter = command.ActiveEncounter;
                var energy = command.SquadMembers[1];
                var pyro = command.SquadMembers[2];
                var input = command.GetComponent<RtsInputController>();
                var selection = command.GetComponent<UnitSelection>();

                selection.SelectSingle(energy, false);
                energy.Progression.AwardExperience(10000);
                Assert.That(command.InvestSkill(energy, GrowthSkill.E, 0), Is.EqualTo(InvestmentResult.Applied));
                Assert.That(command.InvestSkill(energy, GrowthSkill.R, 0), Is.EqualTo(InvestmentResult.Applied));
                Vector3 origin = energy.transform.position;
                var corridor = Bundle(origin + Vector3.right * 60);
                var beside = Bundle(origin + Vector3.right * 60 + Vector3.back * 8);
                Assert.That(CastArea(GrowthSkill.E, Ground(origin + Vector3.right * 45)), Is.EqualTo(SkillResult.Applied));
                Assert.That(corridor.IsDestroyed, Is.True);
                Assert.That(beside.ItemCount, Is.EqualTo(2));

                Vector3 center = Ground(origin + Vector3.right * 185);
                var storm = Bundle(center + Vector3.back * 12);
                var outsideStorm = Bundle(center + Vector3.right * 60);
                Assert.That(CastArea(GrowthSkill.R, center), Is.EqualTo(SkillResult.Applied));
                Assert.That(storm.ItemCount, Is.EqualTo(2));
                yield return new WaitForSeconds(1.1f);
                Assert.That(storm.IsDestroyed, Is.True);
                Assert.That(outsideStorm.ItemCount, Is.EqualTo(2));

                selection.SelectSingle(pyro, false);
                pyro.Progression.AwardExperience(10000);
                Assert.That(command.InvestSkill(pyro, GrowthSkill.R, 0), Is.EqualTo(InvestmentResult.Applied));
                pyro.transform.rotation = Quaternion.LookRotation(Vector3.back);
                Vector3 pyroOrigin = pyro.transform.position;
                var cone = Bundle(pyroOrigin + Vector3.back * 14);
                var behind = Bundle(pyroOrigin + Vector3.forward * 8);
                input.PressSkill(GrowthSkill.R, false);
                Assert.That(input.SkillInputResult, Is.EqualTo(SkillResult.Locked));
                Assert.That(cone.ItemCount, Is.EqualTo(2));
                Assert.That(command.InvestSkill(pyro, GrowthSkill.Q, 0), Is.EqualTo(InvestmentResult.Applied));
                var creature = encounter.SpawnMonster(Ground(pyroOrigin + Vector3.back * 18), Map01MonsterDesignCatalog.TitanId);
                Assert.That(creature, Is.Not.Null);
                creature.SetOrder(Order.Stop);
                input.PressSkill(GrowthSkill.R, false);
                Assert.That(input.SkillInputResult, Is.EqualTo(SkillResult.Applied));
                Assert.That(cone.IsDestroyed, Is.True);
                Assert.That(behind.ItemCount, Is.EqualTo(2));
                var placedAfterCone = Bundle(pyroOrigin + Vector3.back * 12);
                yield return new WaitForSeconds(1.1f);
                Assert.That(placedAfterCone.ItemCount, Is.EqualTo(2), "The follow-up creature status is not another ground area.");

                var removed = new[] { corridor, storm, cone };
                var retained = new[] { beside, outsideStorm, behind, placedAfterCone };
                Assert.That(removed.All(crate => !SupplyMarkers.TryMarkerPoint(crate, Vector2.zero, out _)), Is.True);
                ClickRosterTestButton("Pause Match");
                ClickRosterTestButton("Save and End Match Session");
                ClickRosterTestButton("Confirm Match Save");
                yield return null;
                yield return null;
                command = UnityEngine.Object.FindFirstObjectByType<UnitCommand>();
                ClickRosterTestButton("Match Save Browser");
                if (GameObject.Find("Open Manual Saves").GetComponent<Button>().interactable)
                    ClickRosterTestButton("Open Manual Saves");
                ClickRosterTestButton("Continue Slot 0");
                yield return null;
                yield return null;

                var crates = command.ActiveEncounter.SupplyCrates;
                Assert.That(removed.All(original => !crates.Any(crate => crate.EntityId == original.EntityId)), Is.True);
                Assert.That(retained.All(original => crates.Single(crate => crate.EntityId == original.EntityId).ItemCount == 2), Is.True);

                static Vector3 Ground(Vector3 point)
                {
                    Assert.That(MapRoute.TryGround(MapRoute.Flat(point), out var ground), Is.True);
                    return ground;
                }

                SupplyCrate Bundle(Vector3 point)
                {
                    var crate = SupplyCrate.CreateBundle(Ground(point), InventoryCatalog.FindPickup("stamina"), 2, 1, SupplySource.Dropped);
                    ((System.Collections.Generic.List<SupplyCrate>)encounter.SupplyCrates).Add(crate);
                    return crate;
                }

                SkillResult CastArea(GrowthSkill key, Vector3 point)
                {
                    input.PressSkill(key, false);
                    return input.SubmitAimedSkill(new SkillTarget(point));
                }
            }
            finally
            {
                UnitCommand.SelectMap01RosterTest(false);
                UnitCommand.Map01RosterTestDirectoryOverride = null;
                if (Directory.Exists(folder)) Directory.Delete(folder, true);
            }
        }

        [UnityTest]
        public IEnumerator Map01FantasyAreasRemoveGroundBundlesAndTheirPickupReservations()
        {
            string folder = Path.Combine(Path.GetTempPath(), "TaskForce-FantasyGroundItems-" + Guid.NewGuid().ToString("N"));
            UnitCommand.SelectMap01RosterTest(false);
            UnitCommand.Map01RosterTestDirectoryOverride = folder;
            try
            {
                yield return SceneManager.LoadSceneAsync("Map01");
                yield return null;
                ClickRosterTestButton("Toggle Map01 roster test");
                yield return null;
                yield return null;
                var command = UnityEngine.Object.FindFirstObjectByType<UnitCommand>();
                GameObject.Find("Team Name").GetComponent<InputField>().text = "Ground items";
                ClickRosterTestButton("Map01 Test Add rifleman");
                ClickRosterTestButton("Map01 Test Add infiltration-specialist");
                ClickRosterTestButton("Leader 1");
                ClickRosterTestButton("Start combat");
                yield return null;
                yield return null;
                var encounter = command.ActiveEncounter;
                var collector = command.SquadMembers[0];
                var caster = command.SquadMembers[1];
                var input = command.GetComponent<RtsInputController>();
                var selection = command.GetComponent<UnitSelection>();
                selection.SelectSingle(caster, false);
                caster.Progression.AwardExperience(10000);
                Assert.That(command.InvestSkill(caster, GrowthSkill.W, 0), Is.EqualTo(InvestmentResult.Applied));
                Assert.That(command.InvestSkill(caster, GrowthSkill.R, 0), Is.EqualTo(InvestmentResult.Applied));
                Vector3 center = Ground(caster.transform.position + Vector3.back * 80);
                var phaseBundle = Bundle(center + Vector3.right * 12);
                var fieldBundle = Bundle(center + Vector3.right * 40);
                var outside = Bundle(center + Vector3.right * 67);
                var held = new ItemInstance(InventoryCatalog.FindPickup("stamina"));
                Assert.That(caster.Inventory.TryStore(held), Is.True);
                var armor = caster.Inventory.At(UnitInventory.ArmorSlot);
                Assert.That(armor, Is.Not.Null);

                selection.SelectSingle(collector, false);
                command.PickupSupply(phaseBundle, false);
                command.PickupSupply(fieldBundle, true);
                command.PickupSupply(outside, true);
                Assert.That(collector.SkillOrders.Pending, Is.EqualTo(3));
                Assert.That(collector.SkillOrders.ReservesSupply(phaseBundle), Is.True);
                Assert.That(collector.SkillOrders.ReservesSupply(fieldBundle), Is.True);
                selection.SelectSingle(caster, false);
                Assert.That(Cast(GrowthSkill.W, center + Vector3.up * 40), Is.EqualTo(SkillResult.InvalidTarget));
                Assert.That(phaseBundle.ItemCount, Is.EqualTo(2));
                int revision = encounter.SupplyMarkerRemovalRevision;
                Assert.That(Cast(GrowthSkill.W, center), Is.EqualTo(SkillResult.Applied));
                AssertRemoved(phaseBundle);
                Assert.That(collector.SkillOrders.Pending, Is.EqualTo(2));
                Assert.That(fieldBundle.ItemCount, Is.EqualTo(2));
                Assert.That(encounter.SupplyMarkerRemovalRevision, Is.GreaterThan(revision));

                Assert.That(Cast(GrowthSkill.R, center), Is.EqualTo(SkillResult.Applied));
                AssertRemoved(fieldBundle);
                var tickBundle = Bundle(center + Vector3.right * 35);
                yield return new WaitForSeconds(1.1f);
                AssertRemoved(tickBundle);
                Assert.That(outside.ItemCount, Is.EqualTo(2));
                Assert.That(caster.Inventory.At(UnitInventory.ArmorSlot), Is.SameAs(armor));
                Assert.That(caster.Inventory.At(0), Is.SameAs(held));

                var removed = new[] { phaseBundle.EntityId, fieldBundle.EntityId, tickBundle.EntityId };
                Assert.That(encounter.CaptureCheckpoint(out var saved, isolatedRoster: true), Is.EqualTo(CheckpointStatus.Ok));
                Assert.That(saved.entities.supplies.Select(row => Guid.ParseExact(row.id, "N")).Intersect(removed), Is.Empty);
                Assert.That(saved.squad.members[0].DeferredOrders.Select(row => row.targetWorld),
                    Is.EqualTo(new[] { outside.EntityId.ToString("N") }));

                ClickRosterTestButton("Pause Match");
                ClickRosterTestButton("Save and End Match Session");
                ClickRosterTestButton("Confirm Match Save");
                yield return null;
                yield return null;
                command = UnityEngine.Object.FindFirstObjectByType<UnitCommand>();
                ClickRosterTestButton("Match Save Browser");
                if (GameObject.Find("Open Manual Saves").GetComponent<Button>().interactable)
                    ClickRosterTestButton("Open Manual Saves");
                ClickRosterTestButton("Continue Slot 0");
                yield return null;
                yield return null;
                encounter = command.ActiveEncounter;
                caster = command.SquadMembers[1];
                Assert.That(encounter.SupplyCrates.Any(crate => removed.Contains(crate.EntityId)), Is.False);
                Assert.That(encounter.SupplyCrates.Single(crate => crate.EntityId == outside.EntityId).ItemCount, Is.EqualTo(2));
                Assert.That(caster.Inventory.At(0).InstanceId, Is.EqualTo(held.InstanceId));
                Assert.That(caster.Inventory.At(UnitInventory.ArmorSlot).InstanceId, Is.EqualTo(armor.InstanceId));

                static Vector3 Ground(Vector3 point)
                {
                    Assert.That(MapRoute.TryGround(MapRoute.Flat(point), out var ground), Is.True);
                    return ground;
                }

                SupplyCrate Bundle(Vector3 point)
                {
                    var crate = SupplyCrate.CreateBundle(Ground(point), InventoryCatalog.FindPickup("stamina"), 2, 1, SupplySource.Dropped);
                    ((System.Collections.Generic.List<SupplyCrate>)encounter.SupplyCrates).Add(crate);
                    return crate;
                }

                SkillResult Cast(GrowthSkill key, Vector3 point)
                {
                    input.PressSkill(key, false);
                    return input.SubmitAimedSkill(new SkillTarget(point));
                }

                void AssertRemoved(SupplyCrate crate)
                {
                    Assert.That(crate.ItemCount, Is.Zero);
                    Assert.That(crate.IsDestroyed, Is.True);
                    Assert.That(encounter.SupplyCrates.Contains(crate), Is.False);
                    Assert.That(SupplyMarkers.TryMarkerPoint(crate, Vector2.zero, out _), Is.False);
                    Assert.That(collector.SkillOrders.CaptureDeferred(Time.timeAsDouble)
                        .Any(order => order.targetWorld == crate.EntityId.ToString("N")), Is.False);
                }
            }
            finally
            {
                UnitCommand.SelectMap01RosterTest(false);
                UnitCommand.Map01RosterTestDirectoryOverride = null;
                if (Directory.Exists(folder)) Directory.Delete(folder, true);
            }
        }

        [UnityTest]
        public IEnumerator Map01InfiltrationPhaseUsesSharedAreaStatusAndRestoresStun()
        {
            string folder = Path.Combine(Path.GetTempPath(), "TaskForce-Map01PhaseStatus-" + Guid.NewGuid().ToString("N"));
            UnitCommand.SelectMap01RosterTest(false);
            UnitCommand.Map01RosterTestDirectoryOverride = folder;
            try
            {
                yield return SceneManager.LoadSceneAsync("Map01");
                yield return null;
                ClickRosterTestButton("Toggle Map01 roster test");
                yield return null;
                yield return null;
                var command = UnityEngine.Object.FindFirstObjectByType<UnitCommand>();
                GameObject.Find("Team Name").GetComponent<InputField>().text = "Phase status";
                ClickRosterTestButton("Map01 Test Add rifleman");
                ClickRosterTestButton("Map01 Test Add infiltration-specialist");
                ClickRosterTestButton("Leader 1");
                ClickRosterTestButton("Start combat");
                yield return null;
                yield return null;
                var encounter = command.ActiveEncounter;
                Assert.That(encounter.IsProductionSurvival && encounter.IsolatedRoleRoster, Is.True);
                var member = command.SquadMembers[1];
                var actor = member.GetComponent<Combatant>();
                var input = command.GetComponent<RtsInputController>();
                command.GetComponent<UnitSelection>().SelectSingle(member, false);
                member.Progression.AwardExperience(3000);
                var skill = command.ActiveDefinition(GrowthSkill.W);
                Assert.That(skill, Is.SameAs(ClassSkills.InfiltrationPhase));
                for (int rank = 1; rank <= 4; rank++)
                {
                    Assert.That(skill.TryGetRank(rank, out var data), Is.True);
                    Assert.That((data.AreaHealthLoss, data.Range, data.AreaRadius, data.Duration, data.Energy, data.Cooldown),
                        Is.EqualTo((500 + 500 * rank, 300f, 30f, 2d, 40, 30d)));
                }
                for (int rank = 0; rank < 3; rank++)
                    Assert.That(command.InvestSkill(member, GrowthSkill.W, rank), Is.EqualTo(InvestmentResult.Applied));

                yield return new WaitForSecondsRealtime(.15f);
                var hover = new UnityEngine.EventSystems.PointerEventData(UnityEngine.EventSystems.EventSystem.current);
                GameObject.Find("Skill W").GetComponent<UnityEngine.EventSystems.EventTrigger>().OnPointerEnter(hover);
                yield return new WaitForSecondsRealtime(.15f);
                Assert.That(GameObject.Find("Training Tooltip").GetComponent<Text>().text,
                    Does.Contain(UiText.Get("SkillInfiltrationPhaseTooltip", 300, 30, 2000, 2, 40, 30)));

                Vector3 origin = member.transform.position;
                Assert.That(MapRoute.TryGround(MapRoute.Flat(origin + Vector3.back * 80), out var center), Is.True);
                Assert.That(MapRoute.TryGround(MapRoute.Flat(origin + Vector3.back * 310), out var outOfReach), Is.True);
                var inside = SpawnGround(center + Vector3.right * 24);
                var outside = SpawnGround(center + Vector3.right * 36);
                var above = SpawnGround(center + Vector3.back * 18);
                var floorObject = new GameObject("Phase fixture upper floor") { layer = LayerMask.NameToLayer("Ground") };
                floorObject.transform.position = above.transform.position + Vector3.up * .15f;
                floorObject.AddComponent<BoxCollider>().size = new Vector3(.5f, .1f, .5f);
                var floorTag = floorObject.AddComponent<MapFloorSurface>();
                typeof(MapFloorSurface).GetField("floor", BindingFlags.Instance | BindingFlags.NonPublic).SetValue(floorTag, 2);
                Physics.SyncTransforms();
                Guid insideId = inside.WorldEntityId;
                double hp = inside.CurrentHealth;
                double mp = actor.Energy;
                Assert.That(encounter.SameSupportFloor(center, above.transform.position), Is.False);

                input.PressSkill(GrowthSkill.W, false);
                var preview = input.ReadRangePreview();
                Assert.That(preview.HasValue, Is.True);
                Assert.That((preview.Value.Distance, preview.Value.Radius), Is.EqualTo((300f, 30f)));
                Assert.That(input.HandleEscape(), Is.True);
                Assert.That(input.ReadRangePreview(), Is.Null);
                Assert.That(Cast(outOfReach), Is.EqualTo(SkillResult.InvalidTarget));
                Assert.That(Cast(center + Vector3.up * 40), Is.EqualTo(SkillResult.InvalidTarget));
                Assert.That(actor.Energy, Is.EqualTo(mp));
                Assert.That(member.SkillOrders.Read(skill, Time.timeAsDouble).Seconds, Is.Zero);

                Assert.That(Cast(center), Is.EqualTo(SkillResult.Applied));
                double now = Time.timeAsDouble;
                Assert.That(inside.CurrentHealth, Is.EqualTo(hp - 2000));
                Assert.That(inside.GameStunRemaining(now), Is.EqualTo(2).Within(.02));
                Assert.That(inside.IsStunned(now), Is.True);
                Assert.That((outside.CurrentHealth, above.CurrentHealth), Is.EqualTo((hp, hp)));
                Assert.That(outside.IsStunned(now) || above.IsStunned(now), Is.False);
                Assert.That(actor.Energy, Is.EqualTo(mp - 40));
                Assert.That(member.SkillOrders.Read(skill, now).Seconds, Is.EqualTo(30).Within(.05));
                floorObject.SetActive(false);
                UnityEngine.Object.Destroy(floorObject);
                Physics.SyncTransforms();
                Assert.That(encounter.CaptureCheckpoint(out var before, isolatedRoster: true), Is.EqualTo(CheckpointStatus.Ok));
                var saved = before.entities.monsters.Single(row => row.id == insideId.ToString("N"));
                Assert.That(saved.stun, Is.Positive);

                ClickRosterTestButton("Pause Match");
                ClickRosterTestButton("Save and End Match Session");
                ClickRosterTestButton("Confirm Match Save");
                yield return null;
                yield return null;
                command = UnityEngine.Object.FindFirstObjectByType<UnitCommand>();
                ClickRosterTestButton("Match Save Browser");
                if (GameObject.Find("Open Manual Saves").GetComponent<Button>().interactable)
                    ClickRosterTestButton("Open Manual Saves");
                ClickRosterTestButton("Continue Slot 0");
                yield return null;
                yield return null;

                encounter = command.ActiveEncounter;
                member = command.SquadMembers[1];
                actor = member.GetComponent<Combatant>();
                inside = encounter.Actors.Single(creature => creature.WorldEntityId == insideId);
                double resumedAt = Time.timeAsDouble;
                Assert.That(inside.CurrentHealth, Is.EqualTo(saved.health));
                double remaining = inside.GameStunRemaining(resumedAt);
                Assert.That(remaining, Is.EqualTo(saved.stun).Within(.5));
                Assert.That(inside.IsStunned(resumedAt + remaining - .01), Is.True);
                Assert.That(inside.IsStunned(resumedAt + remaining + .01), Is.False);
                Assert.That(actor.Energy, Is.EqualTo(mp - 40).Within(.5));
                Assert.That(member.SkillOrders.Read(skill, resumedAt).Seconds, Is.EqualTo(30).Within(.5));

                SkillResult Cast(Vector3 point)
                {
                    input.PressSkill(GrowthSkill.W, false);
                    return input.SubmitAimedSkill(new SkillTarget(point));
                }

                Combatant SpawnGround(Vector3 point)
                {
                    Assert.That(MapRoute.TryGround(MapRoute.Flat(point), out var ground), Is.True);
                    var creature = encounter.SpawnMonster(ground, Map01MonsterDesignCatalog.HunterId);
                    Assert.That(creature, Is.Not.Null);
                    creature.SetOrder(Order.Stop);
                    return creature;
                }
            }
            finally
            {
                UnitCommand.SelectMap01RosterTest(false);
                UnitCommand.Map01RosterTestDirectoryOverride = null;
                if (Directory.Exists(folder)) Directory.Delete(folder, true);
            }
        }

        [UnityTest]
        public IEnumerator Map01B4CloseContactSharesGroundCreatureDisplacementAcrossThreeRoles()
        {
            string folder = Path.Combine(Path.GetTempPath(), "TaskForce-B4CloseContact-" + Guid.NewGuid().ToString("N"));
            UnitCommand.SelectMap01RosterTest(false);
            UnitCommand.Map01RosterTestDirectoryOverride = folder;
            try
            {
                yield return SceneManager.LoadSceneAsync("Map01");
                yield return null;
                ClickRosterTestButton("Toggle Map01 roster test");
                yield return null;
                yield return null;
                var roles = new[] { ClassSkills.Rifleman, ClassSkills.MachineGunner, ClassSkills.Riot };
                GameObject.Find("Team Name").GetComponent<InputField>().text = "B4 close contact";
                foreach (string role in roles) ClickRosterTestButton("Map01 Test Add " + role);
                ClickRosterTestButton("Leader 1");
                ClickRosterTestButton("Start combat");
                yield return null;
                yield return null;

                var command = UnityEngine.Object.FindFirstObjectByType<UnitCommand>();
                Assert.That(command.Map01RosterTest, Is.True);
                var selection = command.GetComponent<UnitSelection>();
                var encounter = command.ActiveEncounter;
                var origin = new Vector3(-1050, 0, -1200);
                var monsters = new[] { "infected-standard", "infected-enhanced", "experiment-giant", "leviathan" }
                    .Select((id, i) => encounter.SpawnMonster(origin + Vector3.right * (15 + i * 4), id)).ToArray();
                for (int i = 0; i < monsters.Length; i++)
                {
                    Assert.That(monsters[i], Is.Not.Null);
                    Assert.That(monsters[i].MonsterGrade, Is.EqualTo(i + 1));
                    ConfigureStationaryFixture(monsters[i].GetComponent<UnityEngine.AI.NavMeshAgent>());
                    monsters[i].SetOrder(Order.Stop);
                }

                for (int i = 0; i < roles.Length; i++)
                {
                    var member = command.SquadMembers[i];
                    var actor = member.GetComponent<Combatant>();
                    var point = origin + Vector3.forward * (i * 20);
                    ConfigureStationaryFixture(member.Navigation.Agent);
                    Assert.That(member.Navigation.Agent.Warp(point), Is.True);
                    actor.ApplyOrder(Order.Stop, null, playerIssued: true);
                    selection.SelectSingle(member, false);
                    member.Progression.AwardExperience(100000);
                    for (int rank = 0; rank < 3; rank++)
                        Assert.That(command.InvestSkill(member, GrowthSkill.Training, rank), Is.EqualTo(InvestmentResult.Applied));

                    Place(monsters[0], point + Vector3.right * .75f);
                    yield return null;
                    AssertDistance(monsters[0], .75f);
                    Place(monsters[0], point + Vector3.right * 1.15f);
                    Place(monsters[2], point + Vector3.forward * .75f);
                    Place(monsters[3], point - Vector3.forward * .75f);
                    Assert.That(command.InvestSkill(member, GrowthSkill.Training, 3), Is.EqualTo(InvestmentResult.Applied));
                    yield return null;
                    AssertDistance(monsters[0], 1.15f);
                    AssertDistance(monsters[2], .75f);
                    AssertDistance(monsters[3], .75f);

                    Place(monsters[0], point + Vector3.right * .75f);
                    yield return null;
                    AssertDistance(monsters[0], 3.75f);
                    Place(monsters[1], point - Vector3.right * .75f);
                    yield return new WaitForSeconds(1.6f);
                    AssertDistance(monsters[1], .75f);
                    yield return new WaitForSeconds(.65f);
                    AssertDistance(monsters[1], 3.75f);

                    void AssertDistance(Combatant creature, float expected)
                    {
                        float distance = Vector2.Distance(MapRoute.Flat(creature.transform.position),
                            MapRoute.Flat(actor.transform.position));
                        Assert.That(distance, Is.EqualTo(expected).Within(.06f), roles[i] + " LV" + creature.MonsterGrade);
                    }
                }
            }
            finally
            {
                UnitCommand.SelectMap01RosterTest(false);
                UnitCommand.Map01RosterTestDirectoryOverride = null;
                if (Directory.Exists(folder)) Directory.Delete(folder, true);
            }

            static void ConfigureStationaryFixture(UnityEngine.AI.NavMeshAgent agent)
            {
                agent.radius = .1f;
                agent.obstacleAvoidanceType = UnityEngine.AI.ObstacleAvoidanceType.NoObstacleAvoidance;
            }

            static void Place(Combatant creature, Vector3 point)
            {
                Assert.That(creature.GetComponent<UnityEngine.AI.NavMeshAgent>().Warp(point), Is.True);
            }
        }

        [UnityTest]
        public IEnumerator Map01SniperQInvestsAndRestoresIndependentEffectiveStats()
        {
            string folder = Path.Combine(Path.GetTempPath(), "TaskForce-SniperQStats-" + Guid.NewGuid().ToString("N"));
            UnitCommand.SelectMap01RosterTest(false);
            UnitCommand.Map01RosterTestDirectoryOverride = folder;
            try
            {
                yield return SceneManager.LoadSceneAsync("Map01");
                yield return null;
                ClickRosterTestButton("Toggle Map01 roster test");
                yield return null;
                yield return null;
                GameObject.Find("Team Name").GetComponent<InputField>().text = "Sniper Q stats";
                ClickRosterTestButton("Map01 Test Add sniper");
                ClickRosterTestButton("Map01 Test Add sniper");
                ClickRosterTestButton("Map01 Test Add rifleman");
                ClickRosterTestButton("Leader 3");
                ClickRosterTestButton("Start combat");
                yield return null;
                yield return null;

                var command = UnityEngine.Object.FindFirstObjectByType<UnitCommand>();
                Assert.That(command.Map01RosterTest, Is.True);
                var trained = command.SquadMembers[0];
                var control = command.SquadMembers[1];
                var trainedId = trained.DeploymentMember.Id;
                var controlId = control.DeploymentMember.Id;
                var skill = ClassSkills.Resolve(ClassSkills.Sniper, GrowthSkill.Q);
                Assert.That(skill.Id, Is.EqualTo("sniper-marksmanship"));
                AssertStats(trained, control, 0);

                var hud = UnityEngine.Object.FindFirstObjectByType<PrototypeHud>();
                command.GetComponent<UnitSelection>().SelectSingle(trained, false);
                trained.Progression.AwardExperience(100000);
                long startingPoints = trained.Progression.SkillPoints;
                Assert.That(hud.ToggleSkillInvestment(), Is.True);
                yield return null;
                for (int rank = 1; rank <= 4; rank++)
                {
                    ClickRosterTestButton("Invest Q");
                    Assert.That(trained.Progression.SkillPoints, Is.EqualTo(startingPoints - rank));
                    AssertStats(trained, control, rank);
                }
                Assert.That(hud.CloseSkillInvestment(), Is.True);

                ClickRosterTestButton("Pause Match");
                ClickRosterTestButton("Save and End Match Session");
                ClickRosterTestButton("Confirm Match Save");
                yield return null;
                yield return null;
                command = UnityEngine.Object.FindFirstObjectByType<UnitCommand>();
                ClickRosterTestButton("Match Save Browser");
                if (GameObject.Find("Open Manual Saves").GetComponent<Button>().interactable)
                    ClickRosterTestButton("Open Manual Saves");
                ClickRosterTestButton("Continue Slot 0");
                yield return null;
                yield return null;

                trained = command.SquadMembers.Single(member => member.DeploymentMember.Id == trainedId);
                control = command.SquadMembers.Single(member => member.DeploymentMember.Id == controlId);
                Assert.That(trained.Progression.SkillPoints, Is.EqualTo(startingPoints - 4));
                AssertStats(trained, control, 4);
            }
            finally
            {
                UnitCommand.SelectMap01RosterTest(false);
                UnitCommand.Map01RosterTestDirectoryOverride = null;
                if (Directory.Exists(folder)) Directory.Delete(folder, true);
            }

            static void AssertStats(SquadUnit trained, SquadUnit control, int rank)
            {
                Assert.That(trained.Progression.SkillRank(GrowthSkill.Q), Is.EqualTo(rank));
                Assert.That(control.Progression.SkillRank(GrowthSkill.Q), Is.Zero);
                var baseline = control.GetComponent<Combatant>().AttackProfile;
                var current = trained.GetComponent<Combatant>().AttackProfile;
                Assert.That(baseline.CriticalChance, Is.EqualTo(.05).Within(.00001));
                Assert.That(baseline.CriticalMultiplier, Is.EqualTo(1.5).Within(.00001));
                Assert.That(current.Accuracy - baseline.Accuracy, Is.EqualTo(rank * .05).Within(.00001));
                Assert.That(Math.Clamp(current.Accuracy, 0, 1),
                    Is.EqualTo(Math.Clamp(baseline.Accuracy + rank * .05, 0, 1)).Within(.00001));
                Assert.That(current.CriticalChance - baseline.CriticalChance, Is.EqualTo(rank * .05).Within(.00001));
                Assert.That(current.CriticalMultiplier - baseline.CriticalMultiplier, Is.EqualTo(rank * 3));
            }
        }

        [UnityTest]
        public IEnumerator Map01MarksmanCriticalStatAddsDistinctBonusesAndOneAura()
        {
            string folder = Path.Combine(Path.GetTempPath(), "TaskForce-MarksmanCritical-" + Guid.NewGuid().ToString("N"));
            UnitCommand.SelectMap01RosterTest(false);
            UnitCommand.Map01RosterTestDirectoryOverride = folder;
            try
            {
                yield return SceneManager.LoadSceneAsync("Map01");
                yield return null;
                ClickRosterTestButton("Toggle Map01 roster test");
                yield return null;
                yield return null;
                GameObject.Find("Team Name").GetComponent<InputField>().text = "Critical stat";
                ClickRosterTestButton("Map01 Test Add " + DevelopmentRoleCatalog.MarksmanRoleId);
                ClickRosterTestButton("Map01 Test Add " + DevelopmentRoleCatalog.MarksmanRoleId);
                ClickRosterTestButton("Map01 Test Add rifleman");
                ClickRosterTestButton("Leader 3");
                ClickRosterTestButton("Formation Traits 1");
                while (GameObject.Find("Test trait marksman") == null &&
                    GameObject.Find("Next test traits").GetComponent<Button>().interactable)
                    ClickRosterTestButton("Next test traits");
                ClickRosterTestButton("Test trait marksman");
                ClickRosterTestButton("Close Traits");
                ClickRosterTestButton("Start combat");
                yield return null;
                yield return null;

                var command = UnityEngine.Object.FindFirstObjectByType<UnitCommand>();
                var selection = command.GetComponent<UnitSelection>();
                var input = command.GetComponent<RtsInputController>();
                var receiver = command.SquadMembers[0];
                var provider = command.SquadMembers[1];
                var actor = receiver.GetComponent<Combatant>();
                var strongerAura = provider.GetComponent<Combatant>();
                Vector3 origin = new(-1050, 0, -1200);
                Vector3 near = origin + Vector3.right * 20;
                Vector3 far = origin + Vector3.right * 85;
                Assert.That(receiver.Navigation.Agent.Warp(origin), Is.True);
                Assert.That(provider.Navigation.Agent.Warp(near), Is.True);
                Assert.That(actor.ActiveLeaderAura.CriticalChance, Is.Zero);
                Assert.That(actor.LeaderCriticalChanceStatBonus, Is.Zero);
                Assert.That(receiver.Progression.SkillRank(GrowthSkill.Q), Is.Zero);
                Assert.That(actor.AttackProfile.CriticalChance, Is.EqualTo(.15).Within(.00001));

                receiver.Progression.AwardExperience(100000);
                selection.SelectSingle(receiver, false);
                Train(receiver, GrowthSkill.Training, 4);
                Train(receiver, GrowthSkill.R, 1);
                Assert.That(actor.AttackProfile.CriticalChance, Is.EqualTo(.20).Within(.00001));

                provider.Progression.AwardExperience(100000);
                selection.SelectSingle(provider, false);
                Train(provider, GrowthSkill.R, 4);
                input.PressSkill(GrowthSkill.R, false);
                Assert.That(input.SkillInputResult, Is.EqualTo(SkillResult.Applied));
                double strongStarted = Time.timeAsDouble;
                Assert.That(actor.AttackProfile.CriticalChance, Is.EqualTo(.45).Within(.00001));
                yield return new WaitForSeconds(.45f);

                selection.SelectSingle(receiver, false);
                input.PressSkill(GrowthSkill.R, false);
                Assert.That(input.SkillInputResult, Is.EqualTo(SkillResult.Applied));
                Assert.That(actor.AttackProfile.CriticalChance, Is.EqualTo(.45).Within(.00001));
                Assert.That(provider.Navigation.Agent.Warp(far), Is.True);
                Assert.That(actor.AttackProfile.CriticalChance, Is.EqualTo(.30).Within(.00001));
                Assert.That(provider.Navigation.Agent.Warp(near), Is.True);
                Assert.That(actor.AttackProfile.CriticalChance, Is.EqualTo(.45).Within(.00001));

                double strongExpires = strongStarted + 15;
                Assert.That(strongerAura.ReceivedMarksmanAuraAt(strongExpires + .1), Is.EqualTo(.10).Within(.00001));
                Assert.That(actor.EffectiveCriticalChanceAt(strongExpires + .1), Is.EqualTo(.30).Within(.00001));
                Assert.That(actor.EffectiveCriticalChanceAt(Time.timeAsDouble + 15.1), Is.EqualTo(.20).Within(.00001));

                void Train(SquadUnit unit, GrowthSkill slot, int ranks)
                {
                    for (int rank = 0; rank < ranks; rank++)
                        Assert.That(command.InvestSkill(unit, slot, rank), Is.EqualTo(InvestmentResult.Applied));
                }
            }
            finally
            {
                UnitCommand.SelectMap01RosterTest(false);
                UnitCommand.Map01RosterTestDirectoryOverride = null;
                if (Directory.Exists(folder)) Directory.Delete(folder, true);
            }
        }

        [UnityTest]
        public IEnumerator Map01CatalogObserverReadsScoutStealthAndSniperGhillie()
        {
            string folder = Path.Combine(Path.GetTempPath(), "TaskForce-GhillieObserver-" + Guid.NewGuid().ToString("N"));
            UnitCommand.SelectMap01RosterTest(false);
            UnitCommand.Map01RosterTestDirectoryOverride = folder;
            try
            {
                yield return SceneManager.LoadSceneAsync("Map01");
                yield return null;
                ClickRosterTestButton("Toggle Map01 roster test");
                yield return null;
                yield return null;
                GameObject.Find("Team Name").GetComponent<InputField>().text = "Observer test";
                ClickRosterTestButton("Map01 Test Add scout");
                ClickRosterTestButton("Map01 Test Add sniper");
                ClickRosterTestButton("Leader 1");
                ClickRosterTestButton("Start combat");
                yield return null;
                yield return null;

                var command = UnityEngine.Object.FindFirstObjectByType<UnitCommand>();
                Assert.That(command.Map01RosterTest, Is.True);
                var selection = command.GetComponent<UnitSelection>();
                var scout = command.SquadMembers[0];
                var sniper = command.SquadMembers[1];
                var scoutActor = scout.GetComponent<Combatant>();
                var sniperActor = sniper.GetComponent<Combatant>();
                var origin = new Vector3(-1050, 0, -1200);
                Assert.That(scout.Navigation.Agent.Warp(origin), Is.True);
                Assert.That(sniper.Navigation.Agent.Warp(origin + Vector3.forward), Is.True);

                selection.SelectSingle(scout, false);
                Train(scout, 2);
                var input = command.GetComponent<RtsInputController>();
                input.ToggleSkillPanel();
                input.PressSkill(GrowthSkill.W, false);
                Assert.That(input.SkillInputResult, Is.EqualTo(SkillResult.Applied));
                selection.SelectSingle(sniper, false);
                Train(sniper, 3);
                command.ToggleProneSelected();
                scoutActor.ApplyOrder(Order.Stop, null, playerIssued: true);
                sniperActor.ApplyOrder(Order.Stop, null, playerIssued: true);

                var encounter = command.ActiveEncounter;
                var far = origin + Vector3.right * 51;
                var hound = encounter.SpawnMonster(far, "mutant-hound");
                Assert.That(hound, Is.Not.Null);
                hound.SetOrder(Order.Stop);
                Assert.That(hound.StealthDetectionRadius, Is.EqualTo(50));
                yield return null;
                AssertVisibility(false);

                var near = origin + Vector3.right * 49;
                Assert.That(hound.GetComponent<UnityEngine.AI.NavMeshAgent>().Warp(near), Is.True);
                yield return null;
                AssertVisibility(true);

                Assert.That(hound.GetComponent<UnityEngine.AI.NavMeshAgent>().Warp(far), Is.True);
                yield return null;
                AssertVisibility(false);
                command.ToggleProneSelected();
                Assert.That(sniperActor.IsVisibleToWaveObservers(Time.timeAsDouble), Is.True);
                Assert.That(scoutActor.IsVisibleToWaveObservers(Time.timeAsDouble), Is.False);

                void Train(SquadUnit unit, int ranks)
                {
                    unit.Progression.AwardExperience(100000);
                    for (int rank = 0; rank < ranks; rank++)
                        Assert.That(command.InvestSkill(unit, GrowthSkill.Training, rank), Is.EqualTo(InvestmentResult.Applied));
                }

                void AssertVisibility(bool expected)
                {
                    double now = Time.timeAsDouble;
                    Assert.That(scoutActor.IsConcealed(now), Is.True, "Scout toggle");
                    Assert.That(sniperActor.GhillieSuitActive(now), Is.True, "Sniper ghillie state");
                    Assert.That(scoutActor.IsVisibleToWaveObservers(now), Is.EqualTo(expected), "Scout observer result");
                    Assert.That(sniperActor.IsVisibleToWaveObservers(now), Is.EqualTo(expected), "Sniper observer result");
                }
            }
            finally
            {
                UnitCommand.SelectMap01RosterTest(false);
                UnitCommand.Map01RosterTestDirectoryOverride = null;
                if (Directory.Exists(folder)) Directory.Delete(folder, true);
            }
        }

        [UnityTest]
        public IEnumerator Map01DisruptionCausesCreatureContactHealthLossUntilExpiry()
        {
            string folder = Path.Combine(Path.GetTempPath(), "TaskForce-CreatureContact-" + Guid.NewGuid().ToString("N"));
            UnitCommand.SelectMap01RosterTest(false);
            UnitCommand.Map01RosterTestDirectoryOverride = folder;
            try
            {
                yield return SceneManager.LoadSceneAsync("Map01");
                yield return null;
                ClickRosterTestButton("Toggle Map01 roster test");
                yield return null;
                yield return null;
                var command = UnityEngine.Object.FindFirstObjectByType<UnitCommand>();
                Assert.That(command.Map01RosterTest, Is.True);
                GameObject.Find("Team Name").GetComponent<InputField>().text = "Creature contact";
                ClickRosterTestButton("Map01 Test Add electronic-warfare-specialist");
                ClickRosterTestButton("Leader 1");
                ClickRosterTestButton("Start combat");
                yield return null;
                yield return null;

                var encounter = command.ActiveEncounter;
                var member = command.SquadMembers.Single();
                command.GetComponent<UnitSelection>().SelectSingle(member, false);
                member.Progression.AwardExperience(10000);
                Assert.That(command.InvestSkill(member, GrowthSkill.R, 0), Is.EqualTo(InvestmentResult.Applied));

                Vector3 point = member.transform.position + Vector3.back * 35;
                var first = Spawn(point, "infected-standard");
                var second = Spawn(point + Vector3.right * .45f, "infected-enhanced");
                Assert.That(Vector3.Distance(first.transform.position, second.transform.position),
                    Is.LessThan(Mathf.Min(first.AttackRange, second.AttackRange)));
                double firstHp = first.Health, secondHp = second.Health;
                yield return null;
                Assert.That(first.Health, Is.EqualTo(firstHp));
                Assert.That(second.Health, Is.EqualTo(secondHp));

                var input = command.GetComponent<RtsInputController>();
                input.PressSkill(GrowthSkill.R, false);
                Assert.That(input.SkillInputResult, Is.EqualTo(SkillResult.Applied));
                double now = Time.timeAsDouble;
                Assert.That(first.CreatureDisruptionAt(now).SpeedBonus, Is.EqualTo(.2).Within(.001));
                yield return new WaitForSeconds(1.75f);
                Assert.That(first.Health, Is.LessThan(firstHp));
                Assert.That(second.Health, Is.LessThan(secondHp));
                Assert.That(first.CreatureDisruptionAt(Time.timeAsDouble).Remaining, Is.Positive);

                yield return new WaitForSeconds(1.4f);
                Assert.That(first.Alive && second.Alive, Is.True);
                Assert.That(first.HasDisruptedCreatureRival(second, Time.timeAsDouble), Is.False);
                firstHp = first.Health;
                secondHp = second.Health;
                yield return new WaitForSeconds(1.4f);
                Assert.That(first.Health, Is.EqualTo(firstHp));
                Assert.That(second.Health, Is.EqualTo(secondHp));

                Combatant Spawn(Vector3 position, string definition)
                {
                    Assert.That(MapRoute.TryGround(MapRoute.Flat(position), out var ground), Is.True);
                    var creature = encounter.SpawnMonster(ground, definition);
                    Assert.That(creature, Is.Not.Null, definition);
                    creature.SetOrder(Order.Stop);
                    return creature;
                }
            }
            finally
            {
                UnitCommand.SelectMap01RosterTest(false);
                UnitCommand.Map01RosterTestDirectoryOverride = null;
                if (Directory.Exists(folder)) Directory.Delete(folder, true);
            }
        }

        [UnityTest]
        public IEnumerator Map01DisruptionLinksDifferentCreatureGradesUntilEitherEffectEnds()
        {
            string folder = Path.Combine(Path.GetTempPath(), "TaskForce-CreatureRivalry-" + Guid.NewGuid().ToString("N"));
            UnitCommand.SelectMap01RosterTest(false);
            UnitCommand.Map01RosterTestDirectoryOverride = folder;
            try
            {
                yield return SceneManager.LoadSceneAsync("Map01");
                yield return null;
                ClickRosterTestButton("Toggle Map01 roster test");
                yield return null;
                yield return null;
                var command = UnityEngine.Object.FindFirstObjectByType<UnitCommand>();
                Assert.That(command.Map01RosterTest, Is.True);
                GameObject.Find("Team Name").GetComponent<InputField>().text = "Creature rivalry";
                ClickRosterTestButton("Map01 Test Add electronic-warfare-specialist");
                ClickRosterTestButton("Leader 1");
                ClickRosterTestButton("Start combat");
                yield return null;
                yield return null;

                var encounter = command.ActiveEncounter;
                var member = command.SquadMembers.Single();
                command.GetComponent<UnitSelection>().SelectSingle(member, false);
                member.Progression.AwardExperience(10000);
                Assert.That(command.InvestSkill(member, GrowthSkill.R, 0), Is.EqualTo(InvestmentResult.Applied));
                Vector3 origin = member.transform.position;
                var first = Spawn(Vector3.back * 35, "infected-standard");
                var second = Spawn(Vector3.back * 55, "infected-enhanced");
                var unaffected = Spawn(Vector3.right * 124, "infected-standard");
                Guid[] ids = new[] { first, second, unaffected }.Select(creature => creature.WorldEntityId).ToArray();
                Assert.That((first.MonsterGrade, second.MonsterGrade), Is.EqualTo((1, 2)));
                Assert.That(first.Monster.Id, Is.Not.EqualTo(second.Monster.Id));
                Assert.That(first.HasDisruptedCreatureRival(second, Time.timeAsDouble), Is.False);

                var input = command.GetComponent<RtsInputController>();
                input.PressSkill(GrowthSkill.R, false);
                Assert.That(input.SkillInputResult, Is.EqualTo(SkillResult.Applied));
                encounter.AddTestFlare(first.transform.position);
                yield return null;
                yield return null;

                AssertRivalries(Time.timeAsDouble);
                double now = Time.timeAsDouble;
                var view = first.CreatureDisruptionAt(now);
                Assert.That(second.CreatureDisruptionAt(now).Remaining, Is.EqualTo(view.Remaining));
                Assert.That(encounter.PresentedCreatureDisruption(first, now),
                    Is.EqualTo(UiText.Get("DisplayCreatureRivalry", view.Remaining, view.SpeedBonus * 100)));

                ClickRosterTestButton("Pause Match");
                ClickRosterTestButton("Save and End Match Session");
                ClickRosterTestButton("Confirm Match Save");
                yield return null;
                yield return null;
                command = UnityEngine.Object.FindFirstObjectByType<UnitCommand>();
                ClickRosterTestButton("Match Save Browser");
                if (GameObject.Find("Open Manual Saves").GetComponent<Button>().interactable)
                    ClickRosterTestButton("Open Manual Saves");
                ClickRosterTestButton("Continue Slot 0");
                yield return null;
                yield return null;

                encounter = command.ActiveEncounter;
                first = Restored(ids[0]);
                second = Restored(ids[1]);
                unaffected = Restored(ids[2]);
                now = Time.timeAsDouble;
                AssertRivalries(now);

                // Separate the expiry times in this fixture without changing the skill's duration data.
                double firstRemaining = first.CreatureDisruptionAt(now).Remaining;
                second.ApplyCreatureDisruption(firstRemaining / 2, second.CreatureDisruptionAt(now).SpeedBonus, now);
                double afterSecondExpired = now + firstRemaining * .75;
                Assert.That(first.CreatureDisruptionAt(afterSecondExpired).Remaining, Is.Positive);
                Assert.That(second.CreatureDisruptionAt(afterSecondExpired).Remaining, Is.Zero);
                Assert.That(first.HasDisruptedCreatureRival(second, afterSecondExpired), Is.False);
                Assert.That(second.HasDisruptedCreatureRival(first, afterSecondExpired), Is.False);

                Combatant Restored(Guid id) => encounter.Actors.Single(actor => actor.WorldEntityId == id);

                Combatant Spawn(Vector3 offset, string definition)
                {
                    Assert.That(MapRoute.TryGround(MapRoute.Flat(origin + offset), out var ground), Is.True);
                    var creature = encounter.SpawnMonster(ground, definition);
                    Assert.That(creature, Is.Not.Null, definition);
                    creature.SetOrder(Order.Stop);
                    Assert.That(encounter.SameSupportFloor(origin, creature.transform.position), Is.True);
                    return creature;
                }

                void AssertRivalries(double time)
                {
                    Assert.That(first.HasDisruptedCreatureRival(second, time), Is.True);
                    Assert.That(second.HasDisruptedCreatureRival(first, time), Is.True);
                    Assert.That(first.HasDisruptedCreatureRival(first, time), Is.False);
                    Assert.That(unaffected.CreatureDisruptionAt(time).Remaining, Is.Zero);
                    Assert.That(first.HasDisruptedCreatureRival(unaffected, time), Is.False);
                }
            }
            finally
            {
                UnitCommand.SelectMap01RosterTest(false);
                UnitCommand.Map01RosterTestDirectoryOverride = null;
                if (Directory.Exists(folder)) Directory.Delete(folder, true);
            }
        }

        [UnityTest]
        public IEnumerator Map01CreatureDisruptionSavesOnlyTimedGameState()
        {
            string folder = Path.Combine(Path.GetTempPath(), "TaskForce-Map01Disruption-" + Guid.NewGuid().ToString("N"));
            UnitCommand.SelectMap01RosterTest(false);
            UnitCommand.Map01RosterTestDirectoryOverride = folder;
            try
            {
                yield return SceneManager.LoadSceneAsync("Map01");
                yield return null;
                ClickRosterTestButton("Toggle Map01 roster test");
                yield return null;
                yield return null;
                var command = UnityEngine.Object.FindFirstObjectByType<UnitCommand>();
                GameObject.Find("Team Name").GetComponent<InputField>().text = "Creature disruption";
                ClickRosterTestButton("Map01 Test Add rifleman");
                ClickRosterTestButton("Map01 Test Add electronic-warfare-specialist");
                ClickRosterTestButton("Leader 1");
                ClickRosterTestButton("Start combat");
                yield return null;
                yield return null;

                var encounter = command.ActiveEncounter;
                Assert.That(encounter.IsProductionSurvival && encounter.IsolatedRoleRoster, Is.True);
                var member = command.SquadMembers[1];
                var actor = member.GetComponent<Combatant>();
                var input = command.GetComponent<RtsInputController>();
                command.GetComponent<UnitSelection>().SelectSingle(member, false);
                member.Progression.AwardExperience(100000);
                for (int rank = 0; rank < 2; rank++)
                    Assert.That(command.InvestSkill(member, GrowthSkill.Q, rank), Is.EqualTo(InvestmentResult.Applied));
                var skill = command.ActiveDefinition(GrowthSkill.R);
                for (int rank = 0; rank < 4; rank++)
                {
                    Assert.That(command.InvestSkill(member, GrowthSkill.R, rank), Is.EqualTo(InvestmentResult.Applied));
                    Assert.That(skill.TryGetRank(rank + 1, out var data), Is.True);
                    Assert.That(data.Duration, Is.EqualTo(3 + rank));
                    Assert.That(data.CreatureActionSpeedBonus, Is.EqualTo(.20 + .05 * rank).Within(.00001));
                }

                Assert.That(skill.TryRank(member.Progression, out var learned), Is.True);
                Assert.That(actor.CreatureDisruptionRadius(learned), Is.EqualTo(75));
                for (int rank = 0; rank < 4; rank++)
                    Assert.That(command.InvestSkill(member, GrowthSkill.Training, rank), Is.EqualTo(InvestmentResult.Applied));
                Assert.That(actor.CreatureDisruptionRadius(learned), Is.EqualTo(100));
                yield return new WaitForSecondsRealtime(.15f);
                var hover = new UnityEngine.EventSystems.PointerEventData(UnityEngine.EventSystems.EventSystem.current);
                GameObject.Find("Skill R").GetComponent<UnityEngine.EventSystems.EventTrigger>().OnPointerEnter(hover);
                yield return new WaitForSecondsRealtime(.15f);
                Assert.That(GameObject.Find("Training Tooltip").GetComponent<Text>().text,
                    Does.Contain(UiText.Get("SkillCreatureDisruptionTooltip", 100, 6, 35, 90, 180)));

                Vector3 origin = member.transform.position;
                var creatures = new[]
                {
                    SpawnGround(Vector3.back * 35, "infected-standard"),
                    SpawnGround(Vector3.back * 60, "infected-enhanced"),
                    SpawnGround(Vector3.right * 82, Map01MonsterDesignCatalog.HunterId),
                    SpawnGround(Vector3.right * 95, Map01MonsterDesignCatalog.TitanId)
                };
                var outside = SpawnGround(Vector3.right * 124, "infected-standard");
                var ids = creatures.Select(creature => creature.WorldEntityId).ToArray();
                var startHp = creatures.Select(creature => creature.CurrentHealth).ToArray();
                var startMp = creatures.Select(creature => creature.MonsterManaStatus.Current).ToArray();
                double mp = actor.Energy;
                input.PressSkill(GrowthSkill.R, false);
                Assert.That(input.SkillInputResult, Is.EqualTo(SkillResult.Applied));
                double now = Time.timeAsDouble;
                Assert.That(actor.Energy, Is.EqualTo(mp - 90));
                Assert.That(member.SkillOrders.Read(skill, now).Seconds, Is.EqualTo(180).Within(.05));
                Assert.That(creatures.Select(creature => creature.CurrentHealth), Is.EqualTo(startHp));
                Assert.That(creatures.Select(creature => creature.MonsterManaStatus.Current), Is.EqualTo(startMp));
                Assert.That(outside.CreatureDisruptionAt(now).Remaining, Is.Zero);
                foreach (var creature in creatures)
                {
                    Assert.That(creature.CreatureDisruptionAt(now), Is.EqualTo((6d, .35d)));
                    Assert.That(creature.CanReceiveCreatureDisruption(.20, now), Is.False);
                }

                yield return null;
                if (encounter.PresentedCreatureDisruption(creatures[0], Time.timeAsDouble) == null)
                {
                    encounter.AddTestFlare(creatures[0].transform.position);
                    yield return null;
                    yield return null;
                }
                Assert.That(encounter.PresentedCreatureDisruption(creatures[0], Time.timeAsDouble), Is.Not.Null);
                Assert.That(encounter.CaptureCheckpoint(out var before, isolatedRoster: true), Is.EqualTo(CheckpointStatus.Ok));
                var saved = before.entities.monsters.Single(row => row.id == ids[3].ToString("N")).disruption;
                Assert.That(saved.duration, Is.EqualTo(6));

                ClickRosterTestButton("Pause Match");
                ClickRosterTestButton("Save and End Match Session");
                ClickRosterTestButton("Confirm Match Save");
                yield return null;
                yield return null;
                command = UnityEngine.Object.FindFirstObjectByType<UnitCommand>();
                ClickRosterTestButton("Match Save Browser");
                if (GameObject.Find("Open Manual Saves").GetComponent<Button>().interactable)
                    ClickRosterTestButton("Open Manual Saves");
                ClickRosterTestButton("Continue Slot 0");
                yield return null;
                yield return null;

                encounter = command.ActiveEncounter;
                member = command.SquadMembers[1];
                actor = member.GetComponent<Combatant>();
                double resumedAt = Time.timeAsDouble;
                Assert.That(actor.Energy, Is.EqualTo(mp - 90).Within(.5));
                Assert.That(member.SkillOrders.Read(skill, resumedAt).Seconds, Is.EqualTo(180).Within(.5));
                foreach (var id in ids)
                {
                    var restored = encounter.Actors.Single(creature => creature.WorldEntityId == id);
                    var effect = restored.CreatureDisruptionAt(resumedAt);
                    Assert.That(effect.Remaining, Is.EqualTo(saved.remaining).Within(.5));
                    Assert.That(effect.SpeedBonus, Is.EqualTo(.35));
                    Assert.That(restored.CreatureDisruptionAt(resumedAt + effect.Remaining + .01), Is.EqualTo((0d, 0d)));
                    Assert.That(encounter.PresentedCreatureDisruption(restored, resumedAt + effect.Remaining + .01), Is.Null);
                }

                Combatant SpawnGround(Vector3 offset, string definition)
                {
                    Assert.That(MapRoute.TryGround(MapRoute.Flat(origin + offset), out var ground), Is.True);
                    var creature = encounter.SpawnMonster(ground, definition);
                    Assert.That(creature, Is.Not.Null, definition);
                    creature.SetOrder(Order.Stop);
                    Assert.That(encounter.SameSupportFloor(origin, creature.transform.position), Is.True, definition);
                    return creature;
                }
            }
            finally
            {
                UnitCommand.SelectMap01RosterTest(false);
                UnitCommand.Map01RosterTestDirectoryOverride = null;
                if (Directory.Exists(folder)) Directory.Delete(folder, true);
            }
        }

        [UnityTest]
        public IEnumerator Map01RevivalReservationSurvivesContinueAndReleasesOnCancel()
        {
            string folder = Path.Combine(Path.GetTempPath(), "TaskForce-Map01RevivalReservation-" + Guid.NewGuid().ToString("N"));
            UnitCommand.SelectMap01RosterTest(false);
            UnitCommand.Map01RosterTestDirectoryOverride = folder;
            try
            {
                yield return SceneManager.LoadSceneAsync("Map01");
                yield return null;
                ClickRosterTestButton("Toggle Map01 roster test");
                yield return null;
                yield return null;
                var command = UnityEngine.Object.FindFirstObjectByType<UnitCommand>();
                GameObject.Find("Team Name").GetComponent<InputField>().text = "Revival reservation";
                ClickRosterTestButton("Map01 Test Add medic");
                ClickRosterTestButton("Map01 Test Add medic");
                ClickRosterTestButton("Map01 Test Add mortar-specialist");
                ClickRosterTestButton("Leader 1");
                ClickRosterTestButton("Start combat");
                yield return null;
                yield return null;

                var encounter = command.ActiveEncounter;
                Assert.That(encounter.IsProductionSurvival && encounter.IsolatedRoleRoster, Is.True);
                var first = command.SquadMembers[0];
                var second = command.SquadMembers[1];
                var fallen = command.SquadMembers[2];
                var corpse = fallen.GetComponent<Combatant>();
                var skill = ClassSkills.Resurrection;
                var origin = new Vector3(-1050, 0, -1200);
                Assert.That(fallen.Navigation.TrySpawnPosition(origin, 3, out var corpsePoint), Is.True);
                Assert.That(first.Navigation.TrySpawnPosition(corpsePoint + Vector3.back * .6f, 1, out var firstPoint), Is.True);
                Assert.That(second.Navigation.TrySpawnPosition(corpsePoint + Vector3.right * .6f, 1, out var secondPoint), Is.True);
                Assert.That(first.Navigation.Agent.Warp(firstPoint), Is.True);
                Assert.That(second.Navigation.Agent.Warp(secondPoint), Is.True);
                Assert.That(fallen.Navigation.Agent.Warp(corpsePoint), Is.True);
                foreach (var unit in new[] { first, second })
                {
                    Select(unit);
                    unit.Progression.AwardExperience(3000);
                    Assert.That(command.InvestSkill(unit, GrowthSkill.R, 0), Is.EqualTo(InvestmentResult.Applied));
                }
                Select(fallen);
                fallen.Progression.AwardExperience(900);
                Assert.That(command.InvestSkill(fallen, GrowthSkill.Training, 0), Is.EqualTo(InvestmentResult.Applied));
                var box = new ItemInstance(ItemDefinition.MagazineBox);
                Assert.That(fallen.Inventory.TryStore(box), Is.True);
                var boxId = box.InstanceId;
                var armorId = fallen.Inventory.At(UnitInventory.ArmorSlot).InstanceId;
                string fallenId = fallen.UnitId;
                var level = fallen.Progression.Level;
                var sp = fallen.Progression.SkillPoints;
                corpse.ReceiveDirectHealthDamage(corpse.CurrentHealth + 1, allowLastStand: false);
                Assert.That(corpse.IsSquadCorpse, Is.True, $"Health={corpse.CurrentHealth}, role={corpse.ClassRole}");
                Assert.That(corpse.CanRevive, Is.True, corpse.transform.position.ToString("F4"));

                Select(first);
                Assert.That(command.RecoverCorpse(corpse, false), Is.EqualTo(SkillResult.Applied));
                Assert.That(first.Inventory.At(0).InstanceId, Is.EqualTo(boxId));
                Assert.That(Cast(first), Is.EqualTo(SkillResult.Preparing));
                Assert.That(Cast(second), Is.EqualTo(SkillResult.InvalidTarget));
                Assert.That(second.SkillOrders.Pending, Is.Zero);
                Select(first);
                yield return new WaitForSecondsRealtime(.25f);
                Assert.That(encounter.CaptureCheckpoint(out var before, isolatedRoster: true), Is.EqualTo(CheckpointStatus.Ok));
                var cast = before.squad.members[0].DeferredOrders.Single();
                Assert.That(cast.targetUnit, Is.EqualTo(fallenId));
                Assert.That(cast.remaining, Is.InRange(0.1, 3.95));

                ClickRosterTestButton("Pause Match");
                ClickRosterTestButton("Save and End Match Session");
                ClickRosterTestButton("Confirm Match Save");
                yield return null;
                yield return null;
                command = UnityEngine.Object.FindFirstObjectByType<UnitCommand>();
                ClickRosterTestButton("Match Save Browser");
                if (GameObject.Find("Open Manual Saves").GetComponent<Button>().interactable)
                    ClickRosterTestButton("Open Manual Saves");
                ClickRosterTestButton("Continue Slot 0");
                yield return null;
                yield return null;

                encounter = command.ActiveEncounter;
                first = command.SquadMembers[0];
                second = command.SquadMembers[1];
                fallen = command.SquadMembers[2];
                corpse = fallen.GetComponent<Combatant>();
                var healer = second.GetComponent<Combatant>();
                var otherHealer = first.GetComponent<Combatant>();
                Assert.That(encounter.CaptureCheckpoint(out var restored, isolatedRoster: true), Is.EqualTo(CheckpointStatus.Ok));
                var resumed = restored.squad.members[0].DeferredOrders.Single();
                Assert.That(resumed.remaining, Is.EqualTo(cast.remaining).Within(.5));
                Assert.That(resumed.targetUnit, Is.EqualTo(fallenId));
                double beforeCancel = otherHealer.Energy;
                double beforeSecond = healer.Energy;
                Assert.That(Cast(second), Is.EqualTo(SkillResult.InvalidTarget));
                Assert.That(healer.Energy, Is.EqualTo(beforeSecond));
                Assert.That(second.SkillOrders.Read(skill, Time.timeAsDouble).Seconds, Is.Zero);

                Select(first);
                Assert.That(command.GetComponent<RtsInputController>().HandleEscape(), Is.True);
                Assert.That(first.SkillOrders.Pending, Is.Zero);
                Assert.That(otherHealer.Energy, Is.EqualTo(beforeCancel));
                Assert.That(first.SkillOrders.Read(skill, Time.timeAsDouble).Seconds, Is.Zero);
                Assert.That(Cast(second), Is.EqualTo(SkillResult.Preparing));
                double now = Time.timeAsDouble;
                second.SkillOrders.Advance(now + 4.01);
                Assert.That(corpse.CurrentHealth, Is.EqualTo(corpse.Maximum * .25));
                Assert.That((corpse.Energy, corpse.Shield, fallen.Navigation.SprintPercent), Is.EqualTo((0d, 0d, 100)));
                Assert.That((fallen.UnitId, fallen.Progression.Level, fallen.Progression.SkillPoints),
                    Is.EqualTo((fallenId, level, sp)));
                Assert.That(fallen.Inventory.At(UnitInventory.ArmorSlot).InstanceId, Is.EqualTo(armorId));
                Assert.That(fallen.Inventory.At(0), Is.Null);
                Assert.That(first.Inventory.At(0).InstanceId, Is.EqualTo(boxId));
                Assert.That(healer.Energy, Is.EqualTo(beforeSecond - 80));
                Assert.That(second.SkillOrders.Read(skill, now + 4.01).Seconds, Is.EqualTo(180).Within(.05));
                Assert.That(Cast(first), Is.EqualTo(SkillResult.InvalidTarget));

                void Select(SquadUnit unit) => command.GetComponent<UnitSelection>().SelectSingle(unit, false);
                SkillResult Cast(SquadUnit caster)
                {
                    Select(caster);
                    var input = command.GetComponent<RtsInputController>();
                    input.PressSkill(GrowthSkill.R, false);
                    return input.SubmitAimedSkill(new SkillTarget(default, corpse));
                }
            }
            finally
            {
                UnitCommand.SelectMap01RosterTest(false);
                UnitCommand.Map01RosterTestDirectoryOverride = null;
                if (Directory.Exists(folder)) Directory.Delete(folder, true);
            }
        }

        [UnityTest]
        public IEnumerator Map01NeutralSupportSummonsAheadWithoutMovingAndKeepsSavedOwnership()
        {
            string folder = Path.Combine(Path.GetTempPath(), "TaskForce-FrontSupport-" + Guid.NewGuid().ToString("N"));
            UnitCommand.SelectMap01RosterTest(false);
            UnitCommand.Map01RosterTestDirectoryOverride = folder;
            try
            {
                yield return SceneManager.LoadSceneAsync("Map01");
                yield return null;
                ClickRosterTestButton("Toggle Map01 roster test");
                yield return null;
                yield return null;
                var command = UnityEngine.Object.FindFirstObjectByType<UnitCommand>();
                GameObject.Find("Team Name").GetComponent<InputField>().text = "Front support";
                ClickRosterTestButton("Map01 Test Add tank-crew");
                ClickRosterTestButton("Map01 Test Add uav-operator");
                ClickRosterTestButton("Leader 1");
                ClickRosterTestButton("Start combat");
                yield return null;
                yield return null;

                var tankOwner = command.SquadMembers[0];
                var reconOwner = command.SquadMembers[1];
                var input = command.GetComponent<RtsInputController>();
                var selection = command.GetComponent<UnitSelection>();
                var encounter = command.ActiveEncounter;
                Vector3 camp = Map01Probe.CampfirePad;
                Assert.That(tankOwner.Navigation.TrySpawnPosition(camp + Vector3.back * 3, .6f, out var first), Is.True);
                Assert.That(reconOwner.Navigation.TrySpawnPosition(camp + Vector3.right * 8, .6f, out var second), Is.True);
                Assert.That(tankOwner.Navigation.Agent.Warp(first), Is.True);
                Assert.That(reconOwner.Navigation.Agent.Warp(second), Is.True);
                tankOwner.transform.rotation = Quaternion.identity;
                reconOwner.transform.rotation = Quaternion.LookRotation(Vector3.forward);
                Physics.SyncTransforms();
                Assert.That(encounter.TrySupportSummonPoint(tankOwner, Time.timeAsDouble, out var tankPoint), Is.True);

                foreach (var unit in command.SquadMembers)
                {
                    unit.Progression.AwardExperience(3000);
                    selection.SelectSingle(unit, false);
                    Assert.That(command.InvestSkill(unit, GrowthSkill.W, 0), Is.EqualTo(InvestmentResult.Applied));
                }
                selection.SelectSingle(tankOwner, false);
                var tankActor = tankOwner.GetComponent<Combatant>();
                var blocker = GameObject.CreatePrimitive(PrimitiveType.Cube);
                blocker.transform.position = tankPoint + Vector3.up * .5f;
                Physics.SyncTransforms();
                double energy = tankActor.Energy;
                input.PressSkill(GrowthSkill.W, false);
                Assert.That(input.SkillInputResult, Is.Not.EqualTo(SkillResult.Applied));
                Assert.That(tankActor.Energy, Is.EqualTo(energy));
                Assert.That(encounter.TankSupportFor(tankOwner), Is.Null);
                blocker.SetActive(false);
                UnityEngine.Object.Destroy(blocker);
                Physics.SyncTransforms();
                input.PressSkill(GrowthSkill.W, false);
                Assert.That(input.SkillInputResult, Is.EqualTo(SkillResult.Applied));
                var support = encounter.TankSupportFor(tankOwner);
                Assert.That(support.transform.position, Is.EqualTo(tankPoint));
                Assert.That(tankOwner.Navigation.HasDestination, Is.False);
                Assert.That(tankActor.Energy, Is.LessThan(energy));
                Assert.That(Vector3.Dot(tankOwner.transform.forward, tankPoint - first), Is.GreaterThan(0));
                energy = tankActor.Energy;
                input.PressSkill(GrowthSkill.W, false);
                Assert.That(tankActor.Energy, Is.EqualTo(energy));
                Assert.That(encounter.TankSupportFor(tankOwner), Is.SameAs(support));

                selection.SelectSingle(reconOwner, false);
                Assert.That(encounter.TrySupportSummonPoint(reconOwner, Time.timeAsDouble, out var reconPoint), Is.True);
                input.PressSkill(GrowthSkill.W, false);
                Assert.That(input.SkillInputResult, Is.EqualTo(SkillResult.Applied));
                Assert.That(reconOwner.Navigation.HasDestination, Is.False);
                var markers = new System.Collections.Generic.List<(Guid Id, SquadUnit Owner, Vector3 Position, float Radius, double Remaining)>();
                encounter.ReadStaticSupportDetails(markers, Time.timeAsDouble);
                Assert.That(markers.Single().Owner, Is.SameAs(reconOwner));
                Assert.That(markers.Single().Position, Is.EqualTo(reconPoint));
                Assert.That(Vector3.Dot(reconOwner.transform.forward, reconPoint - second), Is.GreaterThan(0));
                Guid supportId = support.EntityId;
                Guid markerId = markers.Single().Id;

                ClickRosterTestButton("Pause Match");
                ClickRosterTestButton("Save and End Match Session");
                ClickRosterTestButton("Confirm Match Save");
                yield return null;
                yield return null;
                command = UnityEngine.Object.FindFirstObjectByType<UnitCommand>();
                ClickRosterTestButton("Match Save Browser");
                if (GameObject.Find("Open Manual Saves").GetComponent<Button>().interactable)
                    ClickRosterTestButton("Open Manual Saves");
                ClickRosterTestButton("Continue Slot 0");
                yield return null;
                yield return null;
                encounter = command.ActiveEncounter;
                Assert.That(encounter, Is.Not.Null);
                Assert.That(encounter.TankSupportFor(command.SquadMembers[0]).EntityId, Is.EqualTo(supportId));
                encounter.ReadStaticSupportDetails(markers, Time.timeAsDouble);
                Assert.That(markers.Single().Id, Is.EqualTo(markerId));
                Assert.That(markers.Single().Position, Is.EqualTo(reconPoint));
                Assert.That(markers.Single().Owner, Is.SameAs(command.SquadMembers[1]));
            }
            finally
            {
                UnitCommand.SelectMap01RosterTest(false);
                UnitCommand.Map01RosterTestDirectoryOverride = null;
                if (Directory.Exists(folder)) Directory.Delete(folder, true);
            }
        }

        [UnityTest]
        public IEnumerator Map01MinimapMovesExplorationMarkerAndSharedSightWithoutMovingUnits()
        {
            string folder = Path.Combine(Path.GetTempPath(), "TaskForce-MovingExplorationMarker-" + Guid.NewGuid().ToString("N"));
            UnitCommand.SelectMap01RosterTest(false);
            UnitCommand.Map01RosterTestDirectoryOverride = folder;
            try
            {
                yield return SceneManager.LoadSceneAsync("Map01");
                yield return null;
                ClickRosterTestButton("Toggle Map01 roster test");
                yield return null;
                yield return null;
                GameObject.Find("Team Name").GetComponent<InputField>().text = "Mobile exploration marker";
                ClickRosterTestButton("Map01 Test Add rifleman");
                ClickRosterTestButton("Map01 Test Add uav-operator");
                ClickRosterTestButton("Leader 1");
                ClickRosterTestButton("Start combat");
                yield return null;
                yield return null;

                var command = UnityEngine.Object.FindFirstObjectByType<UnitCommand>();
                var encounter = command.ActiveEncounter;
                var owner = command.SquadMembers[1];
                var squadmate = command.SquadMembers[0];
                var selection = command.GetComponent<UnitSelection>();
                Assert.That(owner.Navigation.TrySpawnPosition(Map01Probe.CampfirePad + Vector3.back * 3, .6f, out var launch), Is.True);
                Assert.That(owner.Navigation.Agent.Warp(launch), Is.True);
                owner.transform.rotation = Quaternion.identity;
                Physics.SyncTransforms();
                selection.SelectSingle(owner, false);
                owner.Progression.AwardExperience(10000);
                Assert.That(command.InvestSkill(owner, GrowthSkill.W, 0), Is.EqualTo(InvestmentResult.Applied));
                Assert.That(command.UseSkill(owner, ClassSkills.StaticSupport, default, false), Is.EqualTo(SkillResult.Applied));
                selection.SelectSingle(squadmate, false);

                var hud = UnityEngine.Object.FindFirstObjectByType<PrototypeHud>();
                var entries = new System.Collections.Generic.List<(Guid Id, SquadUnit Owner, Vector3 Position, float Radius, double Remaining)>();
                double now = Time.timeAsDouble;
                encounter.ReadStaticSupportDetails(entries, now);
                var initial = entries.Single();
                Assert.That(encounter.PlacementFloors.TryDisplayedTerrainSurface(
                    MapRoute.Flat(initial.Position + Vector3.right * 240), out var destination, out _), Is.True);
                Assert.That(encounter.StaticSupportCoversExploration(initial.Position, now), Is.True);
                Assert.That(encounter.StaticSupportCoversExploration(destination, now), Is.False);
                var troopGoal = (squadmate.Navigation.HasDestination, squadmate.Navigation.Destination);
                var ownerGoal = (owner.Navigation.HasDestination, owner.Navigation.Destination);

                Assert.That(ClickMap(initial.Position, UnityEngine.EventSystems.PointerEventData.InputButton.Left), Is.True);
                Assert.That(ClickMap(destination, UnityEngine.EventSystems.PointerEventData.InputButton.Right), Is.True);
                Assert.That((squadmate.Navigation.HasDestination, squadmate.Navigation.Destination), Is.EqualTo(troopGoal));
                Assert.That((owner.Navigation.HasDestination, owner.Navigation.Destination), Is.EqualTo(ownerGoal));

                encounter.AdvanceStaticSupportMovement(now + 1, 1);
                encounter.ReadStaticSupportDetails(entries, now + 1);
                var traveling = entries.Single();
                float speed = ClassSkills.StaticSupportRules.movementReference * encounter.WalkingMetersPerSecondPerStat;
                Assert.That(Vector3.Distance(initial.Position, traveling.Position), Is.EqualTo(speed).Within(.02f));
                Assert.That(encounter.FindStaticSupport(initial.Id).transform.position, Is.EqualTo(traveling.Position));
                Assert.That(traveling.Owner, Is.SameAs(owner));
                Assert.That(traveling.Radius, Is.EqualTo(initial.Radius));
                Assert.That(traveling.Remaining, Is.EqualTo(initial.Remaining - 1).Within(.01));
                Assert.That(encounter.CaptureCheckpoint(out var checkpoint, isolatedRoster: true), Is.EqualTo(CheckpointStatus.Ok));
                Assert.That(checkpoint.entities.staticSupport.Single().hasDestination, Is.True);
                Assert.That(encounter.PreviewCheckpoint(checkpoint, out _), Is.EqualTo(CheckpointStatus.Ok));

                encounter.AdvanceStaticSupportMovement(now + 21, 20);
                encounter.ReadStaticSupportDetails(entries, now + 21);
                var arrived = entries.Single();
                Assert.That(Vector3.Distance(arrived.Position, destination), Is.LessThan(.02f));
                Assert.That(encounter.StaticSupportCoversExploration(initial.Position, now + 21), Is.False);
                Assert.That(encounter.StaticSupportCoversExploration(arrived.Position, now + 21), Is.True);
                Assert.That(arrived.Id, Is.EqualTo(initial.Id));
                Assert.That(arrived.Owner, Is.SameAs(owner));
                Assert.That(arrived.Remaining, Is.EqualTo(initial.Remaining - 21).Within(.01));

                bool ClickMap(Vector3 point, UnityEngine.EventSystems.PointerEventData.InputButton button)
                {
                    var map = GameObject.Find("Map01 Minimap").GetComponent<RectTransform>();
                    var uv = PrototypeHud.MapCoordinates(command.MinimapLayout.Bounds, MapRoute.Flat(point));
                    var local = map.rect.min + Vector2.Scale(map.rect.size, uv);
                    var screen = RectTransformUtility.WorldToScreenPoint(null, map.TransformPoint(local));
                    return hud.HandleMinimapClick(screen, null, button, focused: true);
                }
            }
            finally
            {
                UnitCommand.SelectMap01RosterTest(false);
                UnitCommand.Map01RosterTestDirectoryOverride = null;
                if (Directory.Exists(folder)) Directory.Delete(folder, true);
            }
        }

        [UnityTest]
        public IEnumerator Map01ExplorationMarkerFinaleAppliesAreaHealthOnceAndEndsSupport()
        {
            string folder = Path.Combine(Path.GetTempPath(), "TaskForce-MarkerFinale-" + Guid.NewGuid().ToString("N"));
            UnitCommand.SelectMap01RosterTest(false);
            UnitCommand.Map01RosterTestDirectoryOverride = folder;
            try
            {
                yield return SceneManager.LoadSceneAsync("Map01");
                yield return null;
                ClickRosterTestButton("Toggle Map01 roster test");
                yield return null;
                yield return null;
                GameObject.Find("Team Name").GetComponent<InputField>().text = "Exploration finale";
                ClickRosterTestButton("Map01 Test Add rifleman");
                ClickRosterTestButton("Map01 Test Add uav-operator");
                ClickRosterTestButton("Leader 1");
                ClickRosterTestButton("Start combat");
                yield return null;
                yield return null;

                var command = UnityEngine.Object.FindFirstObjectByType<UnitCommand>();
                var encounter = command.ActiveEncounter;
                var owner = command.SquadMembers[1];
                var selection = command.GetComponent<UnitSelection>();
                Assert.That(owner.Navigation.TrySpawnPosition(Map01Probe.CampfirePad + Vector3.back * 3, .6f, out var launch), Is.True);
                Assert.That(owner.Navigation.Agent.Warp(launch), Is.True);
                owner.transform.rotation = Quaternion.identity;
                Physics.SyncTransforms();
                selection.SelectSingle(owner, false);
                owner.Progression.AwardExperience(100000);
                Assert.That(command.InvestSkill(owner, GrowthSkill.W, 0), Is.EqualTo(InvestmentResult.Applied));
                Assert.That(command.UseSkill(owner, ClassSkills.StaticSupport, default, false), Is.EqualTo(SkillResult.Applied));

                var hud = UnityEngine.Object.FindFirstObjectByType<PrototypeHud>();
                var entries = new System.Collections.Generic.List<(Guid Id, SquadUnit Owner, Vector3 Position, float Radius, double Remaining)>();
                double now = Time.timeAsDouble;
                encounter.ReadStaticSupportDetails(entries, now);
                var marker = entries.Single();
                Assert.That(encounter.PlacementFloors.TryDisplayedTerrainSurface(
                    MapRoute.Flat(marker.Position + Vector3.right * 180), out var destination, out _), Is.True);
                var inside = Spawn(destination);
                var outside = Spawn(destination + Vector3.right * 110);
                double insideHp = inside.CurrentHealth;
                double outsideHp = outside.CurrentHealth;
                Assert.That(ClickMap(marker.Position, UnityEngine.EventSystems.PointerEventData.InputButton.Left), Is.True);
                Assert.That(GameObject.Find("Minimap support finale"), Is.Null);
                for (int rank = 0; rank < 4; rank++)
                    Assert.That(command.InvestSkill(owner, GrowthSkill.R, rank), Is.EqualTo(InvestmentResult.Applied));
                Assert.That(ClickMap(marker.Position, UnityEngine.EventSystems.PointerEventData.InputButton.Left), Is.True);
                ClickRosterTestButton("Minimap support finale");
                Assert.That(ClickMap(destination, UnityEngine.EventSystems.PointerEventData.InputButton.Right), Is.True);
                Assert.That(encounter.CaptureCheckpoint(out var checkpoint, isolatedRoster: true), Is.EqualTo(CheckpointStatus.Ok));
                Assert.That(checkpoint.entities.staticSupport.Single().endsOnArrival, Is.True);
                Assert.That(encounter.PreviewCheckpoint(checkpoint, out _), Is.EqualTo(CheckpointStatus.Ok));

                encounter.AdvanceStaticSupportMovement(now + 1, 1);
                Assert.That(inside.CurrentHealth, Is.EqualTo(insideHp));
                Assert.That(encounter.FindStaticSupport(marker.Id), Is.Not.Null);
                encounter.AdvanceStaticSupportMovement(now + 9, 8);
                Assert.That(insideHp - inside.CurrentHealth, Is.EqualTo(4000).Within(.01));
                Assert.That(outside.CurrentHealth, Is.EqualTo(outsideHp));
                Assert.That(encounter.FindStaticSupport(marker.Id), Is.Null);
                Assert.That(encounter.StaticSupportRemaining(owner, now + 9), Is.Zero);
                var recharge = owner.SkillOrders.CaptureRecharges(now + 9).Single(row => row.id == ClassSkills.StaticSupportId);
                Assert.That(recharge.count, Is.Zero);
                double travel = Vector3.Distance(marker.Position, destination) /
                    (ClassSkills.StaticSupportRules.movementReference * encounter.WalkingMetersPerSecondPerStat);
                Assert.That(recharge.remaining, Is.EqualTo(150 - (9 - travel)).Within(.01));
                encounter.AdvanceStaticSupportMovement(now + 10, 1);
                Assert.That(insideHp - inside.CurrentHealth, Is.EqualTo(4000).Within(.01));

                Combatant Spawn(Vector3 position)
                {
                    Assert.That(MapRoute.TryGround(MapRoute.Flat(position), out var point), Is.True);
                    var creature = encounter.SpawnMonster(point, "titan");
                    Assert.That(creature, Is.Not.Null);
                    creature.SetOrder(Order.Stop);
                    return creature;
                }

                bool ClickMap(Vector3 point, UnityEngine.EventSystems.PointerEventData.InputButton button)
                {
                    var map = GameObject.Find("Map01 Minimap").GetComponent<RectTransform>();
                    var uv = PrototypeHud.MapCoordinates(command.MinimapLayout.Bounds, MapRoute.Flat(point));
                    var local = map.rect.min + Vector2.Scale(map.rect.size, uv);
                    return hud.HandleMinimapClick(RectTransformUtility.WorldToScreenPoint(null, map.TransformPoint(local)),
                        null, button, focused: true);
                }
            }
            finally
            {
                UnitCommand.SelectMap01RosterTest(false);
                UnitCommand.Map01RosterTestDirectoryOverride = null;
                if (Directory.Exists(folder)) Directory.Delete(folder, true);
            }
        }

        [UnityTest]
        public IEnumerator Map01MinimapInspectsStaticSupportWithoutChangingItsOwnerOrPosition()
        {
            string folder = Path.Combine(Path.GetTempPath(), "TaskForce-StaticSupportInspection-" + Guid.NewGuid().ToString("N"));
            UnitCommand.SelectMap01RosterTest(false);
            UnitCommand.Map01RosterTestDirectoryOverride = folder;
            try
            {
                yield return SceneManager.LoadSceneAsync("Map01");
                yield return null;
                ClickRosterTestButton("Toggle Map01 roster test");
                yield return null;
                yield return null;
                var command = UnityEngine.Object.FindFirstObjectByType<UnitCommand>();
                Assert.That(command.Map01RosterTest, Is.True);
                GameObject.Find("Team Name").GetComponent<InputField>().text = "Support marker";
                ClickRosterTestButton("Map01 Test Add rifleman");
                ClickRosterTestButton("Map01 Test Add uav-operator");
                ClickRosterTestButton("Leader 1");
                ClickRosterTestButton("Start combat");
                yield return null;
                yield return null;

                var owner = command.SquadMembers[1];
                Assert.That(owner.Navigation.TrySpawnPosition(Map01Probe.CampfirePad + Vector3.back * 3, .6f, out var launch), Is.True);
                Assert.That(owner.Navigation.Agent.Warp(launch), Is.True);
                owner.transform.rotation = Quaternion.identity;
                Physics.SyncTransforms();
                var selector = command.GetComponent<UnitSelection>();
                selector.SelectSingle(owner, false);
                owner.Progression.AwardExperience(10000);
                Assert.That(command.InvestSkill(owner, GrowthSkill.W, 0), Is.EqualTo(InvestmentResult.Applied));
                Assert.That(command.UseSkill(owner, ClassSkills.StaticSupport, default, false), Is.EqualTo(SkillResult.Applied));
                var encounter = command.ActiveEncounter;
                var markers = new System.Collections.Generic.List<(Guid Id, SquadUnit Owner, Vector3 Position, float Radius, double Remaining)>();
                encounter.ReadStaticSupportDetails(markers, Time.timeAsDouble);
                var initial = markers.Single();
                string ownerId = owner.UnitId;
                Vector3 location = initial.Position;
                Assert.That(initial.Owner, Is.SameAs(owner));
                Assert.That(ClassSkills.StaticSupportRules.movementReference, Is.EqualTo(3.3f));
                selector.SelectSingle(command.SquadMembers[0], false);
                var hud = UnityEngine.Object.FindFirstObjectByType<PrototypeHud>();
                Assert.That(ClickMap(location), Is.True);
                Assert.That(command.ActiveSkillUnit, Is.SameAs(command.SquadMembers[0]));
                Assert.That(GameObject.Find("Minimap selected support marker"), Is.Not.Null);
                Assert.That(GameObject.Find("Minimap support information").GetComponent<Text>().text,
                    Is.EqualTo(UiText.Get("MinimapStaticSupportSelected", owner.DeploymentMember.Name,
                        initial.Radius, Math.Ceiling(initial.Remaining), 3.3f)));

                Assert.That(ClickMap(location + Vector3.right * 400), Is.True);
                Assert.That(GameObject.Find("Minimap support information"), Is.Null);
                Assert.That(ClickMap(location), Is.True);
                ClickRosterTestButton("Pause Match");
                ClickRosterTestButton("Save and End Match Session");
                ClickRosterTestButton("Confirm Match Save");
                yield return null;
                yield return null;

                command = UnityEngine.Object.FindFirstObjectByType<UnitCommand>();
                ClickRosterTestButton("Match Save Browser");
                if (GameObject.Find("Open Manual Saves").GetComponent<Button>().interactable)
                    ClickRosterTestButton("Open Manual Saves");
                ClickRosterTestButton("Continue Slot 0");
                yield return null;
                yield return null;
                hud = UnityEngine.Object.FindFirstObjectByType<PrototypeHud>();
                encounter = command.ActiveEncounter;
                encounter.ReadStaticSupportDetails(markers, Time.timeAsDouble);
                var restored = markers.Single();
                Assert.That((restored.Id, restored.Owner.UnitId, restored.Position, restored.Radius),
                    Is.EqualTo((initial.Id, ownerId, location, initial.Radius)));
                Assert.That(restored.Remaining, Is.EqualTo(initial.Remaining).Within(.5));
                Assert.That(GameObject.Find("Minimap support information"), Is.Null);
                Assert.That(ClickMap(location), Is.True);
                Assert.That(GameObject.Find("Minimap selected support marker"), Is.Not.Null);
                encounter.AdvanceStaticSupport(Time.timeAsDouble + restored.Remaining + .1);
                yield return null;
                Assert.That(GameObject.Find("Minimap selected support marker"), Is.Null);
                Assert.That(GameObject.Find("Minimap support information"), Is.Null);

                bool ClickMap(Vector3 point)
                {
                    var map = GameObject.Find("Map01 Minimap").GetComponent<RectTransform>();
                    var uv = PrototypeHud.MapCoordinates(command.MinimapLayout.Bounds, MapRoute.Flat(point));
                    var local = map.rect.min + Vector2.Scale(map.rect.size, uv);
                    var screen = RectTransformUtility.WorldToScreenPoint(null, map.TransformPoint(local));
                    return hud.HandleMinimapClick(screen, null, UnityEngine.EventSystems.PointerEventData.InputButton.Left, focused: true);
                }
            }
            finally
            {
                UnitCommand.SelectMap01RosterTest(false);
                UnitCommand.Map01RosterTestDirectoryOverride = null;
                if (Directory.Exists(folder)) Directory.Delete(folder, true);
            }
        }

        [UnityTest]
        public IEnumerator Map01MinimapSupportSelectionFollowsTheDisplayedSurface()
        {
            string folder = Path.Combine(Path.GetTempPath(), "TaskForce-SupportMapFloor-" + Guid.NewGuid().ToString("N"));
            GameObject upper = null;
            UnitCommand.SelectMap01RosterTest(false);
            UnitCommand.Map01RosterTestDirectoryOverride = folder;
            try
            {
                yield return SceneManager.LoadSceneAsync("Map01");
                yield return null;
                ClickRosterTestButton("Toggle Map01 roster test");
                yield return null;
                yield return null;
                GameObject.Find("Team Name").GetComponent<InputField>().text = "Support map floor";
                ClickRosterTestButton("Map01 Test Add uav-operator");
                ClickRosterTestButton("Leader 1");
                ClickRosterTestButton("Start combat");
                yield return null;
                yield return null;

                var command = UnityEngine.Object.FindFirstObjectByType<UnitCommand>();
                var encounter = command.ActiveEncounter;
                var owner = command.SquadMembers[0];
                var floors = encounter.PlacementFloors;
                Assert.That(owner.Navigation.TrySpawnPosition(Map01Probe.CampfirePad + Vector3.back * 3, .6f, out var launch), Is.True);
                Assert.That(owner.Navigation.Agent.Warp(launch), Is.True);
                owner.transform.rotation = Quaternion.identity;
                command.GetComponent<UnitSelection>().SelectSingle(owner, false);
                owner.Progression.AwardExperience(10000);
                Assert.That(command.InvestSkill(owner, GrowthSkill.W, 0), Is.EqualTo(InvestmentResult.Applied));
                Assert.That(command.UseSkill(owner, ClassSkills.StaticSupport, default, false), Is.EqualTo(SkillResult.Applied));
                var entries = new System.Collections.Generic.List<(Guid Id, SquadUnit Owner, Vector3 Position, float Radius, double Remaining)>();
                encounter.ReadStaticSupportDetails(entries, Time.timeAsDouble);
                var marker = entries.Single();

                // Main Map01 uses massing here. This isolated collider supplies an overlaid walkable-surface tag.
                upper = new GameObject("Support minimap upper surface") { layer = LayerMask.NameToLayer("Ground") };
                upper.transform.position = marker.Position + Vector3.up * 4.75f;
                upper.AddComponent<BoxCollider>().size = new Vector3(4, .5f, 4);
                JsonUtility.FromJsonOverwrite("{\"floor\":2}", upper.AddComponent<MapFloorSurface>());
                Physics.SyncTransforms();
                yield return null;

                var graphic = UnityEngine.Object.FindFirstObjectByType<StaticSupportMapGraphic>();
                var hud = UnityEngine.Object.FindFirstObjectByType<PrototypeHud>();
                var minimap = GameObject.Find("Map01 Minimap").GetComponent<RectTransform>();
                var uv = PrototypeHud.MapCoordinates(command.MinimapLayout.Bounds, MapRoute.Flat(marker.Position));
                var screen = RectTransformUtility.WorldToScreenPoint(null,
                    minimap.TransformPoint(minimap.rect.min + Vector2.Scale(minimap.rect.size, uv)));
                Assert.That(floors.DisplayedFloor, Is.EqualTo(1));
                Assert.That(graphic.MarkerCount, Is.EqualTo(1));
                Assert.That(ClickMap(), Is.True);
                Assert.That(GameObject.Find("Minimap selected support marker"), Is.Not.Null);

                floors.CycleFloor(); // Manual 1F.
                floors.CycleFloor(); // The test overlay now covers the station's lower surface.
                yield return null;
                Assert.That(floors.DisplayedFloor, Is.EqualTo(2));
                Assert.That(floors.IsExplorationFloorDisplayed(marker.Position), Is.False);
                Assert.That(graphic.MarkerCount, Is.Zero);
                Assert.That(GameObject.Find("Minimap selected support marker"), Is.Null);
                Assert.That(ClickMap(), Is.True, "The minimap still pans without selecting the covered marker.");
                Assert.That(GameObject.Find("Minimap support information"), Is.Null);
                Assert.That(command.ActiveSkillUnit, Is.SameAs(owner));

                UnityEngine.Object.DestroyImmediate(upper);
                Physics.SyncTransforms();
                yield return null;
                Assert.That(graphic.MarkerCount, Is.EqualTo(1));
                Assert.That(GameObject.Find("Minimap selected support marker"), Is.Null);
                Assert.That(ClickMap(), Is.True);
                Assert.That(GameObject.Find("Minimap selected support marker"), Is.Not.Null);
                encounter.ReadStaticSupportDetails(entries, Time.timeAsDouble);
                Assert.That(entries.Single().Id, Is.EqualTo(marker.Id));

                bool ClickMap() => hud.HandleMinimapClick(screen, null,
                    UnityEngine.EventSystems.PointerEventData.InputButton.Left, focused: true);
            }
            finally
            {
                if (upper != null) UnityEngine.Object.DestroyImmediate(upper);
                UnitCommand.SelectMap01RosterTest(false);
                UnitCommand.Map01RosterTestDirectoryOverride = null;
                if (Directory.Exists(folder)) Directory.Delete(folder, true);
            }
        }

        [UnityTest]
        public IEnumerator Map01StaticExplorationMarkerReceivesContactRepairAndRestoresHealthAndOwner()
        {
            string folder = Path.Combine(Path.GetTempPath(), "TaskForce-StaticSupportHealth-" + Guid.NewGuid().ToString("N"));
            float speed = Time.timeScale;
            UnitCommand.SelectMap01RosterTest(false);
            UnitCommand.Map01RosterTestDirectoryOverride = folder;
            try
            {
                yield return SceneManager.LoadSceneAsync("Map01");
                yield return null;
                ClickRosterTestButton("Toggle Map01 roster test");
                yield return null;
                yield return null;
                var command = UnityEngine.Object.FindFirstObjectByType<UnitCommand>();
                GameObject.Find("Team Name").GetComponent<InputField>().text = "Static support health";
                ClickRosterTestButton("Map01 Test Add engineer");
                ClickRosterTestButton("Map01 Test Add uav-operator");
                ClickRosterTestButton("Leader 1");
                ClickRosterTestButton("Start combat");
                yield return null;
                yield return null;

                var encounter = command.ActiveEncounter;
                var engineer = command.SquadMembers[0];
                var owner = command.SquadMembers[1];
                var selection = command.GetComponent<UnitSelection>();
                var input = command.GetComponent<RtsInputController>();
                Vector3 pad = Map01Probe.CampfirePad;
                Assert.That(owner.Navigation.TrySpawnPosition(pad + Vector3.back * 3, .6f, out var launch), Is.True);
                Assert.That(owner.Navigation.Agent.Warp(launch), Is.True);
                owner.transform.rotation = Quaternion.identity;
                selection.SelectSingle(owner, false);
                owner.Progression.AwardExperience(10000);
                Assert.That(command.InvestSkill(owner, GrowthSkill.W, 0), Is.EqualTo(InvestmentResult.Applied));
                Physics.SyncTransforms();
                input.PressSkill(GrowthSkill.W, false);
                Assert.That(input.SkillInputResult, Is.EqualTo(SkillResult.Applied));
                var markers = new System.Collections.Generic.List<(Guid Id, SquadUnit Owner, Vector3 Position, float Radius, double Remaining)>();
                encounter.ReadStaticSupportDetails(markers, Time.timeAsDouble);
                var markerId = markers.Single().Id;
                var site = encounter.FindStaticSupport(markerId);
                Assert.That(site.Owner, Is.SameAs(owner));
                Assert.That(site.Health, Is.EqualTo(1500));
                Assert.That(encounter.Installations.Contains(site), Is.False);
                var pointer = new Ray(site.transform.position + Vector3.up * 10, Vector3.down);
                Assert.That(encounter.PickStaticSupportForRepair(pointer, 5), Is.Null);
                Assert.That(encounter.PickStaticSupportForRepair(pointer, 20), Is.SameAs(site));
                site.Damage(400);
                Assert.That(site.Health, Is.EqualTo(1100));

                engineer.Progression.AwardExperience(10000);
                selection.SelectSingle(engineer, false);
                Assert.That(command.InvestSkill(engineer, GrowthSkill.Training, 0), Is.EqualTo(InvestmentResult.Applied));
                Assert.That(command.InvestSkill(engineer, GrowthSkill.Training, 1), Is.EqualTo(InvestmentResult.Applied));
                Assert.That(command.InvestSkill(engineer, GrowthSkill.R, 0), Is.EqualTo(InvestmentResult.Applied));
                Assert.That(engineer.Navigation.TrySpawnPosition(site.transform.position + Vector3.back * 8, .6f, out var start), Is.True);
                Assert.That(engineer.Navigation.Agent.Warp(start), Is.True);
                var technician = engineer.GetComponent<Combatant>();
                double energy = technician.Energy;
                var repairSkill = ClassSkills.InstallationRepair;
                Assert.That(command.UseSkill(engineer, repairSkill, new SkillTarget(default, structure: site), false),
                    Is.EqualTo(SkillResult.Moving));
                encounter.AdvanceInstallations(Time.timeAsDouble, .1f);
                Assert.That(technician.Energy, Is.EqualTo(energy));
                Assert.That(site.Health, Is.EqualTo(1100));
                Assert.That(engineer.Navigation.Agent.Warp(engineer.Navigation.Destination), Is.True);
                engineer.SkillOrders.Advance(Time.timeAsDouble);
                Assert.That(encounter.InstallationActionLabel(technician), Is.EqualTo("InstallationRepairing"));
                encounter.AdvanceInstallations(Time.timeAsDouble, .2f);
                Assert.That(technician.Energy, Is.EqualTo(energy - .2).Within(.001));
                Assert.That(site.Health, Is.EqualTo(1110).Within(.001));
                var companion = encounter.RegisterRepairCompanion(engineer, start, RepairCompanion.MaximumEnergy);
                Assert.That(companion, Is.Not.Null);
                Assert.That(encounter.BeginCompanionRepair(companion, site), Is.True);
                Assert.That(companion.Approaching, Is.True);
                double beforeTravel = site.Health;
                companion.Advance(.1f);
                Assert.That(site.Health, Is.EqualTo(beforeTravel));
                Assert.That(companion.Energy, Is.EqualTo(RepairCompanion.MaximumEnergy));
                string companionId = companion.Id;

                ClickRosterTestButton("Pause Match");
                ClickRosterTestButton("Save and End Match Session");
                ClickRosterTestButton("Confirm Match Save");
                yield return null;
                yield return null;
                command = UnityEngine.Object.FindFirstObjectByType<UnitCommand>();
                ClickRosterTestButton("Match Save Browser");
                if (GameObject.Find("Open Manual Saves").GetComponent<Button>().interactable)
                    ClickRosterTestButton("Open Manual Saves");
                ClickRosterTestButton("Continue Slot 0");
                yield return null;
                yield return null;

                encounter = command.ActiveEncounter;
                Assert.That(encounter, Is.Not.Null);
                site = encounter.FindStaticSupport(markerId);
                Assert.That(site, Is.Not.Null);
                Assert.That(site.Owner, Is.SameAs(command.SquadMembers[1]));
                Assert.That(site.Health, Is.InRange(1110, 1499));
                Assert.That(site.MaximumHealth, Is.EqualTo(1500));
                Assert.That(encounter.RepairCompanions[companionId].Installation, Is.SameAs(site));
                Assert.That(encounter.InstallationActionLabel(command.SquadMembers[0].GetComponent<Combatant>()),
                    Is.EqualTo("InstallationRepairing"));
                site.Damage(10000);
                Assert.That(encounter.FindStaticSupport(markerId), Is.Null);
                encounter.ReadStaticSupportDetails(markers, Time.timeAsDouble);
                Assert.That(markers, Is.Empty);
                Assert.That(command.SquadMembers[1].SkillOrders.Read(ClassSkills.StaticSupport, Time.timeAsDouble).Status,
                    Is.EqualTo(SkillResult.Cooldown));
            }
            finally
            {
                UnitCommand.SelectMap01RosterTest(false);
                UnitCommand.Map01RosterTestDirectoryOverride = null;
                Time.timeScale = speed;
                if (Directory.Exists(folder)) Directory.Delete(folder, true);
            }
        }

        [UnityTest]
        public IEnumerator Map01StaticSupportShowsSummonerSpecializationAfterContinue()
        {
            string folder = Path.Combine(Path.GetTempPath(), "TaskForce-MarkerSpecialization-" + Guid.NewGuid().ToString("N"));
            UnitCommand.SelectMap01RosterTest(false);
            UnitCommand.Map01RosterTestDirectoryOverride = folder;
            try
            {
                yield return SceneManager.LoadSceneAsync("Map01");
                yield return null;
                ClickRosterTestButton("Toggle Map01 roster test");
                yield return null;
                yield return null;
                var command = UnityEngine.Object.FindFirstObjectByType<UnitCommand>();
                GameObject.Find("Team Name").GetComponent<InputField>().text = "Marker growth";
                ClickRosterTestButton("Map01 Test Add rifleman");
                ClickRosterTestButton("Map01 Test Add uav-operator");
                ClickRosterTestButton("Leader 1");
                ClickRosterTestButton("Start combat");
                yield return null;
                yield return null;

                var owner = command.SquadMembers[1];
                Assert.That(owner.Navigation.TrySpawnPosition(Map01Probe.CampfirePad + Vector3.back * 3, .6f, out var launch), Is.True);
                Assert.That(owner.Navigation.Agent.Warp(launch), Is.True);
                owner.transform.rotation = Quaternion.identity;
                Physics.SyncTransforms();
                var selector = command.GetComponent<UnitSelection>();
                selector.SelectSingle(owner, false);
                owner.Progression.AwardExperience(100000);
                Assert.That(owner.Progression.Level, Is.GreaterThanOrEqualTo(owner.Progression.RequiredLevel(GrowthSkill.R, 3)));
                Assert.That(command.InvestSkill(owner, GrowthSkill.W, 0), Is.EqualTo(InvestmentResult.Applied));
                Assert.That(command.UseSkill(owner, ClassSkills.StaticSupport, default, false), Is.EqualTo(SkillResult.Applied));
                var markers = new System.Collections.Generic.List<(Guid Id, SquadUnit Owner, Vector3 Position, float Radius, double Remaining)>();
                command.ActiveEncounter.ReadStaticSupportDetails(markers, Time.timeAsDouble);
                var position = markers.Single().Position;
                for (int rank = 0; rank < 2; rank++)
                    Assert.That(command.InvestSkill(owner, GrowthSkill.R, rank), Is.EqualTo(InvestmentResult.Applied));

                selector.SelectSingle(command.SquadMembers[0], false);
                Assert.That(InspectSpecialization().Split('\n').Skip(2).ToArray(), Is.EqualTo(ExpectedRanks(2)));
                selector.SelectSingle(owner, false);
                for (int rank = 2; rank < 4; rank++)
                    Assert.That(command.InvestSkill(owner, GrowthSkill.R, rank), Is.EqualTo(InvestmentResult.Applied));

                Assert.That(InspectSpecialization().Split('\n').Skip(2).ToArray(), Is.EqualTo(ExpectedRanks(4)));
                ClickRosterTestButton("Pause Match");
                ClickRosterTestButton("Save and End Match Session");
                ClickRosterTestButton("Confirm Match Save");
                yield return null;
                yield return null;

                command = UnityEngine.Object.FindFirstObjectByType<UnitCommand>();
                ClickRosterTestButton("Match Save Browser");
                if (GameObject.Find("Open Manual Saves").GetComponent<Button>().interactable)
                    ClickRosterTestButton("Open Manual Saves");
                ClickRosterTestButton("Continue Slot 0");
                yield return null;
                yield return null;

                var lines = InspectSpecialization().Split('\n');
                Assert.That(lines[0], Is.EqualTo(UiText.Get("StaticSupportDurability", 1500, 1500, 20, 0)));
                Assert.That(lines[1], Is.EqualTo(UiText.Get("StaticSupportContactRepair")));
                Assert.That(lines.Skip(2).ToArray(), Is.EqualTo(ExpectedRanks(4)));
                Assert.That(ClassSkills.StaticSupportSpecialization.Passive, Is.True);

                string InspectSpecialization()
                {
                    var hud = UnityEngine.Object.FindFirstObjectByType<PrototypeHud>();
                    var map = GameObject.Find("Map01 Minimap").GetComponent<RectTransform>();
                    var uv = PrototypeHud.MapCoordinates(command.MinimapLayout.Bounds, MapRoute.Flat(position));
                    var local = map.rect.min + Vector2.Scale(map.rect.size, uv);
                    var screen = RectTransformUtility.WorldToScreenPoint(null, map.TransformPoint(local));
                    Assert.That(hud.HandleMinimapClick(screen, null,
                        UnityEngine.EventSystems.PointerEventData.InputButton.Left, focused: true), Is.True);
                    return GameObject.Find("Minimap support specialization").GetComponent<Text>().text;
                }

                string[] ExpectedRanks(int rank)
                {
                    string[] koreanNames = { "이중 화력", "폭렬 지원", "화력 증폭", "자폭" };
                    return koreanNames.Select((name, index) => UiText.Get("StaticSupportSpecializationRow", index + 1,
                        UiText.IsKorean ? name : UiText.Get($"StaticSupportSpecialization{index + 1}"),
                        UiText.Get(index >= rank ? "EncyclopediaLocked" : index == 3
                            ? "StaticSupportFinaleAvailable" : "TankSpecializationUnlinked"))).ToArray();
                }
            }
            finally
            {
                UnitCommand.SelectMap01RosterTest(false);
                UnitCommand.Map01RosterTestDirectoryOverride = null;
                if (Directory.Exists(folder)) Directory.Delete(folder, true);
            }
        }

        [UnityTest]
        public IEnumerator Map01SurvivalTraitRetuningKeepsStartedEffectsThroughContinue()
        {
            string folder = Path.Combine(Path.GetTempPath(), "TaskForce-SurvivalTraitTuning-" + Guid.NewGuid().ToString("N"));
            var lastStand = ApprovedCommonTraits.Find(CommonTrait.LastStand);
            var escape = ApprovedCommonTraits.Find(CommonTrait.Escape);
            var originalLastStand = (float[])lastStand.values.Clone();
            var originalEscape = (float[])escape.values.Clone();
            var energySaving = ApprovedCommonTraits.Find(CommonTrait.EnergyCycle);
            float originalEnergyCooldown = energySaving.values[1];
            UnitCommand.SelectMap01RosterTest(false);
            UnitCommand.Map01RosterTestDirectoryOverride = folder;
            try
            {
                lastStand.values[1] = 8;
                lastStand.values[2] = .65f;
                lastStand.values[3] = 24;
                escape.values[2] = 90;

                yield return SceneManager.LoadSceneAsync("Map01");
                yield return null;
                ClickRosterTestButton("Toggle Map01 roster test");
                yield return null;
                yield return null;
                var command = UnityEngine.Object.FindFirstObjectByType<UnitCommand>();
                GameObject.Find("Team Name").GetComponent<InputField>().text = "Survival trait tuning";
                ClickRosterTestButton("Map01 Test Add rifleman");
                ClickRosterTestButton("Leader 1");
                ClickRosterTestButton("Formation Traits 1");
                while (GameObject.Find("Test trait last-stand") == null)
                    ClickRosterTestButton("Next test traits");
                ClickRosterTestButton("Test trait last-stand");
                while (GameObject.Find("Test trait escape") == null)
                    ClickRosterTestButton("Next test traits");
                ClickRosterTestButton("Test trait escape");
                ClickRosterTestButton("Close Traits");
                ClickRosterTestButton("Start combat");
                yield return null;
                yield return null;

                var member = command.SquadMembers.Single();
                var actor = member.GetComponent<Combatant>();
                Assert.That(actor.RunTraits.Equipped(CommonTrait.LastStand) && actor.RunTraits.Equipped(CommonTrait.Escape), Is.True);
                member.Navigation.RestoreMovementState(new SquadMemberCheckpoint { stamina = 30 }, Time.timeAsDouble);
                actor.ReceiveDirectHealthDamage(actor.CurrentHealth + 1, origin: MatchDamageOrigin.Environment);
                double now = Time.timeAsDouble;
                Assert.That(actor.Alive, Is.True);
                Assert.That(actor.CurrentHealth, Is.EqualTo(1));
                Assert.That(actor.RunTraits.LastStandRecoveryRate(now), Is.EqualTo(8));
                Assert.That(actor.RunTraits.LastStandMove(now), Is.EqualTo(.65f));
                Assert.That(actor.RunTraits.LastStandRemaining(now), Is.EqualTo(24).Within(.05));
                Assert.That(member.Navigation.CheckpointStamina, Is.EqualTo(member.Navigation.StaminaCapacity));
                Assert.That(actor.RunTraits.Seconds(CommonTrait.Escape, now), Is.EqualTo(90).Within(.001));
                Assert.That(escape.Details(UiText.IsKorean), Does.Contain("90"));

                ClickRosterTestButton("Pause Match");
                ClickRosterTestButton("Save and End Match Session");
                ClickRosterTestButton("Confirm Match Save");
                yield return null;
                yield return null;

                lastStand.values[1] = 3;
                lastStand.values[2] = .25f;
                lastStand.values[3] = 8;
                escape.values[2] = 25;
                command = UnityEngine.Object.FindFirstObjectByType<UnitCommand>();
                ClickRosterTestButton("Match Save Browser");
                if (GameObject.Find("Open Manual Saves").GetComponent<Button>().interactable)
                    ClickRosterTestButton("Open Manual Saves");
                ClickRosterTestButton("Continue Slot 0");
                yield return null;
                yield return null;

                member = command.SquadMembers.Single();
                actor = member.GetComponent<Combatant>();
                now = Time.timeAsDouble;
                var run = actor.RunTraits;
                Assert.That(run.LastStandUsed, Is.True);
                Assert.That(run.LastStandRemaining(now), Is.InRange(23d, 24d));
                Assert.That(run.LastStandRecoveryDuring(now, now + 1), Is.EqualTo(8).Within(.001));
                Assert.That(run.LastStandMove(now), Is.EqualTo(.65f));
                Assert.That(run.Seconds(CommonTrait.Escape, now), Is.InRange(89d, 90d));
                Assert.That(escape.Details(UiText.IsKorean), Does.Contain("25"));

                var legacy = run.CaptureTraits(now);
                legacy.lastStandTuning = default;
                legacy.cooldownDurations = null;
                var restoredLegacy = TraitRun.FromCheckpoint(legacy, member.DeploymentMember.RoleId, now, development: true);
                Assert.That(restoredLegacy, Is.Not.Null);
                Assert.That(restoredLegacy.LastStandRecoveryRate(now), Is.EqualTo(5));
                Assert.That(restoredLegacy.LastStandMove(now), Is.EqualTo(.5f));
                Assert.That(restoredLegacy.Seconds(CommonTrait.Escape, now), Is.EqualTo(run.Seconds(CommonTrait.Escape, now)));

                var fresh = new TraitRun(CommonTrait.LastStand, CommonTrait.Escape);
                Assert.That(fresh.TrySaveLife(now), Is.True);
                Assert.That(fresh.LastStandRemaining(now), Is.EqualTo(8).Within(.001));
                Assert.That(fresh.LastStandRecoveryRate(now), Is.EqualTo(3));
                Assert.That(fresh.TrySpend(CommonTrait.Escape, now), Is.True);
                Assert.That(fresh.Seconds(CommonTrait.Escape, now), Is.EqualTo(25).Within(.001));

                var savings = new TraitRun(CommonTrait.EnergyCycle, CommonTrait.None);
                energySaving.values[1] = 40;
                Assert.That(savings.TrySpend(CommonTrait.EnergyCycle, now), Is.True);
                var savedSavings = savings.CaptureTraits(now);
                energySaving.values[1] = 10;
                var restoredSavings = TraitRun.FromCheckpoint(savedSavings, ClassSkills.Rifleman, now);
                Assert.That(restoredSavings, Is.Not.Null);
                Assert.That(restoredSavings.Seconds(CommonTrait.EnergyCycle, now), Is.EqualTo(40).Within(.001));
            }
            finally
            {
                Array.Copy(originalLastStand, lastStand.values, originalLastStand.Length);
                Array.Copy(originalEscape, escape.values, originalEscape.Length);
                energySaving.values[1] = originalEnergyCooldown;
                UnitCommand.SelectMap01RosterTest(false);
                UnitCommand.Map01RosterTestDirectoryOverride = null;
                if (Directory.Exists(folder)) Directory.Delete(folder, true);
            }
        }

        [UnityTest]
        public IEnumerator Map01SelfStimulantsShareMovementCooldownAndPersistPyroDisplay()
        {
            string folder = Path.Combine(Path.GetTempPath(), "TaskForce-SelfStimulants-" + Guid.NewGuid().ToString("N"));
            UnitCommand.SelectMap01RosterTest(false);
            UnitCommand.Map01RosterTestDirectoryOverride = folder;
            try
            {
                yield return SceneManager.LoadSceneAsync("Map01");
                yield return null;
                ClickRosterTestButton("Toggle Map01 roster test");
                yield return null;
                yield return null;
                var command = UnityEngine.Object.FindFirstObjectByType<UnitCommand>();
                GameObject.Find("Team Name").GetComponent<InputField>().text = "Self stimulant support";
                ClickRosterTestButton("Map01 Test Add pyro-specialist");
                ClickRosterTestButton("Map01 Test Add rifleman");
                ClickRosterTestButton("Leader 2");
                for (int i = 1; i <= 2; i++)
                {
                    ClickRosterTestButton("Formation Traits " + i);
                    while (GameObject.Find("Test trait cool-judgment") == null &&
                        GameObject.Find("Next test traits").GetComponent<Button>().interactable)
                        ClickRosterTestButton("Next test traits");
                    ClickRosterTestButton("Test trait cool-judgment");
                    ClickRosterTestButton("Close Traits");
                }
                ClickRosterTestButton("Start combat");
                yield return null;
                yield return null;

                var pyro = command.SquadMembers[0];
                var rifleman = command.SquadMembers[1];
                var selection = command.GetComponent<UnitSelection>();
                var input = command.GetComponent<RtsInputController>();
                var hud = UnityEngine.Object.FindFirstObjectByType<PrototypeHud>();
                var pyroSkill = ClassSkills.PyroMovement;
                var rifleSkill = ClassSkills.Resolve(ClassSkills.Rifleman, GrowthSkill.E);
                var reference = UiText.Get("SkillPyroStimulantIntervalReference", .075f);

                selection.SelectSingle(pyro, false);
                pyro.Progression.AwardExperience(450);
                Assert.That(hud.ToggleSkillInvestment(), Is.True);
                yield return null;
                Hover("Growth E");
                yield return null;
                string preview = GameObject.Find("Investment Skill Tooltip").GetComponent<Text>().text;
                Assert.That(preview, Does.Contain(UiText.Get(pyroSkill.LabelKey)));
                Assert.That(preview, Does.Contain(reference));
                ClickRosterTestButton("Invest E");
                ClickRosterTestButton("Invest E");
                Assert.That(hud.CloseSkillInvestment(), Is.True);
                Assert.That(pyroSkill.TryRank(pyro.Progression, out var rank), Is.True);
                Assert.That(rifleSkill.TryGetRank(2, out var common), Is.True);
                Assert.That((rank.MovementBonus, rank.Duration, rank.Energy, rank.Cooldown),
                    Is.EqualTo((common.MovementBonus, common.Duration, common.Energy, common.Cooldown)));
                Assert.That(rank.IntervalReduction, Is.Zero);

                var pyroActor = pyro.GetComponent<Combatant>();
                var rifleActor = rifleman.GetComponent<Combatant>();
                float baseSpeed = pyroActor.WalkSpeed;
                double energy = pyroActor.Energy;
                input.PressSkill(GrowthSkill.E, false);
                Assert.That(input.SkillInputResult, Is.EqualTo(SkillResult.Applied));
                Assert.That(pyroActor.Energy, Is.EqualTo(energy - 90).Within(.001));
                Assert.That(pyroActor.WalkSpeed - baseSpeed, Is.EqualTo(1f).Within(.001));
                Assert.That(pyroActor.StimulantMovementAt(Time.timeAsDouble).Remaining, Is.EqualTo(7d).Within(.01));
                Assert.That(rifleActor.StimulantMovementAt(Time.timeAsDouble).Bonus, Is.Zero);
                Assert.That(pyro.SkillOrders.Read(pyroSkill, Time.timeAsDouble).Seconds, Is.EqualTo(40.5d).Within(.05));
                Assert.That(rifleman.SkillOrders.CooldownFor(rifleSkill, common, Time.timeAsDouble), Is.EqualTo(40.5d).Within(.001));
                Hover("Skill E");
                yield return null;
                var tooltip = GameObject.Find("Training Tooltip").GetComponent<Text>().text;
                Assert.That(tooltip, Does.Contain(reference));
                Assert.That(tooltip, Does.Contain(UiText.Get("SkillMovementBuffTooltip", UiText.Get(pyroSkill.LabelKey),
                    rank.MovementBonus, rank.Duration, 90, 40.5d)));

                ClickRosterTestButton("Pause Match");
                ClickRosterTestButton("Save and End Match Session");
                ClickRosterTestButton("Confirm Match Save");
                yield return null;
                yield return null;
                command = UnityEngine.Object.FindFirstObjectByType<UnitCommand>();
                ClickRosterTestButton("Match Save Browser");
                if (GameObject.Find("Open Manual Saves").GetComponent<Button>().interactable)
                    ClickRosterTestButton("Open Manual Saves");
                ClickRosterTestButton("Continue Slot 0");
                yield return null;
                yield return null;

                pyro = command.SquadMembers[0];
                pyroActor = pyro.GetComponent<Combatant>();
                double now = Time.timeAsDouble;
                var restored = pyroActor.StimulantMovementAt(now);
                Assert.That(restored.Bonus, Is.EqualTo(.1f));
                Assert.That(restored.Remaining, Is.InRange(6d, 7d));
                Assert.That(pyroActor.WalkSpeed - baseSpeed, Is.EqualTo(1f).Within(.001));
                Assert.That(pyro.SkillOrders.Read(pyroSkill, now).Seconds, Is.InRange(39d, 40.5d));
                pyroActor.AdvanceClassSkills(now + restored.Remaining + .01, 0);
                Assert.That(pyroActor.WalkSpeed, Is.EqualTo(baseSpeed).Within(.001));
                Assert.That(pyroActor.StimulantActive, Is.False);
            }
            finally
            {
                UnitCommand.SelectMap01RosterTest(false);
                UnitCommand.Map01RosterTestDirectoryOverride = null;
                if (Directory.Exists(folder)) Directory.Delete(folder, true);
            }

            static void Hover(string name)
            {
                var pointer = new UnityEngine.EventSystems.PointerEventData(UnityEngine.EventSystems.EventSystem.current);
                GameObject.Find(name).GetComponent<UnityEngine.EventSystems.EventTrigger>().OnPointerEnter(pointer);
            }
        }

        [UnityTest]
        public IEnumerator Map01LegacyRolePassivesKeepIndependentRanksAndTrainingEnergyCost()
        {
            string folder = Path.Combine(Path.GetTempPath(), "TaskForce-LegacyRolePassives-" + Guid.NewGuid().ToString("N"));
            UnitCommand.SelectMap01RosterTest(false);
            UnitCommand.Map01RosterTestDirectoryOverride = folder;
            try
            {
                yield return SceneManager.LoadSceneAsync("Map01");
                yield return null;
                ClickRosterTestButton("Toggle Map01 roster test");
                yield return null;
                yield return null;
                var command = UnityEngine.Object.FindFirstObjectByType<UnitCommand>();
                GameObject.Find("Team Name").GetComponent<InputField>().text = "Legacy role passives";
                var roles = new[] { ClassSkills.Scout, ClassSkills.Radio, ClassSkills.MachineGunner, ClassSkills.Javelin };
                foreach (string role in roles) ClickRosterTestButton("Map01 Test Add " + role);
                ClickRosterTestButton("Leader 1");
                ClickRosterTestButton("Start combat");
                yield return null;
                yield return null;

                var selection = command.GetComponent<UnitSelection>();
                var hud = UnityEngine.Object.FindFirstObjectByType<PrototypeHud>();
                var common = ClassSkills.Resolve(ClassSkills.Rifleman, GrowthSkill.Q);
                var ids = command.SquadMembers.Select(member => member.DeploymentMember.Id).ToArray();
                var points = new long[3];
                for (int i = 0; i < points.Length; i++)
                {
                    var member = command.SquadMembers[i];
                    var actor = member.GetComponent<Combatant>();
                    Assert.That(ClassSkills.Resolve(member.DeploymentMember.RoleId, GrowthSkill.Q), Is.SameAs(common));
                    Assert.That(actor.MarksmanshipBonuses, Is.EqualTo((0d, 0d, 0d)));
                    selection.SelectSingle(member, false);
                    member.Progression.AwardExperience(450);
                    long before = member.Progression.SkillPoints;
                    Assert.That(hud.ToggleSkillInvestment(), Is.True);
                    yield return null;
                    Hover("Growth Q");
                    yield return null;
                    Assert.That(GameObject.Find("Investment Skill Tooltip").GetComponent<Text>().text,
                        Does.Contain(UiText.Get(common.LabelKey)));
                    for (int rank = 0; rank <= i; rank++) ClickRosterTestButton("Invest Q");
                    Assert.That(member.Progression.SkillRank(GrowthSkill.Q), Is.EqualTo(i + 1));
                    points[i] = before - i - 1;
                    Assert.That(member.Progression.SkillPoints, Is.EqualTo(points[i]));
                    Assert.That(hud.CloseSkillInvestment(), Is.True);
                    var (accuracy, critical, damage) = ClassSkills.Marksmanship(ClassSkills.Rifleman, i + 1);
                    Assert.That(actor.MarksmanshipBonuses, Is.EqualTo((accuracy, critical, damage)));
                    Hover("Skill Q");
                    yield return null;
                    Assert.That(GameObject.Find("Training Tooltip").GetComponent<Text>().text, Is.EqualTo(UiText.Get("TrainingTooltip",
                        UiText.Get(common.LabelKey), i + 1, accuracy * 100, critical * 100, damage * 100)));
                }

                var javelin = command.SquadMembers[3];
                selection.SelectSingle(javelin, false);
                javelin.Progression.AwardExperience(3000);
                for (int rank = 0; rank < 3; rank++)
                    Assert.That(command.InvestSkill(javelin, GrowthSkill.Training, rank), Is.EqualTo(InvestmentResult.Applied));
                var binoculars = SkillCatalog.Resolve(ClassSkills.Javelin, GrowthSkill.E, auxiliary: true);
                Assert.That(binoculars.TryRank(javelin.Progression, out var binocularRank), Is.True);
                Assert.That(javelin.SkillOrders.EnergyCost(binoculars, binocularRank, Time.timeAsDouble), Is.EqualTo(20));
                Assert.That(hud.ToggleSkillInvestment(), Is.True);
                yield return null;
                Hover("Growth Training");
                yield return null;
                Assert.That(GameObject.Find("Investment Skill Tooltip").GetComponent<Text>().text,
                    Does.Contain(UiText.Get("GrowthHeavyEquipmentTraining", 10)));
                ClickRosterTestButton("Invest Training");
                Assert.That(javelin.SkillOrders.EnergyCost(binoculars, binocularRank, Time.timeAsDouble), Is.EqualTo(18));
                Assert.That(command.SquadMembers[0].SkillOrders.EnergyCost(ClassSkills.ReconRadar,
                    new SkillRankData(20, 60), Time.timeAsDouble), Is.EqualTo(20));
                Assert.That(hud.CloseSkillInvestment(), Is.True);

                ClickRosterTestButton("Pause Match");
                ClickRosterTestButton("Save and End Match Session");
                ClickRosterTestButton("Confirm Match Save");
                yield return null;
                yield return null;
                command = UnityEngine.Object.FindFirstObjectByType<UnitCommand>();
                ClickRosterTestButton("Match Save Browser");
                if (GameObject.Find("Open Manual Saves").GetComponent<Button>().interactable)
                    ClickRosterTestButton("Open Manual Saves");
                ClickRosterTestButton("Continue Slot 0");
                yield return null;
                yield return null;

                for (int i = 0; i < points.Length; i++)
                {
                    var member = command.SquadMembers.Single(value => value.DeploymentMember.Id == ids[i]);
                    Assert.That(member.Progression.SkillRank(GrowthSkill.Q), Is.EqualTo(i + 1));
                    Assert.That(member.Progression.SkillPoints, Is.EqualTo(points[i]));
                    Assert.That(member.GetComponent<Combatant>().MarksmanshipBonuses,
                        Is.EqualTo(ClassSkills.Marksmanship(ClassSkills.Rifleman, i + 1)));
                }

                javelin = command.SquadMembers.Single(value => value.DeploymentMember.Id == ids[3]);
                Assert.That(javelin.Progression.SkillRank(GrowthSkill.Training), Is.EqualTo(4));
                Assert.That(javelin.SkillOrders.EnergyCost(binoculars, binocularRank, Time.timeAsDouble), Is.EqualTo(18));
            }
            finally
            {
                UnitCommand.SelectMap01RosterTest(false);
                UnitCommand.Map01RosterTestDirectoryOverride = null;
                if (Directory.Exists(folder)) Directory.Delete(folder, true);
            }

            static void Hover(string name)
            {
                var pointer = new UnityEngine.EventSystems.PointerEventData(UnityEngine.EventSystems.EventSystem.current);
                GameObject.Find(name).GetComponent<UnityEngine.EventSystems.EventTrigger>().OnPointerEnter(pointer);
            }
        }

        [UnityTest]
        public IEnumerator Map01TrainingPreservesAnActiveChargeTimerAndRestoresRadioRecovery()
        {
            string folder = Path.Combine(Path.GetTempPath(), "TaskForce-TrainingRecharge-" + Guid.NewGuid().ToString("N"));
            UnitCommand.SelectMap01RosterTest(false);
            UnitCommand.Map01RosterTestDirectoryOverride = folder;
            try
            {
                yield return SceneManager.LoadSceneAsync("Map01");
                yield return null;
                ClickRosterTestButton("Toggle Map01 roster test");
                yield return null;
                yield return null;
                var command = UnityEngine.Object.FindFirstObjectByType<UnitCommand>();
                GameObject.Find("Team Name").GetComponent<InputField>().text = "Training recharge";
                ClickRosterTestButton("Map01 Test Add sniper");
                ClickRosterTestButton("Map01 Test Add radio-operator");
                ClickRosterTestButton("Leader 1");
                ClickRosterTestButton("Start combat");
                yield return null;
                yield return null;

                var sniper = command.SquadMembers[0];
                var radio = command.SquadMembers[1];
                var radioActor = radio.GetComponent<Combatant>();
                var selection = command.GetComponent<UnitSelection>();
                var hud = UnityEngine.Object.FindFirstObjectByType<PrototypeHud>();
                var focus = ClassSkills.SniperFocusedStatus;
                var fixture = new RechargeCheckpoint { id = focus.Id, count = 2, maximum = 4, remaining = 12 };
                sniper.SkillOrders.RestoreRecharges(new System.Collections.Generic.Dictionary<string, SkillRecharge>
                {
                    [focus.Id] = SkillRecharge.FromCheckpoint(fixture, Time.timeAsDouble)
                });

                selection.SelectSingle(sniper, false);
                sniper.Progression.AwardExperience(3000);
                Assert.That(command.InvestSkill(sniper, GrowthSkill.R, 0), Is.EqualTo(InvestmentResult.Applied));
                for (int rank = 0; rank < 3; rank++)
                    Assert.That(command.InvestSkill(sniper, GrowthSkill.Training, rank), Is.EqualTo(InvestmentResult.Applied));
                var beforeTraining = sniper.SkillOrders.Read(focus, Time.timeAsDouble);
                Assert.That((beforeTraining.Charges, beforeTraining.Maximum), Is.EqualTo((2, 4)));
                Assert.That(hud.ToggleSkillInvestment(), Is.True);
                yield return null;
                Assert.That(TrainingTooltip(), Does.Contain(UiText.Get("GrowthSniperMasteryCharges", 5, 30d)));
                ClickRosterTestButton("Invest Training");
                Assert.That(sniper.Progression.SkillRank(GrowthSkill.Training), Is.EqualTo(4));
                var trained = sniper.SkillOrders.Read(focus, Time.timeAsDouble);
                Assert.That((trained.Charges, trained.Maximum), Is.EqualTo((2, 5)));
                Assert.That(trained.Seconds, Is.EqualTo(beforeTraining.Seconds).Within(.25));
                Assert.That(hud.CloseSkillInvestment(), Is.True);

                selection.SelectSingle(radio, false);
                radio.Progression.AwardExperience(450);
                for (int rank = 0; rank < 2; rank++)
                    Assert.That(command.InvestSkill(radio, GrowthSkill.Training, rank), Is.EqualTo(InvestmentResult.Applied));
                double baseRecovery = radioActor.RecoveryRate(GrowthAttribute.Energy);
                Assert.That(hud.ToggleSkillInvestment(), Is.True);
                yield return null;
                Assert.That(TrainingTooltip(), Does.Contain(UiText.Get("GrowthEnergyRecoveryBonus", .5d)));
                ClickRosterTestButton("Invest Training");
                Assert.That(radioActor.RecoveryRate(GrowthAttribute.Energy) - baseRecovery, Is.EqualTo(.5d).Within(.001));
                Assert.That(radioActor.TrySpendEnergy(20), Is.True);
                double priorEnergy = radioActor.Energy;
                radioActor.AdvanceRecoveryFrame(Time.timeAsDouble, 1);
                Assert.That(radioActor.Energy - priorEnergy, Is.EqualTo(baseRecovery + .5d).Within(.001));
                Assert.That(hud.CloseSkillInvestment(), Is.True);

                ClickRosterTestButton("Pause Match");
                ClickRosterTestButton("Save and End Match Session");
                ClickRosterTestButton("Confirm Match Save");
                yield return null;
                yield return null;
                command = UnityEngine.Object.FindFirstObjectByType<UnitCommand>();
                ClickRosterTestButton("Match Save Browser");
                if (GameObject.Find("Open Manual Saves").GetComponent<Button>().interactable)
                    ClickRosterTestButton("Open Manual Saves");
                ClickRosterTestButton("Continue Slot 0");
                yield return null;
                yield return null;

                sniper = command.SquadMembers[0];
                radio = command.SquadMembers[1];
                double now = Time.timeAsDouble;
                var restored = sniper.SkillOrders.Read(focus, now);
                Assert.That((restored.Charges, restored.Maximum), Is.EqualTo((2, 5)));
                Assert.That(restored.Seconds, Is.EqualTo(trained.Seconds).Within(.5));
                var following = sniper.SkillOrders.Read(focus, now + restored.Seconds + .01);
                Assert.That((following.Charges, following.Maximum), Is.EqualTo((3, 5)));
                Assert.That(following.Seconds, Is.EqualTo(29.99).Within(.05));
                Assert.That(radio.Progression.SkillRank(GrowthSkill.Training), Is.EqualTo(3));
                Assert.That(radio.GetComponent<Combatant>().RecoveryRate(GrowthAttribute.Energy), Is.EqualTo(baseRecovery + .5d));
            }
            finally
            {
                UnitCommand.SelectMap01RosterTest(false);
                UnitCommand.Map01RosterTestDirectoryOverride = null;
                if (Directory.Exists(folder)) Directory.Delete(folder, true);
            }

            static string TrainingTooltip()
            {
                var hover = new UnityEngine.EventSystems.PointerEventData(UnityEngine.EventSystems.EventSystem.current);
                GameObject.Find("Growth Training").GetComponent<UnityEngine.EventSystems.EventTrigger>().OnPointerEnter(hover);
                return GameObject.Find("Investment Skill Tooltip").GetComponent<Text>().text;
            }
        }

        [UnityTest]
        public IEnumerator Map01TrainingShowsAndRestoresThreeBinocularBindingsAndScoutStealth()
        {
            string folder = Path.Combine(Path.GetTempPath(), "TaskForce-TrainingSight-" + Guid.NewGuid().ToString("N"));
            UnitCommand.SelectMap01RosterTest(false);
            UnitCommand.Map01RosterTestDirectoryOverride = folder;
            try
            {
                yield return SceneManager.LoadSceneAsync("Map01");
                yield return null;
                ClickRosterTestButton("Toggle Map01 roster test");
                yield return null;
                yield return null;

                var command = UnityEngine.Object.FindFirstObjectByType<UnitCommand>();
                GameObject.Find("Team Name").GetComponent<InputField>().text = "Training sight";
                ClickRosterTestButton("Map01 Test Add scout");
                ClickRosterTestButton("Map01 Test Add sniper");
                ClickRosterTestButton("Map01 Test Add javelin");
                ClickRosterTestButton("Leader 1");
                ClickRosterTestButton("Start combat");
                yield return null;
                yield return null;

                var encounter = command.ActiveEncounter;
                var input = command.GetComponent<RtsInputController>();
                var selection = command.GetComponent<UnitSelection>();
                var hud = UnityEngine.Object.FindFirstObjectByType<PrototypeHud>();
                var centerPoints = new Vector3[3];
                var activeIds = new Guid[3];
                for (int i = 0; i < command.SquadMembers.Count; i++)
                {
                    var member = command.SquadMembers[i];
                    var actor = member.GetComponent<Combatant>();
                    selection.SelectSingle(member, false);
                    member.Progression.AwardExperience(450);
                    int required = i == 0 ? 3 : 2;
                    for (int rank = 0; rank < required - 1; rank++)
                        Assert.That(command.InvestSkill(member, GrowthSkill.Training, rank), Is.EqualTo(InvestmentResult.Applied));

                    Assert.That(hud.ToggleSkillInvestment(), Is.True);
                    var hover = new UnityEngine.EventSystems.PointerEventData(UnityEngine.EventSystems.EventSystem.current);
                    GameObject.Find("Growth Training").GetComponent<UnityEngine.EventSystems.EventTrigger>().OnPointerEnter(hover);
                    yield return null;
                    string preview = GameObject.Find("Investment Skill Tooltip").GetComponent<Text>().text;
                    Assert.That(preview, Does.Contain(UiText.Get("SkillBinocularsTooltip",
                        UiText.Get("SkillTrainingBinoculars"), 600f, 100f, 5d, 20, 20d)));
                    if (i == 0)
                    {
                        Assert.That(preview, Does.Contain(UiText.Get("SkillReconStealth")));
                        Assert.That(preview, Does.Contain(UiText.Get("SkillRadarRate", 1d)));
                    }
                    Assert.That(hud.CloseSkillInvestment(), Is.True);
                    if (!command.AuxiliarySkills) input.ToggleSkillPanel();
                    var binoculars = command.ActiveDefinition(GrowthSkill.E);
                    Assert.That(binoculars.Id, Is.EqualTo(ClassSkills.TrainingBinoculars.Id));
                    Assert.That(binoculars.RequiredRank, Is.EqualTo(required));
                    input.PressSkill(GrowthSkill.E, false);
                    Assert.That(input.SkillInputResult, Is.EqualTo(SkillResult.Locked));
                    Assert.That(command.InvestSkill(member, GrowthSkill.Training, required - 1), Is.EqualTo(InvestmentResult.Applied));

                    if (i == 0)
                    {
                        Assert.That(command.ActiveDefinition(GrowthSkill.W), Is.SameAs(ClassSkills.ReconStealth));
                        input.PressSkill(GrowthSkill.W, false);
                        Assert.That(actor.IsConcealed(Time.timeAsDouble), Is.True);
                        double beforeUpkeep = actor.Energy;
                        actor.AdvanceClassSkills(Time.timeAsDouble, 1);
                        Assert.That(actor.Energy, Is.EqualTo(beforeUpkeep - 1).Within(.001));
                    }
                    else Assert.That(command.ActiveDefinition(GrowthSkill.W), Is.Null);

                    var point = actor.transform.position + Vector3.right * (125 + i * 20);
                    double beforeCast = actor.Energy;
                    input.PressSkill(GrowthSkill.E, false);
                    Assert.That(input.SubmitAimedSkill(new SkillTarget(point)), Is.EqualTo(SkillResult.Applied));
                    Assert.That(actor.Energy, Is.EqualTo(beforeCast - 20).Within(.001));
                    var reveal = encounter.FlareVision.Areas.Last();
                    centerPoints[i] = point;
                    activeIds[i] = reveal.Id;
                    Assert.That(reveal.Radius, Is.EqualTo(100));
                    Assert.That(reveal.ExpiresAt - Time.timeAsDouble, Is.EqualTo(5).Within(.01));
                    Assert.That(reveal.Covers(point, Time.timeAsDouble), Is.True);
                    Assert.That(reveal.Covers(point, reveal.ExpiresAt), Is.False);
                    Assert.That(member.SkillOrders.Read(binoculars, Time.timeAsDouble).Seconds, Is.EqualTo(20).Within(.05));
                }

                ClickRosterTestButton("Pause Match");
                ClickRosterTestButton("Save and End Match Session");
                ClickRosterTestButton("Confirm Match Save");
                yield return null;
                yield return null;
                command = UnityEngine.Object.FindFirstObjectByType<UnitCommand>();
                ClickRosterTestButton("Match Save Browser");
                if (GameObject.Find("Open Manual Saves").GetComponent<Button>().interactable)
                    ClickRosterTestButton("Open Manual Saves");
                ClickRosterTestButton("Continue Slot 0");
                yield return null;
                yield return null;

                encounter = command.ActiveEncounter;
                for (int i = 0; i < centerPoints.Length; i++)
                {
                    var member = command.SquadMembers[i];
                    var binoculars = SkillCatalog.Resolve(member.DeploymentMember.RoleId, GrowthSkill.E, auxiliary: true);
                    Assert.That(member.Progression.SkillRank(GrowthSkill.Training), Is.EqualTo(i == 0 ? 3 : 2));
                    Assert.That(member.SkillOrders.Read(binoculars, Time.timeAsDouble).Seconds, Is.InRange(18, 20));
                    var reveal = encounter.FlareVision.Areas.Single(area => area.Id == activeIds[i]);
                    Assert.That(reveal.Covers(centerPoints[i], Time.timeAsDouble), Is.True);
                }
                var scout = command.SquadMembers[0];
                var scoutActor = scout.GetComponent<Combatant>();
                Assert.That(scoutActor.IsConcealed(Time.timeAsDouble), Is.True);
                selection = command.GetComponent<UnitSelection>();
                selection.SelectSingle(scout, false);
                input = command.GetComponent<RtsInputController>();
                if (!command.AuxiliarySkills) input.ToggleSkillPanel();
                input.PressSkill(GrowthSkill.W, false);
                Assert.That(scoutActor.StealthEnabled, Is.False);
                double offEnergy = scoutActor.Energy;
                scoutActor.AdvanceClassSkills(Time.timeAsDouble, 1);
                Assert.That(scoutActor.Energy, Is.EqualTo(offEnergy));
            }
            finally
            {
                UnitCommand.SelectMap01RosterTest(false);
                UnitCommand.Map01RosterTestDirectoryOverride = null;
                if (Directory.Exists(folder)) Directory.Delete(folder, true);
            }
        }

        [UnityTest]
        public IEnumerator Map01RadioSurveyBrightensOnlyEligibleTerrainAndResumesUntilExpiry()
        {
            string folder = Path.Combine(Path.GetTempPath(), "TaskForce-RadioShade-" + Guid.NewGuid().ToString("N"));
            UnitCommand.SelectMap01RosterTest(false);
            UnitCommand.Map01RosterTestDirectoryOverride = folder;
            try
            {
                yield return SceneManager.LoadSceneAsync("Map01");
                yield return null;
                ClickRosterTestButton("Toggle Map01 roster test");
                yield return null;
                yield return null;
                var command = UnityEngine.Object.FindFirstObjectByType<UnitCommand>();
                GameObject.Find("Team Name").GetComponent<InputField>().text = "Radio terrain survey";
                ClickRosterTestButton("Map01 Test Add radio-operator");
                ClickRosterTestButton("Leader 1");
                ClickRosterTestButton("Start combat");
                yield return null;
                yield return null;

                var encounter = command.ActiveEncounter;
                var radio = command.SquadMembers.Single();
                var center = Map01Probe.CampfirePad;
                Assert.That(encounter.PlacementFloors.FloorAt(center), Is.EqualTo(1));
                var shade = encounter.ReadExplorationShade();
                int width = shade.width;
                var bounds = encounter.ExplorationShadeBounds;
                var coarsePoints = Enumerable.Range(0, width * width)
                    .Select(cell => Encounter.GroundExplorationSamplePoint(bounds, width, cell % width, cell / width)).ToArray();
                var remote = coarsePoints.First(point => Vector3.Distance(point, center) > 1400 &&
                    UnityEngine.AI.NavMesh.SamplePosition(point, out _, 2, UnityEngine.AI.NavMesh.AllAreas));
                Assert.That(UnityEngine.AI.NavMesh.SamplePosition(remote, out var nav, 2, UnityEngine.AI.NavMesh.AllAreas), Is.True);
                Assert.That(radio.Navigation.Agent.Warp(nav.position), Is.True);
                command.GetComponent<UnitSelection>().SelectSingle(radio, false);
                encounter.InvalidateExplorationShade();

                int groundCell = FindCell(bounds, width, center);
                Assert.That(ShadeAlpha(groundCell), Is.GreaterThan(0));
                Assert.That(encounter.CanSquadSee(center), Is.False);
                int outside = Array.FindIndex(coarsePoints, point => Vector3.Distance(point, center) > 550 &&
                    !encounter.LayeredExplorationShadeBounds.Contains(MapRoute.Flat(point)) && !encounter.CanExploreMapPoint(point));
                Assert.That(outside, Is.GreaterThanOrEqualTo(0));
                Assert.That(encounter.ReadExplorationShade().GetPixels32()[outside].a, Is.GreaterThan(0));

                Assert.That(command.InvestSkill(radio, GrowthSkill.E, 0), Is.EqualTo(InvestmentResult.Applied));
                var input = command.GetComponent<RtsInputController>();
                input.PressSkill(GrowthSkill.E, false);
                Assert.That(input.SubmitAimedSkill(new SkillTarget(center)), Is.EqualTo(SkillResult.Applied));
                var survey = encounter.ActiveRadioSurveys(Time.timeAsDouble).Single();
                Assert.That(ShadeAlpha(groundCell), Is.Zero);
                Assert.That(ShadeAlpha(outside), Is.GreaterThan(0));
                Assert.That(encounter.CanSquadSee(center), Is.False);
                Assert.That(GameObject.Find("Minimap exploration shade").GetComponent<RawImage>().texture,
                    Is.SameAs(encounter.ReadExplorationShade()));
                Assert.That(input.CameraController.ViewCamera.GetComponent<Map01ExplorationCamera>().Encounter,
                    Is.SameAs(encounter));

                ClickRosterTestButton("Pause Match");
                ClickRosterTestButton("Save and End Match Session");
                ClickRosterTestButton("Confirm Match Save");
                yield return null;
                yield return null;
                command = UnityEngine.Object.FindFirstObjectByType<UnitCommand>();
                ClickRosterTestButton("Match Save Browser");
                if (GameObject.Find("Open Manual Saves").GetComponent<Button>().interactable)
                    ClickRosterTestButton("Open Manual Saves");
                ClickRosterTestButton("Continue Slot 0");
                yield return null;
                yield return null;

                encounter = command.ActiveEncounter;
                var restored = encounter.ActiveRadioSurveys(Time.timeAsDouble).Single();
                Assert.That((restored.Id, restored.Center, restored.Radius), Is.EqualTo((survey.Id, survey.Center, survey.Radius)));
                Assert.That(ShadeAlpha(groundCell), Is.Zero);
                Assert.That(encounter.ActiveRadioSurveys(restored.ExpiresAt), Is.Empty);
                Assert.That(ShadeAlpha(groundCell), Is.GreaterThan(0));

                byte ShadeAlpha(int cell) => encounter.ReadExplorationShade().GetPixels32()[cell].a;
            }
            finally
            {
                UnitCommand.SelectMap01RosterTest(false);
                UnitCommand.Map01RosterTestDirectoryOverride = null;
                if (Directory.Exists(folder)) Directory.Delete(folder, true);
            }

            static int FindCell(Rect bounds, int size, Vector3 point)
            {
                var uv = (MapRoute.Flat(point) - bounds.min) / bounds.size;
                return Mathf.FloorToInt(uv.y * size) * size + Mathf.FloorToInt(uv.x * size);
            }
        }

        [UnityTest]
        public IEnumerator Map01StaticSupportSharesExplorationShadeAndSupplyVisibilityAcrossContinue()
        {
            string folder = Path.Combine(Path.GetTempPath(), "TaskForce-Map01StaticExploration-" + Guid.NewGuid().ToString("N"));
            UnitCommand.SelectMap01RosterTest(false);
            UnitCommand.Map01RosterTestDirectoryOverride = folder;
            try
            {
                yield return SceneManager.LoadSceneAsync("Map01");
                yield return null;
                ClickRosterTestButton("Toggle Map01 roster test");
                yield return null;
                yield return null;
                var command = UnityEngine.Object.FindFirstObjectByType<UnitCommand>();
                GameObject.Find("Team Name").GetComponent<InputField>().text = "Static exploration";
                ClickRosterTestButton("Map01 Test Add rifleman");
                ClickRosterTestButton("Map01 Test Add uav-operator");
                ClickRosterTestButton("Leader 1");
                ClickRosterTestButton("Start combat");
                yield return null;
                yield return null;

                var encounter = command.ActiveEncounter;
                Assert.That(encounter.IsProductionSurvival && encounter.IsolatedRoleRoster, Is.True);
                var owner = command.SquadMembers[1];
                var input = command.GetComponent<RtsInputController>();
                command.GetComponent<UnitSelection>().SelectSingle(owner, false);
                owner.Progression.AwardExperience(3000);
                Assert.That(command.InvestSkill(owner, GrowthSkill.Q, 0), Is.EqualTo(InvestmentResult.Applied));
                var skill = command.ActiveDefinition(GrowthSkill.W);
                for (int rank = 0; rank < 4; rank++)
                {
                    Assert.That(command.InvestSkill(owner, GrowthSkill.W, rank), Is.EqualTo(InvestmentResult.Applied));
                    Assert.That(skill.TryGetRank(rank + 1, out var data), Is.True);
                    Assert.That(data.AreaRadius, Is.EqualTo(150 + 50 * rank));
                }

                yield return new WaitForSecondsRealtime(.15f);
                var hover = new UnityEngine.EventSystems.PointerEventData(UnityEngine.EventSystems.EventSystem.current);
                GameObject.Find("Skill W").GetComponent<UnityEngine.EventSystems.EventTrigger>().OnPointerEnter(hover);
                yield return new WaitForSecondsRealtime(.15f);
                Assert.That(GameObject.Find("Training Tooltip").GetComponent<Text>().text,
                    Does.Contain(UiText.Get("SkillStaticSupportVisionRadius", 300)));

                var origin = owner.transform.position;
                var bounds = encounter.ExplorationShadeBounds;
                var shade = encounter.ReadExplorationShade();
                int width = shade.width;
                Vector3 Sample(int cell) => Encounter.GroundExplorationSamplePoint(bounds, width, cell % width, cell / width);
                float Opacity(int cell) => encounter.ReadExplorationShade().GetPixel(cell % width, cell / width).a;
                var darkCells = Enumerable.Range(0, width * width).Where(cell =>
                {
                    var point = Sample(cell);
                    float distance = Vector3.Distance(origin, point);
                    return distance > 220 && distance < 285 &&
                        !encounter.LayeredExplorationShadeBounds.Contains(MapRoute.Flat(point)) &&
                        shade.GetPixel(cell % width, cell / width).a > 0 && !encounter.CanExploreMapPoint(point);
                }).ToArray();

                input.PressSkill(GrowthSkill.W, false);
                Assert.That(input.SkillInputResult, Is.EqualTo(SkillResult.Applied));
                int revealed = darkCells.Where(cell => Opacity(cell) == 0 && encounter.CanExploreMapPoint(Sample(cell)) &&
                    MapRoute.TryGround(MapRoute.Flat(Sample(cell)), out var ground) &&
                    encounter.SupplyVisibility(Crate(ground)) == SupplyMarkerVisibility.Normal).DefaultIfEmpty(-1).First();
                Assert.That(revealed, Is.GreaterThanOrEqualTo(0), "W should reveal previously dark terrain and ordinary ground supplies.");
                Assert.That(MapRoute.TryGround(MapRoute.Flat(Sample(revealed)), out var supplyPoint), Is.True);
                var crate = Crate(supplyPoint);
                Assert.That(encounter.CaptureCheckpoint(out var before, isolatedRoster: true), Is.EqualTo(CheckpointStatus.Ok));
                var recorded = before.entities.staticSupport.Single();
                Assert.That(recorded.position, Is.EqualTo(origin));
                Assert.That(recorded.radius, Is.EqualTo(300));
                Assert.That(recorded.duration, Is.EqualTo(135));

                ClickRosterTestButton("Pause Match");
                ClickRosterTestButton("Save and End Match Session");
                ClickRosterTestButton("Confirm Match Save");
                yield return null;
                yield return null;
                command = UnityEngine.Object.FindFirstObjectByType<UnitCommand>();
                ClickRosterTestButton("Match Save Browser");
                if (GameObject.Find("Open Manual Saves").GetComponent<Button>().interactable)
                    ClickRosterTestButton("Open Manual Saves");
                ClickRosterTestButton("Continue Slot 0");
                yield return null;
                yield return null;

                encounter = command.ActiveEncounter;
                Assert.That(encounter.CaptureCheckpoint(out var restored, isolatedRoster: true), Is.EqualTo(CheckpointStatus.Ok));
                var row = restored.entities.staticSupport.Single();
                Assert.That((row.id, row.position, row.radius, row.duration),
                    Is.EqualTo((recorded.id, recorded.position, recorded.radius, recorded.duration)));
                Assert.That(row.remaining, Is.EqualTo(recorded.remaining).Within(.5));
                Assert.That(encounter.CanExploreMapPoint(Sample(revealed)), Is.True);
                Assert.That(encounter.SupplyVisibility(crate), Is.EqualTo(SupplyMarkerVisibility.Normal));
                Assert.That(Opacity(revealed), Is.Zero);
                Assert.That(GameObject.Find("Minimap exploration shade").GetComponent<RawImage>().texture,
                    Is.SameAs(encounter.ReadExplorationShade()));
                Assert.That(command.GetComponent<RtsInputController>().CameraController.ViewCamera
                    .GetComponent<Map01ExplorationCamera>().Encounter, Is.SameAs(encounter));
                double end = Time.timeAsDouble + row.remaining + .01;
                encounter.AdvanceStaticSupport(end);
                Assert.That(encounter.CanExploreMapPoint(Sample(revealed)), Is.False);
                Assert.That(encounter.SupplyVisibility(crate), Is.EqualTo(SupplyMarkerVisibility.Hidden));
                Assert.That(Opacity(revealed), Is.GreaterThan(0));
                Assert.That(command.SquadMembers[1].SkillOrders.Read(skill, end).Seconds, Is.EqualTo(150).Within(.05));

                static SupplyCrate Crate(Vector3 point) =>
                    SupplyCrate.CreateBundle(point, InventoryCatalog.FindPickup("energy"), 1, 1, SupplySource.Dropped);
            }
            finally
            {
                UnitCommand.SelectMap01RosterTest(false);
                UnitCommand.Map01RosterTestDirectoryOverride = null;
                if (Directory.Exists(folder)) Directory.Delete(folder, true);
            }
        }

        [UnityTest]
        public IEnumerator Map01SilenceBlocksNewSupportButAllowsShutdownAndReservedCompletion()
        {
            const string scene = "Map01";
            var profile = new TraitProfile();
            yield return SceneManager.LoadSceneAsync(scene);
            yield return null;
            var command = UnityEngine.Object.FindFirstObjectByType<UnitCommand>();
            Assert.That(command.DeployIsolatedRoleRoster(new[] { MatchCoreRules.BioEnhancedOperativeId,
                DevelopmentRoleCatalog.ElectronicWarfareRoleId }, 0, profile), Is.True);
            yield return null;

            var encounter = command.ActiveEncounter;
            var bio = command.SquadMembers[0];
            var survey = command.SquadMembers[1];
            var bioActor = bio.GetComponent<Combatant>();
            var surveyActor = survey.GetComponent<Combatant>();
            var input = command.GetComponent<RtsInputController>();
            var selection = command.GetComponent<UnitSelection>();
            var pad = Map01Probe.CampfirePad;
            Assert.That(Map01Probe.InstallationResumeFixture.WarpForPlacement(bio, pad, Vector3.right), Is.True);
            Assert.That(Map01Probe.InstallationResumeFixture.WarpForPlacement(survey, pad, Vector3.back), Is.True);
            bio.Progression.AwardExperience(3000);
            survey.Progression.AwardExperience(3000);
            selection.SelectSingle(bio, false);
            Assert.That(command.InvestSkill(bio, GrowthSkill.E, 0), Is.EqualTo(InvestmentResult.Applied));
            input.PressSkill(GrowthSkill.E, false);
            Assert.That(bioActor.BioProtectionActive, Is.True);
            selection.SelectSingle(survey, false);
            Assert.That(command.InvestSkill(survey, GrowthSkill.W, 0), Is.EqualTo(InvestmentResult.Applied));
            var facilitySkill = command.ActiveDefinition(GrowthSkill.W);
            input.PressSkill(GrowthSkill.W, false);
            Assert.That(input.SubmitAimedSkill(new SkillTarget(pad)), Is.EqualTo(SkillResult.Preparing));
            double surveyEnergy = surveyActor.Energy;

            Assert.That(encounter.SetSilenceAuraMarker(pad), Is.True);
            selection.SelectSingle(bio, false);
            double bioEnergy = bioActor.Energy;
            Assert.That(bio.SkillOrders.Read(ClassSkills.BioProtection, Time.timeAsDouble).Status, Is.EqualTo(SkillResult.None));
            input.PressSkill(GrowthSkill.E, false);
            Assert.That(bioActor.BioProtectionActive, Is.False);
            input.PressSkill(GrowthSkill.E, false);
            Assert.That(input.SkillInputResult, Is.EqualTo(SkillResult.Silenced));
            Assert.That(bioActor.Energy, Is.EqualTo(bioEnergy));
            var blocked = bio.SkillOrders.Read(ClassSkills.BioProtection, Time.timeAsDouble);
            Assert.That((blocked.Status, blocked.Charges, blocked.Seconds), Is.EqualTo((SkillResult.Silenced, 1, 0d)));

            Assert.That(encounter.CaptureCheckpoint(out var checkpoint, isolatedRoster: true), Is.EqualTo(CheckpointStatus.Ok));
            var saved = MapMatchCheckpoint.DecodePayload(JsonUtility.ToJson(checkpoint));
            yield return SceneManager.LoadSceneAsync(scene);
            yield return null;
            command = UnityEngine.Object.FindFirstObjectByType<UnitCommand>();
            Assert.That(command.ResumeIsolatedRoleRoster(saved, profile), Is.EqualTo(CheckpointStatus.Ok));
            encounter = command.ActiveEncounter;
            survey = command.SquadMembers[1];
            surveyActor = survey.GetComponent<Combatant>();
            selection = command.GetComponent<UnitSelection>();
            selection.SelectSingle(survey, false);
            input = command.GetComponent<RtsInputController>();
            Assert.That(surveyActor.ActiveSkillSuppressed, Is.True);
            Assert.That(survey.SkillOrders.Result, Is.EqualTo(SkillResult.Preparing));
            double finish = Time.timeAsDouble + 2.1;
            survey.SkillOrders.Advance(finish);
            survey.SkillOrders.Advance(finish);
            Assert.That(encounter.Installations.Count(site => site.Kind == InstallationKind.SurveyFacility), Is.EqualTo(1));
            Assert.That(surveyActor.Energy, Is.EqualTo(surveyEnergy - 30));
            Assert.That(survey.SkillOrders.Read(facilitySkill, finish).Status, Is.EqualTo(SkillResult.Silenced));

            yield return new WaitForSecondsRealtime(.15f);
            Assert.That(GameObject.Find("ReceivedAuraSilence"), Is.Not.Null);
            var outside = surveyActor.transform.position + Vector3.forward * (SilenceAuraMarker.Radius + 1);
            Assert.That(encounter.SetSilenceAuraMarker(outside), Is.True);
            Assert.That(surveyActor.ActiveSkillSuppressed, Is.False);
            Assert.That(survey.SkillOrders.Read(facilitySkill, finish).Status, Is.EqualTo(SkillResult.Cooldown));
            yield return new WaitForSecondsRealtime(.15f);
            Assert.That(GameObject.Find("ReceivedAuraSilence"), Is.Null);
        }

        [UnityTest]
        public IEnumerator Map01ScoutAndSurveyFacilitiesWalkCancelAndRestoreTheirPlacement()
        {
            string folder = Path.Combine(Path.GetTempPath(), "TaskForce-ExplorationFacilities-" + Guid.NewGuid().ToString("N"));
            float speed = Time.timeScale;
            UnitCommand.SelectMap01RosterTest(false);
            UnitCommand.Map01RosterTestDirectoryOverride = folder;
            try
            {
                yield return SceneManager.LoadSceneAsync("Map01");
                yield return null;
                ClickRosterTestButton("Toggle Map01 roster test");
                yield return null;
                yield return null;
                var command = UnityEngine.Object.FindFirstObjectByType<UnitCommand>();
                GameObject.Find("Team Name").GetComponent<InputField>().text = "Exploration facilities";
                ClickRosterTestButton("Map01 Test Add scout");
                ClickRosterTestButton("Map01 Test Add electronic-warfare-specialist");
                ClickRosterTestButton("Leader 1");
                ClickRosterTestButton("Start combat");
                yield return null;
                yield return null;
                var encounter = command.ActiveEncounter;
                var scout = command.SquadMembers[0];
                var survey = command.SquadMembers[1];
                var input = command.GetComponent<RtsInputController>();
                var selection = command.GetComponent<UnitSelection>();

                foreach (var unit in command.SquadMembers)
                {
                    unit.Progression.AwardExperience(3000);
                    selection.SelectSingle(unit, false);
                    Assert.That(command.InvestSkill(unit, GrowthSkill.W, 0), Is.EqualTo(InvestmentResult.Applied));
                }

                var pad = Map01Probe.CampfirePad;
                Assert.That(scout.Navigation.TrySpawnPosition(pad + Vector3.back * 8, .6f, out var scoutStart), Is.True);
                Assert.That(scout.Navigation.Agent.Warp(scoutStart), Is.True);
                selection.SelectSingle(scout, false);
                var scoutSkill = ClassSkills.ReconRadar;
                var scoutActor = scout.GetComponent<Combatant>();
                double scoutMp = scoutActor.Energy;
                Assert.That(scoutSkill.TryGetRank(1, out var scoutRank), Is.True);
                var scoutDurations = new[] { 120, 130, 150, 180 };
                for (int rank = 1; rank <= 4; rank++)
                {
                    Assert.That(scoutSkill.TryGetRank(rank, out var radarData), Is.True);
                    Assert.That(radarData.InstallationHealth, Is.EqualTo(150));
                    Assert.That(radarData.Energy, Is.EqualTo(30));
                    Assert.That(radarData.Cooldown, Is.EqualTo(60));
                    Assert.That(radarData.AreaRadius, Is.EqualTo(200 + rank * 100));
                    Assert.That(radarData.Duration, Is.EqualTo(scoutDurations[rank - 1]));
                    Assert.That(ClassSkills.SurveyFacility.TryGetRank(rank, out var surveyData), Is.True);
                    Assert.That(surveyData.InstallationHealth, Is.EqualTo(200));
                    Assert.That(surveyData.Energy, Is.EqualTo(30));
                    Assert.That(surveyData.Cooldown, Is.EqualTo(220));
                    Assert.That(surveyData.Preparation, Is.EqualTo(2));
                    Assert.That(surveyData.Duration, Is.EqualTo(180));
                    Assert.That(surveyData.AreaRadius, Is.EqualTo(50 + rank * 50));
                }
                input.PressSkill(GrowthSkill.W, false);
                Assert.That(input.SubmitAimedSkill(new SkillTarget(pad)), Is.EqualTo(SkillResult.Moving));
                Assert.That(scoutActor.Energy, Is.EqualTo(scoutMp));
                Assert.That(scout.SkillOrders.Read(scoutSkill, Time.timeAsDouble).Charges, Is.EqualTo(1));
                Assert.That(command.CancelSelectedSkills(), Is.True);
                Assert.That(encounter.ReconRadarStatus(scout, Time.timeAsDouble).Active, Is.Zero);
                Assert.That(scoutActor.Energy, Is.EqualTo(scoutMp));

                input.PressSkill(GrowthSkill.W, false);
                Assert.That(input.SubmitAimedSkill(new SkillTarget(pad)), Is.EqualTo(SkillResult.Moving));
                Assert.That(scout.Navigation.Agent.Warp(scout.Navigation.Destination), Is.True);
                scout.SkillOrders.Advance(Time.timeAsDouble);
                Assert.That(scout.SkillOrders.Result, Is.EqualTo(SkillResult.Applied));
                var firstRadar = encounter.Installations.Single(site => site.Kind == InstallationKind.ReconRadar);
                Assert.That(firstRadar.Owner, Is.SameAs(scout));
                Assert.That(firstRadar.Health, Is.EqualTo(150));
                Assert.That(firstRadar.RevealRadius, Is.EqualTo(300));
                Assert.That(scoutActor.Energy, Is.EqualTo(scoutMp - 30).Within(.001));
                Assert.That(scout.SkillOrders.Read(scoutSkill, Time.timeAsDouble).Status, Is.EqualTo(SkillResult.Cooldown));

                Assert.That(MapRoute.TryGround(MapRoute.Flat(pad) + Vector2.right * 5, out var secondPad), Is.True);
                Assert.That(Map01Probe.InstallationResumeFixture.WarpForPlacement(scout, secondPad, Vector3.back), Is.True);
                Assert.That(encounter.PlaceReconRadar(scoutActor, secondPad, 0, scoutRank), Is.True);
                Assert.That(encounter.ReconRadarStatus(scout, Time.timeAsDouble).Active, Is.EqualTo(2));
                var surveyActor = survey.GetComponent<Combatant>();
                var surveyPad = Vector3.zero;
                bool surveyPadFound = false;
                foreach (var offset in new[] { Vector2.right * 10, Vector2.up * 6, Vector2.down * 5, Vector2.left * 4 })
                {
                    if (!MapRoute.TryGround(MapRoute.Flat(pad) + offset, out var candidate) ||
                        !survey.Navigation.TrySpawnPosition(candidate + Vector3.back * 8, .6f, out var surveyStart) ||
                        !survey.Navigation.Agent.Warp(surveyStart) ||
                        !encounter.CanPlaceSurveyFacility(surveyActor, candidate, Time.timeAsDouble)) continue;
                    surveyPad = candidate;
                    surveyPadFound = true;
                    break;
                }
                Assert.That(surveyPadFound, Is.True, "The fixture needs a clear and supported second placement footprint.");
                Assert.That(encounter.CanTargetInstallation(scoutActor, surveyPad, InstallationKind.ReconRadar, 0,
                    Time.timeAsDouble), Is.True);
                Assert.That(encounter.CanPlaceReconRadar(scoutActor, surveyPad), Is.False);

                selection.SelectSingle(survey, false);
                var surveySkill = ClassSkills.SurveyFacility;
                double surveyMp = surveyActor.Energy;
                input.PressSkill(GrowthSkill.W, false);
                Assert.That(input.SubmitAimedSkill(new SkillTarget(surveyPad)), Is.EqualTo(SkillResult.Moving));
                Assert.That(surveyActor.Energy, Is.EqualTo(surveyMp));

                Assert.That(encounter.CaptureCheckpoint(out var captured, isolatedRoster: true), Is.EqualTo(CheckpointStatus.Ok));
                Assert.That(encounter.PreviewCheckpoint(captured, out _), Is.EqualTo(CheckpointStatus.Ok));
                var placed = captured.entities.installations.Single(row => row.id == firstRadar.EntityId.ToString("N"));
                Assert.That(placed.resources.lifetime, Is.EqualTo(120));
                Assert.That(placed.owner, Is.EqualTo(scout.UnitId));
                placed.resources = default; // Original radar checkpoint rows remain readable without a resource snapshot.
                Assert.That(placed.Valid, Is.True);

                ClickRosterTestButton("Pause Match");
                ClickRosterTestButton("Save and End Match Session");
                ClickRosterTestButton("Confirm Match Save");
                yield return null;
                yield return null;
                command = UnityEngine.Object.FindFirstObjectByType<UnitCommand>();
                ClickRosterTestButton("Match Save Browser");
                if (GameObject.Find("Open Manual Saves").GetComponent<Button>().interactable)
                    ClickRosterTestButton("Open Manual Saves");
                ClickRosterTestButton("Continue Slot 0");
                yield return null;
                yield return null;

                encounter = command.ActiveEncounter;
                Assert.That(encounter, Is.Not.Null);
                scout = command.SquadMembers[0];
                survey = command.SquadMembers[1];
                surveyActor = survey.GetComponent<Combatant>();
                Assert.That(encounter.ReconRadarStatus(scout, Time.timeAsDouble).Active, Is.EqualTo(2));
                Assert.That(encounter.Installations.Single(site => site.EntityId.ToString("N") == placed.id).Owner, Is.SameAs(scout));
                Assert.That(survey.SkillOrders.Result, Is.EqualTo(SkillResult.Moving));
                Assert.That(survey.Navigation.HasDestination, Is.True);
                Assert.That(survey.Navigation.Agent.Warp(survey.Navigation.Destination), Is.True);
                double now = Time.timeAsDouble;
                survey.SkillOrders.Advance(now);
                Assert.That(survey.SkillOrders.Result, Is.EqualTo(SkillResult.Preparing));
                double before = surveyActor.Energy;
                survey.SkillOrders.Advance(now + 1.95);
                Assert.That(surveyActor.Energy, Is.EqualTo(before));
                selection = command.GetComponent<UnitSelection>();
                selection.SelectSingle(survey, false);
                Assert.That(command.CancelSelectedSkills(), Is.True);
                Assert.That(survey.SkillOrders.Read(surveySkill, now).Charges, Is.EqualTo(1));
                Assert.That(surveyActor.Energy, Is.EqualTo(before));

                input = command.GetComponent<RtsInputController>();
                input.PressSkill(GrowthSkill.W, false);
                Assert.That(input.SubmitAimedSkill(new SkillTarget(surveyPad)), Is.EqualTo(SkillResult.Preparing));
                survey.SkillOrders.Advance(Time.timeAsDouble + 2.05);
                var facility = encounter.Installations.Single(site => site.Kind == InstallationKind.SurveyFacility);
                Assert.That(facility.Owner, Is.SameAs(survey));
                Assert.That(facility.Health, Is.EqualTo(200));
                Assert.That(facility.RevealRadius, Is.EqualTo(100));
                Assert.That(surveyActor.Energy, Is.EqualTo(before - 30).Within(.001));
                Assert.That(encounter.CanPlaceSurveyFacility(surveyActor, pad + Vector3.left * 2, Time.timeAsDouble), Is.False);
                var markers = new System.Collections.Generic.List<Encounter.SupportFacilityMarker>();
                encounter.ReadSupportFacilityMarkers(markers, Time.timeAsDouble);
                Assert.That(markers.Count(marker => marker.Kind == InstallationKind.ReconRadar), Is.EqualTo(2));
            }
            finally
            {
                UnitCommand.SelectMap01RosterTest(false);
                UnitCommand.Map01RosterTestDirectoryOverride = null;
                Time.timeScale = speed;
                if (Directory.Exists(folder)) Directory.Delete(folder, true);
            }
        }

        [UnityTest]
        public IEnumerator Map01SurveyConcealmentSignalsFollowFacilityAndContinue()
        {
            string folder = Path.Combine(Path.GetTempPath(), "TaskForce-Map01SurveySignal-" + Guid.NewGuid().ToString("N"));
            UnitCommand.SelectMap01RosterTest(false);
            UnitCommand.Map01RosterTestDirectoryOverride = folder;
            try
            {
                yield return SceneManager.LoadSceneAsync("Map01");
                yield return null;
                ClickRosterTestButton("Toggle Map01 roster test");
                yield return null;
                yield return null;
                var command = UnityEngine.Object.FindFirstObjectByType<UnitCommand>();
                GameObject.Find("Team Name").GetComponent<InputField>().text = "Survey signal";
                ClickRosterTestButton("Map01 Test Add rifleman");
                ClickRosterTestButton("Map01 Test Add electronic-warfare-specialist");
                ClickRosterTestButton("Leader 1");
                ClickRosterTestButton("Start combat");
                yield return null;
                yield return null;
                var encounter = command.ActiveEncounter;
                Assert.That(encounter.IsProductionSurvival && encounter.IsolatedRoleRoster, Is.True);
                var member = command.SquadMembers[1];
                var input = command.GetComponent<RtsInputController>();
                command.GetComponent<UnitSelection>().SelectSingle(member, false);
                member.Progression.AwardExperience(3000);
                Assert.That(command.InvestSkill(member, GrowthSkill.W, 0), Is.EqualTo(InvestmentResult.Applied));
                Assert.That(command.InvestSkill(member, GrowthSkill.W, 1), Is.EqualTo(InvestmentResult.Applied));
                var skill = command.ActiveDefinition(GrowthSkill.W);
                for (int rank = 1; rank <= 4; rank++)
                {
                    Assert.That(skill.TryGetRank(rank, out var data), Is.True);
                    Assert.That(data.AreaRadius, Is.EqualTo(50 + 50 * rank));
                }

                var pad = Map01Probe.CampfirePad;
                Assert.That(Map01Probe.InstallationResumeFixture.WarpForPlacement(member, pad, Vector3.back), Is.True);
                input.PressSkill(GrowthSkill.W, false);
                Assert.That(input.SubmitAimedSkill(new SkillTarget(pad)), Is.EqualTo(SkillResult.Preparing));
                yield return new WaitForSeconds(2.1f);
                var facility = encounter.Installations.Single(value => value.Kind == InstallationKind.SurveyFacility);
                Assert.That(facility.RevealRadius, Is.EqualTo(150));
                Guid facilityId = facility.EntityId;

                var creaturePoint = new[] { Vector3.right, Vector3.back, Vector3.forward, Vector3.left }
                    .Select(direction => MapRoute.Flat(pad + direction * 45))
                    .Select(point => MapRoute.TryGround(point, out var ground) ? ground : new Vector3(float.NaN, 0, 0))
                    .First(point => float.IsFinite(point.x) && encounter.SameSupportFloor(pad, point) &&
                        encounter.CanExploreMapPoint(point));
                var creature = encounter.SpawnMonster(creaturePoint, Map01MonsterDesignCatalog.CreeperId);
                Assert.That(creature, Is.Not.Null);
                creature.SetOrder(Order.Stop);
                Guid creatureId = creature.WorldEntityId;
                var graphic = UnityEngine.Object.FindFirstObjectByType<SurveyConcealmentMapGraphic>();
                Assert.That(graphic, Is.Not.Null);
                CheckPresentation(false);
                var restoreVisibility = typeof(Combatant).GetMethod("RestoreCreatureVisibility", BindingFlags.Instance | BindingFlags.NonPublic);
                restoreVisibility.Invoke(creature, new object[] { creature.Monster.IdleConcealmentDelay, Time.timeAsDouble });
                Assert.That(creature.CreatureConcealed, Is.True);
                CheckPresentation(true);
                facility.enabled = false;
                CheckPresentation(false);
                facility.enabled = true;
                facility.SetReveal(20, facility.ExpiresAt);
                CheckPresentation(false);
                facility.SetReveal(150, facility.ExpiresAt);
                CheckPresentation(true);

                ClickRosterTestButton("Pause Match");
                ClickRosterTestButton("Save and End Match Session");
                ClickRosterTestButton("Confirm Match Save");
                yield return null;
                yield return null;
                command = UnityEngine.Object.FindFirstObjectByType<UnitCommand>();
                ClickRosterTestButton("Match Save Browser");
                if (GameObject.Find("Open Manual Saves").GetComponent<Button>().interactable)
                    ClickRosterTestButton("Open Manual Saves");
                ClickRosterTestButton("Continue Slot 0");
                yield return null;
                yield return null;

                encounter = command.ActiveEncounter;
                facility = encounter.Installations.Single(value => value.EntityId == facilityId);
                creature = encounter.Actors.Single(value => value.WorldEntityId == creatureId);
                graphic = UnityEngine.Object.FindFirstObjectByType<SurveyConcealmentMapGraphic>();
                Assert.That(facility.RevealRadius, Is.EqualTo(150));
                Assert.That(creature.CreatureConcealed, Is.True);
                CheckPresentation(true);
                encounter.AdvanceInstallations(facility.ExpiresAt, .01f);
                CheckPresentation(false);
                Assert.That(creature.CreatureConcealed, Is.True);

                void CheckPresentation(bool expected)
                {
                    double now = Time.timeAsDouble;
                    Assert.That(encounter.TryReadSurveyConcealmentMarker(creature, now, out var point), Is.EqualTo(expected));
                    if (expected) Assert.That(point, Is.EqualTo(creature.CreatureMarkerPosition));
                    graphic.Show(command.MinimapLayout.Bounds, encounter, now);
                    Assert.That(graphic.MarkerCount, Is.EqualTo(expected ? 1 : 0));
                }
            }
            finally
            {
                UnitCommand.SelectMap01RosterTest(false);
                UnitCommand.Map01RosterTestDirectoryOverride = null;
                if (Directory.Exists(folder)) Directory.Delete(folder, true);
            }
        }

        [UnityTest]
        public IEnumerator Map01WireMasteryExtendsThePaidRouteAndRangeHudAcrossContinue()
        {
            string folder = Path.Combine(Path.GetTempPath(), "TaskForce-Map01WireMastery-" + Guid.NewGuid().ToString("N"));
            UnitCommand.SelectMap01RosterTest(false);
            UnitCommand.Map01RosterTestDirectoryOverride = folder;
            try
            {
                yield return SceneManager.LoadSceneAsync("Map01");
                yield return null;
                ClickRosterTestButton("Toggle Map01 roster test");
                yield return null;
                yield return null;
                var command = UnityEngine.Object.FindFirstObjectByType<UnitCommand>();
                GameObject.Find("Team Name").GetComponent<InputField>().text = "Wire mastery";
                ClickRosterTestButton("Map01 Test Add rifleman");
                ClickRosterTestButton("Map01 Test Add infiltration-specialist");
                ClickRosterTestButton("Leader 1");
                ClickRosterTestButton("Start combat");
                yield return null;
                yield return null;

                var encounter = command.ActiveEncounter;
                Assert.That(encounter.IsProductionSurvival && encounter.IsolatedRoleRoster, Is.True);
                var unit = command.SquadMembers[1];
                var actor = unit.GetComponent<Combatant>();
                var input = command.GetComponent<RtsInputController>();
                command.GetComponent<UnitSelection>().SelectSingle(unit, false);
                var skill = command.ActiveDefinition(GrowthSkill.E);
                Assert.That(skill, Is.SameAs(ClassSkills.InfiltrationFloorMove));
                unit.Progression.AwardExperience(10000);
                Assert.That(command.InvestSkill(unit, GrowthSkill.E, 0), Is.EqualTo(InvestmentResult.Applied));
                Assert.That(command.InvestSkill(unit, GrowthSkill.Training, 3), Is.EqualTo(InvestmentResult.StaleRank));
                var origin = unit.transform.position;
                var inside = ReachablePoint(198);
                var outside = ReachablePoint(202);
                double energy = actor.Energy;
                Assert.That(SkillCatalog.InfiltrationWireRangeBonus, Is.EqualTo(50));

                input.PressSkill(GrowthSkill.E, false);
                Assert.That(input.ReadRangePreview()?.Distance, Is.EqualTo(150));
                Assert.That(input.SubmitAimedSkill(new SkillTarget(inside)), Is.EqualTo(SkillResult.InvalidTarget));
                Assert.That(actor.Energy, Is.EqualTo(energy));
                Assert.That(unit.Navigation.HasDestination, Is.False);

                for (int rank = 0; rank < 3; rank++)
                    Assert.That(command.InvestSkill(unit, GrowthSkill.Training, rank), Is.EqualTo(InvestmentResult.Applied));
                Assert.That(skill.TryRank(unit.Progression, out var untrained), Is.True);
                Assert.That(untrained.Range, Is.EqualTo(150));
                Assert.That(command.InvestSkill(unit, GrowthSkill.Training, 3), Is.EqualTo(InvestmentResult.Applied));

                yield return new WaitForSecondsRealtime(.15f);
                var hover = new UnityEngine.EventSystems.PointerEventData(UnityEngine.EventSystems.EventSystem.current);
                GameObject.Find("Skill E").GetComponent<UnityEngine.EventSystems.EventTrigger>().OnPointerEnter(hover);
                yield return new WaitForSecondsRealtime(.15f);
                var tooltip = UiText.Get("SkillFloorMoveTooltip", UiText.Get(skill.LabelKey), 200, 40, 45);
                Assert.That(GameObject.Find("Training Tooltip").GetComponent<Text>().text, Does.Contain(tooltip));

                input.PressSkill(GrowthSkill.E, false);
                Assert.That(input.ReadRangePreview()?.Distance, Is.EqualTo(200));
                Assert.That(input.HandleEscape(), Is.True);
                Assert.That(actor.Energy, Is.EqualTo(energy));
                Assert.That(unit.SkillOrders.Read(skill, Time.timeAsDouble).Seconds, Is.Zero);
                input.PressSkill(GrowthSkill.E, false);
                Assert.That(input.SubmitAimedSkill(new SkillTarget(outside)), Is.EqualTo(SkillResult.InvalidTarget));
                Assert.That(actor.Energy, Is.EqualTo(energy));
                Assert.That(unit.Navigation.HasDestination, Is.False);

                input.PressSkill(GrowthSkill.E, false);
                Assert.That(input.SubmitAimedSkill(new SkillTarget(inside)), Is.EqualTo(SkillResult.Applied));
                Assert.That(actor.Energy, Is.EqualTo(energy - 40));
                Assert.That(unit.Navigation.HasDestination, Is.True);
                Assert.That(unit.transform.position, Is.EqualTo(origin));
                Assert.That(unit.SkillOrders.Read(skill, Time.timeAsDouble).Seconds, Is.EqualTo(45).Within(.01));
                Vector3 paidDestination = unit.Navigation.Destination;
                Assert.That(encounter.CaptureCheckpoint(out var before, isolatedRoster: true), Is.EqualTo(CheckpointStatus.Ok));

                ClickRosterTestButton("Pause Match");
                ClickRosterTestButton("Save and End Match Session");
                ClickRosterTestButton("Confirm Match Save");
                yield return null;
                yield return null;
                command = UnityEngine.Object.FindFirstObjectByType<UnitCommand>();
                ClickRosterTestButton("Match Save Browser");
                if (GameObject.Find("Open Manual Saves").GetComponent<Button>().interactable)
                    ClickRosterTestButton("Open Manual Saves");
                ClickRosterTestButton("Continue Slot 0");
                yield return null;
                yield return null;

                Assert.That(command.ActiveEncounter.RunId, Is.EqualTo(before.runId));
                unit = command.SquadMembers[1];
                actor = unit.GetComponent<Combatant>();
                Assert.That(unit.Progression.SkillRank(GrowthSkill.Training), Is.EqualTo(4));
                Assert.That(unit.Navigation.HasDestination, Is.True);
                Assert.That(Vector3.Distance(unit.Navigation.Destination, paidDestination), Is.LessThan(.05f));
                Assert.That(actor.Energy, Is.EqualTo(energy - 40).Within(.2));
                Assert.That(unit.SkillOrders.Read(skill, Time.timeAsDouble).Seconds, Is.EqualTo(45).Within(.2));
                for (int rank = 1; rank <= 4; rank++)
                {
                    Assert.That(skill.TryGetRank(rank, out var basis), Is.True);
                    Assert.That(skill.TryRank(unit.Progression, out var trained), Is.True);
                    Assert.That(basis.Range, Is.EqualTo(100 + 50 * rank));
                    Assert.That(trained.Range, Is.EqualTo(150 + 50 * rank));
                    Assert.That((trained.Energy, trained.Cooldown), Is.EqualTo((40, 45d)));
                    if (rank < 4)
                        Assert.That(command.InvestSkill(unit, GrowthSkill.E, rank), Is.EqualTo(InvestmentResult.Applied));
                }

                Vector3 ReachablePoint(float radius)
                {
                    for (int angle = 0; angle < 360; angle += 15)
                    {
                        Vector3 point = origin + Quaternion.Euler(0, angle, 0) * Vector3.forward * radius;
                        if (unit.Navigation.TrySpawnPosition(point, 4, out var sampled) &&
                            Mathf.Abs(Vector3.Distance(origin, sampled) - radius) < 1 &&
                            unit.Navigation.TryPlanAuthoredFloorMove(encounter.PlacementFloors, sampled, 205, out _, out _))
                            return sampled;
                    }
                    Assert.Fail($"No authored Map01 route found at {radius}m.");
                    return default;
                }
            }
            finally
            {
                UnitCommand.SelectMap01RosterTest(false);
                UnitCommand.Map01RosterTestDirectoryOverride = null;
                if (Directory.Exists(folder)) Directory.Delete(folder, true);
            }
        }

        [UnityTest]
        public IEnumerator Map01BioTrainingAndProtectionUseSavedTuningAcrossContinue()
        {
            string folder = Path.Combine(Path.GetTempPath(), "TaskForce-Map01BioTraining-" + Guid.NewGuid().ToString("N"));
            UnitCommand.SelectMap01RosterTest(false);
            UnitCommand.Map01RosterTestDirectoryOverride = folder;
            var skill = ClassSkills.BioProtection;
            var ranks = (SkillRankData[])typeof(SkillDefinition).GetField("ranks", BindingFlags.Instance | BindingFlags.NonPublic)
                .GetValue(skill);
            var original = ranks[0];
            try
            {
                yield return SceneManager.LoadSceneAsync("Map01");
                yield return null;
                ClickRosterTestButton("Toggle Map01 roster test");
                yield return null;
                yield return null;
                var command = UnityEngine.Object.FindFirstObjectByType<UnitCommand>();
                GameObject.Find("Team Name").GetComponent<InputField>().text = "Bio training";
                ClickRosterTestButton("Map01 Test Add rifleman");
                ClickRosterTestButton("Map01 Test Add bio-enhanced-operative");
                ClickRosterTestButton("Leader 1");
                ClickRosterTestButton("Start combat");
                yield return null;
                yield return null;
                var encounter = command.ActiveEncounter;
                Assert.That(encounter.IsProductionSurvival && encounter.IsolatedRoleRoster, Is.True);
                var bio = command.SquadMembers[1];
                var actor = bio.GetComponent<Combatant>();
                command.GetComponent<UnitSelection>().SelectSingle(bio, false);
                Assert.That(command.ActiveDefinition(GrowthSkill.E), Is.SameAs(skill));
                Assert.That(ranks.Select(rank => rank.BioProtection.reduction), Is.EqualTo(new[] { .5, .6, .7, .7 }));
                var oldSave = BioProtectionTuning.Restore(true, default, 2);
                Assert.That((oldSave.reduction, oldSave.upkeep, oldSave.moveMultiplier), Is.EqualTo((.6, 1.5, .5f)));

                bio.Progression.AwardExperience(10000);
                double initialMp = actor.Energy;
                int capacity = actor.MaximumEnergy;
                double recovery = actor.RecoveryRate(GrowthAttribute.Energy);
                Assert.That(command.InvestSkill(bio, GrowthSkill.Training, 1), Is.Not.EqualTo(InvestmentResult.Applied));
                Assert.That(command.InvestSkill(bio, GrowthSkill.Training, 0), Is.EqualTo(InvestmentResult.Applied));
                Assert.That(actor.MaximumEnergy, Is.EqualTo(capacity));
                Assert.That(command.InvestSkill(bio, GrowthSkill.Training, 1), Is.EqualTo(InvestmentResult.Applied));
                Assert.That(actor.MaximumEnergy, Is.EqualTo(capacity + 50));
                Assert.That(actor.Energy, Is.EqualTo(initialMp));
                Assert.That(actor.RecoveryRate(GrowthAttribute.Energy), Is.EqualTo(recovery + .5));
                Assert.That(command.InvestSkill(bio, GrowthSkill.Training, 2), Is.EqualTo(InvestmentResult.Applied));

                Assert.That(command.InvestSkill(bio, GrowthSkill.W, 0), Is.EqualTo(InvestmentResult.Applied));
                Assert.That(command.InvestSkill(bio, GrowthSkill.E, 0), Is.EqualTo(InvestmentResult.Applied));
                typeof(Combatant).GetField("health", BindingFlags.Instance | BindingFlags.NonPublic).SetValue(actor, 100d);
                Assert.That(command.UseSkill(bio, ClassSkills.BioRegeneration, default, false), Is.EqualTo(SkillResult.Applied));
                float walk = actor.WalkSpeed;
                double now = Time.timeAsDouble;
                Assert.That(command.UseSkill(bio, skill, default, false), Is.EqualTo(SkillResult.Applied));
                Assert.That(actor.WalkSpeed, Is.EqualTo(walk * .5f).Within(.003f));
                Assert.That(encounter.CaptureCheckpoint(out var before, isolatedRoster: true), Is.EqualTo(CheckpointStatus.Ok));
                Assert.That(before.squad.members[1].bioRecoveryRate, Is.EqualTo(80));
                Assert.That(before.squad.members[1].bioProtectionTuning.upkeep, Is.EqualTo(1.5));

                var asset = UnityEngine.Object.Instantiate(Resources.Load<SkillDefinitionAsset>("Skills/BioProtection"));
                try
                {
                    var values = (SkillDefinitionAsset.Rank[])typeof(SkillDefinitionAsset)
                        .GetField("ranks", BindingFlags.Instance | BindingFlags.NonPublic).GetValue(asset);
                    values[0] = new SkillDefinitionAsset.Rank
                    {
                        charges = 1, protectionReduction = .25, protectionUpkeep = 2.75, protectionMoveMultiplier = .8f
                    };
                    Assert.That(asset.Build().TryGetRank(1, out var retuned), Is.True);
                    ranks[0] = retuned;
                }
                finally { UnityEngine.Object.Destroy(asset); }

                ClickRosterTestButton("Pause Match");
                ClickRosterTestButton("Save and End Match Session");
                ClickRosterTestButton("Confirm Match Save");
                yield return null;
                yield return null;
                command = UnityEngine.Object.FindFirstObjectByType<UnitCommand>();
                ClickRosterTestButton("Match Save Browser");
                if (GameObject.Find("Open Manual Saves").GetComponent<Button>().interactable)
                    ClickRosterTestButton("Open Manual Saves");
                ClickRosterTestButton("Continue Slot 0");
                yield return null;
                yield return null;
                encounter = command.ActiveEncounter;
                Assert.That(encounter.RunId, Is.EqualTo(before.runId));
                bio = command.SquadMembers[1];
                actor = bio.GetComponent<Combatant>();
                Assert.That(bio.Progression.SkillRank(GrowthSkill.Training), Is.EqualTo(3));
                Assert.That(actor.MaximumEnergy, Is.EqualTo(capacity + 50));
                Assert.That((actor.ActiveBioProtection.reduction, actor.ActiveBioProtection.upkeep, actor.ActiveBioProtection.moveMultiplier),
                    Is.EqualTo((.5, 1.5, .5f)));
                Assert.That(actor.WalkSpeed, Is.EqualTo(walk * .5f).Within(.003f));
                double savedMp = actor.Energy;
                actor.Recover(1, now);
                Assert.That(actor.Energy, Is.EqualTo(savedMp + recovery + .5 - 1.5).Within(.001));

                command.GetComponent<UnitSelection>().SelectSingle(bio, false);
                Assert.That(command.UseSkill(bio, skill, default, false), Is.EqualTo(SkillResult.Applied));
                Assert.That(actor.BioProtectionActive, Is.False);
                Assert.That(command.UseSkill(bio, skill, default, false), Is.EqualTo(SkillResult.Applied));
                Assert.That((actor.ActiveBioProtection.reduction, actor.ActiveBioProtection.upkeep, actor.ActiveBioProtection.moveMultiplier),
                    Is.EqualTo((.25, 2.75, .8f)));
                Assert.That(actor.WalkSpeed, Is.EqualTo(walk * .8f).Within(.003f));
                double mp = actor.Energy;
                actor.Recover(1);
                Assert.That(actor.Energy, Is.EqualTo(mp + recovery + .5 - 2.75).Within(.001));

                yield return new WaitForSecondsRealtime(.15f);
                var hover = new UnityEngine.EventSystems.PointerEventData(UnityEngine.EventSystems.EventSystem.current);
                GameObject.Find("Skill E").GetComponent<UnityEngine.EventSystems.EventTrigger>().OnPointerEnter(hover);
                yield return new WaitForSecondsRealtime(.15f);
                string detail = UiText.Get("SkillBioProtectionTooltip", UiText.Get(skill.LabelKey), UiText.SkillToggleState(true), 25, 2.75, 20);
                Assert.That(GameObject.Find("Training Tooltip").GetComponent<Text>().text, Does.Contain(detail));
            }
            finally
            {
                ranks[0] = original;
                UnitCommand.SelectMap01RosterTest(false);
                UnitCommand.Map01RosterTestDirectoryOverride = null;
                if (Directory.Exists(folder)) Directory.Delete(folder, true);
            }
        }

        [UnityTest]
        public IEnumerator Map01InfiltrationTrainingUsesSharedStealthAndRestoresMovementAndFallState()
        {
            string folder = Path.Combine(Path.GetTempPath(), "TaskForce-Map01Infiltration-" + Guid.NewGuid().ToString("N"));
            UnitCommand.SelectMap01RosterTest(false);
            UnitCommand.Map01RosterTestDirectoryOverride = folder;
            try
            {
                yield return SceneManager.LoadSceneAsync("Map01");
                yield return null;
                ClickRosterTestButton("Toggle Map01 roster test");
                yield return null;
                yield return null;
                var command = UnityEngine.Object.FindFirstObjectByType<UnitCommand>();
                GameObject.Find("Team Name").GetComponent<InputField>().text = "Infiltration training";
                ClickRosterTestButton("Map01 Test Add rifleman");
                ClickRosterTestButton("Map01 Test Add infiltration-specialist");
                ClickRosterTestButton("Leader 1");
                ClickRosterTestButton("Start combat");
                yield return null;
                yield return null;
                var encounter = command.ActiveEncounter;
                Assert.That(encounter.IsProductionSurvival && encounter.IsolatedRoleRoster, Is.True);
                var infiltrator = command.SquadMembers[1];
                var actor = infiltrator.GetComponent<Combatant>();
                var selection = command.GetComponent<UnitSelection>();
                selection.SelectSingle(infiltrator, false);
                var movement = command.ActiveDefinition(GrowthSkill.Q);
                Assert.That(movement, Is.SameAs(ClassSkills.InfiltrationMovement));
                Assert.That(movement.Passive, Is.True);
                float baseline = actor.WalkSpeed;
                infiltrator.Progression.AwardExperience(10000);
                for (int rank = 0; rank < GrowthInvestment.Limit; rank++)
                {
                    Assert.That(actor.InvestSkill(GrowthSkill.Q, rank), Is.EqualTo(InvestmentResult.Applied));
                    Assert.That(movement.TryGetRank(rank + 1, out var definition), Is.True);
                    float bonus = .05f * (rank + 1);
                    Assert.That(definition.MovementBonus, Is.EqualTo(bonus).Within(.001f));
                    Assert.That(infiltrator.Navigation.WalkSpeed,
                        Is.EqualTo(baseline + bonus * Map01Layout.MetersPerSecondPerStat).Within(.003f));
                }

                yield return new WaitForSecondsRealtime(.15f);
                ClickRosterTestButton("Toggle Skills");
                var stealth = command.ActiveDefinition(GrowthSkill.W);
                Assert.That(stealth, Is.SameAs(ClassSkills.ReconStealth));
                Assert.That(infiltrator.SkillOrders.Read(stealth, Time.timeAsDouble).Status, Is.EqualTo(SkillResult.Locked));
                Assert.That(actor.InvestSkill(GrowthSkill.Training, 1), Is.Not.EqualTo(InvestmentResult.Applied));
                Assert.That(actor.InvestSkill(GrowthSkill.Training, 0), Is.EqualTo(InvestmentResult.Applied));
                Assert.That(infiltrator.SkillOrders.Read(stealth, Time.timeAsDouble).Status, Is.EqualTo(SkillResult.Locked));
                Assert.That(actor.InvestSkill(GrowthSkill.Training, 1), Is.EqualTo(InvestmentResult.Applied));

                var floors = new GeneralJumpFallRules.FloorConnection(3, 1);
                Assert.That(GeneralJumpLanding.TryPrepare(actor, floors, out var beforeTraining), Is.True);
                double fullHealth = actor.CurrentHealth;
                Assert.That(beforeTraining.TryComplete(() => 99), Is.True);
                Assert.That(actor.CurrentHealth, Is.EqualTo(fullHealth - 100));

                Assert.That(actor.InvestSkill(GrowthSkill.Training, 3), Is.EqualTo(InvestmentResult.StaleRank));
                Assert.That(actor.InvestSkill(GrowthSkill.Training, 2), Is.EqualTo(InvestmentResult.Applied));
                double energy = actor.Energy;
                ClickRosterTestButton("Skill W");
                Assert.That(actor.StealthEnabled && actor.Energy == energy, Is.True);
                yield return new WaitForSeconds(.5f);
                Assert.That(actor.Energy, Is.LessThan(energy));
                double speed = actor.WalkSpeed;
                Assert.That(encounter.CaptureCheckpoint(out var before, isolatedRoster: true), Is.EqualTo(CheckpointStatus.Ok));
                Assert.That(before.squad.members[1].stealth, Is.True);

                ClickRosterTestButton("Pause Match");
                ClickRosterTestButton("Save and End Match Session");
                ClickRosterTestButton("Confirm Match Save");
                yield return null;
                yield return null;
                command = UnityEngine.Object.FindFirstObjectByType<UnitCommand>();
                ClickRosterTestButton("Match Save Browser");
                if (GameObject.Find("Open Manual Saves").GetComponent<Button>().interactable)
                    ClickRosterTestButton("Open Manual Saves");
                ClickRosterTestButton("Continue Slot 0");
                yield return null;
                yield return null;
                encounter = command.ActiveEncounter;
                infiltrator = command.SquadMembers[1];
                actor = infiltrator.GetComponent<Combatant>();
                Assert.That(encounter.RunId, Is.EqualTo(before.runId));
                Assert.That(infiltrator.Progression.SkillRank(GrowthSkill.Q), Is.EqualTo(4));
                Assert.That(infiltrator.Progression.SkillRank(GrowthSkill.Training), Is.EqualTo(3));
                Assert.That(actor.WalkSpeed, Is.EqualTo(speed).Within(.003f));
                Assert.That(actor.Energy, Is.EqualTo(before.squad.members[1].energy).Within(.2));
                Assert.That(actor.StealthEnabled, Is.True);

                command.GetComponent<UnitSelection>().SelectSingle(infiltrator, false);
                yield return new WaitForSecondsRealtime(.15f);
                if (!command.AuxiliarySkills) ClickRosterTestButton("Toggle Skills");
                yield return new WaitForSecondsRealtime(.15f);
                var w = GameObject.Find("Skill W").GetComponentInChildren<Text>();
                Assert.That(w.text, Does.Contain(UiText.Get("SkillReconStealthOn")));
                ClickRosterTestButton("Skill W");
                Assert.That(actor.StealthEnabled, Is.False);
                yield return new WaitForSecondsRealtime(.15f);
                Assert.That(w.text, Does.Contain(UiText.Get("SkillReconStealthOff")));

                Assert.That(GeneralJumpLanding.TryPrepare(actor, floors, out var trainedLanding), Is.True);
                double health = actor.CurrentHealth;
                Assert.That(trainedLanding.TryComplete(() => 20), Is.True);
                Assert.That(actor.CurrentHealth, Is.EqualTo(health - 50));
                Assert.That(actor.HasInjury(Injury.LegFracture), Is.False);
                Assert.That(GeneralJumpLanding.TryPrepare(actor, floors, out var fractureLanding), Is.True);
                Assert.That(fractureLanding.TryComplete(() => 19), Is.True);
                Assert.That(actor.HasInjury(Injury.LegFracture), Is.True);
            }
            finally
            {
                UnitCommand.SelectMap01RosterTest(false);
                UnitCommand.Map01RosterTestDirectoryOverride = null;
                if (Directory.Exists(folder)) Directory.Delete(folder, true);
            }
        }

        [UnityTest]
        public IEnumerator Map01ItemCheckpointPreservesLegacyContentsAndAttachedFrame()
        {
            string folder = Path.Combine(Path.GetTempPath(), "TaskForce-ItemCheckpoint-" + Guid.NewGuid().ToString("N"));
            UnitCommand.SelectMap01RosterTest(false);
            UnitCommand.Map01RosterTestDirectoryOverride = folder;
            try
            {
                yield return SceneManager.LoadSceneAsync("Map01");
                yield return null;
                ClickRosterTestButton("Toggle Map01 roster test");
                yield return null;
                yield return null;
                var command = UnityEngine.Object.FindFirstObjectByType<UnitCommand>();
                GameObject.Find("Team Name").GetComponent<InputField>().text = "Inventory save";
                ClickRosterTestButton("Map01 Test Add rifleman");
                ClickRosterTestButton("Leader 1");
                ClickRosterTestButton("Start combat");
                yield return null;
                yield return null;

                var member = command.SquadMembers.Single();
                var encounter = command.ActiveEncounter;
                command.GetComponent<UnitSelection>().SelectSingle(member, false);
                var frame = new ItemInstance(InventoryCatalog.FindPickup(EquipmentContent.LightFrameId));
                member.Inventory.At(UnitInventory.PrimarySlot).ExchangePart(PartClass.Frame, frame);

                var boxId = Guid.NewGuid();
                var contentIds = new[] { Guid.NewGuid(), Guid.NewGuid() };
                string legacyBox = "{\"id\":\"" + boxId.ToString("N") + "\",\"definition\":\"ammo.box\",\"parts\":[],\"contents\":[" +
                    string.Join(",", contentIds.Select(id => "{\"id\":\"" + id.ToString("N") +
                        "\",\"definition\":\"ammo.common\",\"contents\":[],\"parts\":[]}")) + "]}";
                var legacy = JsonUtility.FromJson<ItemCheckpoint>(legacyBox);
                Assert.That(ItemCheckpoint.RegisterIds(legacy, new()), Is.True);
                var duplicate = JsonUtility.FromJson<ItemCheckpoint>(legacyBox.Replace(contentIds[1].ToString("N"), contentIds[0].ToString("N")));
                Assert.That(ItemCheckpoint.RegisterIds(duplicate, new()), Is.False);
                var extraChild = JsonUtility.FromJson<ItemCheckpoint>(legacyBox.Replace(
                    "\"contents\":[],\"parts\":[]", "\"contents\":[],\"parts\":[{\"definition\":\"ammo.common\"}]"));
                Assert.That(ItemCheckpoint.RegisterIds(extraChild, new()), Is.False);
                var box = ItemInstance.FromCheckpoint(legacy, InventoryCatalog.FindPickup, new(), Time.timeAsDouble, 0);
                Assert.That(box, Is.Not.Null);
                Assert.That(box.BoxContents.Select(item => item.InstanceId), Is.EqualTo(contentIds));
                Assert.That(member.Inventory.TryStore(box), Is.True);

                var kit = new ItemInstance(InventoryCatalog.FindPickup("gear.medical")) { ReuseReadyAt = Time.timeAsDouble + 40 };
                Assert.That(member.Inventory.TryStore(kit), Is.True);
                var lockerItem = new ItemInstance(InventoryCatalog.FindPickup("supply-storage"));
                Assert.That(member.Inventory.TryStore(lockerItem), Is.True);
                var pad = Map01Probe.CampfirePad;
                Assert.That(Map01Probe.InstallationResumeFixture.WarpForPlacement(member, pad, Vector3.back), Is.True);
                Assert.That(command.PlaceInventoryFlare(member, SlotOf(member.Inventory, lockerItem), lockerItem, pad),
                    Is.EqualTo(SupplyActionResult.Installing));
                encounter.AdvanceInstallations(Time.timeAsDouble + 3.1, .01f);
                var locker = encounter.Installations.Single(site => site.Kind == InstallationKind.SupplyStorage);
                Assert.That(encounter.TransferInstallationStorage(member.GetComponent<Combatant>(), locker, true, SlotOf(member.Inventory, box)), Is.True);
                Assert.That(encounter.TransferInstallationStorage(member.GetComponent<Combatant>(), locker, true, SlotOf(member.Inventory, kit)), Is.True);

                ClickRosterTestButton("Pause Match");
                ClickRosterTestButton("Save and End Match Session");
                ClickRosterTestButton("Confirm Match Save");
                yield return null;
                yield return null;
                command = UnityEngine.Object.FindFirstObjectByType<UnitCommand>();
                ClickRosterTestButton("Match Save Browser");
                if (GameObject.Find("Open Manual Saves").GetComponent<Button>().interactable)
                    ClickRosterTestButton("Open Manual Saves");
                ClickRosterTestButton("Continue Slot 0");
                yield return null;
                yield return null;

                member = command.SquadMembers.Single();
                var restoredFrame = member.Inventory.At(UnitInventory.PrimarySlot).Attached(PartClass.Frame);
                Assert.That(restoredFrame.InstanceId, Is.EqualTo(frame.InstanceId));
                locker = command.ActiveEncounter.Installations.Single(site => site.Kind == InstallationKind.SupplyStorage);
                var restoredBox = locker.Storage.At(0);
                Assert.That(restoredBox.InstanceId, Is.EqualTo(boxId));
                Assert.That(restoredBox.Owner, Is.SameAs(locker.Storage));
                Assert.That(restoredBox.BoxContents.Select(item => item.InstanceId), Is.EqualTo(contentIds));
                Assert.That(restoredBox.BoxContents.All(item => item.Container == restoredBox), Is.True);
                var restoredKit = locker.Storage.At(1);
                Assert.That(restoredKit.InstanceId, Is.EqualTo(kit.InstanceId));
                Assert.That(restoredKit.ReuseReadyAt - Time.timeAsDouble, Is.EqualTo(40).Within(1));

                static int SlotOf(UnitInventory inventory, ItemInstance item) =>
                    Enumerable.Range(0, UnitInventory.GeneralSlots).Single(slot => inventory.At(slot) == item);
            }
            finally
            {
                UnitCommand.SelectMap01RosterTest(false);
                UnitCommand.Map01RosterTestDirectoryOverride = null;
                if (Directory.Exists(folder)) Directory.Delete(folder, true);
            }
        }

        [UnityTest]
        public IEnumerator Map01SpawnSchedulesResumeFromSavedPlansAfterLayoutEdit()
        {
            string folder = Path.Combine(Path.GetTempPath(), "TaskForce-SpawnPolicy-" + Guid.NewGuid().ToString("N"));
            float scale = Time.timeScale;
            Map01Layout layout = null;
            RoamingSettings previousRoaming = null;
            SurvivalWaveSettings previousWaves = null;
            UnitCommand.Map01RosterTestDirectoryOverride = folder;
            UnitCommand.SelectMap01RosterTest(false);
            try
            {
                yield return SceneManager.LoadSceneAsync("Map01");
                yield return null;
                ClickRosterTestButton("Toggle Map01 roster test");
                yield return null;
                yield return null;
                var command = UnityEngine.Object.FindFirstObjectByType<UnitCommand>();
                layout = command.MinimapLayout;
                previousRoaming = layout.roaming;
                previousWaves = layout.survivalWaves;
                layout.roaming = RoamingFixture("forest-checkpoint", 30);
                layout.survivalWaves = WaveFixture(60, 4);
                GameObject.Find("Team Name").GetComponent<InputField>().text = "Spawn schedules";
                ClickRosterTestButton("Map01 Test Add medic");
                ClickRosterTestButton("Leader 1");
                ClickRosterTestButton("Start combat");
                yield return null;
                yield return null;

                var encounter = command.ActiveEncounter;
                encounter.Evacuation.Advance(62);
                encounter.Roaming.Advance(62 - encounter.Roaming.Elapsed, _ => RoamingBlock.Visible);
                encounter.SurvivalWaves.Advance(62 - encounter.SurvivalWaves.Snapshot.elapsed, _ => false);
                var savedRoaming = encounter.Roaming.Snapshot;
                var savedWaves = encounter.SurvivalWaves.Snapshot;
                Assert.That(savedRoaming.processed, Is.GreaterThan(0).And.LessThan(encounter.Roaming.Planned));
                Assert.That(encounter.SurvivalWaves.Wave, Is.EqualTo(1));
                Assert.That(savedWaves.issued, Is.Zero);

                var expectedRoaming = NextRoaming(encounter.Roaming);
                var expectedWave = NextWave(encounter.SurvivalWaves);
                layout.roaming = RoamingFixture("port", 44);
                layout.survivalWaves = WaveFixture(120, 37);
                ClickRosterTestButton("Pause Match");
                ClickRosterTestButton("Open Encyclopedia");
                var panel = command.GetComponent<FormationPanel>();
                Assert.That(panel.TryFollowEncyclopediaEntry(5, "basics.wave-plan"), Is.True);
                Assert.That(Map01Probe.DetailContains(UiText.Get("EncyclopediaWavePlanRow", 1, 0, 4, 0, 0, 0)), Is.True);
                Assert.That(panel.TryFollowEncyclopediaEntry(5, "basics.roaming-plan"), Is.True);
                Assert.That(Map01Probe.DetailContains(UiText.Get("EncyclopediaRoamingPlanRegion",
                    PrototypeHud.WeatherRegionName("forest-checkpoint", UiText.IsKorean), 100)), Is.True);
                ClickRosterTestButton("Encyclopedia Back");
                ClickRosterTestButton("Encyclopedia Back");
                ClickRosterTestButton("Encyclopedia Back");

                ClickRosterTestButton("Save and End Match Session");
                ClickRosterTestButton("Confirm Match Save");
                yield return null;
                yield return null;
                command = UnityEngine.Object.FindFirstObjectByType<UnitCommand>();
                ClickRosterTestButton("Match Save Browser");
                if (GameObject.Find("Open Manual Saves").GetComponent<Button>().interactable)
                    ClickRosterTestButton("Open Manual Saves");
                ClickRosterTestButton("Continue Slot 0");

                // The menu restores synchronously. Compare the cursor before the first resumed update.
                encounter = command.ActiveEncounter;
                Assert.That(encounter, Is.Not.Null);
                Assert.That(command.MinimapLayout.roaming.intervalSeconds, Is.EqualTo(44));
                Assert.That(command.MinimapLayout.survivalWaves.intervalSeconds, Is.EqualTo(120));
                Assert.That(encounter.Roaming.SettingsSnapshot().Matches(savedRoaming.settings), Is.True);
                Assert.That(encounter.SurvivalWaves.SettingsSnapshot().Matches(savedWaves.settings), Is.True);
                Assert.That(encounter.Roaming.Snapshot.processed, Is.EqualTo(savedRoaming.processed));
                Assert.That(encounter.SurvivalWaves.Snapshot.issued, Is.EqualTo(savedWaves.issued));
                Assert.That(NextRoaming(encounter.Roaming), Is.EqualTo(expectedRoaming));
                Assert.That(NextWave(encounter.SurvivalWaves), Is.EqualTo(expectedWave));
            }
            finally
            {
                if (layout != null)
                {
                    layout.roaming = previousRoaming;
                    layout.survivalWaves = previousWaves;
                }
                Time.timeScale = scale;
                UnitCommand.SelectMap01RosterTest(false);
                UnitCommand.Map01RosterTestDirectoryOverride = null;
                if (Directory.Exists(folder)) Directory.Delete(folder, true);
            }

            static RoamingSettings RoamingFixture(string region, int interval) => new()
            {
                initialCount = 4, intervalSeconds = interval, periodicCount = 8, slotsPerFrame = 1,
                levelTwoUnlockSeconds = 30, levelTwoPercent = 50,
                weights = new[] { new RoamingSettings.RegionWeight { id = region, percent = 100 } }
            };

            static SurvivalWaveSettings WaveFixture(int interval, int firstCount) => new()
            {
                intervalSeconds = interval, spreadSeconds = 30, spawnsPerFrame = 1,
                waves = new[] { new WaveGradeCounts(firstCount, 0, 0, 0), new WaveGradeCounts(20, 0, 0, 0) }
            };

            static (string Region, int SiteSeed, string Monster) NextRoaming(RoamingRun run)
            {
                RoamingRun.Request request = default;
                run.PreviewCopy().Advance(.001, planned => { request = planned; return RoamingBlock.Visible; });
                Assert.That(request.Monster, Is.Not.Null);
                return (request.Region, request.SiteSeed, request.Monster.Id);
            }

            static (int Wave, string Point, string Monster) NextWave(SurvivalWaveRun run)
            {
                SurvivalWaveRun.SpawnRequest request = default;
                run.PreviewCopy().Advance(.001, planned => { request = planned; return false; });
                Assert.That(request.Monster, Is.Not.Null);
                return (request.Wave, request.Point.Id, request.Monster.Id);
            }
        }

        [UnityTest]
        public IEnumerator Map01WeatherKeepsSavedWeightsAndCadenceAfterLayoutChanges()
        {
            string folder = Path.Combine(Path.GetTempPath(), "TaskForce-WeatherWeights-" + Guid.NewGuid().ToString("N"));
            float scale = Time.timeScale;
            Map01Layout layout = null;
            WeatherSettings original = null;
            UnitCommand.Map01RosterTestDirectoryOverride = folder;
            UnitCommand.SelectMap01RosterTest(false);
            try
            {
                yield return SceneManager.LoadSceneAsync("Map01");
                yield return null;
                ClickRosterTestButton("Toggle Map01 roster test");
                yield return null;
                yield return null;
                var command = UnityEngine.Object.FindFirstObjectByType<UnitCommand>();
                layout = command.MinimapLayout;
                original = layout.weather;
                var initial = new WeatherSettings { normal = new[] { 100, 0, 0, 0, 0, 0, 0 } };
                layout.weather = initial;
                GameObject.Find("Team Name").GetComponent<InputField>().text = "Weather weights";
                ClickRosterTestButton("Map01 Test Add medic");
                ClickRosterTestButton("Leader 1");
                ClickRosterTestButton("Start combat");
                yield return null;
                yield return null;

                var encounter = command.ActiveEncounter;
                var saved = encounter.Weather.Snapshot;
                Assert.That(saved.currentPlan.kind, Is.EqualTo(WeatherKind.Clear));
                Assert.That(saved.nextPlan.kind, Is.EqualTo(WeatherKind.Clear));
                Assert.That(saved.plannedIntervalSeconds, Is.EqualTo(600));
                var corrupt = encounter.Weather.Snapshot;
                int offset = (int)WeatherDifficulty.Normal * WeatherSettings.KindCount;
                corrupt.plannedWeights[offset] = 99;
                Assert.That(encounter.Weather.PreviewCopy().TryRestore(corrupt), Is.False);
                corrupt.plannedWeights[offset] = 101;
                corrupt.plannedWeights[offset + 1] = -1;
                Assert.That(WeatherSettings.ValidWeights(corrupt.plannedWeights), Is.False);
                Assert.That(encounter.Weather.CopyWeights(), Is.EqualTo(saved.plannedWeights));

                layout.weather = new WeatherSettings { intervalSeconds = 720, normal = new[] { 0, 100, 0, 0, 0, 0, 0 } };
                ClickRosterTestButton("Pause Match");
                ClickRosterTestButton("Open Encyclopedia");
                var panel = command.GetComponent<FormationPanel>();
                Assert.That(panel.TryFollowEncyclopediaEntry(5, "basics.weather-odds"), Is.True);
                Assert.That(Map01Probe.DetailContains(UiText.Get("EncyclopediaWeatherOddsRow", UiText.Get("DifficultyNormal"),
                    "100% / 0% / 0% / 0% / 0% / 0% / 0%")), Is.True);
                ClickRosterTestButton("Encyclopedia Back");
                ClickRosterTestButton("Encyclopedia Back");
                ClickRosterTestButton("Save and End Match Session");
                ClickRosterTestButton("Confirm Match Save");
                yield return null;
                yield return null;
                command = UnityEngine.Object.FindFirstObjectByType<UnitCommand>();
                ClickRosterTestButton("Match Save Browser");
                if (GameObject.Find("Open Manual Saves").GetComponent<Button>().interactable)
                    ClickRosterTestButton("Open Manual Saves");
                ClickRosterTestButton("Continue Slot 0");
                yield return null;
                yield return null;

                encounter = command.ActiveEncounter;
                Assert.That(encounter, Is.Not.Null);
                var restored = encounter.Weather.Snapshot;
                Assert.That(restored.plannedWeights, Is.EqualTo(saved.plannedWeights));
                Assert.That(restored.plannedIntervalSeconds, Is.EqualTo(saved.plannedIntervalSeconds));
                Assert.That(restored.currentPlan, Is.EqualTo(saved.currentPlan));
                Assert.That(restored.nextPlan, Is.EqualTo(saved.nextPlan));
                Assert.That(restored.elapsed, Is.EqualTo(saved.elapsed).Within(1));
                var preview = encounter.Weather.PreviewCopy();
                preview.Advance(preview.ToNextRoll);
                Assert.That(preview.Snapshot.nextPlan.kind, Is.EqualTo(WeatherKind.Clear));
                Assert.That(preview.ToNextRoll, Is.EqualTo(600));

                var legacy = saved;
                legacy.plannedWeights = null;
                var liveWeights = new WeatherCycle(layout.weather, saved.seed, null, savedInterval: saved.plannedIntervalSeconds);
                Assert.That(liveWeights.TryRestore(legacy), Is.True);
                Assert.That(liveWeights.Snapshot.nextPlan, Is.EqualTo(saved.nextPlan));
                liveWeights.Advance(liveWeights.ToNextRoll);
                Assert.That(liveWeights.Snapshot.nextPlan.kind, Is.EqualTo(WeatherKind.Fog));
            }
            finally
            {
                if (layout != null) layout.weather = original;
                Time.timeScale = scale;
                UnitCommand.SelectMap01RosterTest(false);
                UnitCommand.Map01RosterTestDirectoryOverride = null;
                if (Directory.Exists(folder)) Directory.Delete(folder, true);
            }
        }

        [UnityTest]
        public IEnumerator Map01StatusDistributionUsesMatchDataAndKeepsActiveStateOnResume()
        {
            string folder = Path.Combine(Path.GetTempPath(), "TaskForce-StatusDistribution-" + Guid.NewGuid().ToString("N"));
            float scale = Time.timeScale;
            Map01Layout layout = null;
            InjuryDistribution original = default;
            UnitCommand.Map01RosterTestDirectoryOverride = folder;
            UnitCommand.SelectMap01RosterTest(false);
            try
            {
                yield return SceneManager.LoadSceneAsync("Map01");
                yield return null;
                ClickRosterTestButton("Toggle Map01 roster test");
                yield return null;
                yield return null;
                var command = UnityEngine.Object.FindFirstObjectByType<UnitCommand>();
                layout = command.MinimapLayout;
                original = layout.injuryDistribution;
                var configured = new InjuryDistribution { concussion = 100 };
                Assert.That(configured.Valid, Is.True);
                Assert.That(new InjuryDistribution { concussion = 99 }.Valid, Is.False);
                Assert.That(new InjuryDistribution { concussion = 101, minor = -1 }.Valid, Is.False);

                layout.injuryDistribution = configured;
                GameObject.Find("Team Name").GetComponent<InputField>().text = "Status distribution";
                ClickRosterTestButton("Map01 Test Add medic");
                ClickRosterTestButton("Leader 1");
                ClickRosterTestButton("Start combat");
                yield return null;
                yield return null;

                var encounter = command.ActiveEncounter;
                Assert.That(encounter.MatchInjuryDistribution, Is.EqualTo(configured));
                Assert.That(encounter.RollInjury(1, null, .10, 0, 0), Is.Null);
                Assert.That(encounter.RollInjury(1, null, .09, .8, 0), Is.EqualTo(Injury.Concussion));
                var exception = new InjuryProfile { overrideChance = true, chance = 1, weights = new float[InjuryRules.Count] };
                exception.weights[(int)Injury.Minor] = 1;
                Assert.That(encounter.RollInjury(1, exception, .99, .8, 0), Is.EqualTo(Injury.Minor));

                var actor = command.SquadMembers[0].GetComponent<Combatant>();
                Assert.That(actor.TryApplyInjury(Injury.Concussion, Time.timeAsDouble - 12), Is.True);
                double remaining = actor.InjuryRemaining(Injury.Concussion);
                Assert.That(remaining, Is.EqualTo(48).Within(1));

                layout.injuryDistribution = original;
                ClickRosterTestButton("Pause Match");
                ClickRosterTestButton("Open Encyclopedia");
                var panel = command.GetComponent<FormationPanel>();
                Assert.That(panel.TryFollowEncyclopediaEntry(5, "basics.injuries"), Is.True);
                Assert.That(Map01Probe.DetailContains(UiText.Get("EncyclopediaInjuryGradeChance", "10% / 15% / 20% / 30%")), Is.True);
                Assert.That(Map01Probe.DetailContains(UiText.Get("EncyclopediaInjuryWeight", UiText.Get("InjuryConcussion"), 100)), Is.True);
                ClickRosterTestButton("Encyclopedia Back");
                ClickRosterTestButton("Encyclopedia Back");

                Assert.That(encounter.CaptureCheckpoint(out var checkpoint, isolatedRoster: true), Is.EqualTo(CheckpointStatus.Ok));
                checkpoint.injuryDistribution = default;
                Assert.That(checkpoint.injuryDistribution.TryRestore(out var legacy), Is.True);
                Assert.That(legacy, Is.EqualTo(InjuryDistribution.Default));
                checkpoint.injuryDistribution = new InjuryDistribution { infection = 1 };
                Assert.That(checkpoint.Validate(isolatedRoster: true), Is.EqualTo(CheckpointStatus.Corrupt));

                ClickRosterTestButton("Save and End Match Session");
                ClickRosterTestButton("Confirm Match Save");
                yield return null;
                yield return null;
                command = UnityEngine.Object.FindFirstObjectByType<UnitCommand>();
                ClickRosterTestButton("Match Save Browser");
                if (GameObject.Find("Open Manual Saves").GetComponent<Button>().interactable)
                    ClickRosterTestButton("Open Manual Saves");
                ClickRosterTestButton("Continue Slot 0");
                yield return null;
                yield return null;

                encounter = command.ActiveEncounter;
                Assert.That(encounter, Is.Not.Null);
                Assert.That(encounter.MatchInjuryDistribution, Is.EqualTo(configured));
                Assert.That(encounter.RollInjury(1, null, 0, .99, 0), Is.EqualTo(Injury.Concussion));
                actor = command.SquadMembers[0].GetComponent<Combatant>();
                Assert.That(actor.InjuryRemaining(Injury.Concussion), Is.EqualTo(remaining).Within(1));
            }
            finally
            {
                if (layout != null) layout.injuryDistribution = original;
                Time.timeScale = scale;
                UnitCommand.SelectMap01RosterTest(false);
                UnitCommand.Map01RosterTestDirectoryOverride = null;
                if (Directory.Exists(folder)) Directory.Delete(folder, true);
            }
        }

        [UnityTest]
        public IEnumerator Map01EquipmentDiagnosticsSeparateSourcesAndSurviveResume()
        {
            string folder = Path.Combine(Path.GetTempPath(), "TaskForce-EquipmentDiagnostics-" + Guid.NewGuid().ToString("N"));
            float scale = Time.timeScale;
            UnitCommand.Map01RosterTestDirectoryOverride = folder;
            UnitCommand.SelectMap01RosterTest(false);
            try
            {
                yield return SceneManager.LoadSceneAsync("Map01");
                yield return null;
                ClickRosterTestButton("Toggle Map01 roster test");
                yield return null;
                yield return null;
                var command = UnityEngine.Object.FindFirstObjectByType<UnitCommand>();
                GameObject.Find("Team Name").GetComponent<InputField>().text = "Equipment diagnostics";
                ClickRosterTestButton("Map01 Test Add logistics-specialist");
                ClickRosterTestButton("Map01 Test Add grenadier");
                ClickRosterTestButton("Leader 1");
                ClickRosterTestButton("Formation Traits 2");
                while (GameObject.Find("Test trait lucky-draw") == null &&
                    GameObject.Find("Next test traits").GetComponent<Button>().interactable)
                    ClickRosterTestButton("Next test traits");
                ClickRosterTestButton("Test trait lucky-draw");
                ClickRosterTestButton("Close Traits");
                ClickRosterTestButton("Start combat");
                yield return null;
                yield return null;

                var encounter = command.ActiveEncounter;
                var farm = encounter.Farming;
                var first = farm.LootLedgerSnapshot();
                Assert.That(first.equipmentDetailsKnown, Is.True);
                Assert.That(first.equipmentHistoryPartial, Is.False);
                var worldRows = first.equipmentDetails.Where(row => row.source == SupplySource.Farm).ToArray();
                Assert.That(worldRows.Sum(row => row.counts.Attempts), Is.EqualTo(first.scheduled[(int)LootGroup.Equipment].Attempts));
                Assert.That(worldRows.Sum(row => row.counts.piles), Is.EqualTo(first.scheduled[(int)LootGroup.Equipment].piles));
                var lucky = first.equipmentDetails.Single(row => row.source == SupplySource.LuckyDrawQa);
                Assert.That(lucky.bucket, Is.EqualTo(FarmEquipmentBucket.GrenadeLauncher));
                Assert.That(lucky.counts.Attempts, Is.EqualTo(1));
                Assert.That(lucky.counts.piles, Is.EqualTo(1));

                var supplier = command.SquadMembers[0];
                supplier.Progression.AwardExperience(10000);
                command.GetComponent<UnitSelection>().SelectSingle(supplier, false);
                Assert.That(command.InvestSkill(supplier, GrowthSkill.R, 0), Is.EqualTo(InvestmentResult.Applied));
                var skill = ClassSkills.LogisticsGearSupply;
                Assert.That(skill.TryRank(supplier.Progression, out var rank), Is.True);
                var origin = supplier.transform.position;
                SkillTarget? request = null;
                for (int x = -8; x <= 8 && !request.HasValue; x++)
                for (int z = -8; z <= 8 && !request.HasValue; z++)
                {
                    var target = new SkillTarget(origin + new Vector3(x, 0, z));
                    if (encounter.TryPlanLogisticsSupply(supplier, skill, target, rank, out _)) request = target;
                }
                Assert.That(request.HasValue, Is.True);
                Assert.That(command.UseSkill(supplier, skill, request.Value, false), Is.EqualTo(SkillResult.Preparing));
                Assert.That(farm.LootLedgerSnapshot().equipmentDetails.Any(row => row.source == SupplySource.LogisticsGear), Is.False);
                yield return new WaitForSeconds(5.2f);

                var delivery = encounter.SupplyCrates.Single(crate => crate.Source == SupplySource.LogisticsGear);
                var definition = delivery.MarkerItem.Definition;
                var offMap = new SkillTarget(new Vector3(100000, 0, 100000), supplyBundles:
                    new[] { new LogisticsSupplyBundle { id = definition.Id, quantity = 1 } });
                Assert.That(encounter.DeliverLogisticsSupplies(GrowthSkill.R, offMap), Is.False);
                var ledger = farm.LootLedgerSnapshot();
                var logistics = ledger.equipmentDetails.Single(row => row.source == SupplySource.LogisticsGear);
                Assert.That(logistics.bucket, Is.EqualTo(FarmEquipmentLootRow.BucketFor(definition)));
                Assert.That(logistics.tier, Is.EqualTo(definition.Level));
                Assert.That(logistics.counts.Attempts, Is.EqualTo(2));
                Assert.That(logistics.counts.piles, Is.EqualTo(1));
                Assert.That(logistics.counts.units, Is.EqualTo(1));
                Assert.That(logistics.counts.noPosition, Is.EqualTo(1));
                string details = JsonUtility.ToJson(ledger);

                var legacy = farm.Capture(new CheckpointRandom(1));
                legacy.lootLedger.equipmentDetailsKnown = false;
                legacy.lootLedger.equipmentDetails = null;
                var legacyLedger = farm.RestorePreview(legacy).LootLedgerSnapshot();
                Assert.That(legacyLedger.equipmentHistoryPartial, Is.True);
                Assert.That(legacyLedger.equipmentDetails, Is.Empty);

                ClickRosterTestButton("Pause Match");
                ClickRosterTestButton("Open Loot Details");
                ClickRosterTestButton("Open Equipment Loot Details");
                string uiRow = $"Equipment loot {logistics.source} {logistics.bucket} {logistics.tier}";
                for (int page = 0; page < 4 && GameObject.Find(uiRow) == null; page++)
                    ClickRosterTestButton("Next Equipment Loot Page");
                Assert.That(GameObject.Find(uiRow)?.GetComponent<Text>().text, Does.Contain("2 / 1 / 1"));
                ClickRosterTestButton("Close Equipment Loot Details");
                ClickRosterTestButton("Close Loot Details");
                ClickRosterTestButton("Save and End Match Session");
                ClickRosterTestButton("Confirm Match Save");
                yield return null;
                yield return null;
                command = UnityEngine.Object.FindFirstObjectByType<UnitCommand>();
                ClickRosterTestButton("Match Save Browser");
                if (GameObject.Find("Open Manual Saves").GetComponent<Button>().interactable)
                    ClickRosterTestButton("Open Manual Saves");
                ClickRosterTestButton("Continue Slot 0");
                yield return null;
                yield return null;
                Assert.That(command.ActiveEncounter, Is.Not.Null);
                Assert.That(JsonUtility.ToJson(command.ActiveEncounter.Farming.LootLedgerSnapshot()), Is.EqualTo(details));
            }
            finally
            {
                Time.timeScale = scale;
                UnitCommand.SelectMap01RosterTest(false);
                UnitCommand.Map01RosterTestDirectoryOverride = null;
                if (Directory.Exists(folder)) Directory.Delete(folder, true);
            }
        }

        [UnityTest]
        public IEnumerator Map01SameCatalogIdFromTwoSourcesRetainsDistinctOwners()
        {
            string folder = Path.Combine(Path.GetTempPath(), "TaskForce-CatalogOwners-" + Guid.NewGuid().ToString("N"));
            float savedTimeScale = Time.timeScale;
            UnitCommand.Map01RosterTestDirectoryOverride = folder;
            UnitCommand.SelectMap01RosterTest(false);
            try
            {
                yield return SceneManager.LoadSceneAsync("Map01");
                yield return null;
                ClickRosterTestButton("Toggle Map01 roster test");
                yield return null;
                yield return null;
                var command = UnityEngine.Object.FindFirstObjectByType<UnitCommand>();
                GameObject.Find("Team Name").GetComponent<InputField>().text = "Catalog ownership";
                ClickRosterTestButton("Map01 Test Add medic");
                ClickRosterTestButton("Map01 Test Add bio-enhanced-operative");
                ClickRosterTestButton("Leader 1");
                ClickRosterTestButton("Start combat");
                yield return null;
                yield return null;

                const string catalogId = "primary.havoc";
                var regularDefinition = DevelopmentSupplySchedule.CatalogSupplyRecord(catalogId);
                var luckyDefinition = LuckyDrawReward.ResolveExclusiveRecord(LuckyDrawReward.ExclusiveSavePrefix + catalogId);
                var regular = new ItemInstance(regularDefinition);
                var lucky = new ItemInstance(luckyDefinition);
                var medic = command.SquadMembers[0];
                var bearer = command.SquadMembers[1];
                var encounter = command.ActiveEncounter;
                var selection = command.GetComponent<UnitSelection>();
                Assert.That(medic.Inventory.TryStore(regular), Is.True);
                Assert.That(bearer.Inventory.TryStore(lucky), Is.True);

                var storageKit = new ItemInstance(InventoryCatalog.FindPickup("supply-storage"));
                Assert.That(bearer.Inventory.TryStore(storageKit), Is.True);
                var pad = Map01Probe.CampfirePad;
                Assert.That(Map01Probe.InstallationResumeFixture.WarpForPlacement(bearer, pad, Vector3.back), Is.True);
                Assert.That(medic.Navigation.Agent.Warp(bearer.transform.position + Vector3.right), Is.True);
                selection.SelectSingle(medic, false);
                Assert.That(command.TransferInventory(medic, bearer, SlotOf(medic.Inventory, regular.InstanceId), 1),
                    Is.EqualTo(SupplyActionResult.ItemsTransferred));
                Assert.That(regular.Owner, Is.SameAs(bearer.Inventory));
                Assert.That(Enumerable.Range(0, UnitInventory.GeneralSlots).SelectMany(medic.Inventory.ItemsAt)
                    .Any(item => item.InstanceId == regular.InstanceId), Is.False);

                selection.SelectSingle(bearer, false);
                Assert.That(command.PlaceInventoryFlare(bearer, SlotOf(bearer.Inventory, storageKit.InstanceId), storageKit, pad),
                    Is.EqualTo(SupplyActionResult.Installing));
                encounter.AdvanceInstallations(Time.timeAsDouble + 3.1, .01f);
                var locker = encounter.Installations.Single(site => site.Kind == InstallationKind.SupplyStorage);
                var bearerActor = bearer.GetComponent<Combatant>();
                Assert.That(encounter.TransferInstallationStorage(bearerActor, locker, true,
                    SlotOf(bearer.Inventory, regular.InstanceId)), Is.True);
                Assert.That(encounter.TransferInstallationStorage(bearerActor, locker, true,
                    SlotOf(bearer.Inventory, lucky.InstanceId)), Is.True);
                Assert.That(regular.Owner, Is.SameAs(locker.Storage));
                Assert.That(lucky.Owner, Is.SameAs(locker.Storage));

                ClickRosterTestButton("Pause Match");
                ClickRosterTestButton("Save and End Match Session");
                ClickRosterTestButton("Confirm Match Save");
                yield return null;
                yield return null;
                command = UnityEngine.Object.FindFirstObjectByType<UnitCommand>();
                ClickRosterTestButton("Match Save Browser");
                if (GameObject.Find("Open Manual Saves").GetComponent<Button>().interactable)
                    ClickRosterTestButton("Open Manual Saves");
                ClickRosterTestButton("Continue Slot 0");
                yield return null;
                yield return null;

                encounter = command.ActiveEncounter;
                Assert.That(encounter, Is.Not.Null);
                locker = encounter.Installations.Single(site => site.Kind == InstallationKind.SupplyStorage);
                int regularSlot = SlotOf(locker.Storage, regular.InstanceId);
                int luckySlot = SlotOf(locker.Storage, lucky.InstanceId);
                Assert.That(luckySlot, Is.Not.EqualTo(regularSlot));
                regular = locker.Storage.At(regularSlot);
                lucky = locker.Storage.At(luckySlot);
                Assert.That(regular.Definition, Is.SameAs(regularDefinition));
                Assert.That(lucky.Definition, Is.SameAs(luckyDefinition));

                medic = command.SquadMembers[0];
                bearer = command.SquadMembers[1];
                bearerActor = bearer.GetComponent<Combatant>();
                selection = command.GetComponent<UnitSelection>();
                Assert.That(encounter.TransferInstallationStorage(bearerActor, locker, false, regularSlot), Is.True);
                Assert.That(encounter.TransferInstallationStorage(bearerActor, locker, false, luckySlot), Is.True);
                Assert.That(locker.Storage.Quantity(regularSlot) + locker.Storage.Quantity(luckySlot), Is.Zero);

                selection.SelectSingle(bearer, false);
                Assert.That(command.DropInventory(bearer, SlotOf(bearer.Inventory, lucky.InstanceId), 1),
                    Is.EqualTo(SupplyActionResult.EquipmentDropped));
                var dropped = encounter.SupplyCrates.Single(crate => crate.Source == SupplySource.Dropped && crate.MarkerItem == lucky);
                Assert.That(lucky.Owner, Is.Null);
                command.PickupSupply(dropped, false);
                Assert.That(dropped.IsEmpty, Is.True);
                Assert.That(lucky.Owner, Is.SameAs(bearer.Inventory));

                Assert.That(command.TransferInventory(bearer, medic, SlotOf(bearer.Inventory, regular.InstanceId), 1),
                    Is.EqualTo(SupplyActionResult.ItemsTransferred));
                bearerActor.ReceiveDirectHealthDamage(10000);
                Assert.That(bearerActor.IsSquadCorpse, Is.True);
                selection.SelectSingle(medic, false);
                command.RecoverCorpse(bearerActor, false);
                for (float end = Time.time + 3; medic.SkillOrders.Pending > 0 && Time.time < end;) yield return null;
                Assert.That(medic.SkillOrders.Result, Is.EqualTo(SkillResult.Applied));
                Assert.That(bearerActor.Revive(25), Is.True);
                Assert.That(Enumerable.Range(0, UnitInventory.GeneralSlots)
                    .SelectMany(bearer.Inventory.ItemsAt).Any(item => item.Definition.Id == catalogId), Is.False);
                Assert.That(medic.Inventory.At(SlotOf(medic.Inventory, lucky.InstanceId)), Is.SameAs(lucky));
                Assert.That(medic.Inventory.At(SlotOf(medic.Inventory, regular.InstanceId)), Is.SameAs(regular));
                Assert.That(lucky.Owner, Is.SameAs(medic.Inventory));
                Assert.That(regular.Owner, Is.SameAs(medic.Inventory));
            }
            finally
            {
                Time.timeScale = savedTimeScale;
                UnitCommand.SelectMap01RosterTest(false);
                UnitCommand.Map01RosterTestDirectoryOverride = null;
                if (Directory.Exists(folder)) Directory.Delete(folder, true);
            }

            static int SlotOf(UnitInventory inventory, Guid itemId) => Enumerable.Range(0, inventory.Capacity)
                .Single(index => inventory.At(index)?.InstanceId == itemId);
        }

        [UnityTest]
        public IEnumerator Map01NineCatalogWeightsShareWorldAndLogisticsLedger()
        {
            var weights = FarmCatalogWeights.Default;
            Assert.That(weights.Valid, Is.True);
            EquipmentCatalogCategory[] categories = { EquipmentCatalogCategory.Automatic, EquipmentCatalogCategory.Shotgun,
                EquipmentCatalogCategory.Machine, EquipmentCatalogCategory.Sniper, EquipmentCatalogCategory.SemiAuto,
                EquipmentCatalogCategory.Flamethrower, EquipmentCatalogCategory.EnergyWeapon,
                EquipmentCatalogCategory.GrenadeLauncher, EquipmentCatalogCategory.Mortar };
            int[] counts = { 35, 15, 8, 8, 8, 6, 6, 8, 6 };
            int boundary = 0;
            foreach (var (category, index) in categories.Select((category, index) => (category, index)))
            {
                int weight = counts[index];
                Assert.That(Enumerable.Range(boundary, weight).All(ticket => weights.Roll(ticket) == category), Is.True);
                boundary += weight;
            }
            var random = new System.Random(1);
            Assert.That(DevelopmentSupplySchedule.PickCatalogRecord(EquipmentCatalogCategory.Mortar, 3, random, _ => true).Id,
                Is.EqualTo("primary.atlas"));
            Assert.That(DevelopmentSupplySchedule.PickCatalogRecord(EquipmentCatalogCategory.Optic, 3, random, null), Is.Null);

            string folder = Path.Combine(Path.GetTempPath(), "TaskForce-NineCatalog-" + Guid.NewGuid().ToString("N"));
            float savedScale = Time.timeScale;
            UnitCommand.Map01RosterTestDirectoryOverride = folder;
            UnitCommand.SelectMap01RosterTest(false);
            try
            {
                yield return SceneManager.LoadSceneAsync("Map01");
                yield return null;
                ClickRosterTestButton("Toggle Map01 roster test");
                yield return null;
                yield return null;
                var command = UnityEngine.Object.FindFirstObjectByType<UnitCommand>();
                GameObject.Find("Team Name").GetComponent<InputField>().text = "Nine catalog groups";
                ClickRosterTestButton("Map01 Test Add logistics-specialist");
                ClickRosterTestButton("Leader 1");
                ClickRosterTestButton("Start combat");
                yield return null;
                yield return null;

                var encounter = command.ActiveEncounter;
                Assert.That(encounter.Farming.CatalogWeights, Is.EqualTo(weights));
                var supplier = command.SquadMembers[0];
                var selection = command.GetComponent<UnitSelection>();
                var skill = ClassSkills.LogisticsGearSupply;
                supplier.Progression.AwardExperience(10000);
                selection.SelectSingle(supplier, false);
                Assert.That(command.InvestSkill(supplier, GrowthSkill.R, 0), Is.EqualTo(InvestmentResult.Applied));
                Assert.That(skill.TryRank(supplier.Progression, out var rank), Is.True);

                int elapsed = 1891;
                encounter.AdvanceFarm(elapsed);
                SupplyCrate world = FindWorldRecord();
                while (world == null && elapsed < 2521)
                {
                    elapsed = encounter.Farming.NextLootRoundSeconds + 1;
                    encounter.AdvanceFarm(elapsed);
                    world = FindWorldRecord();
                }
                Assert.That(world, Is.Not.Null, "World LV3 record from an added category with one delivery slot remaining");
                encounter.Evacuation.Advance(elapsed);
                typeof(Encounter).GetField("farmStarted", BindingFlags.Instance | BindingFlags.NonPublic)
                    .SetValue(encounter, Time.timeAsDouble - elapsed);

                SupplyCrate FindWorldRecord() => encounter.SupplyCrates.FirstOrDefault(crate =>
                    crate.Source == SupplySource.Farm && crate.MarkerItem?.Definition is { Level: 3 } item &&
                    IsNewCategory(item.Id) && encounter.Farming.CombinedGearTierThree(item.Id) == 1);
                var worldItem = world.MarkerItem;
                string definitionId = worldItem.Definition.Id;
                Assert.That(DevelopmentSupplySchedule.IsCatalogSupplyRecord(worldItem.Definition), Is.True);
                Assert.That(worldItem.Definition.Weapon, Is.Null);
                Vector3 origin = supplier.transform.position;
                SkillTarget? request = null;
                for (int x = -24; x <= 24 && !request.HasValue; x++)
                for (int z = -24; z <= 24 && !request.HasValue; z++)
                {
                    var target = new SkillTarget(origin + new Vector3(x, 0, z));
                    if (encounter.TryPlanLogisticsSupply(supplier, skill, target, rank, out var order) &&
                        order.SupplyBundles.Single().id == definitionId)
                        request = target;
                }
                Assert.That(request.HasValue, Is.True, definitionId);
                Assert.That(command.UseSkill(supplier, skill, request.Value, false), Is.EqualTo(SkillResult.Preparing));
                yield return new WaitForSeconds(5.2f);
                var delivery = encounter.SupplyCrates.Single(crate => crate.Source == SupplySource.LogisticsGear &&
                    crate.MarkerItem?.Definition.Id == definitionId);
                var deliveredId = delivery.MarkerItem.InstanceId;
                Assert.That(delivery.MarkerItem.Definition, Is.SameAs(worldItem.Definition));
                Assert.That(encounter.Farming.CombinedGearTierThree(definitionId), Is.EqualTo(2));
                Assert.That(encounter.Farming.TryDeliverGearTierThree(definitionId, () => throw new InvalidOperationException()), Is.False);

                Assert.That(supplier.Navigation.Agent.Warp(world.Position), Is.True);
                command.PickupSupply(world, false);
                Assert.That(world.IsEmpty, Is.True);
                int slot = Enumerable.Range(0, UnitInventory.GeneralSlots).Single(index => supplier.Inventory.At(index) == worldItem);

                ClickRosterTestButton("Pause Match");
                ClickRosterTestButton("Save and End Match Session");
                ClickRosterTestButton("Confirm Match Save");
                yield return null;
                yield return null;
                command = UnityEngine.Object.FindFirstObjectByType<UnitCommand>();
                ClickRosterTestButton("Match Save Browser");
                if (GameObject.Find("Open Manual Saves").GetComponent<Button>().interactable)
                    ClickRosterTestButton("Open Manual Saves");
                ClickRosterTestButton("Continue Slot 0");
                yield return null;
                yield return null;

                encounter = command.ActiveEncounter;
                Assert.That(encounter, Is.Not.Null);
                Assert.That(encounter.Farming.CatalogWeights, Is.EqualTo(weights));
                Assert.That(encounter.Farming.CombinedGearTierThree(definitionId), Is.EqualTo(2));
                Assert.That(command.SquadMembers[0].Inventory.At(slot).InstanceId, Is.EqualTo(worldItem.InstanceId));
                Assert.That(encounter.SupplyCrates.Single(crate => crate.Source == SupplySource.LogisticsGear)
                    .MarkerItem.InstanceId, Is.EqualTo(deliveredId));
            }
            finally
            {
                Time.timeScale = savedScale;
                UnitCommand.SelectMap01RosterTest(false);
                UnitCommand.Map01RosterTestDirectoryOverride = null;
                if (Directory.Exists(folder)) Directory.Delete(folder, true);
            }

            static bool IsNewCategory(string id) => ApprovedEquipmentCatalog.TryGet(id, out var entry) &&
                entry.Category is EquipmentCatalogCategory.SemiAuto or EquipmentCatalogCategory.Flamethrower or
                    EquipmentCatalogCategory.EnergyWeapon or EquipmentCatalogCategory.GrenadeLauncher or EquipmentCatalogCategory.Mortar;
        }

        [UnityTest]
        public IEnumerator Map01LogisticsGearEquipsAndRestoresArmorAndLightFrame()
        {
            string folder = Path.Combine(Path.GetTempPath(), "TaskForce-LogisticsEquip-" + Guid.NewGuid().ToString("N"));
            UnitCommand.SelectMap01RosterTest(false);
            UnitCommand.Map01RosterTestDirectoryOverride = folder;
            try
            {
                yield return SceneManager.LoadSceneAsync("Map01");
                yield return null;
                ClickRosterTestButton("Toggle Map01 roster test");
                yield return null;
                yield return null;
                var command = UnityEngine.Object.FindFirstObjectByType<UnitCommand>();
                GameObject.Find("Team Name").GetComponent<InputField>().text = "Equipment delivery";
                ClickRosterTestButton("Map01 Test Add logistics-specialist");
                ClickRosterTestButton("Map01 Test Add logistics-specialist");
                ClickRosterTestButton("Map01 Test Add rifleman");
                ClickRosterTestButton("Leader 1");
                ClickRosterTestButton("Start combat");
                yield return null;
                yield return null;

                const string armorId = "armor.heavy";
                const string frameId = EquipmentContent.LightFrameId;
                var encounter = command.ActiveEncounter;
                var selection = command.GetComponent<UnitSelection>();
                var skill = ClassSkills.LogisticsGearSupply;
                var collector = command.SquadMembers[0];
                var receiver = command.SquadMembers[2];
                string receiverId = receiver.UnitId;
                var receiverActor = receiver.GetComponent<Combatant>();
                // Open LV3 requests without consuming the fixture's per-ID budget via periodic loot.
                encounter.Evacuation.Advance(1891);
                int armorCount = encounter.Farming.CombinedGearTierThree(armorId);
                int frameCount = encounter.Farming.CombinedGearTierThree(frameId);

                Request(command.SquadMembers[0], armorId);
                Request(command.SquadMembers[1], frameId);
                yield return new WaitForSeconds(5.2f);
                var armorCrate = Delivery(armorId);
                var frameCrate = Delivery(frameId);
                var armor = armorCrate.MarkerItem;
                var frame = frameCrate.MarkerItem;
                var formerArmor = collector.Inventory.At(UnitInventory.ArmorSlot);
                Assert.That(armorCrate.Equipment.Kind, Is.EqualTo(ItemKind.Armor));
                Assert.That(frameCrate.Equipment.Kind, Is.EqualTo(ItemKind.Part));

                Pickup(armorCrate);
                Assert.That(collector.Inventory.At(UnitInventory.ArmorSlot), Is.SameAs(armor));
                Assert.That(encounter.SupplyCrates.Any(crate => crate.Source == SupplySource.Dropped &&
                    crate.MarkerItem == formerArmor), Is.True);
                Pickup(frameCrate);

                Vector3 adjacent = collector.transform.position + Vector3.right * 2;
                Assert.That(receiver.Navigation.Agent.Warp(adjacent), Is.True);
                selection.SelectSingle(receiver, false);
                if (receiver.Inventory.At(UnitInventory.ArmorSlot) != null)
                    Assert.That(command.DropEquipment(UnitInventory.ArmorSlot), Is.EqualTo(SupplyActionResult.EquipmentDropped));
                float baseWalk = receiverActor.WalkSpeed;
                selection.SelectSingle(collector, false);
                Assert.That(command.TransferInventory(collector, receiver, UnitInventory.ArmorSlot, 1),
                    Is.EqualTo(SupplyActionResult.ItemsTransferred));
                Assert.That(receiver.Inventory.At(UnitInventory.ArmorSlot), Is.SameAs(armor));
                Assert.That(receiverActor.MaximumShield, Is.EqualTo(armor.Definition.Armor.Shield));
                float armoredWalk = baseWalk + armor.Definition.Armor.MoveStat * Map01Layout.MetersPerSecondPerStat;
                Assert.That(receiverActor.WalkSpeed, Is.EqualTo(armoredWalk).Within(.001));
                Assert.That(command.TransferInventory(collector, receiver, FrameSlot(collector), 1),
                    Is.EqualTo(SupplyActionResult.ItemsTransferred));
                Assert.That(receiver.Inventory.At(FrameSlot(receiver)), Is.SameAs(frame));

                selection.SelectSingle(receiver, false);
                Assert.That(command.UseInventorySlot(FrameSlot(receiver)), Is.EqualTo(SupplyActionResult.Treating));
                receiver.Inventory.AdvanceUse(receiverActor, Time.timeAsDouble + 1.01);
                Assert.That(receiver.Inventory.At(UnitInventory.PrimarySlot).Attached(PartClass.Frame), Is.SameAs(frame));
                float expectedWalk = armoredWalk + frame.Definition.Part.Value.Move * Map01Layout.MetersPerSecondPerStat;
                Assert.That(receiverActor.WalkSpeed, Is.EqualTo(expectedWalk).Within(.001));
                Assert.That(encounter.Farming.CombinedGearTierThree(armorId), Is.EqualTo(armorCount + 1));
                Assert.That(encounter.Farming.CombinedGearTierThree(frameId), Is.EqualTo(frameCount + 1));

                ClickRosterTestButton("Pause Match");
                ClickRosterTestButton("Save and End Match Session");
                ClickRosterTestButton("Confirm Match Save");
                yield return null;
                yield return null;
                command = UnityEngine.Object.FindFirstObjectByType<UnitCommand>();
                ClickRosterTestButton("Match Save Browser");
                if (GameObject.Find("Open Manual Saves").GetComponent<Button>().interactable)
                    ClickRosterTestButton("Open Manual Saves");
                ClickRosterTestButton("Continue Slot 0");
                yield return null;
                yield return null;

                encounter = command.ActiveEncounter;
                receiver = command.SquadMembers.Single(unit => unit.UnitId == receiverId);
                receiverActor = receiver.GetComponent<Combatant>();
                Assert.That(receiver.Inventory.At(UnitInventory.ArmorSlot).InstanceId, Is.EqualTo(armor.InstanceId));
                Assert.That(receiver.Inventory.At(UnitInventory.PrimarySlot).Attached(PartClass.Frame).InstanceId, Is.EqualTo(frame.InstanceId));
                Assert.That(receiverActor.MaximumShield, Is.EqualTo(armor.Definition.Armor.Shield));
                Assert.That(receiverActor.WalkSpeed, Is.EqualTo(expectedWalk).Within(.001));
                Assert.That(encounter.Farming.CombinedGearTierThree(armorId), Is.EqualTo(armorCount + 1));
                Assert.That(encounter.Farming.CombinedGearTierThree(frameId), Is.EqualTo(frameCount + 1));
                Assert.That(encounter.SupplyCrates.Any(crate => crate.Source == SupplySource.LogisticsGear), Is.False);

                void Request(SquadUnit supplier, string id)
                {
                    supplier.Progression.AwardExperience(10000);
                    selection.SelectSingle(supplier, false);
                    Assert.That(command.InvestSkill(supplier, GrowthSkill.R, 0), Is.EqualTo(InvestmentResult.Applied));
                    Assert.That(skill.TryRank(supplier.Progression, out var ranked), Is.True);
                    var origin = supplier.transform.position;
                    for (int x = -24; x <= 24; x++)
                    for (int z = -12; z <= 12; z++)
                    {
                        var requested = new SkillTarget(origin + new Vector3(x, 0, z));
                        if (!encounter.TryPlanLogisticsSupply(supplier, skill, requested, ranked, out var planned) ||
                            planned.SupplyBundles.Single().id != id) continue;
                        Assert.That(command.UseSkill(supplier, skill, requested, false), Is.EqualTo(SkillResult.Preparing));
                        return;
                    }
                    Assert.Fail($"No eligible supply position for {id}");
                }

                SupplyCrate Delivery(string id) => encounter.SupplyCrates.Single(crate =>
                    crate.Source == SupplySource.LogisticsGear && crate.MarkerItem?.Definition.Id == id);

                void Pickup(SupplyCrate crate)
                {
                    Assert.That(collector.Navigation.Agent.Warp(crate.Position), Is.True);
                    selection.SelectSingle(collector, false);
                    command.PickupSupply(crate, false);
                    Assert.That(crate.IsEmpty, Is.True);
                }

                int FrameSlot(SquadUnit unit) => Enumerable.Range(0, UnitInventory.GeneralSlots)
                    .Single(slot => unit.Inventory.At(slot)?.InstanceId == frame.InstanceId);
            }
            finally
            {
                UnitCommand.SelectMap01RosterTest(false);
                UnitCommand.Map01RosterTestDirectoryOverride = null;
                if (Directory.Exists(folder)) Directory.Delete(folder, true);
            }
        }

        [UnityTest]
        public IEnumerator Map01GearSupplyResumesOnceAndKeepsCatalogOwnership()
        {
            string folder = Path.Combine(Path.GetTempPath(), "TaskForce-Map01GearSupply-" + Guid.NewGuid().ToString("N"));
            UnitCommand.SelectMap01RosterTest(false);
            UnitCommand.Map01RosterTestDirectoryOverride = folder;
            try
            {
                yield return SceneManager.LoadSceneAsync("Map01");
                yield return null;
                ClickRosterTestButton("Toggle Map01 roster test");
                yield return null;
                yield return null;
                var command = UnityEngine.Object.FindFirstObjectByType<UnitCommand>();
                GameObject.Find("Team Name").GetComponent<InputField>().text = "Gear supply";
                ClickRosterTestButton("Map01 Test Add logistics-specialist");
                ClickRosterTestButton("Map01 Test Add rifleman");
                ClickRosterTestButton("Leader 1");
                ClickRosterTestButton("Start combat");
                yield return null;
                yield return null;
                var encounter = command.ActiveEncounter;
                var supplier = command.SquadMembers[0];
                var skill = ClassSkills.LogisticsGearSupply;
                var weights = SkillCatalog.LogisticsGearWeights;
                Assert.That((weights.catalog, weights.armor, weights.parts), Is.EqualTo((1, 1, 1)));
                for (int level = 1; level <= 4; level++)
                {
                    Assert.That(skill.TryGetRank(level, out var data), Is.True);
                    Assert.That((data.Energy, data.Cooldown, data.Range, data.Preparation),
                        Is.EqualTo((100, 320d - 20 * level, 300f, 5d)));
                }
                supplier.Progression.AwardExperience(10000);
                for (int rank = 0; rank < 4; rank++)
                    Assert.That(supplier.Progression.InvestSkill(GrowthSkill.Training, rank), Is.EqualTo(InvestmentResult.Applied));
                Assert.That(supplier.Progression.InvestSkill(GrowthSkill.R, 0), Is.EqualTo(InvestmentResult.Applied));

                // Advance the fixture's clocks and generate one production cycle after the LV3 threshold.
                encounter.Evacuation.Advance(1891);
                typeof(Encounter).GetField("farmStarted", BindingFlags.Instance | BindingFlags.NonPublic)
                    .SetValue(encounter, Time.timeAsDouble - 1891);
                encounter.AdvanceFarm(1891);

                var groups = new System.Collections.Generic.HashSet<DevelopmentGearGroup>();
                Vector3? requested = null;
                var origin = supplier.transform.position;
                Assert.That(skill.TryRank(supplier.Progression, out var ranked), Is.True);
                for (int x = -24; x <= 24; x++)
                for (int z = -12; z <= 12; z++)
                {
                    var position = origin + new Vector3(x, 0, z);
                    if (!encounter.TryPlanLogisticsSupply(supplier, skill, new SkillTarget(position), ranked, out var order))
                        continue;
                    var entry = order.SupplyBundles.Single();
                    var item = DevelopmentSupplySchedule.CatalogSupplyRecord(entry.id) ?? InventoryCatalog.FindPickup(entry.id);
                    Assert.That(entry.quantity, Is.EqualTo(1));
                    Assert.That(item, Is.Not.Null);
                    if (DevelopmentSupplySchedule.IsCatalogSupplyRecord(item))
                    {
                        groups.Add(DevelopmentGearGroup.CatalogRecords);
                        if (item.Level == 3) requested ??= position;
                    }
                    else groups.Add(item.Kind == ItemKind.Armor ? DevelopmentGearGroup.Armor : DevelopmentGearGroup.Parts);
                    if (groups.Count == 3 && requested.HasValue) break;
                }
                Assert.That(groups.Count, Is.EqualTo(3));
                Assert.That(requested, Is.Not.Null, "An uncapped LV3 catalog record in the existing candidate pool");

                var actor = supplier.GetComponent<Combatant>();
                double energy = actor.Energy;
                command.GetComponent<UnitSelection>().SelectSingle(supplier, false);
                Assert.That(command.ActiveDefinition(GrowthSkill.R), Is.SameAs(skill));
                Assert.That(command.UseSkill(supplier, skill, new SkillTarget(origin + Vector3.right * 301), false),
                    Is.EqualTo(SkillResult.InvalidTarget));
                Assert.That(actor.Energy, Is.EqualTo(energy));
                Assert.That(supplier.SkillOrders.Read(skill, Time.timeAsDouble).Seconds, Is.Zero);
                Assert.That(command.UseSkill(supplier, skill, new SkillTarget(requested.Value), false),
                    Is.EqualTo(SkillResult.Preparing));
                Assert.That(actor.Energy, Is.EqualTo(energy));
                Assert.That(supplier.SkillOrders.TrySupplyPreview(Time.timeAsDouble, out var landing, out var time), Is.True);
                Assert.That(time, Is.EqualTo(5).Within(.05));
                Assert.That(encounter.CaptureCheckpoint(out var before, isolatedRoster: true), Is.EqualTo(CheckpointStatus.Ok));
                var pending = before.squad.members[0].DeferredOrders.Single();
                string id = pending.supplyBundles.Single().id;
                var record = DevelopmentSupplySchedule.CatalogSupplyRecord(id);
                Assert.That(record.Level, Is.EqualTo(3));
                int worldCount = encounter.Farming.CombinedGearTierThree(id);

                ClickRosterTestButton("Pause Match");
                ClickRosterTestButton("Save and End Match Session");
                ClickRosterTestButton("Confirm Match Save");
                yield return null;
                yield return null;
                command = UnityEngine.Object.FindFirstObjectByType<UnitCommand>();
                ClickRosterTestButton("Match Save Browser");
                if (GameObject.Find("Open Manual Saves").GetComponent<Button>().interactable)
                    ClickRosterTestButton("Open Manual Saves");
                ClickRosterTestButton("Continue Slot 0");
                yield return null;
                yield return null;
                encounter = command.ActiveEncounter;
                supplier = command.SquadMembers[0];
                actor = supplier.GetComponent<Combatant>();
                Assert.That(encounter.RunId, Is.EqualTo(before.runId));
                Assert.That(supplier.SkillOrders.TrySupplyPreview(Time.timeAsDouble, out var restoredLanding, out _), Is.True);
                Assert.That(restoredLanding, Is.EqualTo(landing));
                Assert.That(encounter.SupplyCrates.Any(crate => crate.Source == SupplySource.LogisticsGear), Is.False);
                yield return new WaitForSeconds(5.2f);
                var crate = encounter.SupplyCrates.Single(value => value.Source == SupplySource.LogisticsGear);
                Assert.That(crate.Position, Is.EqualTo(landing));
                Assert.That(crate.MarkerItem.Definition, Is.SameAs(record));
                Assert.That(actor.Energy, Is.InRange(energy - 100, energy - 99));
                Assert.That(supplier.SkillOrders.Read(skill, Time.timeAsDouble).Seconds, Is.EqualTo(255).Within(.5));
                Assert.That(encounter.Farming.CombinedGearTierThree(id), Is.EqualTo(worldCount + 1));

                var ownedId = crate.MarkerItem.InstanceId;
                var collector = command.SquadMembers[1];
                Assert.That(collector.Navigation.Agent.Warp(crate.Position), Is.True);
                command.GetComponent<UnitSelection>().SelectSingle(collector, false);
                command.PickupSupply(crate, false);
                Assert.That(crate.IsEmpty, Is.True);
                var collected = Enumerable.Range(0, UnitInventory.GeneralSlots).Select(collector.Inventory.At)
                    .Single(item => item?.InstanceId == ownedId);
                Assert.That(collected.Definition.Kind, Is.EqualTo(ItemKind.InventoryOnly));
                Assert.That(encounter.Farming.CombinedGearTierThree(id), Is.EqualTo(worldCount + 1));

                // The same per-ID budget backs requests and the production world's LV3 candidate filters.
                if (worldCount == 0)
                    Assert.That(encounter.Farming.TryDeliverGearTierThree(id, () => true), Is.True);
                Assert.That(encounter.Farming.TryDeliverGearTierThree(id, () => throw new InvalidOperationException("Capped")), Is.False);
                Assert.That(encounter.CaptureCheckpoint(out var collectedSave, isolatedRoster: true), Is.EqualTo(CheckpointStatus.Ok));
                Assert.That(collectedSave.entities.farm.deliveredGearTierThree.Single(entry => entry.id == id).count,
                    Is.EqualTo(2 - worldCount));
                ClickRosterTestButton("Pause Match");
                ClickRosterTestButton("Save and End Match Session");
                ClickRosterTestButton("Confirm Match Save");
                yield return null;
                yield return null;
                command = UnityEngine.Object.FindFirstObjectByType<UnitCommand>();
                ClickRosterTestButton("Match Save Browser");
                if (GameObject.Find("Open Manual Saves").GetComponent<Button>().interactable)
                    ClickRosterTestButton("Open Manual Saves");
                ClickRosterTestButton("Continue Slot 0");
                yield return null;
                yield return null;
                encounter = command.ActiveEncounter;
                Assert.That(encounter.Farming.CombinedGearTierThree(id), Is.EqualTo(2));
                Assert.That(encounter.SupplyCrates.Any(value => value.Source == SupplySource.LogisticsGear), Is.False);
                collector = command.SquadMembers[1];
                var owned = Enumerable.Range(0, UnitInventory.GeneralSlots).Select(collector.Inventory.At)
                    .Single(item => item?.InstanceId == ownedId);
                Assert.That(owned.Definition, Is.SameAs(record));
            }
            finally
            {
                UnitCommand.SelectMap01RosterTest(false);
                UnitCommand.Map01RosterTestDirectoryOverride = null;
                if (Directory.Exists(folder)) Directory.Delete(folder, true);
            }
        }

        [UnityTest]
        public IEnumerator Map01SupplySharingMovesOnlyLooseOwnedItemsInFormationOrderAcrossContinue()
        {
            string folder = Path.Combine(Path.GetTempPath(), "TaskForce-Map01SupplyShare-" + Guid.NewGuid().ToString("N"));
            UnitCommand.SelectMap01RosterTest(false);
            UnitCommand.Map01RosterTestDirectoryOverride = folder;
            try
            {
                yield return SceneManager.LoadSceneAsync("Map01");
                yield return null;
                ClickRosterTestButton("Toggle Map01 roster test");
                yield return null;
                yield return null;
                var command = UnityEngine.Object.FindFirstObjectByType<UnitCommand>();
                GameObject.Find("Team Name").GetComponent<InputField>().text = "Supply sharing";
                foreach (string role in new[] { "logistics-specialist", "rifleman", "engineer", "medic", "scout" })
                    ClickRosterTestButton("Map01 Test Add " + role);
                ClickRosterTestButton("Leader 1");
                ClickRosterTestButton("Start combat");
                yield return null;
                yield return null;
                var encounter = command.ActiveEncounter;
                Assert.That(encounter.IsProductionSurvival && encounter.IsolatedRoleRoster, Is.True);
                var donor = command.SquadMembers[0];
                var first = command.SquadMembers[1];
                var second = command.SquadMembers[2];
                var busy = command.SquadMembers[3];
                var distant = command.SquadMembers[4];
                var origin = donor.transform.position;
                Assert.That(first.Navigation.Agent.Warp(origin), Is.True);
                Assert.That(second.Navigation.Agent.Warp(origin), Is.True);
                Assert.That(busy.Navigation.Agent.Warp(origin), Is.True);
                Assert.That(UnityEngine.AI.NavMesh.SamplePosition(origin + Vector3.right * 30, out var farGround,
                    15, UnityEngine.AI.NavMesh.AllAreas), Is.True);
                var distantPoint = farGround.position;
                Assert.That(distant.Navigation.Agent.Warp(distantPoint), Is.True);
                Assert.That(Vector3.Distance(distant.transform.position, origin), Is.GreaterThan(9));
                SetReserve(donor, 6);
                SetReserve(first, 2);
                SetReserve(second, 2);
                SetReserve(busy, 0);
                SetReserve(distant, 0);
                var donorBox = new ItemInstance(ItemDefinition.MagazineBox);
                var firstBox = new ItemInstance(ItemDefinition.MagazineBox);
                while (firstBox.BoxCount < 8) firstBox.PutMagazine(new ItemInstance(ItemDefinition.Magazine));
                Assert.That(donor.Inventory.TryStore(donorBox) && first.Inventory.TryStore(firstBox), Is.True);
                Assert.That(firstBox.BoxCount, Is.GreaterThan(0));
                Assert.That(donorBox.BoxCount, Is.GreaterThan(0));
                int donorBoxCount = donorBox.BoxCount;
                int firstBoxCount = firstBox.BoxCount;
                var sourceIds = LooseIds(donor);
                var busyItem = new ItemInstance(ItemDefinition.MagazineBox);
                Assert.That(busy.Inventory.TryStore(busyItem), Is.True);
                int busySlot = Enumerable.Range(0, UnitInventory.GeneralSlots).Single(slot => busy.Inventory.At(slot) == busyItem);
                Assert.That(busy.Inventory.ReserveManualAid(busySlot, busyItem), Is.True);

                var actor = donor.GetComponent<Combatant>();
                float stamina = donor.Navigation.StaminaCapacity;
                float speed = actor.WalkSpeed;
                donor.Progression.AwardExperience(450);
                Assert.That(donor.Progression.InvestSkill(GrowthSkill.Training, 1), Is.Not.EqualTo(InvestmentResult.Applied));
                Assert.That(donor.Progression.InvestSkill(GrowthSkill.Training, 0), Is.EqualTo(InvestmentResult.Applied));
                Assert.That(donor.Progression.InvestSkill(GrowthSkill.Training, 1), Is.EqualTo(InvestmentResult.Applied));
                Assert.That(donor.Navigation.StaminaCapacity, Is.EqualTo(stamina));
                Assert.That(donor.Progression.InvestSkill(GrowthSkill.Training, 2), Is.EqualTo(InvestmentResult.Applied));
                Assert.That(donor.Navigation.StaminaCapacity, Is.EqualTo(stamina + 20));
                Assert.That(actor.WalkSpeed, Is.EqualTo(speed + .1f * Map01Layout.MetersPerSecondPerStat).Within(.002));
                command.GetComponent<UnitSelection>().SelectSingle(donor, false);
                yield return new WaitForSecondsRealtime(.15f);
                ClickRosterTestButton("Toggle Skills");
                Assert.That(command.ActiveDefinition(GrowthSkill.W), Is.EqualTo(ClassSkills.LogisticsSupplyShare));
                double energy = actor.Energy;
                ClickRosterTestButton("Skill W");
                Assert.That(actor.SupplyShareEnabled && actor.Energy == energy, Is.True);
                Assert.That(donor.Inventory.ReserveCount, Is.EqualTo(6));
                yield return new WaitForSeconds(1.1f);
                Assert.That((donor.Inventory.ReserveCount, first.Inventory.ReserveCount, second.Inventory.ReserveCount,
                    busy.Inventory.ReserveCount, distant.Inventory.ReserveCount), Is.EqualTo((5, 3, 2, 0, 0)));
                Assert.That(LooseIds(first).Intersect(sourceIds).Count(), Is.EqualTo(1));
                busy.Inventory.CommitManualAid(busySlot, busyItem, _ => false);
                Assert.That(busy.Navigation.Agent.Warp(distantPoint), Is.True);
                Assert.That(encounter.CaptureCheckpoint(out var before, isolatedRoster: true), Is.EqualTo(CheckpointStatus.Ok));
                Assert.That(before.squad.members[0].supplyShare.remaining, Is.InRange(.3, 1));

                ClickRosterTestButton("Pause Match");
                ClickRosterTestButton("Save and End Match Session");
                ClickRosterTestButton("Confirm Match Save");
                yield return null;
                yield return null;
                command = UnityEngine.Object.FindFirstObjectByType<UnitCommand>();
                ClickRosterTestButton("Match Save Browser");
                if (GameObject.Find("Open Manual Saves").GetComponent<Button>().interactable)
                    ClickRosterTestButton("Open Manual Saves");
                ClickRosterTestButton("Continue Slot 0");
                yield return null;
                yield return null;
                encounter = command.ActiveEncounter;
                Assert.That(encounter.RunId, Is.EqualTo(before.runId));
                donor = command.SquadMembers[0];
                first = command.SquadMembers[1];
                second = command.SquadMembers[2];
                actor = donor.GetComponent<Combatant>();
                Assert.That(actor.SupplyShareEnabled, Is.True);
                Assert.That(donor.Navigation.StaminaCapacity, Is.EqualTo(stamina + 20));
                Assert.That((donor.Inventory.ReserveCount, first.Inventory.ReserveCount, second.Inventory.ReserveCount),
                    Is.EqualTo((5, 3, 2)));
                Assert.That(encounter.CaptureCheckpoint(out var restored, isolatedRoster: true), Is.EqualTo(CheckpointStatus.Ok));
                Assert.That(restored.squad.members[0].supplyShare.remaining,
                    Is.EqualTo(before.squad.members[0].supplyShare.remaining).Within(.2));
                yield return new WaitForSeconds(1f);
                Assert.That((donor.Inventory.ReserveCount, first.Inventory.ReserveCount, second.Inventory.ReserveCount),
                    Is.EqualTo((4, 3, 3)));
                Assert.That(LooseIds(second).Intersect(sourceIds).Count(), Is.EqualTo(1));

                command.GetComponent<UnitSelection>().SelectSingle(donor, false);
                yield return new WaitForSecondsRealtime(.15f);
                if (!command.AuxiliarySkills) ClickRosterTestButton("Toggle Skills");
                ClickRosterTestButton("Skill W");
                yield return new WaitForSeconds(1.1f);
                Assert.That(donor.Inventory.ReserveCount, Is.EqualTo(4));
                Assert.That(GameObject.Find("Skill W").GetComponentInChildren<Text>().text, Does.Contain("OFF"));
                SetReserve(first, 5);
                SetReserve(second, 5);
                ClickRosterTestButton("Skill W");
                yield return new WaitForSeconds(1.1f);
                Assert.That(donor.Inventory.ReserveCount, Is.EqualTo(4));
                SetReserve(first, 4);
                SetReserve(second, 4);
                yield return new WaitForSeconds(2.1f);
                Assert.That((donor.Inventory.ReserveCount, first.Inventory.ReserveCount, second.Inventory.ReserveCount),
                    Is.EqualTo((3, 5, 4)));
                Assert.That(LooseIds(donor).Concat(LooseIds(first)).Concat(LooseIds(second)).Distinct().Count(), Is.EqualTo(12));
                Assert.That(Box(donor).BoxCount, Is.EqualTo(donorBoxCount));
                Assert.That(Box(first).BoxCount, Is.EqualTo(firstBoxCount));
            }
            finally
            {
                UnitCommand.SelectMap01RosterTest(false);
                UnitCommand.Map01RosterTestDirectoryOverride = null;
                if (Directory.Exists(folder)) Directory.Delete(folder, true);
            }

            static Guid[] LooseIds(SquadUnit member) => member.Inventory.ItemsAt(UnitInventory.ReserveSlot)
                .Select(item => item.InstanceId).ToArray();

            static ItemInstance Box(SquadUnit member) => Enumerable.Range(0, UnitInventory.GeneralSlots)
                .Select(member.Inventory.At).Single(item => item?.Definition.Kind == ItemKind.MagazineBox);

            static void SetReserve(SquadUnit member, int count)
            {
                var inventory = member.Inventory;
                if (inventory.ReserveCount > count)
                    Assert.That(inventory.Drop(UnitInventory.ReserveSlot, inventory.ReserveCount - count), Is.Not.Null);
                while (inventory.ReserveCount < count)
                {
                    var fixture = UnitInventory.CreateDevelopmentPack("rifleman");
                    Assert.That(fixture.TryStore(new ItemInstance(ItemDefinition.Magazine)), Is.True);
                    Assert.That(fixture.TransferLooseMagazineTo(inventory), Is.True);
                }
            }
        }

        [UnityTest]
        public IEnumerator Map01SupportAssetsRetuneNewCastsAndPreserveActiveEffects()
        {
            string folder = Path.Combine(Path.GetTempPath(), "TaskForce-Map01SupportTuning-" + Guid.NewGuid().ToString("N"));
            UnitCommand.SelectMap01RosterTest(false);
            UnitCommand.Map01RosterTestDirectoryOverride = folder;
            var shieldRanks = RuntimeRanks(ClassSkills.PlasmaProtection);
            var recoveryRanks = RuntimeRanks(ClassSkills.BioRegeneration);
            var originalShield = shieldRanks[0];
            var originalRecovery = recoveryRanks[0];
            try
            {
                yield return SceneManager.LoadSceneAsync("Map01");
                yield return null;
                ClickRosterTestButton("Toggle Map01 roster test");
                yield return null;
                yield return null;
                var command = UnityEngine.Object.FindFirstObjectByType<UnitCommand>();
                GameObject.Find("Team Name").GetComponent<InputField>().text = "Support tuning";
                ClickRosterTestButton("Map01 Test Add pyro-specialist");
                ClickRosterTestButton("Map01 Test Add bio-enhanced-operative");
                ClickRosterTestButton("Map01 Test Add pyro-specialist");
                ClickRosterTestButton("Leader 1");
                ClickRosterTestButton("Start combat");
                yield return null;
                yield return null;
                var encounter = command.ActiveEncounter;
                Assert.That(encounter.IsProductionSurvival && encounter.IsolatedRoleRoster, Is.True);
                Assert.That((originalShield.ShieldCapacity, originalShield.Energy, originalShield.Duration), Is.EqualTo((500, 90, 8d)));
                Assert.That((originalRecovery.Healing, originalRecovery.Energy, originalRecovery.Duration), Is.EqualTo((200, 70, 3d)));
                var pyro = command.SquadMembers[0];
                var bio = command.SquadMembers[1];
                LearnW(pyro);
                LearnW(bio);
                typeof(Combatant).GetField("health", BindingFlags.Instance | BindingFlags.NonPublic)
                    .SetValue(bio.GetComponent<Combatant>(), 100d);
                CastW(ClassSkills.PlasmaProtection, pyro);
                CastW(ClassSkills.BioRegeneration, bio);
                Assert.That(encounter.CaptureCheckpoint(out var before, isolatedRoster: true), Is.EqualTo(CheckpointStatus.Ok));
                Assert.That(before.squad.members[0].plasmaTuning.capacity, Is.EqualTo(500));
                Assert.That(before.squad.members[1].bioRecoveryDuration, Is.EqualTo(3));

                int slot = 0;
                shieldRanks[slot] = RankFromEditedAsset("PlasmaProtection", new SkillDefinitionAsset.Rank
                {
                    energy = 55, cooldown = 45.5f, charges = 1, duration = 6, shieldCapacity = 320
                });
                recoveryRanks[slot] = RankFromEditedAsset("BioRegeneration", new SkillDefinitionAsset.Rank
                {
                    energy = 45, cooldown = 100, charges = 1, duration = 2, healing = 180
                });

                ClickRosterTestButton("Pause Match");
                ClickRosterTestButton("Save and End Match Session");
                ClickRosterTestButton("Confirm Match Save");
                yield return null;
                yield return null;
                command = UnityEngine.Object.FindFirstObjectByType<UnitCommand>();
                ClickRosterTestButton("Match Save Browser");
                if (GameObject.Find("Open Manual Saves").GetComponent<Button>().interactable)
                    ClickRosterTestButton("Open Manual Saves");
                ClickRosterTestButton("Continue Slot 0");
                yield return null;
                yield return null;
                encounter = command.ActiveEncounter;
                Assert.That(encounter.RunId, Is.EqualTo(before.runId));
                Assert.That(encounter.CaptureCheckpoint(out var restored, isolatedRoster: true), Is.EqualTo(CheckpointStatus.Ok));
                Assert.That(restored.squad.members[0].plasmaShield, Is.EqualTo(500));
                Assert.That(restored.squad.members[0].plasmaTuning.duration, Is.EqualTo(8));
                Assert.That(restored.squad.members[1].bioRecoveryDuration, Is.EqualTo(3));
                Assert.That(restored.squad.members[1].bioRecoveryRate,
                    Is.EqualTo(before.squad.members[1].bioRecoveryRate));

                var next = command.SquadMembers[2];
                var nextActor = next.GetComponent<Combatant>();
                LearnW(next);
                command.GetComponent<UnitSelection>().SelectSingle(next, false);
                yield return new WaitForSecondsRealtime(.15f);
                var hover = new UnityEngine.EventSystems.PointerEventData(UnityEngine.EventSystems.EventSystem.current);
                GameObject.Find("Skill W").GetComponent<UnityEngine.EventSystems.EventTrigger>().OnPointerEnter(hover);
                yield return new WaitForSecondsRealtime(.15f);
                var tooltip = UiText.Get("SkillPlasmaShieldTooltip", UiText.Get(ClassSkills.PlasmaProtection.LabelKey), 320, 6, 55, 45.5);
                Assert.That(GameObject.Find("Training Tooltip").GetComponent<Text>().text, Does.Contain(tooltip));
                double energy = nextActor.Energy;
                CastW(ClassSkills.PlasmaProtection, next);
                Assert.That(nextActor.Energy, Is.EqualTo(energy - 55));
                Assert.That(nextActor.TemporaryShield, Is.EqualTo(320));
                Assert.That(next.SkillOrders.Read(ClassSkills.PlasmaProtection, Time.timeAsDouble).Seconds, Is.EqualTo(45.5).Within(.01));
                Assert.That(encounter.CaptureCheckpoint(out var retuned, isolatedRoster: true), Is.EqualTo(CheckpointStatus.Ok));
                Assert.That(retuned.squad.members[2].plasmaTuning.duration, Is.EqualTo(6));

                void LearnW(SquadUnit member)
                {
                    member.Progression.AwardExperience(450);
                    Assert.That(member.Progression.InvestSkill(GrowthSkill.W, 0), Is.EqualTo(InvestmentResult.Applied));
                }
                void CastW(SkillDefinition skill, SquadUnit member)
                {
                    command.GetComponent<UnitSelection>().SelectSingle(member, false);
                    Assert.That(command.UseSkill(member, skill, default, false), Is.EqualTo(SkillResult.Applied));
                }
            }
            finally
            {
                shieldRanks[0] = originalShield;
                recoveryRanks[0] = originalRecovery;
                UnitCommand.SelectMap01RosterTest(false);
                UnitCommand.Map01RosterTestDirectoryOverride = null;
                if (Directory.Exists(folder)) Directory.Delete(folder, true);
            }

            static SkillRankData[] RuntimeRanks(SkillDefinition skill) => (SkillRankData[])typeof(SkillDefinition)
                .GetField("ranks", BindingFlags.Instance | BindingFlags.NonPublic).GetValue(skill);

            static SkillRankData RankFromEditedAsset(string name, SkillDefinitionAsset.Rank rank)
            {
                var asset = UnityEngine.Object.Instantiate(Resources.Load<SkillDefinitionAsset>("Skills/" + name));
                try
                {
                    var ranks = (SkillDefinitionAsset.Rank[])typeof(SkillDefinitionAsset)
                        .GetField("ranks", BindingFlags.Instance | BindingFlags.NonPublic).GetValue(asset);
                    ranks[0] = rank;
                    Assert.That(asset.Build().TryGetRank(1, out var tuning), Is.True);
                    return tuning;
                }
                finally
                {
                    UnityEngine.Object.Destroy(asset);
                }
            }
        }

        [UnityTest]
        public IEnumerator Map01MixedRosterDropsDisplacedArmorWithItsOwnIdentity()
        {
            string folder = Path.Combine(Path.GetTempPath(), "TaskForce-Map01ArmorOwnership-" + Guid.NewGuid().ToString("N"));
            UnitCommand.SelectMap01RosterTest(false);
            UnitCommand.Map01RosterTestDirectoryOverride = folder;
            try
            {
                yield return SceneManager.LoadSceneAsync("Map01");
                yield return null;
                ClickRosterTestButton("Toggle Map01 roster test");
                yield return null;
                yield return null;
                var command = UnityEngine.Object.FindFirstObjectByType<UnitCommand>();
                GameObject.Find("Team Name").GetComponent<InputField>().text = "Armor ownership";
                ClickRosterTestButton("Map01 Test Add rifleman");
                ClickRosterTestButton("Map01 Test Add logistics-specialist");
                ClickRosterTestButton("Map01 Test Add mortar-specialist");
                ClickRosterTestButton("Leader 1");
                ClickRosterTestButton("Start combat");
                yield return null;
                yield return null;

                var encounter = command.ActiveEncounter;
                Assert.That(encounter.IsProductionSurvival && encounter.IsolatedRoleRoster, Is.True);
                var army = command.SquadMembers;
                var mortar = army[2];
                var actor = mortar.GetComponent<Combatant>();
                foreach (var unit in army)
                {
                    var armor = unit.Inventory.At(UnitInventory.ArmorSlot);
                    Assert.That(armor.Definition.Id, Is.EqualTo(InventoryCatalog.StartingArmorId));
                    Assert.That(armor.Definition.Armor.Defense, Is.EqualTo(40));
                    var wearer = unit.GetComponent<Combatant>();
                    Assert.That(wearer.MaximumShield, Is.EqualTo(40));
                    Assert.That(wearer.Shield, Is.EqualTo(40));
                }
                Guid[] armorIds = army.Select(unit => unit.Inventory.At(UnitInventory.ArmorSlot).InstanceId).ToArray();
                Assert.That(armorIds.Distinct().Count(), Is.EqualTo(3));
                typeof(Combatant).GetField("shield", BindingFlags.Instance | BindingFlags.NonPublic)
                    .SetValue(actor, CombatShield.FromCheckpoint(40, 17, 0, Time.timeAsDouble));

                encounter.AdvanceFarm(1890);
                var farmed = encounter.SupplyCrates.First(crate => crate.Source == SupplySource.Farm && !crate.IsEmpty &&
                    crate.Equipment is { Kind: ItemKind.Armor } item && item.Id != InventoryCatalog.StartingArmorId &&
                    item.Armor.Shield >= 17);
                Guid farmedItemId = farmed.MarkerItem.InstanceId;
                var armorDefinition = farmed.Equipment;
                var point = farmed.Position;
                var selection = command.GetComponent<UnitSelection>();
                Assert.That(mortar.Navigation.Agent.Warp(point), Is.True);
                selection.SelectSingle(mortar, false);
                command.PickupSupply(farmed, false);
                Assert.That(farmed.IsEmpty, Is.True);
                Assert.That(encounter.SupplyCrates.Contains(farmed), Is.False);
                Assert.That(mortar.Inventory.At(UnitInventory.ArmorSlot).InstanceId, Is.EqualTo(farmedItemId));
                Assert.That(actor.Shield, Is.EqualTo(17));
                Assert.That(actor.MaximumShield, Is.EqualTo(armorDefinition.Armor.Shield));
                var displaced = encounter.SupplyCrates.Single(crate => crate.MarkerItem?.InstanceId == armorIds[2]);
                Assert.That(displaced.Source, Is.EqualTo(SupplySource.Dropped));
                Assert.That(displaced.EntityId, Is.Not.EqualTo(farmed.EntityId));

                var rifle = army[0];
                Assert.That(rifle.Navigation.Agent.Warp(point), Is.True);
                selection.SelectSingle(rifle, false);
                Assert.That(command.DropEquipment(UnitInventory.ArmorSlot), Is.EqualTo(SupplyActionResult.EquipmentDropped));
                selection.SelectSingle(mortar, false);
                Assert.That(command.TransferInventory(mortar, rifle, UnitInventory.ArmorSlot, 1),
                    Is.EqualTo(SupplyActionResult.ItemsTransferred));
                Assert.That(actor.MaximumShield, Is.Zero);
                Assert.That(rifle.Inventory.At(UnitInventory.ArmorSlot).InstanceId, Is.EqualTo(farmedItemId));
                Assert.That(rifle.GetComponent<Combatant>().Shield, Is.Zero);

                ClickRosterTestButton("Pause Match");
                ClickRosterTestButton("Save and End Match Session");
                ClickRosterTestButton("Confirm Match Save");
                yield return null;
                yield return null;
                command = UnityEngine.Object.FindFirstObjectByType<UnitCommand>();
                ClickRosterTestButton("Match Save Browser");
                if (GameObject.Find("Open Manual Saves").GetComponent<Button>().interactable)
                    ClickRosterTestButton("Open Manual Saves");
                ClickRosterTestButton("Continue Slot 0");
                yield return null;
                yield return null;

                encounter = command.ActiveEncounter;
                army = command.SquadMembers;
                rifle = army[0];
                mortar = army[2];
                displaced = encounter.SupplyCrates.Single(crate => crate.MarkerItem?.InstanceId == armorIds[2]);
                Assert.That(displaced.Source, Is.EqualTo(SupplySource.Dropped));
                Assert.That(mortar.Inventory.At(UnitInventory.ArmorSlot), Is.Null);
                Assert.That(army[1].Inventory.At(UnitInventory.ArmorSlot).InstanceId, Is.EqualTo(armorIds[1]));
                Assert.That(rifle.Inventory.At(UnitInventory.ArmorSlot).InstanceId, Is.EqualTo(farmedItemId));
                Assert.That(encounter.SupplyCrates.Count(crate => crate.MarkerItem?.InstanceId == armorIds[0]), Is.EqualTo(1));
                selection = command.GetComponent<UnitSelection>();
                selection.SelectSingle(rifle, false);
                command.GetComponent<RtsInputController>().ToggleInventory();
                yield return new WaitForSecondsRealtime(.15f);
                Assert.That(GameObject.Find("Inventory F8").GetComponentInChildren<Text>().text,
                    Does.Contain(UiText.Get(armorDefinition.LabelKey)));
                selection.SelectSingle(mortar, false);
                command.PickupSupply(displaced, false);
                Assert.That(displaced.IsEmpty, Is.True);
                Assert.That(mortar.Inventory.At(UnitInventory.ArmorSlot).InstanceId, Is.EqualTo(armorIds[2]));
                Assert.That(mortar.GetComponent<Combatant>().Shield, Is.Zero);
            }
            finally
            {
                UnitCommand.SelectMap01RosterTest(false);
                UnitCommand.Map01RosterTestDirectoryOverride = null;
                if (Directory.Exists(folder)) Directory.Delete(folder, true);
            }
        }

        [UnityTest]
        public IEnumerator Map01CompanionPickerUsesSharedSupportCostsAndKeepsTheStartedRecharge()
        {
            string folder = Path.Combine(Path.GetTempPath(), "TaskForce-CompanionSupportCost-" + Guid.NewGuid().ToString("N"));
            UnitCommand.SelectMap01RosterTest(false);
            UnitCommand.Map01RosterTestDirectoryOverride = folder;
            try
            {
                yield return SceneManager.LoadSceneAsync("Map01");
                yield return null;
                ClickRosterTestButton("Toggle Map01 roster test");
                yield return null;
                yield return null;
                var command = UnityEngine.Object.FindFirstObjectByType<UnitCommand>();
                GameObject.Find("Team Name").GetComponent<InputField>().text = "Support costs";
                ClickRosterTestButton("Map01 Test Add engineer");
                ClickRosterTestButton("Map01 Test Add radio-operator");
                ClickRosterTestButton("Leader 1");
                ClickRosterTestButton("Formation Traits 1");
                EquipTrait("energy-cycle");
                EquipTrait("cool-judgment");
                ClickRosterTestButton("Close Traits");
                ClickRosterTestButton("Start combat");
                yield return null;
                yield return null;

                var engineer = command.SquadMembers[0];
                var radio = command.SquadMembers[1];
                var actor = engineer.GetComponent<Combatant>();
                var selection = command.GetComponent<UnitSelection>();
                var input = command.GetComponent<RtsInputController>();
                var encounter = command.ActiveEncounter;
                engineer.Progression.AwardExperience(3000);
                radio.Progression.AwardExperience(3000);
                Assert.That(engineer.Progression.InvestSkill(GrowthSkill.R, 0), Is.EqualTo(InvestmentResult.Applied));
                Assert.That(radio.Progression.InvestSkill(GrowthSkill.W, 0), Is.EqualTo(InvestmentResult.Applied));
                Assert.That(actor.RunTraits.Equipped(CommonTrait.EnergyCycle), Is.True);
                Assert.That(actor.RunTraits.Equipped(CommonTrait.CoolJudgment), Is.True);

                var point = Map01Probe.CampfirePad;
                Assert.That(Map01Probe.InstallationResumeFixture.WarpForPlacement(radio, point, Vector3.back), Is.True);
                Assert.That(engineer.Navigation.Agent.Warp(radio.transform.position + Vector3.back * 3), Is.True);
                selection.SelectSingle(radio, false);
                input.PressSkill(GrowthSkill.W, append: false);
                Assert.That(input.SubmitAimedSkill(new SkillTarget(point)), Is.EqualTo(SkillResult.Preparing));
                double deadline = Time.realtimeSinceStartupAsDouble + 4;
                while (radio.SkillOrders.Result == SkillResult.Preparing && Time.realtimeSinceStartupAsDouble < deadline)
                    yield return null;
                Assert.That(radio.SkillOrders.Result, Is.EqualTo(SkillResult.Applied));
                Assert.That(radio.SkillOrders.Read(ClassSkills.RadioNetwork, Time.timeAsDouble).Seconds, Is.EqualTo(60).Within(.15));
                Assert.That(actor.RadioNetworkSeconds(Time.timeAsDouble), Is.Positive);

                selection.SelectSingle(engineer, false);
                var skill = ClassSkills.EngineerCompanion;
                Assert.That(skill.TryRank(engineer.Progression, out var rank), Is.True);
                Assert.That(engineer.SkillOrders.Read(skill, Time.timeAsDouble).Energy, Is.EqualTo(20));
                Assert.That(engineer.SkillOrders.CooldownFor(skill, rank, Time.timeAsDouble), Is.EqualTo(24.3).Within(.001));
                double energy = actor.Energy;
                input.PressSkill(GrowthSkill.R, append: false);
                Assert.That(input.ChoosingEngineerCompanion, Is.True);
                Assert.That(input.HandleEscape(), Is.True);
                Assert.That(actor.Energy, Is.EqualTo(energy));
                Assert.That(actor.RunTraits.Ready(CommonTrait.EnergyCycle, Time.timeAsDouble), Is.True);
                Assert.That(engineer.SkillOrders.Read(skill, Time.timeAsDouble).Charges, Is.EqualTo(2));

                input.PressSkill(GrowthSkill.R, append: false);
                yield return new WaitForSecondsRealtime(.15f);
                Assert.That(GameObject.Find("Support Companion Counts").GetComponent<Text>().text,
                    Is.EqualTo(UiText.Get("SkillCompanionCounts", 0, 1, 2, 2, 20)));
                Assert.That(GameObject.Find("Support Companion Cooldown").GetComponent<Text>().text,
                    Is.EqualTo(UiText.Get("SkillTooltipCd", 24.3)));
                energy = actor.Energy;
                ClickRosterTestButton("Create Repair Companion");
                double now = Time.timeAsDouble;
                var started = engineer.SkillOrders.Read(skill, now);
                Assert.That(encounter.RepairCompanions.Count, Is.EqualTo(1));
                Assert.That(actor.Energy, Is.EqualTo(energy - 20));
                Assert.That(actor.RunTraits.Ready(CommonTrait.EnergyCycle, now), Is.False);
                Assert.That(started.Charges, Is.EqualTo(1));
                Assert.That(started.Energy, Is.EqualTo(40));
                Assert.That(started.Seconds, Is.EqualTo(24.3).Within(.001));

                input.PressSkill(GrowthSkill.R, append: false);
                energy = actor.Energy;
                input.ChooseEngineerCompanion(EngineerCompanionRole.Cargo);
                Assert.That(input.SkillInputResult, Is.EqualTo(SkillResult.NoBenefit));
                Assert.That(actor.Energy, Is.EqualTo(energy));
                Assert.That(engineer.SkillOrders.Read(skill, now).Charges, Is.EqualTo(1));
                Assert.That(MapRoute.TryGround(new Vector2(-1050, -1000), out var outside), Is.True);
                Assert.That(engineer.Navigation.Agent.Warp(outside), Is.True);
                Assert.That(actor.RadioNetworkSeconds(now), Is.Zero);
                Assert.That(engineer.SkillOrders.CooldownFor(skill, rank, now), Is.EqualTo(27).Within(.001));
                Assert.That(engineer.SkillOrders.Read(skill, now).Seconds, Is.EqualTo(started.Seconds).Within(.001));

                ClickRosterTestButton("Pause Match");
                ClickRosterTestButton("Save and End Match Session");
                ClickRosterTestButton("Confirm Match Save");
                yield return null;
                yield return null;
                command = UnityEngine.Object.FindFirstObjectByType<UnitCommand>();
                ClickRosterTestButton("Match Save Browser");
                if (GameObject.Find("Open Manual Saves").GetComponent<Button>().interactable)
                    ClickRosterTestButton("Open Manual Saves");
                ClickRosterTestButton("Continue Slot 0");
                yield return null;
                yield return null;

                engineer = command.SquadMembers[0];
                actor = engineer.GetComponent<Combatant>();
                now = Time.timeAsDouble;
                Assert.That(command.ActiveEncounter.RepairCompanions.Count, Is.EqualTo(1));
                Assert.That(engineer.SkillOrders.Read(skill, now).Charges, Is.EqualTo(1));
                Assert.That(engineer.SkillOrders.Read(skill, now).Seconds, Is.EqualTo(24.3).Within(.5));
                Assert.That(actor.RunTraits.Ready(CommonTrait.EnergyCycle, now), Is.False);
            }
            finally
            {
                UnitCommand.SelectMap01RosterTest(false);
                UnitCommand.Map01RosterTestDirectoryOverride = null;
                if (Directory.Exists(folder)) Directory.Delete(folder, true);
            }

            static void EquipTrait(string id)
            {
                string button = "Test trait " + id;
                while (GameObject.Find(button) == null &&
                    GameObject.Find("Next test traits").GetComponent<Button>().interactable)
                    ClickRosterTestButton("Next test traits");
                ClickRosterTestButton(button);
            }
        }

        [UnityTest]
        public IEnumerator Map01CoolJudgmentShortensMedicAndScoutSupportAndKeepsSavedTimers()
        {
            string folder = Path.Combine(Path.GetTempPath(), "TaskForce-SupportCooldown-" + Guid.NewGuid().ToString("N"));
            UnitCommand.SelectMap01RosterTest(false);
            UnitCommand.Map01RosterTestDirectoryOverride = folder;
            try
            {
                yield return SceneManager.LoadSceneAsync("Map01");
                yield return null;
                ClickRosterTestButton("Toggle Map01 roster test");
                yield return null;
                yield return null;
                var command = UnityEngine.Object.FindFirstObjectByType<UnitCommand>();
                GameObject.Find("Team Name").GetComponent<InputField>().text = "Support cooldown";
                ClickRosterTestButton("Map01 Test Add medic");
                ClickRosterTestButton("Map01 Test Add scout");
                ClickRosterTestButton("Leader 1");
                for (int i = 1; i <= 2; i++)
                {
                    ClickRosterTestButton("Formation Traits " + i);
                    while (GameObject.Find("Test trait cool-judgment") == null &&
                        GameObject.Find("Next test traits").GetComponent<Button>().interactable)
                        ClickRosterTestButton("Next test traits");
                    ClickRosterTestButton("Test trait cool-judgment");
                    ClickRosterTestButton("Close Traits");
                }
                ClickRosterTestButton("Start combat");
                yield return null;
                yield return null;

                var medic = command.SquadMembers[0];
                var scout = command.SquadMembers[1];
                var selection = command.GetComponent<UnitSelection>();
                var input = command.GetComponent<RtsInputController>();
                Assert.That(medic.GetComponent<Combatant>().RunTraits.Equipped(CommonTrait.CoolJudgment), Is.True);
                Assert.That(scout.GetComponent<Combatant>().RunTraits.Equipped(CommonTrait.CoolJudgment), Is.True);
                medic.Progression.AwardExperience(3000);
                scout.Progression.AwardExperience(3000);
                Assert.That(medic.Progression.InvestSkill(GrowthSkill.E, 0), Is.EqualTo(InvestmentResult.Applied));
                Assert.That(scout.Progression.InvestSkill(GrowthSkill.W, 0), Is.EqualTo(InvestmentResult.Applied));
                Assert.That(scout.Progression.InvestSkill(GrowthSkill.R, 0), Is.EqualTo(InvestmentResult.Applied));

                var stimulant = ClassSkills.Resolve(ClassSkills.Medic, GrowthSkill.E);
                selection.SelectSingle(medic, false);
                double medicEnergy = medic.GetComponent<Combatant>().Energy;
                input.PressSkill(GrowthSkill.E, append: false);
                input.PressSkill(GrowthSkill.E, append: false);
                Assert.That(medic.SkillOrders.Result, Is.EqualTo(SkillResult.Applied));
                Assert.That(medic.GetComponent<Combatant>().Energy, Is.EqualTo(medicEnergy - 30));
                Assert.That(medic.SkillOrders.Read(stimulant, Time.timeAsDouble).Seconds, Is.EqualTo(40.5).Within(.001));

                Assert.That(MapRoute.TryGround(new Vector2(-1050, -1200), out var start), Is.True);
                Assert.That(MapRoute.TryGround(new Vector2(-1050, -1180), out var landing), Is.True);
                Assert.That(scout.Navigation.Agent.Warp(start), Is.True);
                selection.SelectSingle(scout, false);
                var radar = ClassSkills.ReconRadar;
                Assert.That(radar.TryRank(scout.Progression, out var rank), Is.True);
                Assert.That(scout.SkillOrders.CooldownFor(radar, rank, Time.timeAsDouble), Is.EqualTo(54).Within(.001));
                double scoutEnergy = scout.GetComponent<Combatant>().Energy;
                input.PressSkill(GrowthSkill.R, append: false);
                Assert.That(input.SubmitAimedSkill(new SkillTarget(landing)), Is.EqualTo(SkillResult.Applied));
                Assert.That(Vector3.Distance(scout.transform.position, landing), Is.LessThan(.4));
                Assert.That(scout.GetComponent<Combatant>().Energy, Is.EqualTo(scoutEnergy - 40));
                Assert.That(scout.SkillOrders.Read(ClassSkills.ReconLeap, Time.timeAsDouble).Seconds, Is.EqualTo(40.5).Within(.001));

                ClickRosterTestButton("Pause Match");
                ClickRosterTestButton("Save and End Match Session");
                ClickRosterTestButton("Confirm Match Save");
                yield return null;
                yield return null;
                command = UnityEngine.Object.FindFirstObjectByType<UnitCommand>();
                ClickRosterTestButton("Match Save Browser");
                if (GameObject.Find("Open Manual Saves").GetComponent<Button>().interactable)
                    ClickRosterTestButton("Open Manual Saves");
                ClickRosterTestButton("Continue Slot 0");
                yield return null;
                yield return null;

                medic = command.SquadMembers[0];
                scout = command.SquadMembers[1];
                Assert.That(medic.SkillOrders.Read(stimulant, Time.timeAsDouble).Seconds, Is.EqualTo(40.5).Within(.5));
                Assert.That(scout.SkillOrders.Read(ClassSkills.ReconLeap, Time.timeAsDouble).Seconds, Is.EqualTo(40.5).Within(.5));
                Assert.That(scout.SkillOrders.CooldownFor(radar, rank, Time.timeAsDouble), Is.EqualTo(54).Within(.001));
            }
            finally
            {
                UnitCommand.SelectMap01RosterTest(false);
                UnitCommand.Map01RosterTestDirectoryOverride = null;
                if (Directory.Exists(folder)) Directory.Delete(folder, true);
            }
        }

        [UnityTest]
        public IEnumerator Map01TerrainContaminationUsesClaimedDefeatsAndContinuesTheDecayPhase()
        {
            string folder = Path.Combine(Path.GetTempPath(), "TaskForce-TerrainContamination-" + Guid.NewGuid().ToString("N"));
            UnitCommand.SelectMap01RosterTest(false);
            UnitCommand.Map01RosterTestDirectoryOverride = folder;
            try
            {
                yield return SceneManager.LoadSceneAsync("Map01");
                yield return null;
                ClickRosterTestButton("Toggle Map01 roster test");
                yield return null;
                yield return null;
                var command = UnityEngine.Object.FindFirstObjectByType<UnitCommand>();
                GameObject.Find("Team Name").GetComponent<InputField>().text = "Terrain status";
                ClickRosterTestButton("Map01 Test Add rifleman");
                ClickRosterTestButton("Leader 1");
                ClickRosterTestButton("Start combat");
                yield return null;
                yield return null;

                var encounter = command.ActiveEncounter;
                var unit = command.SquadMembers[0];
                var actor = unit.GetComponent<Combatant>();
                var layout = command.MinimapLayout;
                Vector3 center = Ground(-1045, -1195);
                Vector3 adjacent = Ground(-1035, -1195);
                Assert.That(unit.Navigation.Agent.Warp(center), Is.True);
                var creature = encounter.SpawnMonster(center, "infected-standard");
                Assert.That(creature, Is.Not.Null);
                creature.ReceiveDirectHealthDamage(creature.CurrentHealth);
                Assert.That(creature.TryClaimDefeat(creature.LifeGeneration), Is.False);
                Assert.That(encounter.TerrainContaminationAt(center).Value, Is.EqualTo(.5));
                Assert.That(encounter.TerrainContaminationAt(adjacent).Value, Is.Zero);

                var floorProbe = new TerrainContamination(TerrainContaminationRules.Default, layout);
                floorProbe.RecordClaimedDefeat(center, 2, 4);
                Assert.That(floorProbe.At(center, 2).Value, Is.EqualTo(5));
                Assert.That(floorProbe.At(center, 1).Value, Is.Zero);
                floorProbe.Advance(5, _ => { });
                Assert.That(floorProbe.At(center, 2).Value, Is.EqualTo(4));

                float cleanSpeed = actor.WalkSpeed;
                double hp = actor.CurrentHealth;
                for (int count = 0; count < 11; count++) encounter.RecordTerrainDefeat(center, 4);
                encounter.AdvanceTerrainContamination(1);
                var exposure = encounter.TerrainContaminationAt(center);
                Assert.That(exposure.Value, Is.EqualTo(55.5));
                Assert.That(exposure.Tier, Is.EqualTo(2));
                Assert.That(actor.CurrentHealth, Is.EqualTo(hp - 1).Within(.001));
                Assert.That(actor.WalkSpeed, Is.EqualTo(cleanSpeed * .9).Within(.001));
                Assert.That(unit.Navigation.Agent.Warp(adjacent), Is.True);
                encounter.AdvanceTerrainContamination(.25);
                Assert.That(actor.WalkSpeed, Is.EqualTo(cleanSpeed).Within(.001));
                Assert.That(unit.Navigation.Agent.Warp(center), Is.True);

                for (int count = 0; count < 10; count++) encounter.RecordTerrainDefeat(center, 4);
                Assert.That(encounter.TerrainContaminationAt(center).Value, Is.EqualTo(100));
                // Create a second sparse cell with a fractional value that should survive this save.
                encounter.RecordTerrainDefeat(adjacent, 1);
                double initialPhase;
                Assert.That(encounter.CaptureCheckpoint(out var snapshot, isolatedRoster: true), Is.EqualTo(CheckpointStatus.Ok));
                var savedTerrain = snapshot.entities.terrainContamination;
                initialPhase = savedTerrain.decayPhase;
                Assert.That(initialPhase, Is.GreaterThan(1).And.LessThan(5));
                var duplicate = savedTerrain;
                duplicate.cells = savedTerrain.cells.Concat(new[] { savedTerrain.cells[0] }).ToArray();
                snapshot.entities.terrainContamination = duplicate;
                Assert.That(encounter.PreviewCheckpoint(snapshot, out _), Is.EqualTo(CheckpointStatus.Corrupt));
                snapshot.entities.terrainContamination = default;
                Assert.That(encounter.PreviewCheckpoint(snapshot, out _), Is.EqualTo(CheckpointStatus.Ok));

                ClickRosterTestButton("Pause Match");
                Assert.That(encounter.CaptureCheckpoint(out snapshot, isolatedRoster: true), Is.EqualTo(CheckpointStatus.Ok));
                double pausedPhase = snapshot.entities.terrainContamination.decayPhase;
                yield return new WaitForSecondsRealtime(.15f);
                Assert.That(encounter.CaptureCheckpoint(out snapshot, isolatedRoster: true), Is.EqualTo(CheckpointStatus.Ok));
                Assert.That(snapshot.entities.terrainContamination.decayPhase, Is.EqualTo(pausedPhase));
                ClickRosterTestButton("Save and End Match Session");
                ClickRosterTestButton("Confirm Match Save");
                yield return null;
                yield return null;
                command = UnityEngine.Object.FindFirstObjectByType<UnitCommand>();
                ClickRosterTestButton("Match Save Browser");
                if (GameObject.Find("Open Manual Saves").GetComponent<Button>().interactable)
                    ClickRosterTestButton("Open Manual Saves");
                ClickRosterTestButton("Continue Slot 0");
                yield return null;
                yield return null;

                encounter = command.ActiveEncounter;
                unit = command.SquadMembers[0];
                actor = unit.GetComponent<Combatant>();
                Assert.That(encounter.TerrainContaminationAt(center).Value, Is.EqualTo(100));
                Assert.That(encounter.TerrainContaminationAt(adjacent).Value, Is.EqualTo(.5));
                Assert.That(actor.WalkSpeed, Is.EqualTo(cleanSpeed * .7).Within(.001));
                command.GetComponent<UnitSelection>().SelectSingle(unit, false);
                yield return new WaitForSecondsRealtime(.18f);
                Assert.That(GameObject.Find("Skill Status").GetComponent<Text>().text,
                    Does.Contain(UiText.Get("TerrainContaminationTier6")));
                Assert.That(encounter.CaptureCheckpoint(out snapshot, isolatedRoster: true), Is.EqualTo(CheckpointStatus.Ok));
                double restoredPhase = snapshot.entities.terrainContamination.decayPhase;
                Assert.That(restoredPhase, Is.EqualTo(initialPhase).Within(.5));
                encounter.AdvanceTerrainContamination(5 - restoredPhase + .01);
                Assert.That(encounter.TerrainContaminationAt(center).Value, Is.EqualTo(99));
                Assert.That(encounter.TerrainContaminationAt(adjacent).Value, Is.Zero);
            }
            finally
            {
                UnitCommand.SelectMap01RosterTest(false);
                UnitCommand.Map01RosterTestDirectoryOverride = null;
                if (Directory.Exists(folder)) Directory.Delete(folder, true);
            }

            static Vector3 Ground(float x, float z)
            {
                Assert.That(MapRoute.TryGround(new Vector2(x, z), out Vector3 point), Is.True);
                return point;
            }
        }

        [UnityTest]
        public IEnumerator Map01CatalogPassivesApplyOnlyWhileEquippedAndSurviveContinue()
        {
            string folder = Path.Combine(Path.GetTempPath(), "TaskForce-CatalogPassives-" + Guid.NewGuid().ToString("N"));
            UnitCommand.SelectMap01RosterTest(false);
            UnitCommand.Map01RosterTestDirectoryOverride = folder;
            try
            {
                yield return SceneManager.LoadSceneAsync("Map01");
                yield return null;
                ClickRosterTestButton("Toggle Map01 roster test");
                yield return null;
                yield return null;
                var command = UnityEngine.Object.FindFirstObjectByType<UnitCommand>();
                GameObject.Find("Team Name").GetComponent<InputField>().text = "Equipment passives";
                ClickRosterTestButton("Map01 Test Add " + MatchCoreRules.EnergySpecialistId);
                ClickRosterTestButton("Map01 Test Add " + MatchCoreRules.BioEnhancedOperativeId);
                ClickRosterTestButton("Map01 Test Add " + ClassSkills.MortarRole);
                ClickRosterTestButton("Map01 Test Add rifleman");
                ClickRosterTestButton("Leader 4");
                ClickRosterTestButton("Start combat");
                yield return null;
                yield return null;

                var energyUnit = command.SquadMembers[0];
                var bioUnit = command.SquadMembers[1];
                var mortarUnit = command.SquadMembers[2];
                var energyActor = energyUnit.GetComponent<Combatant>();
                var bioActor = bioUnit.GetComponent<Combatant>();
                var mortarActor = mortarUnit.GetComponent<Combatant>();
                var selection = command.GetComponent<UnitSelection>();
                double baseRecovery = energyActor.RecoveryRate(GrowthAttribute.Energy);
                int baseCapacity = bioActor.MaximumEnergy;
                double originalEnergy = bioActor.Energy;
                int novaSlot = Store(energyUnit, "primary.nova");
                int ruinSlot = Store(bioUnit, "primary.ruin");
                int ragnarokSlot = Store(mortarUnit, "primary.ragnarok");
                Assert.That(energyActor.RecoveryRate(GrowthAttribute.Energy), Is.EqualTo(baseRecovery));
                Assert.That(bioActor.MaximumEnergy, Is.EqualTo(baseCapacity));

                Equip(energyUnit, novaSlot);
                Assert.That(energyActor.TrySpendEnergy(10), Is.True);
                double energyBeforeTick = energyActor.Energy;
                energyActor.Recover(1);
                Assert.That(energyActor.Energy - energyBeforeTick, Is.EqualTo(baseRecovery + .5).Within(.0001));
                Equip(bioUnit, ruinSlot);
                Assert.That(bioActor.MaximumEnergy, Is.EqualTo(baseCapacity + 50));
                Assert.That(bioActor.Energy, Is.EqualTo(originalEnergy));

                Assert.That(command.ActiveEncounter.CaptureCheckpoint(out var legacy, isolatedRoster: true), Is.EqualTo(CheckpointStatus.Ok));
                foreach (var row in legacy.squad.members) row.balanceRevision = 3;
                legacy.squad.members.Single(row => row.unitId == bioUnit.UnitId).maximumEnergy = baseCapacity;
                Assert.That(command.ActiveEncounter.PreviewCheckpoint(legacy, out _), Is.EqualTo(CheckpointStatus.Ok));
                bioActor.ReceiveInstallationEnergy(1000);
                Assert.That(bioActor.Energy, Is.EqualTo(baseCapacity + 50));

                mortarUnit.Progression.AwardExperience(450);
                Assert.That(mortarUnit.Progression.InvestSkill(GrowthSkill.Training, 0), Is.EqualTo(InvestmentResult.Applied));
                var aid = SkillCatalog.SelfAid;
                Assert.That(aid.TryRank(mortarUnit.Progression, out var rank), Is.True);
                double baseCooldown = mortarUnit.SkillOrders.CooldownFor(aid, rank, Time.timeAsDouble);
                Equip(mortarUnit, ragnarokSlot);
                mortarActor.ReceiveDirectHealthDamage(40);
                Assert.That(command.UseSkill(mortarUnit, aid, default, false), Is.EqualTo(SkillResult.Applied));
                double activeCooldown = mortarUnit.SkillOrders.Read(aid, Time.timeAsDouble).Seconds;
                Assert.That(activeCooldown, Is.EqualTo(baseCooldown * .9).Within(.001));
                Assert.That(command.UseInventorySlot(UnitInventory.PrimarySlot), Is.EqualTo(SupplyActionResult.DisplayUnequipped));
                Assert.That(mortarUnit.SkillOrders.CooldownFor(aid, rank, Time.timeAsDouble), Is.EqualTo(baseCooldown));
                Assert.That(mortarUnit.SkillOrders.Read(aid, Time.timeAsDouble).Seconds, Is.EqualTo(activeCooldown).Within(.001));

                ClickRosterTestButton("Pause Match");
                ClickRosterTestButton("Save and End Match Session");
                ClickRosterTestButton("Confirm Match Save");
                yield return null;
                yield return null;
                command = UnityEngine.Object.FindFirstObjectByType<UnitCommand>();
                ClickRosterTestButton("Match Save Browser");
                if (GameObject.Find("Open Manual Saves").GetComponent<Button>().interactable)
                    ClickRosterTestButton("Open Manual Saves");
                ClickRosterTestButton("Continue Slot 0");
                yield return null;
                yield return null;

                mortarUnit = command.SquadMembers[2];
                energyUnit = command.SquadMembers[0];
                bioUnit = command.SquadMembers[1];
                energyActor = energyUnit.GetComponent<Combatant>();
                bioActor = bioUnit.GetComponent<Combatant>();
                selection = command.GetComponent<UnitSelection>();
                Assert.That(energyActor.RecoveryRate(GrowthAttribute.Energy), Is.EqualTo(baseRecovery + .5).Within(.0001));
                Assert.That(bioActor.MaximumEnergy, Is.EqualTo(baseCapacity + 50));
                Assert.That(bioActor.Energy, Is.EqualTo(baseCapacity + 50));
                Assert.That(mortarUnit.SkillOrders.Read(aid, Time.timeAsDouble).Seconds, Is.EqualTo(activeCooldown).Within(.5));
                selection.SelectSingle(energyUnit, false);
                Assert.That(command.UseInventorySlot(UnitInventory.PrimarySlot), Is.EqualTo(SupplyActionResult.DisplayUnequipped));
                Assert.That(energyActor.RecoveryRate(GrowthAttribute.Energy), Is.EqualTo(baseRecovery));
                selection.SelectSingle(bioUnit, false);
                Assert.That(command.UseInventorySlot(UnitInventory.PrimarySlot), Is.EqualTo(SupplyActionResult.DisplayUnequipped));
                Assert.That(bioActor.MaximumEnergy, Is.EqualTo(baseCapacity));
                Assert.That(bioActor.Energy, Is.EqualTo(baseCapacity));

                void Equip(SquadUnit unit, int slot)
                {
                    selection.SelectSingle(unit, false);
                    Assert.That(command.UseInventorySlot(slot), Is.EqualTo(SupplyActionResult.DisplayEquipped));
                }

                static int Store(SquadUnit unit, string id)
                {
                    var item = new ItemInstance(DevelopmentSupplySchedule.CatalogSupplyRecord(id));
                    Assert.That(unit.Inventory.TryStore(item), Is.True);
                    return Enumerable.Range(0, UnitInventory.GeneralSlots).Single(slot => unit.Inventory.At(slot) == item);
                }
            }
            finally
            {
                UnitCommand.SelectMap01RosterTest(false);
                UnitCommand.Map01RosterTestDirectoryOverride = null;
                if (Directory.Exists(folder)) Directory.Delete(folder, true);
            }
        }

        [UnityTest]
        public IEnumerator Map01NewRoleCatalogSlotResumesAndPreservesItemOwnership()
        {
            string folder = Path.Combine(Path.GetTempPath(), "TaskForce-CatalogSlot-" + Guid.NewGuid().ToString("N"));
            UnitCommand.SelectMap01RosterTest(false);
            UnitCommand.Map01RosterTestDirectoryOverride = folder;
            try
            {
                yield return SceneManager.LoadSceneAsync("Map01");
                yield return null;
                ClickRosterTestButton("Toggle Map01 roster test");
                yield return null;
                yield return null;
                var command = UnityEngine.Object.FindFirstObjectByType<UnitCommand>();
                GameObject.Find("Team Name").GetComponent<InputField>().text = "Catalog ownership";
                ClickRosterTestButton("Map01 Test Add logistics-specialist");
                ClickRosterTestButton("Map01 Test Add mortar-specialist");
                ClickRosterTestButton("Leader 1");
                ClickRosterTestButton("Start combat");
                yield return null;
                yield return null;

                var supply = command.SquadMembers[0];
                var mortar = command.SquadMembers[1];
                var selection = command.GetComponent<UnitSelection>();
                var atlas = new ItemInstance(LuckyDrawReward.ResolveExclusiveRecord(LuckyDrawReward.ExclusiveSavePrefix + "primary.atlas"));
                var ragnarok = new ItemInstance(DevelopmentSupplySchedule.CatalogSupplyRecord("primary.ragnarok"));
                Assert.That(supply.Inventory.TryStore(atlas), Is.True);
                Assert.That(mortar.Inventory.TryStore(ragnarok), Is.True);
                Assert.That(mortar.Navigation.Agent.Warp(supply.transform.position), Is.True);
                selection.SelectSingle(supply, false);
                int supplySlot = Find(supply, atlas.InstanceId);
                Assert.That(command.UseInventorySlot(supplySlot), Is.EqualTo(SupplyActionResult.EquipmentUnavailable));
                Assert.That(command.TransferInventory(supply, mortar, supplySlot, 1), Is.EqualTo(SupplyActionResult.ItemsTransferred));

                selection.SelectSingle(mortar, false);
                int atlasSlot = Find(mortar, atlas.InstanceId);
                Assert.That(command.MoveInventory(mortar, atlasSlot, UnitInventory.PrimarySlot, 1),
                    Is.EqualTo(SupplyActionResult.DisplayEquipped));
                Assert.That(command.UseInventorySlot(Find(mortar, ragnarok.InstanceId)), Is.EqualTo(SupplyActionResult.DisplayEquipped));
                Assert.That(mortar.Inventory.At(UnitInventory.PrimarySlot), Is.Null);
                Assert.That(mortar.GetComponent<Combatant>().VirtualMagazineCapacityStat, Is.EqualTo(25));
                Assert.That(mortar.Inventory.At(Find(mortar, atlas.InstanceId)).Owner, Is.SameAs(mortar.Inventory));
                Assert.That(mortar.Inventory.DisplayEquipment.InstanceId, Is.EqualTo(ragnarok.InstanceId));

                ClickRosterTestButton("Pause Match");
                ClickRosterTestButton("Save and End Match Session");
                ClickRosterTestButton("Confirm Match Save");
                yield return null;
                yield return null;
                command = UnityEngine.Object.FindFirstObjectByType<UnitCommand>();
                ClickRosterTestButton("Match Save Browser");
                if (GameObject.Find("Open Manual Saves").GetComponent<Button>().interactable)
                    ClickRosterTestButton("Open Manual Saves");
                ClickRosterTestButton("Continue Slot 0");
                yield return null;
                yield return null;

                mortar = command.SquadMembers[1];
                Assert.That(mortar.Inventory.At(UnitInventory.PrimarySlot), Is.Null);
                Assert.That(mortar.Inventory.DisplayEquipment.InstanceId, Is.EqualTo(ragnarok.InstanceId));
                Assert.That(mortar.Inventory.DisplayEquipment.Owner, Is.SameAs(mortar.Inventory));
                Assert.That(mortar.Inventory.At(Find(mortar, atlas.InstanceId)).Owner, Is.SameAs(mortar.Inventory));
                command.GetComponent<UnitSelection>().SelectSingle(mortar, false);
                Assert.That(command.UseInventorySlot(UnitInventory.PrimarySlot), Is.EqualTo(SupplyActionResult.DisplayUnequipped));
                Assert.That(mortar.Inventory.At(Find(mortar, ragnarok.InstanceId)).Owner, Is.SameAs(mortar.Inventory));
                Assert.That(mortar.Inventory.DisplayEquipment, Is.Null);
                Assert.That(command.UseInventorySlot(Find(mortar, atlas.InstanceId)), Is.EqualTo(SupplyActionResult.DisplayEquipped));
                Assert.That(command.DropInventory(mortar, UnitInventory.PrimarySlot, 1),
                    Is.EqualTo(SupplyActionResult.EquipmentDropped));
                var dropped = command.ActiveEncounter.SupplyCrates.Single(crate => crate.MarkerItem?.InstanceId == atlas.InstanceId);
                Assert.That(mortar.Navigation.Agent.Warp(dropped.Position), Is.True);
                command.PickupSupply(dropped, false);
                Assert.That(dropped.IsEmpty, Is.True);
                Assert.That(mortar.Inventory.At(Find(mortar, atlas.InstanceId)).Owner, Is.SameAs(mortar.Inventory));
            }
            finally
            {
                UnitCommand.SelectMap01RosterTest(false);
                UnitCommand.Map01RosterTestDirectoryOverride = null;
                if (Directory.Exists(folder)) Directory.Delete(folder, true);
            }

            static int Find(SquadUnit member, Guid id) => Enumerable.Range(0, UnitInventory.GeneralSlots)
                .Single(slot => member.Inventory.At(slot)?.InstanceId == id);
        }

        [UnityTest]
        public IEnumerator Map01NewRoleLightFrameFollowsTheEquippedCatalogItem()
        {
            string folder = Path.Combine(Path.GetTempPath(), "TaskForce-NewRoleFrame-" + Guid.NewGuid().ToString("N"));
            UnitCommand.SelectMap01RosterTest(false);
            UnitCommand.Map01RosterTestDirectoryOverride = folder;
            try
            {
                yield return SceneManager.LoadSceneAsync("Map01");
                yield return null;
                ClickRosterTestButton("Toggle Map01 roster test");
                yield return null;
                yield return null;
                var command = UnityEngine.Object.FindFirstObjectByType<UnitCommand>();
                GameObject.Find("Team Name").GetComponent<InputField>().text = "Catalog frame ownership";
                ClickRosterTestButton("Map01 Test Add mortar-specialist");
                ClickRosterTestButton("Map01 Test Add logistics-specialist");
                ClickRosterTestButton("Leader 1");
                ClickRosterTestButton("Start combat");
                yield return null;
                yield return null;

                var member = command.SquadMembers[0];
                var courier = command.SquadMembers[1];
                var actor = member.GetComponent<Combatant>();
                command.GetComponent<UnitSelection>().SelectSingle(member, false);
                var atlas = new ItemInstance(LuckyDrawReward.ResolveExclusiveRecord(LuckyDrawReward.ExclusiveSavePrefix + "primary.atlas"));
                var ragnarok = new ItemInstance(DevelopmentSupplySchedule.CatalogSupplyRecord("primary.ragnarok"));
                var frame = new ItemInstance(InventoryCatalog.FindPickup(EquipmentContent.LightFrameId));
                var replacement = new ItemInstance(frame.Definition);
                foreach (var item in new[] { atlas, ragnarok, frame, replacement })
                    Assert.That(member.Inventory.TryStore(item), Is.True);

                Assert.That(command.UseInventorySlot(Find(member, atlas.InstanceId)), Is.EqualTo(SupplyActionResult.DisplayEquipped));
                float speed = actor.WalkSpeed;
                Mount(frame);
                Mount(replacement);
                Assert.That(atlas.Attached(PartClass.Frame)?.InstanceId, Is.EqualTo(replacement.InstanceId));
                Assert.That(member.Inventory.At(Find(member, frame.InstanceId)).Owner, Is.SameAs(member.Inventory));
                Assert.That(actor.WalkSpeed - speed, Is.EqualTo(1f).Within(.001));

                Assert.That(command.UseInventorySlot(Find(member, ragnarok.InstanceId)), Is.EqualTo(SupplyActionResult.DisplayEquipped));
                Assert.That(actor.WalkSpeed, Is.EqualTo(speed).Within(.001));
                Assert.That(courier.Navigation.Agent.Warp(member.transform.position), Is.True);
                Assert.That(command.TransferInventory(member, courier, Find(member, atlas.InstanceId), 1),
                    Is.EqualTo(SupplyActionResult.ItemsTransferred));
                Assert.That(courier.Inventory.At(Find(courier, atlas.InstanceId)).Attached(PartClass.Frame)?.InstanceId,
                    Is.EqualTo(replacement.InstanceId));
                command.GetComponent<UnitSelection>().SelectSingle(courier, false);
                Assert.That(command.TransferInventory(courier, member, Find(courier, atlas.InstanceId), 1),
                    Is.EqualTo(SupplyActionResult.ItemsTransferred));
                command.GetComponent<UnitSelection>().SelectSingle(member, false);
                Assert.That(command.UseInventorySlot(Find(member, atlas.InstanceId)), Is.EqualTo(SupplyActionResult.DisplayEquipped));
                Assert.That(command.DropInventory(member, UnitInventory.PrimarySlot, 1), Is.EqualTo(SupplyActionResult.EquipmentDropped));
                Assert.That(actor.WalkSpeed, Is.EqualTo(speed).Within(.001));
                var crate = command.ActiveEncounter.SupplyCrates.Single(item => item.MarkerItem?.InstanceId == atlas.InstanceId);
                Assert.That(member.Navigation.Agent.Warp(crate.Position), Is.True);
                command.PickupSupply(crate, false);
                Assert.That(crate.IsEmpty, Is.True);
                Assert.That(command.UseInventorySlot(Find(member, atlas.InstanceId)), Is.EqualTo(SupplyActionResult.DisplayEquipped));

                ClickRosterTestButton("Pause Match");
                ClickRosterTestButton("Save and End Match Session");
                ClickRosterTestButton("Confirm Match Save");
                yield return null;
                yield return null;
                command = UnityEngine.Object.FindFirstObjectByType<UnitCommand>();
                ClickRosterTestButton("Match Save Browser");
                if (GameObject.Find("Open Manual Saves").GetComponent<Button>().interactable)
                    ClickRosterTestButton("Open Manual Saves");
                ClickRosterTestButton("Continue Slot 0");
                yield return null;
                yield return null;

                Assert.That(command.ActiveEncounter, Is.Not.Null, "The saved match should reopen with the mounted frame.");
                member = command.SquadMembers[0];
                actor = member.GetComponent<Combatant>();
                Assert.That(member.Inventory.DisplayEquipment.InstanceId, Is.EqualTo(atlas.InstanceId));
                Assert.That(member.Inventory.DisplayEquipment.Attached(PartClass.Frame)?.InstanceId, Is.EqualTo(replacement.InstanceId));
                Assert.That(actor.WalkSpeed - speed, Is.EqualTo(1f).Within(.001));
                command.GetComponent<UnitSelection>().SelectSingle(member, false);
                command.GetComponent<RtsInputController>().ToggleInventory();
                yield return new WaitForSecondsRealtime(.15f);
                var mountedParts = GameObject.Find("Mounted parts")?.GetComponent<Text>();
                Assert.That(mountedParts, Is.Not.Null);
                Assert.That(mountedParts.text, Does.Contain(UiText.ItemName(replacement.Definition)));
                ClickRosterTestButton("Detach Mounted Part");
                member.Inventory.AdvanceUse(actor, Time.timeAsDouble + 1.01);
                Assert.That(member.Inventory.DisplayEquipment.Attached(PartClass.Frame), Is.Null);
                Assert.That(member.Inventory.At(Find(member, replacement.InstanceId)).Owner, Is.SameAs(member.Inventory));
                Assert.That(actor.WalkSpeed, Is.EqualTo(speed).Within(.001));

                void Mount(ItemInstance part)
                {
                    Assert.That(command.MoveInventory(member, Find(member, part.InstanceId), UnitInventory.PrimarySlot, 1),
                        Is.EqualTo(SupplyActionResult.Treating));
                    member.Inventory.AdvanceUse(actor, Time.timeAsDouble + 1.01);
                }
            }
            finally
            {
                UnitCommand.SelectMap01RosterTest(false);
                UnitCommand.Map01RosterTestDirectoryOverride = null;
                if (Directory.Exists(folder)) Directory.Delete(folder, true);
            }

            static int Find(SquadUnit unit, Guid id) => Enumerable.Range(0, UnitInventory.GeneralSlots)
                .Single(slot => unit.Inventory.At(slot)?.InstanceId == id);
        }

        [UnityTest]
        public IEnumerator Map01MixedRosterMountsTheFarmedLightFrameOnACatalogLoadout()
        {
            string folder = Path.Combine(Path.GetTempPath(), "TaskForce-Map01LightFrame-" + Guid.NewGuid().ToString("N"));
            UnitCommand.SelectMap01RosterTest(false);
            UnitCommand.Map01RosterTestDirectoryOverride = folder;
            try
            {
                yield return SceneManager.LoadSceneAsync("Map01");
                yield return null;
                ClickRosterTestButton("Toggle Map01 roster test");
                yield return null;
                yield return null;
                var command = UnityEngine.Object.FindFirstObjectByType<UnitCommand>();
                GameObject.Find("Team Name").GetComponent<InputField>().text = "Light frame support";
                ClickRosterTestButton("Map01 Test Add rifleman");
                ClickRosterTestButton("Map01 Test Add mortar-specialist");
                ClickRosterTestButton("Leader 1");
                ClickRosterTestButton("Start combat");
                yield return null;
                yield return null;

                var encounter = command.ActiveEncounter;
                Assert.That(encounter.IsProductionSurvival && encounter.IsolatedRoleRoster, Is.True);
                var bearer = command.SquadMembers[0];
                var collector = command.SquadMembers[1];
                var actor = bearer.GetComponent<Combatant>();
                Assert.That(collector.Inventory.At(UnitInventory.PrimarySlot), Is.Null);
                Assert.That(encounter.ScheduledLoot, Is.Null);
                encounter.AdvanceFarm(3299);
                var drops = encounter.SupplyCrates.Where(crate =>
                    crate.Source == SupplySource.Farm && !crate.IsEmpty && crate.Equipment != null).ToArray();
                var catalogCrate = drops.FirstOrDefault(crate => crate.Equipment.IsDisplayEquipment &&
                    crate.Equipment.Compatible(bearer.DeploymentMember.RoleId));
                var frames = drops.Where(crate => crate.Equipment.Id == EquipmentContent.LightFrameId).ToArray();
                Assert.That(catalogCrate, Is.Not.Null);
                Assert.That(frames.Length, Is.InRange(1, 2));
                var frameCrate = frames[0];

                Take(bearer, catalogCrate);
                int slot = FindSlot(bearer, null, display: true);
                Assert.That(command.MoveInventory(bearer, slot, UnitInventory.PrimarySlot, 1),
                    Is.EqualTo(SupplyActionResult.DisplayEquipped));
                Guid catalogId = bearer.Inventory.DisplayEquipment.InstanceId;
                Take(collector, frameCrate);
                int collectorSlot = FindSlot(collector, EquipmentContent.LightFrameId);
                Guid frameId = collector.Inventory.At(collectorSlot).InstanceId;
                Assert.That(bearer.Navigation.Agent.Warp(frameCrate.Position), Is.True);
                Assert.That(command.TransferInventory(collector, bearer, collectorSlot, 1),
                    Is.EqualTo(SupplyActionResult.ItemsTransferred));
                command.GetComponent<UnitSelection>().SelectSingle(bearer, false);
                int frameSlot = FindSlot(bearer, EquipmentContent.LightFrameId);
                Assert.That(bearer.Inventory.At(frameSlot).InstanceId, Is.EqualTo(frameId));
                float originalSpeed = actor.WalkSpeed;
                Assert.That(command.MoveInventory(bearer, frameSlot, UnitInventory.PrimarySlot, 1),
                    Is.EqualTo(SupplyActionResult.Treating));
                bearer.Inventory.AdvanceUse(actor, Time.timeAsDouble + 1.01);
                Assert.That(bearer.Inventory.DisplayEquipment.Attached(PartClass.Frame)?.InstanceId, Is.EqualTo(frameId));
                Assert.That(actor.WalkSpeed - originalSpeed, Is.EqualTo(1f).Within(.001));

                ClickRosterTestButton("Pause Match");
                ClickRosterTestButton("Save and End Match Session");
                ClickRosterTestButton("Confirm Match Save");
                yield return null;
                yield return null;
                command = UnityEngine.Object.FindFirstObjectByType<UnitCommand>();
                ClickRosterTestButton("Match Save Browser");
                if (GameObject.Find("Open Manual Saves").GetComponent<Button>().interactable)
                    ClickRosterTestButton("Open Manual Saves");
                ClickRosterTestButton("Continue Slot 0");
                yield return null;
                yield return null;

                bearer = command.SquadMembers[0];
                actor = bearer.GetComponent<Combatant>();
                Assert.That(bearer.Inventory.DisplayEquipment.InstanceId, Is.EqualTo(catalogId));
                Assert.That(bearer.Inventory.DisplayEquipment.Attached(PartClass.Frame)?.InstanceId, Is.EqualTo(frameId));
                Assert.That(actor.WalkSpeed - originalSpeed, Is.EqualTo(1f).Within(.001));
                command.GetComponent<UnitSelection>().SelectSingle(bearer, false);
                command.GetComponent<RtsInputController>().ToggleInventory();
                yield return new WaitForSecondsRealtime(.15f);
                Assert.That(GameObject.Find("Mounted parts")?.GetComponent<Text>().text,
                    Does.Contain(UiText.Get("PartFrame")));
                ClickRosterTestButton("Detach Mounted Part");
                bearer.Inventory.AdvanceUse(actor, Time.timeAsDouble + 1.01);
                Assert.That(bearer.Inventory.DisplayEquipment.Attached(PartClass.Frame), Is.Null);
                Assert.That(bearer.Inventory.At(FindSlot(bearer, EquipmentContent.LightFrameId)).InstanceId, Is.EqualTo(frameId));
                Assert.That(actor.WalkSpeed, Is.EqualTo(originalSpeed).Within(.001));

                void Take(SquadUnit member, SupplyCrate crate)
                {
                    Assert.That(member.Navigation.Agent.Warp(crate.Position), Is.True);
                    command.GetComponent<UnitSelection>().SelectSingle(member, false);
                    command.PickupSupply(crate, false);
                    Assert.That(crate.IsEmpty, Is.True);
                }
            }
            finally
            {
                UnitCommand.SelectMap01RosterTest(false);
                UnitCommand.Map01RosterTestDirectoryOverride = null;
                if (Directory.Exists(folder)) Directory.Delete(folder, true);
            }

            static int FindSlot(SquadUnit unit, string itemId, bool display = false) =>
                Enumerable.Range(0, UnitInventory.GeneralSlots).Single(slot =>
                    unit.Inventory.At(slot) is { } item &&
                    (display ? item.Definition.IsDisplayEquipment : item.Definition.Id == itemId));
        }

        [UnityTest]
        public IEnumerator Map01WalkingCreatureReplacesAStaleRouteWithoutStopping()
        {
            string folder = Path.Combine(Path.GetTempPath(), "TaskForce-Map01GroundRoute-" + Guid.NewGuid().ToString("N"));
            UnitCommand.SelectMap01RosterTest(false);
            UnitCommand.Map01RosterTestDirectoryOverride = folder;
            try
            {
                yield return SceneManager.LoadSceneAsync("Map01");
                yield return null;
                ClickRosterTestButton("Toggle Map01 roster test");
                yield return null;
                yield return null;
                var command = UnityEngine.Object.FindFirstObjectByType<UnitCommand>();
                GameObject.Find("Team Name").GetComponent<InputField>().text = "Ground route";
                ClickRosterTestButton("Map01 Test Add rifleman");
                ClickRosterTestButton("Leader 1");
                ClickRosterTestButton("Start combat");
                var encounter = command.ActiveEncounter;
                Assert.That(encounter.IsProductionSurvival && encounter.IsolatedRoleRoster, Is.True);
                encounter.Roaming.Stop();
                command.GetComponent<UnitSelection>().SelectSingle(command.SquadMembers.Single(), false);
                command.Issue(Order.Stop);
                yield return null;

                var pad = MapRoute.Flat(Map01Probe.CampfirePad);
                Assert.That(MapRoute.TryGround(pad, out var ground), Is.True);
                var walker = encounter.SpawnResolved(ground);
                Assert.That(walker, Is.Not.Null);
                walker.SetOrder(Order.Stop);
                var movement = walker.GetComponent<CreatureNavigation>();
                var agent = walker.GetComponent<UnityEngine.AI.NavMeshAgent>();
                Assert.That(agent.isOnNavMesh, Is.True);
                agent.isStopped = false;
                Vector3 origin = agent.nextPosition;
                Vector3 waypoint = GroundAt(7);
                Assert.That(movement.SetDestination(waypoint), Is.True);
                yield return WaitUntil(() => agent.hasPath && !agent.pathPending && agent.velocity.x > .1f,
                    "Walk toward the initial waypoint.");

                float startX = walker.transform.position.x;
                for (int i = 0; i < 4; i++)
                {
                    // Change only an unused area bit. Today's ground corridor still permits travel.
                    agent.areaMask ^= 1 << 29;
                    Assert.That(agent.isPathStale && agent.hasPath && !agent.pathPending, Is.True);
                    Vector3 blocked = waypoint + Vector3.right * 100000;
                    Assert.That(movement.SetDestination(blocked), Is.False);
                    Assert.That(Vector3.Distance(agent.destination, waypoint), Is.LessThan(.25f));
                    Assert.That(agent.hasPath && !agent.pathPending && !agent.isStopped, Is.True);
                    waypoint = GroundAt(7 + i);
                    Assert.That(movement.SetDestination(waypoint), Is.True);
                    Assert.That(agent.hasPath && !agent.pathPending && !agent.isStopped, Is.True);
                    yield return null;
                    Assert.That(agent.velocity.x, Is.GreaterThan(.01f));
                }

                Assert.That(walker.transform.position.x, Is.GreaterThan(startX));
                float now = Time.time;
                Vector3 shortenedGoal = GroundAt(6);
                Assert.That(agent.remainingDistance, Is.GreaterThan(agent.stoppingDistance + agent.speed * .1f));
                Assert.That(movement.TryRefreshMovingGroundGoal(shortenedGoal, now, now + .1f), Is.True);
                Assert.That(Vector3.Distance(agent.destination, shortenedGoal), Is.LessThan(.25f));
                Assert.That(agent.hasPath && !agent.pathPending && !agent.isStopped, Is.True);
                waypoint = shortenedGoal;
                float refreshAt = now + agent.remainingDistance / agent.speed + .1f;
                Assert.That(movement.TryRefreshMovingGroundGoal(waypoint, now, refreshAt), Is.False);
                Vector3 nextWaypoint = GroundAt(11);
                Assert.That(movement.TryRefreshMovingGroundGoal(nextWaypoint, now, refreshAt), Is.True);
                Assert.That(movement.TryRefreshMovingGroundGoal(GroundAt(12), now, refreshAt), Is.False);
                Assert.That(Vector3.Distance(agent.destination, nextWaypoint), Is.LessThan(.25f));
                Assert.That(agent.hasPath && !agent.pathPending && !agent.isStopped, Is.True);
                yield return null;
                Assert.That(agent.velocity.x, Is.GreaterThan(.01f));
                yield return WaitUntil(() => walker.transform.position.x > origin.x + 2 && agent.velocity.x > .1f,
                    "The ground walker advances on the old route before the waypoint reverses.", DescribeAgent);
                float beforeTurn = walker.transform.position.x;
                now = Time.time;
                Assert.That(movement.TryRefreshMovingGroundGoal(origin, now, now + .25f), Is.True);
                Assert.That(agent.hasPath && !agent.pathPending && !agent.isStopped, Is.True);
                float furthestOldDirection = beforeTurn;
                yield return WaitUntil(() =>
                {
                    furthestOldDirection = Mathf.Max(furthestOldDirection, walker.transform.position.x);
                    return agent.velocity.x < -.1f;
                }, "The next route turns back toward the new waypoint.");
                Assert.That(furthestOldDirection, Is.LessThan(beforeTurn + agent.radius),
                    "The walker should not carry its old forward momentum into the reversed route.");
                TestContext.WriteLine($"Forward travel after reversal: {furthestOldDirection - beforeTurn:0.###} m; previous waypoint: {nextWaypoint.x - beforeTurn:0.###} m ahead.");
                waypoint = origin;
                yield return WaitUntil(() => !agent.pathPending && agent.velocity.sqrMagnitude < .01f &&
                    (MapRoute.Flat(walker.transform.position) - MapRoute.Flat(waypoint)).sqrMagnitude <=
                    Mathf.Pow(agent.stoppingDistance + .2f, 2), "Stop at the final reachable waypoint.", DescribeAgent);
                walker.SetOrder(Order.Stop);
                Assert.That(agent.hasPath || agent.pathPending, Is.False);

                string DescribeAgent() =>
                    $"Position {walker.transform.position}, waypoint {waypoint}, destination {agent.destination}, " +
                    $"remaining {agent.remainingDistance}, velocity {agent.velocity}, path {agent.pathStatus}, " +
                    $"stopped {agent.isStopped}, speed {agent.speed}.";

                Vector3 GroundAt(float meters)
                {
                    Assert.That(MapRoute.TryGround(pad + Vector2.right * meters, out var point), Is.True);
                    return point;
                }
            }
            finally
            {
                UnitCommand.SelectMap01RosterTest(false);
                UnitCommand.Map01RosterTestDirectoryOverride = null;
                Time.timeScale = 1;
                if (Directory.Exists(folder)) Directory.Delete(folder, true);
            }

            static IEnumerator WaitUntil(Func<bool> ready, string message, Func<string> details = null)
            {
                float deadline = Time.realtimeSinceStartup + 8;
                while (!ready() && Time.realtimeSinceStartup < deadline) yield return null;
                Assert.That(ready(), Is.True, details == null ? message : message + " " + details());
            }
        }

        [UnityTest]
        public IEnumerator RejectedScoutLeapPreservesMap01RadarApproach()
        {
            string folder = Path.Combine(Path.GetTempPath(), "TaskForce-ScoutLeapApproach-" + Guid.NewGuid().ToString("N"));
            UnitCommand.SelectMap01RosterTest(false);
            UnitCommand.Map01RosterTestDirectoryOverride = folder;
            try
            {
                yield return SceneManager.LoadSceneAsync("Map01");
                yield return null;
                ClickRosterTestButton("Toggle Map01 roster test");
                yield return null;
                yield return null;

                var command = UnityEngine.Object.FindFirstObjectByType<UnitCommand>();
                GameObject.Find("Team Name").GetComponent<InputField>().text = "Scout leap approach";
                ClickRosterTestButton("Map01 Test Add scout");
                ClickRosterTestButton("Leader 1");
                ClickRosterTestButton("Start combat");
                yield return null;
                yield return null;

                command = UnityEngine.Object.FindFirstObjectByType<UnitCommand>();
                var scout = command.SquadMembers[0];
                var actor = scout.GetComponent<Combatant>();
                var input = command.GetComponent<RtsInputController>();
                command.GetComponent<UnitSelection>().SelectSingle(scout, false);
                scout.Progression.AwardExperience(3000);
                Assert.That(command.InvestSkill(scout, GrowthSkill.W, 0), Is.EqualTo(InvestmentResult.Applied));
                Assert.That(command.InvestSkill(scout, GrowthSkill.R, 0), Is.EqualTo(InvestmentResult.Applied));
                var pad = Map01Probe.CampfirePad;
                Assert.That(scout.Navigation.TrySpawnPosition(pad + Vector3.back * 8, .6f, out var start), Is.True);
                Assert.That(scout.Navigation.Agent.Warp(start), Is.True);
                double mp = actor.Energy;

                input.PressSkill(GrowthSkill.W, false);
                Assert.That(input.SubmitAimedSkill(new SkillTarget(pad)), Is.EqualTo(SkillResult.Moving));
                var destination = scout.Navigation.Destination;
                int pending = scout.SkillOrders.Pending;
                Assert.That(pending, Is.GreaterThan(0));

                input.PressSkill(GrowthSkill.R, false);
                Assert.That(input.HandleEscape(), Is.True);
                Assert.That(input.AimingSkill, Is.False);
                Assert.That(scout.SkillOrders.Pending, Is.EqualTo(pending));
                input.PressSkill(GrowthSkill.R, false);
                Assert.That(input.SubmitAimedSkill(new SkillTarget(pad + Vector3.up * 18)), Is.EqualTo(SkillResult.InvalidTarget));
                Assert.That(scout.SkillOrders.Pending, Is.EqualTo(pending));
                Assert.That(scout.SkillOrders.Result, Is.EqualTo(SkillResult.Moving));
                Assert.That(scout.Navigation.HasDestination, Is.True);
                Assert.That(scout.Navigation.Destination, Is.EqualTo(destination));
                Assert.That(actor.Energy, Is.EqualTo(mp));
                Assert.That(scout.SkillOrders.Read(ClassSkills.ReconLeap, Time.timeAsDouble).Seconds, Is.Zero);

                input.PressSkill(GrowthSkill.R, false);
                Assert.That(input.SubmitAimedSkill(new SkillTarget(pad)), Is.EqualTo(SkillResult.Applied));
                Assert.That(scout.SkillOrders.Pending, Is.Zero);
                Assert.That(scout.Navigation.HasDestination, Is.False);
                Assert.That(actor.Energy, Is.EqualTo(mp - 40));
                Assert.That(scout.SkillOrders.Read(ClassSkills.ReconRadar, Time.timeAsDouble).Seconds, Is.Zero);
                Assert.That(command.ActiveEncounter.ReconRadarStatus(scout, Time.timeAsDouble).Active, Is.Zero);
            }
            finally
            {
                UnitCommand.SelectMap01RosterTest(false);
                UnitCommand.Map01RosterTestDirectoryOverride = null;
                if (Directory.Exists(folder)) Directory.Delete(folder, true);
            }
        }

        [UnityTest]
        public IEnumerator Map01ScoutLeapAppliesBakedLandingAndSynchronizesFloorAcrossContinue()
        {
            string folder = Path.Combine(Path.GetTempPath(), "TaskForce-Map01ScoutLanding-" + Guid.NewGuid().ToString("N"));
            GameObject deck = null;
            UnityEngine.AI.NavMeshData deckMesh = null;
            UnityEngine.AI.NavMeshDataInstance deckNavigation = default;
            UnitCommand.SelectMap01RosterTest(false);
            UnitCommand.Map01RosterTestDirectoryOverride = folder;
            try
            {
                yield return SceneManager.LoadSceneAsync("Map01");
                yield return null;
                ClickRosterTestButton("Toggle Map01 roster test");
                yield return null;
                yield return null;

                var command = UnityEngine.Object.FindFirstObjectByType<UnitCommand>();
                GameObject.Find("Team Name").GetComponent<InputField>().text = "Scout landing";
                ClickRosterTestButton("Map01 Test Add scout");
                ClickRosterTestButton("Map01 Test Add rifleman");
                ClickRosterTestButton("Leader 2");
                ClickRosterTestButton("Start combat");
                yield return null;
                yield return null;

                var encounter = command.ActiveEncounter;
                Assert.That(encounter.IsProductionSurvival && encounter.IsolatedRoleRoster, Is.True);
                var scout = command.SquadMembers[0];
                var actor = scout.GetComponent<Combatant>();
                var scoutId = scout.UnitId;
                var selection = command.GetComponent<UnitSelection>();
                var input = command.GetComponent<RtsInputController>();
                var start = Map01Probe.CampfirePad;
                Assert.That(Map01Probe.InstallationResumeFixture.WarpForPlacement(scout, start, Vector3.back), Is.True);
                selection.SelectSingle(scout, false);
                scout.Progression.AwardExperience(100000);
                Assert.That(command.InvestSkill(scout, GrowthSkill.R, 0), Is.EqualTo(InvestmentResult.Applied));

                var upper = start + Vector3.right * 10 + Vector3.up * 5;
                var size = new Vector3(12, 1, 12);
                deck = new GameObject("Scout landing test floor") { layer = LayerMask.NameToLayer("Ground") };
                deck.transform.position = upper - Vector3.up * .5f;
                deck.AddComponent<BoxCollider>().size = size;
                JsonUtility.FromJsonOverwrite("{\"floor\":2}", deck.AddComponent<MapFloorSurface>());
                UnityEngine.Object.DontDestroyOnLoad(deck);
                Physics.SyncTransforms();
                var buildSource = new UnityEngine.AI.NavMeshBuildSource
                {
                    shape = UnityEngine.AI.NavMeshBuildSourceShape.Box,
                    size = size,
                    transform = Matrix4x4.Translate(Vector3.up * .25f) * deck.transform.localToWorldMatrix
                };
                var buildSettings = UnityEngine.AI.NavMesh.GetSettingsByID(scout.Navigation.Agent.agentTypeID);
                deckMesh = UnityEngine.AI.NavMeshBuilder.BuildNavMeshData(buildSettings,
                    new System.Collections.Generic.List<UnityEngine.AI.NavMeshBuildSource> { buildSource },
                    new Bounds(Vector3.zero, new Vector3(20, 8, 20)), upper, Quaternion.identity);
                Assert.That(deckMesh, Is.Not.Null);
                deckNavigation = UnityEngine.AI.NavMesh.AddNavMeshData(deckMesh);
                Assert.That(scout.Navigation.TrySpawnPosition(upper, 1, out var bakedPoint), Is.True);
                // Align the test collider to the baked height after NavMesh voxelization.
                upper = bakedPoint - Vector3.up * .24f;
                deck.transform.position = upper - Vector3.up * .5f;
                Physics.SyncTransforms();
                Assert.That(scout.Navigation.TrySpawnPosition(upper, .2f, out _), Is.False);
                Assert.That(scout.Navigation.TrySpawnPosition(upper, .3f, out var landing), Is.True);

                double startingMp = actor.Energy;
                input.PressSkill(GrowthSkill.R, false);
                Assert.That(input.SubmitAimedSkill(new SkillTarget(upper)), Is.EqualTo(SkillResult.Applied));
                Assert.That(scout.transform.position, Is.EqualTo(landing));
                Assert.That(scout.SightFloor, Is.EqualTo(2));
                Assert.That(scout.Navigation.HasDestination, Is.False);
                Assert.That(actor.Energy, Is.EqualTo(startingMp - 40));
                Assert.That(scout.SkillOrders.Read(ClassSkills.ReconLeap, Time.timeAsDouble).Seconds, Is.EqualTo(45).Within(.02));
                Assert.That(scout.Navigation.GeneralJumpReady(Time.timeAsDouble), Is.True);
                yield return new WaitForSecondsRealtime(.15f);
                Assert.That(GameObject.Find("Selected").GetComponent<Text>().text, Is.EqualTo(UiText.Get("SelectionFloor", 1, 2, 2)));

                ClickRosterTestButton("Pause Match");
                ClickRosterTestButton("Save and End Match Session");
                ClickRosterTestButton("Confirm Match Save");
                yield return null;
                yield return null;
                command = UnityEngine.Object.FindFirstObjectByType<UnitCommand>();
                ClickRosterTestButton("Match Save Browser");
                if (GameObject.Find("Open Manual Saves").GetComponent<Button>().interactable)
                    ClickRosterTestButton("Open Manual Saves");
                ClickRosterTestButton("Continue Slot 0");
                yield return null;
                yield return null;

                scout = command.SquadMembers[0];
                actor = scout.GetComponent<Combatant>();
                Assert.That(scout.UnitId, Is.EqualTo(scoutId));
                Assert.That(Vector3.Distance(scout.transform.position, landing), Is.LessThan(.1f));
                Assert.That(scout.SightFloor, Is.EqualTo(2));
                Assert.That(actor.Energy, Is.EqualTo(startingMp - 40).Within(.5));
                double now = Time.timeAsDouble;
                Assert.That(scout.SkillOrders.Read(ClassSkills.ReconLeap, now).Seconds, Is.InRange(44.0, 45.0));
                scout.SkillOrders.AdvanceCooldowns(now + 45.1);
                command.GetComponent<UnitSelection>().SelectSingle(scout, false);
                input = command.GetComponent<RtsInputController>();
                input.PressSkill(GrowthSkill.R, false);
                Assert.That(input.SubmitAimedSkill(new SkillTarget(start)), Is.EqualTo(SkillResult.Applied));
                Assert.That(scout.SightFloor, Is.EqualTo(1));
                Assert.That(scout.Navigation.GeneralJumpReady(Time.timeAsDouble), Is.True);
            }
            finally
            {
                if (deckNavigation.valid) deckNavigation.Remove();
                if (deckMesh != null) UnityEngine.Object.Destroy(deckMesh);
                if (deck != null) UnityEngine.Object.Destroy(deck);
                UnitCommand.SelectMap01RosterTest(false);
                UnitCommand.Map01RosterTestDirectoryOverride = null;
                if (Directory.Exists(folder)) Directory.Delete(folder, true);
            }
        }

        [UnityTest]
        public IEnumerator Map01EngineerDefenseIncludesNeutralSupportAndPreservesStrongerProtection()
        {
            string folder = Path.Combine(Path.GetTempPath(), "TaskForce-Map01EngineerDefense-" + Guid.NewGuid().ToString("N"));
            UnitCommand.SelectMap01RosterTest(false);
            UnitCommand.Map01RosterTestDirectoryOverride = folder;
            try
            {
                yield return SceneManager.LoadSceneAsync("Map01");
                yield return null;
                ClickRosterTestButton("Toggle Map01 roster test");
                yield return null;
                yield return null;

                var command = UnityEngine.Object.FindFirstObjectByType<UnitCommand>();
                GameObject.Find("Team Name").GetComponent<InputField>().text = "Facility defense";
                ClickRosterTestButton("Map01 Test Add engineer");
                ClickRosterTestButton("Map01 Test Add tank-crew");
                ClickRosterTestButton("Map01 Test Add rifleman");
                ClickRosterTestButton("Leader 3");
                ClickRosterTestButton("Start combat");
                yield return null;
                yield return null;

                var encounter = command.ActiveEncounter;
                Assert.That(encounter.IsProductionSurvival && encounter.IsolatedRoleRoster, Is.True);
                var engineer = command.SquadMembers[0];
                var tank = command.SquadMembers[1];
                var selection = command.GetComponent<UnitSelection>();
                var input = command.GetComponent<RtsInputController>();
                var hud = UnityEngine.Object.FindFirstObjectByType<PrototypeHud>();
                Assert.That(Map01Probe.InstallationResumeFixture.WarpForPlacement(tank, Map01Probe.CampfirePad, Vector3.back), Is.True);
                selection.SelectSingle(tank, false);
                tank.Progression.AwardExperience(100000);
                Assert.That(command.InvestSkill(tank, GrowthSkill.Q, 0), Is.EqualTo(InvestmentResult.Applied));
                Assert.That(command.InvestSkill(tank, GrowthSkill.W, 0), Is.EqualTo(InvestmentResult.Applied));
                input.PressSkill(GrowthSkill.W, false);
                Assert.That(input.SkillInputResult, Is.EqualTo(SkillResult.Applied));
                var facility = encounter.TankSupportFor(tank);
                Assert.That(facility, Is.Not.Null);
                Assert.That(facility.DamageReduction, Is.EqualTo(.05));
                var id = facility.EntityId;
                var ownerId = tank.UnitId;

                Assert.That(Map01Probe.InstallationResumeFixture.WarpForPlacement(engineer, facility.transform.position, Vector3.right), Is.True);
                var near = engineer.transform.position;
                selection.SelectSingle(engineer, false);
                engineer.Progression.AwardExperience(100000);
                yield return null;
                Assert.That(hud.ToggleSkillInvestment(), Is.True);
                yield return null;
                ClickRosterTestButton("Invest Training");
                ClickRosterTestButton("Invest Training");
                Assert.That(TrainingLabel(), Does.Contain(UiText.Get("GrowthEngineerConstruction", .2)));
                ClickRosterTestButton("Invest Training");
                Assert.That(TrainingLabel(), Does.Contain(UiText.Get("GrowthEngineerDefense", 60, .15)));
                Assert.That(facility.DamageReduction, Is.EqualTo(.05));
                ClickRosterTestButton("Invest Training");
                Assert.That(engineer.Progression.SkillRank(GrowthSkill.Training), Is.EqualTo(4));
                Assert.That(TrainingLabel(), Does.Contain(UiText.Get("GrowthTrainingPassiveActive", UiText.Get("GrowthEngineerDefense", 60, .15))));
                Assert.That(hud.ToggleSkillInvestment(), Is.True);
                yield return null;
                Assert.That(facility.DamageReduction, Is.EqualTo(.15));
                float outsideDistance = 70;
                Assert.That(MapRoute.TryGround(MapRoute.Flat(near + Vector3.right * outsideDistance), out var outside), Is.True);
                Assert.That(engineer.Navigation.Agent.Warp(outside), Is.True);
                Assert.That(facility.DamageReduction, Is.EqualTo(.05));
                Assert.That(engineer.Navigation.Agent.Warp(near), Is.True);
                double before = facility.Health;
                facility.Damage(100);
                Assert.That(facility.Health, Is.EqualTo(before - 85));
                input.SelectInstallation(facility);
                yield return new WaitForSecondsRealtime(.15f);
                Assert.That(FacilityLabel(), Does.Contain(UiText.Get("InstallationDamageReduction", .15)));

                ClickRosterTestButton("Pause Match");
                ClickRosterTestButton("Save and End Match Session");
                ClickRosterTestButton("Confirm Match Save");
                yield return null;
                yield return null;
                command = UnityEngine.Object.FindFirstObjectByType<UnitCommand>();
                ClickRosterTestButton("Match Save Browser");
                if (GameObject.Find("Open Manual Saves").GetComponent<Button>().interactable)
                    ClickRosterTestButton("Open Manual Saves");
                ClickRosterTestButton("Continue Slot 0");
                yield return null;
                yield return null;

                tank = command.SquadMembers[1];
                encounter = command.ActiveEncounter;
                facility = encounter.TankSupportFor(tank);
                Assert.That(facility.EntityId, Is.EqualTo(id));
                Assert.That(facility.Owner.UnitId, Is.EqualTo(ownerId));
                Assert.That(facility.DamageReduction, Is.EqualTo(.15));
                Assert.That(facility.Health, Is.EqualTo(before - 85));
                command.GetComponent<UnitSelection>().SelectSingle(tank, false);
                for (int rank = 1; rank < 4; rank++)
                    Assert.That(command.InvestSkill(tank, GrowthSkill.Q, rank), Is.EqualTo(InvestmentResult.Applied));
                Assert.That(facility.DamageReduction, Is.EqualTo(.20));
                command.GetComponent<RtsInputController>().SelectInstallation(facility);
                yield return new WaitForSecondsRealtime(.15f);
                Assert.That(FacilityLabel(), Does.Contain(UiText.Get("InstallationDamageReduction", .20)));

                static string TrainingLabel() => GameObject.Find("Growth Training").GetComponent<Text>().text;
                static string FacilityLabel() => GameObject.Find("Installation status").GetComponent<Text>().text;
            }
            finally
            {
                UnitCommand.SelectMap01RosterTest(false);
                UnitCommand.Map01RosterTestDirectoryOverride = null;
                if (Directory.Exists(folder)) Directory.Delete(folder, true);
            }
        }

        [UnityTest]
        public IEnumerator Map01RadioNetworkRestrictsRecipientsToTowerFloorAndValidatesSavedOwners()
        {
            string folder = Path.Combine(Path.GetTempPath(), "TaskForce-Map01RadioFloor-" + Guid.NewGuid().ToString("N"));
            GameObject deck = null;
            UnitCommand.SelectMap01RosterTest(false);
            UnitCommand.Map01RosterTestDirectoryOverride = folder;
            try
            {
                yield return SceneManager.LoadSceneAsync("Map01");
                yield return null;
                ClickRosterTestButton("Toggle Map01 roster test");
                yield return null;
                yield return null;

                var command = UnityEngine.Object.FindFirstObjectByType<UnitCommand>();
                GameObject.Find("Team Name").GetComponent<InputField>().text = "Radio network floor";
                ClickRosterTestButton("Map01 Test Add radio-operator");
                ClickRosterTestButton("Map01 Test Add radio-operator");
                ClickRosterTestButton("Map01 Test Add rifleman");
                ClickRosterTestButton("Leader 3");
                ClickRosterTestButton("Start combat");
                yield return null;
                yield return null;
                var encounter = command.ActiveEncounter;
                Assert.That(encounter.IsProductionSurvival && encounter.IsolatedRoleRoster, Is.True);
                var selection = command.GetComponent<UnitSelection>();
                var input = command.GetComponent<RtsInputController>();
                var first = command.SquadMembers[0];
                var second = command.SquadMembers[1];
                var recipient = command.SquadMembers[2];
                var firstPoint = Map01Probe.CampfirePad;
                Assert.That(MapRoute.TryGround(MapRoute.Flat(firstPoint + Vector3.right * 6), out var secondPoint), Is.True);
                Assert.That(MapRoute.TryGround(MapRoute.Flat(firstPoint + Vector3.right * 3), out var listenerPoint), Is.True);
                yield return Deploy(first, firstPoint, 1);
                yield return Deploy(second, secondPoint, 2);
                Assert.That(Map01Probe.InstallationResumeFixture.WarpForPlacement(recipient, listenerPoint, Vector3.forward), Is.True);
                selection.SelectSingle(recipient, false);
                yield return new WaitForSecondsRealtime(.15f);
                Assert.That(GameObject.Find("ReceivedAuraCooldown"), Is.Not.Null);

                double now = Time.timeAsDouble;
                Assert.That(encounter.CaptureCheckpoint(out var saved, isolatedRoster: true), Is.EqualTo(CheckpointStatus.Ok));
                var shortTower = saved.entities.radioNetworks.Single(network => network.owner == first.UnitId);
                var longTower = saved.entities.radioNetworks.Single(network => network.owner == second.UnitId);
                Assert.That(shortTower.id, Is.Not.EqualTo(longTower.id));
                var originalOwner = shortTower.owner;
                shortTower.owner = longTower.owner;
                Assert.That(encounter.PreviewCheckpoint(saved, out _), Is.EqualTo(CheckpointStatus.Corrupt));
                shortTower.owner = originalOwner;
                shortTower.rank = 2;
                Assert.That(encounter.PreviewCheckpoint(saved, out _), Is.EqualTo(CheckpointStatus.Corrupt));

                ClickRosterTestButton("Pause Match");
                ClickRosterTestButton("Save and End Match Session");
                ClickRosterTestButton("Confirm Match Save");
                yield return null;
                yield return null;
                command = UnityEngine.Object.FindFirstObjectByType<UnitCommand>();
                ClickRosterTestButton("Match Save Browser");
                if (GameObject.Find("Open Manual Saves").GetComponent<Button>().interactable)
                    ClickRosterTestButton("Open Manual Saves");
                ClickRosterTestButton("Continue Slot 0");
                yield return null;
                yield return null;

                encounter = command.ActiveEncounter;
                recipient = command.SquadMembers[2];
                var actor = recipient.GetComponent<Combatant>();
                Assert.That(encounter.CaptureCheckpoint(out var resumed, isolatedRoster: true), Is.EqualTo(CheckpointStatus.Ok));
                var towers = resumed.entities.radioNetworks;
                Assert.That(towers.Select(network => network.id), Is.EquivalentTo(new[] { shortTower.id, longTower.id }));
                var ground = recipient.transform.position;
                var upper = ground + Vector3.up * 5;
                deck = GameObject.CreatePrimitive(PrimitiveType.Cube);
                deck.layer = LayerMask.NameToLayer("Ground");
                deck.transform.position = upper - Vector3.up * .1f;
                deck.transform.localScale = new Vector3(2, .2f, 2);
                JsonUtility.FromJsonOverwrite("{\"floor\":2}", deck.AddComponent<MapFloorSurface>());
                Physics.SyncTransforms();
                Assert.That(encounter.PlacementFloors.FloorAt(ground), Is.EqualTo(towers[0].floor));
                Assert.That(encounter.PlacementFloors.FloorAt(upper), Is.EqualTo(2));
                now = Time.timeAsDouble;
                var active = actor.RadioNetworkEffectAt(now);
                Assert.That(active.Reduction, Is.EqualTo(.1f));
                Assert.That(active.Remaining, Is.EqualTo(towers.Max(network => network.remaining)).Within(.02));
                Assert.That(encounter.RadioNetworkAt(upper, now), Is.EqualTo((0f, 0d)));

                double betweenExpirations = now + towers.Average(network => network.remaining);
                Assert.That(actor.RadioNetworkEffectAt(betweenExpirations).Reduction, Is.EqualTo(.1f));
                Assert.That(ReceivedAuraIcons.ReadMatch(actor, recipient.Navigation, encounter, betweenExpirations)
                    .HasFlag(ReceivedAura.Cooldown), Is.True);
                double afterExpiry = now + towers.Max(network => network.remaining) + .02;
                Assert.That(actor.RadioNetworkEffectAt(afterExpiry).Reduction, Is.Zero);
                Assert.That(ReceivedAuraIcons.ReadMatch(actor, recipient.Navigation, encounter, afterExpiry)
                    .HasFlag(ReceivedAura.Cooldown), Is.False);

                IEnumerator Deploy(SquadUnit owner, Vector3 point, int rank)
                {
                    Assert.That(Map01Probe.InstallationResumeFixture.WarpForPlacement(owner, point, Vector3.back), Is.True);
                    selection.SelectSingle(owner, false);
                    owner.Progression.AwardExperience(100000);
                    for (int learned = 0; learned < rank; learned++)
                        Assert.That(command.InvestSkill(owner, GrowthSkill.W, learned), Is.EqualTo(InvestmentResult.Applied));
                    input.PressSkill(GrowthSkill.W, false);
                    Assert.That(input.SubmitAimedSkill(new SkillTarget(point)), Is.EqualTo(SkillResult.Preparing));
                    double deadline = Time.unscaledTimeAsDouble + 5;
                    while (owner.SkillOrders.Result == SkillResult.Preparing && Time.unscaledTimeAsDouble < deadline)
                        yield return null;
                    Assert.That(owner.SkillOrders.Result, Is.EqualTo(SkillResult.Applied));
                }
            }
            finally
            {
                if (deck != null) UnityEngine.Object.Destroy(deck);
                UnitCommand.SelectMap01RosterTest(false);
                UnitCommand.Map01RosterTestDirectoryOverride = null;
                if (Directory.Exists(folder)) Directory.Delete(folder, true);
            }
        }

        [UnityTest]
        public IEnumerator Map01AutomaticFirstAidCompletesAndYieldsToReservedManualItems()
        {
            string folder = Path.Combine(Path.GetTempPath(), "TaskForce-Map01AutoAid-" + Guid.NewGuid().ToString("N"));
            UnitCommand.SelectMap01RosterTest(false);
            UnitCommand.Map01RosterTestDirectoryOverride = folder;
            try
            {
                yield return SceneManager.LoadSceneAsync("Map01");
                yield return null;
                ClickRosterTestButton("Toggle Map01 roster test");
                yield return null;
                yield return null;

                var command = UnityEngine.Object.FindFirstObjectByType<UnitCommand>();
                GameObject.Find("Team Name").GetComponent<InputField>().text = "Automatic first aid";
                ClickRosterTestButton("Map01 Test Add medic");
                ClickRosterTestButton("Map01 Test Add medic");
                ClickRosterTestButton("Map01 Test Add rifleman");
                ClickRosterTestButton("Map01 Test Add rifleman");
                ClickRosterTestButton("Leader 1");
                ClickRosterTestButton("Start combat");
                yield return null;
                yield return null;

                var encounter = command.ActiveEncounter;
                Assert.That(encounter.IsProductionSurvival && encounter.IsolatedRoleRoster, Is.True);
                Assert.That(Map01Probe.PlaceAutoMedicalPatients(command), Is.True);
                var automaticUnit = command.SquadMembers[0];
                var manualUnit = command.SquadMembers[1];
                var reservedUnit = command.SquadMembers[2];
                var availableUnit = command.SquadMembers[3];
                var automatic = automaticUnit.GetComponent<Combatant>();
                var manual = manualUnit.GetComponent<Combatant>();
                var reserved = reservedUnit.GetComponent<Combatant>();
                var available = availableUnit.GetComponent<Combatant>();
                var selection = command.GetComponent<UnitSelection>();
                var definition = ClassSkills.FirstAid;

                selection.SelectSingle(automaticUnit, false);
                automaticUnit.Progression.AwardExperience(1000);
                Assert.That(command.InvestSkill(automaticUnit, GrowthSkill.Q, 0), Is.EqualTo(InvestmentResult.Applied));
                yield return null;
                ClickRosterTestButton("Unit Details Button");
                ClickRosterTestButton("Auto first aid");
                Assert.That(automaticUnit.AutoMedicalSkills, Is.EqualTo(AutoMedicalSkill.FirstAid));

                reserved.ReceiveDirectHealthDamage(75);
                available.ReceiveDirectHealthDamage(80);
                Assert.That(reserved.TryApplyInjury(Injury.Minor, Time.timeAsDouble), Is.True);
                var item = new ItemInstance(ItemDefinition.ForSupply(command.EncyclopediaEquipment.Supplies.treatment));
                Assert.That(manualUnit.Inventory.TryStore(item), Is.True);
                selection.SelectSingle(manualUnit, false);
                manualUnit.Progression.AwardExperience(1000);
                Assert.That(command.InvestSkill(manualUnit, GrowthSkill.Q, 0), Is.EqualTo(InvestmentResult.Applied));
                Assert.That(command.SelectManualInventorySlot(0), Is.EqualTo(SupplyActionResult.AimItem));
                Assert.That(command.ConfirmManualAid(manualUnit, 0, item, reservedUnit), Is.EqualTo(SupplyActionResult.Treating));
                Assert.That(command.HasReservedManualAid(reservedUnit, infectionCare: true), Is.False);
                Assert.That(command.HasReservedManualAid(reservedUnit, infectionCare: false), Is.True);

                double now = Time.timeAsDouble + 1;
                double automaticMp = automatic.Energy;
                encounter.AdvanceAutoMedicine(now);
                Assert.That(reserved.HasInjury(Injury.Minor), Is.True);
                Assert.That(manualUnit.Inventory.HasManualAidReservation(item), Is.True);
                Assert.That(available.CurrentHealth, Is.EqualTo(available.Maximum));
                Assert.That(automatic.Energy, Is.EqualTo(automaticMp - 60));
                Assert.That(automaticUnit.Navigation.HasDestination, Is.False);
                Assert.That(automaticUnit.SkillOrders.Read(definition, now).Seconds, Is.EqualTo(20));

                Assert.That(command.CancelManualAid(), Is.True);
                Assert.That(command.HasReservedManualAid(reservedUnit, infectionCare: false), Is.False);
                Assert.That(manualUnit.Inventory.At(0).InstanceId, Is.EqualTo(item.InstanceId));
                yield return null;
                double manualMp = manual.Energy;
                Assert.That(manualUnit.SkillOrders.TryApplyAutomaticMedicine(definition,
                    new SkillTarget(default, available), MedicalReserve.Unset, now + 2), Is.False);
                Assert.That(manual.Energy, Is.EqualTo(manualMp));
                Assert.That(manualUnit.SkillOrders.Read(definition, now + 2).Seconds, Is.Zero);
            }
            finally
            {
                UnitCommand.SelectMap01RosterTest(false);
                UnitCommand.Map01RosterTestDirectoryOverride = null;
                if (Directory.Exists(folder)) Directory.Delete(folder, true);
            }
        }

        [UnityTest]
        public IEnumerator Map01DemolitionTrainingConnectsSharedAidAndMissionEndurance()
        {
            string folder = Path.Combine(Path.GetTempPath(), "TaskForce-Map01DemolitionTraining-" + Guid.NewGuid().ToString("N"));
            UnitCommand.SelectMap01RosterTest(false);
            UnitCommand.Map01RosterTestDirectoryOverride = folder;
            try
            {
                yield return SceneManager.LoadSceneAsync("Map01");
                yield return null;
                ClickRosterTestButton("Toggle Map01 roster test");
                yield return null;
                yield return null;

                var command = UnityEngine.Object.FindFirstObjectByType<UnitCommand>();
                GameObject.Find("Team Name").GetComponent<InputField>().text = "Mission endurance";
                ClickRosterTestButton("Map01 Test Add rifleman");
                ClickRosterTestButton("Map01 Test Add demolition-specialist");
                ClickRosterTestButton("Leader 1");
                ClickRosterTestButton("Start combat");
                yield return null;
                yield return null;

                Assert.That(command.ActiveEncounter.IsProductionSurvival && command.ActiveEncounter.IsolatedRoleRoster, Is.True);
                var member = command.SquadMembers[1];
                var id = member.UnitId;
                var actor = member.GetComponent<Combatant>();
                var selection = command.GetComponent<UnitSelection>();
                var input = command.GetComponent<RtsInputController>();
                var hud = UnityEngine.Object.FindFirstObjectByType<PrototypeHud>();
                selection.SelectSingle(member, false);
                member.Progression.AwardExperience(100000);
                yield return null;
                Assert.That(hud.ToggleSkillInvestment(), Is.True);
                yield return null;
                int baseEnergy = actor.MaximumEnergy;
                double baseRecovery = actor.RecoveryRate(GrowthAttribute.Energy);
                var q = command.ActiveDefinition(GrowthSkill.Q);
                Assert.That(q, Is.SameAs(ClassSkills.DemolitionAreaTraining));
                for (int rank = 1; rank <= 4; rank++)
                {
                    ClickRosterTestButton("Invest Q");
                    Assert.That(member.Progression.SkillRank(GrowthSkill.Q), Is.EqualTo(rank));
                    Assert.That(GrowthLabel("Q"), Does.Contain(UiText.Get("GrowthEffectActive", rank * 5)));
                }
                Assert.That(member.SkillOrders.Read(q, Time.timeAsDouble).Status, Is.EqualTo(SkillResult.None));
                Assert.That(command.ActiveDefinition(GrowthSkill.W), Is.SameAs(ClassSkills.DemolitionPlacementW.Value));
                Assert.That(command.ActiveDefinition(GrowthSkill.E), Is.SameAs(ClassSkills.DemolitionPlacementE.Value));
                Assert.That(command.ActiveDefinition(GrowthSkill.R), Is.SameAs(ClassSkills.CreatureLink));

                ClickRosterTestButton("Invest Training");
                Assert.That(member.Progression.SkillRank(GrowthSkill.Training), Is.EqualTo(1));
                Assert.That(GrowthLabel("Training"), Does.Contain(UiText.Get("GrowthDemolitionB2", 60, 45)));
                Assert.That(hud.ToggleSkillInvestment(), Is.True);
                yield return null;
                command.ToggleAuxiliarySkills();
                Assert.That(command.ActiveDefinition(GrowthSkill.Q), Is.SameAs(SkillCatalog.SelfAid));
                actor.ReceiveDirectHealthDamage(40);
                double depletedHealth = actor.CurrentHealth;
                double energyBeforeAid = actor.Energy;
                input.PressSkill(GrowthSkill.Q, false);
                Assert.That(input.SkillInputResult, Is.EqualTo(SkillResult.Applied));
                Assert.That(actor.CurrentHealth, Is.EqualTo(depletedHealth + 25).Within(.001));
                Assert.That(actor.Energy, Is.EqualTo(energyBeforeAid - 20).Within(.001));
                command.ToggleAuxiliarySkills();

                Assert.That(hud.ToggleSkillInvestment(), Is.True);
                yield return null;
                ClickRosterTestButton("Invest Training");
                Assert.That(member.Progression.SkillRank(GrowthSkill.Training), Is.EqualTo(2));
                Assert.That(GrowthLabel("Training"), Does.Contain(UiText.Get("GrowthDemolitionB3", 500)));
                ClickRosterTestButton("Invest Training");
                Assert.That(member.Progression.SkillRank(GrowthSkill.Training), Is.EqualTo(3));
                Assert.That(GrowthLabel("Training"), Does.Contain(UiText.Get("GrowthDemolitionB4", 50, .5)));
                Assert.That(actor.MaximumEnergy, Is.EqualTo(baseEnergy));
                Assert.That(actor.RecoveryRate(GrowthAttribute.Energy), Is.EqualTo(baseRecovery));
                double beforeInvestment = actor.Energy;
                ClickRosterTestButton("Invest Training");
                Assert.That(member.Progression.SkillRank(GrowthSkill.Training), Is.EqualTo(4));
                Assert.That(actor.MaximumEnergy, Is.EqualTo(baseEnergy + 50));
                Assert.That(actor.Energy, Is.EqualTo(beforeInvestment).Within(.001));
                Assert.That(actor.RecoveryRate(GrowthAttribute.Energy), Is.EqualTo(baseRecovery + .5).Within(.001));
                Assert.That(GrowthLabel("Training"), Does.Contain(UiText.Get("GrowthTrainingPassiveActive",
                    UiText.Get("GrowthDemolitionB4", 50, .5))));
                double depletedEnergy = actor.Energy;
                actor.Recover(2);
                Assert.That(actor.Energy, Is.EqualTo(depletedEnergy + (baseRecovery + .5) * 2).Within(.001));
                actor.ReceiveInstallationEnergy(1000);
                Assert.That(actor.Energy, Is.EqualTo(baseEnergy + 50));
                Assert.That(actor.TrySpendEnergy(25), Is.True);
                double savedEnergy = actor.Energy;
                Assert.That(hud.ToggleSkillInvestment(), Is.True);
                yield return null;

                ClickRosterTestButton("Pause Match");
                ClickRosterTestButton("Save and End Match Session");
                ClickRosterTestButton("Confirm Match Save");
                yield return null;
                yield return null;
                command = UnityEngine.Object.FindFirstObjectByType<UnitCommand>();
                ClickRosterTestButton("Match Save Browser");
                if (GameObject.Find("Open Manual Saves").GetComponent<Button>().interactable)
                    ClickRosterTestButton("Open Manual Saves");
                ClickRosterTestButton("Continue Slot 0");
                yield return null;
                yield return null;

                member = command.SquadMembers[1];
                actor = member.GetComponent<Combatant>();
                Assert.That(member.UnitId, Is.EqualTo(id));
                Assert.That(member.Progression.SkillRank(GrowthSkill.Training), Is.EqualTo(4));
                Assert.That(member.Progression.SkillRank(GrowthSkill.Q), Is.EqualTo(4));
                Assert.That(actor.MaximumEnergy, Is.EqualTo(baseEnergy + 50));
                Assert.That(actor.Energy, Is.EqualTo(savedEnergy).Within(.5));
                Assert.That(actor.RecoveryRate(GrowthAttribute.Energy), Is.EqualTo(baseRecovery + .5).Within(.001));
                command.GetComponent<UnitSelection>().SelectSingle(member, false);
                yield return null;
                Assert.That(UnityEngine.Object.FindFirstObjectByType<PrototypeHud>().ToggleSkillInvestment(), Is.True);
                Assert.That(GrowthLabel("Training"), Does.Contain(UiText.Get("GrowthTrainingPassiveActive",
                    UiText.Get("GrowthDemolitionB4", 50, .5))));

                static string GrowthLabel(string slot) => GameObject.Find("Growth " + slot).GetComponent<Text>().text;
            }
            finally
            {
                UnitCommand.SelectMap01RosterTest(false);
                UnitCommand.Map01RosterTestDirectoryOverride = null;
                if (Directory.Exists(folder)) Directory.Delete(folder, true);
            }
        }

        [UnityTest]
        public IEnumerator Map01TankSpecializationUsesSummonerRanksAndResumesFacilityHud()
        {
            string folder = Path.Combine(Path.GetTempPath(), "TaskForce-Map01TankSpecialization-" + Guid.NewGuid().ToString("N"));
            UnitCommand.SelectMap01RosterTest(false);
            UnitCommand.Map01RosterTestDirectoryOverride = folder;
            try
            {
                yield return SceneManager.LoadSceneAsync("Map01");
                yield return null;
                ClickRosterTestButton("Toggle Map01 roster test");
                yield return null;
                yield return null;

                var command = UnityEngine.Object.FindFirstObjectByType<UnitCommand>();
                GameObject.Find("Team Name").GetComponent<InputField>().text = "Support specialization";
                ClickRosterTestButton("Map01 Test Add tank-crew");
                ClickRosterTestButton("Map01 Test Add tank-crew");
                ClickRosterTestButton("Leader 1");
                ClickRosterTestButton("Start combat");
                yield return null;
                yield return null;

                var encounter = command.ActiveEncounter;
                Assert.That(encounter.IsProductionSurvival && encounter.IsolatedRoleRoster, Is.True);
                var owner = command.SquadMembers[0];
                var rider = command.SquadMembers[1];
                var input = command.GetComponent<RtsInputController>();
                var selection = command.GetComponent<UnitSelection>();
                selection.SelectSingle(rider, false);
                rider.Progression.AwardExperience(100000);
                Assert.That(command.ActiveDefinition(GrowthSkill.R), Is.SameAs(ClassSkills.TankSpecialization));
                Assert.That(command.InvestSkill(rider, GrowthSkill.R, 0), Is.EqualTo(InvestmentResult.Applied));
                Assert.That(command.InvestSkill(rider, GrowthSkill.R, 1), Is.EqualTo(InvestmentResult.Applied));

                Assert.That(Map01Probe.InstallationResumeFixture.WarpForPlacement(owner, Map01Probe.CampfirePad, Vector3.back), Is.True);
                selection.SelectSingle(owner, false);
                owner.Progression.AwardExperience(100000);
                Assert.That(command.InvestSkill(owner, GrowthSkill.W, 0), Is.EqualTo(InvestmentResult.Applied));
                input.PressSkill(GrowthSkill.W, false);
                Assert.That(input.SkillInputResult, Is.EqualTo(SkillResult.Applied));
                var support = encounter.TankSupportFor(owner);
                Assert.That(support, Is.Not.Null);
                var supportId = support.EntityId;
                var ownerId = owner.UnitId;
                var riderId = rider.UnitId;

                Assert.That(Map01Probe.InstallationResumeFixture.WarpForPlacement(rider, support.transform.position, Vector3.left), Is.True);
                selection.SelectSingle(rider, false);
                input.SelectInstallation(support);
                yield return new WaitForSecondsRealtime(.15f);
                ClickRosterTestButton("Operate installation");
                Assert.That(support.TankSpecializationRank, Is.Zero);
                Assert.That(support.TankWalkingSpeed, Is.EqualTo(3f));
                Assert.That(Details().Contains(UiText.Get("TankSpecializationApplied")), Is.False);

                selection.SelectSingle(owner, false);
                Assert.That(command.InvestSkill(owner, GrowthSkill.R, 0), Is.EqualTo(InvestmentResult.Applied));
                yield return new WaitForSecondsRealtime(.15f);
                Assert.That(Details(), Does.Contain(UiText.Get("TankSpecializationApplied")));
                Assert.That(Details(), Does.Not.Contain(UiText.Get("TankSpecializationMetadata")));
                selection.SelectSingle(rider, false);
                var start = rider.transform.position;
                Assert.That(MapRoute.TryGround(MapRoute.Flat(start + Vector3.right * 8), out var destination), Is.True);
                Assert.That(command.MoveSelected(destination).MovedCount, Is.EqualTo(1));
                Assert.That(rider.Navigation.Agent.speed, Is.EqualTo(3.15f).Within(.001));
                double until = Time.unscaledTimeAsDouble + 5;
                while (Vector3.Distance(rider.transform.position, start) < .5f && Time.unscaledTimeAsDouble < until)
                    yield return null;
                Assert.That(Vector3.Distance(support.transform.position, start), Is.GreaterThanOrEqualTo(.5f));

                selection.SelectSingle(owner, false);
                for (int rank = 1; rank < 4; rank++)
                    Assert.That(command.InvestSkill(owner, GrowthSkill.R, rank), Is.EqualTo(InvestmentResult.Applied));
                Assert.That(command.InvestSkill(owner, GrowthSkill.Q, 0), Is.EqualTo(InvestmentResult.Applied));
                Assert.That(support.DamageReduction, Is.EqualTo(.05));
                Assert.That(support.TankWalkingSpeed, Is.EqualTo(3.15f).Within(.001));
                Assert.That(command.ActiveDefinition(GrowthSkill.R).Passive, Is.True);
                yield return new WaitForSecondsRealtime(.15f);
                AssertDetails();

                ClickRosterTestButton("Pause Match");
                ClickRosterTestButton("Save and End Match Session");
                ClickRosterTestButton("Confirm Match Save");
                yield return null;
                yield return null;
                command = UnityEngine.Object.FindFirstObjectByType<UnitCommand>();
                ClickRosterTestButton("Match Save Browser");
                if (GameObject.Find("Open Manual Saves").GetComponent<Button>().interactable)
                    ClickRosterTestButton("Open Manual Saves");
                ClickRosterTestButton("Continue Slot 0");
                yield return null;
                yield return null;

                owner = command.SquadMembers[0];
                rider = command.SquadMembers[1];
                support = command.ActiveEncounter.TankSupportFor(owner);
                Assert.That(support.EntityId, Is.EqualTo(supportId));
                Assert.That(support.Owner.UnitId, Is.EqualTo(ownerId));
                Assert.That(support.Occupant.InstallationOwner.UnitId, Is.EqualTo(riderId));
                Assert.That(rider.Progression.SkillRank(GrowthSkill.R), Is.EqualTo(2));
                Assert.That(support.TankSpecializationRank, Is.EqualTo(4));
                Assert.That(rider.Navigation.Agent.speed, Is.EqualTo(3.15f).Within(.001));
                Assert.That(support.DamageReduction, Is.EqualTo(.05));
                command.GetComponent<RtsInputController>().SelectInstallation(support);
                yield return new WaitForSecondsRealtime(.15f);
                AssertDetails();

                static string Details() => GameObject.Find("Tank specialization status").GetComponent<Text>().text;

                static void AssertDetails()
                {
                    var rows = Details().Split('\n');
                    Assert.That(rows, Has.Length.EqualTo(4));
                    Assert.That(rows[0], Does.Contain(UiText.Get("TankSpecializationApplied")));
                    Assert.That(rows[1], Does.Contain("+20%").And.Contain(UiText.Get("TankSpecializationMetadata")));
                    Assert.That(rows[2], Does.Contain("+20%").And.Contain(UiText.Get("TankSpecializationMetadata")));
                    Assert.That(rows[3], Does.Contain(UiText.Get("TankSpecializationUnlinked")));
                }
            }
            finally
            {
                UnitCommand.SelectMap01RosterTest(false);
                UnitCommand.Map01RosterTestDirectoryOverride = null;
                if (Directory.Exists(folder)) Directory.Delete(folder, true);
            }
        }

        [UnityTest]
        public IEnumerator Map01OccupiedTankUsesOrdinaryMoveAndResumesDestination()
        {
            string folder = Path.Combine(Path.GetTempPath(), "TaskForce-Map01TankWalk-" + Guid.NewGuid().ToString("N"));
            UnitCommand.SelectMap01RosterTest(false);
            UnitCommand.Map01RosterTestDirectoryOverride = folder;
            try
            {
                yield return SceneManager.LoadSceneAsync("Map01");
                yield return null;
                ClickRosterTestButton("Toggle Map01 roster test");
                yield return null;
                yield return null;

                var command = UnityEngine.Object.FindFirstObjectByType<UnitCommand>();
                GameObject.Find("Team Name").GetComponent<InputField>().text = "Support movement";
                ClickRosterTestButton("Map01 Test Add tank-crew");
                ClickRosterTestButton("Map01 Test Add tank-crew");
                ClickRosterTestButton("Leader 1");
                ClickRosterTestButton("Start combat");
                yield return null;
                yield return null;

                var encounter = command.ActiveEncounter;
                Assert.That(encounter.IsProductionSurvival && encounter.IsolatedRoleRoster, Is.True);
                var owner = command.SquadMembers[0];
                var rider = command.SquadMembers[1];
                var selection = command.GetComponent<UnitSelection>();
                var input = command.GetComponent<RtsInputController>();
                Assert.That(Map01Probe.InstallationResumeFixture.WarpForPlacement(owner, Map01Probe.CampfirePad, Vector3.back), Is.True);
                selection.SelectSingle(owner, false);
                owner.Progression.AwardExperience(3000);
                Assert.That(command.InvestSkill(owner, GrowthSkill.W, 0), Is.EqualTo(InvestmentResult.Applied));
                input.PressSkill(GrowthSkill.W, false);
                Assert.That(input.SkillInputResult, Is.EqualTo(SkillResult.Applied));
                var support = encounter.TankSupportFor(owner);
                Assert.That(support, Is.Not.Null);
                var id = support.EntityId;
                var riderId = rider.UnitId;
                var ownerId = owner.UnitId;
                Vector3 initial = support.transform.position;
                Assert.That(Map01Probe.InstallationResumeFixture.WarpForPlacement(rider, initial, Vector3.left), Is.True);
                selection.SelectSingle(rider, false);
                Assert.That(command.MoveSelected(Ground(initial + Vector3.right * 8)).MovedCount, Is.EqualTo(1));
                yield return null;
                Assert.That(support.transform.position, Is.EqualTo(initial));
                rider.GetComponent<Combatant>().SetOrder(Order.Stop);
                Assert.That(Map01Probe.InstallationResumeFixture.WarpForPlacement(rider, initial, Vector3.left), Is.True);

                input.SelectInstallation(support);
                yield return new WaitForSecondsRealtime(.15f);
                ClickRosterTestButton("Operate installation");
                var start = rider.transform.position;
                var destination = Ground(start + Vector3.right * 10);
                var followUp = Ground(start + Vector3.right * 15);
                Assert.That(GameObject.Find("Installation status").GetComponent<Text>().text,
                    Does.Contain(UiText.Get("TankSeatWalkSpeed", 3f)));
                Assert.That(command.MoveSelected(destination).MovedCount, Is.EqualTo(1));
                Assert.That(command.QueueSelectedMove(followUp).MovedCount, Is.EqualTo(1));
                Assert.That(command.MoveSelected(destination + Vector3.up * 50).MovedCount, Is.Zero);
                Assert.That(rider.Navigation.Destination.x, Is.EqualTo(destination.x).Within(.3));
                Assert.That(rider.Navigation.Agent.speed, Is.EqualTo(3f));
                Assert.That(rider.Navigation.AutomaticPickupTravel, Is.False);
                yield return WaitForTravel(rider, start);
                Assert.That(support.transform.position, Is.EqualTo(rider.transform.position));
                Assert.That(support.Owner.UnitId, Is.EqualTo(ownerId));

                Assert.That(encounter.CaptureCheckpoint(out var snapshot, isolatedRoster: true), Is.EqualTo(CheckpointStatus.Ok));
                var savedSupport = snapshot.entities.installations.Single(site => site.id == id.ToString("N"));
                var savedRider = snapshot.squad.members.Single(unit => unit.unitId == riderId);
                Assert.That(savedSupport.tankWalkingPosition, Is.True);
                Assert.That(savedSupport.position, Is.EqualTo(savedRider.position));
                Assert.That(savedRider.hasDestination, Is.True);
                Assert.That(savedRider.DeferredOrders.Single().kind, Is.EqualTo("move"));
                Assert.That(encounter.PreviewCheckpoint(snapshot, out _), Is.EqualTo(CheckpointStatus.Ok));

                ClickRosterTestButton("Pause Match");
                ClickRosterTestButton("Save and End Match Session");
                ClickRosterTestButton("Confirm Match Save");
                yield return null;
                yield return null;
                command = UnityEngine.Object.FindFirstObjectByType<UnitCommand>();
                ClickRosterTestButton("Match Save Browser");
                if (GameObject.Find("Open Manual Saves").GetComponent<Button>().interactable)
                    ClickRosterTestButton("Open Manual Saves");
                ClickRosterTestButton("Continue Slot 0");
                yield return null;
                yield return null;

                encounter = command.ActiveEncounter;
                owner = command.SquadMembers[0];
                rider = command.SquadMembers[1];
                input = command.GetComponent<RtsInputController>();
                selection = command.GetComponent<UnitSelection>();
                support = encounter.TankSupportFor(owner);
                Assert.That(support.EntityId, Is.EqualTo(id));
                Assert.That(support.Owner.UnitId, Is.EqualTo(ownerId));
                Assert.That(support.Occupant.InstallationOwner.UnitId, Is.EqualTo(riderId));
                Assert.That(rider.Navigation.Destination.x, Is.EqualTo(destination.x).Within(.3));
                Assert.That(rider.SkillOrders.Pending, Is.EqualTo(1));
                Assert.That(rider.Navigation.Agent.speed, Is.EqualTo(3f));
                yield return WaitForTravel(rider, rider.transform.position);
                Assert.That(support.transform.position, Is.EqualTo(rider.transform.position));

                input.SelectInstallation(support);
                selection.SelectSingle(rider, false);
                yield return new WaitForSecondsRealtime(.15f);
                ClickRosterTestButton("Operate installation");
                Assert.That(support.Occupant, Is.Null);
                Assert.That(rider.Navigation.HasDestination, Is.False);
                Assert.That(rider.SkillOrders.Pending, Is.Zero);
                var parked = support.transform.position;
                Assert.That(command.MoveSelected(followUp).MovedCount, Is.EqualTo(1));
                yield return WaitForTravel(rider, parked);
                Assert.That(support.transform.position, Is.EqualTo(parked));

                rider.GetComponent<Combatant>().SetOrder(Order.Stop);
                Assert.That(rider.Navigation.Agent.Warp(parked), Is.True);
                ClickRosterTestButton("Operate installation");
                Assert.That(command.MoveSelected(followUp).MovedCount, Is.EqualTo(1));
                yield return WaitForTravel(rider, parked);
                support.Damage(support.MaximumHealth * 2);
                Assert.That(rider.Navigation.HasDestination, Is.False);
                Assert.That(rider.Navigation.TankSeat, Is.Null);

                static IEnumerator WaitForTravel(SquadUnit unit, Vector3 origin)
                {
                    double until = Time.unscaledTimeAsDouble + 5;
                    while ((unit.transform.position - origin).sqrMagnitude < .25f && Time.unscaledTimeAsDouble < until)
                        yield return null;
                    Assert.That(Vector3.Distance(unit.transform.position, origin), Is.GreaterThanOrEqualTo(.5f));
                    yield return null;
                }

                static Vector3 Ground(Vector3 sample)
                {
                    Assert.That(MapRoute.TryGround(MapRoute.Flat(sample), out var point), Is.True);
                    return point;
                }
            }
            finally
            {
                UnitCommand.SelectMap01RosterTest(false);
                UnitCommand.Map01RosterTestDirectoryOverride = null;
                if (Directory.Exists(folder)) Directory.Delete(folder, true);
            }
        }

        [UnityTest]
        public IEnumerator Map01TankSeatPreservesOwnerOccupantAndPersonalEvacuation()
        {
            string folder = Path.Combine(Path.GetTempPath(), "TaskForce-Map01TankSeat-" + Guid.NewGuid().ToString("N"));
            UnitCommand.SelectMap01RosterTest(false);
            UnitCommand.Map01RosterTestDirectoryOverride = folder;
            try
            {
                yield return SceneManager.LoadSceneAsync("Map01");
                yield return null;
                ClickRosterTestButton("Toggle Map01 roster test");
                yield return null;
                yield return null;

                var command = UnityEngine.Object.FindFirstObjectByType<UnitCommand>();
                GameObject.Find("Team Name").GetComponent<InputField>().text = "Support seat";
                ClickRosterTestButton("Map01 Test Add tank-crew");
                ClickRosterTestButton("Map01 Test Add tank-crew");
                ClickRosterTestButton("Map01 Test Add rifleman");
                ClickRosterTestButton("Leader 1");
                ClickRosterTestButton("Start combat");
                yield return null;
                yield return null;

                var encounter = command.ActiveEncounter;
                Assert.That(encounter.IsProductionSurvival && encounter.IsolatedRoleRoster, Is.True);
                var owner = command.SquadMembers[0];
                var rider = command.SquadMembers[1];
                var rifle = command.SquadMembers[2];
                var riderActor = rider.GetComponent<Combatant>();
                var selection = command.GetComponent<UnitSelection>();
                var input = command.GetComponent<RtsInputController>();

                Assert.That(Map01Probe.InstallationResumeFixture.WarpForPlacement(owner, Map01Probe.CampfirePad, Vector3.back), Is.True);
                selection.SelectSingle(owner, false);
                owner.Progression.AwardExperience(100000);
                Assert.That(command.InvestSkill(owner, GrowthSkill.Q, 0), Is.EqualTo(InvestmentResult.Applied));
                Assert.That(command.InvestSkill(owner, GrowthSkill.W, 0), Is.EqualTo(InvestmentResult.Applied));
                input.PressSkill(GrowthSkill.W, false);
                Assert.That(input.SkillInputResult, Is.EqualTo(SkillResult.Applied));
                var support = encounter.TankSupportFor(owner);
                Assert.That(support, Is.Not.Null);
                var supportId = support.EntityId;
                var riderId = rider.UnitId;
                var ownerId = owner.UnitId;
                var armorId = rider.Inventory.At(UnitInventory.ArmorSlot).InstanceId;
                var supportPosition = support.transform.position;
                double protection = support.DamageReduction;
                Assert.That(protection, Is.GreaterThan(0));

                input.SelectInstallation(support);
                Assert.That(Map01Probe.InstallationResumeFixture.WarpForPlacement(rifle, supportPosition, Vector3.right), Is.True);
                yield return SelectAndRefresh(rifle);
                Assert.That(SeatButton().interactable, Is.False);
                Assert.That(support.Occupant, Is.Null);

                Assert.That(Map01Probe.InstallationResumeFixture.WarpForPlacement(rider, supportPosition, Vector3.left), Is.True);
                yield return SelectAndRefresh(rider);
                Assert.That(SeatButton().interactable, Is.True);
                ClickRosterTestButton("Operate installation");
                Assert.That(support.Occupant, Is.SameAs(riderActor));
                Assert.That(rider.Navigation.OccupiedStation, Is.SameAs(support));
                Assert.That(rider.Navigation.HasDestination, Is.False);
                Assert.That(support.Owner, Is.SameAs(owner));
                Assert.That(support.DamageReduction, Is.EqualTo(protection));
                Assert.That(support.transform.position, Is.EqualTo(rider.transform.position));
                Assert.That(GameObject.Find("Installation status").GetComponent<Text>().text,
                    Does.Contain(UiText.Get("TankSeatOccupant", SurvivalSettlementText.MemberName(
                        rider.DeploymentMember.RoleId, rider.DeploymentMember.RoleLabel, rider.DeploymentMember.Name))));
                yield return SelectAndRefresh(owner);
                Assert.That(SeatButton().interactable, Is.False);
                yield return SelectAndRefresh(rider);
                ClickRosterTestButton("Operate installation");
                Assert.That(support.Occupant, Is.Null);
                Assert.That(rider.Navigation.OccupiedStation, Is.Null);
                Assert.That(rider.UnitId, Is.EqualTo(riderId));
                Assert.That(rider.Inventory.At(UnitInventory.ArmorSlot).InstanceId, Is.EqualTo(armorId));
                ClickRosterTestButton("Operate installation");

                Assert.That(encounter.CaptureCheckpoint(out var checkpoint, isolatedRoster: true), Is.EqualTo(CheckpointStatus.Ok));
                var seated = checkpoint.entities.installations.Single(site => site.id == supportId.ToString("N"));
                Assert.That(seated.occupant, Is.EqualTo(riderId));
                seated.occupant = rifle.UnitId;
                Assert.That(encounter.PreviewCheckpoint(checkpoint, out _), Is.EqualTo(CheckpointStatus.Corrupt));

                ClickRosterTestButton("Pause Match");
                ClickRosterTestButton("Save and End Match Session");
                ClickRosterTestButton("Confirm Match Save");
                yield return null;
                yield return null;
                command = UnityEngine.Object.FindFirstObjectByType<UnitCommand>();
                ClickRosterTestButton("Match Save Browser");
                if (GameObject.Find("Open Manual Saves").GetComponent<Button>().interactable)
                    ClickRosterTestButton("Open Manual Saves");
                ClickRosterTestButton("Continue Slot 0");
                yield return null;
                yield return null;

                encounter = command.ActiveEncounter;
                owner = command.SquadMembers[0];
                rider = command.SquadMembers[1];
                riderActor = rider.GetComponent<Combatant>();
                selection = command.GetComponent<UnitSelection>();
                support = encounter.TankSupportFor(owner);
                Assert.That(support.EntityId, Is.EqualTo(supportId));
                Assert.That(support.Owner.UnitId, Is.EqualTo(ownerId));
                Assert.That(support.Occupant, Is.SameAs(riderActor));
                Assert.That(rider.Navigation.OccupiedStation, Is.SameAs(support));
                Assert.That(rider.UnitId, Is.EqualTo(riderId));
                Assert.That(rider.Inventory.At(UnitInventory.ArmorSlot).InstanceId, Is.EqualTo(armorId));
                Assert.That(support.DamageReduction, Is.EqualTo(protection));

                encounter.Evacuation.Advance(3000 - encounter.StatisticsTime);
                selection.SelectSingle(rider, false);
                Assert.That(command.BoardSelectedRescue(false), Is.EqualTo(SkillResult.Blocked));
                Assert.That(rider.SkillOrders.Pending, Is.Zero);
                Assert.That(rider.HasExtracted, Is.False);

                double hp = riderActor.CurrentHealth, mp = riderActor.Energy;
                support.Damage(support.MaximumHealth * 2);
                Assert.That(support.Active, Is.False);
                Assert.That(support.Occupant, Is.Null);
                Assert.That(rider.Navigation.OccupiedStation, Is.Null);
                Assert.That(riderActor.CurrentHealth, Is.EqualTo(hp));
                Assert.That(riderActor.Energy, Is.EqualTo(mp));
                Assert.That(rider.Inventory.At(UnitInventory.ArmorSlot).InstanceId, Is.EqualTo(armorId));
                Assert.That(encounter.TankSupportFor(owner), Is.Null);
                Assert.That(owner.SkillOrders.Read(ClassSkills.TankSupportSummon, Time.timeAsDouble).Seconds,
                    Is.EqualTo(ClassSkills.TankSupportRules.CooldownAtTrainingRank(GrowthSkill.W, 0)).Within(.05));
                Assert.That(rider.Navigation.Agent.Warp(encounter.Evacuation.VisibleSite.Value), Is.True);
                Assert.That(command.BoardSelectedRescue(false), Is.EqualTo(SkillResult.Applied));
                Assert.That(rider.HasExtracted, Is.True);
                Assert.That(command.SquadMembers.Count, Is.EqualTo(3));
                Assert.That(command.SquadMembers.Count(unit => unit.HasExtracted), Is.EqualTo(1));

                IEnumerator SelectAndRefresh(SquadUnit unit)
                {
                    selection.SelectSingle(unit, false);
                    yield return new WaitForSecondsRealtime(.15f);
                }

                Button SeatButton() => GameObject.Find("Operate installation").GetComponent<Button>();
            }
            finally
            {
                UnitCommand.SelectMap01RosterTest(false);
                UnitCommand.Map01RosterTestDirectoryOverride = null;
                if (Directory.Exists(folder)) Directory.Delete(folder, true);
            }
        }

        [UnityTest]
        public IEnumerator Map01MixedRosterBindsGeneralRecoveryToTankSupportAndLight()
        {
            string folder = Path.Combine(Path.GetTempPath(), "TaskForce-Map01SupportRecovery-" + Guid.NewGuid().ToString("N"));
            float scale = Time.timeScale;
            UnitCommand.SelectMap01RosterTest(false);
            UnitCommand.Map01RosterTestDirectoryOverride = folder;
            try
            {
                yield return SceneManager.LoadSceneAsync("Map01");
                yield return null;
                ClickRosterTestButton("Toggle Map01 roster test");
                yield return null;
                yield return null;
                var command = UnityEngine.Object.FindFirstObjectByType<UnitCommand>();
                GameObject.Find("Team Name").GetComponent<InputField>().text = "Support recovery";
                ClickRosterTestButton("Map01 Test Add engineer");
                ClickRosterTestButton("Map01 Test Add tank-crew");
                ClickRosterTestButton("Leader 1");
                ClickRosterTestButton("Start combat");
                yield return null;
                yield return null;

                var encounter = command.ActiveEncounter;
                Assert.That(encounter.IsProductionSurvival && encounter.IsolatedRoleRoster, Is.True);
                var engineer = command.SquadMembers[0];
                var tankCrew = command.SquadMembers[1];
                var actor = engineer.GetComponent<Combatant>();
                var selection = command.GetComponent<UnitSelection>();
                var input = command.GetComponent<RtsInputController>();
                var pad = Map01Probe.CampfirePad;
                Assert.That(Map01Probe.InstallationResumeFixture.WarpForPlacement(tankCrew, pad, Vector3.back), Is.True);
                selection.SelectSingle(tankCrew, false);
                tankCrew.Progression.AwardExperience(3000);
                Assert.That(command.InvestSkill(tankCrew, GrowthSkill.W, 0), Is.EqualTo(InvestmentResult.Applied));
                input.PressSkill(GrowthSkill.W, false);
                Assert.That(input.SkillInputResult, Is.EqualTo(SkillResult.Applied));
                var support = encounter.TankSupportFor(tankCrew);
                Assert.That(support, Is.Not.Null);
                var supportId = support.EntityId;
                typeof(InstalledStructure).GetField("health", BindingFlags.Instance | BindingFlags.NonPublic)
                    .SetValue(support, support.MaximumHealth * .4);

                Assert.That(MapRoute.TryGround(MapRoute.Flat(support.transform.position) + Vector2.right * 5, out var lightPoint), Is.True);
                Assert.That(Map01Probe.InstallationResumeFixture.WarpForPlacement(engineer, lightPoint, Vector3.back), Is.True);
                var definition = InventoryCatalog.FindPickup("placed-light");
                var item = new ItemInstance(definition)
                {
                    InstallationHealth = definition.Magnitude * .65,
                    InstallationMaximum = definition.Magnitude
                };
                Assert.That(engineer.Inventory.TryStore(item), Is.True);
                double now = Time.timeAsDouble;
                Assert.That(encounter.BeginItemInstallation(actor, 0, item, lightPoint, 0, now), Is.True);
                encounter.AdvanceInstallations(now + definition.Duration, .01f);
                var light = encounter.Installations.Single(site => site.Kind == InstallationKind.Light);
                var lightId = light.EntityId;
                selection.SelectSingle(engineer, false);
                engineer.Progression.AwardExperience(100000);
                Assert.That(command.InvestSkill(engineer, GrowthSkill.Training, 0), Is.EqualTo(InvestmentResult.Applied));
                Assert.That(command.InvestSkill(engineer, GrowthSkill.Training, 1), Is.EqualTo(InvestmentResult.Applied));
                Assert.That(command.InvestSkill(engineer, GrowthSkill.R, 0), Is.EqualTo(InvestmentResult.Applied));
                var companion = encounter.RegisterRepairCompanion(engineer, engineer.transform.position, RepairCompanion.MaximumEnergy);
                Assert.That(companion, Is.Not.Null);
                command.ToggleAuxiliarySkills();
                var repair = command.ActiveDefinition(GrowthSkill.W);
                Assert.That(repair, Is.SameAs(ClassSkills.InstallationRepair));
                Assert.That(command.UseSkill(engineer, repair, new SkillTarget(lightPoint, structure: light), false),
                    Is.EqualTo(SkillResult.Applied));
                engineer.AutoMedicalReserve = MedicalReserve.Quarter;
                encounter.SetAutomaticFacilityRepair(engineer, true);
                encounter.AdvanceAutomaticFacilityRepair(Time.timeAsDouble + 1);
                Assert.That(encounter.CaptureCheckpoint(out var manual, isolatedRoster: true), Is.EqualTo(CheckpointStatus.Ok));
                Assert.That(manual.installationOrders.Single().reference, Is.EqualTo(lightId.ToString("N")));
                Assert.That(manual.installationOrders.Single().automaticRepair, Is.False);
                Assert.That(input.HandleEscape(), Is.True); // Close the auxiliary skill row.
                Assert.That(input.HandleEscape(), Is.True); // Cancel the active manual work.
                Assert.That(encounter.InstallationActionLabel(actor), Is.Null);
                yield return null;

                Assert.That(encounter.CanUseInstallation(actor, support), Is.True,
                    $"Support at {support.transform.position}; engineer at {actor.transform.position}.");
                Assert.That(support.Health / support.MaximumHealth, Is.LessThan(light.Health / light.MaximumHealth));
                encounter.AdvanceAutomaticFacilityRepair(Time.timeAsDouble + 3);
                Assert.That(encounter.CaptureCheckpoint(out var automatic, isolatedRoster: true), Is.EqualTo(CheckpointStatus.Ok));
                Assert.That(automatic.installationOrders.Single().reference, Is.EqualTo(supportId.ToString("N")));
                Assert.That(automatic.installationOrders.Single().automaticRepair && automatic.installationOrders.Single().approaching, Is.True);
                Assert.That(engineer.Navigation.HasDestination, Is.True);
                Assert.That(encounter.BeginCompanionRepair(companion, support), Is.True);
                yield return null;
                Assert.That(engineer.Navigation.Agent.Warp(engineer.Navigation.Destination), Is.True);
                encounter.AdvanceInstallations(Time.timeAsDouble, .01f);
                for (int i = 0; i < 300 && companion.Approaching; i++) companion.Advance(.1f);
                Assert.That(companion.Installation, Is.SameAs(support));
                Assert.That(companion.Approaching, Is.False);
                yield return null;
                double supportHealth = support.Health;
                double engineerEnergy = actor.Energy;
                double companionEnergy = companion.Energy;
                encounter.AdvanceInstallations(Time.timeAsDouble, .5f);
                Assert.That(support.Health, Is.EqualTo(supportHealth + 40).Within(.001));
                Assert.That(actor.Energy, Is.EqualTo(engineerEnergy - .5).Within(.001));
                Assert.That(companion.Energy, Is.EqualTo(companionEnergy - .5).Within(.001));

                ClickRosterTestButton("Pause Match");
                ClickRosterTestButton("Save and End Match Session");
                ClickRosterTestButton("Confirm Match Save");
                yield return null;
                yield return null;
                command = UnityEngine.Object.FindFirstObjectByType<UnitCommand>();
                ClickRosterTestButton("Match Save Browser");
                if (GameObject.Find("Open Manual Saves").GetComponent<Button>().interactable)
                    ClickRosterTestButton("Open Manual Saves");
                ClickRosterTestButton("Continue Slot 0");
                yield return null;
                yield return null;
                encounter = command.ActiveEncounter;
                engineer = command.SquadMembers[0];
                actor = engineer.GetComponent<Combatant>();
                support = encounter.Installations.Single(site => site.EntityId == supportId);
                light = encounter.Installations.Single(site => site.EntityId == lightId);
                companion = encounter.RepairCompanions.Values.Single();
                Assert.That(engineer.AutomaticFacilityRepair, Is.True);
                Assert.That(engineer.AutoMedicalReserve, Is.EqualTo(MedicalReserve.Quarter));
                Assert.That(companion.Installation, Is.SameAs(support));
                Assert.That(encounter.InstallationActionLabel(actor), Is.EqualTo("InstallationRepairing"));

                encounter.SetAutomaticFacilityRepair(engineer, false);
                input = command.GetComponent<RtsInputController>();
                input.StepCompanionSelection(1);
                input.StopCompanionRepair();
                supportHealth = support.Health;
                companionEnergy = companion.Energy;
                encounter.AdvanceInstallations(Time.timeAsDouble, .25f);
                Assert.That(support.Health, Is.EqualTo(supportHealth));
                Assert.That(companion.Energy, Is.EqualTo(Math.Min(250, companionEnergy + .375)).Within(.001));
                support.Heal(support.MaximumHealth);
                yield return null;

                encounter.SetAutomaticFacilityRepair(engineer, true);
                encounter.AdvanceAutomaticFacilityRepair(Time.timeAsDouble + 5);
                Assert.That(encounter.CaptureCheckpoint(out var remaining, isolatedRoster: true), Is.EqualTo(CheckpointStatus.Ok));
                Assert.That(remaining.installationOrders.Single().reference, Is.EqualTo(lightId.ToString("N")));
                Assert.That(remaining.installationOrders.Single().automaticRepair, Is.True);
            }
            finally
            {
                UnitCommand.SelectMap01RosterTest(false);
                UnitCommand.Map01RosterTestDirectoryOverride = null;
                Time.timeScale = scale;
                if (Directory.Exists(folder)) Directory.Delete(folder, true);
            }
        }

        [UnityTest]
        public IEnumerator Map01CartridgeCapacityTraitReadsEquippedCatalogWithoutChangingInventory()
        {
            string folder = Path.Combine(Path.GetTempPath(), "TaskForce-CartridgeStat-" + Guid.NewGuid().ToString("N"));
            UnitCommand.SelectMap01RosterTest(false);
            UnitCommand.Map01RosterTestDirectoryOverride = folder;
            try
            {
                yield return SceneManager.LoadSceneAsync("Map01");
                yield return null;
                ClickRosterTestButton("Toggle Map01 roster test");
                yield return null;
                yield return null;
                var command = UnityEngine.Object.FindFirstObjectByType<UnitCommand>();
                GameObject.Find("Team Name").GetComponent<InputField>().text = "Capacity stats";
                ClickRosterTestButton("Map01 Test Add rifleman");
                ClickRosterTestButton("Map01 Test Add rifleman");
                ClickRosterTestButton("Leader 1");
                ClickRosterTestButton("Formation Traits 1");
                while (GameObject.Find("Test trait cartridge-capacity") == null &&
                    GameObject.Find("Next test traits").GetComponent<Button>().interactable)
                    ClickRosterTestButton("Next test traits");
                ClickRosterTestButton("Test trait cartridge-capacity");
                ClickRosterTestButton("Close Traits");
                ClickRosterTestButton("Start combat");
                yield return null;
                yield return null;

                var member = command.SquadMembers[0];
                var selection = command.GetComponent<UnitSelection>();
                selection.SelectSingle(member, false);
                var actor = member.GetComponent<Combatant>();
                var inventory = member.Inventory;
                int reserve = inventory.ReserveCount;
                int reserveLimit = inventory.ReserveLimit;
                int overload = inventory.Overload;
                int baseline = actor.GameMagazineCapacity;
                Assert.That(actor.CartridgeCapacityStat, Is.EqualTo((baseline + 20L, 20)));
                Assert.That(command.SquadMembers[1].GetComponent<Combatant>().CartridgeCapacityStat, Is.EqualTo((0L, 0)));
                var categories = new[] { EquipmentCatalogCategory.Automatic, EquipmentCatalogCategory.SemiAuto, EquipmentCatalogCategory.Machine,
                    EquipmentCatalogCategory.Sniper, EquipmentCatalogCategory.GrenadeLauncher, EquipmentCatalogCategory.Mortar, EquipmentCatalogCategory.Shotgun };
                Assert.That(categories.Select(ApprovedCommonTraits.CartridgeCapacityStat), Is.EqualTo(new[] { 20, 10, 50, 10, 5, 5, 0 }));

                var display = new ItemInstance(InventoryCatalog.FindPickup("primary.vesper"));
                Assert.That(inventory.TryStore(display), Is.True);
                int slot = Enumerable.Range(0, UnitInventory.GeneralSlots).Single(index => inventory.At(index) == display);
                Assert.That(command.MoveInventory(member, slot, UnitInventory.PrimarySlot, 1), Is.EqualTo(SupplyActionResult.DisplayEquipped));
                long displayed = display.Definition.CatalogStats.Value.Quantity + 20L;
                yield return new WaitForSecondsRealtime(.15f);
                ClickRosterTestButton("Unit Details Button");
                yield return new WaitForSecondsRealtime(.15f);
                Assert.That(GameObject.Find("Support stat status").GetComponent<Text>().text,
                    Does.Contain(UiText.Get("CartridgeCapacityStatStatus", displayed, 20)));
                Assert.That(actor.CartridgeCapacityStat, Is.EqualTo((displayed, 20)));
                Assert.That(actor.GameMagazineCapacity, Is.EqualTo(baseline));
                Assert.That((inventory.ReserveCount, inventory.ReserveLimit, inventory.Overload), Is.EqualTo((reserve, reserveLimit, overload)));

                ClickRosterTestButton("Pause Match");
                ClickRosterTestButton("Save and End Match Session");
                ClickRosterTestButton("Confirm Match Save");
                yield return null;
                yield return null;

                command = UnityEngine.Object.FindFirstObjectByType<UnitCommand>();
                ClickRosterTestButton("Match Save Browser");
                if (GameObject.Find("Open Manual Saves").GetComponent<Button>().interactable)
                    ClickRosterTestButton("Open Manual Saves");
                ClickRosterTestButton("Continue Slot 0");
                yield return null;
                yield return null;
                member = command.SquadMembers[0];
                command.GetComponent<UnitSelection>().SelectSingle(member, false);
                actor = member.GetComponent<Combatant>();
                inventory = member.Inventory;
                Assert.That(member.DeploymentMember.TraitAt(0), Is.EqualTo(CommonTrait.CartridgeCapacity));
                Assert.That(inventory.DisplayEquipment.InstanceId, Is.EqualTo(display.InstanceId));
                Assert.That(actor.CartridgeCapacityStat, Is.EqualTo((displayed, 20)));
                yield return new WaitForSecondsRealtime(.15f);
                if (GameObject.Find("Support stat status") == null)
                    ClickRosterTestButton("Unit Details Button");
                yield return new WaitForSecondsRealtime(.15f);
                Assert.That(GameObject.Find("Support stat status").GetComponent<Text>().text,
                    Does.Contain(UiText.Get("CartridgeCapacityStatStatus", displayed, 20)));
                Assert.That(command.MoveInventory(member, UnitInventory.PrimarySlot, slot, 1), Is.EqualTo(SupplyActionResult.DisplayUnequipped));
                Assert.That(actor.CartridgeCapacityStat, Is.EqualTo((baseline + 20L, 20)));
                Assert.That((inventory.ReserveCount, inventory.ReserveLimit, inventory.Overload), Is.EqualTo((reserve, reserveLimit, overload)));
                Assert.That(command.DropEquipment(UnitInventory.PrimarySlot), Is.EqualTo(SupplyActionResult.EquipmentDropped));
                Assert.That(actor.CartridgeCapacityStat, Is.EqualTo((0L, 0)));
                yield return new WaitForSecondsRealtime(.15f);
                Assert.That(GameObject.Find("Support stat status"), Is.Null);
            }
            finally
            {
                UnitCommand.SelectMap01RosterTest(false);
                UnitCommand.Map01RosterTestDirectoryOverride = null;
                if (Directory.Exists(folder)) Directory.Delete(folder, true);
            }
        }

        [UnityTest]
        public IEnumerator Map01SharedLuckyDrawRecordsRestoreForNewRifleAndMarksmanRoles()
        {
            string[] rifleRoles = { DevelopmentRoleCatalog.LogisticsRoleId, MatchCoreRules.InfiltrationSpecialistId,
                DevelopmentDemolition.RoleId, DevelopmentRoleCatalog.ElectronicWarfareRoleId,
                DevelopmentRoleCatalog.SupplyScanRoleId, DevelopmentRoleCatalog.TankSupportRoleId };
            string marksmanRole = DevelopmentRoleCatalog.MarksmanRoleId;
            string[] rifleTwo = { "primary.vesper", "primary.rook" }, rifleThree = { "primary.aegis", "primary.swift" };
            string[] semiTwo = { "primary.dusk", "primary.kestrel" }, semiThree = { "primary.warden", "primary.solstice" };
            foreach (string role in rifleRoles)
            {
                Assert.That(LuckyDrawReward.Candidates(role, 2).Select(entry => entry.Id), Is.EquivalentTo(rifleTwo), role);
                Assert.That(LuckyDrawReward.Candidates(role, 3).Select(entry => entry.Id), Is.EquivalentTo(rifleThree), role);
            }
            Assert.That(LuckyDrawReward.Candidates(marksmanRole, 2).Select(entry => entry.Id), Is.EquivalentTo(semiTwo));
            Assert.That(LuckyDrawReward.Candidates(marksmanRole, 3).Select(entry => entry.Id), Is.EquivalentTo(semiThree));
            foreach (string id in semiTwo.Concat(semiThree))
            {
                Assert.That(DevelopmentSupplySchedule.RequestTier(id), Is.Zero, id);
                Assert.That(InventoryCatalog.FindPickup(id), Is.Null, id);
            }

            string folder = Path.Combine(Path.GetTempPath(), "TaskForce-SharedLuckyDraw-" + Guid.NewGuid().ToString("N"));
            float scale = Time.timeScale;
            UnitCommand.Map01RosterTestDirectoryOverride = folder;
            UnitCommand.SelectMap01RosterTest(false);
            try
            {
                yield return SceneManager.LoadSceneAsync("Map01");
                yield return null;
                ClickRosterTestButton("Toggle Map01 roster test");
                yield return null;
                yield return null;

                var command = UnityEngine.Object.FindFirstObjectByType<UnitCommand>();
                var panel = command.GetComponent<FormationPanel>();
                ClickRosterTestButton("Formation Encyclopedia");
                Assert.That(panel.TryFollowEncyclopediaEntry(0, "primary.dusk"), Is.True);
                Assert.That(Map01Probe.DetailContains(UiText.Get("EncyclopediaLuckyDrawOnly", 2,
                    UiText.Get("EncyclopediaItemGear"))), Is.True);
                Assert.That(panel.TryFollowEncyclopediaEntry(0, "primary.vesper"), Is.True);
                Assert.That(Map01Probe.DetailContains(UiText.Role(rifleRoles[0], "")), Is.True);
                ClickRosterTestButton("Encyclopedia Back");
                ClickRosterTestButton("Encyclopedia Back");
                ClickRosterTestButton("Encyclopedia Back");

                GameObject.Find("Team Name").GetComponent<InputField>().text = "Shared records";
                ClickRosterTestButton("Map01 Test Add " + rifleRoles[0]);
                ClickRosterTestButton("Map01 Test Add " + marksmanRole);
                ClickRosterTestButton("Leader 1");
                for (int index = 1; index <= 2; index++)
                {
                    ClickRosterTestButton("Formation Traits " + index);
                    while (GameObject.Find("Test trait lucky-draw") == null &&
                        GameObject.Find("Next test traits").GetComponent<Button>().interactable)
                        ClickRosterTestButton("Next test traits");
                    ClickRosterTestButton("Test trait lucky-draw");
                    ClickRosterTestButton("Close Traits");
                }

                ClickRosterTestButton("Start combat");
                yield return null;
                yield return null;
                var encounter = command.ActiveEncounter;
                Assert.That(encounter.IsolatedRoleRoster, Is.True);
                string[] starters = { "primary.rifle-light", "primary.semi-basic" };
                var owned = new (int Slot, Guid ItemId, ItemDefinition Definition)[2];
                for (int index = 0; index < owned.Length; index++)
                {
                    var member = command.SquadMembers[index];
                    Assert.That(member.Inventory.DevelopmentStartingItem.Definition.Id, Is.EqualTo(starters[index]));
                    Guid itemId = LuckyDrawReward.ItemId(Guid.ParseExact(encounter.RunId, "N"), member.DeploymentMember.Id);
                    var crate = encounter.SupplyCrates.Single(supply => supply.Source == SupplySource.LuckyDrawQa &&
                        supply.MarkerItem.InstanceId == itemId);
                    var item = crate.MarkerItem;
                    Assert.That(index == 0 ? rifleTwo.Concat(rifleThree) : semiTwo.Concat(semiThree),
                        Does.Contain(item.Definition.Id));
                    Assert.That(item.Definition.Kind, Is.EqualTo(ItemKind.InventoryOnly));
                    Assert.That(item.Definition.Weapon, Is.Null);
                    command.GetComponent<UnitSelection>().SelectSingle(member, false);
                    command.PickupSupply(crate, false);
                    Assert.That(crate.IsEmpty, Is.True);
                    int slot = Enumerable.Range(0, UnitInventory.GeneralSlots).Single(i => member.Inventory.At(i) == item);
                    owned[index] = (slot, itemId, item.Definition);
                }

                ClickRosterTestButton("Pause Match");
                ClickRosterTestButton("Save and End Match Session");
                ClickRosterTestButton("Confirm Match Save");
                yield return null;
                yield return null;
                command = UnityEngine.Object.FindFirstObjectByType<UnitCommand>();
                ClickRosterTestButton("Match Save Browser");
                if (GameObject.Find("Open Manual Saves").GetComponent<Button>().interactable)
                    ClickRosterTestButton("Open Manual Saves");
                ClickRosterTestButton("Continue Slot 0");
                yield return null;
                yield return null;
                Assert.That(command.ActiveEncounter, Is.Not.Null);
                Assert.That(command.ActiveEncounter.SupplyCrates.Any(crate => crate.Source == SupplySource.LuckyDrawQa), Is.False);
                for (int index = 0; index < owned.Length; index++)
                {
                    var inventory = command.SquadMembers[index].Inventory;
                    var expected = owned[index];
                    var item = inventory.At(expected.Slot);
                    Assert.That(item.InstanceId, Is.EqualTo(expected.ItemId));
                    Assert.That(item.Definition, Is.SameAs(expected.Definition));
                    Assert.That(item.Owner, Is.SameAs(inventory));
                }
            }
            finally
            {
                Time.timeScale = scale;
                UnitCommand.SelectMap01RosterTest(false);
                UnitCommand.Map01RosterTestDirectoryOverride = null;
                if (Directory.Exists(folder)) Directory.Delete(folder, true);
            }
        }

        [UnityTest]
        public IEnumerator Map01NewClassLuckyDrawRecordsRemainSeparateFromNormalSupplyAndRestore()
        {
            string folder = Path.Combine(Path.GetTempPath(), "TaskForce-ClassCatalogReward-" + Guid.NewGuid().ToString("N"));
            float scale = Time.timeScale;
            UnitCommand.Map01RosterTestDirectoryOverride = folder;
            UnitCommand.SelectMap01RosterTest(false);
            try
            {
                yield return SceneManager.LoadSceneAsync("Map01");
                yield return null;
                ClickRosterTestButton("Toggle Map01 roster test");
                yield return null;
                yield return null;

                var command = UnityEngine.Object.FindFirstObjectByType<UnitCommand>();
                var panel = command.GetComponent<FormationPanel>();
                ClickRosterTestButton("Formation Encyclopedia");
                Assert.That(panel.TryFollowEncyclopediaEntry(0, "primary.inferno"), Is.True);
                Assert.That(Map01Probe.DetailContains(UiText.Get("EncyclopediaLuckyDrawOnly", 3,
                    UiText.Get("EncyclopediaItemGear"))), Is.True);
                Assert.That(Map01Probe.DetailContains(UiText.Get("EncyclopediaReviewBurn", 10)), Is.True);
                Assert.That(panel.TryFollowEncyclopediaEntry(0, "primary.nova"), Is.True);
                Assert.That(Map01Probe.DetailContains(UiText.Get("InventoryCatalogPassiveRecovery", .5,
                    UiText.Get("InventoryCatalogPassiveWhenEquipped"))), Is.True);
                Assert.That(Map01Probe.DetailContains(UiText.Role(MatchCoreRules.EnergySpecialistId, "")), Is.True);
                ClickRosterTestButton("Encyclopedia Back");
                ClickRosterTestButton("Encyclopedia Back");
                ClickRosterTestButton("Encyclopedia Back");

                foreach (string id in new[] { "primary.ember", "primary.inferno", "primary.pulse", "primary.nova" })
                {
                    Assert.That(InventoryCatalog.FindPickup(id), Is.Null, id);
                    Assert.That(DevelopmentSupplySchedule.RequestTier(id), Is.Zero, id);
                }

                GameObject.Find("Team Name").GetComponent<InputField>().text = "Class records";
                ClickRosterTestButton("Map01 Test Add " + MatchCoreRules.PyroSpecialistId);
                ClickRosterTestButton("Map01 Test Add " + MatchCoreRules.EnergySpecialistId);
                ClickRosterTestButton("Leader 1");
                for (int member = 1; member <= 2; member++)
                {
                    ClickRosterTestButton("Formation Traits " + member);
                    while (GameObject.Find("Test trait lucky-draw") == null &&
                        GameObject.Find("Next test traits").GetComponent<Button>().interactable)
                        ClickRosterTestButton("Next test traits");
                    ClickRosterTestButton("Test trait lucky-draw");
                    ClickRosterTestButton("Close Traits");
                }

                ClickRosterTestButton("Start combat");
                yield return null;
                yield return null;
                var encounter = command.ActiveEncounter;
                Assert.That(encounter.IsolatedRoleRoster, Is.True);
                var pyro = command.SquadMembers[0];
                var energy = command.SquadMembers[1];
                Assert.That(pyro.Inventory.DevelopmentStartingItem.Definition.Id, Is.EqualTo("primary.flamethrower-basic"));
                Assert.That(energy.Inventory.DevelopmentStartingItem.Definition.Id, Is.EqualTo("primary.energy-weapon-basic"));
                var fireDrop = RewardFor(encounter, pyro);
                var energyDrop = RewardFor(encounter, energy);
                Assert.That(new[] { "primary.ember", "primary.inferno" }, Does.Contain(fireDrop.MarkerItem.Definition.Id));
                Assert.That(new[] { "primary.pulse", "primary.nova" }, Does.Contain(energyDrop.MarkerItem.Definition.Id));
                string[] arguments = Environment.GetCommandLineArgs();
                int seedFlag = Array.IndexOf(arguments, "-tfFarmSeed");
                if (seedFlag >= 0 && seedFlag + 1 < arguments.Length && arguments[seedFlag + 1] == "10")
                    Assert.That(energyDrop.MarkerItem.Definition.Id, Is.EqualTo("primary.nova"));

                var owner = energy.GetComponent<Combatant>();
                double baseRecovery = owner.RecoveryRate(GrowthAttribute.Energy);
                var record = energyDrop.MarkerItem;
                var groundId = fireDrop.MarkerItem.InstanceId;
                command.GetComponent<UnitSelection>().SelectSingle(energy, false);
                command.PickupSupply(energyDrop, false);
                Assert.That(energyDrop.IsEmpty, Is.True);
                int slot = Enumerable.Range(0, UnitInventory.GeneralSlots).Single(index => energy.Inventory.At(index) == record);
                Assert.That(record.Definition.Weapon, Is.Null);
                Assert.That(owner.RecoveryRate(GrowthAttribute.Energy), Is.EqualTo(baseRecovery));
                Assert.That(command.UseInventorySlot(slot), Is.EqualTo(SupplyActionResult.DisplayEquipped));
                double equippedRecovery = baseRecovery + (record.Definition.Id == "primary.nova" ? .5 : 0);
                Assert.That(owner.RecoveryRate(GrowthAttribute.Energy), Is.EqualTo(equippedRecovery).Within(.0001));

                ClickRosterTestButton("Pause Match");
                ClickRosterTestButton("Save and End Match Session");
                ClickRosterTestButton("Confirm Match Save");
                yield return null;
                yield return null;
                command = UnityEngine.Object.FindFirstObjectByType<UnitCommand>();
                ClickRosterTestButton("Match Save Browser");
                if (GameObject.Find("Open Manual Saves").GetComponent<Button>().interactable)
                    ClickRosterTestButton("Open Manual Saves");
                ClickRosterTestButton("Continue Slot 0");
                yield return null;
                yield return null;
                encounter = command.ActiveEncounter;
                Assert.That(encounter, Is.Not.Null);
                energy = command.SquadMembers[1];
                var restored = energy.Inventory.DisplayEquipment;
                Assert.That(energy.GetComponent<Combatant>().RecoveryRate(GrowthAttribute.Energy),
                    Is.EqualTo(equippedRecovery).Within(.0001));
                Assert.That(restored.InstanceId, Is.EqualTo(record.InstanceId));
                Assert.That(restored.Owner, Is.SameAs(energy.Inventory));
                Assert.That(restored.Definition, Is.SameAs(record.Definition));
                Assert.That(encounter.SupplyCrates.Single(supply => supply.Source == SupplySource.LuckyDrawQa)
                    .MarkerItem.InstanceId, Is.EqualTo(groundId));
            }
            finally
            {
                Time.timeScale = scale;
                UnitCommand.SelectMap01RosterTest(false);
                UnitCommand.Map01RosterTestDirectoryOverride = null;
                if (Directory.Exists(folder)) Directory.Delete(folder, true);
            }

            static SupplyCrate RewardFor(Encounter encounter, SquadUnit unit) =>
                encounter.SupplyCrates.Single(crate => crate.Source == SupplySource.LuckyDrawQa &&
                    crate.MarkerItem.InstanceId == LuckyDrawReward.ItemId(Guid.ParseExact(encounter.RunId, "N"),
                        unit.DeploymentMember.Id));
        }

        [UnityTest]
        public IEnumerator Map01LuckyDrawUsesExpandedCandidatesAndIndependentTierThreeLedger()
        {
            var lv2 = LuckyDrawReward.Candidates("rifleman", 2).ToArray();
            var lv3 = LuckyDrawReward.Candidates("rifleman", 3).ToArray();
            Assert.That(lv2.Select(item => item.English), Is.EqualTo(new[] { "Vesper", "Rook" }));
            Assert.That(lv3.Select(item => item.English), Is.EqualTo(new[] { "Aegis", "Swift" }));
            for (int index = 0; index < lv2.Length; index++)
            {
                Assert.That(LuckyDrawReward.SelectCandidate(lv2, lv3, new LuckyDrawTickets(0, index))?.Id,
                    Is.EqualTo(lv2[index].Id));
                Assert.That(LuckyDrawReward.SelectCandidate(lv2, lv3, new LuckyDrawTickets(99, index))?.Id,
                    Is.EqualTo(lv3[index].Id));
                Assert.That(LuckyDrawReward.SelectCandidate(lv2, Array.Empty<EquipmentCatalogEntry>(),
                    new LuckyDrawTickets(99, index))?.Id, Is.EqualTo(lv2[index].Id));
            }
            Assert.That(LuckyDrawReward.SelectCandidate(Array.Empty<EquipmentCatalogEntry>(), lv3,
                new LuckyDrawTickets(99, 0)), Is.Null);

            string folder = Path.Combine(Path.GetTempPath(), "TaskForce-LuckyDrawPolicy-" + Guid.NewGuid().ToString("N"));
            float scale = Time.timeScale;
            UnitCommand.Map01RosterTestDirectoryOverride = folder;
            UnitCommand.SelectMap01RosterTest(false);
            try
            {
                yield return SceneManager.LoadSceneAsync("Map01");
                yield return null;
                ClickRosterTestButton("Toggle Map01 roster test");
                yield return null;
                yield return null;
                GameObject.Find("Team Name").GetComponent<InputField>().text = "Lucky draw candidates";
                ClickRosterTestButton("Map01 Test Add rifleman");
                ClickRosterTestButton("Map01 Test Add uav-operator");
                ClickRosterTestButton("Leader 1");
                ClickRosterTestButton("Formation Traits 2");
                Assert.That(ShowLuckyDraw().interactable, Is.False);
                ClickRosterTestButton("Close Traits");
                ClickRosterTestButton("Formation Traits 1");
                Assert.That(ShowLuckyDraw().interactable, Is.True);
                ClickRosterTestButton("Test trait lucky-draw");
                ClickRosterTestButton("Close Traits");
                ClickRosterTestButton("Start combat");
                yield return null;
                yield return null;

                var command = UnityEngine.Object.FindFirstObjectByType<UnitCommand>();
                var encounter = command.ActiveEncounter;
                var farmer = encounter.Farming;
                var crate = encounter.SupplyCrates.Single(supply => supply.Source == SupplySource.LuckyDrawQa);
                var drop = crate.MarkerItem;
                var catalog = drop.Definition;
                // The batch runner supplies a seed that selects LV3. Ordinary Editor runs still exercise the same item policy.
                string[] arguments = Environment.GetCommandLineArgs();
                int seedFlag = Array.IndexOf(arguments, "-tfFarmSeed");
                bool fixedSeed = seedFlag >= 0 && seedFlag + 1 < arguments.Length && arguments[seedFlag + 1] == "10";
                Assert.That(catalog.Level, Is.InRange(fixedSeed ? 3 : 2, 3));
                Assert.That((catalog.Level == 3 ? lv3 : lv2).Select(candidate => candidate.Id), Does.Contain(catalog.Id));
                string cappedId = catalog.Level == 3 ? catalog.Id : lv3[0].Id;
                Assert.That(farmer.CombinedGearTierThree(cappedId), Is.Zero);
                Assert.That(farmer.TryDeliverGearTierThree(cappedId, () => true), Is.True);
                Assert.That(farmer.TryDeliverGearTierThree(cappedId, () => true), Is.True);
                Assert.That(farmer.TryDeliverGearTierThree(cappedId, () => throw new AssertionException("Already capped")), Is.False);

                ClickRosterTestButton("Pause Match");
                ClickRosterTestButton("Save and End Match Session");
                ClickRosterTestButton("Confirm Match Save");
                yield return null;
                yield return null;
                command = UnityEngine.Object.FindFirstObjectByType<UnitCommand>();
                ClickRosterTestButton("Match Save Browser");
                if (GameObject.Find("Open Manual Saves").GetComponent<Button>().interactable)
                    ClickRosterTestButton("Open Manual Saves");
                ClickRosterTestButton("Continue Slot 0");
                yield return null;
                yield return null;

                encounter = command.ActiveEncounter;
                Assert.That(encounter.Farming.CombinedGearTierThree(cappedId), Is.EqualTo(2));
                var restored = encounter.SupplyCrates.Single(supply => supply.Source == SupplySource.LuckyDrawQa).MarkerItem;
                Assert.That((restored.InstanceId, restored.Definition.Id), Is.EqualTo((drop.InstanceId, catalog.Id)));
            }
            finally
            {
                Time.timeScale = scale;
                UnitCommand.SelectMap01RosterTest(false);
                UnitCommand.Map01RosterTestDirectoryOverride = null;
                if (Directory.Exists(folder)) Directory.Delete(folder, true);
            }

            static Button ShowLuckyDraw()
            {
                while (GameObject.Find("Test trait lucky-draw") == null &&
                    GameObject.Find("Next test traits").GetComponent<Button>().interactable)
                    ClickRosterTestButton("Next test traits");
                return GameObject.Find("Test trait lucky-draw").GetComponent<Button>();
            }
        }

        private sealed class LuckyDrawTickets : System.Random
        {
            private readonly System.Collections.Generic.Queue<int> tickets;
            internal LuckyDrawTickets(params int[] tickets) => this.tickets = new System.Collections.Generic.Queue<int>(tickets);

            public override int Next(int maxValue)
            {
                int ticket = tickets.Dequeue();
                Assert.That(ticket, Is.InRange(0, maxValue - 1));
                return ticket;
            }
        }

        [UnityTest]
        public IEnumerator Map01LuckyDrawDropsOneCompatibleRecordAndDoesNotReissue()
        {
            string folder = Path.Combine(Path.GetTempPath(), "TaskForce-LuckyDraw-" + Guid.NewGuid().ToString("N"));
            UnitCommand.SelectMap01RosterTest(false);
            UnitCommand.Map01RosterTestDirectoryOverride = folder;
            try
            {
                yield return SceneManager.LoadSceneAsync("Map01");
                yield return null;
                ClickRosterTestButton("Toggle Map01 roster test");
                yield return null;
                yield return null;
                var command = UnityEngine.Object.FindFirstObjectByType<UnitCommand>();
                var profile = new TraitProfile(500);
                string originalProfile = profile.Encode();
                command.GetComponent<FormationPanel>().UseTraitProfile(profile);
                GameObject.Find("Team Name").GetComponent<InputField>().text = "Lucky draw";
                ClickRosterTestButton("Map01 Test Add machine-gunner");
                ClickRosterTestButton("Map01 Test Add rifleman");
                ClickRosterTestButton("Leader 1");

                ClickRosterTestButton("Formation Traits 2");
                Assert.That(FindLuckyDraw().interactable, Is.True);
                Assert.That(LuckyDrawReward.UnavailableReason("rifleman"), Is.Null);
                Assert.That(LuckyDrawReward.UnavailableReason("uav-operator"), Is.EqualTo("LuckyDrawMissingTierTwo"));
                ClickRosterTestButton("Close Traits");
                ClickRosterTestButton("Formation Traits 1");
                Assert.That(FindLuckyDraw().interactable, Is.True);
                ClickRosterTestButton("Test trait lucky-draw");
                ClickRosterTestButton("Test trait slot 2");
                Assert.That(FindLuckyDraw().interactable, Is.False);
                ClickRosterTestButton("Close Traits");

                ClickRosterTestButton("Start combat");
                yield return null;
                yield return null;
                var encounter = command.ActiveEncounter;
                var member = command.SquadMembers[0];
                Assert.That(member.DeploymentMember.RoleId, Is.EqualTo("machine-gunner"));
                Assert.That(member.DeploymentMember.TraitAt(0), Is.EqualTo(CommonTrait.LuckyDraw));
                var primary = member.Inventory.At(UnitInventory.PrimarySlot);
                var armor = member.Inventory.At(UnitInventory.ArmorSlot);
                Assert.That(primary.Definition.Id, Is.EqualTo("primary.support"));
                Assert.That(armor, Is.Not.Null);
                var reward = encounter.SupplyCrates.Single(crate => crate.Source == SupplySource.LuckyDrawQa);
                Assert.That(reward.Position, Is.EqualTo(member.transform.position));
                var item = reward.MarkerItem;
                Assert.That(item.Definition.Id, Is.EqualTo(item.Definition.Level == 2 ? "primary.tempest" : "primary.cyclone"));
                Assert.That(item.Definition.Kind, Is.EqualTo(ItemKind.InventoryOnly));
                Assert.That(item.Owner, Is.Null);
                Assert.That(reward.ItemCount, Is.EqualTo(1));
                Assert.That(item.InstanceId, Is.EqualTo(LuckyDrawReward.ItemId(Guid.ParseExact(encounter.RunId, "N"), member.DeploymentMember.Id)));
                Assert.That(Enumerable.Range(0, 100).Count(ticket => LuckyDrawReward.TierForTicket(ticket) == 2), Is.EqualTo(90));
                Assert.That(Enumerable.Range(0, 100).Count(ticket => LuckyDrawReward.TierForTicket(ticket) == 3), Is.EqualTo(10));
                Assert.That(encounter.Farming.CombinedGearTierThree(item.Definition.Id), Is.Zero);
                Assert.That(profile.Encode(), Is.EqualTo(originalProfile));

                yield return SaveAndContinue();
                encounter = command.ActiveEncounter;
                member = command.SquadMembers[0];
                var restored = encounter.SupplyCrates.Single(crate => crate.Source == SupplySource.LuckyDrawQa);
                Assert.That(restored.EntityId, Is.EqualTo(reward.EntityId));
                Assert.That(restored.MarkerItem.InstanceId, Is.EqualTo(item.InstanceId));
                Assert.That(restored.MarkerItem.Definition, Is.SameAs(item.Definition));
                command.GetComponent<UnitSelection>().SelectSingle(member, false);
                command.PickupSupply(restored, false);
                Assert.That(restored.IsEmpty, Is.True);
                Assert.That(member.Inventory.At(UnitInventory.PrimarySlot).InstanceId, Is.EqualTo(primary.InstanceId));

                yield return SaveAndContinue();
                encounter = command.ActiveEncounter;
                member = command.SquadMembers[0];
                Assert.That(encounter.SupplyCrates.Any(crate => crate.Source == SupplySource.LuckyDrawQa), Is.False);
                var owned = Enumerable.Range(0, UnitInventory.GeneralSlots).Select(member.Inventory.At)
                    .Single(entry => entry?.InstanceId == item.InstanceId);
                Assert.That(owned.Owner, Is.SameAs(member.Inventory));
                Assert.That(owned.Definition, Is.SameAs(item.Definition));
                Assert.That(member.Inventory.At(UnitInventory.PrimarySlot).InstanceId, Is.EqualTo(primary.InstanceId));
                Assert.That(member.Inventory.At(UnitInventory.ArmorSlot).InstanceId, Is.EqualTo(armor.InstanceId));

                IEnumerator SaveAndContinue()
                {
                    ClickRosterTestButton("Pause Match");
                    ClickRosterTestButton("Save and End Match Session");
                    ClickRosterTestButton("Confirm Match Save");
                    yield return null;
                    yield return null;
                    command = UnityEngine.Object.FindFirstObjectByType<UnitCommand>();
                    ClickRosterTestButton("Match Save Browser");
                    if (GameObject.Find("Open Manual Saves").GetComponent<Button>().interactable)
                        ClickRosterTestButton("Open Manual Saves");
                    ClickRosterTestButton("Continue Slot 0");
                    yield return null;
                    yield return null;
                }

                static Button FindLuckyDraw()
                {
                    while (GameObject.Find("Test trait lucky-draw") == null &&
                        GameObject.Find("Next test traits").GetComponent<Button>().interactable)
                        ClickRosterTestButton("Next test traits");
                    return GameObject.Find("Test trait lucky-draw").GetComponent<Button>();
                }
            }
            finally
            {
                UnitCommand.SelectMap01RosterTest(false);
                UnitCommand.Map01RosterTestDirectoryOverride = null;
                if (Directory.Exists(folder)) Directory.Delete(folder, true);
            }
        }

        [UnityTest]
        public IEnumerator Map01RosterTestChoosesCommonTraitsWithoutChangingTheProfile()
        {
            string folder = Path.Combine(Path.GetTempPath(), "TaskForce-RosterTraits-" + Guid.NewGuid().ToString("N"));
            float scale = Time.timeScale;
            UnitCommand.SelectMap01RosterTest(false);
            UnitCommand.Map01RosterTestDirectoryOverride = folder;
            try
            {
                yield return SceneManager.LoadSceneAsync("Map01");
                yield return null;
                ClickRosterTestButton("Toggle Map01 roster test");
                yield return null;
                yield return null;

                var command = UnityEngine.Object.FindFirstObjectByType<UnitCommand>();
                Assert.That(command.Map01RosterTest, Is.True);
                var profile = new TraitProfile(500);
                string originalProfile = profile.Encode();
                command.GetComponent<FormationPanel>().UseTraitProfile(profile);
                Assert.That(GameObject.Find("Formation Account Profile"), Is.Null);
                Assert.That(GameObject.Find("Save Squad Preset"), Is.Null);
                GameObject.Find("Team Name").GetComponent<InputField>().text = "Common traits";
                ClickRosterTestButton("Map01 Test Add rifleman");
                ClickRosterTestButton("Map01 Test Add mortar-specialist");
                ClickRosterTestButton("Map01 Test Add rifleman");
                ClickRosterTestButton("Leader 3");
                ClickRosterTestButton("Formation Traits 1");
                var visible = new System.Collections.Generic.HashSet<string>();
                int available = 0;
                while (true)
                {
                    var page = GameObject.Find("Trait Card").GetComponentsInChildren<Button>()
                        .Where(button => button.name.StartsWith("Test trait ", StringComparison.Ordinal) &&
                            !button.name.StartsWith("Test trait slot ", StringComparison.Ordinal)).ToArray();
                    foreach (var button in page) Assert.That(visible.Add(button.name), Is.True);
                    available += page.Count(button => button.interactable);
                    if (!GameObject.Find("Next test traits").GetComponent<Button>().interactable) break;
                    ClickRosterTestButton("Next test traits");
                }
                Assert.That((visible.Count, available), Is.EqualTo((23, 18)));
                var lucky = FindTrait("lucky-draw");
                Assert.That(lucky.interactable, Is.False);
                Assert.That(lucky.GetComponentInChildren<Text>().text, Is.EqualTo(UiText.Get("TraitTestPending")));
                var weaponMaster = FindTrait("quick-hands");
                Assert.That(weaponMaster.interactable, Is.False);
                Assert.That(weaponMaster.GetComponentInChildren<Text>().text, Is.EqualTo(UiText.Get("TraitTestUnconnected")));
                Assert.That(GameObject.Find("Unlock quick-hands"), Is.Null);
                ClickRosterTestButton("Test trait physical");
                ClickRosterTestButton("Test trait slot 2");
                Assert.That(FindTrait("physical").interactable, Is.False);
                ClickRosterTestButton(FindTrait("long-march").name);
                ClickRosterTestButton("Test trait slot 2");
                ClickRosterTestButton("Clear test trait slot");
                ClickRosterTestButton(FindTrait("supply-management").name);
                ClickRosterTestButton("Close Traits");

                ClickRosterTestButton("Formation Traits 2");
                ClickRosterTestButton(FindTrait("energy-circulation").name);
                ClickRosterTestButton("Test trait slot 2");
                ClickRosterTestButton(FindTrait("steel-heart").name);
                ClickRosterTestButton("Close Traits");
                Assert.That(profile.Encode(), Is.EqualTo(originalProfile));
                ClickRosterTestButton("Start combat");
                yield return null;
                yield return null;
                var encounter = command.ActiveEncounter;
                Assert.That(encounter.IsProductionSurvival && encounter.IsolatedRoleRoster, Is.True);
                Assert.That(Map01Probe.SetEnvironmentFixture(encounter, false, WeatherKind.Clear), Is.True);
                var bearer = command.SquadMembers[0];
                var mortar = command.SquadMembers[1];
                var control = command.SquadMembers[2].GetComponent<Combatant>();
                var physical = bearer.GetComponent<Combatant>();
                var resources = mortar.GetComponent<Combatant>();
                Assert.That(physical.Maximum - control.Maximum, Is.EqualTo(50));
                Assert.That(physical.WalkSpeed - control.WalkSpeed, Is.EqualTo(.75).Within(.001));
                Assert.That(resources.Maximum, Is.EqualTo(330));
                Assert.That(resources.MaximumEnergy, Is.EqualTo(350));
                var energy = InventoryCatalog.FindPickup("energy");
                Assert.That(bearer.Inventory.GeneralStackLimit(energy), Is.EqualTo(energy.StackLimit + 1));
                var doseIds = Enumerable.Range(0, energy.StackLimit + 1).Select(_ => new ItemInstance(energy)).ToArray();
                foreach (var item in doseIds) Assert.That(bearer.Inventory.TryStore(item), Is.True);
                command.GetComponent<UnitSelection>().SelectSingle(bearer, false);
                yield return new WaitForSecondsRealtime(.15f);
                ClickRosterTestButton("Command Traits tab");
                yield return new WaitForSecondsRealtime(.15f);
                Assert.That(GameObject.Find("Current command traits").GetComponent<Text>().text,
                    Does.Contain(ApprovedCommonTraits.Find(CommonTrait.Physical).Title(UiText.IsKorean)));
                Assert.That(profile.Encode(), Is.EqualTo(originalProfile));

                ClickRosterTestButton("Pause Match");
                ClickRosterTestButton("Save and End Match Session");
                ClickRosterTestButton("Confirm Match Save");
                yield return null;
                yield return null;
                command = UnityEngine.Object.FindFirstObjectByType<UnitCommand>();
                Assert.That(command.PlayerSaves.List(MatchSaveType.Manual, out var slots), Is.EqualTo(CheckpointStatus.Ok));
                Assert.That(new MatchCheckpointStore(Path.Combine(folder, "Manual")).Read(slots.Single().Id, out _),
                    Is.EqualTo(CheckpointStatus.Incompatible));
                ClickRosterTestButton("Match Save Browser");
                if (GameObject.Find("Open Manual Saves").GetComponent<Button>().interactable)
                    ClickRosterTestButton("Open Manual Saves");
                ClickRosterTestButton("Continue Slot 0");
                yield return null;
                yield return null;
                bearer = command.SquadMembers[0];
                mortar = command.SquadMembers[1];
                Assert.That(bearer.DeploymentMember.TraitAt(0), Is.EqualTo(CommonTrait.Physical));
                Assert.That(bearer.DeploymentMember.TraitAt(1), Is.EqualTo(CommonTrait.SupplyManagement));
                Assert.That(bearer.Inventory.ItemsAt(0).Select(item => item.InstanceId),
                    Is.EqualTo(doseIds.Select(item => item.InstanceId)));
                Assert.That(mortar.DeploymentMember.TraitAt(0), Is.EqualTo(CommonTrait.EnergyCirculation));
                Assert.That(mortar.GetComponent<Combatant>().MaximumEnergy, Is.EqualTo(350));
                Assert.That(mortar.GetComponent<Combatant>().Maximum, Is.EqualTo(330));
                command.GetComponent<UnitSelection>().SelectSingle(mortar, false);
                yield return new WaitForSecondsRealtime(.15f);
                ClickRosterTestButton("Command Traits tab");
                yield return new WaitForSecondsRealtime(.15f);
                Assert.That(GameObject.Find("Current command traits").GetComponent<Text>().text,
                    Does.Contain(ApprovedCommonTraits.Find(CommonTrait.SteelHeart).Title(UiText.IsKorean)));
            }
            finally
            {
                UnitCommand.SelectMap01RosterTest(false);
                UnitCommand.Map01RosterTestDirectoryOverride = null;
                Time.timeScale = scale;
                if (Directory.Exists(folder)) Directory.Delete(folder, true);
            }

            static Button FindTrait(string id)
            {
                while (GameObject.Find("Previous test traits").GetComponent<Button>().interactable)
                    ClickRosterTestButton("Previous test traits");
                while (GameObject.Find("Test trait " + id) == null &&
                    GameObject.Find("Next test traits").GetComponent<Button>().interactable)
                    ClickRosterTestButton("Next test traits");
                var button = GameObject.Find("Test trait " + id)?.GetComponent<Button>();
                Assert.That(button, Is.Not.Null, id);
                return button;
            }
        }

        [UnityTest]
        public IEnumerator Map01TraitEquipFillsFreeSlotsAndRequiresExplicitReplacement()
        {
            string folder = Path.Combine(Path.GetTempPath(), "TaskForce-TraitEquip-" + Guid.NewGuid().ToString("N"));
            float scale = Time.timeScale;
            UnitCommand.SelectMap01RosterTest(false);
            UnitCommand.Map01RosterTestDirectoryOverride = folder;
            try
            {
                yield return SceneManager.LoadSceneAsync("Map01");
                yield return null;
                ClickRosterTestButton("Toggle Map01 roster test");
                yield return null;
                yield return null;
                var command = UnityEngine.Object.FindFirstObjectByType<UnitCommand>();
                var profile = new TraitProfile(500);
                string originalProfile = profile.Encode();
                command.GetComponent<FormationPanel>().UseTraitProfile(profile);
                GameObject.Find("Team Name").GetComponent<InputField>().text = "Trait equip";
                ClickRosterTestButton("Map01 Test Add rifleman");
                ClickRosterTestButton("Leader 1");
                ClickRosterTestButton("Formation Traits 1");

                ClickRosterTestButton(FindTrait("physical").name);
                AssertSlot(1, CommonTrait.Physical);
                Assert.That(FindTrait("physical").interactable, Is.False);
                ClickRosterTestButton(FindTrait("energy-circulation").name);
                AssertSlot(2, CommonTrait.EnergyCirculation);

                var third = FindTrait("long-march");
                Assert.That(third.interactable, Is.False);
                Assert.That(third.GetComponentInChildren<Text>().text, Is.EqualTo(UiText.Get("TraitTestNoEmptySlot")));
                AssertSlot(1, CommonTrait.Physical);
                AssertSlot(2, CommonTrait.EnergyCirculation);

                ClickRosterTestButton("Test trait slot 1");
                ClickRosterTestButton("Clear test trait slot");
                AssertSlot(1, CommonTrait.None);
                ClickRosterTestButton(FindTrait("long-march").name);
                AssertSlot(1, CommonTrait.LongMarch);
                AssertSlot(2, CommonTrait.EnergyCirculation);

                ClickRosterTestButton("Test trait slot 2");
                Assert.That(FindTrait("long-march").interactable, Is.False);
                ClickRosterTestButton(FindTrait("physical").name);
                AssertSlot(1, CommonTrait.LongMarch);
                AssertSlot(2, CommonTrait.Physical);
                ClickRosterTestButton("Close Traits");
                Assert.That(profile.Encode(), Is.EqualTo(originalProfile));

                ClickRosterTestButton("Start combat");
                yield return null;
                yield return null;
                AssertLoadout(command);
                ClickRosterTestButton("Pause Match");
                ClickRosterTestButton("Save and End Match Session");
                ClickRosterTestButton("Confirm Match Save");
                yield return null;
                yield return null;
                command = UnityEngine.Object.FindFirstObjectByType<UnitCommand>();
                ClickRosterTestButton("Match Save Browser");
                if (GameObject.Find("Open Manual Saves").GetComponent<Button>().interactable)
                    ClickRosterTestButton("Open Manual Saves");
                ClickRosterTestButton("Continue Slot 0");
                yield return null;
                yield return null;
                AssertLoadout(command);
            }
            finally
            {
                UnitCommand.SelectMap01RosterTest(false);
                UnitCommand.Map01RosterTestDirectoryOverride = null;
                Time.timeScale = scale;
                if (Directory.Exists(folder)) Directory.Delete(folder, true);
            }

            static void AssertSlot(int slot, CommonTrait trait)
            {
                var label = GameObject.Find("Test trait slot " + slot).GetComponentInChildren<Text>();
                string name = ApprovedCommonTraits.Find(trait)?.Title(UiText.IsKorean) ?? UiText.Get("SettlementNone");
                Assert.That(label.text, Is.EqualTo(UiText.Get("TraitTestSlot", slot, name)));
            }

            static Button FindTrait(string id)
            {
                while (GameObject.Find("Previous test traits").GetComponent<Button>().interactable)
                    ClickRosterTestButton("Previous test traits");
                string name = "Test trait " + id;
                while (GameObject.Find(name) == null && GameObject.Find("Next test traits").GetComponent<Button>().interactable)
                    ClickRosterTestButton("Next test traits");
                return GameObject.Find(name).GetComponent<Button>();
            }

            static void AssertLoadout(UnitCommand command)
            {
                Assert.That(command.ActiveEncounter?.IsolatedRoleRoster, Is.True);
                var member = command.SquadMembers.Single().DeploymentMember;
                Assert.That(member.TraitAt(0), Is.EqualTo(CommonTrait.LongMarch));
                Assert.That(member.TraitAt(1), Is.EqualTo(CommonTrait.Physical));
            }
        }

        [UnityTest]
        public IEnumerator Map01RosterTestMenuDeploysAndResumesMixedRoles()
        {
            string folder = Path.Combine(Path.GetTempPath(), "TaskForce-RosterTest-" + Guid.NewGuid().ToString("N"));
            float scale = Time.timeScale;
            UnitCommand.SelectMap01RosterTest(false);
            UnitCommand.Map01RosterTestDirectoryOverride = folder;
            try
            {
                yield return SceneManager.LoadSceneAsync("Map01");
                yield return null;
                var command = UnityEngine.Object.FindFirstObjectByType<UnitCommand>();
                Assert.That(command.Map01RosterTest, Is.False);
                Assert.That(GameObject.Find("Map01 Test Add mortar-specialist"), Is.Null);

                ClickRosterTestButton("Toggle Map01 roster test");
                yield return null;
                yield return null;
                command = UnityEngine.Object.FindFirstObjectByType<UnitCommand>();
                Assert.That(command.Map01RosterTest, Is.True);
                Assert.That(command.QaRolePreview, Is.False);
                Assert.That(GameObject.Find("Formation Account Profile"), Is.Null);
                var formation = GameObject.Find("Squad Formation");
                Assert.That(formation.GetComponentsInChildren<Button>()
                    .Count(button => button.name.StartsWith("Map01 Test Add ", StringComparison.Ordinal) && button.interactable),
                    Is.EqualTo(21));

                var roles = new[] { "rifleman", MatchCoreRules.BioEnhancedOperativeId, "mortar-specialist" };
                GameObject.Find("Team Name").GetComponent<InputField>().text = "Map01 roster test";
                foreach (string role in roles) ClickRosterTestButton("Map01 Test Add " + role);
                ClickRosterTestButton("Leader 1");
                ClickRosterTestButton("Start combat");
                yield return null;
                yield return null;

                var encounter = command.ActiveEncounter;
                Assert.That(encounter.IsProductionSurvival && encounter.IsolatedRoleRoster, Is.True);
                Assert.That(GameObject.Find("Squad Roster HUD"), Is.Not.Null);
                var memberIds = command.SquadMembers.Select(member => member.UnitId).ToArray();
                Assert.That(memberIds.Distinct().Count(), Is.EqualTo(3));
                var bio = command.SquadMembers[1];
                var mortar = command.SquadMembers[2];
                Assert.That(bio.GetComponent<Combatant>().Maximum, Is.EqualTo(400));
                var starter = mortar.Inventory.DevelopmentStartingItem;
                Assert.That(starter, Is.Not.Null);
                var starterId = starter.InstanceId;
                var armorId = mortar.Inventory.At(UnitInventory.ArmorSlot).InstanceId;

                command.GetComponent<UnitSelection>().SelectSingle(mortar, false);
                var actor = mortar.GetComponent<Combatant>();
                mortar.Progression.AwardExperience(450);
                command.ToggleAuxiliarySkills();
                Assert.That(command.InvestSkill(mortar, GrowthSkill.Training, 0), Is.EqualTo(InvestmentResult.Applied));
                Assert.That(command.ActiveDefinition(GrowthSkill.Q), Is.SameAs(SkillCatalog.SelfAid));
                typeof(Combatant).GetField("health", BindingFlags.Instance | BindingFlags.NonPublic).SetValue(actor, 100d);
                double beforeEnergy = actor.Energy;
                var input = command.GetComponent<RtsInputController>();
                input.PressSkill(GrowthSkill.Q, false);
                Assert.That(input.SkillInputResult, Is.EqualTo(SkillResult.Applied));
                Assert.That(actor.CurrentHealth, Is.EqualTo(125));
                Assert.That(actor.Energy, Is.EqualTo(beforeEnergy - 20));
                Assert.That(command.MoveSelected(mortar.transform.position + Vector3.right * 8).MovedCount, Is.EqualTo(1));
                string runId = encounter.RunId;

                ClickRosterTestButton("Pause Match");
                ClickRosterTestButton("Save and End Match Session");
                ClickRosterTestButton("Confirm Match Save");
                yield return null;
                yield return null;
                command = UnityEngine.Object.FindFirstObjectByType<UnitCommand>();
                Assert.That(command.Map01RosterTest, Is.True);
                Assert.That(command.PlayerSaves.List(MatchSaveType.Manual, out var slots), Is.EqualTo(CheckpointStatus.Ok));
                var slot = slots.Single();
                Assert.That(slot.CanResume, Is.True);
                Assert.That(new MatchCheckpointStore(Path.Combine(folder, "Manual")).Read(slot.Id, out _),
                    Is.EqualTo(CheckpointStatus.Incompatible));
                ClickRosterTestButton("Match Save Browser");
                var manual = GameObject.Find("Open Manual Saves").GetComponent<Button>();
                if (manual.interactable) manual.onClick.Invoke();
                ClickRosterTestButton("Continue Slot 0");
                yield return null;
                yield return null;

                Assert.That(command.ActiveEncounter.RunId, Is.EqualTo(runId));
                Assert.That(command.ActiveEncounter.IsolatedRoleRoster, Is.True);
                Assert.That(command.SquadMembers.Select(member => member.UnitId), Is.EqualTo(memberIds));
                mortar = command.SquadMembers[2];
                Assert.That(mortar.Progression.SkillRank(GrowthSkill.Training), Is.EqualTo(1));
                Assert.That(mortar.Inventory.DevelopmentStartingItem.InstanceId, Is.EqualTo(starterId));
                Assert.That(mortar.Inventory.At(UnitInventory.ArmorSlot).InstanceId, Is.EqualTo(armorId));
                Assert.That(mortar.GetComponent<Combatant>().CurrentHealth, Is.InRange(125d, 126d));
                Assert.That(mortar.SkillOrders.Read(SkillCatalog.SelfAid, Time.timeAsDouble).Seconds, Is.GreaterThan(29));
            }
            finally
            {
                UnitCommand.SelectMap01RosterTest(false);
                UnitCommand.Map01RosterTestDirectoryOverride = null;
                Time.timeScale = scale;
                if (Directory.Exists(folder)) Directory.Delete(folder, true);
            }
        }

        private static void ClickRosterTestButton(string name)
        {
            var button = GameObject.Find(name)?.GetComponent<Button>();
            Assert.That(button, Is.Not.Null, name);
            Assert.That(button.interactable, Is.True, name);
            button.onClick.Invoke();
        }

        [UnityTest]
        public IEnumerator RescuedMemberJoinsEightUsesAidAndStaysWithThatRun()
        {
            string folder = Path.Combine(Path.GetTempPath(), "TaskForce-RescueRoster-" + Guid.NewGuid().ToString("N"));
            var profile = new TraitProfile();
            float scale = Time.timeScale;
            try
            {
                yield return SceneManager.LoadSceneAsync("Map01");
                yield return null;
                var command = UnityEngine.Object.FindFirstObjectByType<UnitCommand>();
                command.UseIsolatedSaves(folder);
                Assert.That(Map01Probe.DeployRosterForProbe(command, profile, 8), Is.True);
                yield return null;
                var originals = command.SquadMembers.Select(unit => unit.UnitId).ToArray();
                var encounter = command.ActiveEncounter;
                var site = encounter.SideObjectives.Sites.Single(value => value.Id == SurvivalObjectiveRules.Rescue);
                encounter.Evacuation.Advance(site.AvailableAt - encounter.Evacuation.Elapsed);
                Assert.That(Map01Probe.ApproachObjective(command, site), Is.True);
                Assert.That(command.InteractWithObjective(site), Is.True);
                Assert.That(command.InteractWithObjective(site), Is.False);
                Assert.That(command.SquadMembers.Count, Is.EqualTo(9));
                Assert.That(command.SquadMembers.Take(8).Select(unit => unit.UnitId), Is.EqualTo(originals));
                Assert.That(SurvivalObjectiveRules.ExperienceFor(encounter.SideObjectives.Capture()), Is.EqualTo(30));
                var recruit = encounter.TemporaryRescueMember;
                var recruitId = recruit.UnitId;
                var actor = recruit.GetComponent<Combatant>();
                Assert.That((actor.Maximum, actor.MaximumEnergy), Is.EqualTo((250, 200)));
                Assert.That(SurvivalObjectiveRules.RescueMemberStats.MoveStat, Is.EqualTo(3));
                Assert.That(recruit.Navigation.IsReady && actor.WalkSpeed > 0, Is.True);
                Assert.That(recruit.Inventory.At(UnitInventory.PrimarySlot), Is.Null);

                var ally = command.SquadMembers[0].GetComponent<Combatant>();
                var healthField = typeof(Combatant).GetField("health", BindingFlags.Instance | BindingFlags.NonPublic);
                healthField.SetValue(ally, 50d);
                Assert.That(ally.InstallationOwner.Navigation.Agent.Warp(recruit.transform.position), Is.True);
                command.GetComponent<UnitSelection>().SelectSingle(recruit, false);
                var skill = command.ActiveDefinition(GrowthSkill.Q);
                Assert.That(skill, Is.SameAs(ClassSkills.RescueAid));
                Assert.That(command.ActiveDefinition(GrowthSkill.W), Is.Null);
                Assert.That(command.UseSkill(recruit, skill, new SkillTarget(default, ally), false), Is.EqualTo(SkillResult.Applied));
                Assert.That(ally.CurrentHealth, Is.EqualTo(200));
                Assert.That(actor.Energy, Is.EqualTo(170));
                Time.timeScale = 0;
                Assert.That(encounter.CaptureCheckpoint(out var saved), Is.EqualTo(CheckpointStatus.Ok));
                Assert.That(saved.squad.members.Select(row => row.unitId), Is.EqualTo(originals));
                Assert.That(saved.squad.TemporaryMember.unitId, Is.EqualTo(recruitId));
                Assert.That(saved.squad.TemporaryMember.skills.Single().remaining, Is.EqualTo(45).Within(.01));
                Assert.That(MatchStatistics.Read(saved.statistics).members.Length, Is.EqualTo(8));

                saved.kind = MapMatchCheckpoint.PlayerKind;
                saved.slotName = "Rescued member";
                var store = new MatchCheckpointStore(Path.Combine(folder, "Manual"));
                Assert.That(store.Write(Guid.NewGuid().ToString("N"), saved), Is.EqualTo(CheckpointStatus.Ok));
                yield return SceneManager.LoadSceneAsync("Map01");
                yield return null;
                command = UnityEngine.Object.FindFirstObjectByType<UnitCommand>();
                command.UseIsolatedSaves(folder);
                command.GetComponent<FormationPanel>().UseTraitProfile(profile);
                yield return null;
                GameObject.Find("Match Save Browser").GetComponent<Button>().onClick.Invoke();
                GameObject.Find("Continue Slot 0").GetComponent<Button>().onClick.Invoke();
                Time.timeScale = 0;
                var resumed = command.ActiveEncounter;
                Assert.That(resumed.RunId, Is.EqualTo(saved.runId));
                recruit = resumed.TemporaryRescueMember;
                Assert.That(recruit.UnitId, Is.EqualTo(recruitId));
                Assert.That(command.SquadMembers.Take(8).Select(unit => unit.UnitId), Is.EqualTo(originals));
                actor = recruit.GetComponent<Combatant>();
                Assert.That(actor.Energy, Is.EqualTo(170));
                Assert.That(recruit.SkillOrders.Read(ClassSkills.RescueAid, Time.timeAsDouble).Seconds, Is.EqualTo(45).Within(.01));
                Assert.That(command.ActiveSkillUnit, Is.SameAs(recruit));

                yield return SceneManager.LoadSceneAsync("Map01");
                yield return null;
                command = UnityEngine.Object.FindFirstObjectByType<UnitCommand>();
                command.UseIsolatedSaves(folder);
                Assert.That(Map01Probe.DeployRosterForProbe(command, profile, 8), Is.True);
                Assert.That(command.ActiveEncounter.RunId, Is.Not.EqualTo(saved.runId));
                Assert.That(command.ActiveEncounter.TemporaryRescueMember, Is.Null);
                Assert.That(command.SquadMembers.Select(unit => unit.UnitId), Is.EqualTo(originals));
            }
            finally
            {
                Time.timeScale = scale;
                string manual = Path.Combine(folder, "Manual");
                if (Directory.Exists(manual))
                {
                    foreach (string file in Directory.GetFiles(manual)) File.Delete(file);
                    Directory.Delete(manual);
                }
                if (Directory.Exists(folder)) Directory.Delete(folder);
            }
        }

        [UnityTest]
        public IEnumerator ContinueLoadsLegacyMonsterHealthWithoutChangingIdentity()
        {
            const string definitionId = "infected-standard";
            const double oldMaximum = 200;
            const double savedHealth = 137;
            var origin = new Vector3(-1050, 0, -1200);
            string folder = Path.Combine(Path.GetTempPath(), "TaskForce-LegacyMonster-" + Guid.NewGuid().ToString("N"));
            float priorScale = Time.timeScale;
            try
            {
                yield return SceneManager.LoadSceneAsync("Map01");
                yield return null;
                var command = UnityEngine.Object.FindFirstObjectByType<UnitCommand>();
                command.UseIsolatedSaves(folder);
                var profile = new TraitProfile();
                Assert.That(Map01Probe.DeployRosterForProbe(command, profile, 1), Is.True);
                Time.timeScale = 0;
                var encounter = command.ActiveEncounter;
                var actor = encounter.SpawnMonster(origin, definitionId);
                Assert.That(actor, Is.Not.Null);
                Assert.That(actor.CurrentHealth, Is.EqualTo(400));
                Assert.That(actor.Monster.MovementStat, Is.EqualTo(2.8f));
                Assert.That(actor.SizeTypeId, Is.EqualTo(CombatTypeId.Small));
                Assert.That(encounter.SpawnMonster(origin, "infected-tree"), Is.Null);
                Assert.That(encounter.SpawnMonster(origin, "infected-crow"), Is.Null);

                string entityId = actor.WorldEntityId.ToString("N");
                Assert.That(encounter.CaptureCheckpoint(out var saved), Is.EqualTo(CheckpointStatus.Ok));
                var row = saved.entities.monsters.Single(monster => monster.id == entityId);
                row.resources = default;
                row.health = savedHealth;
                row.maximum = oldMaximum + 1;
                Assert.That(encounter.PreviewCheckpoint(saved, out _), Is.EqualTo(CheckpointStatus.Corrupt));
                row.maximum = oldMaximum;
                saved.kind = MapMatchCheckpoint.PlayerKind;
                saved.slotName = "Before monster definitions changed";
                string manual = Path.Combine(folder, "Manual");
                var store = new MatchCheckpointStore(manual);
                string slot = Guid.NewGuid().ToString("N");
                Assert.That(store.Write(slot, saved), Is.EqualTo(CheckpointStatus.Ok));

                yield return SceneManager.LoadSceneAsync("Map01");
                yield return null;
                command = UnityEngine.Object.FindFirstObjectByType<UnitCommand>();
                command.UseIsolatedSaves(folder);
                command.GetComponent<FormationPanel>().UseTraitProfile(profile);
                yield return null;
                GameObject.Find("Match Save Browser").GetComponent<Button>().onClick.Invoke();
                GameObject.Find("Continue Slot 0").GetComponent<Button>().onClick.Invoke();
                Time.timeScale = 0;
                yield return null;

                var resumed = command.ActiveEncounter;
                Assert.That(resumed.RunId, Is.EqualTo(saved.runId));
                var restored = resumed.Actors.Single(monster => monster.WorldEntityId.ToString("N") == entityId);
                Assert.That(restored.Monster.Id, Is.EqualTo(definitionId));
                Assert.That(restored.CurrentHealth, Is.EqualTo(savedHealth));
                Assert.That(restored.Maximum, Is.EqualTo(400));
                Assert.That(resumed.CaptureCheckpoint(out var recaptured), Is.EqualTo(CheckpointStatus.Ok));
                var updated = recaptured.entities.monsters.Single(monster => monster.id == entityId);
                Assert.That((updated.definition, updated.health, updated.maximum), Is.EqualTo((definitionId, savedHealth, 400d)));
                Assert.That(store.Read(slot, out var original), Is.EqualTo(CheckpointStatus.Ok));
                Assert.That(original.entities.monsters.Single(monster => monster.id == entityId).maximum, Is.EqualTo(oldMaximum));
            }
            finally
            {
                Time.timeScale = priorScale;
                string manual = Path.Combine(folder, "Manual");
                if (Directory.Exists(manual))
                {
                    foreach (string file in Directory.GetFiles(manual)) File.Delete(file);
                    Directory.Delete(manual);
                }
                if (Directory.Exists(folder)) Directory.Delete(folder);
            }
        }

        [UnityTest]
        public IEnumerator ContinueKeepsCreatureResourceSnapshotsWhenCatalogChanges()
        {
            var origin = new Vector3(-1050, 0, -1200);
            string folder = Path.Combine(Path.GetTempPath(), "TaskForce-CreatureResources-" + Guid.NewGuid().ToString("N"));
            float priorScale = Time.timeScale;
            var hunter = MonsterCatalog.Live.Find(Map01MonsterDesignCatalog.HunterId);
            var crow = MonsterCatalog.Live.Find("infected-crow");
            var tree = MonsterDefinition.FixedTreeCreature;
            int hunterHealth = hunter.Health, crowHealth = crow.Health, treeHealth = tree.Health;
            var mana = hunter.ManaProfile;
            const BindingFlags fields = BindingFlags.Instance | BindingFlags.NonPublic;
            var healthField = typeof(MonsterDefinition).GetField(nameof(MonsterDefinition.Health), fields);
            var manaField = typeof(MonsterDefinition).GetField(nameof(MonsterDefinition.ManaProfile), fields);
            var layoutField = typeof(UnitCommand).GetField("mapPreview", fields);
            Map01Layout layout = null;
            try
            {
                yield return SceneManager.LoadSceneAsync("Map01");
                yield return null;
                var command = UnityEngine.Object.FindFirstObjectByType<UnitCommand>();
                command.UseIsolatedSaves(folder);
                layout = UnityEngine.Object.Instantiate((Map01Layout)layoutField.GetValue(command));
                layout.infectedTreePercent = 100;
                layoutField.SetValue(command, layout);
                var profile = new TraitProfile();
                Assert.That(Map01Probe.DeployRosterForProbe(command, profile, 1), Is.True);
                Time.timeScale = 0;
                var encounter = command.ActiveEncounter;
                var actor = encounter.SpawnMonster(origin, hunter.Id);
                Assert.That(actor, Is.Not.Null);
                string hunterId = actor.WorldEntityId.ToString("N");
                var neutral = encounter.SpawnNeutralCreature(crow.Id, origin + Vector3.right * 3, 8);
                Assert.That(neutral, Is.Not.Null);
                string crowId = neutral.Snapshot.id;

                Assert.That(encounter.CaptureCheckpoint(out var saved), Is.EqualTo(CheckpointStatus.Ok));
                var hunterRow = saved.entities.monsters.Single(row => row.id == hunterId);
                var crowRow = saved.entities.monsters.Single(row => row.id == crowId);
                var treeRow = saved.entities.treeVariants.Single();
                Assert.That((hunterRow.resources.maximumHealth, hunterRow.resources.maximumMana,
                    hunterRow.resources.manaRecoveryPerSecond),
                    Is.EqualTo((hunterHealth, mana.Maximum, mana.RecoveryPerSecond)));
                Assert.That(crowRow.resources.maximumHealth, Is.EqualTo(crowHealth));
                Assert.That(treeRow.resources.maximumHealth, Is.EqualTo(treeHealth));
                hunterRow.health -= 10;
                hunterRow.monsterMana = 100;
                treeRow.health -= 10;

                healthField.SetValue(hunter, hunterHealth - 25);
                healthField.SetValue(crow, crowHealth - 1);
                healthField.SetValue(tree, treeHealth - 25);
                manaField.SetValue(hunter, mana.WithResources(75, 2));
                Assert.That(actor.Maximum, Is.EqualTo(hunterHealth));
                Assert.That(neutral.MaximumHealth, Is.EqualTo(crowHealth));
                hunterRow.resources.maximumHealth--;
                Assert.That(encounter.PreviewCheckpoint(saved, out _), Is.EqualTo(CheckpointStatus.Corrupt));
                hunterRow.resources.maximumHealth++;
                hunterRow.monsterMana = mana.Maximum + 1;
                Assert.That(encounter.PreviewCheckpoint(saved, out _), Is.EqualTo(CheckpointStatus.Corrupt));
                hunterRow.monsterMana = 100;
                var historical = hunterRow.resources;
                hunterRow.resources = default;
                Assert.That(encounter.PreviewCheckpoint(saved, out _), Is.EqualTo(CheckpointStatus.Corrupt));
                hunterRow.resources = historical;

                saved.kind = MapMatchCheckpoint.PlayerKind;
                saved.slotName = "Creature resource snapshot";
                var store = new MatchCheckpointStore(Path.Combine(folder, "Manual"));
                Assert.That(store.Write(Guid.NewGuid().ToString("N"), saved), Is.EqualTo(CheckpointStatus.Ok));
                yield return SceneManager.LoadSceneAsync("Map01");
                yield return null;
                command = UnityEngine.Object.FindFirstObjectByType<UnitCommand>();
                command.UseIsolatedSaves(folder);
                command.GetComponent<FormationPanel>().UseTraitProfile(profile);
                yield return null;
                GameObject.Find("Match Save Browser").GetComponent<Button>().onClick.Invoke();
                GameObject.Find("Continue Slot 0").GetComponent<Button>().onClick.Invoke();
                Time.timeScale = 0;

                var resumed = command.ActiveEncounter;
                Assert.That(resumed.RunId, Is.EqualTo(saved.runId));
                var restored = resumed.Actors.Single(row => row.WorldEntityId.ToString("N") == hunterId);
                Assert.That((restored.CurrentHealth, restored.Maximum), Is.EqualTo((hunterRow.health, hunterHealth)));
                Assert.That(restored.MonsterManaStatus, Is.EqualTo((100d, mana.Maximum)));
                Assert.That(resumed.NeutralCreatures[crowId].MaximumHealth, Is.EqualTo(crowHealth));
                Assert.That(resumed.NeutralCreatures[crowId].Health, Is.EqualTo(crowRow.health));
                var restoredTree = resumed.Actors.Single(row => row.WorldEntityId.ToString("N") == treeRow.id);
                Assert.That((restoredTree.CurrentHealth, restoredTree.Maximum), Is.EqualTo((treeRow.health, treeHealth)));
                restored.AdvanceMonsterMana(1);
                Assert.That(restored.MonsterManaStatus.Current, Is.EqualTo(100));

                var fresh = resumed.SpawnMonster(origin, hunter.Id);
                Assert.That(fresh, Is.Not.Null);
                Assert.That(fresh.WorldEntityId, Is.Not.EqualTo(restored.WorldEntityId));
                Assert.That(fresh.Maximum, Is.EqualTo(hunterHealth - 25));
                Assert.That(fresh.MonsterManaStatus, Is.EqualTo((50d, 75)));
                Time.timeScale = 1;
                restored.AdvanceMonsterMana(1);
                fresh.AdvanceMonsterMana(1);
                Time.timeScale = 0;
                Assert.That(restored.MonsterManaStatus.Current, Is.EqualTo(100 + mana.RecoveryPerSecond));
                Assert.That(fresh.MonsterManaStatus.Current, Is.EqualTo(52));
                Assert.That(resumed.CaptureCheckpoint(out var recaptured), Is.EqualTo(CheckpointStatus.Ok));
                Assert.That(recaptured.entities.monsters.Single(row => row.id == hunterId).resources.maximumMana,
                    Is.EqualTo(mana.Maximum));
                Assert.That(recaptured.entities.treeVariants.Single().resources.maximumHealth, Is.EqualTo(treeHealth));
            }
            finally
            {
                healthField.SetValue(hunter, hunterHealth);
                healthField.SetValue(crow, crowHealth);
                healthField.SetValue(tree, treeHealth);
                manaField.SetValue(hunter, mana);
                if (layout != null) UnityEngine.Object.Destroy(layout);
                Time.timeScale = priorScale;
                string manual = Path.Combine(folder, "Manual");
                if (Directory.Exists(manual))
                {
                    foreach (string file in Directory.GetFiles(manual)) File.Delete(file);
                    Directory.Delete(manual);
                }
                if (Directory.Exists(folder)) Directory.Delete(folder);
            }
        }

        [UnityTest]
        public IEnumerator WorldRoundTripKeepsOnlyCurrentEntitiesAndDoesNotSpawnAgain()
        {
            yield return SceneManager.LoadSceneAsync("Map01");
            yield return null;
            var command = UnityEngine.Object.FindFirstObjectByType<UnitCommand>();
            string regular = PlayerPrefs.GetString(TraitProfile.SaveKey);
            GameObject.Find("Use default squad").GetComponent<Button>().onClick.Invoke();
            yield return null;
            var encounter = command.ActiveEncounter;
            var layout = Resources.FindObjectsOfTypeAll<Map01Layout>()[0];
            Assert.That(Map01Probe.PrepareWorldCheckpointFixture(command, layout), Is.True);
            Assert.That(encounter.CaptureCheckpoint(out var saved), Is.EqualTo(CheckpointStatus.Ok));
            string id = Guid.NewGuid().ToString("N");
            string folder = Path.Combine(Path.GetTempPath(), "TaskForce-WorldTest-" + id);
            try
            {
                var store = new MatchCheckpointStore(folder);
                Assert.That(store.Write(id, saved), Is.EqualTo(CheckpointStatus.Ok));
                Assert.That(store.Read(id, out var loaded), Is.EqualTo(CheckpointStatus.Ok));
                Assert.That(Map01Probe.WorldCheckpointMatches(encounter, loaded), Is.True);
                var squadItem = loaded.squad.members[0].inventory.slots[0].items[0];
                var drop = loaded.entities.supplies.First(row => row.source == SupplySource.Dropped);
                string originalId = drop.items[0].id;
                drop.items[0].id = squadItem.id;
                Assert.That(encounter.PreviewCheckpoint(loaded, out _), Is.EqualTo(CheckpointStatus.Corrupt));
                Assert.That(store.Write(id, loaded), Is.EqualTo(CheckpointStatus.Corrupt));
                Assert.That(store.Read(id, out var intact), Is.EqualTo(CheckpointStatus.Ok));
                Assert.That(intact.entities.supplies.First(row => row.id == drop.id).items[0].id, Is.EqualTo(originalId));
                Assert.That(Map01Probe.WorldCheckpointMatches(encounter, intact), Is.True);
                // Old diagnostics still read and never invent world objects.
                intact.includesWorld = false;
                intact.entities = null;
                Assert.That(encounter.PreviewCheckpoint(intact, out var older), Is.EqualTo(CheckpointStatus.Ok));
                Assert.That(older.Entities, Is.Null);
                Assert.That(PlayerPrefs.GetString(TraitProfile.SaveKey), Is.EqualTo(regular));
            }
            finally
            {
                if (Directory.Exists(folder))
                {
                    foreach (string file in Directory.GetFiles(folder)) File.Delete(file);
                    Directory.Delete(folder);
                }
            }
        }
    }
}
