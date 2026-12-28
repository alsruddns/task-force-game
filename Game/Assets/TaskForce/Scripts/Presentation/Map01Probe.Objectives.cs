using System;
using System.Collections;
using System.Linq;
using UnityEngine;
using UnityEngine.UI;

namespace TaskForce.Rts
{
    public sealed partial class Map01Probe
    {
        private static bool SideObjectivesSmokeRequested =>
            Array.IndexOf(Environment.GetCommandLineArgs(), "-tfCore11A") >= 0;

        internal static bool ApproachObjective(UnitCommand command, SurvivalObjectives.Site site)
        {
            var member = command.SquadMembers[0];
            if (!member.Navigation.Agent.Warp(site.Point)) return false;
            command.GetComponent<UnitSelection>().SelectSingle(member, false);
            return command.ActiveEncounter.CanInteractWithObjective(member, site);
        }

        private IEnumerator VerifySideObjectivesPlayer()
        {
            yield return null;
            var command = GetComponent<UnitCommand>();
            var profile = new TraitProfile();
            string regular = PlayerPrefs.GetString(TraitProfile.SaveKey);
            bool solo = Array.IndexOf(Environment.GetCommandLineArgs(), "-tfObjectiveSolo") >= 0;
            int count = solo ? 1 : 8;
            bool deployed = DeployRosterForProbe(command, profile, count);
            yield return null;
            yield return null;
            var encounter = command.ActiveEncounter;
            var sites = encounter?.SideObjectives?.Sites;
            if (!deployed || command.SquadMembers.Count != count || sites?.Count != 2)
            {
                Debug.LogError($"TFCORE11A: roster or objective sites unavailable; sites={sites?.Count}.");
                Application.Quit(2);
                yield break;
            }

            bool early = !command.InteractWithObjective(sites[0]) && !command.InteractWithObjective(sites[1]);
            encounter.Evacuation.Advance(sites.Max(site => site.AvailableAt) - encounter.Evacuation.Elapsed);
            bool completed = true;
            for (int index = 0; index < sites.Count; index++)
            {
                var site = sites[index];
                completed &= ApproachObjective(command, site);
                yield return null;
                completed &= Press("Side objective " + (index + 1)) && site.Completed && !command.InteractWithObjective(site);
            }
            bool checkpoint = encounter.CaptureCheckpoint(out var save) == CheckpointStatus.Ok &&
                save.completedObjectives.Length == 2;
            bool effect = Mathf.Approximately(encounter.ResearchPowerMultiplier, 1.10f);
            bool cleared = completed && ClearDifficultyProbe(encounter);
            yield return null;
            var result = encounter.Settlement;
            bool wallet = cleared && result?.mission == 70 * SurvivalRewards.UnitsPerExperience &&
                profile.ExactExperience == 270 + count * 10 && profile.HasResearchAchievement && !profile.NextMapUnlocked &&
                profile.Settle(result.match) == result && profile.MatchHistoryCount == 1 &&
                regular == PlayerPrefs.GetString(TraitProfile.SaveKey);
            string text = GameObject.Find("Survival Settlement Details")?.GetComponent<Text>()?.text;
            bool hud = text?.Contains(UiText.Get("ObjectiveAlphaRescue")) == true && text.Contains(UiText.Get("ObjectiveResearch"));
            bool pass = early && completed && checkpoint && effect && wallet && hud;
            Debug.Log($"TFCORE11A: count={count}; early={early}; completed={completed}; checkpoint={checkpoint}; power={effect}; " +
                $"settled={wallet}; xp={profile.ExactExperience}; resultHUD={hud}; pass={pass}.");
            Application.Quit(pass ? 0 : 2);
        }
    }
}
