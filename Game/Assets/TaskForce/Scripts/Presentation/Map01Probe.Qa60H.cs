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
        private IEnumerator VerifyQa60H()
        {
            yield return null;
            var command = GetComponent<UnitCommand>();
            var args = Environment.GetCommandLineArgs();
            int index = Array.IndexOf(args, "-tfQa60HGameSmoke");
            if (!Check60H(!TraitProfile.RegularProfileAllowed && command.PlayerSaves == null && !command.QaRolePreview &&
                SystemInfo.graphicsDeviceType == GraphicsDeviceType.Null && index >= 0 && index + 2 < args.Length,
                "isolated batch")) yield break;
            if (!Check60H(Guid.TryParseExact(args[index + 1], "N", out var token) &&
                args[index + 2] is "save" or "continue", "fixture arguments")) yield break;

            bool replay = args[index + 2] == "continue";
            string folder = Path.Combine(Path.GetTempPath(), "TaskForce-QA60H-" + token.ToString("N"));
            if (!Check60H(Directory.Exists(folder) == replay, "fresh or explicitly selected fixture")) yield break;

            command.UseIsolatedSaves(folder);
            var profile = new TraitProfile();
            command.ProbeProfile = profile;
            GetComponent<FormationPanel>().UseTraitProfile(profile);
            yield return null;

            if (replay)
            {
                if (!Check60H(command.PlayerSaves.List(MatchSaveType.Manual, out var slots) == CheckpointStatus.Ok &&
                    slots.Count == 1, "isolated manual save")) yield break;
                if (!Check60H(command.PlayerSaves.Read(MatchSaveType.Manual, slots[0].Id, false, profile,
                    out var saved) == CheckpointStatus.Ok && Press("Match Save Browser"), "read fixture")) yield break;
                if (GameObject.Find("Open Manual Saves")?.GetComponent<Button>()?.interactable == true)
                    Press("Open Manual Saves");
                if (!Check60H(Press("Continue Slot 0") && command.ActiveEncounter is not null, "Continue menu")) yield break;
                var encounter = command.ActiveEncounter;
                encounter.Roaming.Stop();
                var unit = command.SquadMembers.Single();
                var expected = saved.squad.members.Single().inventory.slots[0].items.Select(item => item.id);
                if (!Check60H(encounter.RunId == saved.runId && encounter.Roaming.Created == 0 &&
                    encounter.WorldTime.IsNight && encounter.WorldTime.Snapshot.cycleSeconds == saved.world.cycleSeconds &&
                    unit.Progression.SkillRank(GrowthSkill.Q) == 1 &&
                    unit.Inventory.ItemsAt(0).Select(item => item.InstanceId.ToString("N")).SequenceEqual(expected) &&
                    unit.Inventory.ItemsAt(0).Count == 2 && profile.MatchHistoryCount == 0, "restored clock, SP and item IDs"))
                    yield break;
                Debug.Log("TFQA60H_GAME phase=continue pass=True clock=True growth=True items=True isolated=True");
            }
            else
            {
                if (!Check60H(Press("Open Sandbox Mode") && Press("Enter Sandbox Session") &&
                    command.ActiveEncounter == null, "sandbox entry")) yield break;
                yield return null;
                yield return null;
                var sandbox = command.SandboxMember;
                if (!Check60H(Press("Set Sandbox Recovery Sample") && Press("Place Sandbox treatment") &&
                    Press("Pick Up Sandbox Supply") && Press("Use Sandbox Slot 1") && sandbox.Inventory.IsUsing,
                    "ordinary recovery use")) yield break;
                var treatment = command.SandboxSupplyOptions[0];
                yield return new WaitForSeconds(treatment.UseTime + .05f);
                if (!Check60H(command.SandboxRecovery.Health == 1 + treatment.TreatmentHealing &&
                    sandbox.Inventory.Count("treatment") == 0 && Press("Exit Sandbox Session") &&
                    Press("Close Sandbox Mode"), "ordinary recovery completion")) yield break;
                yield return null;

                if (!Check60H(DeployAutoMedicalProbe(1) && SkipQaSmokeRoaming(command.ActiveEncounter.Roaming),
                    "isolated support roster")) yield break;
                var encounter = command.ActiveEncounter;
                var unit = command.SquadMembers.Single();
                GetComponent<UnitSelection>().SelectSingle(unit, false);
                yield return null;
                yield return null;
                var hud = FindFirstObjectByType<PrototypeHud>();
                if (!Check60H(hud.ToggleSkillInvestment() && Press("Invest Q") &&
                    unit.Progression.SkillRank(GrowthSkill.Q) == 1 && hud.ToggleSkillInvestment(),
                    "skill investment window")) yield break;

                var energy = InventoryCatalog.FindPickup("energy");
                var items = Enumerable.Range(0, 2).Select(_ => new ItemInstance(energy)).ToArray();
                if (!Check60H(unit.Inventory.TryReceiveLoose(items) && unit.Inventory.MoveGeneral(0, 2, 1) &&
                    Press("Inventory Sort") && unit.Inventory.ItemsAt(0).Count == 2, "inventory sort")) yield break;

                if (!Check60H(encounter.WorldTime.TryRestore(WorldTimeState.At(WorldClock.AtHour(18) - .1)) &&
                    !encounter.WorldTime.IsNight, "day clock")) yield break;
                encounter.WorldTime.Advance(.2);
                if (!Check60H(encounter.WorldTime.IsNight && Press("Pause Match") && Press("Open Display Options") &&
                    Press("Larger UI") && command.Display.Scale == 110 && Press("Smaller UI") &&
                    command.Display.Scale == 100 && Press("Back from Display Options"),
                    "night clock and display setting")) yield break;

                var roaming = encounter.Roaming.Snapshot;
                roaming.stopped = false;
                if (!Check60H(encounter.Roaming.TryRestore(roaming) && Press("Create Match Save"),
                    "save menu")) yield break;
                GameObject.Find("Match Slot Name").GetComponent<InputField>().text = "QA60H support fixture";
                bool wrote = Press("Confirm Match Save");
                encounter.Roaming.Stop();
                if (!Check60H(wrote && command.PlayerSaves.List(MatchSaveType.Manual, out var slots) ==
                    CheckpointStatus.Ok && slots.Count == 1 && slots[0].CanResume, "fixture written")) yield break;
                Debug.Log("TFQA60H_GAME phase=save pass=True recovery=True clock=True growth=True items=True settings=True isolated=True");
            }

            Application.Quit(0);
        }

        private IEnumerator CaptureQa62BClock()
        {
            yield return null;
            var command = GetComponent<UnitCommand>();
            var args = Environment.GetCommandLineArgs();
            int option = Array.IndexOf(args, "-tfQa62BClockCapture");
            if (TraitProfile.RegularProfileAllowed || command.PlayerSaves != null || command.QaRolePreview ||
                SystemInfo.graphicsDeviceType != GraphicsDeviceType.Direct3D11 || option + 1 >= args.Length ||
                !Path.IsPathFullyQualified(args[option + 1]) || !Directory.Exists(args[option + 1]))
            {
                Debug.LogError("TFQA62B_CLOCK capture requires isolated D3D11 batch mode and a dedicated directory.");
                Application.Quit(2);
                yield break;
            }

            if (!DeployRosterForProbe(command, new TraitProfile(), 1) ||
                !SkipQaSmokeRoaming(command.ActiveEncounter.Roaming))
            {
                Debug.LogError("TFQA62B_CLOCK could not initialize the quiet Map01 fixture.");
                Application.Quit(2);
                yield break;
            }

            Time.timeScale = 0;
            yield return null;
            var camera = FindFirstObjectByType<RtsCameraController>();
            var hud = FindFirstObjectByType<PrototypeHud>();
            var clock = command.ActiveEncounter.WorldTime;
            var moments = new[] { (12d, "01-day"), (17.5, "02-sunset"), (0d, "03-night"), (5.5, "04-sunrise") };
            foreach (var (hour, name) in moments)
            {
                clock.TryRestore(WorldTimeState.At(WorldClock.AtHour(hour)));
                yield return null;
                string phase = clock.IsNight ? "WorldNight" : "WorldDay";
                var label = GameObject.Find("World Clock")?.GetComponent<Text>();
                var expected = UiText.Get("WorldClockPermanent", UiText.Get(phase), clock.MinuteOfDay / 60, clock.MinuteOfDay % 60);
                if (label?.text != expected || !Capture52E(Path.Combine(args[option + 1], name + ".png"),
                    camera.ViewCamera, hud.GameplayCanvas))
                {
                    Debug.LogError("TFQA62B_CLOCK capture failed at " + name);
                    Application.Quit(2);
                    yield break;
                }
                Debug.Log($"TFQA62B_CLOCK {name} minute={clock.MinuteOfDay} sun={command.DiagnosticSunIntensity:F3} ambient={RenderSettings.ambientSkyColor.r:F3}");
            }
            Application.Quit(0);
        }

        private static bool Check60H(bool passed, string step)
        {
            if (!passed)
            {
                Debug.LogError("TFQA60H_GAME failure: " + step);
                Application.Quit(2);
            }
            return passed;
        }
    }
}
#endif
