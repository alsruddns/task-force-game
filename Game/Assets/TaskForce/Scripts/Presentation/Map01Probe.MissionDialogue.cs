using System;
using System.Collections;
using UnityEngine;
using UnityEngine.UI;

namespace TaskForce.Rts
{
    public sealed partial class Map01Probe
    {
        private static bool MissionDialogueSmokeRequested =>
            Array.IndexOf(Environment.GetCommandLineArgs(), "-tfCore14A") >= 0;

        internal static bool DeployDialogueFixture(UnitCommand command)
        {
            var profile = new TraitProfile();
            command.ProbeProfile = profile;
            command.GetComponent<FormationPanel>().UseTraitProfile(profile);
            var name = GameObject.Find("Team Name")?.GetComponent<InputField>();
            if (name == null) return false;
            name.text = "Mission subtitle validation";
            return Press("Add Radio Operator (4 max)") && Press("Add Rifleman (3 max)") &&
                Press("Leader 1") && Press("Start combat");
        }

        internal static bool HasCaption(string key) =>
            GameObject.Find("Mission Subtitle")?.GetComponent<Text>()?.text.Contains(UiText.Get(key), StringComparison.Ordinal) == true;

        private IEnumerator VerifyMissionDialoguePlayer()
        {
            yield return null;
            var command = GetComponent<UnitCommand>();
            bool deployed = DeployDialogueFixture(command);
            yield return null;
            yield return null;
            if (!deployed || command.ActiveEncounter == null)
            {
                Debug.LogError("TFCORE14A: formation failed.");
                Application.Quit(2);
                yield break;
            }
            var encounter = command.ActiveEncounter;
            bool weatherFirst = GameObject.Find("Weather Radio Message") != null && !HasCaption("DialogueStart");
            command.Display.Toggle(HudDisplay.Radio);
            yield return null;
            yield return null;
            bool start = HasCaption("DialogueStart");
            encounter.Subtitles.Advance(Time.timeAsDouble + 5, false, true, true);
            var selection = GetComponent<UnitSelection>();
            selection.Clear();
            yield return null;
            selection.SelectSingle(command.SquadMembers[0], false);
            yield return null;
            yield return null;
            bool selected = HasCaption("DialogueRadioSelected");
            encounter.Evacuation.Advance(3000 - encounter.Evacuation.Elapsed);
            yield return null;
            yield return null;
            bool arrival = HasCaption("DialogueRescue");
            bool boarded = FinishReturnRecordFixture(command);
            yield return null;
            yield return null;
            bool result = GameObject.Find("Evacuation Return Subtitle")?.GetComponent<Text>()?.text == UiText.Get("DialoguePartial");
            bool pass = weatherFirst && start && selected && arrival && boarded && result;
            Debug.Log($"TFCORE14A: weatherFirst={weatherFirst}; start={start}; selected={selected}; arrival={arrival}; partial={result}; pass={pass}.");
            Application.Quit(pass ? 0 : 2);
        }
    }
}
