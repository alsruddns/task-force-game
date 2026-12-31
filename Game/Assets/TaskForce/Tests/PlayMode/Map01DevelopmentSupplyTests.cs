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
        public IEnumerator InactiveSupplierCannotDeliverAStoredOrderWhileAnotherDeliveryContinues()
        {
            float previousScale = Time.timeScale;
            yield return SceneManager.LoadSceneAsync("Map01");
            yield return null;
            var command = Object.FindFirstObjectByType<UnitCommand>();
            var normal = command.GetComponent<FormationPanel>();
            if (normal != null) Object.Destroy(normal);
            yield return null;
            var panel = command.OpenDevelopmentRoster();
            try
            {
                var supplier = AddSupplier();
                var other = AddSupplier();
                Assert.That(panel.TryStartTraining(), Is.True);
                var weather = command.TrainingEnvironment.Weather.Snapshot;
                weather.options.fixedKind = WeatherKind.Gust;
                weather.options.fixedLevel = 1;
                Assert.That(command.TrainingEnvironment.Weather.TryRestore(weather), Is.True);
                Request(supplier, 45); // Treatment.
                Request(other, 65); // Infection-cure item.

                double energy = supplier.Energy;
                int supplierId = supplier.Member.Id;
                int otherId = other.Member.Id;
                var beforeLoss = command.CaptureDevelopmentCheckpoint();
                var valid = beforeLoss.Members.Single(row => row.Id == otherId).Logistics.Pending;
                Assert.That(valid.Contents, Is.EqualTo(new[] { ("infection-cure", 2), ("infection-cure", 2), ("infection-cure", 2) }));

                supplier.Logistics.ApplyResolvedHealthLoss(supplier.Health);
                Assert.That(supplier.Logistics.SupplyPending, Is.False);
                Assert.That(supplier.Logistics.SpendableEnergy, Is.EqualTo(energy));
                Assert.That(command.CaptureDevelopmentCheckpoint().Members.Single(row => row.Id == supplierId).Logistics.Pending, Is.Null);

                // Earlier builds could save the original order alongside an inactive owner.
                beforeLoss.Members.Single(row => row.Id == supplierId).Logistics.Health = 0;
                beforeLoss.Paused = true;
                var restored = command.RestoreDevelopmentCheckpoint(beforeLoss);
                Assert.That(restored, Is.Not.Null);
                supplier = restored.StateFor(restored.Formation.Members.Single(member => member.Id == supplierId));
                other = restored.StateFor(restored.Formation.Members.Single(member => member.Id == otherId));
                Assert.That(supplier.Logistics.SupplyPending, Is.False);
                Assert.That(supplier.Logistics.SupplyCooldown(GrowthSkill.W, supplier.Clock), Is.Zero);
                weather = command.TrainingEnvironment.Weather.Snapshot;
                weather.options.fixedKind = WeatherKind.Clear;
                weather.options.fixedLevel = 0;
                Assert.That(command.TrainingEnvironment.Weather.TryRestore(weather), Is.True);
                command.AdvanceDevelopmentSupply();
                var pending = other.Logistics.Capture(other.Clock).Pending;
                Assert.That(pending.Landing, Is.EqualTo(valid.Landing));
                Assert.That(pending.Contents, Is.EqualTo(valid.Contents));
                Assert.That(pending.Remaining, Is.EqualTo(valid.Remaining));
                Assert.That(command.DevelopmentSupplies, Is.Empty);

                Time.timeScale = previousScale;
                restored.Advance(valid.Remaining - .01);
                command.AdvanceDevelopmentSupply();
                Assert.That(command.DevelopmentSupplies, Is.Empty);
                restored.Advance(.02);
                command.AdvanceDevelopmentSupply();
                command.AdvanceDevelopmentSupply();
                Assert.That(command.DevelopmentSupplies.Count, Is.EqualTo(3));
                Assert.That(command.DevelopmentSupplies.All(crate => crate.Position == valid.Landing &&
                    crate.MarkerItem.Definition.Id == "infection-cure" && crate.ItemCount == 2), Is.True);
                Assert.That(supplier.Energy, Is.EqualTo(energy));
                Assert.That(other.Energy, Is.EqualTo(other.MaximumEnergy - 60));
                Assert.That(other.Logistics.SupplyCooldown(GrowthSkill.W, other.Clock), Is.EqualTo(180));

                DevelopmentRosterMember AddSupplier()
                {
                    Assert.That(panel.Roster.Add(DevelopmentRoleCatalog.LogisticsRoleId), Is.EqualTo(FormationIssue.None));
                    var member = panel.Roster.Selected;
                    Assert.That(member.Invest(GrowthSkill.W), Is.EqualTo(InvestmentResult.Applied));
                    return member;
                }

                void Request(DevelopmentRosterMember member, int ticket)
                {
                    var unit = command.DevelopmentTrainingUnits.Single(candidate => candidate.DeploymentMember == member.Member);
                    Assert.That(Map01Probe.InstallationResumeFixture.WarpForPlacement(unit, Map01Probe.CampfirePad, Vector3.back), Is.True);
                    command.SelectDevelopmentMember(member.Member, focusCamera: false);
                    Assert.That(command.BeginDevelopmentSupply(GrowthSkill.W), Is.True);
                    bool accepted = false;
                    for (int yaw = 0; yaw < 360 && !accepted; yaw += 90)
                        accepted = command.ConfirmDevelopmentSupply(Map01Probe.CampfirePad, new FixedPick(ticket), yaw);
                    Assert.That(accepted, Is.True);
                }
            }
            finally
            {
                command.EndDevelopmentTraining();
                Object.Destroy(panel);
                Time.timeScale = previousScale;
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
