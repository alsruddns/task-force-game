using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UI;
using Object = UnityEngine.Object;

namespace TaskForce.Rts.Tests
{
    public sealed partial class Map01UiRenderTests
    {
        [UnityTest]
        public IEnumerator RenderRevisedCommandDockToTextures()
        {
            var args = Environment.GetCommandLineArgs();
            int option = Array.IndexOf(args, "-tfCommandDockCapture");
            if (option < 0) Assert.Ignore("Run with -tfCommandDockCapture and a fresh output directory.");
            Assert.That(Application.isBatchMode && !TraitProfile.RegularProfileAllowed, Is.True);
            Assert.That(SystemInfo.graphicsDeviceType, Is.EqualTo(GraphicsDeviceType.Direct3D11));
            Assert.That(option + 1, Is.LessThan(args.Length));
            var directory = args[option + 1];
            Assert.That(Path.IsPathFullyQualified(directory) && !Directory.Exists(directory), Is.True);
            Directory.CreateDirectory(directory);
            var rows = new List<string>();
            var measures = new List<string>();
            string language = UiText.PreferredLanguage;
            try
            {
                UiText.SetLanguage(UiText.KoreanAvailable ? UiText.KoreanCode : UiText.EnglishCode, persist: false);
                yield return SceneManager.LoadSceneAsync("Map01");
                yield return null;
                var command = StartCaptureMatch(1);
                var unit = command.SquadMembers[0];
                command.GetComponent<UnitSelection>().SelectSingle(unit, false);
                var input = command.GetComponent<RtsInputController>();
                yield return null;
                yield return null;

                Assert.That(GameObject.Find("Survival Wave Timer"), Is.Null);
                Assert.That(GameObject.Find("Wave Radio Message"), Is.Null);
                Assert.That(GameObject.Find("Camera and Training Tools"), Is.Null);
                var counts = GameObject.Find("Current monster counts").GetComponent<Text>();
                var living = command.ActiveEncounter.Actors.Where(actor => actor != null && actor.Alive && actor.Monster != null)
                    .ToLookup(actor => actor.Monster.Grade);
                Assert.That(counts.text, Is.EqualTo(string.Join(" / ", Enumerable.Range(1, 4).Select(grade => living[grade].Count()))));
                var panels = new[] { "Map01 Minimap", "Squad HUD", "Combat Inventory Dock", "Skills Panel",
                    "World Clock Panel", "World Weather Panel" };
                foreach (var size in new[] { new Vector2Int(1280, 720), new(1920, 1080), new(2560, 1440) })
                {
                    CaptureCameraFrame(directory, $"task-force-hud-{size.x}x{size.y}", size, command,
                        input.CameraController, unit, false, panels, measures, rows, view =>
                        {
                            var boxes = panels.Select(name => ScreenBounds(GameObject.Find(name).GetComponent<RectTransform>(), view)).ToArray();
                            for (int i = 0; i < boxes.Length; i++)
                            {
                                var rect = boxes[i];
                                Assert.That(rect.xMin >= -.5f && rect.yMin >= -.5f && rect.xMax <= size.x + .5f &&
                                    rect.yMax <= size.y + .5f, Is.True, panels[i]);
                                for (int previous = 0; previous < i; previous++)
                                    Assert.That(rect.Overlaps(boxes[previous]), Is.False, $"{panels[i]} / {panels[previous]}");
                            }
                            for (int i = 1; i < 4; i++) Assert.That(boxes[i].xMin, Is.GreaterThan(boxes[i - 1].xMax));
                            var countBox = ScreenBounds(counts.rectTransform, view);
                            var objective = ScreenBounds(GameObject.Find("Control Panel").GetComponent<RectTransform>(), view);
                            Assert.That(countBox.yMax, Is.LessThan(objective.yMin));
                            Assert.That(countBox.yMin, Is.GreaterThan(boxes[0].yMax));
                            Assert.That(Object.FindFirstObjectByType<PrototypeHud>().PointerOverMinimap(boxes[0].center), Is.True);
                        });
                }
                Assert.That(GameObject.Find("Inventory Panel"), Is.Null);
                Click("Combat Inventory Details");
                yield return null;
                Assert.That(GameObject.Find("Inventory Panel"), Is.Not.Null);
                Click("Combat Inventory Details");
                yield return null;
                Assert.That(GameObject.Find("Inventory Panel"), Is.Null);
                var practiceItem = new ItemInstance(InventoryCatalog.FindPickup("placed-light"));
                Assert.That(unit.Inventory.TryStore(practiceItem), Is.True);
                var drag = GameObject.Find("Inventory F1").GetComponent<InventoryDragSource>();
                var pointer = new PointerEventData(EventSystem.current) { position = new Vector2(-100, -100) };
                drag.OnBeginDrag(pointer);
                Assert.That(GameObject.Find("Inventory Panel"), Is.Not.Null);
                drag.OnEndDrag(pointer);
                Assert.That(unit.Inventory.ItemForInventoryUi(0), Is.SameAs(practiceItem));
                Click("Combat Inventory Details");
                Click("Command Traits tab");
                Assert.That(GameObject.Find("Read-only command traits"), Is.Not.Null);
                Click("Command Use tab");
                Assert.That(GameObject.Find("Read-only command traits"), Is.Null);
            }
            finally
            {
                UiText.SetLanguage(language, persist: false);
                File.WriteAllLines(Path.Combine(directory, "layout.tsv"), rows);
            }
        }

