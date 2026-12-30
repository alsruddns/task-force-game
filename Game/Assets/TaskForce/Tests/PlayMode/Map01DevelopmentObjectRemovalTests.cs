using System;
using System.Collections;
using System.IO;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using Object = UnityEngine.Object;

namespace TaskForce.Rts.Tests
{
    public sealed class Map01DevelopmentObjectRemovalTests
    {
        [UnityTest]
        public IEnumerator LockerRemovalDropsUniqueBundlesAndGroundRemovalPersistsWithoutDuplicates()
        {
            yield return SceneManager.LoadSceneAsync("Map01");
            yield return null;
            var command = Object.FindFirstObjectByType<UnitCommand>();
            var normal = command.GetComponent<FormationPanel>();
            if (normal != null) Object.Destroy(normal);
            yield return null;

            var panel = command.OpenDevelopmentRoster();
            var folder = Path.Combine(Path.GetTempPath(), "tf-qa16-removal-" + Guid.NewGuid().ToString("N"));
            try
            {
                Assert.That(panel.Roster.Add(ClassSkills.Engineer), Is.EqualTo(FormationIssue.None));
                var engineer = panel.Roster.Selected;
                engineer.Progression.AwardExperience(100000);
                for (int rank = 0; rank < 2; rank++)
                    Assert.That(engineer.Invest(GrowthSkill.Training), Is.EqualTo(InvestmentResult.Applied));
                Assert.That(panel.TryStartTraining(), Is.True);
                command.SelectDevelopmentMember(engineer.Member);
                var unit = command.DevelopmentTrainingUnits.Single();
                var point = Map01Probe.CampfirePad;
                Assert.That(Map01Probe.InstallationResumeFixture.WarpForPlacement(unit, point, Vector3.back), Is.True);
                Add("supply-storage");
                Assert.That(command.AimDevelopmentInstallation(Slot("supply-storage")), Is.True);
                Assert.That(command.ConfirmDevelopmentInstallation(point), Is.True);
                panel.Roster.Advance(3);
                command.AdvanceDevelopmentInstallations();
                var locker = command.DevelopmentInstallations.Single();
                var lockerId = locker.EntityId;

                var first = Add("mobility-up");
                var second = Add("mobility-up");
                var surviving = Add("gear.energy");
                Assert.That(command.TransferDevelopmentInstallationStorage(locker, Slot("mobility-up"), deposit: true), Is.True);
                Assert.That(command.TransferDevelopmentInstallationStorage(locker, Slot("mobility-up"), deposit: true), Is.True);
                Assert.That(command.TransferDevelopmentInstallationStorage(locker, Slot("gear.energy"), deposit: true), Is.True);
                Assert.That(command.BeginDevelopmentInstallationRecovery(locker), Is.False);
                Assert.That(command.ChooseDevelopmentLockerRemoval(lockerId), Is.True);
                Assert.That(command.CancelDevelopmentRemoval(), Is.True);
                Assert.That(command.ConfirmDevelopmentRemoval(), Is.False);
                Assert.That(locker.Active, Is.True);

                Assert.That(command.PrepareDevelopmentRepairFixture(locker), Is.True);
                Assert.That(command.BeginDevelopmentRepair(locker), Is.True);
                Assert.That(command.ChooseDevelopmentLockerRemoval(lockerId), Is.True);
                Assert.That(command.ConfirmDevelopmentRemoval(), Is.True);
                Assert.That(command.DevelopmentInstallationProgress, Is.Null);
                Assert.That(command.DevelopmentInstallations, Is.Empty);
                Assert.That(locker.Storage.StorageEmpty, Is.True);
                Assert.That(command.ChooseDevelopmentLockerRemoval(lockerId), Is.False);
                Assert.That(command.DevelopmentDroppedGear.Count, Is.EqualTo(2));
                Assert.That(command.DevelopmentDroppedGear.All(crate => crate.Position == point), Is.True);
                var bundle = command.DevelopmentDroppedGear.Single(crate => crate.ItemCount == 2);
                var bundleId = bundle.EntityId;
                Assert.That(bundle.CaptureSupply(0, 1).items.Select(item => item.id),
                    Is.EquivalentTo(new[] { first.InstanceId.ToString("N"), second.InstanceId.ToString("N") }));

                Assert.That(panel.SaveSessionCheckpoint(), Is.True);
                Assert.That(panel.LoadSessionCheckpoint(), Is.True);
                Assert.That(command.DevelopmentDroppedGear.Count, Is.EqualTo(2));
                Assert.That(command.DevelopmentInstallationProgress, Is.Null);
                Assert.That(command.DevelopmentInstallations, Is.Empty);
                Assert.That(command.ChooseDevelopmentGroundRemoval(bundleId), Is.True);
                Assert.That(command.CancelDevelopmentRemoval(), Is.True);
                Assert.That(command.DevelopmentDroppedGear.Single(crate => crate.EntityId == bundleId).ItemCount, Is.EqualTo(2));
                Assert.That(command.ChooseDevelopmentGroundRemoval(bundleId), Is.True);
                Assert.That(command.ConfirmDevelopmentRemoval(), Is.True);
                Assert.That(command.ChooseDevelopmentGroundRemoval(bundleId), Is.False);
                var survivingDropId = command.DevelopmentDroppedGear.Single().EntityId;

                var store = new DevelopmentTrainingStore(folder);
                string file = panel.ExportTrainingCheckpoint(store);
                Assert.That(file, Is.Not.Null);
                command.EndDevelopmentTraining();
                Assert.That(panel.ImportTrainingCheckpoint(store, file), Is.True);
                engineer = command.DevelopmentSkillMember;
                var remaining = command.DevelopmentDroppedGear.Single();
                Assert.That(remaining.EntityId, Is.EqualTo(survivingDropId));
                Assert.That(remaining.MarkerItem.InstanceId, Is.EqualTo(surviving.InstanceId));
                Assert.That(command.DevelopmentInstallations, Is.Empty);
                Assert.That(command.TakeDevelopmentSupply(), Is.EqualTo(SupplyActionResult.Collected));
                Assert.That(engineer.Inventory.At(Slot("gear.energy")).InstanceId, Is.EqualTo(surviving.InstanceId));
                Assert.That(command.DevelopmentDroppedGear, Is.Empty);
                Assert.That(command.ActiveEncounter, Is.Null);

                ItemInstance Add(string id)
                {
                    var item = new ItemInstance(InventoryCatalog.FindPickup(id));
                    Assert.That(engineer.Inventory.TryStore(item), Is.True, id);
                    return item;
                }

                int Slot(string id) => Enumerable.Range(0, engineer.Inventory.Capacity)
                    .Single(index => engineer.Inventory.At(index)?.Definition.Id == id);
            }
            finally
            {
                command.EndDevelopmentTraining();
                Object.Destroy(panel);
                if (Directory.Exists(folder)) Directory.Delete(folder, true);
            }
        }
    }
}
