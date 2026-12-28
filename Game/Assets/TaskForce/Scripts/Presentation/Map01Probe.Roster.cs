using System;
using System.Collections;
using System.IO;
using System.Linq;
using UnityEngine;
using UnityEngine.UI;

namespace TaskForce.Rts
{
    public sealed partial class Map01Probe
    {
        private static bool RosterSmokeRequested =>
            Array.IndexOf(Environment.GetCommandLineArgs(), "-tfCore10B") >= 0;

        internal static void PurchaseProbeRoles(FormationPanel panel, TraitProfile profile, params string[] roles)
        {
            panel.UseTraitProfile(profile);
            foreach (var role in roles)
                if (GameObject.Find("Unlock " + role) != null) Press("Unlock " + role);
        }

        internal static bool DeployRosterForProbe(UnitCommand command, TraitProfile profile, int count) =>
            PrepareRosterProbe(command, profile, count) && Press("Start combat");

        internal static bool PrepareRosterProbe(UnitCommand command, TraitProfile profile, int count)
        {
            command.ProbeProfile = profile;
            command.GetComponent<FormationPanel>().UseTraitProfile(profile);
            var name = GameObject.Find("Team Name")?.GetComponent<InputField>();
            if (name == null) return false;
            name.text = "Roster validation";
            for (int index = 0; index < count; index++)
            {
                string label = index < 4 ? "Rifleman (3 max)" : index < 6 ? "Medic (2 max)" : "Scout (4 max)";
                if (!Press("Add " + label)) return false;
            }
            if (count == 8 && (!Press("Add Radio Operator (4 max)") ||
                !GameObject.Find("Formation").GetComponentsInChildren<Text>().Any(text => text.text == UiText.Get("MapFull", 32))))
                return false;
            var member = GameObject.Find("Member name " + count)?.GetComponent<InputField>();
            if (member == null) return false;
            member.text = "Vanguard";
            member.onEndEdit.Invoke(member.text);
            return Press("Leader " + count);
        }

        private IEnumerator VerifyRosterPlayer()
        {
            yield return null;
            int count = Array.IndexOf(Environment.GetCommandLineArgs(), "-tfRosterSolo") >= 0 ? 1 : 8;
            var command = GetComponent<UnitCommand>();
            var profile = new TraitProfile();
            var regular = PlayerPrefs.GetString(TraitProfile.SaveKey);
            string directory = Path.Combine(Path.GetTempPath(), "TaskForce-Roster-" + Guid.NewGuid().ToString("N"));
            command.UseIsolatedSaves(directory);
            bool locked = GameObject.Find("Add Engineer (4 max)") == null &&
                GameObject.Find("Unlock engineer")?.GetComponent<Button>().interactable == false;
            bool prepared = PrepareRosterProbe(command, profile, count);
            var args = Environment.GetCommandLineArgs();
            int capture = Array.IndexOf(args, "-tfRosterCapture");
            string prefix = capture >= 0 && capture + 1 < args.Length &&
                SystemInfo.graphicsDeviceType != UnityEngine.Rendering.GraphicsDeviceType.Null ? args[capture + 1] : null;
            bool formationFits = prepared && FitsRosterViewport("Formation");
            if (prefix != null && prepared)
            {
                ScreenCapture.CaptureScreenshot(prefix + "-Formation.png");
                yield return new WaitForSecondsRealtime(.2f);
            }
            bool deployed = prepared && Press("Start combat");
            yield return null;
            yield return null;
            if (prefix != null && deployed)
            {
                ScreenCapture.CaptureScreenshot(prefix + "-HUD.png");
                yield return new WaitForSecondsRealtime(.2f);
            }
            bool hudFits = deployed && FitsRosterViewport("Squad Roster HUD");
            var encounter = command.ActiveEncounter;
            bool roster = deployed && command.SquadMembers.Count == count &&
                command.SquadMembers.Select(unit => unit.UnitId).Distinct().Count() == count &&
                command.SquadMembers.All(unit => unit.Navigation.IsReady) &&
                command.SquadMembers[count - 1].IsLeader && command.SquadMembers[count - 1].name == "Vanguard";
            var selection = GetComponent<UnitSelection>();
            bool clicked = roster && Press("Select member " + count) && selection.Selected.Count == 1 &&
                selection.Selected[0] == command.SquadMembers[count - 1] && Press("Select squad") &&
                selection.Selected.Count == count;
            if (clicked) selection.SetGroup(0);
            bool saved = clicked && Press("Pause Match") && Press("Create Match Save") && Press("Confirm Match Save") &&
                command.PlayerSaves.List(MatchSaveType.Manual, out var slots) == CheckpointStatus.Ok && slots.Count == 1 &&
                command.PlayerSaves.Read(MatchSaveType.Manual, slots[0].Id, false, profile, out var state) == CheckpointStatus.Ok &&
                state.squad.members.Length == count && state.squad.members[count - 1].name == "Vanguard" &&
                state.squad.groups.Single().members.Length == count;
            bool cleared = saved && Press("Resume Match") && ClearDifficultyProbe(encounter) &&
                encounter.Settlement.match.members.Length == count &&
                encounter.Settlement.match.members[count - 1].name == "Vanguard" &&
                encounter.Settlement.match.members[count - 1].unitId == command.SquadMembers[count - 1].UnitId &&
                profile.ExactExperience == 200 + 10 * count;
            yield return null;
            bool pass = locked && roster && clicked && saved && cleared && formationFits && hudFits &&
                regular == PlayerPrefs.GetString(TraitProfile.SaveKey);
            Debug.Log($"TFCORE10B: count={count}; locked={locked}; deployed={roster}; selected={clicked}; " +
                $"saved={saved}; clear={cleared}; XP={profile.ExactExperience}; viewport={Screen.width}x{Screen.height}; " +
                $"formationFits={formationFits}; hudFits={hudFits}; pass={pass}.");
            if (Directory.Exists(directory))
            {
                foreach (var folder in Directory.GetDirectories(directory))
                {
                    foreach (var file in Directory.GetFiles(folder)) File.Delete(file);
                    Directory.Delete(folder);
                }
                Directory.Delete(directory);
            }
            Application.Quit(pass ? 0 : 2);
        }

        private static bool FitsRosterViewport(string name)
        {
            Canvas.ForceUpdateCanvases();
            if (GameObject.Find(name)?.transform is not RectTransform rect) return false;
            var corners = new Vector3[4];
            rect.GetWorldCorners(corners);
            return corners.All(point =>
            {
                var pixel = RectTransformUtility.WorldToScreenPoint(null, point);
                return pixel.x >= -1 && pixel.x <= Screen.width + 1 && pixel.y >= -1 && pixel.y <= Screen.height + 1;
            });
        }
    }
}
