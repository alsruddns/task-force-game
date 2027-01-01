using System;
using System.Collections;
using System.IO;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UI;

namespace TaskForce.Rts.Tests
{
    public sealed class Map01SquadCheckpointTests
    {
        [UnityTest]
        public IEnumerator WorldFogStyleKeepsBinaryMinimapAndLiveVisibilityUnchanged()
        {
            yield return SceneManager.LoadSceneAsync("Map01");
            yield return null;
            var command = UnityEngine.Object.FindFirstObjectByType<UnitCommand>();
            Assert.That(Map01Probe.DeployRosterForProbe(command, new TraitProfile(), 1), Is.True);
            var encounter = command.ActiveEncounter;
            encounter.Roaming.Stop();
            Assert.That(Map01Probe.SetEnvironmentFixture(encounter, false, WeatherKind.Clear), Is.True);
            yield return null;

            var camera = command.GetComponent<RtsInputController>().CameraController.ViewCamera;
            var mask = encounter.ReadExplorationShade();
            Assert.That(camera.GetComponent<Map01ExplorationCamera>().Encounter, Is.SameAs(encounter));
            Assert.That(GameObject.Find("Minimap exploration shade").GetComponent<RawImage>().texture, Is.SameAs(mask));
            Assert.That(mask.filterMode, Is.EqualTo(FilterMode.Point));

            var pixels = mask.GetPixels32();
            int visible = Array.FindIndex(pixels, pixel => pixel.a == 0);
            int hidden = Array.FindIndex(pixels, pixel => pixel.a > 0);
            Assert.That(visible, Is.GreaterThanOrEqualTo(0));
            Assert.That(hidden, Is.GreaterThanOrEqualTo(0));
            Assert.That(pixels.All(pixel => pixel.a == 0 || pixel.a == pixels[hidden].a), Is.True);

            var map = command.MinimapLayout;
            Vector3 lit = Encounter.GroundExplorationSamplePoint(map.Bounds, mask.width, visible % mask.width, visible / mask.width);
            Vector3 dark = Encounter.GroundExplorationSamplePoint(map.Bounds, mask.width, hidden % mask.width, hidden / mask.width);
            Assert.That(encounter.CanExploreMapPoint(lit), Is.True);
            Assert.That(encounter.CanExploreMapPoint(dark), Is.False);

            Vector4 style = encounter.WorldExplorationStyle;
            Assert.That(style.x, Is.EqualTo(Map01Layout.DefaultWorldExplorationOpacity));
            Assert.That(style.y, Is.EqualTo(Map01Layout.DefaultWorldExplorationFeather));
            Assert.That(pixels[hidden].a / 255f * style.z, Is.EqualTo(1).Within(.001));
            try
            {
                map.worldExplorationOpacity = .6f;
                map.worldExplorationFeather = 0;
                Assert.That(encounter.WorldExplorationStyle.x, Is.EqualTo(.6f));
                Assert.That(encounter.WorldExplorationStyle.y, Is.Zero);
                Assert.That(encounter.ReadExplorationShade().GetPixels32(), Is.EqualTo(pixels));
                Assert.That(encounter.CanExploreMapPoint(lit), Is.True);
                Assert.That(encounter.CanExploreMapPoint(dark), Is.False);
            }
            finally
            {
                map.worldExplorationOpacity = style.x;
                map.worldExplorationFeather = style.y;
            }

            TestContext.WriteLine($"Mask: {mask.width}x{mask.height}; graphics device: {SystemInfo.graphicsDeviceType}.");
        }

        [UnityTest]
        public IEnumerator WorldAndMinimapShareRestoredLightSightShade()
        {
            const string scene = "Map01";
            var profile = new TraitProfile();
            yield return SceneManager.LoadSceneAsync(scene);
            yield return null;
            var command = UnityEngine.Object.FindFirstObjectByType<UnitCommand>();
            Assert.That(Map01Probe.DeployRosterForProbe(command, profile, 1), Is.True);
            yield return null;

            var encounter = command.ActiveEncounter;
            Assert.That(Map01Probe.SetEnvironmentFixture(encounter, true, WeatherKind.Clear), Is.True);
            var actor = command.SquadMembers.Single();
            var pad = Map01Probe.CampfirePad;
            Assert.That(Map01Probe.InstallationResumeFixture.WarpForPlacement(actor, pad, Vector3.back), Is.True);
            var item = new ItemInstance(InventoryCatalog.FindPickup("placed-light"));
            Assert.That(actor.Inventory.TryStore(item), Is.True);
            command.GetComponent<UnitSelection>().SelectSingle(actor, false);
            Assert.That(command.PlaceInventoryFlare(actor, 0, item, pad), Is.EqualTo(SupplyActionResult.Installing));
            encounter.AdvanceInstallations(Time.timeAsDouble + 5, .01f);
            var lamp = encounter.Installations.Single(site => site.Kind == InstallationKind.Light);
            Guid lampId = lamp.EntityId;

            float originalScale = Time.timeScale;
            try
            {
                Time.timeScale = 0;
                yield return new WaitForSecondsRealtime(.6f);
                var before = encounter.ReadExplorationShade().GetPixels32();
                Assert.That(lamp.LightOn, Is.False);
                lamp.ToggleLight();
                yield return new WaitForSecondsRealtime(.6f);
                var shade = encounter.ReadExplorationShade();
                var after = shade.GetPixels32();
                int litCell = Array.FindIndex(after, color => color.a == 0);
                var newlyLit = Enumerable.Range(0, after.Length).Where(i => before[i].a != 0 && after[i].a == 0).ToArray();
                Assert.That(litCell, Is.GreaterThanOrEqualTo(0));
                Assert.That(newlyLit, Is.Not.Empty);
                var image = GameObject.Find("Minimap exploration shade").GetComponent<RawImage>();
                Assert.That(image.texture, Is.SameAs(shade));
                Assert.That(image.raycastTarget, Is.False);

                var cameraController = command.GetComponent<RtsInputController>().CameraController;
                var camera = cameraController.ViewCamera;
                Assert.That(camera.GetComponent<Map01ExplorationCamera>().Encounter, Is.SameAs(encounter));
                var pose = cameraController.CaptureMatchPose();
                pose.focus = MapRoute.Flat(pad);
                pose.zoom = 260;
                cameraController.RestoreMatchPose(pose);
                Assert.That(encounter.CaptureCheckpoint(out var checkpoint), Is.EqualTo(CheckpointStatus.Ok));
                var saved = MapMatchCheckpoint.DecodePayload(JsonUtility.ToJson(checkpoint));
                yield return SceneManager.LoadSceneAsync(scene);
                yield return null;
                command = UnityEngine.Object.FindFirstObjectByType<UnitCommand>();
                Assert.That(command.ResumeDiagnostic(saved, profile), Is.EqualTo(CheckpointStatus.Ok));
                encounter = command.ActiveEncounter;
                lamp = encounter.Installations.Single(site => site.EntityId == lampId);
                Assert.That(lamp.LightOn, Is.True);
                var restoredShade = encounter.ReadExplorationShade();
                var restored = restoredShade.GetPixels32();
                Assert.That(newlyLit.All(i => restored[i].a == 0), Is.True);
                var restoredCamera = command.GetComponent<RtsInputController>().CameraController.ViewCamera;
                var binding = restoredCamera.GetComponent<Map01ExplorationCamera>();
                Assert.That(binding.Encounter, Is.SameAs(encounter));
                yield return null;
                Assert.That(GameObject.Find("Minimap exploration shade").GetComponent<RawImage>().texture,
                    Is.SameAs(restoredShade));

                if (SystemInfo.graphicsDeviceType != UnityEngine.Rendering.GraphicsDeviceType.Null)
                    VerifyWorldShadePixels(restoredCamera, binding);

                lamp.ToggleLight();
                yield return new WaitForSecondsRealtime(.6f);
                var switchedOff = encounter.ReadExplorationShade().GetPixels32();
                Assert.That(newlyLit.All(i => switchedOff[i].a != 0), Is.True);
            }
            finally
            {
                Time.timeScale = originalScale;
            }
        }

