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