        [UnityTest]
        public IEnumerator RenderLongRosterNameWithFullHoverCaption()
        {
            var args = Environment.GetCommandLineArgs();
            int option = Array.IndexOf(args, "-tfRosterNameCapture");
            if (option < 0) Assert.Ignore("Run with -tfRosterNameCapture and a fresh output directory.");
            Assert.That(Application.isBatchMode && !TraitProfile.RegularProfileAllowed, Is.True);
            Assert.That(SystemInfo.graphicsDeviceType, Is.EqualTo(GraphicsDeviceType.Direct3D11));
            Assert.That(option + 1, Is.LessThan(args.Length));
            string directory = args[option + 1];
            Assert.That(Path.IsPathFullyQualified(directory) && !Directory.Exists(directory), Is.True);
            Directory.CreateDirectory(directory);

            yield return SceneManager.LoadSceneAsync("Map01");
            yield return null;
            var command = StartCaptureMatch(2);
            var first = command.SquadMembers[0];
            var member = command.SquadMembers[1];
            first.name = "Lee";
            member.name = "Alexandria Nightingale";
            var selection = command.GetComponent<UnitSelection>();
            selection.SelectSingle(member, false);
            yield return null;
            yield return null;

            var card = GameObject.Find("Select member 2");
            var label = card.GetComponentsInChildren<Text>().First();
            string fullName = $"2 {(member.IsLeader ? "★ " : "")}{member.name}";
            Assert.That(label.text, Does.StartWith("2 ").And.EndsWith("…"));
            Assert.That(label.preferredWidth, Is.LessThanOrEqualTo(label.rectTransform.rect.width + .05f));
            var shortLabel = GameObject.Find("Select member 1").GetComponentsInChildren<Text>().First();
            Assert.That(shortLabel.text, Does.EndWith("Lee"));
            Assert.That(GameObject.Find("Full roster name tooltip"), Is.Null);
            var pointer = new PointerEventData(EventSystem.current);
            ExecuteEvents.Execute(card, pointer, ExecuteEvents.pointerEnterHandler);
            Assert.That(GameObject.Find("Full roster name").GetComponent<Text>().text, Is.EqualTo(fullName));

            var camera = command.GetComponent<RtsInputController>().CameraController;
            CaptureCameraFrame(directory, "task-force-roster-name-1080p", new Vector2Int(1920, 1080), command,
                camera, member, false, new[] { "Squad Roster HUD", "Full roster name tooltip" },
                new List<string>(), new List<string>(), view =>
                {
                    var tooltip = GameObject.Find("Full roster name tooltip").GetComponent<RectTransform>();
                    var rect = ScreenBounds(tooltip, view);
                    Assert.That(rect.xMin, Is.GreaterThanOrEqualTo(0));
                    Assert.That(rect.xMax, Is.LessThanOrEqualTo(1920));
                    Assert.That(rect.yMin, Is.GreaterThan(ScreenBounds(card.GetComponent<RectTransform>(), view).yMax));
                });

            ExecuteEvents.Execute(card, pointer, ExecuteEvents.pointerExitHandler);
            Assert.That(GameObject.Find("Full roster name tooltip"), Is.Null);
            Assert.That(selection.Selected, Is.EqualTo(new[] { member }));
        }

        [UnityTest]
        public IEnumerator RenderCompactMatchInformationAndCycleFocus()
        {
            var args = Environment.GetCommandLineArgs();
            int option = Array.IndexOf(args, "-tfCompactMatchCapture");
            if (option < 0) Assert.Ignore("Run with -tfCompactMatchCapture and a fresh output directory.");
            Assert.That(Application.isBatchMode && !TraitProfile.RegularProfileAllowed, Is.True);
            Assert.That(SystemInfo.graphicsDeviceType, Is.EqualTo(GraphicsDeviceType.Direct3D11));
            Assert.That(option + 1, Is.LessThan(args.Length));
            string directory = args[option + 1];
            Assert.That(Path.IsPathFullyQualified(directory) && !Directory.Exists(directory), Is.True);
            Directory.CreateDirectory(directory);
            string language = UiText.PreferredLanguage;
            try
            {
                UiText.SetLanguage(UiText.KoreanAvailable ? UiText.KoreanCode : UiText.EnglishCode, persist: false);
                yield return SceneManager.LoadSceneAsync("Map01");
                yield return null;
                var command = StartCaptureMatch(2);
                var selection = command.GetComponent<UnitSelection>();
                var input = command.GetComponent<RtsInputController>();
                var camera = input.CameraController;
                var first = command.SquadMembers[0];
                var second = command.SquadMembers[1];
                var start = first.transform.position;
                selection.Clear();
                input.CycleAndFocusSquadMember();
                Assert.That(selection.Selected, Is.EqualTo(new[] { first }));
                input.CycleAndFocusSquadMember();
                Assert.That(selection.Selected, Is.EqualTo(new[] { second }));
                input.CycleAndFocusSquadMember();
                Assert.That(selection.Selected, Is.EqualTo(new[] { first }));
                second.enabled = false;
                try
                {
                    input.CycleAndFocusSquadMember();
                    Assert.That(selection.Selected, Is.EqualTo(new[] { first }));
                }
                finally { second.enabled = true; }
                Assert.That(first.transform.position, Is.EqualTo(start));
                Assert.That(camera.Focus, Is.EqualTo(MapRoute.Flat(start)));

                camera.ToggleFollow(first);
                Assert.That(camera.FollowedUnit, Is.SameAs(first));
                camera.ToggleFollow(first);
                Assert.That(camera.FollowedUnit, Is.Null);
                camera.ToggleFollow(first);
                camera.Pan(Vector2.right, .05f);
                Assert.That(camera.FollowedUnit, Is.Null);
                var focus = camera.Focus;
                camera.Zoom(1);
                camera.StepPose(1f);
                camera.ResetViewAngleAndZoom();
                Assert.That(camera.Focus, Is.EqualTo(focus));
                input.CycleAndFocusSquadMember();

                yield return new WaitForSecondsRealtime(.2f);
                Assert.That(GameObject.Find("Evacuation Timing"), Is.Null);
                Assert.That(GameObject.Find("Evacuation Boarding Roster"), Is.Null);
                Assert.That(GameObject.Find("Mission Subtitle"), Is.Null);
                Assert.That(GameObject.Find("Wind Update Timing"), Is.Null);
                Assert.That(GameObject.Find("Select group 1"), Is.Null);
                Assert.That(GameObject.Find("Manage control groups"), Is.Null);
                var summary = GameObject.Find("World Weather Panel").GetComponent<RectTransform>();
                var map = GameObject.Find("Map01 Minimap").GetComponent<RectTransform>();
                Assert.That(summary.parent, Is.SameAs(map));
                Assert.That(GameObject.Find("Match elapsed").GetComponent<Text>().text, Does.Match(@"^\d{2}:\d{2}$"));
                foreach (var size in new[] { new Vector2Int(1280, 720), new(1920, 1080) })
                {
                    CaptureCameraFrame(directory, $"task-force-compact-match-{size.y}p", size, command,
                        camera, second, false, new[] { "World Weather Panel", "World Clock Panel", "Map01 Minimap" },
                        new List<string>(), new List<string>(), view =>
                        {
                            var box = ScreenBounds(summary, view);
                            var minimap = ScreenBounds(map, view);
                            var cards = ScreenBounds(GameObject.Find("Squad Roster HUD").GetComponent<RectTransform>(), view);
                            Assert.That(box.yMin, Is.GreaterThan(minimap.yMax));
                            Assert.That(box.xMin, Is.EqualTo(minimap.xMin).Within(1f));
                            Assert.That(box.Overlaps(cards), Is.False);
                        });
                }
                var rescue = command.ActiveEncounter.Evacuation;
                rescue.Advance(2700 - rescue.Elapsed);
                yield return null;
                Assert.That(GameObject.Find("Rescue ship marker"), Is.Not.Null);
                Assert.That(GameObject.Find("Evacuation Timing"), Is.Null);
            }
            finally { UiText.SetLanguage(language, persist: false); }
        }

