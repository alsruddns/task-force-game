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
        public IEnumerator Map01SharedBasicSupplyPolicyKeepsWeightsAndNextRoundOnContinue()
        {
            float originalScale = Time.timeScale;
            string folder = System.IO.Path.Combine(System.IO.Path.GetTempPath(),
                "TaskForce-BasicSupplyPolicy-" + System.Guid.NewGuid().ToString("N"));
            var profile = new TraitProfile();
            var originalTables = new System.Collections.Generic.Dictionary<FarmPolicy, FarmPolicy.Entry[]>();
            UnitCommand.Map01RosterTestDirectoryOverride = folder;
            UnitCommand.SelectMap01RosterTest(false);
            try
            {
                yield return SceneManager.LoadSceneAsync("Map01");
                yield return null;
                var command = Object.FindFirstObjectByType<UnitCommand>();
                Configure(command.MinimapLayout.farming, "treatment", 3);
                Click("Toggle Map01 roster test");
                yield return null;
                yield return null;
                GameObject.Find("Team Name").GetComponent<UnityEngine.UI.InputField>().text = "Basic supply policy";
                Click("Map01 Test Add " + DevelopmentRoleCatalog.LogisticsRoleId);
                Click("Leader 1");
                Click("Start combat");
                yield return null;
                yield return null;

                command = Object.FindFirstObjectByType<UnitCommand>();
                var encounter = command.ActiveEncounter;
                Assert.That(encounter, Is.Not.Null);
                Assert.That(encounter.IsolatedRoleRoster, Is.True);
                var unit = command.SquadMembers.Single();
                command.GetComponent<UnitSelection>().SelectSingle(unit, false);
                Assert.That(command.InvestSkill(unit, GrowthSkill.W, 0), Is.EqualTo(InvestmentResult.Applied));
                Assert.That(Map01Probe.SetSupplyWeather(encounter, WeatherKind.Clear, 0), Is.True);
                var skill = ClassSkills.LogisticsBasicSupply;
                var target = new SkillTarget(unit.transform.position);
                Assert.That(command.UseSkill(unit, skill, target, false), Is.EqualTo(SkillResult.Preparing));
                Time.timeScale = 0;
                Assert.That(encounter.CaptureCheckpoint(out var before, isolatedRoster: true), Is.EqualTo(CheckpointStatus.Ok));
                string json = JsonUtility.ToJson(before);
                var pending = before.squad.members.Single().DeferredOrders.Single();
                Assert.That(pending.supplyQuantities.Single(row => row.id == "treatment").quantity, Is.EqualTo(3));
                Assert.That(before.entities.farm.basicSupplyWeights, Is.EqualTo(new[] { 1, 1, 93, 1, 1, 1, 1, 1 }));
                Assert.That(before.entities.supplies.Any(row => row.source == SupplySource.Farm &&
                    row.items[0].definition == "treatment" && row.generatedQuantity == 3),
                    Is.True);

                encounter.AdvanceFarm(210);
                Assert.That(encounter.CaptureCheckpoint(out var uninterrupted, isolatedRoster: true), Is.EqualTo(CheckpointStatus.Ok));

                yield return SceneManager.LoadSceneAsync("Map01");
                yield return null;
                command = Object.FindFirstObjectByType<UnitCommand>();
                Configure(command.MinimapLayout.farming, "energy", 4);
                var saved = MapMatchCheckpoint.DecodePayload(json);
                Assert.That(command.ResumeIsolatedRoleRoster(saved, profile), Is.EqualTo(CheckpointStatus.Ok));
                encounter = command.ActiveEncounter;
                Assert.That(encounter.Farming.BasicSupplies.Single(row => row.id == "treatment").weight, Is.EqualTo(93));
                Assert.That(encounter.Farming.BasicSupplies.Single(row => row.id == "treatment").quantity, Is.EqualTo(3));
                unit = command.SquadMembers.Single();
                Assert.That(skill.TryGetRank(1, out var rank), Is.True);
                Assert.That(encounter.TryPlanLogisticsSupply(unit, skill, target, rank, out var order), Is.True);
                Assert.That(order.SupplyQuantities.Single(row => row.id == "treatment").quantity, Is.EqualTo(3));
                Assert.That(order.SupplyQuantities.Single(row => row.id == "energy").quantity, Is.EqualTo(2));

                encounter.AdvanceFarm(210);
                encounter.AdvanceFarm(210);
                Assert.That(encounter.CaptureCheckpoint(out var continued, isolatedRoster: true), Is.EqualTo(CheckpointStatus.Ok));
                Assert.That(continued.entities.farm.cycles, Is.EqualTo(before.entities.farm.cycles + 1));
                Assert.That(continued.entities.farm.cycles, Is.EqualTo(uninterrupted.entities.farm.cycles));
                Assert.That(continued.entities.farm.choice, Is.EqualTo(uninterrupted.entities.farm.choice));
                Assert.That(continued.entities.farm.position, Is.EqualTo(uninterrupted.entities.farm.position));
                Assert.That(FarmCrates(continued), Is.EqualTo(FarmCrates(uninterrupted)));
                Assert.That(before.entities.supplies.Where(IsBasicRecovery).Select(row => row.id),
                    Is.SubsetOf(continued.entities.supplies.Where(IsBasicRecovery).Select(row => row.id)));

                var legacy = MapMatchCheckpoint.DecodePayload(json);
                legacy.entities.farm.basicSupplyWeights = null;
                var legacyFarm = encounter.Farming.RestorePreview(legacy.entities.farm);
                Assert.That(legacyFarm, Is.Not.Null);
                Assert.That(legacyFarm.BasicSupplies.Single(row => row.id == "treatment").weight, Is.EqualTo(20));
            }
            finally
            {
                foreach (var entry in originalTables) entry.Key.basicSupplies = entry.Value;
                Time.timeScale = originalScale;
                UnitCommand.SelectMap01RosterTest(false);
                UnitCommand.Map01RosterTestDirectoryOverride = null;
                if (System.IO.Directory.Exists(folder)) System.IO.Directory.Delete(folder, true);
            }

            void Configure(FarmPolicy policy, string preferred, int quantity)
            {
                originalTables.TryAdd(policy, policy.basicSupplies);
                policy.basicSupplies = FarmPolicy.ApprovedBasicSupplies.Select(entry => new FarmPolicy.Entry(entry.id,
                    entry.id == preferred ? 93 : 1, entry.id == preferred ? quantity : entry.quantity)).ToArray();
            }

            static void Click(string name) => GameObject.Find(name).GetComponent<UnityEngine.UI.Button>().onClick.Invoke();

            static bool IsBasicRecovery(SupplyCheckpoint row) => row.source == SupplySource.Farm &&
                row.items[0].definition is "treatment" or "infection-cure" or "energy" or "stamina";

            static (string, int, Vector3)[] FarmCrates(MapMatchCheckpoint checkpoint) => checkpoint.entities.supplies
                .Where(IsBasicRecovery)
                .OrderBy(row => row.position.x).ThenBy(row => row.position.z)
                .Select(row => (row.items[0].definition, row.generatedQuantity, row.position)).ToArray();
        }

        [UnityTest]
        public IEnumerator ReservedSuppliesKeepTheirQuantitiesAcrossBalanceChanges()
        {
            float previousScale = Time.timeScale;
            var flare = FarmPolicy.ApprovedSpecialSupplies.Single(entry => entry.id == "flare");
            int approvedFlare = flare.quantity;
            var basicChanges = new System.Collections.Generic.List<(FarmPolicy.Entry Entry, int Quantity)>();
            UnitCommand command = null;
            try
            {
                yield return SceneManager.LoadSceneAsync("Map01");
                yield return null;
                command = Object.FindFirstObjectByType<UnitCommand>();
                Object.Destroy(command.GetComponent<FormationPanel>());
                yield return null;
                var panel = command.OpenDevelopmentRoster(expandedRoster: true);
                Assert.That(panel.Roster.Add(DevelopmentRoleCatalog.LogisticsRoleId), Is.EqualTo(FormationIssue.None));
                Assert.That(panel.Roster.Selected.Invest(GrowthSkill.E), Is.EqualTo(InvestmentResult.Applied));
                Assert.That(panel.TryStartTraining(), Is.True);
                var point = command.DevelopmentTrainingUnits.Single().transform.position;
                Assert.That(command.BeginDevelopmentSupply(GrowthSkill.E), Is.True);
                Assert.That(command.ConfirmDevelopmentSupply(point, new FixedPick(30)), Is.True);
                panel.Roster.Advance(2);

                byte[] encoded = DevelopmentTrainingStore.Encode(command.CaptureDevelopmentCheckpoint());
                var savedQa = DevelopmentTrainingStore.Decode(encoded);
                var originalQa = savedQa.Members.Single().Logistics.Pending;
                Assert.That(originalQa.Contents, Is.EqualTo(new[] { ("flare", approvedFlare), ("flare", approvedFlare) }));
                flare.quantity = approvedFlare + 1;
                var legacyQa = DevelopmentTrainingStore.Decode(encoded);
                legacyQa.Members.Single().Logistics.Pending.Quantities = null;
                Assert.That(command.CanResumeDevelopmentCheckpoint(legacyQa), Is.False);
                var invalidQa = DevelopmentTrainingStore.Decode(encoded);
                invalidQa.Members.Single().Logistics.Pending.Contents[0] = ("flare", flare.quantity);
                Assert.That(command.CanResumeDevelopmentCheckpoint(invalidQa), Is.False);
                Assert.That(panel.RestoreTrainingCheckpoint(savedQa), Is.True);
                var qaMember = command.DevelopmentSkillMember;
                Assert.That(qaMember.Energy, Is.EqualTo(savedQa.Members.Single().Logistics.Energy));
                Assert.That(qaMember.Logistics.SupplyRemaining(panel.Roster.Clock), Is.EqualTo(originalQa.Remaining));
                panel.Roster.Advance(originalQa.Remaining - .01);
                command.AdvanceDevelopmentSupply();
                Assert.That(command.DevelopmentSupplies, Is.Empty);
                panel.Roster.Advance(.02);
                command.AdvanceDevelopmentSupply();
                command.AdvanceDevelopmentSupply();
                Assert.That(command.DevelopmentSupplies.Select(crate => (crate.MarkerItem.Definition.Id, crate.ItemCount)),
                    Is.EqualTo(originalQa.Contents));
                Assert.That(command.DevelopmentSupplies.All(crate => Vector3.Distance(crate.Position, originalQa.Landing) < .1), Is.True);
                Assert.That(qaMember.Energy, Is.EqualTo(savedQa.Members.Single().Logistics.Energy - 70).Within(.01));
                Assert.That(qaMember.Logistics.SupplyCooldown(GrowthSkill.E, panel.Roster.Clock), Is.EqualTo(180).Within(.01));
                command.CloseDevelopmentRoster();

                yield return SceneManager.LoadSceneAsync("Map01");
                yield return null;
                command = Object.FindFirstObjectByType<UnitCommand>();
                var profile = new TraitProfile();
                Assert.That(command.DeployIsolatedRoleRoster(new[] { DevelopmentRoleCatalog.LogisticsRoleId }, 0, profile), Is.True);
                yield return null;
                var encounter = command.ActiveEncounter;
                var unit = command.SquadMembers.Single();
                command.GetComponent<UnitSelection>().SelectSingle(unit, false);
                unit.Progression.AwardExperience(10000);
                Assert.That(command.InvestSkill(unit, GrowthSkill.W, 0), Is.EqualTo(InvestmentResult.Applied));
                Assert.That(Map01Probe.SetSupplyWeather(encounter, WeatherKind.Clear, 0), Is.True);
                point = unit.transform.position;
                Assert.That(command.UseSkill(unit, ClassSkills.LogisticsBasicSupply, new SkillTarget(point), false),
                    Is.EqualTo(SkillResult.Preparing));
                Time.timeScale = 0;
                Assert.That(encounter.CaptureCheckpoint(out var checkpoint, isolatedRoster: true), Is.EqualTo(CheckpointStatus.Ok));
                string json = JsonUtility.ToJson(checkpoint);
                var savedMatch = MapMatchCheckpoint.DecodePayload(json);
                var originalMatch = savedMatch.squad.members.Single().DeferredOrders.Single();
                foreach (var id in originalMatch.supplyBundles.Select(bundle => bundle.id).Distinct())
                {
                    var entry = FarmPolicy.ApprovedBasicSupplies.Single(row => row.id == id);
                    basicChanges.Add((entry, entry.quantity));
                    entry.quantity++;
                }

                var legacyMatch = MapMatchCheckpoint.DecodePayload(json);
                legacyMatch.squad.members.Single().DeferredOrders.Single().supplyQuantities = null;
                Assert.That(legacyMatch.Validate(isolatedRoster: true), Is.EqualTo(CheckpointStatus.Corrupt));
                yield return SceneManager.LoadSceneAsync("Map01");
                yield return null;
                command = Object.FindFirstObjectByType<UnitCommand>();
                Assert.That(command.ResumeIsolatedRoleRoster(savedMatch, profile), Is.EqualTo(CheckpointStatus.Ok));
                unit = command.SquadMembers.Single();
                var actor = unit.GetComponent<Combatant>();
                double now = Time.timeAsDouble;
                Assert.That(unit.SkillOrders.TrySupplyPreview(now, out var landing, out double remaining), Is.True);
                Assert.That(landing, Is.EqualTo(originalMatch.point));
                Assert.That(remaining, Is.EqualTo(originalMatch.remaining).Within(.01));
                unit.SkillOrders.Advance(now + remaining - .01);
                Assert.That(command.ActiveEncounter.SupplyCrates.Any(crate => crate.Source == SupplySource.RadioSupport), Is.False);
                Assert.That(actor.Energy, Is.EqualTo(savedMatch.squad.members.Single().energy).Within(.01));
                unit.SkillOrders.Advance(now + remaining + .01);
                unit.SkillOrders.Advance(now + remaining + .02);
                var delivered = command.ActiveEncounter.SupplyCrates.Where(crate => crate.Source == SupplySource.RadioSupport).ToArray();
                Assert.That(delivered.Select(crate => (crate.MarkerItem.Definition.Id, crate.ItemCount)),
                    Is.EqualTo(originalMatch.supplyBundles.Select(bundle => (bundle.id, bundle.quantity))));
                Assert.That(delivered.All(crate => Vector3.Distance(crate.Position, landing) < .1), Is.True);
                Assert.That(actor.Energy, Is.EqualTo(savedMatch.squad.members.Single().energy - 60).Within(.01));
                Assert.That(unit.SkillOrders.Read(ClassSkills.LogisticsBasicSupply, now + remaining + .02).Seconds, Is.EqualTo(180).Within(.02));
                var changed = basicChanges[0];
                int ticket = FarmPolicy.ApprovedBasicSupplies.TakeWhile(entry => entry != changed.Entry).Sum(entry => entry.weight);
                var newOrder = LogisticsSupplyBundle.Roll(GrowthSkill.W, new FixedPick(ticket), out var newQuantities);
                Assert.That(LogisticsSupplyBundle.Valid(GrowthSkill.W, newOrder, newQuantities), Is.True);
                Assert.That(newOrder.All(bundle => bundle.id == changed.Entry.id &&
                    bundle.quantity == changed.Quantity + 1), Is.True);
            }
            finally
            {
                flare.quantity = approvedFlare;
                foreach (var (entry, quantity) in basicChanges) entry.quantity = quantity;
                command?.EndDevelopmentTraining();
                Time.timeScale = previousScale;
            }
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
