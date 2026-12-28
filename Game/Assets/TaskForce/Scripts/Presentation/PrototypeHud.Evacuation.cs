using System;
using System.Text;
using UnityEngine;
using UnityEngine.UI;

namespace TaskForce.Rts
{
    public sealed partial class PrototypeHud
    {
        private const float EvacuationPanelHeight = 73;
        private RectTransform evacuationPanel, evacuationResultPanel;
        private Text evacuationTime, evacuationRoster, evacuationResultTitle, evacuationResultRoster, evacuationLocate;
        private Button evacuationLocateButton;
        private (EvacuationPhase Phase, int Seconds, int Boarded, bool Korean, string Site)? shownEvacuation;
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
            evacuationLocateButton = CreateHudButton(evacuationPanel, "Locate Rescue Site", 42, out evacuationLocate, 227, 99);
            evacuationLocateButton.onClick.AddListener(() =>
            {
                if (command.ActiveEncounter?.Evacuation?.VisibleSite is Vector3 site)
                    cameraController.FocusMapPoint(site);
            });
            evacuationPanel.gameObject.SetActive(false);

            evacuationResultPanel = CreatePanel("Map01 Evacuation Result", canvas, new Vector2(.5f, .5f),
                Vector2.zero, new Vector2(380, 235));
            evacuationResultTitle = CreateLabel("Evacuation Result Title", evacuationResultPanel, 14, 10, 352);
            evacuationResultTitle.fontSize = 18;
            evacuationResultRoster = CreateLabel("Evacuation Result Roster", evacuationResultPanel, 14, 43, 352);
            PositionTop(evacuationResultRoster.rectTransform, 14, 43, 352, 185);
            evacuationResultPanel.gameObject.SetActive(false);
        }

        private void RefreshEvacuation()
        {
            if (evacuationPanel == null) return;
            var encounter = command.ActiveEncounter;
            var evacuation = encounter?.Evacuation;
            bool inProgress = evacuation != null && evacuation.Result == null;
            if (evacuationPanel.gameObject.activeSelf != inProgress)
            {
                evacuationPanel.gameObject.SetActive(inProgress);
                RefreshRadioLayout();
            }

            var result = evacuation?.Result;
            evacuationResultPanel.gameObject.SetActive(result != null);
            if (result != null)
            {
                bool korean = UiText.IsKorean;
                if (ReferenceEquals(shownEvacuationResult, result) && resultKorean == korean) return;
                shownEvacuationResult = result;
                resultKorean = korean;
                evacuationResultTitle.text = UiText.Get("EvacuationResult" + result.Outcome);
                var rows = new StringBuilder();
                foreach (var member in result.Members)
                {
                    rows.AppendLine(UiText.Get("EvacuationMemberLine", member.MemberId,
                        UiText.Role(member.RoleId, member.RoleLabel), UiText.Get("EvacuationState" + member.State)));
                }
                evacuationResultRoster.text = rows.ToString().TrimEnd();
                return;
            }
            if (!inProgress) return;

            int seconds = (int)Math.Ceiling(evacuation.SecondsLeft);
            int extracted = 0;
            foreach (var actor in encounter.SquadCombatants)
                if (actor.GetComponent<SquadUnit>().HasExtracted) extracted++;
            var stamp = (evacuation.Phase, seconds, extracted, UiText.IsKorean, evacuation.VisibleSiteId);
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
                var unit = actor.GetComponent<SquadUnit>();
                if (!unit.HasExtracted) continue;
                if (boarded.Length > 0) boarded.Append(", ");
                boarded.Append('#').Append(unit.DeploymentMember?.Id);
            }
            evacuationRoster.text = boarded.Length == 0 ? UiText.Get("EvacuationNoneBoarded")
                : UiText.Get("EvacuationAlreadyBoarded", boarded);
        }
    }
}
