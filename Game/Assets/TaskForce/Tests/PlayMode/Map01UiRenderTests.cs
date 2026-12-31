using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UI;
using Object = UnityEngine.Object;

namespace TaskForce.Rts.Tests
{
    public sealed partial class Map01UiRenderTests
    {
        private static readonly Vector2Int[] Sizes = { new(960, 720), new(1920, 1080), new(2560, 1440) };

        [UnityTest]
        public IEnumerator RenderFormationOptionsAndRosterToTextures()
        {
            string[] args = Environment.GetCommandLineArgs();
            int option = Array.IndexOf(args, "-tfUiCaptureOutput");
            if (option < 0) Assert.Ignore("Run the opt-in offscreen capture with -tfUiCaptureOutput.");
            Assert.That(Application.isBatchMode, Is.True);
            Assert.That(option + 1, Is.LessThan(args.Length));
            if (SystemInfo.graphicsDeviceType == GraphicsDeviceType.Null)
                Assert.Ignore("GPU unavailable; rendered UI evidence is N/A.");

            string directory = args[option + 1];
            Assert.That(Path.IsPathFullyQualified(directory), Is.True);
            Assert.That(Directory.Exists(directory), Is.False, "Use a new output directory.");
            Directory.CreateDirectory(directory);
            string originalLanguage = UiText.PreferredLanguage;
            try
            {
                foreach (string language in new[] { UiText.EnglishCode, UiText.KoreanCode })
                {
                    UiText.SetLanguage(language, persist: false);
                    if (language == UiText.KoreanCode) Assert.That(UiText.IsKorean, Is.True, "A usable Korean OS font is required.");
                    yield return SceneManager.LoadSceneAsync("Map01");
                    yield return null;
                    var command = Object.FindFirstObjectByType<UnitCommand>();
                    var profile = new TraitProfile();
                    command.ProbeProfile = profile;
                    command.GetComponent<FormationPanel>().UseTraitProfile(profile);
                    GameObject.Find("Team Name").GetComponent<InputField>().text = UiText.IsKorean ? "지도 확인" : "Map review";
                    for (int slot = 0; slot < 8; slot++)
                        Click("Add " + (slot < 4 ? "Rifleman (3 max)" : slot < 6 ? "Medic (2 max)" :
                            slot == 6 ? "Scout (4 max)" : "Radio Operator (4 max)"));
                    Click("Leader 8");
                    yield return null;
                    CapturePage(directory, language, "formation", "Formation", command.Display.Scale);

                    Click("Formation Display Options");
                    yield return null;
                    CapturePage(directory, language, "display", "Save Menu Card", command.Display.Scale);
                    Click("Back from Display Options");
                    Click("Start combat");
                    yield return null;
                    yield return null;
                    Assert.That(command.SquadMembers.Count, Is.EqualTo(8));
                    Click("Select member 8");
                    yield return null;
                    Assert.That(GameObject.Find("Combat Inventory Dock"), Is.Not.Null);
                    CapturePage(directory, language, "roster-inventory", "Squad Roster HUD", command.Display.Scale);
                    Click("Unit Details Button");
                    foreach (int scale in new[] { 80, 90, 100, 110, 120 })
                        CapturePage(directory, language, $"camera-menu-{scale}", "Camera and Training Tools", scale);
                }
            }
            finally { UiText.SetLanguage(originalLanguage, persist: false); }
        }

        private static void Click(string name)
        {
            var button = GameObject.Find(name)?.GetComponent<Button>();
            Assert.That(button != null && button.interactable, Is.True, name);
            button.onClick.Invoke();
        }

        private static void CapturePage(string directory, string language, string page, string panelName, int uiScale)
        {
            foreach (var size in Sizes)
            {
                string tag = $"{language}-{page}-{size.x}x{size.y}";
                Capture(Path.Combine(directory, tag), panelName, size, uiScale);
            }
        }