        [UnityTest]
        public IEnumerator InstalledLightUpdatesUpperFloorExplorationAtPowerTransitions()
        {
            var pad = Map01Probe.CampfirePad;
            yield return SceneManager.LoadSceneAsync("Map01Floors");
            yield return null;
            var command = UnityEngine.Object.FindFirstObjectByType<UnitCommand>();
            command.ProbeProfile = new TraitProfile();
            GameObject.Find("Use default squad").GetComponent<Button>().onClick.Invoke();
            yield return null;

            var encounter = command.ActiveEncounter;
            Assert.That(Map01Probe.SetEnvironmentFixture(encounter, true, WeatherKind.Clear), Is.True);
            var unit = command.SquadMembers[0];
            Assert.That(Map01Probe.InstallationResumeFixture.WarpForPlacement(unit, pad, Vector3.back), Is.True);
            var kit = new ItemInstance(InventoryCatalog.FindPickup("placed-light"));
            Assert.That(unit.Inventory.TryStore(kit), Is.True);
            command.GetComponent<UnitSelection>().SelectSingle(unit, false);
            Assert.That(command.PlaceInventoryFlare(unit, 0, kit, pad), Is.EqualTo(SupplyActionResult.Installing));
            encounter.AdvanceInstallations(Time.timeAsDouble + 5, .01f);
            var lamp = encounter.Installations.Single(site => site.Kind == InstallationKind.Light);

            var view = GameObject.Find("Floor View Button").GetComponent<Button>();
            view.onClick.Invoke(); // Manual 1F.
            view.onClick.Invoke(); // Manual 2F.
            Assert.That(command.FloorRules.DisplayedFloor, Is.EqualTo(2));
            encounter.ReadExplorationShade();
            var detail = encounter.LayeredExplorationShade;
            var bounds = encounter.LayeredExplorationShadeBounds;
            var upperPoint = Vector3.zero;
            int cell = -1;
            for (int i = 0; i < detail.width * detail.height; i++)
            {
                var ground = Encounter.GroundExplorationSamplePoint(bounds, detail.width, i % detail.width, i / detail.width);
                var surface = command.FloorRules.DisplayedExplorationPoint(ground);
                if (command.FloorRules.FloorAt(surface) != 2 || (surface - pad).sqrMagnitude > 900 ||
                    !InstalledStructure.InLight(pad, Vector3.forward, surface) || encounter.CanExploreMapPoint(surface)) continue;
                upperPoint = surface;
                cell = i;
                break;
            }
            Assert.That(cell, Is.GreaterThanOrEqualTo(0), "An upper-floor sample ahead of the lamp starts out dark.");

            byte ShadeAtCell()
            {
                encounter.ReadExplorationShade();
                var texture = encounter.LayeredExplorationShade;
                return texture.GetPixels32()[cell].a;
            }

            Assert.That(ShadeAtCell(), Is.GreaterThan(0));
            command.GetComponent<RtsInputController>().SelectInstallation(lamp);
            yield return null;
            GameObject.Find("Operate installation").GetComponent<Button>().onClick.Invoke();
            Assert.That(encounter.CanExploreMapPoint(upperPoint), Is.True);
            Assert.That(ShadeAtCell(), Is.Zero);
            Assert.That(GameObject.Find("Minimap floor exploration shade").GetComponent<RawImage>().texture, Is.SameAs(detail));
            Assert.That(command.GetComponent<RtsInputController>().CameraController.ViewCamera
                .GetComponent<Map01ExplorationCamera>().Encounter, Is.SameAs(encounter));

            lamp.Advance((float)Math.Ceiling(lamp.Energy));
            Assert.That(lamp.LightOn, Is.False);
            Assert.That(lamp.Energy, Is.Zero);
            Assert.That(encounter.CanExploreMapPoint(upperPoint), Is.False);
            Assert.That(ShadeAtCell(), Is.GreaterThan(0), "A depleted lamp is dark before the periodic refresh.");
            var saved = JsonUtility.FromJson<InstallationCheckpoint>(
                JsonUtility.ToJson(lamp.CaptureInstallation(Time.timeAsDouble, floor: 1)));
            Assert.That(saved.Valid, Is.True);
            lamp.Advance(2);
            lamp.ToggleLight();
            Assert.That(ShadeAtCell(), Is.Zero);
            lamp.RestoreInstallation(saved);
            Assert.That(lamp.LightOn, Is.False);
            Assert.That(lamp.Energy, Is.Zero);
            Assert.That(command.FloorRules.DisplayedFloor, Is.EqualTo(2));
            Assert.That(ShadeAtCell(), Is.GreaterThan(0));

            Assert.That(encounter.WorldTime.TryRestore(WorldTimeState.At(WorldClock.AtHour(12), permanentNight: true)), Is.True);
            Assert.That(encounter.WorldTime.IsNight, Is.True);
            lamp.Advance(2);
            Assert.That(lamp.Energy, Is.EqualTo(3));
            Assert.That(ShadeAtCell(), Is.GreaterThan(0), "Idle recharge does not turn the lamp back on.");
            command.GetComponent<RtsInputController>().SelectInstallation(lamp);
            GameObject.Find("Operate installation").GetComponent<Button>().onClick.Invoke();
            Assert.That(ShadeAtCell(), Is.Zero);
            lamp.Remove();
            Assert.That(encounter.CanExploreMapPoint(upperPoint), Is.False);
            Assert.That(ShadeAtCell(), Is.GreaterThan(0), "Removal drops coverage before the periodic refresh.");
        }

        private static void VerifyWorldShadePixels(Camera camera, Map01ExplorationCamera binding)
        {
            const int width = 960, height = 540;
            var renderTarget = new RenderTexture(width, height, 24, RenderTextureFormat.ARGB32);
            var image = new Texture2D(width, height, TextureFormat.RGB24, mipChain: false);
            var oldTarget = camera.targetTexture;
            var previousActive = RenderTexture.active;
            var encounter = binding.Encounter;
            try
            {
                Assert.That(renderTarget.Create(), Is.True);
                camera.targetTexture = renderTarget;
                var request = new UnityEngine.Rendering.RenderPipeline.StandardRequest { destination = renderTarget };
                Assert.That(UnityEngine.Rendering.RenderPipeline.SupportsRenderRequest(camera, request), Is.True);
                binding.Encounter = null;
                var unshaded = Capture();
                binding.Encounter = encounter;
                var shaded = Capture();
                int unchanged = 0, darker = 0;
                for (int i = 0; i < shaded.Length; i++)
                {
                    int oldValue = unshaded[i].r + unshaded[i].g + unshaded[i].b;
                    int newValue = shaded[i].r + shaded[i].g + shaded[i].b;
                    if (Math.Abs(oldValue - newValue) < 5 && oldValue > 30) unchanged++;
                    if (oldValue - newValue > 20) darker++;
                }
                Assert.That(unchanged, Is.GreaterThan(shaded.Length / 20));
                Assert.That(darker, Is.GreaterThan(shaded.Length / 20));
                string evidence = Environment.GetEnvironmentVariable("TF_MAP01_SHADE_CAPTURE");
                if (!string.IsNullOrEmpty(evidence)) File.WriteAllBytes(evidence, image.EncodeToPNG());

                Color32[] Capture()
                {
                    UnityEngine.Rendering.RenderPipeline.SubmitRenderRequest(camera, request);
                    RenderTexture.active = renderTarget;
                    image.ReadPixels(new Rect(0, 0, width, height), 0, 0, recalculateMipMaps: false);
                    return image.GetPixels32();
                }
            }
            finally
            {
                binding.Encounter = encounter;
                RenderTexture.active = previousActive;
                camera.targetTexture = oldTarget;
                renderTarget.Release();
                UnityEngine.Object.Destroy(renderTarget);
                UnityEngine.Object.Destroy(image);
            }
        }

        [UnityTest]
        public IEnumerator MinimapUsesLiveGroundSightAndReplacesRemovedSupplyMarkers()
        {
            yield return SceneManager.LoadSceneAsync("Map01");
            yield return null;
            var command = UnityEngine.Object.FindFirstObjectByType<UnitCommand>();
            Assert.That(Map01Probe.DeployRosterForProbe(command, new TraitProfile(), 1), Is.True);
            yield return null;

            var encounter = command.ActiveEncounter;
            var unit = command.SquadMembers[0];
            var bounds = command.MinimapLayout.Bounds;
            var image = GameObject.Find("Minimap exploration shade").GetComponent<RawImage>();
            var texture = (Texture2D)image.texture;
            var cameraObject = new GameObject("Isolated marker projection", typeof(Camera));
            float previousScale = Time.timeScale;
            try
            {
                Assert.That(image.raycastTarget, Is.False);
                Assert.That(texture.filterMode, Is.EqualTo(FilterMode.Point));
                Time.timeScale = 0;
                yield return new WaitForSecondsRealtime(.65f);

                int size = texture.width;
                var pixels = texture.GetPixels32();
                var visible = new bool[pixels.Length];
                int shadedIndex = -1, litCount = 0;
                for (int i = 0; i < pixels.Length; i++)
                {
                    var point = Encounter.GroundExplorationSamplePoint(bounds, size, i % size, i / size);
                    visible[i] = encounter.CanExploreMapPoint(point);
                    Assert.That(pixels[i].a == 0, Is.EqualTo(visible[i]), $"Ground sample {i}");
                    if (visible[i]) litCount++;
                    else if (shadedIndex < 0) shadedIndex = i;
                }
                Assert.That(litCount, Is.GreaterThan(0));
                Assert.That(shadedIndex, Is.GreaterThanOrEqualTo(0));

                double now = Time.timeAsDouble;
                var pointToReveal = Encounter.GroundExplorationSamplePoint(bounds, size, shadedIndex % size, shadedIndex / size);
                encounter.FlareVision.Add(new FlareVision.RevealArea(pointToReveal, 8, now + 1, planar: true));
                yield return new WaitForSecondsRealtime(.65f);
                Assert.That(texture.GetPixels32()[shadedIndex].a, Is.Zero);
                encounter.FlareVision.RemoveExpired(now + 1);
                yield return new WaitForSecondsRealtime(.65f);
                Assert.That(texture.GetPixels32()[shadedIndex].a, Is.GreaterThan(0));

                Time.timeScale = previousScale;
                var testCamera = cameraObject.GetComponent<Camera>();
                testCamera.enabled = false;
                testCamera.orthographic = true;
                testCamera.orthographicSize = 50;
                testCamera.transform.SetPositionAndRotation(unit.transform.position + Vector3.up * 35,
                    Quaternion.Euler(90, 0, 0));
                var layout = new SupplyMarkers.Layout();
                var energy = InventoryCatalog.FindPickup("energy");
                var first = new ItemInstance(energy);
                Assert.That(unit.Inventory.TryStore(first), Is.True);
                Assert.That(encounter.DropInventory(unit, 0, 1), Is.EqualTo(SupplyActionResult.EquipmentDropped));
                var removed = encounter.SupplyCrates.Single(crate => crate.MarkerItem?.InstanceId == first.InstanceId);
                Assert.That(layout.Refresh(testCamera, encounter.SupplyCrates, Screen.width, Screen.height,
                    encounter.SupplyMarkerRemovalRevision), Is.True);
                Assert.That(layout.Candidates.Any(candidate => candidate.Crate == removed), Is.True);
                int originalCount = encounter.SupplyCrates.Count;
                Assert.That(encounter.TakeTargetedSupply(unit, removed, removed.Revision), Is.EqualTo(SupplyActionResult.Collected));
                Assert.That(encounter.DropInventory(unit, 0, 1), Is.EqualTo(SupplyActionResult.EquipmentDropped));
                var replacement = encounter.SupplyCrates.Single(crate => crate.MarkerItem?.InstanceId == first.InstanceId);
                Assert.That(encounter.SupplyCrates.Count, Is.EqualTo(originalCount));
                Assert.That(layout.Refresh(testCamera, encounter.SupplyCrates, Screen.width, Screen.height,
                    encounter.SupplyMarkerRemovalRevision), Is.True);
                Assert.That(layout.Candidates.Any(candidate => candidate.Crate == removed), Is.False);
                Assert.That(layout.Candidates.Any(candidate => candidate.Crate == replacement), Is.True);
            }
            finally
            {
                Time.timeScale = previousScale;
                UnityEngine.Object.Destroy(cameraObject);
            }
        }

