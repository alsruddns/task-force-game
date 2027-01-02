using System;
using System.Text;
using UnityEngine;
using UnityEngine.UI;

namespace TaskForce.Rts
{
    public sealed partial class PrototypeHud
    {
        private const float EvacuationPanelHeight = 88;
        private RectTransform evacuationPanel, evacuationResultPanel;
        private Text evacuationTime, evacuationRoster, evacuationResultTitle, evacuationResultRoster, evacuationLocate;
        private Text settlementDetails, returnToFormationLabel, resultStatsLabel, returnDialogueLabel, retryMatchLabel;
        private Button retryMatch;
        private MatchStatisticsPanel resultStats;
        private Button evacuationLocateButton;
        private (EvacuationPhase Phase, int Seconds, int Boarded, int Waiting, int Approaching, bool Korean, string Site)? shownEvacuation;
        private (int Seconds, bool Korean)? shownTemporaryRescueWait;
        private EvacuationResult shownEvacuationResult;
        private bool resultKorean;

        private void CreateEvacuationPanel(Transform canvas)
        {
            evacuationPanel = CreatePanel("Map01 Evacuation", objectivePanel, Vector2.zero,
                new Vector2(0, MinimapTop), new Vector2(336, EvacuationPanelHeight));
            evacuationPanel.pivot = new Vector2(0, 1);
            evacuationPanel.GetComponent<Image>().raycastTarget = false;
            evacuationTime = CreateLabel("Evacuation Timing", evacuationPanel, 10, 4, 316);
            PositionTop(evacuationTime.rectTransform, 10, 4, 316, 41);
            evacuationRoster = CreateLabel("Evacuation Boarding Roster", evacuationPanel, 10, 45, 212);
            PositionTop(evacuationRoster.rectTransform, 10, 45, 212, 37);
            evacuationRoster.fontSize = 13;
            evacuationLocateButton = CreateHudButton(evacuationPanel, "Locate Rescue Site", 42, out evacuationLocate, 227, 99);
            evacuationLocateButton.onClick.AddListener(() =>
            {
                if (command.ActiveEncounter?.Evacuation?.VisibleSite is Vector3 site)
                    cameraController.FocusMapPoint(site);
            });
            evacuationPanel.gameObject.SetActive(false);

            evacuationResultPanel = CreatePanel("Map01 Evacuation Result", canvas, new Vector2(.5f, .5f),
                Vector2.zero, new Vector2(568, 421));
            evacuationResultTitle = CreateLabel("Evacuation Result Title", evacuationResultPanel, 16, 12, 536);
            evacuationResultTitle.fontSize = 18;
            returnDialogueLabel = CreateLabel("Evacuation Return Subtitle", evacuationResultPanel, 16, 31, 536);
            returnDialogueLabel.fontSize = 13;
            returnDialogueLabel.raycastTarget = false;
            settlementDetails = CreateLabel("Survival Settlement Details", evacuationResultPanel, 16, 50, 536);
            PositionTop(settlementDetails.rectTransform, 16, 50, 536, 140);
            evacuationResultRoster = CreateLabel("Evacuation Result Roster", evacuationResultPanel, 16, 194, 536);
            PositionTop(evacuationResultRoster.rectTransform, 16, 194, 536, 180);
            var returnToFormation = CreateHudButton(evacuationResultPanel, "Return to Formation", 380,
                out returnToFormationLabel, 16, 190);
            returnToFormation.onClick.AddListener(() =>
            {
                Time.timeScale = 1;
                var scene = UnityEngine.SceneManagement.SceneManager.GetActiveScene();
                UnityEngine.SceneManagement.SceneManager.LoadScene(scene.name);
            });
            if (command.HasMapSettlement)
            {
                resultStats = new MatchStatisticsPanel(canvas, command.Display);
                var details = CreateHudButton(evacuationResultPanel, "Open Result Statistics", 380, out resultStatsLabel, 216, 160);
                details.onClick.AddListener(() => resultStats.Show(command.ActiveEncounter?.CompletedSurvival));
                retryMatch = CreateHudButton(evacuationResultPanel, "Retry Match", 380, out retryMatchLabel, 386, 166);
                retryMatch.onClick.AddListener(() => command.GetComponent<FormationPanel>()?.PrepareRetry());
            }
            evacuationResultPanel.gameObject.SetActive(false);
        }

        private void ShowRescueApproachFailure() => ShowStatus("EvacuationNoRoute");

        private void ShowRescueOrderResult(SkillResult result)
        {
            if (result == SkillResult.Blocked)
                ShowStatus(command.ActiveEncounter?.Evacuation?.Phase == EvacuationPhase.Incoming
                    ? "EvacuationNotArrived" : "EvacuationSelectMember");
        }

