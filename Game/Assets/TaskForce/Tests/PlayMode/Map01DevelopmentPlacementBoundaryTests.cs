using System.Collections;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace TaskForce.Rts.Tests
{
    public sealed class Map01DevelopmentPlacementBoundaryTests
    {
        [UnityTest]
        public IEnumerator RejectedTrainingItemKeepsPlacementAimAndMovementUntilExplicitCancel()
        {
            yield return SceneManager.LoadSceneAsync("Map01Floors");
            yield return null;
            var command = Object.FindFirstObjectByType<UnitCommand>();
            var normal = command.GetComponent<FormationPanel>();
            if (normal != null) Object.Destroy(normal);
            yield return null;

            var panel = command.OpenDevelopmentRoster();
            try
            {
                Assert.That(panel.Roster.Add(ClassSkills.Engineer), Is.EqualTo(FormationIssue.None));
                Assert.That(panel.TryStartTraining(), Is.True);
                var member = command.DevelopmentSkillMember;
                var unit = command.DevelopmentTrainingUnits.Single();
                var input = Object.FindFirstObjectByType<RtsInputController>();
                var kit = new ItemInstance(InventoryCatalog.FindPickup("rest-site"));
                var recovery = new ItemInstance(InventoryCatalog.FindPickup("gear.medical"))
                {
                    ReuseReadyAt = panel.Roster.Clock + 30
                };
                Assert.That(member.Inventory.TryStore(kit), Is.True);
                Assert.That(member.Inventory.TryStore(recovery), Is.True);
                int kitSlot = Enumerable.Range(0, member.Inventory.Capacity).Single(index => member.Inventory.At(index) == kit);
                int recoverySlot = Enumerable.Range(0, member.Inventory.Capacity).Single(index => member.Inventory.At(index) == recovery);
                var origin = unit.transform.position;
                Assert.That(unit.Navigation.TrySpawnPosition(origin + Vector3.forward * 10, 5, out var destination), Is.True);
                Assert.That(command.MoveSelected(destination).MovedCount, Is.EqualTo(1));
                Assert.That(command.AimDevelopmentInstallation(kitSlot), Is.True);
                Assert.That(command.ConfirmDevelopmentInstallation(origin + Vector3.up * 20), Is.False);

                double energy = member.Energy;
                double readyAt = recovery.ReuseReadyAt;
                Assert.That(command.UseDevelopmentItem(recoverySlot), Is.EqualTo(SupplyActionResult.ItemUnavailable));
                Assert.That(command.DevelopmentInstallationAiming, Is.True);
                Assert.That(input.CancelDevelopmentTrainingGesture(), Is.True);
                Assert.That(command.DevelopmentInstallationAiming, Is.False);
                Assert.That(unit.Navigation.HasDestination, Is.True);
                Assert.That(unit.Navigation.Destination, Is.EqualTo(destination));
                Assert.That(member.Energy, Is.EqualTo(energy));
                Assert.That(member.Inventory.At(kitSlot), Is.SameAs(kit));
                Assert.That(member.Inventory.At(recoverySlot), Is.SameAs(recovery));
                Assert.That(recovery.ReuseReadyAt, Is.EqualTo(readyAt));
            }
            finally
            {
                command.EndDevelopmentTraining();
                Object.Destroy(panel);
            }
        }

        [UnityTest]
        public IEnumerator TrainingSupportUsesWalkableRampAndRejectsOccupiedAndUnsupportedGround()
        {
            yield return SceneManager.LoadSceneAsync("Map01Floors");
            yield return null;
            var command = Object.FindFirstObjectByType<UnitCommand>();
            var normal = command.GetComponent<FormationPanel>();
            if (normal != null) Object.Destroy(normal);
            yield return null;

            var panel = command.OpenDevelopmentRoster();
            try
            {
                Assert.That(panel.Roster.Add(ClassSkills.Engineer), Is.EqualTo(FormationIssue.None));
                Assert.That(panel.TryStartTraining(), Is.True);
                var member = command.DevelopmentSkillMember;
                var unit = command.DevelopmentTrainingUnits.Single();
                var floors = command.FloorRules;
                double now = panel.Roster.Clock;
                var ramp = SurfacePoint("F1 to F2");
                var upper = SurfacePoint("F2 Deck");
                Assert.That(floors.CheckBarricadePlacement(ramp, 0, now), Is.EqualTo(MapPlacementResult.Placed));
                Assert.That(floors.CheckTrainingLandSupportPlacement(ramp, now), Is.EqualTo(MapPlacementResult.Placed));
                Assert.That(floors.CheckTrainingLandSupportPlacement(upper, now), Is.EqualTo(MapPlacementResult.Placed));
                Assert.That(floors.CheckTrainingLandSupportPlacement(Map01Probe.CampfirePad, now),
                    Is.EqualTo(MapPlacementResult.Placed));
                Assert.That(floors.CheckTrainingLandSupportPlacement(new Vector3(-1000, 0, 180), now),
                    Is.EqualTo(MapPlacementResult.ForbiddenTerrain));
                Assert.That(floors.CheckTrainingLandSupportPlacement(new Vector3(-1085, 0, -1165), now),
                    Is.EqualTo(MapPlacementResult.ForbiddenTerrain));
                Assert.That(floors.CheckTrainingLandSupportPlacement(Map01Probe.CampfirePad + Vector3.up * 3, now),
                    Is.EqualTo(MapPlacementResult.UnsupportedFloor));

                var rest = new ItemInstance(InventoryCatalog.FindPickup("rest-site"));
                var locker = new ItemInstance(InventoryCatalog.FindPickup("supply-storage"));
                Assert.That(member.Inventory.TryStore(rest), Is.True);
                Assert.That(member.Inventory.TryStore(locker), Is.True);
                Assert.That(unit.Navigation.TrySpawnPosition(ramp, 1, out var rampPosition), Is.True);
                Assert.That(unit.Navigation.Agent.Warp(rampPosition), Is.True);
                Physics.SyncTransforms();

                Assert.That(command.AimDevelopmentInstallation(Slot(rest)), Is.True);
                Assert.That(command.ConfirmDevelopmentInstallation(ramp), Is.True);
                panel.Roster.Advance(rest.Definition.Duration);
                command.AdvanceDevelopmentInstallations();
                var site = command.DevelopmentInstallations.Single();
                var siteId = site.EntityId;
                Assert.That(site.Kind, Is.EqualTo(InstallationKind.RestSite));
                Assert.That(site.transform.position, Is.EqualTo(ramp));
                Assert.That(Slot(rest), Is.EqualTo(-1));
                Assert.That(command.AimDevelopmentInstallation(Slot(locker)), Is.True);
                Assert.That(command.ConfirmDevelopmentInstallation(ramp), Is.False);
                Assert.That(Slot(locker), Is.GreaterThanOrEqualTo(0));
                Assert.That(command.CancelDevelopmentInstallation(), Is.True);

                Assert.That(panel.SaveSessionCheckpoint(), Is.True);
                Assert.That(panel.LoadSessionCheckpoint(), Is.True);
                Assert.That(command.DevelopmentInstallations.Single().EntityId, Is.EqualTo(siteId));
                Assert.That(command.ActiveEncounter, Is.Null);

                int Slot(ItemInstance item) => Enumerable.Range(0, member.Inventory.Capacity)
                    .Where(index => member.Inventory.At(index) == item).DefaultIfEmpty(-1).First();
            }
            finally
            {
                command.EndDevelopmentTraining();
                Object.Destroy(panel);
            }

            static Vector3 SurfacePoint(string name)
            {
                var collider = GameObject.Find(name).GetComponent<Collider>();
                Assert.That(collider.Raycast(new Ray(collider.bounds.center + Vector3.up * 10, Vector3.down),
                    out var hit, 20), Is.True, name);
                return hit.point;
            }
        }
    }
}