        [UnityTest]
        public IEnumerator PresentedMonsterManaFollowsEachWorldIdentityAcrossPauseRecycleAndResume()
        {
            const string scene = "Map01";
            var profile = new TraitProfile();
            yield return SceneManager.LoadSceneAsync(scene);
            yield return null;
            var command = UnityEngine.Object.FindFirstObjectByType<UnitCommand>();
            Assert.That(Map01Probe.DeployRosterForProbe(command, profile, 1), Is.True);

            float previousScale = Time.timeScale;
            try
            {
                var encounter = command.ActiveEncounter;
                Vector3 origin = command.SquadMembers[0].transform.position;
                var drained = SpawnIdle(origin + Vector3.back * 40, Map01MonsterDesignCatalog.HunterId);
                var recovering = SpawnIdle(origin + Vector3.back * 44, Map01MonsterDesignCatalog.HunterId);
                var removed = SpawnIdle(origin + Vector3.back * 48, Map01MonsterDesignCatalog.HunterId);
                drained.AdvanceMonsterMana(10);
                Assert.That(drained.TrySpendMonsterMana(), Is.True);
                recovering.AdvanceMonsterMana(37.5);
                removed.AdvanceMonsterMana(200);
                Assert.That(removed.MonsterManaStatus.Current, Is.EqualTo(150));
                Guid removedId = removed.WorldEntityId;
                removed.gameObject.SetActive(false);
                encounter.Recycle(removed);
                Assert.That(removed.MonsterManaStatus.Maximum, Is.Zero);

                var passive = SpawnIdle(origin + Vector3.back * 48, "infected-standard");
                Assert.That(passive, Is.SameAs(removed));
                Assert.That(passive.WorldEntityId, Is.Not.EqualTo(removedId));
                Assert.That(passive.MonsterManaStatus.Maximum, Is.Zero);
                Assert.That(encounter.PresentedMonsterMana(drained), Is.Null);

                Time.timeScale = 0;
                recovering.AdvanceMonsterMana(100);
                Assert.That(recovering.MonsterManaStatus.Current, Is.EqualTo(87.5));
                encounter.AddTestFlare(recovering.transform.position);
                yield return null;
                Assert.That(encounter.PresentedMonsterMana(drained), Is.EqualTo(UiText.Get("DisplayCreatureMana", 0, 150)));
                Assert.That(encounter.PresentedMonsterMana(recovering), Is.EqualTo(UiText.Get("DisplayCreatureMana", 87.5, 150)));
                Assert.That(encounter.PresentedMonsterMana(passive), Is.Null);
                Assert.That(FormationPanel.MonsterEncyclopediaDetail(recovering.Monster),
                    Does.Contain(UiText.Get("EncyclopediaMonsterMana", 150, 50, 1, 60, 60)));

                Assert.That(encounter.CaptureCheckpoint(out var checkpoint), Is.EqualTo(CheckpointStatus.Ok));
                var saved = MapMatchCheckpoint.DecodePayload(JsonUtility.ToJson(checkpoint));
                string drainedId = drained.WorldEntityId.ToString("N");
                string recoveringId = recovering.WorldEntityId.ToString("N");
                string passiveId = passive.WorldEntityId.ToString("N");
                Assert.That(saved.entities.monsters.Any(row => row.id == removedId.ToString("N")), Is.False);
                Assert.That(saved.entities.monsters.Single(row => row.id == drainedId).monsterManaRecorded, Is.True);
                var passiveRow = saved.entities.monsters.Single(row => row.id == passiveId);
                passiveRow.monsterManaRecorded = true;
                Assert.That(saved.Validate(), Is.EqualTo(CheckpointStatus.Corrupt));
                passiveRow.monsterManaRecorded = false;

                yield return SceneManager.LoadSceneAsync(scene);
                yield return null;
                command = UnityEngine.Object.FindFirstObjectByType<UnitCommand>();
                Assert.That(command.ResumeDiagnostic(saved, profile), Is.EqualTo(CheckpointStatus.Ok));
                encounter = command.ActiveEncounter;
                drained = encounter.Actors.Single(actor => actor.WorldEntityId.ToString("N") == drainedId);
                recovering = encounter.Actors.Single(actor => actor.WorldEntityId.ToString("N") == recoveringId);
                Assert.That(drained.MonsterManaStatus.Current, Is.Zero);
                Assert.That(recovering.MonsterManaStatus.Current, Is.EqualTo(87.5));
                Assert.That(encounter.Actors.Single(actor => actor.WorldEntityId.ToString("N") == passiveId).MonsterManaStatus.Maximum, Is.Zero);
                Time.timeScale = 1;
                drained.AdvanceMonsterMana(1.25);
                Assert.That(drained.MonsterManaStatus.Current, Is.EqualTo(1.25));
                Assert.That(recovering.MonsterManaStatus.Current, Is.EqualTo(87.5));

                Combatant SpawnIdle(Vector3 point, string definition)
                {
                    var actor = encounter.SpawnMonster(point, definition);
                    Assert.That(actor, Is.Not.Null, definition);
                    actor.SetOrder(Order.Stop);
                    return actor;
                }
            }
            finally
            {
                Time.timeScale = previousScale;
            }
        }

        [UnityTest]
        public IEnumerator Map01HunterKeepsItsMobilityResourceRulesWhenTheCatalogChanges()
        {
            float originalScale = Time.timeScale;
            var definition = MonsterCatalog.Live.Find(Map01MonsterDesignCatalog.HunterId);
            var originalProfile = definition.ManaProfile;
            var profileField = typeof(MonsterDefinition).GetField(nameof(MonsterDefinition.ManaProfile),
                System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic);
            var profile = new TraitProfile();
            try
            {
                profileField.SetValue(definition, originalProfile.WithAbility(65, 75));
                yield return SceneManager.LoadSceneAsync("Map01");
                yield return null;
                var command = UnityEngine.Object.FindFirstObjectByType<UnitCommand>();
                Assert.That(command.DeployIsolatedRoleRoster(new[] { "rifleman" }, 0, profile), Is.True);
                yield return null;

                var encounter = command.ActiveEncounter;
                Vector3 origin = command.SquadMembers[0].transform.position;
                var hunter = encounter.SpawnMonster(origin + Vector3.back * 40, definition.Id);
                Assert.That(hunter, Is.Not.Null);
                hunter.SetOrder(Order.Stop);
                string hunterId = hunter.WorldEntityId.ToString("N");
                Assert.That(hunter.MonsterManaStatus, Is.EqualTo((50d, 150)));
                double now = Time.timeAsDouble;
                hunter.AdvanceMonsterMana(16);
                hunter.AdvanceAutomaticCreatureMovementEffects(now);
                Assert.That(hunter.MonsterManaStatus.Current, Is.EqualTo(1));
                Assert.That(hunter.CreatureMobilityAt(now).Remaining, Is.EqualTo(10).Within(.01));

                Time.timeScale = 0;
                Assert.That(encounter.CaptureCheckpoint(out var checkpoint, isolatedRoster: true), Is.EqualTo(CheckpointStatus.Ok));
                var current = checkpoint.entities.monsters.Single(row => row.id == hunterId);
                Assert.That(current.resources.hunterMobilityManaCost, Is.EqualTo(65));
                Assert.That(current.hunterMobilityCooldown, Is.EqualTo(75).Within(.01));
                string json = JsonUtility.ToJson(checkpoint);

                profileField.SetValue(definition, originalProfile);
                Assert.That(FormationPanel.MonsterEncyclopediaDetail(definition),
                    Does.Contain(UiText.Get("EncyclopediaMonsterMana", 150, 50, 1, 60, 60)));
                yield return SceneManager.LoadSceneAsync("Map01");
                yield return null;
                command = UnityEngine.Object.FindFirstObjectByType<UnitCommand>();
                Assert.That(command.ResumeIsolatedRoleRoster(MapMatchCheckpoint.DecodePayload(json), profile),
                    Is.EqualTo(CheckpointStatus.Ok));
                encounter = command.ActiveEncounter;
                hunter = encounter.Actors.Single(actor => actor.WorldEntityId.ToString("N") == hunterId);
                Assert.That(hunter.MonsterManaStatus, Is.EqualTo((1d, 150)));
                encounter.AddTestFlare(hunter.transform.position);
                yield return null;
                now = Time.timeAsDouble;
                Assert.That(encounter.PresentedMonsterMana(hunter), Is.EqualTo(UiText.Get("DisplayCreatureMana", 1, 150)));
                Assert.That(hunter.CreatureMobilityAt(now).Remaining, Is.EqualTo(10).Within(.02));

                Time.timeScale = 1;
                hunter.AdvanceMonsterMana(64);
                Assert.That(hunter.MonsterManaStatus.Current, Is.EqualTo(65));
                hunter.AdvanceEnemyMovementStatuses(now + 60);
                Assert.That(hunter.CreatureMobilityAt(now + 60).Remaining, Is.Zero);
                hunter.AdvanceAutomaticCreatureMovementEffects(now + 60);
                Assert.That(hunter.MonsterManaStatus.Current, Is.EqualTo(65));
                hunter.AdvanceAutomaticCreatureMovementEffects(now + 75.01);
                Assert.That(hunter.MonsterManaStatus.Current, Is.Zero);
                Assert.That(hunter.CreatureMobilityAt(now + 75.01).Remaining, Is.EqualTo(10).Within(.01));
            }
            finally
            {
                profileField.SetValue(definition, originalProfile);
                Time.timeScale = originalScale;
            }
        }

