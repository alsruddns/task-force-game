using System.Collections;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UI;

namespace TaskForce.Rts.Tests
{
    public sealed class Map01FloorTests
    {
        private UnitCommand command;
        private UnitSelection selection;
        private MapFloorRules floors;
        private SquadUnit unit;
        private static readonly Vector3 Anchor = new(-1090, 0, -1165);

        [UnitySetUp]
        public IEnumerator OpenLayeredPreview()
        {
            yield return SceneManager.LoadSceneAsync("Map01Floors");
            yield return null;
            command = Object.FindFirstObjectByType<UnitCommand>();
            command.ProbeProfile = new TraitProfile();
            GameObject.Find("Use default squad").GetComponent<Button>().onClick.Invoke();
            yield return null;

            selection = Object.FindFirstObjectByType<UnitSelection>();
            floors = command.FloorRules;
            unit = selection.Units[0];
            for (int i = selection.Units.Count - 1; i > 0; i--)
                selection.Units[i].gameObject.SetActive(false);
            selection.SelectSingle(unit, false);
        }

        [UnityTest]
        public IEnumerator ExplorationShadeFollowsTheDisplayedAnnexFloor()
        {
            Assert.That(unit.Navigation.Agent.Warp(Anchor), Is.True);
            yield return null;
            var encounter = command.ActiveEncounter;
            var view = GameObject.Find("Floor View Button").GetComponent<Button>();
            var camera = command.GetComponent<RtsInputController>().CameraController;

            Assert.That(floors.DisplayedFloor, Is.EqualTo(1));
            Assert.That(floors.DisplayedExplorationPoint(Anchor).y, Is.EqualTo(0).Within(.01));
            encounter.ReadExplorationShade();
            var detail = encounter.LayeredExplorationShade;
            Assert.That(detail, Is.Not.Null);
            var rect = encounter.LayeredExplorationShadeBounds;
            var uv = (MapRoute.Flat(Anchor) - rect.min) / rect.size;
            int x = Mathf.FloorToInt(uv.x * detail.width);
            int y = Mathf.FloorToInt(uv.y * detail.height);
            byte ShadeAtAnnex() => detail.GetPixels32()[y * detail.width + x].a;

            Assert.That(ShadeAtAnnex(), Is.Zero);
            var shadeObject = GameObject.Find("Minimap floor exploration shade");
            Assert.That(shadeObject, Is.Not.Null);
            var image = shadeObject.GetComponent<RawImage>();
            Assert.That(image.rectTransform.anchorMin, Is.EqualTo((rect.min - command.MinimapLayout.Bounds.min) /
                command.MinimapLayout.Bounds.size));
            Assert.That(image.texture, Is.SameAs(detail));
            Assert.That(image.raycastTarget, Is.False);
            Assert.That(camera.ViewCamera.GetComponent<Map01ExplorationCamera>().Encounter, Is.SameAs(encounter));

            view.onClick.Invoke(); // Manual ground floor.
            view.onClick.Invoke(); // Manual upper floor.
            Assert.That(floors.DisplayedFloor, Is.EqualTo(2));
            Assert.That(floors.DisplayedExplorationPoint(Anchor).y, Is.EqualTo(5).Within(.01));
            encounter.ReadExplorationShade();
            Assert.That(ShadeAtAnnex(), Is.GreaterThan(0));
            camera.ResetViewAngleAndZoom();
            Assert.That(floors.DisplayedFloor, Is.EqualTo(2));

            Assert.That(unit.Navigation.Agent.Warp(Anchor + Vector3.up * 5), Is.True);
            view.onClick.Invoke(); // Manual third floor.
            view.onClick.Invoke(); // Automatic, following the selected member on the upper floor.
            Assert.That(floors.AutomaticDisplay, Is.True);
            Assert.That(floors.DisplayedFloor, Is.EqualTo(2));
            yield return new WaitForSecondsRealtime(.6f);
            Assert.That(ShadeAtAnnex(), Is.Zero);
            Assert.That(image.texture, Is.SameAs(detail));
        }

