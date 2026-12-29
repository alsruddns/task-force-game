#if TF_INTERNAL_QA
using System;
using System.Collections;
using System.IO;
using System.Linq;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.UI;

namespace TaskForce.Rts
{
    public sealed partial class Map01Probe
    {
        private IEnumerator VerifyQa52E()
        {
            yield return null;
            var args = Environment.GetCommandLineArgs();
            int captureOption = Array.IndexOf(args, "-tfQa52ECapture");
            bool render = captureOption >= 0;
            var device = SystemInfo.graphicsDeviceType;
            var command = GetComponent<UnitCommand>();
            var profile = new TraitProfile();
            if (!Check52E(!TraitProfile.RegularProfileAllowed && command.PlayerSaves == null && !command.QaRolePreview &&
                (render ? device == GraphicsDeviceType.Direct3D11 && captureOption + 1 < args.Length
                    : device == GraphicsDeviceType.Null), "isolated player")) yield break;
            if (!Check52E(DeployRosterForProbe(command, profile, 8) && SkipQaSmokeRoaming(command.ActiveEncounter.Roaming) &&
                command.SquadMembers.Count == 8, "eight member deploy")) yield break;

            var encounter = command.ActiveEncounter;
            var lead = command.SquadMembers[0];
            var selection = command.GetComponent<UnitSelection>();
            var input = command.GetComponent<RtsInputController>();
            var camera = input.CameraController;
            var hud = FindFirstObjectByType<PrototypeHud>();
            selection.SelectSingle(lead, false);
            yield return null;
            yield return null;
            if (!Check52E(camera.ZoomSize == 24 && camera.Pitch == 60 &&
                command.SquadMembers.All(member =>
                {
                    Vector3 point = camera.ViewCamera.WorldToViewportPoint(member.transform.position);
                    return point.z > 0 && point.x is > .1f and < .9f && point.y is > .2f and < .8f;
                }), "new starting view")) yield break;
            camera.Zoom(100);
            camera.StepPose(10);
            if (!Check52E(camera.ZoomSize == 12, "close limit")) yield break;
            camera.Zoom(-100);
            camera.StepPose(10);
            if (!Check52E(camera.ZoomSize == 275, "overview limit")) yield break;
            camera.ResetCamera();
            if (!Check52E(hud.ToggleSkillInvestment() && GameObject.Find("Unit Growth") != null &&
                hud.ToggleSkillInvestment() && Press("Pause Match") && Time.timeScale == 0 &&
                Press("Resume Match") && Time.timeScale > 0, "growth and pause menu routes")) yield break;

            var pad = CampfirePad;
            var squad = command.SquadMembers;
            for (int index = 1; index < squad.Count; index++)
            {
                Vector2 offset = new(5 + 3 * (index % 4), 2 + 4 * (index / 4));
                if (!Check52E(MapRoute.TryGround(MapRoute.Flat(pad) + offset, out var point) &&
                    squad[index].Navigation.Agent.Warp(point), "reposition member")) yield break;
            }
            var light = new ItemInstance(InventoryCatalog.FindPickup("placed-light"));
            if (!Check52E(InstallationResumeFixture.WarpForPlacement(lead, pad, Vector3.back) &&
                lead.Inventory.TryStore(light) && command.UseInventorySlot(0) == SupplyActionResult.AimItem,
                "prepare support light")) yield break;
            input.ConfirmInventoryPoint(pad);
            encounter.AdvanceInstallations(Time.timeAsDouble + light.Definition.Duration + .1, .01f);
            var placed = encounter.Installations.SingleOrDefault();
            if (!Check52E(placed?.Item == light, "install support light")) yield break;
            input.SelectInstallation(placed);
            yield return null;
            if (!Check52E(Press("Operate installation") && placed.LightOn, "show light state")) yield break;
            foreach (var member in squad.Skip(1)) selection.SelectSingle(member, true);
            camera.FocusMapPoint(pad + new Vector3(6, 0, 4));

            UiText.SetLanguage(UiText.KoreanAvailable ? UiText.KoreanCode : UiText.EnglishCode, persist: false);
            string original = profile.Encode();
            var snapshot = encounter.Weather.Snapshot;
            snapshot.elapsed = 590;
            snapshot.currentPlan.kind = WeatherKind.Clear;
            snapshot.currentPlan.level = 0;
            snapshot.currentPlan.regionId = null;
            snapshot.nextPlan.kind = WeatherKind.Earthquake;
            snapshot.nextPlan.level = 4;
            snapshot.nextPlan.regionId = "port";
            if (!Check52E(encounter.RestoreWeather(snapshot), "restore port warning plan")) yield break;
            yield return null;
            var installation = GameObject.Find("Installation panel")?.GetComponent<RectTransform>();
            var rescue = GameObject.Find("Map01 Evacuation")?.GetComponent<RectTransform>();
            var minimap = GameObject.Find("Map01 Minimap")?.GetComponent<RectTransform>();
            var radio = GameObject.Find("Weather Radio Panel")?.GetComponent<RectTransform>();
            var warning = GameObject.Find("Regional Weather Alert")?.GetComponent<Text>();
            if (!Check52E(encounter.Weather.Warning.RegionId == "port" &&
                warning != null && warning.text.Contains(UiText.Get("WeatherEarthquake")), "restored regional warning")) yield break;
            if (!Check52E(installation != null && rescue != null && minimap != null && radio != null &&
                installation.anchorMin == new Vector2(1, 0) && selection.Selected.Count == 8 &&
                encounter.Actors.All(actor => actor == null || !actor.Enemy), "eight member HUD and installation dock")) yield break;
            if (render && !Check52E(!Bounds52E(installation).Overlaps(Bounds52E(rescue)) &&
                !Bounds52E(installation).Overlaps(Bounds52E(warning.rectTransform)) &&
                !Bounds52E(installation).Overlaps(Bounds52E(minimap)) &&
                !Bounds52E(radio).Overlaps(Bounds52E(warning.rectTransform)), "rendered HUD clearance")) yield break;
            if (!Check52E(profile.Encode() == original && command.PlayerSaves == null, "in-memory profile isolation")) yield break;

            if (render && !Check52E(Capture52E(args[captureOption + 1], camera.ViewCamera, hud.GameplayCanvas),
                "standalone offscreen PNG")) yield break;
            Debug.Log($"TFQA52E_HUD pass=True members=8 zoom=24 close=12 overview=275 warning=True overlap=False rendered={render}");
            Application.Quit(0);
        }