        [UnityTest]
        public IEnumerator CreatureMobilityCaptionFollowsActiveStatusAcrossContinue()
        {
            const string scene = "Map01";
            var profile = new TraitProfile();
            yield return SceneManager.LoadSceneAsync(scene);
            yield return null;
            var command = UnityEngine.Object.FindFirstObjectByType<UnitCommand>();
            Assert.That(command.DeployIsolatedRoleRoster(new[] { "rifleman", "tank-crew" }, 0, profile), Is.True);
            yield return null;

            float previousScale = Time.timeScale;
            try
            {
                var encounter = command.ActiveEncounter;
                Vector3 origin = command.SquadMembers[0].transform.position;
                var hunter = encounter.SpawnMonster(origin + Vector3.back * 40, Map01MonsterDesignCatalog.HunterId);
                var alpha = encounter.SpawnMonster(origin + Vector3.back * 44, Map01MonsterDesignCatalog.AlphaPredatorId);
                Assert.That(hunter, Is.Not.Null);
                Assert.That(alpha, Is.Not.Null);
                hunter.SetOrder(Order.Stop);
                alpha.SetOrder(Order.Stop);
                double now = Time.timeAsDouble;
                hunter.AdvanceMonsterMana(10);
                hunter.AdvanceAutomaticCreatureMovementEffects(now);
                alpha.AdvanceMonsterMana(10);
                alpha.ReceiveDirectHealthDamage(1, origin: MatchDamageOrigin.Status);
                Assert.That(encounter.PresentedCreatureMobility(alpha, now), Is.Null, "Hidden creatures show no status.");

                Time.timeScale = 0;
                encounter.AddTestFlare(alpha.transform.position);
                yield return null;
                Assert.That(encounter.PresentedCreatureMobility(hunter, now),
                    Is.EqualTo(UiText.Get("DisplayHunterMobility", 10, .2f)));
                Assert.That(encounter.PresentedCreatureMobility(alpha, now),
                    Is.EqualTo(UiText.Get("DisplayAlphaFrenzy", 10, .2f, 30)));
                Assert.That(encounter.PresentedCreatureMobility(alpha, now + 11), Is.Null);
                Assert.That(encounter.PresentedCreatureMobility(hunter, now + 11), Is.Null);

                Assert.That(encounter.CaptureCheckpoint(out var checkpoint, isolatedRoster: true), Is.EqualTo(CheckpointStatus.Ok));
                string hunterId = hunter.WorldEntityId.ToString("N");
                string alphaId = alpha.WorldEntityId.ToString("N");

                yield return SceneManager.LoadSceneAsync(scene);
                yield return null;
                command = UnityEngine.Object.FindFirstObjectByType<UnitCommand>();
                var saved = MapMatchCheckpoint.DecodePayload(JsonUtility.ToJson(checkpoint));
                Assert.That(command.ResumeIsolatedRoleRoster(saved, profile), Is.EqualTo(CheckpointStatus.Ok));
                encounter = command.ActiveEncounter;
                hunter = encounter.Actors.Single(actor => actor.WorldEntityId.ToString("N") == hunterId);
                alpha = encounter.Actors.Single(actor => actor.WorldEntityId.ToString("N") == alphaId);
                Time.timeScale = 0;
                encounter.AddTestFlare(alpha.transform.position);
                yield return null;
                now = Time.timeAsDouble;
                Assert.That(encounter.PresentedCreatureMobility(hunter, now),
                    Is.EqualTo(UiText.Get("DisplayHunterMobility", hunter.CreatureMobilityAt(now).Remaining, .2f)));
                Assert.That(encounter.PresentedCreatureMobility(alpha, now),
                    Is.EqualTo(UiText.Get("DisplayAlphaFrenzy", alpha.CreatureMobilityAt(now).Remaining, .2f, 30)));
                Assert.That(encounter.PresentedCreatureMobility(alpha, now + 11), Is.Null);
            }
            finally
            {
                Time.timeScale = previousScale;
            }
        }

