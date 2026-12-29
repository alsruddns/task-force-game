using System;
using System.Globalization;
using System.Text;
using UnityEngine;
using UnityEngine.UI;

namespace TaskForce.Rts
{
    internal enum MatchComparisonStatus { SameRecord, DifferentConditions, DifferentVersion, UnknownVersion, Comparable }

    internal static class MatchComparison
    {
        internal static MatchComparisonStatus Conditions(SurvivalMatchRecord left, SurvivalMatchRecord right)
        {
            if (string.Equals(left.runId, right.runId, StringComparison.OrdinalIgnoreCase))
                return MatchComparisonStatus.SameRecord;
            if (left.map != right.map || left.mode != right.mode || left.difficulty != right.difficulty)
                return MatchComparisonStatus.DifferentConditions;
            if (KnownDifference(left.gameVersion, right.gameVersion) || KnownDifference(left.balanceVersion, right.balanceVersion))
                return MatchComparisonStatus.DifferentVersion;
            if (string.IsNullOrWhiteSpace(left.balanceVersion) || string.IsNullOrWhiteSpace(right.balanceVersion))
                return MatchComparisonStatus.UnknownVersion;
            return MatchComparisonStatus.Comparable;
        }

        private static bool KnownDifference(string left, string right) =>
            !string.IsNullOrWhiteSpace(left) && !string.IsNullOrWhiteSpace(right) && left != right;

        internal static double? AllyHealing(SurvivalMatchRecord entry)
        {
            double? value = MatchStatistics.Read(entry.detailedStatistics)?.team.allyHp;
            return value is double amount && double.IsFinite(amount) && amount >= 0 ? value : null;
        }

        internal static string Column(SurvivalMatchRecord entry, string side)
        {
            var culture = CultureInfo.GetCultureInfo(UiText.IsKorean ? "ko-KR" : "en-US");
            string timestamp = new DateTime(entry.endedUtcTicks, DateTimeKind.Utc).ToLocalTime().ToString("yyyy-MM-dd HH:mm", culture);
            string unknown = UiText.Get("CompareUnknown");
            string map = entry.map == SurvivalMatchRecord.MapId ? UiText.Get("ReturnCardMap01") : entry.map;
            string mode = entry.mode == SurvivalMatchRecord.ModeId ? UiText.Get("CompareSurvivalMode") : entry.mode;
            int members = entry.members.Length;
            var healing = AllyHealing(entry);
            var text = new StringBuilder();
            text.AppendLine(UiText.Get("CompareEntry", side, timestamp));
            text.AppendLine(UiText.Get("CompareConditions", map, mode, UiText.Get("Difficulty" + entry.difficulty)));
            text.AppendLine(UiText.Get("CompareVersion", Version(entry.balanceVersion), Version(entry.gameVersion)));
            text.AppendLine();
            text.AppendLine(UiText.Get("CompareElapsed", UiText.MinutesSeconds((int)(entry.elapsedMilliseconds / 1000))));
            text.AppendLine(UiText.Get("CompareExtracted", entry.Extracted, members,
                (entry.Extracted / (double)members).ToString("0.0%", culture)));
            text.AppendLine();
            text.AppendLine(UiText.Get("CompareHealingTotal", healing?.ToString("N1", culture) ?? unknown));
            text.Append(UiText.Get("CompareHealingPerMember", (healing / members)?.ToString("N1", culture) ?? unknown));
            return text.ToString();

            string Version(string value) => string.IsNullOrWhiteSpace(value) ? unknown : value;
        }
    }

    public sealed partial class FormationPanel
    {
        private Image comparisonOverlay;
        private Button historyCompare, historyCancelCompare, comparisonClose;
        private Text comparisonPicker, comparisonTitle, comparisonConditions, comparisonLeft, comparisonRight;
        private SurvivalMatchRecord comparisonFirst, comparisonSecond;
        private string comparisonFeedback;

