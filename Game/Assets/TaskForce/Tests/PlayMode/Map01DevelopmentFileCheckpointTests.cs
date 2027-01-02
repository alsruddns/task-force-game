using System.Collections;
using System.IO;
using System.Linq;
using System.Security.Cryptography;
using System.Text;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace TaskForce.Rts.Tests
{
    public sealed class Map01DevelopmentFileCheckpointTests
    {
        [UnityTest]
        public IEnumerator TrainingFileRestoresDroppedRecoveryStackWithBothSupplyBonuses()
        {
            float previousScale = Time.timeScale;
            string folder = Path.Combine(Path.GetTempPath(), "tf-training-recovery-stack-" + System.Guid.NewGuid().ToString("N"));
            var store = new DevelopmentTrainingStore(folder);
            yield return SceneManager.LoadSceneAsync("Map01");
            yield return null;
            var command = Object.FindFirstObjectByType<UnitCommand>();
            Object.Destroy(command.GetComponent<FormationPanel>());
            yield return null;
            var panel = command.OpenDevelopmentRoster(expandedRoster: true);
            try
            {
                Assert.That(panel.Roster.Add(DevelopmentRoleCatalog.LogisticsRoleId), Is.EqualTo(FormationIssue.None));
                var member = panel.Roster.Selected;
                Assert.That(panel.Roster.SetDevelopmentTrait(member, 0, CommonTrait.SupplyManagement), Is.True);
                Assert.That(panel.TryStartTraining(), Is.True);
                member.Progression.AwardExperience(3000);
                for (int rank = 0; rank < 4; rank++)
                    Assert.That(member.Invest(GrowthSkill.Q), Is.EqualTo(InvestmentResult.Applied));

                var energy = InventoryCatalog.FindPickup("energy");
                int stackLimit = member.Inventory.GeneralStackLimit(energy);
                Assert.That(stackLimit, Is.EqualTo(energy.StackLimit + 3));
                var stack = Enumerable.Range(0, stackLimit).Select(_ => new ItemInstance(energy)).ToArray();
                Assert.That(member.Inventory.TryReceiveLoose(stack), Is.True);
                int slot = Enumerable.Range(0, UnitInventory.GeneralSlots)
                    .Single(index => member.Inventory.At(index)?.Definition.Id == energy.Id);
                Assert.That(member.Inventory.Quantity(slot), Is.EqualTo(stackLimit));
                Assert.That(command.DropDevelopmentItem(slot, stackLimit, member.Inventory.At(slot).InstanceId), Is.True);
                var dropped = panel.Roster.DroppedGear.Single();
                string file = panel.ExportTrainingCheckpoint(store);
                Assert.That(file, Is.Not.Null);
                Assert.That(panel.ImportTrainingCheckpoint(store, file), Is.True);

                var restored = panel.Roster.DroppedGear.Single();
                Assert.That(restored.EntityId, Is.EqualTo(dropped.EntityId));
                Assert.That(restored.ItemCount, Is.EqualTo(stackLimit));
                member = panel.Roster.Selected;
                Assert.That(restored.TakeLoose(member.Inventory, allowPartial: false), Is.EqualTo(SupplyActionResult.Collected));
                var received = Enumerable.Range(0, UnitInventory.GeneralSlots).SelectMany(member.Inventory.ItemsAt);
                Assert.That(received.Where(item => item.Definition.Id == energy.Id).Select(item => item.InstanceId),
                    Is.EquivalentTo(stack.Select(item => item.InstanceId)));
            }
            finally
            {
                command.EndDevelopmentTraining();
                Object.Destroy(panel);
                Time.timeScale = previousScale;
                if (Directory.Exists(folder)) Directory.Delete(folder, true);
            }
        }

        [UnityTest]
        public IEnumerator TrainingFileRestoresAnActiveWalkButNotAnArrivedWalk()
        {
            float previousScale = Time.timeScale;
            string folder = Path.Combine(Path.GetTempPath(), "tf-training-walk-" + System.Guid.NewGuid().ToString("N"));
            var store = new DevelopmentTrainingStore(folder);
            yield return SceneManager.LoadSceneAsync("Map01");
            yield return null;
            var command = Object.FindFirstObjectByType<UnitCommand>();
            Object.Destroy(command.GetComponent<FormationPanel>());
            yield return null;
            var panel = command.OpenDevelopmentRoster(expandedRoster: true);
            try
            {
                Assert.That(panel.Roster.Add(ClassSkills.Rifleman), Is.EqualTo(FormationIssue.None));
                Assert.That(panel.Roster.Add(ClassSkills.Medic), Is.EqualTo(FormationIssue.None));
                Assert.That(panel.TryStartTraining(), Is.True);
                var layout = command.MinimapLayout;
                var heading = (layout.timingEnd - layout.timingStart).normalized;
                var first = command.DevelopmentTrainingUnits[0];
                var second = command.DevelopmentTrainingUnits[1];
                Assert.That(Map01Probe.TryCalibrationGround(first.Navigation, layout.timingStart, out var origin), Is.True);
                Assert.That(first.Navigation.Agent.Warp(origin), Is.True);
                var selection = command.GetComponent<UnitSelection>();
                selection.SelectSingle(first, false);
                Assert.That(command.MoveSelected(origin + heading * 8).MovedCount, Is.EqualTo(1));

                float deadline = Time.time + 5;
                while ((!first.Navigation.PathFinished(out bool reached) || !reached ||
                    first.Navigation.Agent.velocity.sqrMagnitude > 0) && Time.time < deadline)
                    yield return null;
                Assert.That(first.Navigation.PathFinished(out bool arrived) && arrived, Is.True);
                Assert.That(first.Navigation.Agent.velocity.sqrMagnitude, Is.Zero);
                Assert.That(first.Navigation.HasDestination, Is.True, "The settled agent still holds the destination.");
                var arrivedPosition = first.transform.position;

                Assert.That(second.Navigation.Agent.Warp(origin + heading * 12), Is.True);
                selection.SelectSingle(second, false);
                Assert.That(command.MoveSelected(origin + heading * 45).MovedCount, Is.EqualTo(1));
                var activeDestination = second.Navigation.Destination;
                Assert.That(second.Navigation.PathFinished(out _), Is.False);

                string file = panel.ExportTrainingCheckpoint(store);
                Assert.That(file, Is.Not.Null);
                var saved = store.Import(file);
                Assert.That(saved.Members[0].Moving, Is.False);
                Assert.That(saved.Members[0].AutomaticPickupTravel, Is.False);
                Assert.That(saved.Members[1].Moving, Is.True);
                Assert.That(saved.Members[1].Destination, Is.EqualTo(activeDestination));

                Assert.That(panel.ImportTrainingCheckpoint(store, file), Is.True);
                first = command.DevelopmentTrainingUnits[0];
                second = command.DevelopmentTrainingUnits[1];
                Assert.That(first.Navigation.HasDestination, Is.False);
                Assert.That(Vector3.Distance(first.transform.position, arrivedPosition), Is.LessThan(.2f));
                Assert.That(second.Navigation.HasDestination, Is.True);
                Assert.That(second.Navigation.Destination, Is.EqualTo(activeDestination));
            }
            finally
            {
                command.EndDevelopmentTraining();
                Object.Destroy(panel);
                Time.timeScale = previousScale;
                if (Directory.Exists(folder)) Directory.Delete(folder, true);
            }
        }

        [UnityTest]
        public IEnumerator ChangedSupplyQuantitiesKeepSavedBundleHistory()
        {
            var farmTreatment = FarmPolicy.ApprovedBasicSupplies.Single(entry => entry.id == "treatment");
            var initial = ApprovedCommonTraits.Find(CommonTrait.InitialSupplies).values;
            const int initialTreatmentIndex = 2, initialBoxIndex = 1;
            int approvedFarm = farmTreatment.quantity;
            float approvedInitial = initial[initialTreatmentIndex], approvedBox = initial[initialBoxIndex];
            var folder = Path.Combine(Path.GetTempPath(), "tf-supply-quantity-" + System.Guid.NewGuid().ToString("N"));
            var store = new DevelopmentTrainingStore(folder);
            yield return SceneManager.LoadSceneAsync("Map01");
            yield return null;
            var command = Object.FindFirstObjectByType<UnitCommand>();
            Object.Destroy(command.GetComponent<FormationPanel>());
            yield return null;
            var panel = command.OpenDevelopmentRoster(expandedRoster: true);
            try
            {
                farmTreatment.quantity = 3;
                initial[initialTreatmentIndex] = 2;
                var farm = new FarmSession(new FarmPolicy(), 1, 31, approvedBasicSupply: true);
                var farmSaved = farm.Capture(new CheckpointRandom(17));
                Assert.That(panel.Roster.Add(DevelopmentRoleCatalog.LogisticsRoleId), Is.EqualTo(FormationIssue.None));
                var member = panel.Roster.Selected;
                Assert.That(panel.Roster.SetDevelopmentTrait(member, 0, CommonTrait.InitialSupplies), Is.True);
                Assert.That(panel.TryStartTraining(), Is.True);
                var dropped = new ItemInstance(InventoryCatalog.FindPickup("energy"));
                Assert.That(member.Inventory.TryStore(dropped), Is.True);
                Assert.That(command.DropDevelopmentItem(0, 1, dropped.InstanceId), Is.True);
                panel.Roster.Advance(630);
                var scheduled = panel.Roster.ScheduledSupplies.First(crate => crate.MarkerItem.Definition.Id == "treatment");
                Assert.That(scheduled.ItemCount, Is.EqualTo(3));
                var reward = panel.Roster.TrainingSupplies.Single(crate => crate.MarkerItem.Definition.Id == "treatment");
                var item = reward.MarkerItem;
                for (int i = 0; i < member.Inventory.Capacity * item.Definition.StackLimit - 1; i++)
                    Assert.That(member.Inventory.TryStore(new ItemInstance(item.Definition)), Is.True);
                Assert.That(reward.TakeLoose(member.Inventory, allowPartial: true), Is.EqualTo(SupplyActionResult.Collected));
                Assert.That(reward.ItemCount, Is.EqualTo(1));
                var remainingItem = reward.MarkerItem;
                var saved = command.CaptureDevelopmentCheckpoint();
                var legacy = DevelopmentTrainingStore.Decode(DevelopmentTrainingStore.Encode(saved));
                legacy.SupplySchedule.Rolls.bundleQuantities = null;
                foreach (var row in legacy.Supplies.Concat(legacy.ScheduledSupplies).Concat(legacy.DroppedGear))
                {
                    row.generatedQuantity = 0;
                    row.initialBoxCount = 0;
                }
                Assert.That(command.CanResumeDevelopmentCheckpoint(legacy), Is.True);
                string file = panel.ExportTrainingCheckpoint(store);
                Assert.That(file, Is.Not.Null);
                Assert.That(store.Import(file).Supplies.Single(row => row.id == reward.EntityId.ToString("N")).generatedQuantity,
                    Is.EqualTo(2));

                farmTreatment.quantity = 1;
                initial[initialTreatmentIndex] = 1;
                initial[initialBoxIndex] = 14;
                Assert.That(command.CanResumeDevelopmentCheckpoint(legacy), Is.False, "A legacy quantity cannot be inferred after tuning.");
                var malformed = store.Import(file);
                malformed.Supplies.Single(row => row.id == reward.EntityId.ToString("N")).generatedQuantity = 1;
                Assert.That(command.CanResumeDevelopmentCheckpoint(malformed), Is.False);
                Assert.That(panel.ImportTrainingCheckpoint(store, file), Is.True);

                var restored = panel.Roster.TrainingSupplies.Single(crate => crate.EntityId == reward.EntityId);
                Assert.That(restored.Revision, Is.EqualTo(reward.Revision));
                Assert.That(restored.MarkerItem.InstanceId, Is.EqualTo(remainingItem.InstanceId));
                var inventory = panel.Roster.Selected.Inventory;
                var owned = Enumerable.Range(0, inventory.Capacity).SelectMany(inventory.ItemsAt)
                    .Single(entry => entry.InstanceId == item.InstanceId);
                Assert.That(owned.Owner, Is.SameAs(inventory));
                Assert.That(panel.Roster.TrainingSupplies.Single(crate => crate.MarkerItem.Definition.Id == "ammo.box")
                    .MarkerItem.BoxCount, Is.EqualTo(approvedBox));
                Assert.That(panel.Roster.ScheduledSupplies.Single(crate => crate.EntityId == scheduled.EntityId)
                    .MarkerItem.InstanceId, Is.EqualTo(scheduled.MarkerItem.InstanceId));
                Assert.That(panel.Roster.DroppedGear.Any(crate => crate.MarkerItem.InstanceId == dropped.InstanceId), Is.True);
                var existing = panel.Roster.ScheduledSupplies.Select(crate => crate.EntityId).ToHashSet();
                panel.Roster.Advance(630);
                var newTreatment = panel.Roster.ScheduledSupplies.Where(crate => !existing.Contains(crate.EntityId) &&
                    crate.MarkerItem.Definition.Id == "treatment").ToArray();
                Assert.That(newTreatment, Is.Not.Empty);
                Assert.That(newTreatment.All(crate => crate.ItemCount == 3), Is.True);

                var restoredFarm = new FarmSession(new FarmPolicy(), 1, 31, approvedBasicSupply: true).RestorePreview(farmSaved);
                Assert.That(restoredFarm, Is.Not.Null);
                Assert.That(TreatmentQuantities(restoredFarm), Is.All.EqualTo(3));
                Assert.That(TreatmentQuantities(new FarmSession(new FarmPolicy(), 1, 31, approvedBasicSupply: true)),
                    Is.All.EqualTo(1));
            }
            finally
            {
                farmTreatment.quantity = approvedFarm;
                initial[initialTreatmentIndex] = approvedInitial;
                initial[initialBoxIndex] = approvedBox;
                command.EndDevelopmentTraining();
                Object.Destroy(panel);
                if (Directory.Exists(folder)) Directory.Delete(folder, true);
            }

            static int[] TreatmentQuantities(FarmSession farm)
            {
                var observed = new System.Collections.Generic.List<int>();
                farm.Advance(0, (roll, _, _) =>
                {
                    if (roll.Category == "treatment") observed.Add(roll.Quantity);
                    return null;
                }, (_, _) => FarmPlacement.Unsupported);
                Assert.That(observed, Is.Not.Empty);
                return observed.ToArray();
            }
        }

        [UnityTest]
        public IEnumerator FileResumeChecksActualSupplyFloorsBeforeReplacingTheLiveRoster()
        {
            yield return SceneManager.LoadSceneAsync("Map01Floors");
            yield return null;
            var command = Object.FindFirstObjectByType<UnitCommand>();
            Object.Destroy(command.GetComponent<FormationPanel>());
            yield return null;
            var folder = Path.Combine(Path.GetTempPath(), "tf-qa-floor-" + System.Guid.NewGuid().ToString("N"));
            var store = new DevelopmentTrainingStore(folder);
            var panel = command.OpenDevelopmentRoster(expandedRoster: true);
            try
            {
                Assert.That(panel.Roster.Add(DevelopmentRoleCatalog.SupplyScanRoleId), Is.EqualTo(FormationIssue.None));
                Assert.That(panel.TryStartTraining(), Is.True);
                var member = command.DevelopmentSkillMember;
                var unit = command.DevelopmentTrainingUnits.Single();
                var floors = command.FloorRules;
                var ground = new Vector3(-1090, 0, -1165);
                var upper = ground + Vector3.up * 5;
                Assert.That(unit.Navigation.Agent.Warp(ground), Is.True);
                var lowItem = new ItemInstance(InventoryCatalog.FindPickup("energy"));
                Assert.That(member.Inventory.TryStore(lowItem), Is.True);
                Assert.That(command.DropDevelopmentItem(0, 1, lowItem.InstanceId), Is.True);
                Assert.That(unit.Navigation.Agent.Warp(upper), Is.True);
                var highItems = new[]
                {
                    new ItemInstance(lowItem.Definition), new ItemInstance(lowItem.Definition)
                };
                Assert.That(member.Inventory.TryReceiveLoose(highItems), Is.True);
                Assert.That(command.DropDevelopmentItem(0, 2, highItems[0].InstanceId), Is.True);

                var upperKit = new ItemInstance(InventoryCatalog.FindPickup("rest-site"));
                Assert.That(member.Inventory.TryStore(upperKit), Is.True);
                Assert.That(command.AimDevelopmentInstallation(0), Is.True);
                Assert.That(command.ConfirmDevelopmentInstallation(upper), Is.True);
                panel.Roster.Advance(upperKit.Definition.Duration);
                command.AdvanceDevelopmentInstallations();
                var site = command.DevelopmentInstallations.Single();

                var pad = Map01Probe.CampfirePad;
                Assert.That(Map01Probe.InstallationResumeFixture.WarpForPlacement(unit, pad, Vector3.back), Is.True);
                var pendingKit = new ItemInstance(InventoryCatalog.FindPickup("placed-light"));
                Assert.That(member.Inventory.TryStore(pendingKit), Is.True);
                Assert.That(command.AimDevelopmentInstallation(0), Is.True);
                Assert.That(command.ConfirmDevelopmentInstallation(pad), Is.True);
                Assert.That(member.Invest(GrowthSkill.E), Is.EqualTo(InvestmentResult.Applied));
                Assert.That(command.UseDevelopmentSupplyScan(), Is.EqualTo(SkillResult.Applied));

                var expected = command.CaptureDevelopmentCheckpoint();
                var upCrate = expected.DroppedGear.Single(crate => crate.floor == 2);
                var downCrate = expected.DroppedGear.Single(crate => crate.floor == 1);
                Assert.That(upCrate.items, Has.Length.EqualTo(2));
                Assert.That(MapRoute.Flat(upCrate.position), Is.EqualTo(MapRoute.Flat(downCrate.position)));
                string file = panel.ExportTrainingCheckpoint(store);
                Assert.That(file, Is.Not.Null);

                var wrong = store.Import(file);
                var wrongCrate = wrong.DroppedGear.Single(crate => crate.id == upCrate.id);
                wrongCrate.floor = 1;
                Assert.That(command.CanResumeDevelopmentCheckpoint(wrong), Is.False, "Same XZ does not make a floor mismatch valid.");
                Assert.That(command.RestoreDevelopmentCheckpoint(wrong), Is.Null);
                wrongCrate.floor = 0;
                Assert.That(command.CanResumeDevelopmentCheckpoint(wrong), Is.False);
                wrongCrate.floor = 2;
                wrongCrate.position += Vector3.up * 20;
                Assert.That(command.CanResumeDevelopmentCheckpoint(wrong), Is.False, "A matching number without a surface is insufficient.");

                wrong = store.Import(file);
                wrong.Installations.Single().Site.floor = 1;
                Assert.That(command.CanResumeDevelopmentCheckpoint(wrong), Is.False);
                Assert.That(command.RestoreDevelopmentCheckpoint(wrong), Is.Null);
                wrong = store.Import(file);
                wrong.InstallationOrders.Single().Point = upper;
                Assert.That(command.CanResumeDevelopmentCheckpoint(wrong), Is.False);
                wrong = store.Import(file);
                wrong.Kind = "qa16-training:17";
                Assert.That(command.CanResumeDevelopmentCheckpoint(wrong), Is.False);
                Assert.That(command.DevelopmentSkillMember, Is.SameAs(member));
                Assert.That(command.DevelopmentInstallations.Single(), Is.SameAs(site));

                command.EndDevelopmentTraining();
                Assert.That(panel.ImportTrainingCheckpoint(store, file), Is.True, "A valid file also loads with no live training controller.");
                var restored = command.CaptureDevelopmentCheckpoint();
                var restoredUpper = restored.DroppedGear.Single(crate => crate.id == upCrate.id);
                Assert.That(restoredUpper.position, Is.EqualTo(upCrate.position));
                Assert.That(restoredUpper.floor, Is.EqualTo(2));
                Assert.That(restoredUpper.items.Select(item => item.id), Is.EqualTo(upCrate.items.Select(item => item.id)));
                Assert.That(restored.DroppedGear.Select(crate => crate.id), Is.EquivalentTo(expected.DroppedGear.Select(crate => crate.id)));
                Assert.That(restored.Members.Single().Id, Is.EqualTo(expected.Members.Single().Id));
                Assert.That(command.DevelopmentInstallations.Single().EntityId, Is.EqualTo(site.EntityId));
                Assert.That(restored.InstallationOrders.Single().Item, Is.EqualTo(pendingKit.InstanceId));
                Assert.That(restored.InstallationOrders.Single().Remaining, Is.EqualTo(expected.InstallationOrders.Single().Remaining));
                Assert.That(command.DevelopmentSkillMember.Inventory.At(0).InstanceId, Is.EqualTo(pendingKit.InstanceId));
                Assert.That(command.DevelopmentScannedSupplies().Any(crate => crate.EntityId.ToString("N") == downCrate.id), Is.True);
                floors.CycleFloor();
                floors.CycleFloor();
                Assert.That(command.DevelopmentScannedSupplies().Any(crate => crate.EntityId.ToString("N") == upCrate.id), Is.True);
                Assert.That(command.DevelopmentScannedSupplies().Any(crate => crate.EntityId.ToString("N") == downCrate.id), Is.False);
            }
            finally
            {
                command.EndDevelopmentTraining();
                Object.Destroy(panel);
                if (Directory.Exists(folder))
                {
                    foreach (string file in Directory.GetFiles(folder, "*.qa16")) File.Delete(file);
                    Directory.Delete(folder);
                }
            }
        }

        [UnityTest]
        public IEnumerator FileResumeRestoresTrainingAndRejectsInvalidFilesWithoutReplacingLiveState()
        {
            yield return SceneManager.LoadSceneAsync("Map01");
            yield return null;
            var command = Object.FindFirstObjectByType<UnitCommand>();
            var normal = command.GetComponent<FormationPanel>();
            if (normal != null) Object.Destroy(normal);
            yield return null;

            var folder = Path.Combine(Path.GetTempPath(), "tf-qa16-test-" + System.Guid.NewGuid().ToString("N"));
            var store = new DevelopmentTrainingStore(folder);
            var panel = command.OpenDevelopmentRoster();
            try
            {
                Assert.That(panel.Roster.Add(DevelopmentRoleCatalog.LogisticsRoleId), Is.EqualTo(FormationIssue.None));
                var member = panel.Roster.Selected;
                Assert.That(panel.Roster.Add("bio-enhanced-operative"), Is.EqualTo(FormationIssue.None));
                Assert.That(panel.TryStartTraining(expedition: true), Is.True);
                command.SelectDevelopmentMember(member.Member);
                member.Progression.AwardExperience(3000);
                Assert.That(member.Invest(GrowthSkill.Q), Is.EqualTo(InvestmentResult.Applied));
                member.ApplyWeatherExposure(25, 50);
                var kit = new ItemInstance(InventoryCatalog.FindPickup("rest-site"));
                var supply = new ItemInstance(InventoryCatalog.FindPickup("field-infirmary"));
                Assert.That(member.Inventory.TryStore(kit), Is.True);
                Assert.That(member.Inventory.TryStore(supply), Is.True);
                var weather = command.TrainingEnvironment.Weather.Snapshot;
                weather.options.fixedKind = WeatherKind.Clear;
                weather.options.fixedLevel = 0;
                Assert.That(command.TrainingEnvironment.Weather.TryRestore(weather), Is.True);

                var unit = command.DevelopmentTrainingUnits[0];
                var pad = Map01Probe.CampfirePad;
                Assert.That(Map01Probe.InstallationResumeFixture.WarpForPlacement(unit, pad, Vector3.back), Is.True);
                int slot = Enumerable.Range(0, member.Inventory.Capacity)
                    .Single(index => member.Inventory.At(index)?.InstanceId == kit.InstanceId);
                Assert.That(command.AimDevelopmentInstallation(slot), Is.True);
                Assert.That(command.ConfirmDevelopmentInstallation(pad), Is.True);
                panel.Roster.Advance(3.125);
                command.AdvanceDevelopmentInstallations();
                var site = command.DevelopmentInstallations.Single();
                var siteId = site.EntityId;
                Assert.That(unit.Navigation.TrySpawnPosition(pad + Vector3.forward * 10, 4, out var point), Is.True);
                Assert.That(command.MoveSelected(point).MovedCount, Is.EqualTo(1));
                unit.Navigation.RestoreMovementState(new SquadMemberCheckpoint { stamina = 17.125f, sprint = true }, 0);
                command.SetDevelopmentTrainingPaused(true);

                var expected = command.CaptureDevelopmentCheckpoint();
                string good = panel.ExportTrainingCheckpoint(store);
                Assert.That(good, Is.Not.Null, "The QA graph must be serializable.");
                string goodPath = Path.Combine(folder, good + ".qa16");
                byte[] original = File.ReadAllBytes(goodPath);

                var duplicate = store.Import(good);
                Assert.That(duplicate, Is.Not.Null);
                duplicate.Members[1].Id = duplicate.Members[0].Id;
                string duplicateId = store.Export(duplicate);
                Assert.That(duplicateId, Is.Not.Null);
                Assert.That(panel.ImportTrainingCheckpoint(store, duplicateId), Is.False);

                var corrupt = original.ToArray();
                corrupt[^1] ^= 1;
                Reject(corrupt);
                string wrongVersion = Encoding.UTF8.GetString(original, 32, original.Length - 32)
                    .Replace(DevelopmentTrainingCheckpoint.Format, "qa16-training:99");
                byte[] payload = Encoding.UTF8.GetBytes(wrongVersion);
                using (var sha = SHA256.Create()) Reject(sha.ComputeHash(payload).Concat(payload).ToArray());
                Assert.That(panel.ImportTrainingCheckpoint(store, "../" + good), Is.False);
                Assert.That(command.DevelopmentSkillMember, Is.SameAs(member));
                Assert.That(command.DevelopmentInstallations.Single(), Is.SameAs(site));
                Assert.That(File.ReadAllBytes(goodPath), Is.EqualTo(original));

                command.EndDevelopmentTraining();
                Assert.That(panel.ImportTrainingCheckpoint(store, good), Is.True);
                var actual = command.CaptureDevelopmentCheckpoint();
                Assert.That(actual.Members.Select(row => row.Id), Is.EqualTo(expected.Members.Select(row => row.Id)));
                Assert.That(actual.Members[0].Logistics.Health, Is.EqualTo(expected.Members[0].Logistics.Health));
                Assert.That(actual.Members[0].Logistics.Energy, Is.EqualTo(expected.Members[0].Logistics.Energy));
                Assert.That(actual.Members[0].Destination, Is.EqualTo(expected.Members[0].Destination));
                Assert.That(actual.Members[0].Stamina, Is.EqualTo(17.125f));
                Assert.That(actual.Paused, Is.True);
                Assert.That(actual.Environment.World.cycleSeconds, Is.EqualTo(expected.Environment.World.cycleSeconds));
                Assert.That(actual.Expedition.Rescue.elapsed, Is.EqualTo(3.125));
                Assert.That(command.DevelopmentSkillMember.Progression.SkillRank(GrowthSkill.Q), Is.EqualTo(1));
                Assert.That(Enumerable.Range(0, command.DevelopmentSkillMember.Inventory.Capacity)
                    .Any(index => command.DevelopmentSkillMember.Inventory.At(index)?.InstanceId == supply.InstanceId), Is.True);
                Assert.That(command.DevelopmentInstallations.Single().EntityId, Is.EqualTo(siteId));
                Assert.That(command.PlayerSaves, Is.Null);

                void Reject(byte[] bytes)
                {
                    string id = System.Guid.NewGuid().ToString("N");
                    File.WriteAllBytes(Path.Combine(folder, id + ".qa16"), bytes);
                    Assert.That(panel.ImportTrainingCheckpoint(store, id), Is.False);
                }
            }
            finally
            {
                Object.Destroy(panel);
                if (Directory.Exists(folder))
                {
                    foreach (string file in Directory.GetFiles(folder, "*.qa16")) File.Delete(file);
                    Directory.Delete(folder);
                }
            }
            yield return null;
        }
    }
}