        [UnityTest]
        public IEnumerator RenderCommandStatusInsideRightDock()
        {
            var args = Environment.GetCommandLineArgs();
            int option = Array.IndexOf(args, "-tfCommandStatusCapture");
            if (option < 0) Assert.Ignore("Run with -tfCommandStatusCapture and a fresh output directory.");
            Assert.That(Application.isBatchMode && !TraitProfile.RegularProfileAllowed, Is.True);
            Assert.That(SystemInfo.graphicsDeviceType, Is.EqualTo(GraphicsDeviceType.Direct3D11));
            Assert.That(option + 1, Is.LessThan(args.Length));
            string directory = args[option + 1];
            Assert.That(Path.IsPathFullyQualified(directory) && !Directory.Exists(directory), Is.True);
            Directory.CreateDirectory(directory);
            string language = UiText.PreferredLanguage;
            try
            {
                UiText.SetLanguage(UiText.KoreanAvailable ? UiText.KoreanCode : UiText.EnglishCode, persist: false);
                yield return SceneManager.LoadSceneAsync("Map01");
                yield return null;
                var command = StartCaptureMatch(1);
                var unit = command.SquadMembers[0];
                command.GetComponent<UnitSelection>().SelectSingle(unit, false);
                yield return new WaitForSecondsRealtime(.2f);

                var size = new Vector2Int(1920, 1080);
                var input = command.GetComponent<RtsInputController>();
                CaptureCameraFrame(directory, "task-force-command-status-1080p", size, command,
                    input.CameraController, unit, false, new[] { "Skills Panel" }, new List<string>(), new List<string>(), view =>
                    {
                        var status = GameObject.Find("Skill Status").GetComponent<Text>();
                        Assert.That(status.text, Is.Not.Empty);
                        var dock = GameObject.Find("Skills Panel").GetComponent<RectTransform>();
                        var box = ScreenBounds(status.rectTransform, view);
                        var bounds = ScreenBounds(dock, view);
                        var tabs = ScreenBounds(GameObject.Find("Command Traits tab").GetComponent<RectTransform>(), view);
                        Assert.That(box.xMin, Is.GreaterThan(bounds.xMin));
                        Assert.That(box.xMax, Is.LessThan(bounds.xMax));
                        Assert.That(box.yMax, Is.LessThan(tabs.yMin));
                        Assert.That(status.preferredHeight, Is.LessThanOrEqualTo(status.rectTransform.rect.height));
                    });
            }
            finally { UiText.SetLanguage(language, persist: false); }
        }

        [UnityTest]
        public IEnumerator RenderMap01CameraAndHudToTextures()
        {
            var args = Environment.GetCommandLineArgs();
            int option = Array.IndexOf(args, "-tfCameraCaptureOutput");
            if (option < 0) Assert.Ignore("Run the opt-in capture with -tfCameraCaptureOutput.");
            Assert.That(Application.isBatchMode, Is.True);
            Assert.That(TraitProfile.RegularProfileAllowed, Is.False);
            Assert.That(option + 1, Is.LessThan(args.Length));
            Assert.That(SystemInfo.graphicsDeviceType, Is.EqualTo(GraphicsDeviceType.Direct3D11),
                "Offscreen GPU capture requires Direct3D11.");
            string directory = args[option + 1];
            Assert.That(Path.IsPathFullyQualified(directory), Is.True);
            Assert.That(Directory.Exists(directory), Is.False, "Use a fresh capture directory.");
            Directory.CreateDirectory(directory);
            var fhd = new Vector2Int(1920, 1080);
            var qhd = new Vector2Int(2560, 1440);
            string language = UiText.PreferredLanguage;
            float timeScale = Time.timeScale;
            var device = $"{SystemInfo.graphicsDeviceType} · {SystemInfo.graphicsDeviceName}";
            File.WriteAllText(Path.Combine(directory, "device.txt"), device + "\n");
            var measures = new List<string>
            {
                "image\tresolution\tselected\tzoom\trequestedPitch\tactualViewPitch\tcamToPivotWorld\tcapsuleProjectedPx\tvisibleMeshDeltaPx\tvisibleMeshDeltaArea"
            };
            var layout = new List<string> { "image\tpanel\tscreenBounds\tcanvasScale\toffscreenPx\tcheck" };
            try
            {
                UiText.SetLanguage(UiText.KoreanAvailable ? UiText.KoreanCode : UiText.EnglishCode, persist: false);
                yield return SceneManager.LoadSceneAsync("Map01");
                yield return null;
                var command = StartCaptureMatch(1);
                var solo = command.SquadMembers[0];
                var camera = Object.FindFirstObjectByType<RtsCameraController>();
                command.GetComponent<UnitSelection>().SelectSingle(solo, false);
                var initial = camera.CaptureMatchPose();
                Assert.That(initial.zoom, Is.EqualTo(24));
                Assert.That(initial.pitch, Is.EqualTo(60));
                yield return null;
                yield return null;
                Render("01-solo-rts-fhd", fhd, command, camera, solo, true, "Map01 Minimap", "Squad Roster HUD", "Combat Inventory Dock");

                // Hold the new framing fixed to isolate the effect of the previous zoom.
                var previous = initial;
                previous.zoom = 65;
                camera.RestoreMatchPose(previous);
                Render("00-solo-previous-zoom-fhd", fhd, command, camera, solo, true, "Map01 Minimap", "Squad Roster HUD", "Combat Inventory Dock");
                camera.RestoreMatchPose(initial);
                camera.FocusMapPoint(solo.transform.position);

                camera.Zoom(100);
                camera.RotateWithKeys(-1, 0, 10);
                camera.StepPose(10);
                Assert.That(camera.Pitch, Is.EqualTo(8));
                Assert.That(camera.ZoomSize, Is.EqualTo(12));
                Render("02-solo-close-fhd", fhd, command, camera, solo, true, "Map01 Minimap", "Squad Roster HUD", "Combat Inventory Dock");
                Render("03-solo-close-qhd", qhd, command, camera, solo, true, "Map01 Minimap", "Squad Roster HUD", "Combat Inventory Dock");

                yield return SceneManager.LoadSceneAsync("Map01");
                yield return null;
                command = StartCaptureMatch(8);
                var squad = command.SquadMembers.ToArray();
                var selection = command.GetComponent<UnitSelection>();
                var lead = squad[0];
                var input = command.GetComponent<RtsInputController>();
                camera = Object.FindFirstObjectByType<RtsCameraController>();
                foreach (var member in squad) selection.SelectSingle(member, true);
                selection.SetGroup(0);
                selection.Clear();
                selection.SelectGroup(0);
                Assert.That(selection.Selected.Count, Is.EqualTo(8));
                yield return null;
                yield return null;
                Assert.That(camera.ZoomSize, Is.EqualTo(24));
                foreach (var member in squad)
                {
                    var bounds = member.GetComponent<CapsuleCollider>().bounds;
                    var viewport = camera.ViewCamera.WorldToViewportPoint(bounds.center);
                    Assert.That(viewport.z, Is.GreaterThan(0));
                    Assert.That(viewport.x, Is.InRange(.1f, .9f));
                    Assert.That(viewport.y, Is.InRange(.2f, .8f));
                }
                Render("07-eight-start-fhd", fhd, command, camera, squad[0], true, "Map01 Minimap", "Squad Roster HUD");
                Render("08-eight-start-qhd", qhd, command, camera, squad[0], true, "Map01 Minimap", "Squad Roster HUD");
                camera.Zoom(-100);
                camera.StepPose(10);
                Assert.That(camera.ZoomSize, Is.EqualTo(275));
                Render("09-eight-overview-qhd", qhd, command, camera, squad[0], true, "Map01 Minimap", "Squad Roster HUD");
                camera.ResetCamera();
                var pad = Map01Probe.CampfirePad;
                for (int index = 1; index < squad.Length; index++)
                {
                    Vector2 offset = new(5 + 3 * (index % 4), 2 + 4 * (index / 4));
                    Assert.That(MapRoute.TryGround(MapRoute.Flat(pad) + offset, out var point), Is.True);
                    Assert.That(squad[index].Navigation.Agent.Warp(point), Is.True);
                }
                Assert.That(Map01Probe.InstallationResumeFixture.WarpForPlacement(lead, pad, Vector3.back), Is.True);
                selection.SelectSingle(lead, false);
                yield return null;
                yield return null;

                var item = new ItemInstance(InventoryCatalog.FindPickup("placed-light"));
                Assert.That(lead.Inventory.TryStore(item), Is.True);
                Assert.That(command.UseInventorySlot(0), Is.EqualTo(SupplyActionResult.AimItem));
                input.ConfirmInventoryPoint(pad);
                command.ActiveEncounter.AdvanceInstallations(Time.timeAsDouble + item.Definition.Duration + .1, .01f);
                var light = command.ActiveEncounter.Installations.Single();
                input.SelectInstallation(light);
                yield return null;
                Click("Operate installation");
                Assert.That(light.LightOn, Is.True);
                selection.SelectGroup(0);
                Assert.That(selection.Selected.Count, Is.EqualTo(8));
                camera = Object.FindFirstObjectByType<RtsCameraController>();
                camera.ResetCamera();
                camera.FocusMapPoint(pad + new Vector3(6, 0, 4));
                yield return null;
                Assert.That(GameObject.Find("Minimap friendly 8"), Is.Not.Null);
                Render("04-eight-group-support-qhd", qhd, command, camera, lead, true,
                    "Map01 Minimap", "Squad Roster HUD", "Installation panel", "Combat Inventory Dock");

                input.SelectInstallation(null);
                selection.SelectSingle(lead, false);
                yield return null;
                var hud = Object.FindFirstObjectByType<PrototypeHud>();
                Assert.That(hud.ToggleSkillInvestment(), Is.True);
                yield return null;
                Render("05-eight-sp-fhd", fhd, command, camera, lead, false, "Unit Growth", "Unit Details", "Map01 Minimap");
                Assert.That(hud.ToggleSkillInvestment(), Is.True);
                Click("Pause Match");
                Assert.That(Time.timeScale, Is.Zero);
                yield return null;
                Render("06-eight-pause-qhd", qhd, command, camera, lead, false, "Save Menu Card");
                File.WriteAllLines(Path.Combine(directory, "camera.tsv"), measures);
                File.WriteAllLines(Path.Combine(directory, "layout.tsv"), layout);
            }
            finally
            {
                Time.timeScale = timeScale;
                UiText.SetLanguage(language, persist: false);
            }

            void Render(string name, Vector2Int size, UnitCommand command, RtsCameraController camera, SquadUnit focus,
                bool measureMesh, params string[] panels)
            {
                Assert.That(command.ActiveEncounter.Actors.All(actor => actor == null || !actor.Enemy), Is.True);
                CaptureCameraFrame(directory, name, size, command, camera, focus, measureMesh, panels, measures, layout);
            }
        }

