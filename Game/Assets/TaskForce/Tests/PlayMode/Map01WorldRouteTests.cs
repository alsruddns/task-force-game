using System;
using System.Collections;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UI;
using Object = UnityEngine.Object;

namespace TaskForce.Rts.Tests
{
    public sealed class Map01WorldRouteTests
    {
        [UnityTest]
        public IEnumerator BakedWorldConnectsAllRegionsToRescuesAndExecutesTwoOrders()
        {
            yield return SceneManager.LoadSceneAsync("Map01");
            yield return null;
            var layout = Resources.FindObjectsOfTypeAll<Map01Layout>()[0];
            foreach (var region in layout.regions)
            for (int i = 0; i < layout.rescueCandidates.Length; i++)
            {
                Assert.That(MapRoute.TryMeasure(region.center, layout.rescueCandidates[i], out float distance, out string reason),
                    Is.True, $"{region.id} → {Map01Layout.RescueId(i)}: {reason}");
                Assert.That(distance / layout.WalkMetersPerSecond, Is.LessThan(300f));
            }
            var start = MapRoute.Flat(layout.formationStart);
            for (int col = 0; col < Map01Layout.SectorsPerSide; col++)
            for (int row = 0; row < Map01Layout.SectorsPerSide; row++)
                Assert.That(MapRoute.SectorSamples(layout.Sector(col, row)).Any(p => MapRoute.TryMeasure(start, p, out _, out _)),
                    Is.True, $"Sector {col + 1}-{row + 1} is disconnected.");
            foreach (var point in layout.wavePoints)
                Assert.That(MapRoute.TryMeasure(start, point, out _, out _), Is.True, $"Wave candidate {point} is disconnected.");
            Assert.That(MapRoute.TryGround(new Vector2(-1490, 188), out _), Is.False, "Unbridged river must be water.");
            Assert.That(MapRoute.TryGround(new Vector2(1505, 0), out _), Is.False);

            GameObject.Find("Use default squad").GetComponent<Button>().onClick.Invoke();
            yield return null;
            var command = Object.FindFirstObjectByType<UnitCommand>();
            var selection = Object.FindFirstObjectByType<UnitSelection>();
            var unit = selection.Units[0];
            selection.SelectSingle(unit, false);
            float originalTimeScale = Time.timeScale;
            try
            {
                Time.timeScale = 8f;
                yield return TimeOrder(layout.regions[0], 3);
                yield return TimeOrder(layout.regions[4], 1);
            }
            finally
            {
                Time.timeScale = originalTimeScale;
            }

            IEnumerator TimeOrder(Map01Layout.Region region, int destination)
            {
                Assert.That(MapRoute.TryGround(region.center, out var from), Is.True);
                Assert.That(MapRoute.TryGround(layout.rescueCandidates[destination], out var to), Is.True);
                Assert.That(MapRoute.TryMeasure(region.center, layout.rescueCandidates[destination], out float meters, out _), Is.True);
                unit.Navigation.Stop();
                Assert.That(unit.Navigation.Agent.Warp(from), Is.True);
                Assert.That(command.MoveSelected(to).Status, Is.EqualTo(MoveCommandStatus.Success));
                double started = Time.timeAsDouble;
                double deadline = started + meters / layout.WalkMetersPerSecond + 20;
                while (Vector3.Distance(unit.transform.position, to) > .6f && Time.timeAsDouble < deadline)
                    yield return null;
                Assert.That(Vector3.Distance(unit.transform.position, to), Is.LessThanOrEqualTo(.6f));
                Debug.Log(FormattableString.Invariant(
                    $"MAP01B played {region.id} → {Map01Layout.RescueId(destination)}; {meters:0.0} m; {Time.timeAsDouble - started:0.00} simulated seconds (8× clock)."));
            }
        }
    }
}
