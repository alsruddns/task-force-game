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
    public sealed class Map01DevelopmentExplorationObjectiveTests
    {
        [UnityTest]
        public IEnumerator SharedIlluminationRevealsSupplyMarkersAndKeepsDiscoveryAfterExpiry()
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
                Assert.That(panel.Roster.Add(ClassSkills.Medic), Is.EqualTo(FormationIssue.None));
                Assert.That(panel.TryStartTraining(), Is.True);
                var center = command.DevelopmentMapRegions.Single(row => row.Region.id == "research").Point;
                var health = InventoryCatalog.FindPickup("health-up");
                var item = new ItemInstance(health);
                var crate = new SupplyCrate(center, new[] { item }, 3, SupplySource.RadioSupport);
                panel.Roster.TrainingSupplies.Add(crate);
                var markers = new DevelopmentRosterPanel.SupplyMarkerCounts();
                Assert.That(ShowsCrate(), Is.False, "An out-of-sight bundle stays out of the ordinary marker list.");
                Assert.That(command.DevelopmentRegionDiscovered("research"), Is.False);

                var flare = InventoryCatalog.FindPickup("flare-tool");
                var shape = new VisionSettings.FlareSettings { radius = flare.Magnitude, durationSeconds = 2 };
                var highPoint = center + Vector3.up * (shape.radius + 1);
                panel.Roster.Reveals.Add(highPoint, panel.Roster.Clock, shape, planar: true,
                    source: RevealSource.InventoryIllumination);
                panel.Roster.Reveals.Add(highPoint, panel.Roster.Clock, shape, planar: true,
                    source: RevealSource.InventoryIllumination);
                command.SelectDevelopmentMember(command.DevelopmentTrainingUnits.Last().DeploymentMember);
                Assert.That(ShowsCrate(), Is.True, "Another selected member sees the same shared marker across height.");
                Assert.That(command.CanExploreDevelopmentMapPoint(center + Vector3.right * (shape.radius + 1)), Is.False,
                    "Two identical shared areas do not extend the radius.");
                command.UpdateDevelopmentDiscovery();
                Assert.That(command.DevelopmentRegionDiscovered("research"), Is.True);
                Assert.That(panel.SaveSessionCheckpoint(), Is.True);

                panel.Roster.Advance(3);
                Assert.That(ShowsCrate(), Is.False);
                Assert.That(panel.LoadSessionCheckpoint(), Is.True);
                Assert.That(ShowsCrate(), Is.True);
                panel.Roster.Advance(3);
                Assert.That(ShowsCrate(), Is.False);
                Assert.That(command.DevelopmentRegionDiscovered("research"), Is.True);
                var restored = command.DevelopmentSupplies.Single(value => value.EntityId == crate.EntityId);
                Assert.That(restored.MarkerItem.InstanceId, Is.EqualTo(item.InstanceId));
                Assert.That(restored.ItemCount, Is.EqualTo(1));

                bool ShowsCrate()
                {
                    markers.RefreshVisible(command);
                    return markers.Rows.Any(row => row.Position == center);
                }
            }
            finally
            {
                command.EndDevelopmentTraining();
                Object.Destroy(panel);
            }
        }

        [UnityTest]
        public IEnumerator DiscoveringAnAuthoredObjectiveRecordsItsRegionThroughIndependentResume()
        {
            yield return SceneManager.LoadSceneAsync("Map01");
            yield return null;
            var command = Object.FindFirstObjectByType<UnitCommand>();
            var normal = command.GetComponent<FormationPanel>();
            if (normal != null) Object.Destroy(normal);
            yield return null;

            var panel = command.OpenDevelopmentRoster();
            var folder = Path.Combine(Path.GetTempPath(), "tf-qa16-visited-region-" + Guid.NewGuid().ToString("N"));
            try
            {
                Assert.That(panel.Roster.Add(DevelopmentRoleCatalog.LogisticsRoleId), Is.EqualTo(FormationIssue.None));
                Assert.That(panel.TryStartTraining(), Is.True);
                var site = command.DevelopmentExplorationObjectives.Single(row => row.Id == SurvivalObjectiveRules.Research);
                var center = command.DevelopmentMapRegions.Single(row => row.Region.id == site.Region).Point;
                Assert.That(Vector3.Distance(site.Point, center), Is.GreaterThan(5));
                var weather = command.TrainingEnvironment.Weather.Snapshot;
                weather.options.fixedKind = WeatherKind.Clear;
                weather.options.fixedLevel = 0;
                Assert.That(command.TrainingEnvironment.Weather.TryRestore(weather), Is.True);
                panel.Roster.Advance(site.AvailableAt - .25);
                panel.Roster.Reveals.Add(site.Point, panel.Roster.Clock,
                    new VisionSettings.FlareSettings { radius = 5, durationSeconds = 3 }, planar: true);

                command.UpdateDevelopmentDiscovery();
                Assert.That(command.DevelopmentRegionDiscovered(site.Region), Is.False, "The objective has not opened.");
                panel.Roster.Advance(.5);
                command.SetDevelopmentTrainingPaused(true);
                command.UpdateDevelopmentDiscovery();
                Assert.That(command.DevelopmentRegionDiscovered(site.Region), Is.False);
                command.SetDevelopmentTrainingPaused(false);
                Assert.That(command.DevelopmentObjectiveVisible(site), Is.True);
                Assert.That(command.HasDevelopmentReveal(center), Is.False);
                command.UpdateDevelopmentDiscovery();
                Assert.That(command.DevelopmentRegionDiscovered(site.Region), Is.True);
                Assert.That(site.Completed, Is.False);

                panel.Roster.Advance(4);
                Assert.That(command.DevelopmentObjectiveVisible(site), Is.False);
                var store = new DevelopmentTrainingStore(folder);
                var file = panel.ExportTrainingCheckpoint(store);
                Assert.That(file, Is.Not.Null);
                command.EndDevelopmentTraining();

                Assert.That(panel.ImportTrainingCheckpoint(store, file), Is.True);
                var restored = command.DevelopmentExplorationObjectives.Single(row => row.Id == site.Id);
                Assert.That(command.DevelopmentRegionDiscovered(restored.Region), Is.True);
                Assert.That(command.DevelopmentObjectiveVisible(restored), Is.False);
                Assert.That(restored.Completed, Is.False);
                Assert.That(command.DevelopmentExplorationObjectives.Any(row => row.Id == SurvivalObjectiveRules.Facility), Is.False);
            }
            finally
            {
                command.EndDevelopmentTraining();
                Object.Destroy(panel);
                if (Directory.Exists(folder)) Directory.Delete(folder, true);
            }
        }

        [UnityTest]
        public IEnumerator AuthoredResearchObjectiveRequiresTimedContactAndRestoresRecordedCompletion()
        {
            yield return SceneManager.LoadSceneAsync("Map01");
            yield return null;
            var command = Object.FindFirstObjectByType<UnitCommand>();
            var normal = command.GetComponent<FormationPanel>();
            if (normal != null) Object.Destroy(normal);
            yield return null;

            var panel = command.OpenDevelopmentRoster();
            var folder = Path.Combine(Path.GetTempPath(), "tf-qa16-explore-" + Guid.NewGuid().ToString("N"));
            try
            {
                Assert.That(panel.Roster.Add(DevelopmentRoleCatalog.LogisticsRoleId), Is.EqualTo(FormationIssue.None));
                Assert.That(panel.TryStartTraining(), Is.True);
                var unit = command.DevelopmentTrainingUnits.Single();
                var site = command.DevelopmentExplorationObjectives.Single(row => row.Id == SurvivalObjectiveRules.Research);
                var authored = command.MinimapLayout.objectivePoints.Single(point => point.id == SurvivalObjectiveRules.Research);
                Assert.That(site.Id, Is.EqualTo(authored.id));
                Assert.That(site.Region, Is.EqualTo(authored.region));
                Assert.That(site.Floor, Is.EqualTo(authored.floor));
                Assert.That(site.AvailableAt, Is.InRange(SurvivalObjectiveRules.StartSecond, SurvivalObjectiveRules.LastStartSecond));

                var weather = command.TrainingEnvironment.Weather.Snapshot;
                weather.options.fixedKind = WeatherKind.Clear;
                weather.options.fixedLevel = 0;
                Assert.That(command.TrainingEnvironment.Weather.TryRestore(weather), Is.True);
                panel.Roster.Advance(site.AvailableAt - .25);
                Assert.That(command.RecordDevelopmentObjective(site), Is.False);
                Assert.That(command.DevelopmentObjectiveVisible(site), Is.False);
                panel.Roster.Advance(.5);
                Assert.That(command.DevelopmentObjectiveVisible(site), Is.False);

                panel.Roster.Reveals.Add(site.Point, panel.Roster.Clock,
                    new VisionSettings.FlareSettings { radius = 100, durationSeconds = 5 }, planar: true);
                Assert.That(command.DevelopmentObjectiveVisible(site), Is.True);
                Assert.That(command.RecordDevelopmentObjective(site), Is.False, "Map visibility alone does not satisfy contact.");
                Assert.That(unit.Navigation.Agent.Warp(site.Point), Is.True);
                Assert.That(command.CanRecordDevelopmentObjective(site), Is.True);
                command.SetDevelopmentTrainingPaused(true);
                Assert.That(command.RecordDevelopmentObjective(site), Is.False);
                command.SetDevelopmentTrainingPaused(false);
                var member = command.DevelopmentSkillMember;
                decimal xp = member.Progression.TotalEarnedExperience;
                var invBefore = member.Inventory.CaptureInventory(panel.Roster.Clock).slots;
                Assert.That(command.RecordDevelopmentObjective(site), Is.True);
                Assert.That(site.Completed, Is.True);
                Assert.That(command.RecordDevelopmentObjective(site), Is.False);
                Assert.That(member.Progression.TotalEarnedExperience, Is.EqualTo(xp));
                Assert.That(member.Inventory.CaptureInventory(panel.Roster.Clock).slots.Select(slot => slot.items.Length),
                    Is.EqualTo(invBefore.Select(slot => slot.items.Length)));

                var store = new DevelopmentTrainingStore(folder);
                string file = panel.ExportTrainingCheckpoint(store);
                Assert.That(file, Is.Not.Null);
                var invalid = command.CaptureDevelopmentCheckpoint();
                invalid.CompletedExplorationObjectives = new[] { SurvivalObjectiveRules.Facility };
                Assert.That(command.RestoreDevelopmentCheckpoint(invalid), Is.Null);
                Assert.That(site.Completed, Is.True);

                command.EndDevelopmentTraining();
                Assert.That(panel.ImportTrainingCheckpoint(store, file), Is.True);
                var restored = command.DevelopmentExplorationObjectives.Single(row => row.Id == SurvivalObjectiveRules.Research);
                Assert.That(restored.Id, Is.EqualTo(site.Id));
                Assert.That(restored.Point, Is.EqualTo(site.Point));
                Assert.That(restored.AvailableAt, Is.EqualTo(site.AvailableAt));
                Assert.That(restored.Completed, Is.True);
                Assert.That(command.RecordDevelopmentObjective(restored), Is.False);
                Assert.That(command.ActiveEncounter, Is.Null);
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
