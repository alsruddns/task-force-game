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
        public IEnumerator QaRightClickSupplyKeepsItsRecipientAndApproachAcrossContinue()
        {
            float scale = Time.timeScale;
            try
            {
                yield return SceneManager.LoadSceneAsync("Map01Floors");
                yield return null;
                var command = Object.FindFirstObjectByType<UnitCommand>();
                Object.Destroy(command.GetComponent<FormationPanel>());
                yield return null;
                var panel = command.OpenDevelopmentRoster(expandedRoster: true);
                Assert.That(panel.Roster.Add(DevelopmentRoleCatalog.SupplyScanRoleId), Is.EqualTo(FormationIssue.None));
                Assert.That(panel.Roster.Add(ClassSkills.Rifleman), Is.EqualTo(FormationIssue.None));
                Assert.That(panel.TryStartTraining(), Is.True);
                var first = command.DevelopmentTrainingUnits[0];
                var other = command.DevelopmentTrainingUnits[1];
                var pad = Map01Probe.CampfirePad;
                Assert.That(Map01Probe.InstallationResumeFixture.WarpForPlacement(first, pad, Vector3.back), Is.True);
                Assert.That(Map01Probe.InstallationResumeFixture.WarpForPlacement(other, pad + Vector3.back * 3, Vector3.back), Is.True);
                Assert.That(first.Navigation.TrySpawnPosition(pad + Vector3.back * 16, .35f, out var point), Is.True);
                Assert.That(command.CanExploreDevelopmentMapPoint(point), Is.True);
                var item = new ItemInstance(InventoryCatalog.FindPickup("energy"));
                var crate = new SupplyCrate(point, new[] { item }, 3, SupplySource.Dropped);
                panel.Roster.DroppedGear.Add(crate);
                var selection = command.GetComponent<UnitSelection>();
                selection.SelectSingle(first, false);
                var view = Object.FindFirstObjectByType<RtsCameraController>();
                view.FocusMapPoint(point);
                yield return null;
                Vector2 marker = view.ViewCamera.WorldToScreenPoint(point);
                marker.y += 10;
                Assert.That(command.PickDevelopmentSupply(view.ViewCamera, marker), Is.SameAs(crate));
                var input = command.GetComponent<RtsInputController>();
                input.IssueDevelopmentWorldMove(marker, queued: false);
                Assert.That(command.DevelopmentPickupResult, Is.EqualTo(SupplyActionResult.ApproachingPickup));
                Assert.That(item.Owner, Is.Null);

                Assert.That(input.CancelDevelopmentTrainingGesture(), Is.True);
                Assert.That(command.DevelopmentPickupResult, Is.EqualTo(SupplyActionResult.PickupCancelled));
                Assert.That(crate.ItemCount, Is.EqualTo(1));
                input.IssueDevelopmentWorldMove(marker, queued: false);
                Assert.That(command.DevelopmentPickupResult, Is.EqualTo(SupplyActionResult.ApproachingPickup));

                selection.SelectSingle(other, false);
                command.SetDevelopmentTrainingPaused(true);
                var checkpoint = command.CaptureDevelopmentCheckpoint();
                Assert.That(checkpoint.PickupApproaches.Single().SupplyId, Is.EqualTo(crate.EntityId));
                Assert.That(checkpoint.PickupApproaches.Single().OwnerId, Is.EqualTo(first.DeploymentMember.Id));
                Assert.That(panel.SaveSessionCheckpoint(), Is.True);
                Assert.That(panel.LoadSessionCheckpoint(), Is.True);
                first = command.DevelopmentTrainingUnits[0];
                other = command.DevelopmentTrainingUnits[1];
                Assert.That(command.DevelopmentSelectedUnits.Single(), Is.SameAs(other));
                Assert.That(command.DevelopmentPickupResult, Is.EqualTo(SupplyActionResult.ApproachingPickup));
                Assert.That(command.CaptureDevelopmentCheckpoint().PickupApproaches.Single().SupplyId, Is.EqualTo(crate.EntityId));

                command.SetDevelopmentTrainingPaused(false);
                Assert.That(Map01Probe.InstallationResumeFixture.WarpForPlacement(first, point, Vector3.back), Is.True);
                command.AdvanceDevelopmentPickupApproaches();
                Assert.That(command.DevelopmentPickupResult, Is.EqualTo(SupplyActionResult.Collected));
                Assert.That(panel.Roster.DroppedGear.Any(value => value.EntityId == crate.EntityId), Is.False);
                var owner = panel.Roster.StateFor(first.DeploymentMember);
                int slot = Enumerable.Range(0, owner.Inventory.Capacity)
                    .Single(index => owner.Inventory.At(index)?.InstanceId == item.InstanceId);
                Assert.That(owner.Inventory.At(slot).InstanceId, Is.EqualTo(item.InstanceId));
                Assert.That(panel.Roster.StateFor(other.DeploymentMember).Inventory.Count(item.Definition.Id), Is.Zero);
                Assert.That(command.CaptureDevelopmentCheckpoint().PickupApproaches, Is.Empty);
            }
            finally
            {
                Time.timeScale = scale;
            }
        }

        [UnityTest]
        public IEnumerator RestoredQaWaypointsSkipOnlyTheBlockedStepAndExplainWhy()
        {
            yield return SceneManager.LoadSceneAsync("Map01Floors");
            yield return null;
            var command = Object.FindFirstObjectByType<UnitCommand>();
            Object.Destroy(command.GetComponent<FormationPanel>());
            yield return null;
            var panel = command.OpenDevelopmentRoster(expandedRoster: true);
            UnityEngine.AI.NavMeshDataInstance isolatedSurface = default;
            UnityEngine.AI.NavMeshData surfaceData = null;
            GameObject surfaceObject = null;
            try
            {
                Assert.That(panel.Roster.Add(DevelopmentRoleCatalog.SupplyScanRoleId), Is.EqualTo(FormationIssue.None));
                Assert.That(panel.Roster.Add(ClassSkills.Rifleman), Is.EqualTo(FormationIssue.None));
                Assert.That(panel.TryStartTraining(), Is.True);
                var first = command.DevelopmentTrainingUnits[0];
                var teammate = command.DevelopmentTrainingUnits[1];
                var pad = Map01Probe.CampfirePad;
                Assert.That(Map01Probe.InstallationResumeFixture.WarpForPlacement(first, pad, Vector3.back), Is.True);
                Assert.That(Map01Probe.InstallationResumeFixture.WarpForPlacement(teammate, pad + Vector3.back * 3, Vector3.back), Is.True);

                var islandCenter = pad + Vector3.up * 25;
                surfaceObject = new GameObject("Disconnected waypoint floor") { layer = LayerMask.NameToLayer("Ground") };
                surfaceObject.transform.position = islandCenter - Vector3.up * .5f;
                var size = new Vector3(12, 1, 12);
                surfaceObject.AddComponent<BoxCollider>().size = size;
                JsonUtility.FromJsonOverwrite("{\"floor\":2}", surfaceObject.AddComponent<MapFloorSurface>());
                Physics.SyncTransforms();
                var source = new UnityEngine.AI.NavMeshBuildSource
                {
                    shape = UnityEngine.AI.NavMeshBuildSourceShape.Box,
                    size = size,
                    transform = surfaceObject.transform.localToWorldMatrix
                };
                var buildSettings = UnityEngine.AI.NavMesh.GetSettingsByID(first.Navigation.Agent.agentTypeID);
                surfaceData = UnityEngine.AI.NavMeshBuilder.BuildNavMeshData(buildSettings,
                    new System.Collections.Generic.List<UnityEngine.AI.NavMeshBuildSource> { source },
                    new Bounds(Vector3.zero, new Vector3(20, 8, 20)), islandCenter, Quaternion.identity);
                Assert.That(surfaceData, Is.Not.Null);
                isolatedSurface = UnityEngine.AI.NavMesh.AddNavMeshData(surfaceData);
                Assert.That(first.Navigation.TrySpawnPosition(islandCenter, .35f, out var upper), Is.True);
                Assert.That(command.FloorRules.FloorAt(upper), Is.EqualTo(2));

                var selection = command.GetComponent<UnitSelection>();
                selection.SelectSingle(first, false);
                Assert.That(command.QueueSelectedMove(upper).MovedCount, Is.EqualTo(1));
                Assert.That(command.QueueSelectedMove(upper).MovedCount, Is.EqualTo(1));
                Assert.That(command.QueueSelectedMove(pad + Vector3.back * 9).MovedCount, Is.EqualTo(1));
                var planned = panel.Roster.StateFor(first.DeploymentMember).QueuedMoves.ToArray();
                double mp = panel.Roster.StateFor(first.DeploymentMember).Energy;
                selection.SelectSingle(teammate, false);
                Assert.That(command.MoveSelected(pad + Vector3.back * 12).MovedCount, Is.EqualTo(1));
                var teammateGoal = teammate.Navigation.Destination;
                selection.SelectSingle(first, true);
                command.SetDevelopmentTrainingPaused(true);
                Assert.That(panel.SaveSessionCheckpoint(), Is.True);
                Assert.That(panel.LoadSessionCheckpoint(), Is.True);
                first = command.DevelopmentTrainingUnits[0];
                teammate = command.DevelopmentTrainingUnits[1];
                var member = panel.Roster.StateFor(first.DeploymentMember);
                Assert.That(member.QueuedMoves, Is.EqualTo(planned));
                Assert.That(command.DevelopmentSelectedUnits, Is.EqualTo(new[] { teammate, first }));
                Assert.That(teammate.Navigation.Destination, Is.EqualTo(teammateGoal));
                command.SetDevelopmentTrainingPaused(false);

                command.AdvanceDevelopmentQueuedMoves();
                Assert.That(member.QueuedMoves, Is.EqualTo(planned.Skip(1)));
                Assert.That(first.Navigation.HasDestination, Is.False);
                Assert.That(panel.TrainingCheckpointMessage,
                    Is.EqualTo(UiText.Get("QueuedWaypointSkipped", member.Member.Name, UiText.Get("NoRoute"))));

                isolatedSurface.Remove();
                command.AdvanceDevelopmentQueuedMoves();
                Assert.That(member.QueuedMoves, Is.EqualTo(planned.Skip(2)));
                Assert.That(first.Navigation.HasDestination, Is.False);
                Assert.That(panel.TrainingCheckpointMessage,
                    Is.EqualTo(UiText.Get("QueuedWaypointSkipped", member.Member.Name, UiText.Get("NoWalkableFloor"))));

                command.AdvanceDevelopmentQueuedMoves();
                Assert.That(member.QueuedMoves, Is.Empty);
                Assert.That(first.Navigation.HasDestination, Is.True);
                Assert.That(Vector3.Distance(first.Navigation.Destination, planned[2]), Is.LessThan(.05f));
                Assert.That(member.Energy, Is.EqualTo(mp));
                Assert.That(teammate.Navigation.HasDestination, Is.True);
                Assert.That(teammate.Navigation.Destination, Is.EqualTo(teammateGoal));
            }
            finally
            {
                command.EndDevelopmentTraining();
                if (isolatedSurface.valid) isolatedSurface.Remove();
                if (surfaceData != null) Object.Destroy(surfaceData);
                if (surfaceObject != null) Object.Destroy(surfaceObject);
                Object.Destroy(panel);
                Time.timeScale = 1;
            }
        }

        [UnityTest]
        public IEnumerator MixedRosterRestoresGroupOrderActiveMemberAndIndependentQueuedMoves()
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
                foreach (var role in MatchCoreRules.PreReleaseRoles.Select(role => role.Id).Append(ClassSkills.Medic))
                    Assert.That(panel.Roster.Add(role), Is.EqualTo(FormationIssue.None));
                Assert.That(panel.TryStartTraining(), Is.True);
                var selection = command.GetComponent<UnitSelection>();
                var first = command.DevelopmentTrainingUnits[0];
                var other = command.DevelopmentTrainingUnits[7];
                int firstId = first.DeploymentMember.Id, otherId = other.DeploymentMember.Id;
                selection.SelectSingle(first, false);
                selection.SelectSingle(other, true);
                selection.SetGroup(9);
                command.CycleDevelopmentActiveMember();
                Assert.That(command.DevelopmentSelectedUnits.Select(unit => unit.DeploymentMember.Id),
                    Is.EqualTo(new[] { otherId, firstId }));
                Assert.That(command.DevelopmentSkillMember.Member.Id, Is.EqualTo(otherId));

                Vector3 origin = first.transform.position;
                var points = new[] { Vector3.forward, Vector3.right, Vector3.back, Vector3.left }
                    .Select(direction => Ground(origin + direction * 18))
                    .Where(point => point.HasValue).Select(point => point.Value).Take(3).ToArray();
                Assert.That(points.Length, Is.EqualTo(3));
                Assert.That(command.MoveSelected(points[0]).MovedCount, Is.EqualTo(2));
                Assert.That(command.QueueSelectedMove(points[1]).MovedCount, Is.EqualTo(2));
                Assert.That(command.QueueSelectedMove(points[2]).MovedCount, Is.EqualTo(2));
                var savedFirst = panel.Roster.StateFor(first.DeploymentMember).QueuedMoves.ToArray();
                var savedOther = panel.Roster.StateFor(other.DeploymentMember).QueuedMoves.ToArray();
                Assert.That(savedFirst, Has.Length.EqualTo(2));
                Assert.That(savedOther, Has.Length.EqualTo(2));
                Assert.That(savedFirst[0], Is.Not.EqualTo(savedOther[0]));

                command.SetDevelopmentTrainingPaused(true);
                Assert.That(panel.SaveSessionCheckpoint(), Is.True);
                selection.ClearGroup(9);
                Assert.That(panel.LoadSessionCheckpoint(), Is.True);
                Assert.That(command.DevelopmentTrainingPaused, Is.True);
                Assert.That(command.DevelopmentSelectedUnits.Select(unit => unit.DeploymentMember.Id),
                    Is.EqualTo(new[] { otherId, firstId }));
                Assert.That(command.DevelopmentSkillMember.Member.Id, Is.EqualTo(otherId));

                first = command.DevelopmentTrainingUnits.Single(unit => unit.DeploymentMember.Id == firstId);
                other = command.DevelopmentTrainingUnits.Single(unit => unit.DeploymentMember.Id == otherId);
                var firstQueue = panel.Roster.StateFor(first.DeploymentMember).QueuedMoves;
                var otherQueue = panel.Roster.StateFor(other.DeploymentMember).QueuedMoves;
                Assert.That(firstQueue, Is.EqualTo(savedFirst));
                Assert.That(otherQueue, Is.EqualTo(savedOther));

                command.SetDevelopmentTrainingPaused(false);
                selection.SelectGroup(9);
                Assert.That(command.DevelopmentSelectedUnits.Select(unit => unit.DeploymentMember.Id),
                    Is.EqualTo(new[] { firstId, otherId }));
                // Only the first member has finished their current segment.
                Assert.That(first.Navigation.Agent.Warp(first.Navigation.Destination), Is.True);
                command.AdvanceDevelopmentQueuedMoves();
                Assert.That(firstQueue, Is.EqualTo(savedFirst.Skip(1)));
                Assert.That(otherQueue, Is.EqualTo(savedOther));
                Assert.That(Vector3.Distance(first.Navigation.Destination, savedFirst[0]), Is.LessThan(.35f));

                selection.SelectSingle(other, false);
                Assert.That(command.MoveSelected(points[0]).MovedCount, Is.EqualTo(1));
                Assert.That(otherQueue, Is.Empty);
                Assert.That(firstQueue, Is.EqualTo(savedFirst.Skip(1)));

                Vector3? Ground(Vector3 target) =>
                    first.Navigation.TrySpawnPosition(target, 1, out var point) &&
                    first.Navigation.TryPlan(point, new UnityEngine.AI.NavMeshPath()) ? point : null;
            }
            finally
            {
                command.EndDevelopmentTraining();
                Object.Destroy(panel);
            }
        }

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
        public IEnumerator ResearchInteractionKeepsItsOwnerThroughCancelAndContinue()
        {
            yield return SceneManager.LoadSceneAsync("Map01");
            yield return null;
            var command = Object.FindFirstObjectByType<UnitCommand>();
            Object.Destroy(command.GetComponent<FormationPanel>());
            yield return null;
            var panel = command.OpenDevelopmentRoster();
            var folder = Path.Combine(Path.GetTempPath(), "tf-qa-research-order-" + Guid.NewGuid().ToString("N"));
            try
            {
                Assert.That(panel.Roster.Add(DevelopmentRoleCatalog.LogisticsRoleId), Is.EqualTo(FormationIssue.None));
                Assert.That(panel.Roster.Add(ClassSkills.Rifleman), Is.EqualTo(FormationIssue.None));
                Assert.That(panel.TryStartTraining(), Is.True);
                var owner = command.DevelopmentTrainingUnits[0];
                var teammate = command.DevelopmentTrainingUnits[1];
                var site = command.DevelopmentExplorationObjectives.Single(row => row.Id == SurvivalObjectiveRules.Research);
                var weather = command.TrainingEnvironment.Weather.Snapshot;
                weather.options.fixedKind = WeatherKind.Clear;
                weather.options.fixedLevel = 0;
                Assert.That(command.TrainingEnvironment.Weather.TryRestore(weather), Is.True);
                panel.Roster.Advance(site.AvailableAt + .25);
                panel.Roster.Reveals.Add(site.Point, panel.Roster.Clock,
                    new VisionSettings.FlareSettings { radius = 100, durationSeconds = 5 }, planar: true);
                command.SelectDevelopmentMember(owner.DeploymentMember, focusCamera: false);

                Vector3 start = default;
                for (int i = 0; i < 8; i++)
                {
                    var offset = Quaternion.Euler(0, 45 * i, 0) * (12 * Vector3.forward);
                    if (owner.Navigation.TrySpawnPosition(site.Point + offset, .35f, out start) &&
                        owner.Navigation.Agent.Warp(start) && !command.CanRecordDevelopmentObjective(site) &&
                        command.RequestDevelopmentResearch(site))
                        break;
                }

                Assert.That(command.DevelopmentResearchStatus, Is.EqualTo(SkillResult.Moving));
                var input = Object.FindFirstObjectByType<RtsInputController>();
                Assert.That(input.CancelDevelopmentTrainingGesture(), Is.True);
                Assert.That(command.DevelopmentResearchStatus, Is.EqualTo(SkillResult.Cancelled));
                Assert.That(owner.Navigation.HasDestination, Is.False);
                Assert.That(site.Completed, Is.False);
                Assert.That(command.RequestDevelopmentResearch(site), Is.True);
                Assert.That(command.RequestDevelopmentResearch(site), Is.False);

                int ownerId = owner.DeploymentMember.Id;
                int teammateId = teammate.DeploymentMember.Id;
                decimal experience = command.DevelopmentSkillMember.Progression.TotalEarnedExperience;
                command.SelectDevelopmentMember(teammate.DeploymentMember, focusCamera: false);
                var store = new DevelopmentTrainingStore(folder);
                command.SetDevelopmentTrainingPaused(true);
                var checkpoint = command.CaptureDevelopmentCheckpoint();
                Assert.That(checkpoint.ResearchApproach.OwnerId, Is.EqualTo(ownerId));
                Assert.That(checkpoint.ResearchApproach.ObjectiveId, Is.EqualTo(site.Id));
                var file = panel.ExportTrainingCheckpoint(store);
                Assert.That(file, Is.Not.Null);

                var invalidOrder = store.Import(file);
                Assert.That(invalidOrder, Is.Not.Null);
                var invalidOwner = invalidOrder.Members.Single(row => row.Id == ownerId);
                invalidOwner.Destination += 10 * Vector3.up;
                invalidOrder.ResearchApproach.Destination = invalidOwner.Destination;
                Assert.That(panel.RestoreTrainingCheckpoint(invalidOrder), Is.True);
                Assert.That(command.DevelopmentResearchStatus, Is.EqualTo(SkillResult.NoPath));
                Assert.That(command.CaptureDevelopmentCheckpoint().ResearchApproach, Is.Null);
                Assert.That(command.DevelopmentExplorationObjectives.Single(row => row.Id == site.Id).Completed, Is.False);

                command.EndDevelopmentTraining();
                Assert.That(panel.ImportTrainingCheckpoint(store, file), Is.True);
                var resumed = command.DevelopmentExplorationObjectives.Single(row => row.Id == site.Id);
                owner = command.DevelopmentTrainingUnits.Single(unit => unit.DeploymentMember.Id == ownerId);
                teammate = command.DevelopmentTrainingUnits.Single(unit => unit.DeploymentMember.Id == teammateId);
                Assert.That(command.DevelopmentTrainingPaused, Is.True);
                Assert.That(command.DevelopmentSkillMember.Member.Id, Is.EqualTo(teammateId));
                Assert.That(command.DevelopmentResearchStatus, Is.EqualTo(SkillResult.Moving));
                Assert.That(teammate.Navigation.Agent.Warp(resumed.Point + Vector3.right), Is.True);
                command.AdvanceDevelopmentResearch();
                Assert.That(resumed.Completed, Is.False);
                command.SetDevelopmentTrainingPaused(false);
                command.AdvanceDevelopmentResearch();
                Assert.That(resumed.Completed, Is.False, "The selected teammate cannot finish the reserved order.");

                float deadline = Time.realtimeSinceStartup + 20;
                while (!resumed.Completed && Time.realtimeSinceStartup < deadline) yield return null;

                Assert.That(resumed.Completed, Is.True, command.DevelopmentResearchStatus.ToString());
                Assert.That(command.DevelopmentResearchStatus, Is.EqualTo(SkillResult.Applied));
                Assert.That(command.RequestDevelopmentResearch(resumed), Is.False);
                var completed = command.CaptureDevelopmentCheckpoint();
                Assert.That(completed.ResearchApproach, Is.Null);
                Assert.That(completed.CompletedExplorationObjectives, Is.EqualTo(new[] { site.Id }));
                command.SelectDevelopmentMember(owner.DeploymentMember, focusCamera: false);
                Assert.That(command.DevelopmentSkillMember.Progression.TotalEarnedExperience, Is.EqualTo(experience));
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
