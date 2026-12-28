using System;
using System.Collections;
using UnityEngine;
using UnityEngine.UI;

namespace TaskForce.Rts
{
    public sealed partial class Map01Probe
    {
        private static bool DifficultySmokeRequested =>
            Array.IndexOf(Environment.GetCommandLineArgs(), "-tfCore10A") >= 0;

        private IEnumerator VerifyDifficultyPlayer()
        {
            yield return null;
            var difficulty = Array.IndexOf(Environment.GetCommandLineArgs(), "-tfDifficultyEasy") >= 0
                ? WeatherDifficulty.Easy : WeatherDifficulty.Hard;
            var command = GetComponent<UnitCommand>();
            var profile = new TraitProfile();
            var regular = PlayerPrefs.GetString(TraitProfile.SaveKey);
            command.ProbeProfile = profile;
            var formation = GetComponent<FormationPanel>();
            formation.UseTraitProfile(profile);
            bool locked = !GameObject.Find("Difficulty Hell").GetComponent<Button>().interactable &&
                !GameObject.Find("Difficulty Impossible").GetComponent<Button>().interactable &&
                !command.Deploy(null, profile, WeatherDifficulty.Hell);
            GameObject.Find("Difficulty Hell").GetComponent<Button>().onClick.Invoke();
            var label = GameObject.Find("Difficulty status").GetComponent<Text>();
            locked &= label.text.Contains(UiText.Get("DifficultyNormal"));
            GameObject.Find("Team Name").GetComponent<InputField>().text = "Difficulty probe";
            bool deployed = locked && Press("Difficulty " + difficulty) &&
                label.text.Contains(UiText.Get("Difficulty" + difficulty)) &&
                Press("Add Rifleman (3 max)") && Press("Leader 1") && Press("Start combat");
            yield return null;
            var encounter = command.ActiveEncounter;
            bool linked = deployed && encounter?.Difficulty == difficulty &&
                encounter.Weather.Snapshot.options.difficulty == difficulty;
            bool weather = linked && encounter.Weather.ActiveKind == encounter.Weather.Roll(difficulty,
                new System.Random(encounter.Weather.Snapshot.seed).Next(100));
            bool saved = linked && encounter.CaptureCheckpoint(out var checkpoint) == CheckpointStatus.Ok &&
                checkpoint.difficulty == difficulty;
            bool cleared = saved && ClearDifficultyProbe(encounter);
            var result = encounter?.Settlement;
            bool settled = cleared && result?.match.difficulty == difficulty && result.match.finalWave == 10 &&
                result.multiplierPercent == (difficulty == WeatherDifficulty.Easy ? 80 : 125) &&
                profile.DifficultyUnlocked(WeatherDifficulty.Hell) == (difficulty == WeatherDifficulty.Hard) &&
                profile.MatchHistoryCount == 1 && ReferenceEquals(result, profile.Settle(result.match)) &&
                regular == PlayerPrefs.GetString(TraitProfile.SaveKey);
            yield return null;
            bool hud = GameObject.Find("Survival Settlement Details")?.GetComponent<Text>()?.text
                .Contains(UiText.Get("Difficulty" + difficulty)) == true;
            bool passed = locked && linked && weather && saved && settled && hud;
            Debug.Log($"TFCORE10A: difficulty={difficulty}; weather={encounter?.Weather.Snapshot.currentPlan.kind}; locked={locked}; " +
                $"launch={linked}; saved={saved}; clear={cleared}; settled={settled}; xp={profile.ExactExperience}; HUD={hud}; pass={passed}.");
            Application.Quit(passed ? 0 : 2);
        }

        internal static bool ClearDifficultyProbe(Encounter encounter)
        {
            // Keep the production timing and clear threshold, counting the scheduled waves without making thousands of actors.
            encounter.SurvivalWaves.Advance(3000 - encounter.SurvivalWaves.Snapshot.elapsed, _ => true);
            encounter.Evacuation.Advance(3000 - encounter.Evacuation.Elapsed);
            foreach (var actor in encounter.SquadCombatants)
            {
                var member = actor.InstallationOwner;
                if (encounter.Evacuation.VisibleSite is not Vector3 site || !member.Navigation.Agent.Warp(site) ||
                    encounter.BoardRescue(member) != SkillResult.Applied) return false;
            }
            return encounter.CompletedSurvival?.outcome == EvacuationOutcome.All;
        }
    }
}
