using System;
using System.Collections;
using System.IO;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UI;
using UnityEngine.EventSystems;
using Object = UnityEngine.Object;

namespace TaskForce.Rts.Tests
{
    public sealed class Map01ClassBalanceRefreshTests
    {
        [UnityTest]
        public IEnumerator LegacySaveKeepsStatsInvestmentAndOnlyTheCastersBinocularCooldown()
        {
            yield return SceneManager.LoadSceneAsync("Map01");
            yield return null;
            GameObject.Find("Team Name").GetComponent<InputField>().text = "Balance checkpoint";
            Press("Add Medic (2 max)");
            Map01Probe.PurchaseProbeRoles(Object.FindFirstObjectByType<FormationPanel>(), new TraitProfile(400), "engineer", "javelin");
            Press("Add Engineer (4 max)");
            Press("Add Javelin (4 max)");
            Press("Add Scout (4 max)");
            Press("Leader 1");
            Press("Start combat");
            yield return null;

            var command = Object.FindFirstObjectByType<UnitCommand>();
            var encounter = command.ActiveEncounter;
            Assert.That(Vitals(encounter, 0), Is.EqualTo((280, 250)));
            Assert.That(Vitals(encounter, 1), Is.EqualTo((320, 250)));
            Assert.That(Vitals(encounter, 2), Is.EqualTo((320, 250)));
            var scout = command.SquadMembers[3];
            var javelinUnit = command.SquadMembers[2];
            Train(scout, 3);
            Train(javelinUnit, 2);
            var scoutSkill = SkillCatalog.Resolve(ClassSkills.Scout, GrowthSkill.E, true);
            var sniperSkill = SkillCatalog.Resolve(ClassSkills.Sniper, GrowthSkill.E, true);
            Assert.That(SkillCatalog.Resolve("javelin", GrowthSkill.E, true), Is.SameAs(sniperSkill));
            Assert.That(SkillCatalog.Resolve("javelin", GrowthSkill.W, true), Is.Null);
            Assert.That(SkillCatalog.Resolve(ClassSkills.Sniper, GrowthSkill.W, true), Is.Null);
            Assert.That(SkillCatalog.Resolve(ClassSkills.Scout, GrowthSkill.W, true), Is.SameAs(ClassSkills.ReconStealth));

            var input = Object.FindFirstObjectByType<RtsInputController>();
            var actor = scout.GetComponent<Combatant>();
            var selection = command.GetComponent<UnitSelection>();
            selection.SelectSingle(javelinUnit, false);
            input.PressSkill(GrowthSkill.E, false);
            Assert.That(input.SkillInputResult, Is.EqualTo(SkillResult.Unsupported));
            Assert.That(input.AimingSkill, Is.False);
            Assert.That(encounter.SquadCombatants[2].Energy, Is.EqualTo(250));
            selection.SelectSingle(scout, false);
            input.ToggleSkillPanel();
            yield return new WaitForSecondsRealtime(.2f);
            var button = GameObject.Find("Skill E");
            Assert.That(button, Is.Not.Null);
            EventSystem.current.SetSelectedGameObject(button);
            yield return new WaitForSecondsRealtime(.2f);
            var tooltip = GameObject.Find("Training Tooltip");
            Assert.That(tooltip, Is.Not.Null);
            Assert.That(tooltip.GetComponent<Text>().text, Does.Contain("100m"));
            input.PressSkill(GrowthSkill.E, false);
            var center = actor.transform.position + Vector3.forward * 90;
            double previous = actor.Energy;
            Assert.That(input.SubmitAimedSkill(new SkillTarget(center)), Is.EqualTo(SkillResult.Applied));
            double now = Time.timeAsDouble;
            Assert.That(actor.Energy, Is.EqualTo(previous - 20));
            Assert.That(encounter.FlareVision.Covers(center + Vector3.right * 100, now), Is.True);
            Assert.That(encounter.FlareVision.Covers(center + Vector3.right * 101, now), Is.False);
            Assert.That(javelinUnit.SkillOrders.Read(sniperSkill, now).Charges, Is.EqualTo(1));
            Assert.That(scout.SkillOrders.Read(scoutSkill, now).Charges, Is.Zero);
            Assert.That(encounter.CaptureCheckpoint(out var saved), Is.EqualTo(CheckpointStatus.Ok));
            var medic = saved.squad.members[0];
            var engineer = saved.squad.members[1];
            var javelin = saved.squad.members[2];
            medic.balanceRevision = engineer.balanceRevision = javelin.balanceRevision = 0;
            medic.maximumEnergy = medic.energy = 300;
            engineer.maximumEnergy = engineer.energy = 220;
            javelin.maximumHealth = javelin.health = 350;
            javelin.maximumEnergy = javelin.energy = 180;
            saved.kind = MapMatchCheckpoint.PlayerKind;
            saved.slotName = "Legacy balance";
            // Round-trip the format without changing the player's on-disk slots or profile.
            saved = JsonUtility.FromJson<MapMatchCheckpoint>(JsonUtility.ToJson(saved));

            yield return SceneManager.LoadSceneAsync("Map01");
            yield return null;
            command = Object.FindFirstObjectByType<UnitCommand>();
            command.UseIsolatedSaves(Path.Combine(Path.GetTempPath(), "TaskForce-09A-" + Guid.NewGuid().ToString("N")));
            Assert.That(command.ResumePlayerCheckpoint(saved, new TraitProfile()), Is.EqualTo(CheckpointStatus.Ok));
            encounter = command.ActiveEncounter;
            Assert.That(Vitals(encounter, 0), Is.EqualTo((280, 250)));
            Assert.That(Vitals(encounter, 1), Is.EqualTo((320, 250)));
            Assert.That(Vitals(encounter, 2), Is.EqualTo((320, 250)));
            Assert.That(encounter.SquadCombatants[0].Energy, Is.EqualTo(250));
            Assert.That(encounter.SquadCombatants[1].Energy, Is.EqualTo(220));
            Assert.That(encounter.SquadCombatants[2].CurrentHealth, Is.EqualTo(320));
            Assert.That(encounter.SquadCombatants[2].Energy, Is.EqualTo(180));
            scout = command.SquadMembers[3];
            javelinUnit = command.SquadMembers[2];
            now = Time.timeAsDouble;
            Assert.That(scout.Progression.SkillRank(GrowthSkill.Training), Is.EqualTo(3));
            Assert.That(scout.SkillOrders.Read(scoutSkill, now).Seconds, Is.EqualTo(20).Within(.001));
            Assert.That(javelinUnit.SkillOrders.Read(sniperSkill, now).Charges, Is.EqualTo(1));
            Assert.That(encounter.CaptureCheckpoint(out var current), Is.EqualTo(CheckpointStatus.Ok));
            Assert.That(current.squad.members.All(member => member.balanceRevision == SquadMemberCheckpoint.CurrentBalanceRevision), Is.True);
        }