        private void RefreshEvacuation()
        {
            if (evacuationPanel == null) return;
            var encounter = command.ActiveEncounter;
            var evacuation = encounter?.Evacuation;
            bool inProgress = evacuation != null && evacuation.Result == null;
            bool showBoarding = inProgress && (!command.HasMapSettlement || evacuation.CanBoard);
            if (evacuationPanel.gameObject.activeSelf != showBoarding)
            {
                evacuationPanel.gameObject.SetActive(showBoarding);
                RefreshRadioLayout();
            }

            var result = evacuation?.Result;
            if (evacuationResultPanel.gameObject.activeSelf != (result != null))
            {
                evacuationResultPanel.gameObject.SetActive(result != null);
                if (result != null) evacuationResultPanel.SetAsLastSibling();
            }
            if (result != null)
            {
                string returnLine = MissionDialogue.ResultLine(encounter.CompletedSurvival);
                returnDialogueLabel.gameObject.SetActive(returnLine != null && command.Display.Shows(HudDisplay.ImportantDialogue));
                bool korean = UiText.IsKorean;
                if (ReferenceEquals(shownEvacuationResult, result) && resultKorean == korean) return;
                shownEvacuationResult = result;
                resultKorean = korean;
                evacuationResultTitle.text = SurvivalSettlementText.Outcome(result.Outcome, result.TemporaryRescue?.State);
                returnDialogueLabel.text = returnLine == null ? "" : UiText.Get(returnLine);
                returnDialogueLabel.font = UiText.DisplayFont;
                settlementDetails.text = SurvivalSettlementText.Details(encounter.CompletedSurvival, encounter.Settlement);
                returnToFormationLabel.text = UiText.Get("SettlementReturn");
                if (resultStatsLabel != null) resultStatsLabel.text = UiText.Get("StatisticsOpen");
                if (retryMatch != null)
                {
                    retryMatch.gameObject.SetActive(encounter.IsProductionSurvival);
                    retryMatchLabel.text = UiText.Get("SettlementRetry");
                }
                var rows = new StringBuilder();
                foreach (var member in result.Members)
                    rows.AppendLine(SurvivalSettlementText.Member(member.MemberId, member.RoleId, member.RoleLabel, member.State, member.Level, member.Name, member.Leader));
                if (result.TemporaryRescue is { } rescued)
                    rows.AppendLine(SurvivalSettlementText.TemporaryRescue(rescued.State));
                evacuationResultRoster.text = rows.ToString().TrimEnd();
                return;
            }
            if (!showBoarding) return;
            if (command.HasMapSettlement)
            {
                bool waitingForRescue = encounter.WaitingOnlyForTemporaryRescue;
                evacuationRoster.gameObject.SetActive(waitingForRescue);
                if (waitingForRescue)
                {
                    var wait = (Seconds: (int)Math.Ceiling(evacuation.TimeUntilClose), Korean: UiText.IsKorean);
                    if (shownTemporaryRescueWait != wait)
                    {
                        shownTemporaryRescueWait = wait;
                        evacuationRoster.text = UiText.Format("EvacuationWaitingForRescue", wait.Korean,
                            UiText.MinutesSeconds(wait.Seconds));
                    }
                }
                evacuationLocateButton.gameObject.SetActive(evacuation.VisibleSite.HasValue);
                evacuationLocate.text = UiText.Get("EvacuationLocate");
                evacuationTime.text = UiText.Get("EvacuationBoardPrompt");
                return;
            }

            int seconds = (int)Math.Ceiling(evacuation.SecondsLeft);
            int extracted = 0;
            int approaching = 0;
            int waiting = 0;
            foreach (var actor in encounter.SquadCombatants)
            {
                var unit = actor.InstallationOwner;
                if (unit.HasExtracted) extracted++;
                else if (actor.CurrentHealth > 0)
                {
                    if (unit.SkillOrders?.IsApproachingRescue == true) approaching++;
                    else waiting++;
                }
            }
            var stamp = (evacuation.Phase, seconds, extracted, waiting, approaching, UiText.IsKorean, evacuation.VisibleSiteId);
            if (shownEvacuation == stamp) return;
            shownEvacuation = stamp;
            evacuationLocateButton.gameObject.SetActive(evacuation.VisibleSite.HasValue);
            evacuationLocate.text = UiText.Get("EvacuationLocate");
            string timer = UiText.MinutesSeconds(seconds);
            evacuationTime.text = evacuation.Phase == EvacuationPhase.Hidden
                ? UiText.Get("EvacuationHidden", timer)
                : evacuation.VisibleSite is Vector3 site
                    ? UiText.Get(evacuation.CanBoard ? "EvacuationBoarding" : "EvacuationIncoming",
                        evacuation.VisibleSiteId, Mathf.RoundToInt(site.x), Mathf.RoundToInt(site.z), timer)
                    : UiText.Get("EvacuationNoSite", timer);

            var boarded = new StringBuilder();
            foreach (var actor in encounter.SquadCombatants)
            {
                var unit = actor.InstallationOwner;
                if (!unit.HasExtracted) continue;
                if (boarded.Length > 0) boarded.Append(", ");
                boarded.Append('#').Append(unit.DeploymentMember?.Id);
            }
            string boardedText = boarded.Length == 0 ? UiText.Get("EvacuationBoardedCount", extracted)
                : UiText.Get("EvacuationBoardedWithIds", extracted, boarded);
            evacuationRoster.text = boardedText + "\n" + UiText.Get("EvacuationLivingUnboarded", waiting, approaching);
        }
    }
}