        [UnityTest]
        public IEnumerator RenderInstallationHudClearance()
        {
            var args = Environment.GetCommandLineArgs();
            int option = Array.IndexOf(args, "-tfInstallationHudCapture");
            if (option < 0) Assert.Ignore("Run with -tfInstallationHudCapture and a fresh output directory.");
            Assert.That(Application.isBatchMode && !TraitProfile.RegularProfileAllowed, Is.True);
            Assert.That(SystemInfo.graphicsDeviceType, Is.EqualTo(GraphicsDeviceType.Direct3D11));
            Assert.That(option + 1, Is.LessThan(args.Length));
            var directory = args[option + 1];
            Assert.That(Path.IsPathFullyQualified(directory) && !Directory.Exists(directory), Is.True);
            Directory.CreateDirectory(directory);
            bool baseline = Array.IndexOf(args, "-tfInstallationHudBaseline") >= 0;
            var rows = new List<string> { "image\tpanel\tscreenBounds\tcanvasScale\toffscreenPx\tcheck" };
            var measures = new List<string>();
            string language = UiText.PreferredLanguage;
            try
            {
                UiText.SetLanguage(UiText.KoreanAvailable ? UiText.KoreanCode : UiText.EnglishCode, persist: false);
                foreach (int count in baseline ? new[] { 8 } : new[] { 1, 8 })
                {
                    yield return SceneManager.LoadSceneAsync("Map01");
                    yield return null;
                    var command = StartCaptureMatch(count);
                    var lead = command.SquadMembers[0];
                    var selection = command.GetComponent<UnitSelection>();
                    var input = command.GetComponent<RtsInputController>();
                    var camera = input.CameraController;
                    var pad = Map01Probe.CampfirePad;
                    for (int index = 1; index < count; index++)
                    {
                        Vector2 offset = new(5 + 3 * (index % 4), 2 + 4 * (index / 4));
                        Assert.That(MapRoute.TryGround(MapRoute.Flat(pad) + offset, out var point), Is.True);
                        Assert.That(command.SquadMembers[index].Navigation.Agent.Warp(point), Is.True);
                    }
                    Assert.That(Map01Probe.InstallationResumeFixture.WarpForPlacement(lead, pad, Vector3.back), Is.True);
                    selection.SelectSingle(lead, false);
                    yield return null;
                    yield return null;
                    var item = new ItemInstance(InventoryCatalog.FindPickup("placed-light"));
                    Assert.That(lead.Inventory.TryStore(item), Is.True);
                    Assert.That(command.UseInventorySlot(0), Is.EqualTo(SupplyActionResult.AimItem));
                    input.ConfirmInventoryPoint(pad);
                    var encounter = command.ActiveEncounter;
                    encounter.AdvanceInstallations(Time.timeAsDouble + item.Definition.Duration + .1, .01f);
                    var light = encounter.Installations.Single();
                    input.SelectInstallation(light);
                    yield return null;
                    Click("Operate installation");
                    Assert.That(light.LightOn, Is.True);
                    foreach (var member in command.SquadMembers.Skip(1)) selection.SelectSingle(member, true);
                    Assert.That(selection.Selected.Count, Is.EqualTo(count));
                    Assert.That(encounter.Actors.All(actor => actor == null || !actor.Enemy), Is.True);
                    camera.FocusMapPoint(pad + new Vector3(6, 0, 4));

                    var sizeModes = new[] { new Vector2Int(1280, 720), new Vector2Int(1920, 1080), new Vector2Int(2560, 1440) };
                    foreach (bool emphasis in baseline ? new[] { false } : new[] { false, true })
                    {
                        command.Display.SetSelectionEmphasis(emphasis ? SelectionEmphasis.All : 0);
                        yield return null;
                        foreach (var size in sizeModes)
                        {
                            if (baseline && size.x == 1280) continue;
                            var name = $"{count}-{size.x}-{(emphasis ? "emphasis" : "default")}";
                            var panels = new[] { "World Weather Panel", "Map01 Minimap",
                                "Minimap caption", "Squad Roster HUD", "Combat Inventory Dock", "Installation panel" };
                            CaptureCameraFrame(directory, name, size, command, camera, lead, false, panels, measures, rows,
                                view => AssertInstallationHud(view, input, size, panels, baseline));
                        }
                    }
                    if (baseline) continue;
                    Click("Open allied supplies");
                    yield return null;
                    var suppliesPanels = new[] { "World Weather Panel", "Map01 Minimap",
                        "Squad Roster HUD", "Combat Inventory Dock", "Installation panel", "Allied supplies panel" };
                    CaptureCameraFrame(directory, $"{count}-1920-supplies", new Vector2Int(1920, 1080), command, camera,
                        lead, false, suppliesPanels, measures, rows, view =>
                        {
                            var detail = ScreenBounds(GameObject.Find("Installation panel").GetComponent<RectTransform>(), view);
                            var supplies = ScreenBounds(GameObject.Find("Allied supplies panel").GetComponent<RectTransform>(), view);
                            var rescue = ScreenBounds(GameObject.Find("World Weather Panel").GetComponent<RectTransform>(), view);
                            Assert.That(supplies.Overlaps(detail) || supplies.Overlaps(rescue), Is.False);
                            Assert.That(input.AllowsSupplyPreview(supplies.center), Is.False);
                        });
                    Click("Allied supply 1");
                    Assert.That(input.SelectedInstallation, Is.SameAs(light));
                    Assert.That(GameObject.Find("Allied supplies panel"), Is.Null);
                }
            }
            finally
            {
                UiText.SetLanguage(language, persist: false);
                File.WriteAllLines(Path.Combine(directory, "layout.tsv"), rows);
            }
        }