        [UnityTest]
        public IEnumerator MixedRosterKeepsPartialWorldBundleAndSharedInventoryIdsAcrossResume()
        {
            const string scene = "Map01";
            var roles = new[] { "rifleman", "medic", DevelopmentRoleCatalog.LogisticsRoleId,
                MatchCoreRules.InfiltrationSpecialistId, MatchCoreRules.BioEnhancedOperativeId,
                "mortar-specialist", "electronic-warfare-specialist", "tank-crew" };
            var profile = new TraitProfile();
            yield return SceneManager.LoadSceneAsync(scene);
            yield return null;
            var command = UnityEngine.Object.FindFirstObjectByType<UnitCommand>();
            Assert.That(command.DeployIsolatedRoleRoster(roles, 0, profile), Is.True);
            yield return null;

            var encounter = command.ActiveEncounter;
            var units = command.SquadMembers;
            var selection = command.GetComponent<UnitSelection>();
            var donor = units[2];
            var receiver = units[1];
            var holder = units[3];
            var pad = Map01Probe.CampfirePad;
            Assert.That(Map01Probe.InstallationResumeFixture.WarpForPlacement(donor, pad, Vector3.back), Is.True);
            var energy = InventoryCatalog.FindPickup("energy");
            var batch = Enumerable.Range(0, 3).Select(_ => new ItemInstance(energy)).ToArray();
            foreach (var item in batch) Assert.That(donor.Inventory.TryStore(item), Is.True);
            for (int i = 0; i < 2; i++) Assert.That(receiver.Inventory.TryStore(new ItemInstance(energy)), Is.True);
            foreach (string id in new[] { "stamina", "flare", "barricade", "health-up" })
                Assert.That(receiver.Inventory.TryStore(new ItemInstance(InventoryCatalog.FindPickup(id))), Is.True);

            selection.SelectSingle(donor, false);
            Assert.That(command.DropInventory(donor, 0, 3), Is.EqualTo(SupplyActionResult.EquipmentDropped));
            var crate = encounter.SupplyCrates.Single(row => row.Source == SupplySource.Dropped);
            Assert.That(receiver.Navigation.Agent.Warp(crate.Position), Is.True);
            Assert.That(holder.Navigation.Agent.Warp(donor.transform.position + Vector3.right * 2), Is.True);
            selection.SelectSingle(receiver, false);
            Assert.That(crate.PickupCapacity(receiver.Inventory), Is.EqualTo(1));
            int revision = crate.Revision;
            command.PickupSupply(crate, append: false);
            Assert.That(receiver.Inventory.ItemsAt(0), Does.Contain(batch[0]));
            Assert.That(crate.ItemCount, Is.EqualTo(2));
            Assert.That(crate.Revision, Is.EqualTo(revision + 1));
            Assert.That(encounter.CheckTargetedSupply(receiver, crate, revision), Is.EqualTo(SupplyActionResult.EmptyCrate));
            Assert.That(batch[1].Owner, Is.Null);
            Assert.That(batch[2].Owner, Is.Null);
            Assert.That(command.TransferInventory(receiver, holder, 0, 3), Is.EqualTo(SupplyActionResult.ItemsTransferred));
            Assert.That(batch[0].Owner, Is.SameAs(holder.Inventory));

            selection.SelectSingle(donor, false);
            var lockerItem = new ItemInstance(InventoryCatalog.FindPickup("supply-storage"));
            var part = new ItemInstance(InventoryCatalog.FindPickup(EquipmentContent.LightFrameId));
            var box = new ItemInstance(ItemDefinition.MagazineBox);
            Assert.That(donor.Inventory.TryStore(lockerItem), Is.True);
            Assert.That(donor.Inventory.TryStore(part), Is.True);
            Assert.That(donor.Inventory.TryStore(box), Is.True);
            while (box.BoxCount < UnitInventory.BoxCapacity)
                box.PutMagazine(new ItemInstance(ItemDefinition.Magazine));
            var boxIds = box.BoxContents.Select(item => item.InstanceId).ToArray();
            Assert.That(command.PlaceInventoryFlare(donor, 0, lockerItem, pad), Is.EqualTo(SupplyActionResult.Installing));
            encounter.AdvanceInstallations(Time.timeAsDouble + 3.1, .01f);
            var locker = encounter.Installations.Single(site => site.Kind == InstallationKind.SupplyStorage);
            Assert.That(encounter.TransferInstallationStorage(donor.GetComponent<Combatant>(), locker, deposit: true, slot: 1), Is.True);
            Assert.That(locker.Storage.At(0), Is.SameAs(part));
            Guid crateId = crate.EntityId;

            Assert.That(encounter.CaptureCheckpoint(out var checkpoint, isolatedRoster: true), Is.EqualTo(CheckpointStatus.Ok));
            var saved = MapMatchCheckpoint.DecodePayload(JsonUtility.ToJson(checkpoint));
            var pile = saved.entities.supplies.Single(row => row.id == crateId.ToString("N"));
            Assert.That(pile.items.Select(item => item.id),
                Is.EqualTo(batch.Skip(1).Select(item => item.InstanceId.ToString("N"))));

            yield return SceneManager.LoadSceneAsync(scene);
            yield return null;
            command = UnityEngine.Object.FindFirstObjectByType<UnitCommand>();
            Assert.That(command.ResumeIsolatedRoleRoster(saved, profile), Is.EqualTo(CheckpointStatus.Ok));
            yield return null;
            encounter = command.ActiveEncounter;
            units = command.SquadMembers;
            donor = units[2];
            receiver = units[1];
            holder = units[3];
            crate = encounter.SupplyCrates.Single(row => row.EntityId == crateId);
            locker = encounter.Installations.Single(site => site.Kind == InstallationKind.SupplyStorage);
            Assert.That(crate.ItemCount, Is.EqualTo(2));
            Assert.That(crate.Revision, Is.EqualTo(pile.revision));
            Assert.That(holder.Inventory.ItemsAt(0).Last().InstanceId, Is.EqualTo(batch[0].InstanceId));
            Assert.That(locker.Item.InstanceId, Is.EqualTo(lockerItem.InstanceId));
            Assert.That(locker.Storage.At(0).InstanceId, Is.EqualTo(part.InstanceId));
            Assert.That(donor.Inventory.At(2).InstanceId, Is.EqualTo(box.InstanceId));
            Assert.That(donor.Inventory.At(2).BoxContents.Select(item => item.InstanceId), Is.EqualTo(boxIds));

            command.GetComponent<UnitSelection>().SelectSingle(receiver, false);
            command.PickupSupply(crate, append: false);
            Assert.That(receiver.Inventory.ItemsAt(0).Select(item => item.InstanceId),
                Is.EqualTo(batch.Skip(1).Select(item => item.InstanceId)));
            Assert.That(crate.IsEmpty, Is.True);
            Assert.That(encounter.SupplyCrates.Any(row => row.EntityId == crateId), Is.False);
            Assert.That(encounter.CaptureCheckpoint(out var final, isolatedRoster: true), Is.EqualTo(CheckpointStatus.Ok));
            Assert.That(final.entities.supplies.Any(row => row.id == crateId.ToString("N")), Is.False);
        }

        [UnityTest]
        public IEnumerator IsolatedRosterRebuildsLeaderSupportAndResumesOneRecoveryReservation()
        {
            const string scene = "Map01";
            var roles = new[] { "rifleman", MatchCoreRules.EnergySpecialistId,
                MatchCoreRules.BioEnhancedOperativeId, MatchCoreRules.InfiltrationSpecialistId,
                DevelopmentRoleCatalog.LogisticsRoleId };
            var profile = new TraitProfile();
            yield return SceneManager.LoadSceneAsync(scene);
            yield return null;
            var command = UnityEngine.Object.FindFirstObjectByType<UnitCommand>();
            Assert.That(command.DeployIsolatedRoleRoster(roles, 1, profile), Is.True);
            yield return null;

            var encounter = command.ActiveEncounter;
            var units = command.SquadMembers;
            var receiver = encounter.SquadCombatants[0];
            Assert.That(receiver.RecoveryRate(GrowthAttribute.Energy), Is.EqualTo(1));
            Assert.That(receiver.TrySpendEnergy(10), Is.True);
            double energyBefore = receiver.Energy;
            receiver.Recover(2);
            Assert.That(receiver.Energy, Is.EqualTo(energyBefore + 2));
            Assert.That(ReceivedAuraIcons.ReadMatch(receiver, units[0].Navigation, encounter, Time.timeAsDouble), Is.EqualTo(ReceivedAura.Energy));
            Assert.That(encounter.SquadCombatants[1].ActiveLeaderAura.Role, Is.Null);

            Assert.That(encounter.TryChangeIsolatedRosterLeader(units[2]), Is.True);
            receiver.SetExternalVitalModifiers(-50, 0);
            receiver.SetExternalVitalModifiers(0, 0);
            double healthBefore = receiver.CurrentHealth;
            receiver.Recover(2);
            Assert.That(receiver.CurrentHealth, Is.EqualTo(healthBefore + 3));
            Assert.That(ReceivedAuraIcons.ReadMatch(receiver, units[0].Navigation, encounter, Time.timeAsDouble), Is.EqualTo(ReceivedAura.Health));

            Assert.That(encounter.TryChangeIsolatedRosterLeader(units[4]), Is.True);
            Assert.That(receiver.ActiveLeaderAura.Role, Is.Null);
            float baseSpeed = units[0].Navigation.WalkSpeed;
            Assert.That(encounter.TryChangeIsolatedRosterLeader(units[3]), Is.True);
            Assert.That(units[0].Navigation.WalkSpeed,
                Is.EqualTo(baseSpeed + .1f * Map01Layout.MetersPerSecondPerStat).Within(.0001));

            var priorPosition = units[3].transform.position;
            units[3].transform.position = units[0].transform.position + Vector3.right * (LeaderAura.Radius + 1);
            receiver.AdvanceRecoveryFrame(Time.timeAsDouble, 0);
            Assert.That(units[0].Navigation.WalkSpeed, Is.EqualTo(baseSpeed).Within(.0001));
            units[3].transform.position = priorPosition;
            units[3].gameObject.SetActive(false);
            Assert.That(receiver.ActiveLeaderAura.Role, Is.Null);
            Assert.That(encounter.TryChangeIsolatedRosterLeader(units[3]), Is.False);
            units[3].gameObject.SetActive(true);
            receiver.AdvanceRecoveryFrame(Time.timeAsDouble, 0);
            Assert.That(ReceivedAuraIcons.ReadMatch(receiver, units[0].Navigation, encounter, Time.timeAsDouble), Is.EqualTo(ReceivedAura.Movement));

            var source = units[1];
            var target = units[0];
            Assert.That(source.Navigation.Agent.Warp(target.transform.position), Is.True);
            var treatment = ItemDefinition.ForSupply(command.EncyclopediaEquipment.Supplies.treatment);
            var item = new ItemInstance(treatment);
            Assert.That(source.Inventory.TryStore(item), Is.True);
            var selection = command.GetComponent<UnitSelection>();
            selection.SelectSingle(source, false);
            Assert.That(command.SelectManualInventorySlot(0), Is.EqualTo(SupplyActionResult.AimItem));
            Assert.That(command.ConfirmManualAid(source, 0, item, target), Is.EqualTo(SupplyActionResult.Treating));
            Assert.That(command.CaptureManualAid().remaining, Is.EqualTo(.5).Within(.001));

            selection.SelectSingle(target, false);
            Assert.That(command.CaptureManualAid(), Is.Null);
            Assert.That(source.Inventory.At(0), Is.SameAs(item));
            Assert.That(source.Inventory.IsUsing, Is.False);
            selection.SelectSingle(source, false);
            Assert.That(command.ConfirmManualAid(source, 0, item, target), Is.EqualTo(SupplyActionResult.Treating));

            Assert.That(encounter.CaptureCheckpoint(out var checkpoint, isolatedRoster: true), Is.EqualTo(CheckpointStatus.Ok));
            string serialized = JsonUtility.ToJson(checkpoint);
            var saved = MapMatchCheckpoint.DecodePayload(serialized);
            var badReservation = MapMatchCheckpoint.DecodePayload(serialized);
            badReservation.manualAid.source = target.UnitId;
            Assert.That(badReservation.Validate(isolatedRoster: true), Is.EqualTo(CheckpointStatus.Corrupt));
            string sourceId = source.UnitId, targetId = target.UnitId;
            Guid reservedId = item.InstanceId;
            yield return SceneManager.LoadSceneAsync(scene);
            yield return null;
            command = UnityEngine.Object.FindFirstObjectByType<UnitCommand>();
            Assert.That(command.ResumeIsolatedRoleRoster(saved, profile), Is.EqualTo(CheckpointStatus.Ok));
            encounter = command.ActiveEncounter;
            units = command.SquadMembers;
            source = units.Single(unit => unit.UnitId == sourceId);
            target = units.Single(unit => unit.UnitId == targetId);
            receiver = target.GetComponent<Combatant>();
            Assert.That(units[3].IsLeader, Is.True);
            Assert.That(target.Navigation.WalkSpeed,
                Is.EqualTo(baseSpeed + .1f * Map01Layout.MetersPerSecondPerStat).Within(.0001));
            Assert.That(command.GetComponent<UnitSelection>().Selected.Single(), Is.SameAs(source));
            Assert.That(command.CaptureManualAid()?.item, Is.EqualTo(reservedId.ToString("N")));
            Assert.That(source.Inventory.At(0).InstanceId, Is.EqualTo(reservedId));
            yield return new WaitForSeconds(.65f);
            Assert.That(command.CaptureManualAid(), Is.Null);
            Assert.That(source.Inventory.At(0), Is.Null);
            Assert.That(receiver.CurrentHealth, Is.EqualTo(receiver.Maximum));

            var cure = new ItemInstance(ItemDefinition.ForSupply(command.EncyclopediaEquipment.Supplies.infectionCure));
            Assert.That(source.Inventory.TryStore(cure), Is.True);
            Assert.That(receiver.TryApplyInjury(Injury.Infection, Time.timeAsDouble), Is.True);
            command.GetComponent<UnitSelection>().SelectSingle(source, false);
            Assert.That(command.ConfirmManualAid(source, 0, cure, target), Is.EqualTo(SupplyActionResult.Treating));
            Assert.That(command.CancelManualAid(), Is.True);
            Assert.That(source.Inventory.At(0), Is.SameAs(cure));
            Assert.That(source.Inventory.IsUsing, Is.False);
            Assert.That(receiver.IsInfected, Is.True);
        }

