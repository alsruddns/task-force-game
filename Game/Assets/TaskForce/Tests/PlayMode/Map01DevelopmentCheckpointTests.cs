using System.Collections;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace TaskForce.Rts.Tests
{
    public sealed class Map01DevelopmentCheckpointTests
    {
        private sealed class FirstItem : System.Random
        {
            public override int Next(int maxValue) => 0;
        }

        [UnityTest]
        public IEnumerator Map01TrainingContinuesWithAnMpFreePracticeMarker()
        {
            string folder = System.IO.Path.Combine(System.IO.Path.GetTempPath(),
                "TaskForce-MpFreePractice-" + System.Guid.NewGuid().ToString("N"));
            float previousScale = Time.timeScale;
            yield return SceneManager.LoadSceneAsync("Map01");
            yield return null;
            var command = Object.FindFirstObjectByType<UnitCommand>();
            var normal = command.GetComponent<FormationPanel>();
            if (normal != null) Object.Destroy(normal);
            yield return null;

            try
            {
                var panel = command.OpenDevelopmentRoster(expandedRoster: true);
                Assert.That(panel.Roster.Add(DevelopmentRoleCatalog.ElectronicWarfareRoleId), Is.EqualTo(FormationIssue.None));
                var leader = panel.Roster.Selected;
                Assert.That(panel.Roster.Formation.SetLeader(leader.Member), Is.True);
                Assert.That(panel.TryStartTraining(), Is.True);
                command.SelectDevelopmentMember(leader.Member);
                yield return null;

                var point = command.DevelopmentTrainingUnits.Single().transform.position;
                Assert.That(command.BeginDevelopmentManaPracticeMarker(Map01MonsterDesignCatalog.CreeperId), Is.True);
                Assert.That(command.ConfirmDevelopmentBioMarker(point), Is.True);
                var placed = command.DevelopmentBioMarkers.Single();
                var id = placed.Id;
                Assert.That(placed.MaximumMana, Is.Zero);
                Assert.That(placed.Mana, Is.Zero);

                var store = new DevelopmentTrainingStore(folder);
                string file = panel.ExportTrainingCheckpoint(store);
                Assert.That(file, Is.Not.Null);
                command.EndDevelopmentTraining();
                Assert.That(panel.ImportTrainingCheckpoint(store, file), Is.True);
                Assert.That(command.DevelopmentTrainingActive, Is.True);
                var restored = command.DevelopmentBioMarkers.Single();
                Assert.That(restored.Id, Is.EqualTo(id));
                Assert.That(restored.MaximumMana, Is.Zero);
                Assert.That(restored.Mana, Is.Zero);
            }
            finally
            {
                command.EndDevelopmentTraining();
                Time.timeScale = previousScale;
                if (System.IO.Directory.Exists(folder)) System.IO.Directory.Delete(folder, true);
            }
        }

        [UnityTest]
        public IEnumerator TrainingSupportCooldownUsesTheStrongerAuraAndRestoresTheSpentBSlot()
        {
            yield return SceneManager.LoadSceneAsync("Map01");
            yield return null;
            var command = Object.FindFirstObjectByType<UnitCommand>();
            var normal = command.GetComponent<FormationPanel>();
            if (normal != null) Object.Destroy(normal);
            yield return null;

            var panel = command.OpenDevelopmentRoster();
            var leader = Add(panel, ClassSkills.Radio);
            var supply = Add(panel, DevelopmentRoleCatalog.LogisticsRoleId);
            Train(supply, GrowthSkill.W, GrowthSkill.Training, GrowthSkill.Training, GrowthSkill.Training, GrowthSkill.Training);
            Assert.That(panel.Roster.Formation.SetLeader(leader.Member), Is.True);
            Assert.That(panel.TryStartTraining(), Is.True);
            command.SelectDevelopmentMember(supply.Member);
            Assert.That(command.DevelopmentSkillMember, Is.SameAs(supply));
            Assert.That(supply.SupportCooldownFactor, Is.EqualTo(.95).Within(.0001));
            Assert.That(supply.Logistics.SupplyPreview(GrowthSkill.W).Value.Cooldown, Is.EqualTo(153).Within(.0001));
            Assert.That(supply.Inventory.TryStore(new ItemInstance(EquipmentContent.Find("gear.communications"))), Is.True);
            Assert.That(supply.SupportCooldownFactor, Is.EqualTo(.85).Within(.0001));
            supply.BindRadioCooldown(() => .10f);
            Assert.That(supply.SupportCooldownFactor, Is.EqualTo(.80).Within(.0001));

            Assert.That(supply.TryApplyDevelopmentInjury(Injury.Bleeding), Is.True);
            double energy = supply.Energy;
            Assert.That(supply.UseSkill(GrowthSkill.Training, selfAid: true), Is.EqualTo(SkillResult.Applied));
            Assert.That(supply.Energy, Is.EqualTo(energy - 20));
            Assert.That(supply.ReadSkill(GrowthSkill.Training, selfAid: true).Cooldown, Is.EqualTo(24).Within(.0001));
            Assert.That(supply.UseSkill(GrowthSkill.Training, selfAid: true), Is.EqualTo(SkillResult.NoBenefit)
                .Or.EqualTo(SkillResult.Cooldown));
            Assert.That(supply.Energy, Is.EqualTo(energy - 20));

            panel.Roster.Advance(2);
            Assert.That(panel.SaveSessionCheckpoint(), Is.True);
            panel.Roster.Advance(8);
            Assert.That(panel.LoadSessionCheckpoint(), Is.True);
            var restored = command.DevelopmentSkillMember;
            Assert.That(panel.Roster.Formation.Leader.Id, Is.EqualTo(leader.Member.Id));
            Assert.That(restored.Member.Id, Is.EqualTo(supply.Member.Id));
            Assert.That(restored.Progression.SkillRank(GrowthSkill.Training), Is.EqualTo(4));
            Assert.That(restored.SupportCooldownFactor, Is.EqualTo(.85).Within(.0001));
            Assert.That(restored.ReadSkill(GrowthSkill.Training, selfAid: true).Cooldown, Is.EqualTo(22).Within(.0001));
        }

        [UnityTest]
        public IEnumerator SessionCheckpointRestoresFormationInventoryPendingSupplyAndPersonalTimers()
        {
            yield return SceneManager.LoadSceneAsync("Map01");
            yield return null;
            var command = Object.FindFirstObjectByType<UnitCommand>();
            var normal = command.GetComponent<FormationPanel>();
            if (normal != null) Object.Destroy(normal);
            yield return null;

            var panel = command.OpenDevelopmentRoster();
            var supply = Add(panel, DevelopmentRoleCatalog.LogisticsRoleId);
            var pyro = Add(panel, "pyro-specialist");
            var bio = Add(panel, "bio-enhanced-operative");
            var marksman = Add(panel, "designated-marksman");
            var infiltration = Add(panel, "infiltration-specialist");
            var energy = Add(panel, "advanced-weapons-specialist");
            var demolition = Add(panel, DevelopmentDemolition.RoleId);
            Train(supply, GrowthSkill.W, GrowthSkill.Training, GrowthSkill.Training);
            Train(pyro, GrowthSkill.W);
            Train(bio, GrowthSkill.E);
            Train(marksman, GrowthSkill.R);
            Train(infiltration, GrowthSkill.Training, GrowthSkill.Training);
            Train(energy, GrowthSkill.W);
            Assert.That(demolition.Invest(GrowthAttribute.Energy), Is.EqualTo(InvestmentResult.Applied));
            var item = new ItemInstance(ItemDefinition.Magazine);
            Assert.That(supply.Inventory.TryStore(item), Is.True);
            Assert.That(panel.Roster.Formation.SetLeader(marksman.Member), Is.True);
            Assert.That(panel.TryStartTraining(), Is.True);

            command.SelectDevelopmentMember(supply.Member);
            Assert.That(command.BeginDevelopmentSupply(GrowthSkill.W), Is.True);
            var landing = command.DevelopmentTrainingUnits[0].transform.position;
            Assert.That(command.ConfirmDevelopmentSupply(landing, new FirstItem()), Is.True);
            Assert.That(supply.UseSkill(GrowthSkill.Training), Is.EqualTo(SkillResult.Applied));
            Assert.That(pyro.UseSkill(GrowthSkill.W), Is.EqualTo(SkillResult.Applied));
            Assert.That(bio.UseSkill(GrowthSkill.E), Is.EqualTo(SkillResult.Applied));
            Assert.That(marksman.UseSkill(GrowthSkill.R), Is.EqualTo(SkillResult.Applied));
            Assert.That(infiltration.UseSkill(GrowthSkill.Training), Is.EqualTo(SkillResult.Applied));
            Assert.That(energy.UseSkill(GrowthSkill.W), Is.EqualTo(SkillResult.Applied));
            panel.Roster.Advance(1);
            double remaining = supply.Logistics.SupplyRemaining(supply.Clock);
            var invalid = command.CaptureDevelopmentCheckpoint();
            invalid.Members[1].Id = invalid.Members[0].Id;
            Assert.That(command.RestoreDevelopmentCheckpoint(invalid), Is.Null);
            Assert.That(command.DevelopmentSkillMember, Is.SameAs(supply));
            Assert.That(panel.SaveSessionCheckpoint(), Is.True);

            panel.Roster.Advance(9);
            command.AdvanceDevelopmentSupply();
            Assert.That(command.DevelopmentSupplies.Count, Is.EqualTo(3));
            Assert.That(command.TakeDevelopmentSupply(), Is.EqualTo(SupplyActionResult.Collected));
            Assert.That(pyro.Shield, Is.Zero);
            Assert.That(panel.LoadSessionCheckpoint(), Is.True);

            var roster = panel.Roster;
            DevelopmentRosterMember Restored(DevelopmentRosterMember before) =>
                roster.StateFor(roster.Formation.Members.Single(member => member.Id == before.Member.Id));
            Assert.That(roster.Formation.Leader.Id, Is.EqualTo(marksman.Member.Id));
            Assert.That(roster.Formation.Members.Count, Is.EqualTo(7));
            Assert.That(command.DevelopmentSkillMember, Is.SameAs(Restored(supply)));
            Assert.That(Restored(supply).Inventory.ReserveCount, Is.EqualTo(1));
            Assert.That(Restored(supply).Inventory.At(UnitInventory.ReserveSlot).InstanceId, Is.EqualTo(item.InstanceId));
            Assert.That(Restored(supply).Logistics.AutoTransferEnabled, Is.True);
            Assert.That(Restored(supply).Logistics.SupplyRemaining(0), Is.EqualTo(remaining).Within(.0001));
            Assert.That(Restored(pyro).Shield, Is.EqualTo(500));
            Assert.That(Restored(pyro).ReadSkill(GrowthSkill.W).Cooldown, Is.GreaterThan(80));
            Assert.That(Restored(bio).ReadSkill(GrowthSkill.E).Active, Is.True);
            Assert.That(Restored(infiltration).Concealed, Is.True);
            Assert.That(Restored(energy).ReadSkill(GrowthSkill.W).Active, Is.True);
            Assert.That(Restored(demolition).Energy, Is.EqualTo(275));
            Assert.That(Restored(demolition).Progression.AttributePoints, Is.Zero);
            Assert.That(command.DevelopmentSupplies, Is.Empty);
            roster.Advance(remaining + .01);
            command.AdvanceDevelopmentSupply();
            command.AdvanceDevelopmentSupply();
            Assert.That(command.DevelopmentSupplies.Count, Is.EqualTo(3));

            Assert.That(command.TakeDevelopmentSupply(), Is.EqualTo(SupplyActionResult.Collected));
            var remainingCrates = command.DevelopmentSupplies.Select(crate => crate.EntityId).ToArray();
            Assert.That(panel.SaveSessionCheckpoint(), Is.True);
            Assert.That(command.TakeDevelopmentSupply(), Is.EqualTo(SupplyActionResult.Collected));
            Assert.That(panel.LoadSessionCheckpoint(), Is.True);
            Assert.That(command.DevelopmentSupplies.Select(crate => crate.EntityId), Is.EqualTo(remainingCrates));
            Assert.That(command.DevelopmentSkillMember.Inventory.ReserveCount, Is.EqualTo(3));

            Object.Destroy(panel);
            yield return null;
        }

        private static DevelopmentRosterMember Add(DevelopmentRosterPanel panel, string id)
        {
            Assert.That(panel.Roster.Add(id), Is.EqualTo(FormationIssue.None));
            return panel.Roster.Selected;
        }

        private static void Train(DevelopmentRosterMember member, params GrowthSkill[] slots)
        {
            member.Progression.AwardExperience(3000);
            foreach (var slot in slots) Assert.That(member.Invest(slot), Is.EqualTo(InvestmentResult.Applied));
        }
    }
}