        private static void AssertInstallationHud(Camera view, RtsInputController input,
            Vector2Int size, string[] panels, bool baseline)
        {
            var detail = Bounds("Installation panel");
            if (!baseline) Assert.That(detail.Overlaps(Bounds("World Weather Panel")), Is.False);
            if (GameObject.Find("Weather Radio Panel") != null)
                Assert.That(detail.Overlaps(Bounds("Weather Radio Panel")), Is.EqualTo(baseline));
            if (baseline) return;

            foreach (string panel in panels)
            {
                var rect = Bounds(panel);
                Assert.That(rect.xMin, Is.GreaterThanOrEqualTo(-.5f), panel);
                Assert.That(rect.yMin, Is.GreaterThanOrEqualTo(-.5f), panel);
                Assert.That(rect.xMax, Is.LessThanOrEqualTo(size.x + .5f), panel);
                Assert.That(rect.yMax, Is.LessThanOrEqualTo(size.y + .5f), panel);
                if (panel != "Installation panel") Assert.That(detail.Overlaps(rect), Is.False, panel);
            }
            var status = GameObject.Find("Installation status").GetComponent<Text>();
            Assert.That(status.preferredHeight, Is.LessThanOrEqualTo(status.rectTransform.rect.height + .5f));
            Assert.That(input.AllowsSupplyPreview(detail.center), Is.False);
            Assert.That(input.AllowsSupplyPreview(new Vector2(size.x * .5f, size.y * .5f)), Is.True);

            Rect Bounds(string name) => ScreenBounds(GameObject.Find(name).GetComponent<RectTransform>(), view);
        }