        private void CreateMatchComparison(Transform historyCard)
        {
            historyCompare = ActionButton(historyCard, "Compare History Record", 17, 414, 96, SelectComparison);
            historyCancelCompare = ActionButton(historyCard, "Cancel Comparison Selection", 120, 414, 96, () =>
            {
                ResetMatchComparison();
                RefreshMatchHistory();
            });
            comparisonPicker = Label(historyCard, "", 223, 414, 324, 32, 14);
            comparisonPicker.name = "Match Comparison Selection";
            comparisonOverlay = Element<Image>(matchHistoryPanel.transform, "Match Comparison", Vector2.zero, Vector2.zero);
            comparisonOverlay.rectTransform.anchorMin = Vector2.zero;
            comparisonOverlay.rectTransform.anchorMax = Vector2.one;
            comparisonOverlay.color = new Color(.025f, .045f, .055f, .93f);
            var card = Element<Image>(comparisonOverlay.transform, "Match Comparison Card", new Vector2(646, 385), Vector2.zero);
            card.rectTransform.anchorMin = card.rectTransform.anchorMax = card.rectTransform.pivot = Vector2.one * .5f;
            card.color = new Color(.065f, .10f, .12f, 1);
            comparisonTitle = Label(card.transform, "", 20, 14, 606, 35, 20);
            comparisonConditions = Label(card.transform, "", 20, 58, 606, 42, 15);
            comparisonConditions.name = "Match Comparison Conditions";
            comparisonLeft = ColumnLabel("Match Comparison A", 20);
            comparisonRight = ColumnLabel("Match Comparison B", 330);
            comparisonClose = ActionButton(card.transform, "Close Match Comparison", 20, 337, 126, () =>
            {
                comparisonSecond = null;
                comparisonOverlay.gameObject.SetActive(false);
            });
            ResetMatchComparison();

            Text ColumnLabel(string name, float x)
            {
                var column = Label(card.transform, "", x, 112, 296, 215, 15);
                column.name = name;
                column.alignment = TextAnchor.UpperLeft;
                column.supportRichText = false;
                return column;
            }
        }

        private void ResetMatchComparison()
        {
            comparisonFirst = comparisonSecond = null;
            comparisonFeedback = null;
            comparisonOverlay.gameObject.SetActive(false);
        }

        private void SelectComparison()
        {
            var selected = traitProfile.MatchFromNewest(matchHistoryIndex)?.match;
            if (selected == null || traitProfile.MatchHistoryCount < 2) return;
            if (comparisonFirst == null)
            {
                comparisonFirst = selected;
                RefreshMatchHistory();
                return;
            }
            if (MatchComparison.Conditions(comparisonFirst, selected) == MatchComparisonStatus.SameRecord)
            {
                comparisonFeedback = "CompareSameRecord";
                RefreshMatchHistory();
                return;
            }

            comparisonSecond = selected;
            comparisonFeedback = null;
            comparisonOverlay.transform.SetAsLastSibling();
            comparisonOverlay.gameObject.SetActive(true);
            RefreshMatchHistory();
        }

        private void RefreshMatchComparison(SurvivalMatchRecord selected)
        {
            historyCompare.interactable = selected != null && traitProfile.MatchHistoryCount >= 2;
            historyCompare.GetComponentInChildren<Text>().text = UiText.Get(comparisonFirst == null ? "ComparePickFirst" : "ComparePickSecond");
            historyCancelCompare.gameObject.SetActive(comparisonFirst != null);
            historyCancelCompare.GetComponentInChildren<Text>().text = UiText.Get("InventoryCancel");
            comparisonPicker.text = comparisonFirst == null ? "" :
                UiText.Get(comparisonFeedback ?? "CompareSelectOther");
            if (comparisonSecond == null) return;
            comparisonTitle.text = UiText.Get("CompareTitle");
            comparisonConditions.text = UiText.Get("Compare" + MatchComparison.Conditions(comparisonFirst, comparisonSecond));
            comparisonLeft.text = MatchComparison.Column(comparisonFirst, "A");
            comparisonRight.text = MatchComparison.Column(comparisonSecond, "B");
            comparisonClose.GetComponentInChildren<Text>().text = UiText.Get("SaveBack");
        }
    }
}
