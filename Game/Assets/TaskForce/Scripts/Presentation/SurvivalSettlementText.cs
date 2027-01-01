using System;
using System.Globalization;
using System.Text;
using UnityEngine;
using UnityEngine.UI;

namespace TaskForce.Rts
{
    internal static class SurvivalSettlementText
    {
        internal static string Experience(decimal experience) => experience.ToString("0.######",
            CultureInfo.GetCultureInfo(UiText.IsKorean ? "ko-KR" : "en-US"));

        private static string Xp(long units) => Experience(SurvivalRewards.Experience(units));

        internal static string Details(SurvivalMatchRecord match, SurvivalSettlement settlement)
        {
            if (match == null) return "";
            var text = new StringBuilder();
            var date = new DateTime(match.endedUtcTicks, DateTimeKind.Utc).ToLocalTime();
            text.AppendLine(UiText.Get("SettlementMap", UiText.Get("Difficulty" + match.difficulty),
                UiText.MinutesSeconds((int)(match.elapsedMilliseconds / 1000)), match.finalWave));
            text.AppendLine(UiText.Get("SettlementDate", date.ToString("yyyy-MM-dd HH:mm"), match.gameVersion));
            text.AppendLine(UiText.Get("SettlementCounts", match.waveCreated, match.waveDefeated, match.roamingCreated, match.roamingDefeated));
            if (match.completedObjectives is { } completed)
            {
                var objectives = new StringBuilder();
                AppendObjective(SurvivalObjectiveRules.Rescue);
                AppendObjective(SurvivalObjectiveRules.Research);
                if (match.hasObjectiveRegistration || Array.IndexOf(completed, SurvivalObjectiveRules.Facility) >= 0)
                    AppendObjective(SurvivalObjectiveRules.Facility);
                text.AppendLine(UiText.Get("ObjectiveResult", objectives.ToString(), SurvivalObjectiveRules.ExperienceFor(completed)));

                void AppendObjective(string id)
                {
                    string status = Array.IndexOf(completed, id) >= 0 ? "ObjectiveCompleted" :
                        match.hasObjectiveRegistration && match.registeredObjectives is { } registered && Array.IndexOf(registered, id) < 0
                            ? "ObjectiveNotRegistered" : "ObjectiveIncomplete";
                    AppendListItem(objectives, UiText.Get("ObjectiveResultStatus",
                        UiText.Get(SurvivalObjectiveRules.Label(id)), UiText.Get(status)));
                }
            }
            if (settlement == null) return text.Append(UiText.Get("SettlementNotRecorded")).ToString();

            text.AppendLine(UiText.Get("SettlementComponents", Xp(settlement.time), Xp(settlement.boarding + settlement.rescueBoarding),
                Xp(settlement.bonus), settlement.multiplierPercent));
            text.AppendLine(UiText.Get("SettlementAccount", Xp(settlement.earned), Xp(settlement.before), Xp(settlement.after)));
            var unlocks = new StringBuilder();
            if (settlement.newResearchAchievement) AppendListItem(unlocks, UiText.Get("ObjectiveResearchAchievement"));
            if (settlement.nextMapUnlocked) AppendListItem(unlocks, UiText.Get("ObjectiveNextMap"));
            foreach (var difficulty in settlement.newDifficulties) AppendListItem(unlocks, UiText.Get("Difficulty" + difficulty));
            foreach (var id in settlement.newTraits)
                if (CommonTraits.TryParse(id, out var trait) && CommonTraits.Find(trait) is CommonTraitDefinition definition)
                    AppendListItem(unlocks, UiText.Get(definition.LabelKey));
            text.Append(UiText.Get("SettlementUnlocks", unlocks.Length == 0 ? UiText.Get("SettlementNone") : unlocks.ToString()));
            return text.ToString();
        }

        internal static string Member(int id, string role, string label, EvacuationMemberState state, long level,
            string name, bool leader) => UiText.Get("SettlementMember", id,
                MemberName(role, label, name) + (leader ? " ★" : ""), UiText.Get("EvacuationState" + state), level);

        internal static string TemporaryRescue(EvacuationMemberState state) => UiText.Get("SettlementTemporaryRescue",
            UiText.Get("EvacuationState" + state), state == EvacuationMemberState.Extracted
                ? UiText.Get("SettlementRescueBoarding", Xp(SurvivalRewards.RescueBoardingUnits)) : "");

        internal static string MemberName(string role, string label, string name) =>
            string.IsNullOrWhiteSpace(name) ? UiText.Role(role, label) : $"{name} / {UiText.Role(role, label)}";

        private static void AppendListItem(StringBuilder list, string description)
        {
            if (list.Length > 0) list.Append(", ");
            list.Append(description);
        }
    }

    public sealed partial class FormationPanel
    {
        private Image matchHistoryPanel;
        private Text matchHistoryOpenLabel, matchHistoryTitle, matchHistoryText, matchHistoryOlderLabel, matchHistoryNewerLabel, matchHistoryCloseLabel;
        private Button matchHistoryOlder, matchHistoryNewer, matchHistoryStatistics, matchHistoryMemorial;
        private Text matchHistoryStatisticsLabel, matchHistoryMemorialLabel;
        private MatchStatisticsPanel historyStatisticsPanel;
        private int matchHistoryIndex;

