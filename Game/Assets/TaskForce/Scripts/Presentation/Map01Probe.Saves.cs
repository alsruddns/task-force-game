using System;
using System.Collections;
using System.IO;
using UnityEngine;
using UnityEngine.UI;

namespace TaskForce.Rts
{
    public sealed partial class Map01Probe
    {
        private static bool SaveSmokeRequested => Array.IndexOf(Environment.GetCommandLineArgs(), "-tfCore08C") >= 0;

        private IEnumerator VerifyPlayerSaves()
        {
            yield return null;
            var args = Environment.GetCommandLineArgs();
            int index = Array.IndexOf(args, "-tfSaveFixture");
            if (index < 0 || index + 1 >= args.Length || !Guid.TryParseExact(args[index + 1], "N", out var token) ||
                TraitProfile.RegularProfileAllowed)
            {
                Application.Quit(2);
                yield break;
            }
            string temp = Path.Combine(Path.GetTempPath(), "TaskForce-PlayerSaves-" + token.ToString("N"));
            string baseline = Path.Combine(temp, "result.json");
            bool replay = Array.IndexOf(args, "-tfCheckpointReplay") >= 0;
            string regular = PlayerPrefs.GetString(TraitProfile.SaveKey);
            var command = GetComponent<UnitCommand>();
            var profile = new TraitProfile();
            command.ProbeProfile = profile;
            GetComponent<FormationPanel>().UseTraitProfile(profile);
            command.UseIsolatedSaves(temp);
            yield return null;

            bool exercised = false;
            if (replay)
            {
                exercised = File.Exists(baseline) && Press("Match Save Browser");
                if (GameObject.Find("Open Manual Saves")?.GetComponent<Button>().interactable == true)
                    exercised &= Press("Open Manual Saves");
                exercised &= Press("Continue Slot 0");
                if (exercised && command.ActiveEncounter != null)
                {
                    var encounter = command.ActiveEncounter;
                    string expected = File.ReadAllText(baseline);
                    string actual = FinishResumeFixture(encounter, EvacuationOutcome.Partial);
                    exercised = expected == actual && profile.HasSettledRun(encounter.RunId) &&
                        ReferenceEquals(profile.Settle(encounter.CompletedSurvival), encounter.Settlement);
                    yield return null;
                    exercised &= command.PlayerSaves.List(MatchSaveType.Recovery, out var remaining) == CheckpointStatus.Ok &&
                        remaining.Count == 0;
                }
                else exercised = false;
            }
            else if (!Directory.Exists(temp) && Press("Use default squad"))
            {
                yield return null;
                var encounter = command.ActiveEncounter;
                if (PrepareResumeFixture(command, layout, boarded: true) &&
                    Press("Pause Match") && Press("Create Match Save"))
                {
                    GameObject.Find("Match Slot Name").GetComponent<InputField>().text = "Map01 resume fixture";
                    exercised = Press("Confirm Match Save") &&
                        command.PlayerSaves.List(MatchSaveType.Manual, out var manual) == CheckpointStatus.Ok &&
                        manual.Count == 1 && manual[0].CanResume && Press("Resume Match");
                    exercised &= command.PlayerSaves.Save(encounter, MatchSaveType.Recovery, "QA recovery") == CheckpointStatus.Ok;
                    string result = exercised ? FinishResumeFixture(encounter, EvacuationOutcome.Partial) : null;
                    exercised &= result != null;
                    if (exercised) File.WriteAllText(baseline, result);
                }
            }

            bool isolated = regular == PlayerPrefs.GetString(TraitProfile.SaveKey);
            bool passed = exercised && isolated && profile.MatchHistoryCount == 1;
            Debug.Log($"TFCORE08C replay={replay} ui={exercised} rewardOnce={profile.MatchHistoryCount == 1} isolated={isolated} pass={passed}");
            Application.Quit(passed ? 0 : 2);
        }
    }
}
