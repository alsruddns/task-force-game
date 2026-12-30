using System.Linq;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace TaskForce.Rts.Tests
{
    public sealed class Map01ObjectiveRegionIdentityTests
    {
        [Test]
        public void HiddenObjectiveUsesItsAuthoredRegionEvenWhenWeatherBoundsAreClipped()
        {
            var asset = AssetDatabase.LoadAssetAtPath<Map01Layout>("Assets/TaskForce/Data/Map01Layout.asset");
            Assert.That(asset, Is.Not.Null);
            var map = Object.Instantiate(asset);
            try
            {
                var objective = map.objectivePoints.Single(row => row.id == SurvivalObjectiveRules.Rescue);
                var site = new SurvivalObjectives.Site(objective.id, objective.region, objective.position, objective.floor, 300);
                Assert.That(SurvivalObjectives.ValidPoint(map, objective), Is.True);
                Assert.That(map.TryGetRegion(site.Region, out var region), Is.True);
                var center = new Vector3(region.center.x, 0, region.center.y);

                var weather = new RegionalWeather(new RegionalWeatherSettings { regionWidth = 1500 }, map.Bounds, map.regions);
                Assert.That(weather.TryBounds(site.Region, out var weatherArea), Is.True);
                Assert.That(weatherArea.center, Is.Not.EqualTo(region.center));
                Assert.That(PrototypeHud.TryObjectiveMapFocus(map, site, false, out var hidden), Is.True);
                Assert.That(hidden, Is.EqualTo(center).And.Not.EqualTo(objective.position));
                Assert.That(PrototypeHud.TryObjectiveMapFocus(map, site, true, out var visible), Is.True);
                Assert.That(visible, Is.EqualTo(objective.position));

                var unknown = new SurvivalObjectives.Site(objective.id, "unregistered-fixture", objective.position, objective.floor, 300);
                Assert.That(PrototypeHud.TryObjectiveMapFocus(map, unknown, false, out var missing), Is.False);
                Assert.That(missing, Is.EqualTo(Vector3.zero));

                map.regions = map.regions.Append(region).ToArray();
                Assert.That(map.TryGetRegion(site.Region, out _), Is.False);
                Assert.That(SurvivalObjectives.ValidPoint(map, objective), Is.False);
                Assert.That(PrototypeHud.TryObjectiveMapFocus(map, site, false, out var ambiguous), Is.False);
                Assert.That(ambiguous, Is.EqualTo(Vector3.zero));
                Assert.That(asset.regions.Count(row => row.id == site.Region), Is.EqualTo(1));
            }
            finally { Object.DestroyImmediate(map); }
        }
    }
}