        [UnityTest]
        public IEnumerator IsolatedMixedSquadDeploysAndResumesWithIndependentState()
        {
            const string scene = "Map01";
            var roles = new[] { "rifleman", "medic", MatchCoreRules.EnergySpecialistId,
                MatchCoreRules.BioEnhancedOperativeId, MatchCoreRules.InfiltrationSpecialistId,
                DevelopmentRoleCatalog.LogisticsRoleId, "mortar-specialist", "tank-crew" };
            var profile = new TraitProfile();
            yield return SceneManager.LoadSceneAsync(scene);
            yield return null;
            var command = UnityEngine.Object.FindFirstObjectByType<UnitCommand>();
            Assert.That(command.DeployIsolatedRoleRoster(new[] { "unknown-role" }, 0, profile), Is.False);
            Assert.That(command.DeployIsolatedRoleRoster(Enumerable.Repeat("rifleman", 9).ToArray(), 0, profile), Is.False);
            Assert.That(command.DeployIsolatedRoleRoster(roles, 4, profile), Is.True);
            var selection = command.GetComponent<UnitSelection>();
            var members = command.SquadMembers;
            var actors = command.ActiveEncounter.SquadCombatants;
            Assert.That(members.Count, Is.EqualTo(8));
            Assert.That(members.Select(unit => unit.DeploymentMember.RoleId), Is.EqualTo(roles));
            Assert.That(members.Select(unit => unit.UnitId).Distinct().Count(), Is.EqualTo(8));
            Assert.That(members[4].IsLeader, Is.True);
            Assert.That(members[0].Inventory.At(UnitInventory.PrimarySlot), Is.Not.Null);
            for (int index = 2; index < members.Count; index++)
            {
                var unit = members[index];
                var design = MatchCoreRules.FindPreReleaseRole(roles[index]);
                Assert.That(actors[index].Maximum, Is.EqualTo(design.ApprovedStats.Health));
                Assert.That(actors[index].MaximumEnergy, Is.EqualTo(design.ApprovedStats.Energy));
                Assert.That(unit.Inventory.At(UnitInventory.ArmorSlot).Definition.Id, Is.EqualTo(InventoryCatalog.StartingArmorId));
                Assert.That(unit.Inventory.At(UnitInventory.PrimarySlot), Is.Null);
                Assert.That(unit.Inventory.DevelopmentStartingItem.Definition.Id, Is.EqualTo(design.ApprovedStartingItem.CatalogId));
                Assert.That(unit.Inventory.DevelopmentStartingItem.Owner, Is.SameAs(unit.Inventory));
                unit.Progression.AwardExperience(1600 + index * 23);
                Assert.That(actors[index].InvestAttribute(GrowthAttribute.Health, 0), Is.EqualTo(InvestmentResult.Applied));
                Assert.That(actors[index].InvestSkill(GrowthSkill.Q, 0), Is.EqualTo(InvestmentResult.Applied));
                actors[index].SetExternalVitalModifiers(-index, 0);
                actors[index].SetExternalVitalModifiers(0, 0);
                Assert.That(actors[index].TrySpendEnergy(index), Is.True);
                unit.Navigation.RestoreMovementState(new SquadMemberCheckpoint { stamina = 70 + index }, Time.timeAsDouble);
            }
            selection.SelectSingle(members[6], false);
            selection.SelectSingle(members[2], true);
            selection.SetGroup(3);
            Assert.That(command.ActiveEncounter.CaptureCheckpoint(out _), Is.EqualTo(CheckpointStatus.Unavailable));
            Assert.That(command.ActiveEncounter.CaptureCheckpoint(out var captured, isolatedRoster: true), Is.EqualTo(CheckpointStatus.Ok));
            string serialized = JsonUtility.ToJson(captured);
            var saved = MapMatchCheckpoint.DecodePayload(serialized);
            Assert.That(saved.Validate(), Is.EqualTo(CheckpointStatus.Incompatible));
            Assert.That(saved.CanResume, Is.False);
            foreach (var row in saved.squad.members)
                Assert.That(row.ValidForRuntimeRole(isolatedFixture: true), Is.True, $"Serialized {row.role} member");
            Assert.That(saved.squad.ValidForRoster(isolatedRoster: true), Is.True, "Serialized squad validation");
            Assert.That(saved.entities.Valid(saved), Is.True, "Serialized world validation");
            Assert.That(saved.manualAid, Is.Null);
            Assert.That(saved.entities.scheduledLoot, Is.Null);
            Assert.That(saved.Validate(isolatedRoster: true), Is.EqualTo(CheckpointStatus.Ok), "Serialized fixture validation");

            var badItems = MapMatchCheckpoint.DecodePayload(serialized);
            badItems.squad.members[3].inventory.slots[UnitInventory.ArmorSlot].items[0].id =
                badItems.squad.members[2].StartingItemRecord.id;
            Assert.That(badItems.Validate(isolatedRoster: true), Is.EqualTo(CheckpointStatus.Corrupt));
            var badMembers = MapMatchCheckpoint.DecodePayload(serialized);
            badMembers.squad.members[3].memberId = badMembers.squad.members[2].memberId;
            Assert.That(badMembers.Validate(isolatedRoster: true), Is.EqualTo(CheckpointStatus.Corrupt));

            yield return SceneManager.LoadSceneAsync(scene);
            yield return null;
            command = UnityEngine.Object.FindFirstObjectByType<UnitCommand>();
            Assert.That(command.ResumeDiagnostic(saved, profile), Is.EqualTo(CheckpointStatus.Unavailable));
            Assert.That(command.ResumeIsolatedRoleRoster(badItems, profile), Is.EqualTo(CheckpointStatus.Corrupt));
            Assert.That(command.ActiveEncounter, Is.Null);
            Assert.That(command.ResumeIsolatedRoleRoster(saved, profile), Is.EqualTo(CheckpointStatus.Ok));
            Assert.That(command.ActiveEncounter.CaptureCheckpoint(out var restored, isolatedRoster: true), Is.EqualTo(CheckpointStatus.Ok));
            Assert.That(restored.squad.members.Select(row => row.memberId), Is.EqualTo(saved.squad.members.Select(row => row.memberId)));
            Assert.That(restored.squad.selection, Is.EqualTo(saved.squad.selection));
            Assert.That(restored.squad.groups.Single().members, Is.EqualTo(saved.squad.groups.Single().members));
            for (int index = 0; index < 8; index++)
            {
                var expected = saved.squad.members[index];
                var actual = restored.squad.members[index];
                Assert.That((actual.unitId, actual.role, actual.leader), Is.EqualTo((expected.unitId, expected.role, expected.leader)));
                Assert.That((actual.health, actual.energy, actual.stamina, actual.shield),
                    Is.EqualTo((expected.health, expected.energy, expected.stamina, expected.shield)));
                Assert.That((actual.progress.ap, actual.progress.sp, actual.progress.total),
                    Is.EqualTo((expected.progress.ap, expected.progress.sp, expected.progress.total)));
                Assert.That(actual.inventory.slots[UnitInventory.ArmorSlot].items[0].id,
                    Is.EqualTo(expected.inventory.slots[UnitInventory.ArmorSlot].items[0].id));
                Assert.That(actual.StartingItemRecord?.id, Is.EqualTo(expected.StartingItemRecord?.id));
            }
        }

