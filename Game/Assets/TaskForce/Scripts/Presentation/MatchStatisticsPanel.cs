using System;
using System.Globalization;
using System.Linq;
using System.Text;
using UnityEngine;
using UnityEngine.UI;

namespace TaskForce.Rts
{
    internal sealed class MatchStatisticsPanel
    {
        private readonly RectTransform overlay;
        private readonly Text title, body;
        private enum MemberSort { Formation, Survival, Level, Experience }

        private readonly Button previous, next, close, returnCard, details, sort, direction;
        private readonly ScrollRect scroll;
        private readonly GameDisplayOptions display;
        private SurvivalMatchRecord match;
        private MatchStatisticsSnapshot snapshot;
        private int index;
        private MemberSort sortBy;
        private bool descending;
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
            title = Label(card, "Statistics Heading", new Vector2(405, 34), new Vector2(18, -10), 20);
            sort = Action(card, "Statistics Sort", new Vector2(430, -11), () =>
            {
                sortBy = sortBy == MemberSort.Experience ? MemberSort.Formation : sortBy + 1;
                SortMembers();
            }, width: 143);
            direction = Action(card, "Statistics Sort Direction", new Vector2(581, -11), () =>
            {
                descending = !descending;
                SortMembers();
            }, width: 91);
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
            sortBy = MemberSort.Formation;
            descending = true;
            index = memorial ? 0 : -1;
            showingDetails = false;
            showingReturnCard = false;
            overlay.SetAsLastSibling();
            overlay.gameObject.SetActive(true);
            Refresh();
        }

        private MemberMatchStats RowFor(MatchMemberRecord member) =>
            Array.Find(snapshot?.members ?? Array.Empty<MemberMatchStats>(), row => row.id == member.id);

        private void SortMembers()
        {
            int? selected = index < 0 ? null : members[index].id;
            if (sortBy == MemberSort.Formation) members = match.members;
            else
            {
                var available = match.members.Select(member => (Member: member, Value: SortValue(member)))
                    .OrderByDescending(row => row.Value.HasValue);
                var ordered = descending ? available.ThenByDescending(row => row.Value) : available.ThenBy(row => row.Value);
                members = ordered.Select(row => row.Member).ToArray();
            }
            index = selected.HasValue ? Array.FindIndex(members, member => member.id == selected.Value) : -1;
            Refresh();
        }

        private decimal? SortValue(MatchMemberRecord member)
        {
            if (sortBy == MemberSort.Level) return member.level;
            var stats = RowFor(member);
            if (sortBy == MemberSort.Survival)
                return OperationReturnCardText.HasSurvivalTime(match, member, stats) ? (decimal)stats.aliveSeconds : null;
            return CheckpointNumber.Xp(stats?.earnedXp, out var xp) ? xp : null;
        }

        private void Refresh()
        {
            bool member = members != null && index >= 0 && index < members.Length;
            var identity = member ? members[index] : default;
            var row = member ? RowFor(identity) : snapshot?.team;
            if (!member) showingReturnCard = false;
            title.text = member
                ? UiText.Get(showingMemorial ? "MemorialHeading" : showingReturnCard ? "ReturnCardHeading" : "StatisticsMember", identity.id,
                    SurvivalSettlementText.MemberName(identity.role, identity.label, identity.name))
                : UiText.Get("StatisticsTeam");
            body.text = showingReturnCard || showingMemorial
                ? OperationReturnCardText.Describe(match, identity, row, display.Shows(HudDisplay.ImportantDialogue))
                : showingDetails && row != null
                    ? DescribeHeading(row, member ? identity : null).AppendLine()
                        .Append(Describe(row, member ? null : snapshot.environmentMonsters)).ToString()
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
            bool sortable = !showingMemorial && match?.members is { Length: > 1 };
            sort.gameObject.SetActive(sortable);
            direction.gameObject.SetActive(sortable);
            sort.interactable = sortable;
            direction.interactable = sortable && sortBy != MemberSort.Formation;
            SetLabel(sort, "StatisticsSort" + sortBy);
            SetLabel(direction, descending ? "StatisticsSortDescending" : "StatisticsSortAscending");
        }

        private StringBuilder DescribeHeading(MemberMatchStats row, MatchMemberRecord? member)
        {
            var text = new StringBuilder(SurvivalSettlementText.Outcome(match.outcome, match.RescueMember?.state)).AppendLine();
            text.AppendLine(UiText.Get("StatisticsMatchTime", UiText.MinutesSeconds((int)(match.elapsedMilliseconds / 1000))));
            if (member is MatchMemberRecord identity)
            {
                text.AppendLine(UiText.Get("EvacuationState" + identity.state));
                text.AppendLine(UiText.Get("ReturnCardLevel", identity.level));
                if (OperationReturnCardText.HasSurvivalTime(match, identity, row))
                    text.AppendLine(UiText.Get("ReturnCardSurvival", UiText.MinutesSeconds((int)row.aliveSeconds)));
            }
            else text.AppendLine(UiText.Get("StatisticsExtractedCount", match.Extracted, match.members.Length));
            return text;
        }

        private string DescribeSummary(MemberMatchStats row, MatchMemberRecord? member)
        {
            if (match == null) return UiText.Get("StatisticsUnavailable");
            var text = DescribeHeading(row, member);
            if (row == null) return text.AppendLine().Append(UiText.Get("StatisticsUnavailable")).ToString();
            text.AppendLine(UiText.Get("StatisticsXp", row.earnedXp, row.postCapXp));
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
