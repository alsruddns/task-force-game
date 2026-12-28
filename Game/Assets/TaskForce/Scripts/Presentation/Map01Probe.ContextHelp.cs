using System;
using System.Collections;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace TaskForce.Rts
{
    public sealed partial class Map01Probe
    {
        private static bool ContextHelpSmokeRequested =>
            Array.IndexOf(Environment.GetCommandLineArgs(), "-tfCore14E") >= 0;

        internal static string HelpCaption() => GameObject.Find("Context Help Text")?.GetComponent<Text>().text;

        internal static bool ContextHelpFits(Canvas canvas, Vector2 view)
        {
            var panel = GameObject.Find("Weather Radio Panel")?.GetComponent<RectTransform>();
            if (panel == null || canvas == null) return false;
            Canvas.ForceUpdateCanvases();
            foreach (Transform child in panel)
            {
                if (!child.gameObject.activeSelf) continue;
                var content = RectTransformUtility.CalculateRelativeRectTransformBounds(panel, child);
                if (content.min.x < panel.rect.xMin - .1f || content.max.x > panel.rect.xMax + .1f ||
                    content.min.y < panel.rect.yMin - .1f || content.max.y > panel.rect.yMax + .1f) return false;
            }
            var root = (RectTransform)canvas.transform;
            var bounds = RectTransformUtility.CalculateRelativeRectTransformBounds(root, panel);
            var topLeft = new Vector2(bounds.min.x - root.rect.xMin, root.rect.yMax - bounds.max.y);
            var scaler = canvas.GetComponent<CanvasScaler>();
            var reference = scaler.referenceResolution;
            float match = scaler.matchWidthOrHeight;
            float native = Mathf.Pow(view.x / reference.x, 1 - match) * Mathf.Pow(view.y / reference.y, match);
            float multiplier = GameDisplayOptions.CanvasFactor(120, view, reference, match, new Vector2(1280, 720));
            var extent = topLeft + new Vector2(bounds.size.x, bounds.size.y);
            return topLeft.x >= -.1f && topLeft.y >= -.1f &&
                extent.x * native * multiplier <= view.x && extent.y * native * multiplier <= view.y;
        }

        private IEnumerator VerifyContextHelpPlayer()
        {
            yield return null;
            var command = GetComponent<UnitCommand>();
            var profile = new TraitProfile();
            var menu = GetComponent<FormationPanel>();
            string regular = PlayerPrefs.GetString(GameDisplayOptions.PreferenceKey);
            int count = Array.IndexOf(Environment.GetCommandLineArgs(), "-tfHelpSolo") >= 0 ? 1 : 8;
            bool settings = Press("Formation Display Options") && Press("Open Context Help Options") &&
                DisplayMenuFits(new Vector2(960, 720)) && Press("Toggle Context Help") &&
                !command.Display.Shows(HudDisplay.ContextHelp) && Press("Toggle Context Help") &&
                Press("Back from Context Help Options") && Press("Back from Display Options");
            bool deployed = settings && DeployRosterForProbe(command, profile, count);
            yield return null;
            yield return null;
            if (!deployed || command.SquadMembers.Count != count)
            {
                Debug.LogError("TFCORE14E: failed formation deployment.");
                Application.Quit(2);
                yield break;
            }

            var selection = GetComponent<UnitSelection>();
            selection.SelectSingle(command.SquadMembers[0], false);
            yield return null;
            bool priority = HelpCaption() == null && command.Display.SeenHelp == HelpTopic.None;
            command.Display.Toggle(HudDisplay.Radio);
            command.Display.Toggle(HudDisplay.ImportantDialogue);
            command.Display.Toggle(HudDisplay.Dialogue);
            bool rebound = command.Display.Shortcuts.Bind(ShortcutAction.WorldCommand, Key.M, out _) == ShortcutBindResult.Applied;
            yield return null;
            yield return null;
            var help = GameObject.Find("Context Help Text");
            bool selected = rebound && HelpCaption()?.Contains("M", StringComparison.Ordinal) == true &&
                command.Display.SeenHelp.HasFlag(HelpTopic.Selection);
            var canvas = help?.GetComponentInParent<Canvas>();
            bool layout = ContextHelpFits(canvas, new Vector2(960, 720)) &&
                ContextHelpFits(canvas, new Vector2(1920, 1080)) && ContextHelpFits(canvas, new Vector2(2560, 1440));
            bool guide = Press("Context Help Encyclopedia") && menu.BlocksWorldInput && Time.timeScale > 0 &&
                TitleAt(0) == "?";
            bool close = guide && Press("Encyclopedia Back") && menu.BlocksWorldInput && !menu.SaveMenuOpen;
            yield return null;
            bool resumed = close && !menu.BlocksWorldInput;
            bool acquired = AcquireEncyclopediaTreatment(command);
            bool link = acquired && menu.OpenContextEncyclopedia(command.TreatmentId) &&
                TitleAt(0) == UiText.Get("ItemTreatment") && Press("Encyclopedia Related 0") &&
                GameObject.Find("Encyclopedia Related 1")?.GetComponent<Button>().interactable == false &&
                Press("Encyclopedia Back") && DetailContains(UiText.Get("EncyclopediaCarried")) &&
                Press("Encyclopedia Back");
            bool isolated = regular == PlayerPrefs.GetString(GameDisplayOptions.PreferenceKey);
            bool passed = priority && selected && layout && guide && resumed && link && isolated;
            Debug.Log($"TFCORE14E: count={count}; settings={settings}; priority={priority}; remap={selected}; layout={layout}; " +
                $"unknownMasked={guide}; resume={resumed}; related={link}; isolated={isolated}; pass={passed}.");
            Application.Quit(passed ? 0 : 2);
        }
    }
}