        private void OpenMatchHistory()
        {
            matchHistoryIndex = 0;
            ResetMatchComparison();
            matchHistoryPanel.gameObject.SetActive(true);
            matchHistoryPanel.transform.SetAsLastSibling();
            RefreshMatchHistory();
        }

        private void CreateMatchHistory(Transform body, float height)
        {
            var open = ActionButton(body, "Open Match History", 159, height - 38, 128, OpenMatchHistory);
            matchHistoryOpenLabel = open.GetComponentInChildren<Text>();
            matchHistoryPanel = Element<Image>(overlay.transform, "Match History", Vector2.zero, Vector2.zero);
            matchHistoryPanel.rectTransform.anchorMin = Vector2.zero;
            matchHistoryPanel.rectTransform.anchorMax = Vector2.one;
            matchHistoryPanel.color = new Color(.025f, .045f, .055f, .9f);
            var card = Element<Image>(matchHistoryPanel.transform, "Match History Card", new Vector2(564, 500), Vector2.zero);
            card.rectTransform.anchorMin = card.rectTransform.anchorMax = card.rectTransform.pivot = Vector2.one * .5f;
            card.color = new Color(.065f, .10f, .12f, 1);
            var parent = card.transform;
            matchHistoryTitle = Label(parent, "", 17, 14, 530, 34, 20);
            matchHistoryText = Label(parent, "", 17, 54, 530, 352, 15);
            matchHistoryText.alignment = TextAnchor.UpperLeft;
            matchHistoryOlder = ActionButton(parent, "Older Result", 17, 452, 96, () =>
            {
                matchHistoryIndex++;
                comparisonFeedback = null;
                RefreshMatchHistory();
            });
            matchHistoryNewer = ActionButton(parent, "Newer Result", 120, 452, 96, () =>
            {
                matchHistoryIndex--;
                comparisonFeedback = null;
                RefreshMatchHistory();
            });
            matchHistoryOlderLabel = matchHistoryOlder.GetComponentInChildren<Text>();
            matchHistoryNewerLabel = matchHistoryNewer.GetComponentInChildren<Text>();
            matchHistoryCloseLabel = ActionButton(parent, "Close Match History", 441, 452, 106,
                () => matchHistoryPanel.gameObject.SetActive(false)).GetComponentInChildren<Text>();
            historyStatisticsPanel = new MatchStatisticsPanel(overlay.transform, command.Display);
            matchHistoryStatistics = ActionButton(parent, "Open History Statistics", 223, 452, 103,
                () => historyStatisticsPanel.Show(traitProfile.MatchFromNewest(matchHistoryIndex)?.match));
            matchHistoryStatisticsLabel = matchHistoryStatistics.GetComponentInChildren<Text>();
            matchHistoryMemorial = ActionButton(parent, "Open History Memorial", 333, 452, 101,
                () => historyStatisticsPanel.Show(traitProfile.MatchFromNewest(matchHistoryIndex)?.match, memorial: true));
            matchHistoryMemorialLabel = matchHistoryMemorial.GetComponentInChildren<Text>();
            CreateMatchComparison(parent);
            matchHistoryPanel.gameObject.SetActive(false);
        }

        private void RefreshMatchHistory()
        {
            if (matchHistoryPanel == null) return;
            matchHistoryOpenLabel.text = UiText.Get("SettlementHistory");
            if (!matchHistoryPanel.gameObject.activeSelf) return;
            matchHistoryOlderLabel.text = UiText.Get("SettlementOlder");
            matchHistoryNewerLabel.text = UiText.Get("SettlementNewer");
            matchHistoryCloseLabel.text = UiText.Get("PlanClose");
            matchHistoryOlder.interactable = matchHistoryIndex + 1 < traitProfile.MatchHistoryCount;
            matchHistoryNewer.interactable = matchHistoryIndex > 0;
            var entry = traitProfile.MatchFromNewest(matchHistoryIndex);
            RefreshMatchComparison(entry?.match);
            matchHistoryStatisticsLabel.text = UiText.Get("StatisticsShort");
            matchHistoryStatistics.interactable = entry != null;
            matchHistoryMemorial.gameObject.SetActive(command.Display.Shows(HudDisplay.Memorial) &&
                OperationReturnCardText.HasMemorial(entry?.match));
            matchHistoryMemorialLabel.text = UiText.Get("MemorialOpen");
            matchHistoryTitle.text = entry == null ? UiText.Get("SettlementHistory") :
                UiText.Get("SettlementHistoryEntry", matchHistoryIndex + 1, traitProfile.MatchHistoryCount,
                    UiText.Get("EvacuationResult" + entry.match.outcome));
            if (entry == null)
            {
                matchHistoryText.text = UiText.Get("SettlementNoHistory");
                return;
            }

            var text = new StringBuilder(SurvivalSettlementText.Details(entry.match, entry));
            text.AppendLine().AppendLine();
            foreach (var member in entry.match.members)
                text.AppendLine(SurvivalSettlementText.Member(member.id, member.role, member.label, member.state, member.level, member.name, member.leader));
            if (entry.match.RescueMember is { } rescued)
                text.AppendLine(SurvivalSettlementText.TemporaryRescue(rescued.state));
            matchHistoryText.text = text.ToString();
        }
    }
}