        [UnityTest]
        public IEnumerator GroundOrdersTraverseBothRampsAndTheConnectingPassage()
        {
            Assert.That(command.AcceptsWorldInput, Is.True);
            var setup = new NavMeshPath();
            Assert.That(unit.Navigation.TryPlan(Anchor + Vector3.up * 10, setup), Is.True, "1F to 3F path");
            float pathLength = 0;
            for (int i = 1; i < setup.corners.Length; i++)
                pathLength += Vector3.Distance(setup.corners[i - 1], setup.corners[i]);
            Assert.That(pathLength, Is.GreaterThan(75), "A complete path must go around via the connectors.");

            AssertSelectionFloor(UiText.Get("SelectionFloor", 1, 4, 1));
            yield return MoveTo(Anchor + Vector3.up * 5, 2);
            yield return MoveTo(Anchor + Vector3.up * 10, 3);
            Assert.That(floors.DisplayedFloor, Is.EqualTo(3));
            Ray throughRoof = new(Anchor + Vector3.up * 20, Vector3.down);
            int mask = LayerMask.GetMask("Ground", "Obstacle");
            Assert.That(floors.Pick(throughRoof, 25, mask, out var highPick), Is.True);
            Assert.That(highPick.point.y, Is.EqualTo(10f).Within(.01f));
            GameObject.Find("Floor View Button").GetComponent<Button>().onClick.Invoke();
            Assert.That(floors.DisplayedFloor, Is.EqualTo(1));
            Assert.That(floors.Pick(throughRoof, 25, mask, out var lowPick), Is.True);
            Assert.That(lowPick.point.y, Is.EqualTo(0f).Within(.01f));
            Assert.That(floors.FloorAt(unit.transform.position), Is.EqualTo(3), "Presentation does not move the unit.");
            AssertSelectionFloor(UiText.Get("SelectionFloor", 1, 4, 3));

            var other = selection.Units[1];
            other.gameObject.SetActive(true);
            Assert.That(floors.FloorAt(other.transform.position), Is.EqualTo(1));
            selection.SelectSingle(other, true);
            AssertSelectionFloor(UiText.Get("SelectionMixedFloors", 2, 4));
            string language = UiText.PreferredLanguage;
            try
            {
                UiText.SetLanguage(UiText.EnglishCode, persist: false);
                AssertSelectionFloor("2/4 · Mixed floors");
                if (UiText.KoreanAvailable)
                {
                    UiText.SetLanguage(UiText.KoreanCode, persist: false);
                    AssertSelectionFloor("2/4 · 여러 층");
                }
            }
            finally { UiText.SetLanguage(language, persist: false); }
            other.gameObject.SetActive(false);
            AssertSelectionFloor(UiText.Get("SelectionFloor", 1, 4, 3));
            Assert.That(command.MoveSelected(Anchor + Vector3.up * 18).Status, Is.EqualTo(MoveCommandStatus.NoWalkableFloor));
            Assert.That(GameObject.Find("Status").GetComponent<Text>().text, Is.EqualTo(UiText.Get("NoWalkableFloor")));
            yield return MoveTo(Anchor, 1);
        }

        [UnityTest]
        public IEnumerator PointerWalksUpAndDownAndAnUnsupportedFloorKeepsTheAcceptedRoute()
        {
            var view = GameObject.Find("Floor View Button").GetComponent<Button>();
            view.onClick.Invoke();
            view.onClick.Invoke();
            Assert.That(floors.DisplayedFloor, Is.EqualTo(2));
            var input = command.GetComponent<RtsInputController>();
            var camera = input.CameraController.ViewCamera;
            Vector3 upstairs = Anchor + Vector3.up * 5;
            camera.transform.SetPositionAndRotation(upstairs + Vector3.up * 100, Quaternion.Euler(90, 0, 0));
            input.IssueWorldMove(camera.WorldToScreenPoint(upstairs));
            Assert.That(command.LastResult.Status, Is.EqualTo(MoveCommandStatus.Success));
            var destination = unit.Navigation.Destination;
            Assert.That(floors.FloorAt(destination), Is.EqualTo(2));

            Assert.That(command.MoveSelected(Anchor + Vector3.up * 18).Status, Is.EqualTo(MoveCommandStatus.NoWalkableFloor));
            Assert.That(GameObject.Find("Status").GetComponent<Text>().text, Is.EqualTo(UiText.Get("NoWalkableFloor")));
            Assert.That(unit.Navigation.Destination, Is.EqualTo(destination));
            yield return WaitForDestination(upstairs, 2);
            yield return MoveTo(upstairs + Vector3.right * 5, 2);

            view.onClick.Invoke(); // Floor 3
            view.onClick.Invoke(); // Automatic
            view.onClick.Invoke(); // Floor 1
            Assert.That(floors.DisplayedFloor, Is.EqualTo(1));
            camera.transform.SetPositionAndRotation(Anchor + Vector3.up * 100, Quaternion.Euler(90, 0, 0));
            input.IssueWorldMove(camera.WorldToScreenPoint(Anchor));
            Assert.That(command.LastResult.Status, Is.EqualTo(MoveCommandStatus.Success));
            yield return WaitForDestination(Anchor, 1);
        }

