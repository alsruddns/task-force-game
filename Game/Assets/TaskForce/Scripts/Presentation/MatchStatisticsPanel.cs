using System;
using System.Globalization;
using System.Text;
using UnityEngine;
using UnityEngine.UI;

namespace TaskForce.Rts
{
    internal sealed class MatchStatisticsPanel
    {
        private readonly RectTransform overlay;
        private readonly Text title, body;
        private readonly Button previous, next, close, returnCard, details;
        private readonly ScrollRect scroll;
        private readonly GameDisplayOptions display;
        private SurvivalMatchRecord match;
        private MatchStatisticsSnapshot snapshot;
        private int index;
        private bool showingReturnCard, showingDetails, showingMemorial;
        private MatchMemberRecord[] members;

        internal MatchStatisticsPanel(Transform parent, GameDisplayOptions display)
        {
            this.display = display;
            overlay = Rect(parent, "Match Statistics", Vector2.zero, Vector2.zero);
            overlay.anchorMin = Vector2.zero;
            overlay.anchorMax = Vector2.one;
            overlay.gameObject.AddComponent<Image>().color = new Color(.025f, .045f, .055f, .9f);

            var card = Rect(overlay, "Statistics Card", new Vector2(690, 485), Vector2.zero);
            card.anchorMin = card.anchorMax = card.pivot = Vector2.one * .5f;
            card.gameObject.AddComponent<Image>().color = new Color(.065f, .10f, .12f, 1);
            title = Label(card, "Statistics Heading", new Vector2(645, 34), new Vector2(18, -10), 20);
            title.resizeTextForBestFit = true;
            title.resizeTextMinSize = 14;
            title.resizeTextMaxSize = title.fontSize;
            title.verticalOverflow = VerticalWrapMode.Truncate;
            var viewport = Rect(card, "Statistics Scroll", new Vector2(654, 381), new Vector2(18, -47));
            viewport.gameObject.AddComponent<Image>().color = new Color(.06f, .09f, .11f, 1);
            viewport.gameObject.AddComponent<RectMask2D>();
            body = Label(viewport, "Statistics Text", new Vector2(644, 381), new Vector2(4, 0), 15);
            scroll = viewport.gameObject.AddComponent<ScrollRect>();
            scroll.viewport = viewport;
            scroll.content = body.rectTransform;
            scroll.horizontal = false;
            scroll.scrollSensitivity = 36;
            scroll.movementType = ScrollRect.MovementType.Clamped;
            previous = Action(card, "Statistics Previous", new Vector2(18, -440), () => { index--; Refresh(); });
            next = Action(card, "Statistics Next", new Vector2(158, -440), () => { index++; Refresh(); });
            returnCard = Action(card, "Toggle Operation Return Card", new Vector2(298, -440), () =>
            {
                showingReturnCard = !showingReturnCard;
                Refresh();
            });
            details = Action(card, "Toggle Statistics Details", new Vector2(432, -440), () =>
            {
                showingDetails = !showingDetails;
                Refresh();
            }, width: 95);
            close = Action(card, "Statistics Close", new Vector2(535, -440), () => overlay.gameObject.SetActive(false));
            overlay.gameObject.SetActive(false);
        }

        internal void Show(SurvivalMatchRecord entry, bool memorial = false)
        {
            if (memorial && (!display.Shows(HudDisplay.Memorial) || !OperationReturnCardText.HasMemorial(entry))) return;
            showingMemorial = memorial;
            match = entry;
            members = memorial ? OperationReturnCardText.MemorialMembers(entry) : entry?.members;
            snapshot = MatchStatistics.Read(entry?.detailedStatistics);
            index = memorial ? 0 : -1;
            showingDetails = false;
            showingReturnCard = false;
            overlay.SetAsLastSibling();
            overlay.gameObject.SetActive(true);
            Refresh();
        }