        [UnityTest]
        public IEnumerator MinimapButtonsRouteOnlyCameraAndSelectedOrdinaryMovement()
        {
            Assert.That(Application.isBatchMode && !TraitProfile.RegularProfileAllowed, Is.True);
            float timeScale = Time.timeScale;
            try
            {
                foreach (int count in new[] { 1, 8 })
                {
                    yield return SceneManager.LoadSceneAsync("Map01");
                    yield return null;
                    var command = StartCaptureMatch(count);
                    var selection = command.GetComponent<UnitSelection>();
                    var input = command.GetComponent<RtsInputController>();
                    var camera = input.CameraController;
                    var hud = Object.FindFirstObjectByType<PrototypeHud>();
                    var canvas = hud.GameplayCanvas;
                    var bounds = command.MinimapLayout.Bounds;
                    var point = MapRoute.Flat(Map01Probe.CampfirePad);
                    Assert.That(MapRoute.TryGround(point, out var destination), Is.True);
                    var invalid = command.MinimapLayout.mainRiver.Skip(1).Concat(MapRoute.SectorSamples(bounds))
                        .First(p => bounds.Contains(p) && !MapRoute.TryGround(p, out _));
                    foreach (var member in command.SquadMembers) selection.SelectSingle(member, true);
                    var ids = selection.Selected.Select(member => member.UnitId).ToArray();
                    yield return null;
                    yield return null;
                    EventSystem.current.SetSelectedGameObject(null);
                    var map = GameObject.Find("Map01 Minimap")?.GetComponent<RectTransform>();
                    Assert.That(map, Is.Not.Null);

                    foreach (var size in new[] { new Vector2Int(1280, 720), new Vector2Int(1920, 1080), new Vector2Int(2560, 1440) })
                    {
                        camera.ResetCamera();
                        var state = new CanvasState(canvas);
                        var view = camera.ViewCamera;
                        var originalTarget = view.targetTexture;
                        var originalAspect = view.aspect;
                        var target = new RenderTexture(size.x, size.y, 24);
                        try
                        {
                            Assert.That(target.Create(), Is.True, size.ToString());
                            view.targetTexture = target;
                            view.aspect = size.x / (float)size.y;
                            state.Configure(view, 5, size, command.Display.Scale);
                            Canvas.ForceUpdateCanvases();
                            Vector2 click = ScreenPoint(point);
                            Assert.That(input.AllowsSupplyPreview(click), Is.False, "Minimap consumes the terrain input.");
                            Assert.That(hud.HandleMinimapClick(click, view, PointerEventData.InputButton.Right, focused: false), Is.False);
                            Assert.That(selection.Selected.All(member => !member.Navigation.HasDestination), Is.True);
                            Assert.That(hud.HandleMinimapClick(click, view, PointerEventData.InputButton.Left, focused: true), Is.True);
                            Assert.That(Vector2.Distance(camera.Focus, point), Is.LessThan(.5f), size.ToString());
                            Assert.That(selection.Selected.All(member => !member.Navigation.HasDestination), Is.True);

                            yield return null;
                            Canvas.ForceUpdateCanvases();
                            click = ScreenPoint(point);
                            var pose = camera.CaptureMatchPose();
                            Assert.That(hud.HandleMinimapClick(click, view, PointerEventData.InputButton.Right, focused: true), Is.True);
                            Assert.That(camera.CaptureMatchPose(), Is.EqualTo(pose));
                            Assert.That(command.LastResult.MovedCount, Is.EqualTo(count));
                            Assert.That(selection.Selected.Select(member => member.UnitId), Is.EqualTo(ids));
                            Assert.That(selection.Selected.All(member => member.Navigation.HasDestination), Is.True);
                            Assert.That(hud.HandleMinimapClick(ScreenPoint(invalid), view, PointerEventData.InputButton.Right, focused: true), Is.False);
                            Assert.That(command.LastResult.Status, Is.EqualTo(MoveCommandStatus.InvalidDestination));
                            Assert.That(selection.Selected.All(member => member.Navigation.HasDestination), Is.True, "Invalid click leaves the route intact.");
                            var border = RectTransformUtility.WorldToScreenPoint(view, map.TransformPoint(map.rect.min + Vector2.one));
                            Assert.That(hud.HandleMinimapClick(border, view, PointerEventData.InputButton.Right, focused: true), Is.False);
                            Assert.That(hud.HandleMinimapClick(new Vector2(-10, -10), view, PointerEventData.InputButton.Right, focused: true), Is.False);

                            Click("Pause Match");
                            Assert.That(hud.HandleMinimapClick(click, view, PointerEventData.InputButton.Right, focused: true), Is.False);
                            Click("Resume Match");
                            command.Issue(Order.Stop);
                            Assert.That(selection.Selected.All(member => !member.Navigation.HasDestination), Is.True);
                        }
                        finally
                        {
                            state.Restore();
                            view.targetTexture = originalTarget;
                            view.aspect = originalAspect;
                            Object.DestroyImmediate(target);
                        }

                        yield return null;
                        Vector2 ScreenPoint(Vector2 world) => RectTransformUtility.WorldToScreenPoint(view,
                            map.TransformPoint(map.rect.min + Vector2.Scale(map.rect.size, PrototypeHud.MapCoordinates(bounds, world))));
                    }

                    var defaultClick = RectTransformUtility.WorldToScreenPoint(null,
                        map.TransformPoint(map.rect.min + Vector2.Scale(map.rect.size, PrototypeHud.MapCoordinates(bounds, point))));
                    if (count == 8)
                    {
                        selection.SelectSingle(command.SquadMembers[1], false);
                        Assert.That(hud.HandleMinimapClick(defaultClick, null, PointerEventData.InputButton.Right, focused: true), Is.True);
                        Assert.That(command.SquadMembers.Where(member => member.Navigation.HasDestination).Select(member => member.UnitId),
                            Is.EqualTo(new[] { command.SquadMembers[1].UnitId }));
                        command.Issue(Order.Stop);
                    }
                    selection.Clear();
                    Assert.That(hud.HandleMinimapClick(defaultClick, null, PointerEventData.InputButton.Right, focused: true), Is.False);
                    selection.SelectSingle(command.SquadMembers[0], false);
                    Assert.That(command.MoveSelected(destination).MovedCount, Is.EqualTo(1));
                    command.Issue(Order.Stop);
                }
            }
            finally { Time.timeScale = timeScale; }
        }

        [UnityTest]
        public IEnumerator MapNotesPanelFitsHdFhdAndQhdAtLargeUiScale()
        {
            Assert.That(Application.isBatchMode && !TraitProfile.RegularProfileAllowed, Is.True);
            yield return SceneManager.LoadSceneAsync("Map01");
            yield return null;
            var command = StartCaptureMatch(8);
            yield return null;
            yield return null;
            var hud = Object.FindFirstObjectByType<PrototypeHud>();
            var canvas = hud.GameplayCanvas;
            var view = command.GetComponent<RtsInputController>().CameraController.ViewCamera;
            Click("Open Map Notes");
            var panel = GameObject.Find("Map Notes").GetComponent<RectTransform>();
            var minimap = GameObject.Find("Map01 Minimap").GetComponent<RectTransform>();
            var button = GameObject.Find("Open Map Notes").GetComponent<RectTransform>();
            foreach (var size in new[] { new Vector2Int(1280, 720), new Vector2Int(1920, 1080), new Vector2Int(2560, 1440) })
            {
                var state = new CanvasState(canvas);
                var originalTarget = view.targetTexture;
                float originalAspect = view.aspect;
                var target = new RenderTexture(size.x, size.y, 24);
                try
                {
                    Assert.That(target.Create(), Is.True);
                    view.targetTexture = target;
                    view.aspect = size.x / (float)size.y;
                    state.Configure(view, 5, size, 120);
                    Canvas.ForceUpdateCanvases();
                    var noteBounds = ScreenBounds(panel, view);
                    var openBounds = ScreenBounds(button, view);
                    var mapBounds = ScreenBounds(minimap, view);
                    Assert.That(noteBounds.xMin, Is.GreaterThanOrEqualTo(0));
                    Assert.That(noteBounds.xMax, Is.LessThanOrEqualTo(size.x));
                    Assert.That(noteBounds.yMin, Is.GreaterThanOrEqualTo(0));
                    Assert.That(noteBounds.yMax, Is.LessThanOrEqualTo(size.y));
                    Assert.That(noteBounds.Overlaps(mapBounds) || noteBounds.Overlaps(openBounds), Is.False);
                    Assert.That(openBounds.Overlaps(mapBounds), Is.False);
                }
                finally
                {
                    state.Restore();
                    view.targetTexture = originalTarget;
                    view.aspect = originalAspect;
                    Object.DestroyImmediate(target);
                }
                yield return null;
            }
            Click("Close Map Notes");
        }

