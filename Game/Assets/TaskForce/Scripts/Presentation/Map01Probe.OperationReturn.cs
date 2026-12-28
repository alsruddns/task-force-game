using System;
using System.Collections;
using UnityEngine;
using UnityEngine.UI;

namespace TaskForce.Rts
{
    public sealed partial class Map01Probe
    {
        private static (string Profile, string Card, string PreviousAccount, int Count)? operationReturnHistory;

        private static bool OperationReturnSmokeRequested =>
            Array.IndexOf(Environment.GetCommandLineArgs(), "-tfCore13D") >= 0;

        internal static bool FinishReturnRecordFixture(UnitCommand command)
        {
            var encounter = command.ActiveEncounter;
            if (encounter?.Evacuation == null || command.SquadMembers.Count == 0) return false;
            var first = command.SquadMembers[0];
            encounter.Evacuation.Advance(3000 - encounter.Evacuation.Elapsed);
            if (encounter.Evacuation.VisibleSite is not Vector3 point ||
                !first.Navigation.Agent.Warp(point) || encounter.BoardRescue(first) != SkillResult.Applied) return false;
            encounter.Evacuation.Advance(3300 - encounter.Evacuation.Elapsed);
            return true;
        }

        internal static string ReturnRecordBody => GameObject.Find("Statistics Text")?.GetComponent<Text>()?.text ?? "";

        private IEnumerator VerifyOperationReturnPlayer()
        {
            yield return null;
            int count = Array.IndexOf(Environment.GetCommandLineArgs(), "-tfReturnSolo") >= 0 ? 1 : 8;
            var command = GetComponent<UnitCommand>();
            var profile = new TraitProfile();
            var currentProfile = PlayerPrefs.GetString(TraitProfile.SaveKey);
            bool deployed = DeployRosterForProbe(command, profile, count);
            yield return null;
            bool finished = deployed && FinishReturnRecordFixture(command);
            yield return null;
            yield return null;
            var entry = command.ActiveEncounter?.Settlement;
            var outcome = count == 1 ? EvacuationOutcome.All : EvacuationOutcome.Partial;
            bool settled = finished && entry != null && entry.match.members.Length == count &&
                entry.match.outcome == outcome && profile.MatchHistoryCount == 1;
            bool card = settled && Press("Open Result Statistics") && Press("Statistics Next") &&
                Press("Toggle Operation Return Card") && ReturnRecordBody.Contains(entry.match.members[0].unitId) &&
                ReturnRecordBody.Contains(UiText.Get(MissionDialogue.ResultLine(entry.match) ?? OperationReturnCardText.NoteKey(outcome, EvacuationMemberState.Extracted)));
            string expectedCard = ReturnRecordBody;
            bool details = card && Press("Toggle Operation Return Card") &&
                ReturnRecordBody.Contains(UiText.Get("StatisticsRecovery"));
            Debug.Log($"TFCORE13D: members={count}; settled={settled}; card={card}; details={details}.");
            if (details && Press("Statistics Close"))
            {
                operationReturnHistory = (profile.Encode(), expectedCard, currentProfile, count);
                if (Press("Return to Formation")) yield break;
                operationReturnHistory = null;
            }
            Application.Quit(2);
        }

        private IEnumerator VerifyOperationReturnHistory()
        {
            yield return null;
            var review = operationReturnHistory.Value;
            operationReturnHistory = null;
            var restored = TraitProfile.Decode(review.Profile);
            GetComponent<FormationPanel>().UseTraitProfile(restored);
            bool history = Press("Open Match History") && Press("Open History Statistics") &&
                Press("Statistics Next") && Press("Toggle Operation Return Card") && ReturnRecordBody == review.Card;
            bool pass = history && restored.MatchHistoryCount == 1 && restored.Encode() == review.Profile &&
                PlayerPrefs.GetString(TraitProfile.SaveKey) == review.PreviousAccount;
            Debug.Log($"TFCORE13D: members={review.Count}; history={history}; pass={pass}.");
            Application.Quit(pass ? 0 : 2);
        }
    }
}
