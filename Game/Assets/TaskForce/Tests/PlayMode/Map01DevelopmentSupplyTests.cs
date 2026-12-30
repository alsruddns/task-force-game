using System.Collections;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace TaskForce.Rts.Tests
{
    public sealed class Map01DevelopmentSupplyTests
    {
        private sealed class FixedPick : System.Random
        {
            private readonly int ticket;
            internal FixedPick(int ticket) => this.ticket = ticket;
            public override int Next(int maxValue) => ticket;
        }

        [UnityTest]
        public IEnumerator SupplyCheckpointRejectsAnInBoundsWaterLandingAndKeepsTheValidPoint()
        {
            yield return SceneManager.LoadSceneAsync("Map01");
            yield return null;
            var command = Object.FindFirstObjectByType<UnitCommand>();
            var normal = command.GetComponent<FormationPanel>();
            if (normal != null) Object.Destroy(normal);
            yield return null;

            var panel = command.OpenDevelopmentRoster();
            try
            {
                Assert.That(panel.Roster.Add(DevelopmentRoleCatalog.LogisticsRoleId), Is.EqualTo(FormationIssue.None));
                var member = panel.Roster.Selected;
                Assert.That(member.Invest(GrowthSkill.W), Is.EqualTo(InvestmentResult.Applied));
                Assert.That(panel.TryStartTraining(), Is.True);
                var point = command.DevelopmentTrainingUnits.Single().transform.position;
                Assert.That(command.BeginDevelopmentSupply(GrowthSkill.W), Is.True);
                Assert.That(command.ConfirmDevelopmentSupply(point, new FixedPick(0)), Is.True);

                var saved = command.CaptureDevelopmentCheckpoint();
                var validOrder = saved.Members.Single().Logistics.Pending;
                Assert.That(validOrder, Is.Not.Null);
                var placement = new MapSupplyPlacement(command.MinimapLayout);
                Assert.That(placement.TryResolveLanding(validOrder.Landing, out _), Is.True);
                Assert.That(command.CanResumeDevelopmentCheckpoint(saved), Is.True);

                var invalid = command.CaptureDevelopmentCheckpoint();
                var water = new Vector3(-1000, 0, 180);
                Assert.That(command.MinimapLayout.Bounds.Contains(MapRoute.Flat(water)), Is.True);
                Assert.That(placement.TryResolveLanding(water, out _), Is.False);
                invalid.Members.Single().Logistics.Pending.Landing = water;
                Assert.That(command.CanResumeDevelopmentCheckpoint(invalid), Is.False);
                Assert.That(command.RestoreDevelopmentCheckpoint(invalid), Is.Null);
                Assert.That(command.CaptureDevelopmentCheckpoint().Members.Single().Logistics.Pending.Landing,
                    Is.EqualTo(validOrder.Landing));
                Assert.That(command.DevelopmentSkillMember.Energy, Is.EqualTo(member.Energy));

                Assert.That(command.RestoreDevelopmentCheckpoint(saved), Is.Not.Null);
                var restored = command.CaptureDevelopmentCheckpoint().Members.Single().Logistics.Pending;
                Assert.That(restored.Landing, Is.EqualTo(validOrder.Landing));
                Assert.That(restored.Contents, Is.EqualTo(validOrder.Contents));
                Assert.That(restored.Remaining, Is.EqualTo(validOrder.Remaining));
                Assert.That(command.ActiveEncounter, Is.Null);
            }
            finally
            {
                command.EndDevelopmentTraining();
                Object.Destroy(panel);
            }
        }

        [UnityTest]
        public IEnumerator SupplyCommandsDeliverAndTransferExistingInventoryAfterValidation()
        {
            yield return SceneManager.LoadSceneAsync("Map01");
            yield return null;
            var command = Object.FindFirstObjectByType<UnitCommand>();
            var normal = command.GetComponent<FormationPanel>();
            if (normal != null) Object.Destroy(normal);
            yield return null;

            var panel = command.OpenDevelopmentRoster();
            Assert.That(panel.Roster.Add(DevelopmentRoleCatalog.LogisticsRoleId), Is.EqualTo(FormationIssue.None));
            var logistics = panel.Roster.Selected;
            logistics.Progression.AwardExperience(1000);
            foreach (var slot in new[] { GrowthSkill.W, GrowthSkill.E, GrowthSkill.Training, GrowthSkill.Training })
                Assert.That(logistics.Invest(slot), Is.EqualTo(InvestmentResult.Applied));
            Assert.That(panel.Roster.Add("bio-enhanced-operative"), Is.EqualTo(FormationIssue.None));
            var receiver = panel.Roster.Selected;
            Assert.That(panel.TryStartTraining(), Is.True);
            command.SelectDevelopmentMember(logistics.Member);
            var point = command.DevelopmentTrainingUnits[0].transform.position;

            Assert.That(command.ReadDevelopmentSkillInput(false, false, GrowthSkill.W), Is.True);
            Assert.That(command.DevelopmentSupplyAiming, Is.True);
            Assert.That(command.ConfirmDevelopmentSupply(point + Vector3.forward * 301, new FixedPick(0)), Is.False);
            Assert.That(command.ConfirmDevelopmentSupply(point, new FixedPick(0)), Is.True);
            Assert.That(command.ConfirmDevelopmentSupply(point, new FixedPick(0)), Is.False);
            Assert.That(command.CancelDevelopmentSupply(), Is.True);
            panel.Roster.Advance(5);
            command.AdvanceDevelopmentSupply();
            Assert.That(command.DevelopmentSupplies, Is.Empty);
            Assert.That(logistics.Energy, Is.EqualTo(250));

            Assert.That(command.BeginDevelopmentSupply(GrowthSkill.W), Is.True);
            Assert.That(command.ConfirmDevelopmentSupply(point, new FixedPick(0)), Is.True);
            panel.Roster.Advance(4.9);
            command.AdvanceDevelopmentSupply();
            Assert.That(command.DevelopmentSupplies, Is.Empty);
            panel.Roster.Advance(.11);
            command.AdvanceDevelopmentSupply();
            command.AdvanceDevelopmentSupply();
            Assert.That(command.DevelopmentSupplies.Count, Is.EqualTo(3));
            Assert.That(command.DevelopmentSupplies.All(crate => crate.ItemCount == 2), Is.True);
            Assert.That(logistics.Energy, Is.EqualTo(190));
            Assert.That(logistics.ReadSkill(GrowthSkill.W).Cooldown, Is.EqualTo(180).Within(.0001));
            for (int attempt = 0; attempt < 3; attempt++)
                Assert.That(command.TakeDevelopmentSupply(), Is.EqualTo(SupplyActionResult.Collected));
            Assert.That(command.TakeDevelopmentSupply(), Is.EqualTo(SupplyActionResult.NoCrateInRange));
            Assert.That(logistics.Inventory.ReserveCount, Is.EqualTo(6));
            Assert.That(receiver.Inventory.ReserveCount, Is.Zero);

            yield return null;
            Assert.That(command.ReadDevelopmentSkillInput(false, false, GrowthSkill.Training), Is.True);
            Assert.That(logistics.Logistics.AutoTransferEnabled, Is.True);
            panel.Roster.Advance(1);
            command.AdvanceDevelopmentSupply();
            command.AdvanceDevelopmentSupply();
            Assert.That(logistics.Inventory.ReserveCount, Is.EqualTo(5));
            Assert.That(receiver.Inventory.ReserveCount, Is.EqualTo(1));

            Assert.That(command.BeginDevelopmentSupply(GrowthSkill.E), Is.True);
            Assert.That(command.ConfirmDevelopmentSupply(point, new FixedPick(95)), Is.True);
            double before = logistics.Energy;
            panel.Roster.Advance(5);
            command.AdvanceDevelopmentSupply();
            Assert.That(logistics.Energy, Is.EqualTo(before + 2.5 - 70).Within(.001));
            Assert.That(command.DevelopmentSupplies.Count, Is.EqualTo(2));
            Assert.That(command.DevelopmentSupplies.All(crate => crate.MarkerItem.Definition.Id == "fuel"), Is.True);
            Assert.That(command.ActiveEncounter, Is.Null);

            Object.Destroy(panel);
            yield return null;
        }
    }
}