        [UnityTest]
        public IEnumerator IsolatedMapRuntimeUsesApprovedRoleVitalsAndRestoresNormalMemberPayloads()
        {
            yield return SceneManager.LoadSceneAsync("Map01");
            yield return null;
            var command = UnityEngine.Object.FindFirstObjectByType<UnitCommand>();
            var template = UnityEngine.Object.FindFirstObjectByType<SquadUnit>();
            var point = template.transform.position;
            var energyUnit = template.CreateDeploymentSlot("fixture-energy", point);
            var bioUnit = template.CreateDeploymentSlot("fixture-bio", point);
            var restoredUnit = template.CreateDeploymentSlot("fixture-restored", point);
            var infiltrationUnit = template.CreateDeploymentSlot("fixture-infiltration", point);
            try
            {
                Assert.That(Map01Probe.DeployRosterForProbe(command, new TraitProfile(), 1), Is.True);
                var encounter = command.ActiveEncounter;
                Assert.That(encounter.AllowsIsolatedRoleFixtures, Is.True);
                Assert.That(encounter.SquadCombatants[0].Maximum, Is.EqualTo(300));
                Assert.That(encounter.SquadCombatants[0].CaptureSquadMember(1,
                    command.FloorRules?.FloorAt(encounter.SquadCombatants[0].transform.position) ?? 1, Time.timeAsDouble).Valid, Is.True);
                Assert.That(DevelopmentRoleCatalog.Roles.Count, Is.EqualTo(12));
                Assert.That(MatchCoreRules.RoleCount, Is.EqualTo(9));
                foreach (var design in DevelopmentRoleCatalog.Roles)
                {
                    Assert.That(MatchCoreRules.HasRole(design.Id), Is.False);
                    var stats = MatchCoreRules.ForRuntimeRole(design.Id, isolatedFixture: true);
                    Assert.That((stats.Health, stats.Energy, stats.MoveStat), Is.EqualTo(
                        (design.ApprovedStats.Health.Value, design.ApprovedStats.Energy.Value, design.ApprovedStats.Move.Value)));
                }

                var energy = Initialize(energyUnit, MatchCoreRules.EnergySpecialistId);
                Assert.That(energy.MaximumEnergy, Is.EqualTo(280));
                Assert.That(energy.MaximumShield, Is.EqualTo(40));
                Assert.That(energy.InvestSkill(GrowthSkill.Q, 0), Is.EqualTo(InvestmentResult.Applied));
                Assert.That(energy.InvestSkill(GrowthSkill.Training, 0), Is.EqualTo(InvestmentResult.Applied));
                Assert.That(energy.InvestSkill(GrowthSkill.Training, 1), Is.EqualTo(InvestmentResult.Applied));
                Assert.That(energy.MaximumShield, Is.EqualTo(90));
                Assert.That(energy.Shield, Is.EqualTo(40));
                Assert.That(energy.TrySpendEnergy(10), Is.True);
                energy.Recover(2);
                Assert.That(energy.Energy, Is.EqualTo(272));

                var infiltration = Initialize(infiltrationUnit, MatchCoreRules.InfiltrationSpecialistId);
                float initialSpeed = infiltrationUnit.Navigation.WalkSpeed;
                Assert.That(infiltration.InvestSkill(GrowthSkill.Q, 0), Is.EqualTo(InvestmentResult.Applied));
                Assert.That(infiltrationUnit.Navigation.WalkSpeed, Is.EqualTo(
                    initialSpeed + .05f * Map01Layout.MetersPerSecondPerStat).Within(.001));

                var bio = Initialize(bioUnit, MatchCoreRules.BioEnhancedOperativeId);
                Assert.That(bio.InvestSkill(GrowthSkill.Q, 0), Is.EqualTo(InvestmentResult.Applied));
                Assert.That(bio.InvestSkill(GrowthSkill.Training, 0), Is.EqualTo(InvestmentResult.Applied));
                Assert.That(bio.InvestSkill(GrowthSkill.Training, 1), Is.EqualTo(InvestmentResult.Applied));
                Assert.That(bio.InvestAttribute(GrowthAttribute.Health, 0), Is.EqualTo(InvestmentResult.Applied));
                Assert.That(bio.InvestAttribute(GrowthAttribute.Energy, 0), Is.EqualTo(InvestmentResult.Applied));
                Assert.That(bio.MaximumEnergy, Is.EqualTo(300 + MatchAttributeGrowth.DefaultCapacityPerRank));
                bio.SetExternalVitalModifiers(-10, 0);
                bio.SetExternalVitalModifiers(0, 0);
                double before = bio.CurrentHealth;
                bio.Recover(2);
                Assert.That(bio.CurrentHealth, Is.EqualTo(before + 2 * bio.RecoveryRate(GrowthAttribute.Health)).Within(.0001));

                double now = Time.timeAsDouble;
                var captured = bio.CaptureSquadMember(20, command.FloorRules?.FloorAt(bio.transform.position) ?? 1, now);
                var payload = JsonUtility.FromJson<SquadMemberCheckpoint>(JsonUtility.ToJson(captured));
                Assert.That(payload.Valid, Is.False, "The fixture role must stay outside normal checkpoint admission.");
                payload.stamina -= 15;
                payload.maximumEnergy++;
                Assert.That(encounter.TryReadIsolatedSquadMember(payload, out _), Is.False);
                payload.maximumEnergy--;
                Assert.That(encounter.TryReadIsolatedSquadMember(payload, out var restored), Is.True);
                var replacement = Initialize(restoredUnit, payload.role, restored.Progress, restored.Inventory);
                Assert.That(replacement.RestoreSquadState(restored, now), Is.True);
                Assert.That(replacement.CurrentHealth, Is.EqualTo(payload.health));
                Assert.That(replacement.Energy, Is.EqualTo(payload.energy));
                Assert.That(replacement.MaximumEnergy, Is.EqualTo(payload.maximumEnergy));
                Assert.That(replacement.Shield, Is.EqualTo(payload.shield));
                Assert.That(restoredUnit.Navigation.CheckpointStamina, Is.EqualTo(payload.stamina));
                Assert.That(restoredUnit.Progression.SkillPoints, Is.EqualTo(bioUnit.Progression.SkillPoints));
                Assert.That(restoredUnit.Progression.AttributePoints, Is.EqualTo(bioUnit.Progression.AttributePoints));
                Assert.That(restoredUnit.Inventory.At(UnitInventory.ArmorSlot).InstanceId,
                    Is.EqualTo(bioUnit.Inventory.At(UnitInventory.ArmorSlot).InstanceId));
                Assert.That(restoredUnit.Inventory.At(UnitInventory.PrimarySlot), Is.Null);

                Combatant Initialize(SquadUnit unit, string role, UnitProgression progress = null, UnitInventory inventory = null)
                {
                    unit.DeploymentMember = new SquadFormation.Member(20, role, role, Rank.Unspecified);
                    unit.Progression = progress ?? MatchCoreRules.NewProgression();
                    if (progress == null) unit.Progression.AwardExperience(100000);
                    unit.Inventory = inventory ?? UnitInventory.CreateDevelopmentPack(role);
                    if (inventory == null)
                        Assert.That(unit.Inventory.TryEquip(new ItemInstance(
                            InventoryCatalog.StartingArmor(command.EncyclopediaEquipment.Armor)), out _), Is.True);
                    var actor = unit.gameObject.AddComponent<Combatant>();
                    actor.Initialize(encounter, unit.Navigation, isolatedRoleFixture: true);
                    unit.AutoGrowth = new AutoGrowth(null, unit.Progression, (skill, choice) => InvestmentResult.Inactive);
                    return actor;
                }
            }
            finally
            {
                UnityEngine.Object.Destroy(energyUnit.gameObject);
                UnityEngine.Object.Destroy(bioUnit.gameObject);
                UnityEngine.Object.Destroy(restoredUnit.gameObject);
                UnityEngine.Object.Destroy(infiltrationUnit.gameObject);
            }
        }

        [UnityTest]
        public IEnumerator LayeredMapMemberPreservesThirdFloorPose()
        {
            yield return SceneManager.LoadSceneAsync("Map01Floors");
            yield return null;
            GameObject.Find("Use default squad").GetComponent<Button>().onClick.Invoke();
            yield return null;
            var command = UnityEngine.Object.FindFirstObjectByType<UnitCommand>();
            var actor = command.ActiveEncounter.SquadCombatants[0];
            Assert.That(actor.InstallationOwner.Navigation.Agent.Warp(new Vector3(-1090, 10, -1165)), Is.True);
            int floor = command.FloorRules.FloorAt(actor.transform.position);
            var original = actor.CaptureSquadMember(1, floor, Time.timeAsDouble);
            var restored = JsonUtility.FromJson<SquadMemberCheckpoint>(JsonUtility.ToJson(original));
            Assert.That(restored.Valid, Is.True);
            Assert.That(restored.floor, Is.EqualTo(3));
            Assert.That(command.FloorRules.FloorAt(restored.position), Is.EqualTo(3));
        }