        [UnityTest]
        public IEnumerator RampInteractionUsesTheHitFloorDuringAnOutAndBackMove()
        {
            Assert.That(unit.Navigation.Agent.Warp(Anchor), Is.True);
            yield return null;
            var input = command.GetComponent<RtsInputController>();
            var view = GameObject.Find("Floor View Button").GetComponent<Button>();
            int mask = LayerMask.GetMask("Ground", "Obstacle");
            var firstRamp = GameObject.Find("F1 to F2").GetComponent<Collider>();
            var secondRamp = GameObject.Find("F2 to F3").GetComponent<Collider>();

            Ray DownAt(float x, float z) => new(Anchor + new Vector3(x, 20, z), Vector3.down);

            void CheckRamp(Ray ray, Collider ramp, int expectedFloor, bool visible)
            {
                Assert.That(ramp.Raycast(ray, out var rampHit, 30), Is.True);
                Assert.That(floors.FloorAt(rampHit.point), Is.EqualTo(expectedFloor));
                bool picked = floors.Pick(ray, 30, mask, out var hit);
                Assert.That(picked && hit.collider == ramp, Is.EqualTo(visible));
                bool hasSurface = floors.TryDisplayedTerrainSurface(MapRoute.Flat(rampHit.point), out _, out var surfaceFloor);
                if (visible)
                {
                    Assert.That(hasSurface, Is.True);
                    Assert.That(surfaceFloor, Is.EqualTo(expectedFloor));
                }
                else if (hasSurface)
                    Assert.That(surfaceFloor, Is.LessThan(expectedFloor));
            }

            CheckRamp(DownAt(-6, 39), firstRamp, 1, visible: true);
            CheckRamp(DownAt(-6, 21), firstRamp, 2, visible: false);

            view.onClick.Invoke(); // Manual 1F.
            view.onClick.Invoke(); // Manual 2F.
            CheckRamp(DownAt(-6, 21), firstRamp, 2, visible: true);
            Assert.That(input.TryIssueMinimapMove(MapRoute.Flat(Anchor), append: false), Is.True);
            yield return WaitForDestination(Anchor + Vector3.up * 5, 2);

            CheckRamp(DownAt(0, -24), secondRamp, 3, visible: false);
            view.onClick.Invoke(); // Manual 3F.
            CheckRamp(DownAt(0, -24), secondRamp, 3, visible: true);
            Assert.That(input.TryIssueMinimapMove(MapRoute.Flat(Anchor), append: false), Is.True);
            yield return WaitForDestination(Anchor + Vector3.up * 10, 3);

            view.onClick.Invoke(); // Automatic, still following the member on 3F.
            view.onClick.Invoke(); // Manual 1F.
            Assert.That(input.TryIssueMinimapMove(MapRoute.Flat(Anchor), append: false), Is.True);
            yield return WaitForDestination(Anchor, 1);
        }

        [UnityTest]
        public IEnumerator MinimapUsesVisibleFloorAndCanAppendWithoutReplacingAcceptedMove()
        {
            var view = GameObject.Find("Floor View Button").GetComponent<Button>();
            var input = command.GetComponent<RtsInputController>();
            view.onClick.Invoke();
            view.onClick.Invoke();
            Assert.That(floors.DisplayedFloor, Is.EqualTo(2));
            Assert.That(input.TryIssueMinimapMove(MapRoute.Flat(Anchor), append: false), Is.True);
            var upperDestination = unit.Navigation.Destination;
            Assert.That(floors.FloorAt(upperDestination), Is.EqualTo(2));

            view.onClick.Invoke(); // Floor 3
            view.onClick.Invoke(); // Automatic
            view.onClick.Invoke(); // Floor 1
            Assert.That(floors.DisplayedFloor, Is.EqualTo(1));
            Assert.That(input.TryIssueMinimapMove(MapRoute.Flat(Anchor), append: true), Is.True);
            Assert.That(unit.Navigation.Destination, Is.EqualTo(upperDestination));
            Assert.That(unit.SkillOrders.Pending, Is.EqualTo(1));

            var bounds = command.MinimapLayout.Bounds;
            Assert.That(input.TryIssueMinimapMove(bounds.max + Vector2.one, append: false), Is.False);
            Assert.That(unit.Navigation.Destination, Is.EqualTo(upperDestination));
            Assert.That(unit.SkillOrders.Pending, Is.EqualTo(1));

            Assert.That(input.TryIssueMinimapMove(MapRoute.Flat(Anchor), append: false), Is.True);
            Assert.That(floors.FloorAt(unit.Navigation.Destination), Is.EqualTo(1));
            Assert.That(unit.SkillOrders.Pending, Is.Zero);
            yield return null;
        }