        [UnityTest]
        public IEnumerator MinimapFiltersKeepUrgentHudAndMapNotesIndependent()
        {
            float timeScale = Time.timeScale;
            string language = UiText.PreferredLanguage;
            try
            {
                yield return SceneManager.LoadSceneAsync("Map01");
                yield return null;
                var command = StartCaptureMatch(8);
                command.Display = new GameDisplayOptions();
                command.Display.ChangeScale(20);
                command.Display.SetSelectionEmphasis(SelectionEmphasis.All);
                var input = command.GetComponent<RtsInputController>();
                var hud = Object.FindFirstObjectByType<PrototypeHud>();
                var selection = command.GetComponent<UnitSelection>();
                foreach (var member in command.SquadMembers) selection.SelectSingle(member, true);
                var bounds = command.MinimapLayout.Bounds;
                var encounter = command.ActiveEncounter;
                Assert.That(encounter.MapNotes.TrySave(new MatchMapNote { name = "Fixture", point = bounds.center }, bounds, out var noteId), Is.True);
                yield return null;
                yield return null;
                var map = GameObject.Find("Map01 Minimap").GetComponent<RectTransform>();
                var mapPoint = RectTransformUtility.WorldToScreenPoint(null, map.TransformPoint(map.rect.center));
                var pose = input.CameraController.CaptureMatchPose();

                Click("Pause Match");
                encounter.Evacuation.Advance(2700 - encounter.Evacuation.Elapsed);
                var weather = encounter.Weather.Snapshot;
                weather.options.fixedKind = WeatherKind.Earthquake;
                weather.options.fixedLevel = 4;
                weather.elapsed = 590;
                Assert.That(encounter.RestoreWeather(weather), Is.True);
                weather = encounter.Weather.Snapshot;
                weather.nextPlan.regionId = "port";
                Assert.That(encounter.RestoreWeather(weather), Is.True);
                yield return null;
                Assert.That(GameObject.Find("Rescue ship marker"), Is.Not.Null);
                Assert.That(GameObject.Find("Regional Weather Extent"), Is.Not.Null);

                Click("Open Display Options");
                var controls = new[] { "Display Minimap", "Display MapSquad", "Display MapNotes", "Display MapObjectives", "Display MapWeather" };
                foreach (var viewport in new[] { new Vector2(1280, 720), new Vector2(1920, 1080), new Vector2(2560, 1440) })
                    Assert.That(Map01Probe.DisplayMenuFits(viewport), Is.True, viewport.ToString());
                foreach (var code in new[] { UiText.EnglishCode, UiText.KoreanCode })
                {
                    UiText.SetLanguage(code, persist: false);
                    Canvas.ForceUpdateCanvases();
                    foreach (string control in controls)
                    {
                        var caption = GameObject.Find(control).GetComponentInChildren<Text>();
                        Assert.That(caption.preferredWidth, Is.LessThanOrEqualTo(caption.rectTransform.rect.width + .5f), control);
                    }
                }

                Assert.That(hud.HandleMinimapClick(mapPoint, null, PointerEventData.InputButton.Left, focused: true), Is.False);
                Assert.That(hud.HandleMinimapClick(mapPoint, null, PointerEventData.InputButton.Right, focused: true), Is.False);
                input.IssueWorldMove(mapPoint);
                Assert.That(selection.Selected.All(member => !member.Navigation.HasDestination), Is.True);
                Assert.That(input.CameraController.CaptureMatchPose(), Is.EqualTo(pose));

                string notice = GameObject.Find("Regional Weather Alert").GetComponent<Text>().text;
                Assert.That(notice, Is.Not.Empty);
                foreach (string control in controls.Skip(1)) Click(control);
                yield return null;
                Assert.That(GameObject.Find("Minimap friendly 1"), Is.Null);
                Assert.That(GameObject.Find("Minimap note 1"), Is.Null);
                Assert.That(GameObject.Find("Rescue ship marker"), Is.Null);
                Assert.That(GameObject.Find("Regional Weather Extent"), Is.Null);
                Assert.That(GameObject.Find("Open Map Notes"), Is.Not.Null);
                Assert.That(encounter.MapNotes.Entries.Single().id, Is.EqualTo(noteId));
                Assert.That(GameObject.Find("Map01 Evacuation"), Is.Null);
                Assert.That(GameObject.Find("Regional Weather Alert").GetComponent<Text>().text, Is.EqualTo(notice));
                Click("Display Minimap");
                yield return null;
                Assert.That(GameObject.Find("Map01 Minimap"), Is.Null);
                Assert.That(GameObject.Find("Map01 Evacuation"), Is.Null);
                Assert.That(GameObject.Find("Regional Weather Alert").GetComponent<Text>().text, Is.EqualTo(notice));

                foreach (string control in controls) Click(control);
                yield return null;
                Assert.That(GameObject.Find("Minimap friendly 1"), Is.Not.Null);
                Assert.That(GameObject.Find("Minimap note 1"), Is.Not.Null);
                Assert.That(GameObject.Find("Rescue ship marker"), Is.Not.Null);
                Assert.That(GameObject.Find("Regional Weather Extent"), Is.Not.Null);
                Assert.That(command.Display.Emphasis, Is.EqualTo(SelectionEmphasis.All));
                Click("Back from Display Options");
                Click("Resume Match");
            }
            finally
            {
                UiText.SetLanguage(language, persist: false);
                Time.timeScale = timeScale;
            }
        }

        private static UnitCommand StartCaptureMatch(int count)
        {
            var command = Object.FindFirstObjectByType<UnitCommand>();
            Assert.That(command.PlayerSaves, Is.Null);
            Assert.That(Map01Probe.DeployRosterForProbe(command, new TraitProfile(), count), Is.True);
            command.ActiveEncounter.Roaming.Stop();
            Assert.That(command.SquadMembers.Count, Is.EqualTo(count));
            return command;
        }