        private void Refresh()
        {
            bool member = members != null && index >= 0 && index < members.Length;
            var identity = member ? members[index] : default;
            var row = member ? Array.Find(snapshot?.members ?? Array.Empty<MemberMatchStats>(), stats => stats.id == identity.id) : snapshot?.team;
            if (!member) showingReturnCard = false;
            title.text = member
                ? UiText.Get(showingMemorial ? "MemorialHeading" : showingReturnCard ? "ReturnCardHeading" : "StatisticsMember", identity.id,
                    SurvivalSettlementText.MemberName(identity.role, identity.label, identity.name))
                : UiText.Get("StatisticsTeam");
            body.text = showingReturnCard || showingMemorial
                ? OperationReturnCardText.Describe(match, identity, row, display.Shows(HudDisplay.ImportantDialogue))
                : showingDetails && row != null
                    ? Describe(row, member ? null : snapshot.environmentMonsters)
                    : DescribeSummary(row, member ? identity : null);
            title.font = body.font = UiText.DisplayFont;
            body.rectTransform.sizeDelta = new Vector2(644, Mathf.Max(381, body.preferredHeight + 10));
            Canvas.ForceUpdateCanvases();
            body.rectTransform.anchoredPosition = new Vector2(4, 0);
            scroll.StopMovement();
            scroll.verticalNormalizedPosition = 1;
            previous.interactable = showingMemorial ? index > 0 : index >= 0;
            next.interactable = members != null && index + 1 < members.Length;
            returnCard.gameObject.SetActive(member && !showingMemorial);
            details.gameObject.SetActive(!showingMemorial && !showingReturnCard && row != null);
            SetLabel(details, showingDetails ? "StatisticsOverview" : "StatisticsDetails");
            if (member) SetLabel(returnCard, showingReturnCard ? "StatisticsShort" : "ReturnCardOpen");
            SetLabel(previous, "SettlementOlderMember");
            SetLabel(next, "SettlementNextMember");
            SetLabel(close, "PlanClose");
        }

        private string DescribeSummary(MemberMatchStats row, MatchMemberRecord? member)
        {
            if (match == null) return UiText.Get("StatisticsUnavailable");
            var text = new StringBuilder(UiText.Get("EvacuationResult" + match.outcome)).AppendLine();
            if (member is MatchMemberRecord identity)
                text.AppendLine(UiText.Get("EvacuationState" + identity.state));
            else
                text.AppendLine(UiText.Get("StatisticsExtractedCount", match.Extracted, match.members.Length));
            text.AppendLine(UiText.Get("StatisticsMatchTime", UiText.MinutesSeconds((int)(match.elapsedMilliseconds / 1000))));
            if (row == null) return text.AppendLine().Append(UiText.Get("StatisticsUnavailable")).ToString();
            if (member.HasValue)
                text.AppendLine(UiText.Get("ReturnCardSurvival", UiText.MinutesSeconds((int)row.aliveSeconds)));

            text.AppendLine().AppendLine(UiText.Get("StatisticsDamageHeading"));
            text.AppendLine(UiText.Get("StatisticsTotalDamage", Impact(Sum(row.direct, row.installation))));
            for (int grade = 3; grade <= 4; grade++)
                text.AppendLine(UiText.Get("StatisticsGradeTotal", grade, Impact(Combine(row.direct[grade], row.installation[grade]))));
            text.AppendLine().AppendLine(UiText.Get("StatisticsRecovery"));
            return text.Append(UiText.Get("StatisticsHp", Number(row.selfHp), Number(row.allyHp), Number(row.receivedHp))).ToString();
        }

        private static string Describe(MemberMatchStats row, MatchImpact[] environmental)
        {
            var text = new StringBuilder(UiText.Get("StatisticsDamageHeading")).AppendLine();
            text.AppendLine(UiText.Get("StatisticsTotalDamage", Impact(Sum(row.direct, row.installation))));
            for (int grade = 1; grade <= 4; grade++)
            {
                var direct = row.direct[grade];
                var installed = row.installation[grade];
                var combined = Combine(direct, installed);
                text.AppendLine(UiText.Get("StatisticsGrade", grade, Impact(combined), Impact(direct), Impact(installed)));
            }
            if (row.direct[0].hp > 0 || row.direct[0].shield > 0 || row.installation[0].hp > 0 || row.installation[0].shield > 0)
                text.AppendLine(UiText.Get("StatisticsOtherGrade", Impact(row.direct[0]), Impact(row.installation[0])));
            if (environmental != null)
                text.AppendLine(UiText.Get("StatisticsEnvironmentMonsters", Impact(Sum(environmental, null))));
            text.AppendLine(UiText.Get("StatisticsFriendly", Impact(row.friendlyDealt), Impact(row.friendlyTaken)));
            text.AppendLine(UiText.Get("StatisticsReceived", Impact(row.received), Impact(row.environmentTaken), Impact(row.statusTaken)));
            if (row.classifiedHealthLoss != null)
                foreach (var loss in row.classifiedHealthLoss) text.AppendLine(UiText.ClassifiedHealthLossLine(loss));
            text.AppendLine().AppendLine(UiText.Get("StatisticsRecovery"));
            text.AppendLine(UiText.Get("StatisticsHp", Number(row.selfHp), Number(row.allyHp), Number(row.receivedHp)));
            text.AppendLine(UiText.Get("StatisticsMp", Number(row.selfMp), Number(row.allyMp), Number(row.receivedMp), Number(row.installationMp)));
            text.AppendLine(UiText.Get("StatisticsNatural", Number(row.naturalHp), Number(row.naturalMp)));
            if (row.installationHp > 0 || row.installationMp > 0)
                text.AppendLine(UiText.Get("StatisticsInstallationRecovery",
                    Number(row.installationHp - row.installationHpAfterExtraction),
                    Number(row.installationMp - row.installationMpAfterExtraction),
                    Number(row.installationHpAfterExtraction), Number(row.installationMpAfterExtraction)));
            text.AppendLine(UiText.Get("StatisticsConditions", row.selfConditions, row.allyConditions, row.conditionsReceived));
            text.AppendLine(UiText.Get("StatisticsLives", row.deaths, row.revivedOthers, row.revivalsReceived,
                UiText.MinutesSeconds((int)row.aliveSeconds)));
            text.AppendLine(UiText.Get("StatisticsInstalls", row.installationsPlaced, Number(row.installationRepair)));
            text.AppendLine(UiText.Get("StatisticsXp", row.earnedXp, row.postCapXp));
            text.AppendLine().AppendLine(UiText.Get("StatisticsSkills", Uses(row.skills, skill: true)));
            text.AppendLine(UiText.Get("StatisticsItemsAcquired", Uses(row.acquiredItems, skill: false)));
            text.AppendLine(UiText.Get("StatisticsItems", Uses(row.items, skill: false)));
            return text.ToString().TrimEnd();
        }