        [UnityTest]
        public IEnumerator SharedSightRespectsFloorAndSightZonesUntilAFlareRevealsThem()
        {
            Vector3 upper = Anchor + new Vector3(10, 10, 0);
            Vector3 clear = Anchor + new Vector3(38, 0, 0);
            Vector3 obscured = Anchor + new Vector3(38, 0, 10);
            Assert.That(unit.Navigation.Agent.Warp(clear), Is.True);
            var encounter = command.ActiveEncounter;
            encounter.WorldTime.TryRestore(new WorldTimeState(180));
            Assert.That(encounter.VisionSettings.RangeAtFloor(1), Is.EqualTo(200));
            Assert.That(encounter.VisionSettings.RangeAtFloor(1, true), Is.EqualTo(150));
            Assert.That(encounter.VisionSettings.RangeAtFloor(3, true), Is.EqualTo(250));
            Assert.That(encounter.VisionSettings.RangeAtFloor(3), Is.EqualTo(300));
            Assert.That(encounter.CanSquadSee(upper), Is.False, "1F cannot reveal 3F normally.");
            Assert.That(unit.Navigation.Agent.Warp(upper), Is.True);
            Assert.That(floors.FloorAt(unit.transform.position), Is.EqualTo(3));
            Assert.That(encounter.CanSquadSee(clear), Is.True, "An unobstructed lower floor is visible.");
            Assert.That(encounter.CanSquadSee(obscured), Is.False, "The editor sight zone occludes the lower floor.");
            Assert.That(encounter.CanSquadSee(Anchor), Is.False, "The tagged deck occludes ground immediately below it.");

            Assert.That(unit.Navigation.Agent.Warp(clear), Is.True);
            var flare = GameObject.Find("Test Flare Button").GetComponent<Button>();
            Assert.That(flare.gameObject.activeInHierarchy, Is.True);
            encounter.AddTestFlare(Anchor);
            Assert.That(encounter.CanSquadSee(upper), Is.True);
            Assert.That(encounter.FlareVision.Covers(Anchor + new Vector3(300, 10, 0), Time.timeAsDouble), Is.True);
            Assert.That(encounter.FlareVision.Covers(Anchor + new Vector3(300.01f, 10, 0), Time.timeAsDouble), Is.False);
            Assert.That(encounter.FlareVision.Covers(upper, Time.timeAsDouble + 21), Is.False);
            yield return null;
        }

        [Test]
        public void PlacementChecksFootprintFloorSupportAndExistingMarkers()
        {
            int startingMarkers = floors.transform.childCount;
            var allowed = Anchor + new Vector3(-6, 0, 0);
            Assert.That(floors.RequestPlacement(allowed), Is.EqualTo(MapPlacementResult.Placed));
            Assert.That(floors.RequestPlacement(allowed + Vector3.right), Is.EqualTo(MapPlacementResult.Occupied));
            Assert.That(floors.RequestPlacement(allowed + Vector3.up * 5), Is.EqualTo(MapPlacementResult.Placed));
            Assert.That(floors.RequestPlacement(allowed + Vector3.up * 5.65f), Is.EqualTo(MapPlacementResult.UnsupportedFloor));
            Assert.That(floors.RequestPlacement(Anchor + new Vector3(5, 0, 0)), Is.EqualTo(MapPlacementResult.ForbiddenTerrain));
            Assert.That(floors.RequestPlacement(Anchor + new Vector3(2.5f, 0, 0)), Is.EqualTo(MapPlacementResult.ForbiddenTerrain));
            Assert.That(floors.RequestPlacement(new Vector3(1499.5f, 0, 0)), Is.EqualTo(MapPlacementResult.OutsideMap));
            Assert.That(floors.transform.childCount, Is.EqualTo(startingMarkers + 2));
            Assert.That(GameObject.Find("Placement Test Button"), Is.Not.Null);
        }

        private static void AssertSelectionFloor(string expected)
        {
            var label = GameObject.Find("Selected").GetComponent<Text>();
            Assert.That(label.text, Is.EqualTo(expected));
            var generator = new TextGenerator();
            Assert.That(generator.Populate(label.text, label.GetGenerationSettings(label.rectTransform.rect.size)), Is.True);
            Assert.That(generator.lineCount, Is.EqualTo(1));
            Assert.That(generator.characterCountVisible, Is.GreaterThanOrEqualTo(label.text.Length));
        }

        private IEnumerator MoveTo(Vector3 target, int floor)
        {
            Assert.That(command.MoveSelected(target).Status, Is.EqualTo(MoveCommandStatus.Success), $"path to floor {floor}");
            yield return WaitForDestination(target, floor);
        }

        private IEnumerator WaitForDestination(Vector3 target, int floor)
        {
            float deadline = Time.time + 18;
            while (Vector3.Distance(unit.transform.position, target) > .65f && Time.time < deadline)
                yield return null;
            Assert.That(Vector3.Distance(unit.transform.position, target), Is.LessThanOrEqualTo(.65f));
            yield return null;
            Assert.That(floors.FloorAt(unit.transform.position), Is.EqualTo(floor));
            yield return new WaitForSecondsRealtime(.12f);
            AssertSelectionFloor(UiText.Get("SelectionFloor", 1, 4, floor));
        }
    }
}