        private static void CaptureCameraFrame(string directory, string name, Vector2Int size, UnitCommand command,
            RtsCameraController camera, SquadUnit member, bool measureMesh, string[] panels,
            List<string> measures, List<string> layout, Action<Camera> inspect = null)
        {
            const int uiLayer = 5;
            var view = camera.ViewCamera;
            var oldTarget = view.targetTexture;
            var oldActive = RenderTexture.active;
            var target = new RenderTexture(size.x, size.y, 24, RenderTextureFormat.ARGB32);
            var frame = new Texture2D(size.x, size.y, TextureFormat.RGB24, false);
            var canvases = Object.FindObjectsByType<Canvas>(FindObjectsSortMode.None)
                .Where(canvas => canvas.isRootCanvas).Select(canvas => new CanvasState(canvas)).ToArray();
            float oldAspect = view.aspect;
            int oldMask = view.cullingMask;
            try
            {
                Assert.That(target.Create(), Is.True);
                view.targetTexture = target;
                view.aspect = size.x / (float)size.y;
                view.cullingMask |= 1 << uiLayer;
                foreach (var state in canvases) state.Configure(view, uiLayer, size, command.Display.Scale);
                var request = new RenderPipeline.StandardRequest { destination = target };
                Assert.That(RenderPipeline.SupportsRenderRequest(view, request), Is.True);
                Canvas.ForceUpdateCanvases();
                RenderPipeline.SubmitRenderRequest(view, request);
                Canvas.ForceUpdateCanvases();
                ReadFrame();
                var image = frame.GetPixels32();
                Assert.That(Enumerable.Range(0, 1500).Select(index => image[index * 2081 % image.Length])
                    .Select(pixel => (pixel.r, pixel.g, pixel.b)).Distinct().Count(),
                    Is.GreaterThan(16), "Rendered frame should not be a solid-color buffer.");
                File.WriteAllBytes(Path.Combine(directory, name + ".png"), frame.EncodeToPNG());

                var capsule = member.GetComponent<CapsuleCollider>().bounds;
                float projected = Mathf.Abs(view.WorldToScreenPoint(capsule.center + Vector3.up * capsule.extents.y).y -
                    view.WorldToScreenPoint(capsule.center - Vector3.up * capsule.extents.y).y);
                var pixels = measureMesh ? MeshDifference(view, member, size, image, frame, ReadFrame) : (-1, -1);
                var pivot = new Vector3(camera.Focus.x, member.transform.position.y, camera.Focus.y);
                float actualPitch = Vector3.Angle(view.transform.forward, Vector3.ProjectOnPlane(view.transform.forward, Vector3.up));
                measures.Add(FormattableString.Invariant(
                    $"{name}\t{size.x}x{size.y}\t{command.GetComponent<UnitSelection>().Selected.Count}\t{camera.ZoomSize:F2}\t{camera.Pitch:F2}\t{actualPitch:F2}\t{Vector3.Distance(view.transform.position, pivot):F2}\t{projected:F1}\t{pixels.Item1}\t{pixels.Item2}"));
                RecordUi(name, panels, view, size, layout);
                inspect?.Invoke(view);

                void ReadFrame()
                {
                    RenderPipeline.SubmitRenderRequest(view, request);
                    RenderTexture.active = target;
                    frame.ReadPixels(new Rect(0, 0, size.x, size.y), 0, 0, false);
                }
            }
            finally
            {
                RenderTexture.active = oldActive;
                foreach (var state in canvases) state.Restore();
                view.targetTexture = oldTarget;
                view.aspect = oldAspect;
                view.cullingMask = oldMask;
                Object.DestroyImmediate(frame);
                Object.DestroyImmediate(target);
            }
        }

        private static (int Height, int Area) MeshDifference(Camera view, SquadUnit member, Vector2Int size,
            Color32[] image, Texture2D frame, Action render)
        {
            var meshes = member.GetComponentsInChildren<Renderer>()
                .Where(renderer => renderer.enabled && !renderer.forceRenderingOff &&
                    renderer is MeshRenderer or SkinnedMeshRenderer).ToArray();
            Assert.That(meshes, Is.Not.Empty, "The deployed avatar must have renderable meshes.");
            var projected = new List<Vector3>();
            foreach (var mesh in meshes)
            {
                var box = mesh.bounds;
                for (int mask = 0; mask < 8; mask++)
                    projected.Add(view.WorldToScreenPoint(new Vector3(
                        (mask & 1) == 0 ? box.min.x : box.max.x,
                        (mask & 2) == 0 ? box.min.y : box.max.y,
                        (mask & 4) == 0 ? box.min.z : box.max.z)));
            }
            try
            {
                foreach (var mesh in meshes) mesh.forceRenderingOff = true;
                render();
                var without = frame.GetPixels32();
                int minX = Mathf.Clamp(Mathf.FloorToInt(projected.Min(point => point.x)), 0, size.x);
                int maxX = Mathf.Clamp(Mathf.CeilToInt(projected.Max(point => point.x)), 0, size.x);
                int minY = Mathf.Clamp(Mathf.FloorToInt(projected.Min(point => point.y)), 0, size.y);
                int maxY = Mathf.Clamp(Mathf.CeilToInt(projected.Max(point => point.y)), 0, size.y);
                int first = size.y, last = -1, area = 0;
                for (int y = minY; y < maxY; y++)
                    for (int x = minX; x < maxX; x++)
                    {
                        int offset = y * size.x + x;
                        var a = image[offset];
                        var b = without[offset];
                        if (Math.Abs(a.r - b.r) + Math.Abs(a.g - b.g) + Math.Abs(a.b - b.b) < 24) continue;
                        area++;
                        first = Math.Min(y, first);
                        last = Math.Max(y, last);
                    }
                return (area > 0 ? last - first + 1 : 0, area);
            }
            finally
            {
                foreach (var mesh in meshes) mesh.forceRenderingOff = false;
            }
        }

        private static void RecordUi(string name, string[] panels, Camera camera, Vector2Int size, List<string> rows)
        {
            var visiblePanels = new List<(string Name, Rect Bounds)>();
            foreach (string panelName in panels)
            {
                var panel = GameObject.Find(panelName)?.GetComponent<RectTransform>();
                Assert.That(panel, Is.Not.Null, panelName);
                var rect = ScreenBounds(panel, camera);
                float overflow = Mathf.Max(0, -rect.xMin, -rect.yMin, rect.xMax - size.x, rect.yMax - size.y);
                float scale = panel.GetComponentInParent<Canvas>().scaleFactor;
                int textOverflows = panel.GetComponentsInChildren<Text>().Count(text => !string.IsNullOrEmpty(text.text) &&
                    text.preferredHeight > text.rectTransform.rect.height + .5f);
                rows.Add(FormattableString.Invariant(
                    $"{name}\t{panelName}\t{rect.xMin:F1},{rect.yMin:F1},{rect.width:F1},{rect.height:F1}\t{scale:F3}\t{overflow:F1}\tpreferredHeightOverflows={textOverflows}"));
                visiblePanels.Add((panelName, rect));
            }

            for (int i = 0; i < visiblePanels.Count; i++)
            for (int j = i + 1; j < visiblePanels.Count; j++)
            {
                var a = visiblePanels[i];
                var b = visiblePanels[j];
                if (!a.Bounds.Overlaps(b.Bounds)) continue;
                float width = Mathf.Min(a.Bounds.xMax, b.Bounds.xMax) - Mathf.Max(a.Bounds.xMin, b.Bounds.xMin);
                float height = Mathf.Min(a.Bounds.yMax, b.Bounds.yMax) - Mathf.Max(a.Bounds.yMin, b.Bounds.yMin);
                rows.Add(FormattableString.Invariant($"{name}\t{a.Name} / {b.Name}\t-\t-\t-\toverlap={width:F1}x{height:F1}"));
            }
        }
    }
}