        [UnityTest]
        public IEnumerator Map01QaRoleCatalogBaselineSurvivesCatalogRetuningOnContinue()
        {
            const string roleId = MatchCoreRules.EnergySpecialistId;
            string folder = Path.Combine(Path.GetTempPath(), "TaskForce-QaRoleBaseline-" + Guid.NewGuid().ToString("N"));
            UnitCommand.Map01RosterTestDirectoryOverride = folder;
            UnitCommand.SelectMap01RosterTest(false);
            try
            {
                yield return SceneManager.LoadSceneAsync("Map01");
                yield return null;
                Press("Toggle Map01 roster test");
                yield return null;
                yield return null;
                GameObject.Find("Team Name").GetComponent<InputField>().text = "QA role baseline";
                Press("Map01 Test Add " + roleId);
                Press("Leader 1");
                Press("Start combat");
                yield return null;

                var command = Object.FindFirstObjectByType<UnitCommand>();
                var actor = command.SquadMembers.Single().GetComponent<Combatant>();
                var approved = DevelopmentRoleCatalog.Find(roleId).ApprovedBaseStats.Value;
                Assert.That(MatchCoreRules.HasRole(roleId), Is.False);
                Assert.That((actor.ClassRole, actor.Maximum, actor.MaximumEnergy), Is.EqualTo((roleId, approved.Health, approved.Energy)));
                float initialWalkSpeed = actor.WalkSpeed;
                Assert.That(command.ActiveEncounter.CaptureCheckpoint(out var checkpoint, isolatedRoster: true),
                    Is.EqualTo(CheckpointStatus.Ok));
                var row = checkpoint.squad.members.Single();
                Assert.That((row.baseRoleHealth, row.baseRoleEnergy, row.baseRoleMove),
                    Is.EqualTo((approved.Health, approved.Energy, approved.MoveStat)));
                int revision = row.balanceRevision;
                row.balanceRevision = SquadMemberCheckpoint.CatalogPassiveBalanceRevision;
                row.baseRoleHealth = row.baseRoleEnergy = 0;
                row.baseRoleMove = 0;
                Assert.That(command.ActiveEncounter.PreviewCheckpoint(checkpoint, out _), Is.EqualTo(CheckpointStatus.Ok),
                    "A revision 4 save without baseline fields still resolves the role catalog.");

                Press("Pause Match");
                Press("Save and End Match Session");
                Press("Confirm Match Save");
                yield return null;
                yield return null;

                var store = new MatchCheckpointStore(Path.Combine(folder, "Manual"), isolatedRoster: true, MatchSaveType.Manual);
                Assert.That(store.List(out var slots), Is.EqualTo(CheckpointStatus.Ok));
                var slot = slots.Single();
                Assert.That(store.Read(slot.Id, out checkpoint), Is.EqualTo(CheckpointStatus.Ok));
                row = checkpoint.squad.members.Single();
                Assert.That(row.balanceRevision, Is.EqualTo(revision));
                // Emulate a save made with a prior catalog without modifying any shipped balance data.
                row.baseRoleHealth += 20;
                row.baseRoleEnergy += 30;
                row.baseRoleMove += .2f;
                row.maximumHealth += 20;
                row.maximumEnergy += 30;
                Assert.That(store.Write(slot.Id, checkpoint), Is.EqualTo(CheckpointStatus.Ok));

                command = Object.FindFirstObjectByType<UnitCommand>();
                Press("Match Save Browser");
                if (GameObject.Find("Open Manual Saves").GetComponent<Button>().interactable) Press("Open Manual Saves");
                Press("Continue Slot 0");
                yield return null;

                Assert.That(command.ActiveEncounter, Is.Not.Null);
                actor = command.SquadMembers.Single().GetComponent<Combatant>();
                Assert.That(actor.ClassRole, Is.EqualTo(roleId));
                Assert.That((actor.Maximum, actor.MaximumEnergy), Is.EqualTo((approved.Health + 20, approved.Energy + 30)));
                Assert.That(actor.WalkSpeed, Is.EqualTo(initialWalkSpeed + .2f * actor.MovementStatConversion).Within(.001));
                Assert.That(command.ActiveEncounter.CaptureCheckpoint(out var continued, isolatedRoster: true),
                    Is.EqualTo(CheckpointStatus.Ok));
                Assert.That(continued.squad.members.Single().memberId, Is.EqualTo(row.memberId));
                Assert.That(continued.squad.members.Single().baseRoleMove, Is.EqualTo(row.baseRoleMove));
            }
            finally
            {
                UnitCommand.SelectMap01RosterTest(false);
                UnitCommand.Map01RosterTestDirectoryOverride = null;
                if (Directory.Exists(folder)) Directory.Delete(folder, true);
            }
        }

        private static (int Hp, int Mp) Vitals(Encounter encounter, int index)
        {
            var actor = encounter.SquadCombatants[index];
            return (actor.Maximum, actor.MaximumEnergy);
        }

        private static void Train(SquadUnit unit, int count)
        {
            unit.Progression.AwardExperience(450);
            for (int rank = 0; rank < count; rank++)
                Assert.That(unit.Progression.InvestSkill(GrowthSkill.Training, rank), Is.EqualTo(InvestmentResult.Applied));
        }

        private static void Press(string name)
        {
            var button = GameObject.Find(name)?.GetComponent<Button>();
            Assert.That(button, Is.Not.Null, name);
            Assert.That(button.interactable, Is.True, name);
            button.onClick.Invoke();
        }
    }
}