        private static void Capture(string path, string panelName, Vector2Int size, int uiScale)
        {
            const int uiLayer = 5;
            var cameraObject = new GameObject("Offscreen UI diagnostic camera");
            var camera = cameraObject.AddComponent<Camera>();
            camera.enabled = false;
            camera.clearFlags = CameraClearFlags.SolidColor;
            camera.backgroundColor = new Color(.12f, .16f, .18f);
            camera.cullingMask = 1 << uiLayer;
            camera.allowHDR = camera.allowMSAA = false;
            var target = new RenderTexture(size.x, size.y, 24, RenderTextureFormat.ARGB32);
            var preview = new Texture2D(size.x, size.y, TextureFormat.RGB24, false);
            var previousTarget = RenderTexture.active;
            var canvases = Object.FindObjectsByType<Canvas>(FindObjectsSortMode.None)
                .Where(canvas => canvas.isRootCanvas).Select(canvas => new CanvasState(canvas)).ToArray();
            try
            {
                Assert.That(target.Create(), Is.True);
                camera.targetTexture = target;
                camera.aspect = size.x / (float)size.y;
                foreach (var state in canvases) state.Configure(camera, uiLayer, size, uiScale);
                Canvas.ForceUpdateCanvases();
                var panel = GameObject.Find(panelName)?.GetComponent<RectTransform>();
                Assert.That(panel, Is.Not.Null, panelName);
                if (panelName == "Camera and Training Tools")
                    AssertCameraMenuLayout(panel, camera, size, path);
                var request = new RenderPipeline.StandardRequest { destination = target };
                RenderPipeline.SubmitRenderRequest(camera, request);
                Canvas.ForceUpdateCanvases();
                RenderPipeline.SubmitRenderRequest(camera, request);
                RenderTexture.active = target;
                preview.ReadPixels(new Rect(0, 0, size.x, size.y), 0, 0, false);
                File.WriteAllBytes(path + ".png", preview.EncodeToPNG());
                RecordPanelText(path, panel, camera);
            }
            finally
            {
                RenderTexture.active = previousTarget;
                foreach (var state in canvases) state.Restore();
                camera.targetTexture = null;
                Object.DestroyImmediate(cameraObject);
                Object.DestroyImmediate(target);
                Object.DestroyImmediate(preview);
            }
        }

        private static void AssertCameraMenuLayout(RectTransform tools, Camera camera, Vector2Int size, string caseName)
        {
            var menuButton = GameObject.Find("Pause Match").GetComponent<Button>();
            var resetButton = GameObject.Find("Reset Camera").GetComponent<Button>();
            var help = tools.Find("Controls").GetComponent<Text>();
            var menu = ScreenBounds((RectTransform)menuButton.transform, camera);
            var guide = ScreenBounds(tools, camera);
            var helpBounds = ScreenBounds(help.rectTransform, camera);
            var reset = ScreenBounds((RectTransform)resetButton.transform, camera);

            foreach (var rect in new[] { menu, guide, helpBounds, reset })
                Assert.That(rect.xMin >= 0 && rect.yMin >= 0 && rect.xMax <= size.x && rect.yMax <= size.y, Is.True, caseName);
            Assert.That(menu.yMin > guide.yMax || menu.xMin > guide.xMax, Is.True, caseName);
            Assert.That(helpBounds.Overlaps(reset), Is.False, caseName);
            var caption = menuButton.GetComponentInChildren<Text>();
            var captionBounds = ScreenBounds(caption.rectTransform, camera);
            Assert.That(menu.Contains(captionBounds.min) && menu.Contains(captionBounds.max), Is.True, caseName);
            foreach (var button in new[] { menuButton, resetButton })
            {
                var pointer = new PointerEventData(EventSystem.current)
                {
                    position = ScreenBounds((RectTransform)button.transform, camera).center
                };
                var hits = new List<RaycastResult>();
                EventSystem.current.RaycastAll(pointer, hits);
                Assert.That(hits, Is.Not.Empty, $"{caseName}: {button.name}");
                Assert.That(hits[0].gameObject.GetComponentInParent<Button>(), Is.SameAs(button), caseName);
            }
        }

