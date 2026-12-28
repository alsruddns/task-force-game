using System;
using System.Collections;
using UnityEngine;
using UnityEngine.UI;

namespace TaskForce.Rts
{
    public sealed partial class Map01Probe
    {
        private static bool DisplayOptionsSmokeRequested =>
            Array.IndexOf(Environment.GetCommandLineArgs(), "-tfCore11B") >= 0;

        internal static bool DisplayMenuFits(Vector2 viewport)
        {
            var card = GameObject.Find("Save Menu Card")?.GetComponent<RectTransform>();
            if (card == null) return false;
            Canvas.ForceUpdateCanvases();
            float multiplier = GameDisplayOptions.CanvasFactor(120, viewport, new Vector2(960, 640), .5f, new Vector2(704, 524));
            float scale = multiplier * Mathf.Sqrt(viewport.x / 960 * viewport.y / 640);
            if (card.rect.width * scale > viewport.x || card.rect.height * scale > viewport.y) return false;
            foreach (Transform child in card)
            {
                if (!child.gameObject.activeSelf) continue;
                var bounds = RectTransformUtility.CalculateRelativeRectTransformBounds(card, child);
                if (child is RectTransform viewportRect && child.GetComponent<RectMask2D>() != null)
                {
                    var corners = new Vector3[4];
                    viewportRect.GetWorldCorners(corners);
                    bounds = new Bounds(card.InverseTransformPoint(corners[0]), Vector3.zero);
                    foreach (var corner in corners) bounds.Encapsulate(card.InverseTransformPoint(corner));
                }
                if (bounds.min.x < card.rect.xMin || bounds.max.x > card.rect.xMax ||
                    bounds.min.y < card.rect.yMin || bounds.max.y > card.rect.yMax) return false;
            }
            return true;
        }

        private IEnumerator VerifyDisplayOptionsPlayer()
        {
            yield return null;
            var command = GetComponent<UnitCommand>();
            var profile = new TraitProfile();
            bool solo = Array.IndexOf(Environment.GetCommandLineArgs(), "-tfDisplaySolo") >= 0;
            int count = solo ? 1 : 8;
            string regular = PlayerPrefs.GetString(GameDisplayOptions.PreferenceKey);
            var viewport = new Vector2Int(Screen.width, Screen.height);
            bool opened = Press("Formation Display Options");
            bool fits = opened && DisplayMenuFits(new Vector2(960, 720)) && DisplayMenuFits(new Vector2(1920, 1080)) &&
                DisplayMenuFits(new Vector2(2560, 1440));
            bool options = opened && Press("Display Roster") && !command.Display.Shows(HudDisplay.Roster) &&
                Press("Display CameraHelp") && !command.Display.Shows(HudDisplay.CameraHelp) &&
                Press("Larger UI") && command.Display.Scale == 110 &&
                Press("Game Resolution") && Press("Game Resolution") && Press("Apply Game Display") &&
                command.Display.Resolution == GameResolution.FHD && Press("Game Resolution") &&
                Press("Game Window Mode") && Press("Game Window Mode") && Press("Apply Game Display") &&
                command.Display.Resolution == GameResolution.QHD && command.Display.Window == GameWindow.Borderless;
            bool deployed = options && Press("Back from Display Options") && DeployRosterForProbe(command, profile, count);
            yield return null;
            yield return null;
            bool roster = deployed && command.SquadMembers.Count == count && GameObject.Find("Member cards") == null;
            bool blocked = roster && Press("Pause Match") && Press("Open Display Options") &&
                Time.timeScale == 0 && !command.AcceptsWorldInput && Press("Display Roster");
            bool resumed = blocked && Press("Back from Display Options") && Press("Resume Match");
            yield return null;
            yield return null;
            bool isolated = regular == PlayerPrefs.GetString(GameDisplayOptions.PreferenceKey) &&
                Screen.width == viewport.x && Screen.height == viewport.y;
            bool pass = resumed && FitsRosterViewport("Squad Roster HUD") &&
                GameObject.Find("Select member " + count) != null && isolated;
            pass &= fits;
            Debug.Log($"TFCORE11B: count={count}; layout={fits}; options={options}; modal={blocked}; restoredCards={resumed}; " +
                $"screenUnchanged={isolated}; pass={pass}.");
            Application.Quit(pass ? 0 : 2);
        }
    }
}
