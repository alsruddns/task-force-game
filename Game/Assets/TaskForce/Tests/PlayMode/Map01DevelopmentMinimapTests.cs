using System.Collections;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace TaskForce.Rts.Tests
{
    public sealed class Map01DevelopmentMinimapTests
    {
        [UnityTest]
        public IEnumerator MapConsumesPointerInputAndKeepsSharedDiscoverySeparateFromPublicRescue()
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
                var logistics = panel.Roster.Selected;
                logistics.Progression.AwardExperience(1000);
                Assert.That(logistics.Invest(GrowthSkill.W), Is.EqualTo(InvestmentResult.Applied));
                Assert.That(panel.Roster.Add("bio-enhanced-operative"), Is.EqualTo(FormationIssue.None));
                Assert.That(panel.TryStartTraining(expedition: true), Is.True);
                var input = command.GetComponent<RtsInputController>();
                var camera = Object.FindFirstObjectByType<RtsCameraController>();
                var unit = command.DevelopmentTrainingUnits.First(unit => unit.DeploymentMember == logistics.Member);
                var map = DevelopmentRosterPanel.DevelopmentMapScreenRect;
                var bounds = command.MinimapLayout.Bounds;
                Vector2 ScreenPoint(Vector3 point) => map.min +
                    Vector2.Scale(map.size, PrototypeHud.MapCoordinates(bounds, MapRoute.Flat(point)));

                Assert.That(command.DevelopmentPublicRescuePoint, Is.Null);
                var known = command.DevelopmentMapRegions.Single(row => row.Region.id == "research");
                var unknown = command.DevelopmentMapRegions.Single(row => row.Region.id == "forest-checkpoint");
                Assert.That(command.DevelopmentRegionDiscovered(known.Region.id), Is.False);
                Assert.That(command.DevelopmentRegionDiscovered(unknown.Region.id), Is.False);

                Assert.That(input.ReadDevelopmentUiPointer(ScreenPoint(unit.transform.position), true, false), Is.True);
                Assert.That(command.DevelopmentSkillMember, Is.SameAs(logistics));
                Assert.That(input.ReadDevelopmentUiPointer(ScreenPoint(known.Point), true, false), Is.True);
                Assert.That(Vector2.Distance(camera.Focus, MapRoute.Flat(known.Point)), Is.LessThan(.5f));
                Assert.That(command.DevelopmentRegionDiscovered(known.Region.id), Is.False);

                Assert.That(unit.Navigation.TrySpawnPosition(unit.transform.position + Vector3.forward * 30, 5, out var destination), Is.True);
                var order = ScreenPoint(destination);
                Assert.That(command.BeginDevelopmentSupply(GrowthSkill.W), Is.True);
                Assert.That(input.ReadDevelopmentUiPointer(order, true, true), Is.True);
                Assert.That(command.DevelopmentSupplyAiming, Is.True);
                Assert.That(unit.Navigation.HasDestination, Is.False);
                Assert.That(command.CancelDevelopmentSupply(), Is.True);

                Assert.That(input.ReadDevelopmentUiPointer(new Vector2(Screen.width - 2, Screen.height / 2), false, true), Is.True);
                Assert.That(unit.Navigation.HasDestination, Is.False);
                Assert.That(input.ReadDevelopmentUiPointer(order, false, true), Is.True);
                Assert.That(unit.Navigation.HasDestination, Is.True);
                Assert.That(Vector3.Distance(unit.Navigation.Destination, destination), Is.LessThan(1));

                panel.Roster.Reveals.Add(known.Point, panel.Roster.Clock,
                    new VisionSettings.FlareSettings { radius = 100, durationSeconds = 5 }, planar: true);
                command.UpdateDevelopmentDiscovery();
                Assert.That(command.DevelopmentRegionDiscovered(known.Region.id), Is.True);
                Assert.That(command.DevelopmentRegionDiscovered(unknown.Region.id), Is.False);
                panel.Roster.Advance(6);
                Assert.That(command.HasDevelopmentReveal(known.Point), Is.False);
                command.SetDevelopmentTrainingPaused(true);
                var saved = command.CaptureDevelopmentCheckpoint();
                saved.DiscoveredRegions = new[] { known.Region.id };
                saved = DevelopmentTrainingStore.Decode(DevelopmentTrainingStore.Encode(saved));
                Assert.That(command.RestoreDevelopmentCheckpoint(saved), Is.Not.Null);
                Assert.That(command.CaptureDevelopmentCheckpoint().DiscoveredRegions, Is.EqualTo(new[] { known.Region.id }));
                Assert.That(command.DevelopmentRegionDiscovered(known.Region.id), Is.True);
                Assert.That(command.DevelopmentRegionDiscovered(unknown.Region.id), Is.False);

                var rescue = command.TrainingExpedition.Rescue;
                rescue.Advance(rescue.SecondsLeft + .01);
                Assert.That(command.DevelopmentPublicRescuePoint, Is.EqualTo(rescue.VisibleSite));
                Assert.That(command.DevelopmentPublicRescuePoint, Is.Not.Null);
                Assert.That(command.DevelopmentRegionDiscovered(unknown.Region.id), Is.False);
            }
            finally
            {
                Object.Destroy(panel);
            }
            yield return null;
        }
    }
}