        [UnityTest]
        public IEnumerator CheckpointAtHealthEnhancementExpiryCapsSavedHealthBeforeTheNextFrame()
        {
            yield return SceneManager.LoadSceneAsync("Map01");
            yield return null;
            var command = UnityEngine.Object.FindFirstObjectByType<UnitCommand>();
            var profile = new TraitProfile();
            Assert.That(Map01Probe.DeployRosterForProbe(command, profile, 1), Is.True);
            yield return null;

            var actor = command.ActiveEncounter.SquadCombatants[0];
            var health = InventoryCatalog.FindPickup("health-up");
            var mobility = InventoryCatalog.FindPickup("mobility-up");
            int baseMaximum = actor.Maximum;
            double start = Time.timeAsDouble;
            Assert.That(actor.ApplyContent(health, start), Is.True);
            Assert.That(actor.CurrentHealth, Is.EqualTo(baseMaximum));
            actor.Recover(40, start + 40);
            double enhancedHealth = actor.CurrentHealth;
            Assert.That(enhancedHealth, Is.GreaterThan(baseMaximum));
            Assert.That(actor.ApplyContent(mobility, start + 30), Is.True);

            double expires = start + health.Duration;
            var active = actor.CaptureSquadMember(1, 1, expires - .5);
            Assert.That(active.maximumHealth, Is.EqualTo(baseMaximum + 150));
            Assert.That(active.health, Is.EqualTo(enhancedHealth));
            Assert.That(Array.Exists(active.effects, effect => effect.id == "item:HealthUp"), Is.True);

            var expired = actor.CaptureSquadMember(1, 1, expires);
            Assert.That(expired.maximumHealth, Is.EqualTo(baseMaximum));
            Assert.That(expired.health, Is.EqualTo(baseMaximum));
            Assert.That(Array.Exists(expired.effects, effect => effect.id == "item:HealthUp"), Is.False);
            Assert.That(Array.Find(expired.effects, effect => effect.id == "item:Mobility").remaining, Is.EqualTo(30));
            Assert.That(actor.CurrentHealth, Is.EqualTo(enhancedHealth), "Capturing a checkpoint must not mutate the live actor.");
            actor.AdvanceItemEffects(expires);
            Assert.That(actor.CurrentHealth, Is.EqualTo(baseMaximum));
        }

        [UnityTest]
        public IEnumerator ContinuingPreservesIndependentGrowthAcrossMultipleLevels()
        {
            const string scene = "Map01";
            string path = Path.Combine(Path.GetTempPath(), "TaskForce-Growth-" + Guid.NewGuid().ToString("N"));
            var profile = new TraitProfile();
            yield return SceneManager.LoadSceneAsync(scene);
            yield return null;
            var command = UnityEngine.Object.FindFirstObjectByType<UnitCommand>();
            command.UseIsolatedSaves(path);
            command.ProbeProfile = profile;
            command.GetComponent<FormationPanel>().UseTraitProfile(profile);
            GameObject.Find("Use default squad").GetComponent<Button>().onClick.Invoke();
            yield return null;

            var first = command.SquadMembers[0];
            var second = command.SquadMembers[1];
            string firstId = first.UnitId;
            string secondId = second.UnitId;
            var selection = command.GetComponent<UnitSelection>();
            first.Progression.AwardExperience(1037.5m);
            second.Progression.AwardExperience(99.5m);
            selection.SelectSingle(first, false);
            for (int rank = 0; rank < 4; rank++)
            {
                Assert.That(command.InvestAttribute(first, GrowthAttribute.Health, rank), Is.EqualTo(InvestmentResult.Applied));
                Assert.That(command.InvestSkill(first, GrowthSkill.Training, rank), Is.EqualTo(InvestmentResult.Applied));
            }
            Assert.That(command.InvestAttribute(first, GrowthAttribute.Health, 4), Is.EqualTo(InvestmentResult.MaximumRank));
            Assert.That(command.InvestSkill(first, GrowthSkill.Training, 4), Is.EqualTo(InvestmentResult.MaximumRank));
            selection.SelectSingle(second, false);
            Assert.That(command.InvestAttribute(second, GrowthAttribute.Energy, 0), Is.EqualTo(InvestmentResult.Applied));

            Assert.That(command.PlayerSaves.Save(command.ActiveEncounter, MatchSaveType.Manual, "Independent growth"),
                Is.EqualTo(CheckpointStatus.Ok));
            Assert.That(command.PlayerSaves.List(MatchSaveType.Manual, out var slots), Is.EqualTo(CheckpointStatus.Ok));
            Assert.That(slots.Count, Is.EqualTo(1));
            string slot = slots[0].Id;

            yield return SceneManager.LoadSceneAsync(scene);
            yield return null;
            command = UnityEngine.Object.FindFirstObjectByType<UnitCommand>();
            command.UseIsolatedSaves(path);
            Assert.That(command.PlayerSaves.Read(MatchSaveType.Manual, slot, false, profile, out var saved),
                Is.EqualTo(CheckpointStatus.Ok));
            Assert.That(command.ResumePlayerCheckpoint(saved, profile), Is.EqualTo(CheckpointStatus.Ok));

            first = command.SquadMembers[0];
            second = command.SquadMembers[1];
            Assert.That(first.UnitId, Is.EqualTo(firstId));
            Assert.That(second.UnitId, Is.EqualTo(secondId));
            Assert.That(first.Progression.Level, Is.EqualTo(6));
            Assert.That(first.Progression.Experience, Is.EqualTo(37.5m));
            Assert.That(first.Progression.AttributePoints, Is.EqualTo(2));
            Assert.That(first.Progression.SkillPoints, Is.EqualTo(2));
            Assert.That(first.Progression.AttributeRank(GrowthAttribute.Health), Is.EqualTo(4));
            Assert.That(first.Progression.SkillRank(GrowthSkill.Training), Is.EqualTo(4));
            Assert.That(second.Progression.Level, Is.EqualTo(1));
            Assert.That(second.Progression.Experience, Is.EqualTo(99.5m));
            Assert.That(second.Progression.AttributePoints, Is.Zero);
            Assert.That(second.Progression.SkillPoints, Is.EqualTo(1));
            Assert.That(second.Progression.AttributeRank(GrowthAttribute.Energy), Is.EqualTo(1));
            Assert.That(second.Progression.SkillRank(GrowthSkill.Training), Is.Zero);

            first.Progression.AwardExperience(100000m);
            second.Progression.AwardExperience(.5m);
            Assert.That(first.Progression.Level, Is.EqualTo(20));
            Assert.That(first.Progression.Experience, Is.Zero);
            Assert.That(first.Progression.PostCapExperience, Is.GreaterThan(0));
            Assert.That(first.Progression.AttributePoints, Is.EqualTo(16));
            Assert.That(first.Progression.SkillPoints, Is.EqualTo(16));
            Assert.That(second.Progression.Level, Is.EqualTo(2));
            Assert.That(second.Progression.Experience, Is.Zero);
            Assert.That(second.Progression.PostCapExperience, Is.Zero);
            Assert.That(second.Progression.AttributePoints, Is.EqualTo(1));
            Assert.That(second.Progression.SkillPoints, Is.EqualTo(2));
        }

        [UnityTest]
        public IEnumerator RoundTripKeepsSeparateSquadLivesSkillAndTransferredItems()
        {
            yield return SceneManager.LoadSceneAsync("Map01");
            yield return null;
            var command = UnityEngine.Object.FindFirstObjectByType<UnitCommand>();
            string realProfile = PlayerPrefs.GetString(TraitProfile.SaveKey);
            GameObject.Find("Use default squad").GetComponent<Button>().onClick.Invoke();
            yield return null;
            var encounter = command.ActiveEncounter;
            var layout = Resources.FindObjectsOfTypeAll<Map01Layout>()[0];
            Assert.That(Map01Probe.PrepareSquadCheckpointFixture(command, layout), Is.True, "Map01 squad fixture setup");
            Assert.That(encounter.CaptureCheckpoint(out var value), Is.EqualTo(CheckpointStatus.Ok));
            string id = Guid.NewGuid().ToString("N");
            string root = Path.Combine(Path.GetTempPath(), "TaskForce-Squad-" + id);
            var store = new MatchCheckpointStore(root);
            Assert.That(store.Write(id, value), Is.EqualTo(CheckpointStatus.Ok));
            Assert.That(store.Read(id, out var saved), Is.EqualTo(CheckpointStatus.Ok));
            Assert.That(Map01Probe.SquadCheckpointMatches(encounter, saved), Is.True, "Restored domain state");
            var first = encounter.SquadCombatants[0];
            var oldItem = first.InstallationOwner.Inventory.At(0);
            saved.squad.members[1].inventory.slots[UnitInventory.ReserveSlot].items[0].id =
                saved.squad.members[0].inventory.slots[0].items[0].contents[0].id;
            Assert.That(encounter.PreviewCheckpoint(saved, out _), Is.EqualTo(CheckpointStatus.Corrupt));
            Assert.That(first.InstallationOwner.Inventory.At(0), Is.SameAs(oldItem));
            saved.squad.members[1].unitId = saved.squad.members[0].unitId;
            Assert.That(store.Write(id, saved), Is.EqualTo(CheckpointStatus.Corrupt));
            Assert.That(store.Read(id, out var unchanged), Is.EqualTo(CheckpointStatus.Ok));
            Assert.That(Map01Probe.SquadCheckpointMatches(encounter, unchanged), Is.True);
            Assert.That(PlayerPrefs.GetString(TraitProfile.SaveKey), Is.EqualTo(realProfile));
        }
    }
}