        private static Rect Bounds52E(RectTransform panel)
        {
            var corners = new Vector3[4];
            panel.GetWorldCorners(corners);
            return Rect.MinMaxRect(corners[0].x, corners[0].y, corners[2].x, corners[2].y);
        }

        private static bool Capture52E(string path, Camera view, Canvas canvas)
        {
            if (!Path.IsPathFullyQualified(path) || File.Exists(path)) return false;
            const int width = 2560, height = 1440, uiLayer = 5;
            var target = new RenderTexture(width, height, 24, RenderTextureFormat.ARGB32);
            var image = new Texture2D(width, height, TextureFormat.RGB24, false);
            try
            {
                if (!target.Create()) return false;
                view.targetTexture = target;
                view.aspect = width / (float)height;
                view.cullingMask |= 1 << uiLayer;
                canvas.GetComponent<CanvasScaler>().enabled = false;
                canvas.renderMode = RenderMode.ScreenSpaceCamera;
                canvas.worldCamera = view;
                canvas.planeDistance = 1;
                canvas.scaleFactor = 1.6f;
                foreach (var child in canvas.GetComponentsInChildren<Transform>(true)) child.gameObject.layer = uiLayer;
                Canvas.ForceUpdateCanvases();
                var request = new RenderPipeline.StandardRequest { destination = target };
                if (!RenderPipeline.SupportsRenderRequest(view, request)) return false;
                RenderPipeline.SubmitRenderRequest(view, request);
                Canvas.ForceUpdateCanvases();
                RenderPipeline.SubmitRenderRequest(view, request);
                RenderTexture.active = target;
                image.ReadPixels(new Rect(0, 0, width, height), 0, 0, false);
                var pixels = image.GetPixels32();
                if (Enumerable.Range(0, 1500).Select(index => pixels[index * 2081 % pixels.Length]).Distinct().Count() <= 16)
                    return false;
                File.WriteAllBytes(path, image.EncodeToPNG());
                return true;
            }
            finally
            {
                RenderTexture.active = null;
                view.targetTexture = null;
                Destroy(image);
                Destroy(target);
            }
        }

        private static bool Check52E(bool valid, string step)
        {
            if (valid) return true;
            Debug.LogError("TFQA52E_HUD failed: " + step);
            Application.Quit(2);
            return false;
        }
    }
}
#endif
