#if TF_INTERNAL_QA
using System.Collections;
using System.Linq;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.Rendering;
using UnityEngine.UI;

namespace TaskForce.Rts
{
    public sealed partial class Map01Probe
    {
        private IEnumerator VerifyQa53F()
        {
            yield return null;
            var command = GetComponent<UnitCommand>();
            if (!Check53F(SystemInfo.graphicsDeviceType == GraphicsDeviceType.Null &&
                !TraitProfile.RegularProfileAllowed && command.PlayerSaves == null && !command.QaRolePreview,
                "isolated player")) yield break;

            if (!Check53F(DeployRosterForProbe(command, new TraitProfile(), 8) &&
                SkipQaSmokeRoaming(command.ActiveEncounter.Roaming), "deploy roster")) yield break;

            var encounter = command.ActiveEncounter;
            var selection = command.GetComponent<UnitSelection>();
            var input = command.GetComponent<RtsInputController>();
            var camera = input.CameraController;
            var hud = FindFirstObjectByType<PrototypeHud>();
            var lead = command.SquadMembers[0];
            selection.SelectSingle(lead, false);
            yield return null;
            yield return null;
            EventSystem.current.SetSelectedGameObject(null);

            var map = GameObject.Find("Map01 Minimap")?.GetComponent<RectTransform>();
            if (!Check53F(map != null, "map visible")) yield break;
            Vector2 world = MapRoute.Flat(CampfirePad);
            var bounds = command.MinimapLayout.Bounds;
            Vector2 ClickPoint() => RectTransformUtility.WorldToScreenPoint(null,
                map.TransformPoint(map.rect.min + Vector2.Scale(map.rect.size, PrototypeHud.MapCoordinates(bounds, world))));

            if (!Check53F(hud.HandleMinimapClick(ClickPoint(), null, PointerEventData.InputButton.Left, focused: true) &&
                Vector2.Distance(camera.Focus, world) < .5f &&
                command.SquadMembers.All(member => !member.Navigation.HasDestination), "map left pans only")) yield break;
            yield return null;
            var pose = camera.CaptureMatchPose();
            if (!Check53F(hud.HandleMinimapClick(ClickPoint(), null, PointerEventData.InputButton.Right, focused: true) &&
                lead.Navigation.HasDestination && command.SquadMembers.Skip(1).All(member => !member.Navigation.HasDestination) &&
                camera.CaptureMatchPose().Equals(pose), "map right moves selected member only")) yield break;

            if (!Check53F(Press("Open Map Notes") && Press("Pick Map Note Point"), "open note picker")) yield break;
            yield return null;
            if (!Check53F(hud.HandleMinimapClick(ClickPoint(), null, PointerEventData.InputButton.Left, focused: true) &&
                camera.CaptureMatchPose().Equals(pose), "pick note without camera pan")) yield break;
            GameObject.Find("Map Note Name").GetComponent<InputField>().text = "QA53F note";
            if (!Check53F(Press("Cycle Map Note Color") && Press("Cycle Map Note Icon") &&
                Press("Save Map Note") && input.HandleEscape(), "save and close note")) yield break;
            yield return null;
            var notes = encounter.MapNotes.Entries;
            if (!Check53F(notes.Count == 1 && notes[0].name == "QA53F note" &&
                Vector2.Distance(notes[0].point, world) < .5f && notes[0].color == MapNoteColor.Cyan &&
                notes[0].icon == MapNoteIcon.Exclamation && GameObject.Find("Minimap note 1") != null,
                "note data and visible marker")) yield break;

            encounter.Evacuation.Advance(2700);
            var weather = encounter.Weather.Snapshot;
            weather.elapsed = 590;
            weather.currentPlan.kind = WeatherKind.Clear;
            weather.currentPlan.level = 0;
            weather.currentPlan.regionId = null;
            weather.nextPlan.kind = WeatherKind.Earthquake;
            weather.nextPlan.level = 4;
            weather.nextPlan.regionId = "port";
            if (!Check53F(encounter.RestoreWeather(weather), "prepare weather warning")) yield break;
            yield return null;
            if (!Check53F(Press("Pause Match") && Press("Open Display Options"), "open map filters")) yield break;
            string[] filters = { "Display MapSquad", "Display MapNotes", "Display MapObjectives", "Display MapWeather" };
            if (!Check53F(filters.All(Press), "turn map filters off")) yield break;
            yield return null;
            if (!Check53F(GameObject.Find("Minimap friendly 1") == null && GameObject.Find("Minimap note 1") == null &&
                GameObject.Find("Rescue ship marker") == null && GameObject.Find("Regional Weather Extent") == null &&
                GameObject.Find("Map01 Evacuation") != null && GameObject.Find("Regional Weather Alert") != null &&
                notes.Count == 1, "filters preserve note and urgent HUD")) yield break;

            if (!Check53F(filters.All(Press) && Press("Back from Display Options") && Press("Resume Match"),
                "restore filters and resume")) yield break;
            yield return null;
            if (!Check53F(GameObject.Find("Minimap note 1") != null && GameObject.Find("Minimap friendly 1") != null &&
                GameObject.Find("Rescue ship marker") != null && GameObject.Find("Regional Weather Extent") != null &&
                command.PlayerSaves == null, "restore four markers in isolated profile")) yield break;
            Debug.Log("TFQA53F_UI pass=True members=8 left=camera right=selected notes=create filters=4 urgentHud=visible");
            Application.Quit(0);
        }

        private static bool Check53F(bool passed, string step)
        {
            if (!passed)
            {
                Debug.LogError("TFQA53F_UI failure: " + step);
                Application.Quit(2);
            }

            return passed;
        }
    }
}
#endif