        private static Rect ScreenBounds(RectTransform element, Camera camera)
        {
            var corners = new Vector3[4];
            element.GetWorldCorners(corners);
            var min = RectTransformUtility.WorldToScreenPoint(camera, corners[0]);
            var max = RectTransformUtility.WorldToScreenPoint(camera, corners[2]);
            return Rect.MinMaxRect(min.x, min.y, max.x, max.y);
        }

        private static void RecordPanelText(string path, RectTransform panel, Camera camera)
        {
            var rows = panel.GetComponentsInChildren<Text>().Where(text => !string.IsNullOrEmpty(text.text)).ToList();
            if (panel.name == "Camera and Training Tools")
                rows.Add(GameObject.Find("Pause Match").GetComponentInChildren<Text>());
            var inventory = GameObject.Find("Combat Inventory Dock");
            if (inventory != null) rows.AddRange(inventory.GetComponentsInChildren<Text>().Where(text => !string.IsNullOrEmpty(text.text)));
            var lines = rows.Select(text =>
            {
                var position = RectTransformUtility.WorldToScreenPoint(camera, text.rectTransform.position);
                var rect = text.rectTransform.rect;
                var missing = text.text.Where(c => c is >= '\uac00' and <= '\ud7a3' && !text.font.HasCharacter(c)).Distinct();
                return FormattableString.Invariant($"{text.name}\t{text.text.Replace('\n', ' ')}\t{position.x:F0},{position.y:F0}\t{rect.width:F1}x{rect.height:F1}\t{text.preferredWidth:F1}x{text.preferredHeight:F1}\t{text.font.name}\t{new string(missing.ToArray())}");
            });
            File.WriteAllLines(path + ".tsv", new[] { "control\ttext\tpixel\trect\tpreferred\tfont\tmissingHangul" }.Concat(lines));
        }

        private sealed class CanvasState
        {
            private readonly Canvas canvas;
            private readonly CanvasScaler scaler;
            private readonly RenderMode mode;
            private readonly Camera worldCamera;
            private readonly float scaleFactor, distance;
            private readonly bool scalerEnabled;
            private readonly (GameObject Object, int Layer)[] layers;

            internal CanvasState(Canvas canvas)
            {
                this.canvas = canvas;
                scaler = canvas.GetComponent<CanvasScaler>();
                mode = canvas.renderMode;
                worldCamera = canvas.worldCamera;
                scaleFactor = canvas.scaleFactor;
                distance = canvas.planeDistance;
                scalerEnabled = scaler != null && scaler.enabled;
                layers = canvas.GetComponentsInChildren<Transform>(true).Select(child => (child.gameObject, child.gameObject.layer)).ToArray();
            }

            internal void Configure(Camera camera, int layer, Vector2Int size, int uiScale)
            {
                if (scaler != null) scaler.enabled = false;
                canvas.renderMode = RenderMode.ScreenSpaceCamera;
                canvas.worldCamera = camera;
                canvas.planeDistance = 1;
                foreach (var item in layers) item.Object.layer = layer;
                if (scaler == null) return;

                var reference = canvas.name == "RTS HUD" ? new Vector2(1600, 900) : new Vector2(960, 640);
                var minimum = canvas.name switch
                {
                    "RTS HUD" => new Vector2(1280, 720),
                    "Squad Formation" => new Vector2(604, ((RectTransform)canvas.transform.Find("Formation")).rect.height + 16),
                    _ => new Vector2(704, 524)
                };
                float match = scaler.matchWidthOrHeight;
                float adjustment = GameDisplayOptions.CanvasFactor(uiScale, size, reference, match, minimum);
                canvas.scaleFactor = Mathf.Exp(Mathf.Lerp(Mathf.Log(size.x / reference.x), Mathf.Log(size.y / reference.y), match)) * adjustment;
            }

            internal void Restore()
            {
                canvas.renderMode = mode;
                canvas.worldCamera = worldCamera;
                canvas.planeDistance = distance;
                foreach (var item in layers) item.Object.layer = item.Layer;
                if (scaler != null) scaler.enabled = scalerEnabled;
                canvas.scaleFactor = scaleFactor;
            }
        }
    }
}