        private static string Uses(System.Collections.Generic.List<MatchEventCount> usage, bool skill)
        {
            if (usage.Count == 0) return UiText.Get("SettlementNone");
            var text = new StringBuilder();
            foreach (var entry in usage)
            {
                if (text.Length > 0) text.Append(", ");
                string key = skill ? SkillCatalog.Find(entry.id)?.LabelKey : InventoryCatalog.FindPickup(entry.id)?.LabelKey;
                text.Append(key == null ? entry.id : UiText.Get(key)).Append(" ×").Append(entry.count);
            }
            return text.ToString();
        }

        private static MatchImpact Combine(MatchImpact direct, MatchImpact installed) => new()
        {
            hp = direct.hp + installed.hp,
            shield = direct.shield + installed.shield,
            kills = direct.kills + installed.kills
        };

        private static MatchImpact Sum(MatchImpact[] first, MatchImpact[] second)
        {
            MatchImpact total = default;
            for (int i = 0; i < first.Length; i++)
            {
                var other = second == null ? default : second[i];
                total.Add(first[i].hp + other.hp, first[i].shield + other.shield);
                total.kills += first[i].kills + other.kills;
            }
            return total;
        }

        private static string Impact(MatchImpact impact) => $"{Number(impact.hp)}/{Number(impact.shield)}/{impact.kills}";
        private static string Number(double value) => value.ToString("0.##", CultureInfo.InvariantCulture);

        private static RectTransform Rect(Transform parent, string name, Vector2 size, Vector2 offset)
        {
            var rect = new GameObject(name, typeof(RectTransform)).GetComponent<RectTransform>();
            rect.SetParent(parent, false);
            rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(0, 1);
            rect.sizeDelta = size;
            rect.anchoredPosition = offset;
            return rect;
        }

        private static Text Label(Transform parent, string name, Vector2 size, Vector2 offset, int fontSize)
        {
            var label = Rect(parent, name, size, offset).gameObject.AddComponent<Text>();
            label.font = UiText.DisplayFont;
            label.fontSize = fontSize;
            label.color = Color.white;
            label.raycastTarget = false;
            label.supportRichText = false;
            label.verticalOverflow = VerticalWrapMode.Overflow;
            return label;
        }

        private static Button Action(Transform parent, string name, Vector2 offset, Action callback, float width = 126)
        {
            var rect = Rect(parent, name, new Vector2(width, 29), offset);
            var image = rect.gameObject.AddComponent<Image>();
            image.color = new Color(.18f, .32f, .34f);
            var button = rect.gameObject.AddComponent<Button>();
            button.targetGraphic = image;
            button.onClick.AddListener(() => callback());
            Label(rect, "Label", rect.sizeDelta, Vector2.zero, 14).alignment = TextAnchor.MiddleCenter;
            return button;
        }

        private static void SetLabel(Button button, string key)
        {
            var label = button.GetComponentInChildren<Text>();
            label.font = UiText.DisplayFont;
            label.text = UiText.Get(key);
        }
    }
}
