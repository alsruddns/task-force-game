using System.Globalization;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace TaskForce.Rts
{
    public sealed partial class PrototypeHud
    {
        private RectTransform rosterPanel, rosterCards, groupManager, rosterNameTooltip;
        private Text rosterFullName;
        private int hoveredRosterCard = -1;
        private Text openGroupsLabel, groupHeader, groupAssignLabel, groupClearLabel, groupCloseLabel;
        private Text[] groupMembers;
        private Button[] groupTabs;
        private Button groupAssign, groupClear;
        private int editingGroup;
        private Text rosterToggleText, rosterAllText, pendingRescueMember;
        private bool pendingRescueKorean;
        private Button[] rosterButtons;
        private Text[] rosterNames, rosterStates, rosterGroupLabels;
        private RectTransform[] rosterHealth;
        private int[] displayedGroupCounts;
        private (string Name, bool IsLeader, Font Font)[] displayedNames;
        private (string Key, string RoleId, string RoleLabel, bool Korean)?[] displayedStates;

        private void CreateRosterStrip()
        {
            if (!command.HasMapSettlement) return;
            rosterPanel = CreatePanel("Squad Roster HUD", squadPanel, new Vector2(.5f, 1),
                new Vector2(0, 4), new Vector2(520, 78));
            rosterPanel.pivot = new Vector2(.5f, 0);
            var toggle = CreateHudButton(rosterPanel, "Toggle squad roster", 2, out rosterToggleText, 2, 79);
            toggle.onClick.AddListener(() =>
            {
                command.Display.Toggle(HudDisplay.Roster);
                RefreshRosterStrip();
                EventSystem.current?.SetSelectedGameObject(null);
            });
            var all = CreateHudButton(rosterPanel, "Select squad", 2, out rosterAllText, 83, 60);
            all.onClick.AddListener(() =>
            {
                if (command.AcceptsWorldInput) selection.SelectSquad();
                EventSystem.current?.SetSelectedGameObject(null);
            });

            var manage = CreateHudButton(rosterPanel, "Manage control groups", 2, out openGroupsLabel, 145, 65);
            manage.onClick.AddListener(() =>
            {
                if (!command.AcceptsWorldInput) return;
                groupManager.gameObject.SetActive(!groupManager.gameObject.activeSelf);
                RefreshGroupManager();
                EventSystem.current?.SetSelectedGameObject(null);
            });
            FitGroupLabel(rosterToggleText, 79);
            FitGroupLabel(rosterAllText, 60);
            FitGroupLabel(openGroupsLabel, 65);
            manage.gameObject.SetActive(false);

            rosterGroupLabels = new Text[ShortcutBindings.GroupCount];
            displayedGroupCounts = new int[rosterGroupLabels.Length];
            for (int index = 0; index < rosterGroupLabels.Length; index++)
            {
                int slot = index;
                var group = CreateHudButton(rosterPanel, $"Select group {(index + 1) % 10}", 2,
                    out rosterGroupLabels[index], 212 + index * 30, 29);
                FitGroupLabel(rosterGroupLabels[index], 29);
                group.gameObject.SetActive(false);
                rosterGroupLabels[index].text = ((index + 1) % 10).ToString();
                group.onClick.AddListener(() =>
                {
                    if (command.AcceptsWorldInput && selection.GroupCount(slot) > 0) selection.SelectGroup(slot);
                    EventSystem.current?.SetSelectedGameObject(null);
                });
            }

            rosterCards = new GameObject("Member cards", typeof(RectTransform)).GetComponent<RectTransform>();
            rosterCards.SetParent(rosterPanel, false);
            PositionTop(rosterCards, 2, 35, 516, 40);
            pendingRescueMember = CreateLabel("Pending temporary rescue member", rosterPanel, 5, 77, 510);
            pendingRescueMember.fontSize = 12;
            pendingRescueMember.raycastTarget = false;
            pendingRescueMember.gameObject.SetActive(false);
            int capacity = command.FormationCapacity + 1;
            rosterButtons = new Button[capacity];
            rosterNames = new Text[capacity];
            rosterStates = new Text[capacity];
            rosterHealth = new RectTransform[capacity];
            displayedNames = new (string, bool, Font)[capacity];
            displayedStates = new (string, string, string, bool)?[capacity];
            float width = 516f / command.FormationCapacity;
            for (int index = 0; index < capacity; index++)
            {
                int slot = index;
                int row = index == command.FormationCapacity ? 42 : 0;
                float left = row == 0 ? index * width : 0;
                var button = rosterButtons[index] = CreateHudButton(rosterCards, "Select member " + (index + 1), row,
                    out rosterNames[index], left, width - 2);
                button.GetComponent<RectTransform>().sizeDelta = new Vector2(width - 2, 40);
                var name = rosterNames[index];
                PositionTop(name.rectTransform, 3, 1, width - 8, 17);
                name.fontSize = 11;
                name.horizontalOverflow = HorizontalWrapMode.Overflow;
                name.supportRichText = false;
                var state = rosterStates[index] = CreateLabel("Member status", (RectTransform)button.transform, 2, 17, width - 4);
                PositionTop(state.rectTransform, 2, 17, width - 4, 16);
                state.fontSize = 10;
                state.resizeTextForBestFit = true;
                state.resizeTextMinSize = 8;
                state.resizeTextMaxSize = 10;
                var bar = CreateBarPart("Member health", button.transform, new Color(.12f, .19f, .20f));
                PositionTop(bar, 3, 34, width - 8, 3);
                var fill = rosterHealth[index] = CreateBarPart("Health fill", bar, new Color(.30f, .78f, .60f));
                fill.anchorMin = Vector2.zero;
                fill.anchorMax = Vector2.one;
                fill.offsetMin = fill.offsetMax = Vector2.zero;
                button.onClick.AddListener(() =>
                {
                    if (command.AcceptsWorldInput && slot < command.SquadMembers.Count)
                        selection.SelectSingle(command.SquadMembers[slot], input.QueueModifierHeld);
                    EventSystem.current?.SetSelectedGameObject(null);
                });

                var click = new EventTrigger.Entry { eventID = EventTriggerType.PointerClick };
                click.callback.AddListener(data =>
                {
                    if (data is PointerEventData { button: PointerEventData.InputButton.Left, clickCount: 2 } &&
                        command.AcceptsWorldInput && button.IsInteractable() && slot < command.SquadMembers.Count)
                        input.CameraController.FocusMapPoint(command.SquadMembers[slot].transform.position);
                });
                var trigger = button.gameObject.AddComponent<EventTrigger>();
                trigger.triggers.Add(click);
                var enter = new EventTrigger.Entry { eventID = EventTriggerType.PointerEnter };
                enter.callback.AddListener(_ =>
                {
                    hoveredRosterCard = slot;
                    RefreshRosterNameTooltip();
                });
                trigger.triggers.Add(enter);
                var exit = new EventTrigger.Entry { eventID = EventTriggerType.PointerExit };
                exit.callback.AddListener(_ => HideRosterNameTooltip());
                trigger.triggers.Add(exit);
            }

            rosterNameTooltip = CreatePanel("Full roster name tooltip", rosterPanel, Vector2.up,
                Vector2.zero, new Vector2(220, 26));
            rosterNameTooltip.pivot = Vector2.zero;
            rosterNameTooltip.GetComponent<Image>().raycastTarget = false;
            rosterFullName = CreateLabel("Full roster name", rosterNameTooltip, 6, 2, 208);
            rosterFullName.supportRichText = false;
            rosterFullName.horizontalOverflow = HorizontalWrapMode.Overflow;
            rosterNameTooltip.gameObject.SetActive(false);
            CreateGroupManager();
            rosterPanel.gameObject.SetActive(false);
        }

        private void CreateGroupManager()
        {
            groupManager = CreatePanel("Control Group Manager", rosterPanel, new Vector2(.5f, 1),
                new Vector2(0, 4), new Vector2(520, 212));
            groupManager.pivot = new Vector2(.5f, 0);
            groupHeader = CreateLabel("Control group composition", groupManager, 8, 47, 504);
            groupTabs = new Button[ShortcutBindings.GroupCount];
            for (int i = 0; i < groupTabs.Length; i++)
            {
                int slot = i;
                groupTabs[i] = CreateHudButton(groupManager, "Inspect group " + ((i + 1) % 10), 8, out var label, 8 + i * 50, 48);
                label.text = ((i + 1) % 10).ToString();
                groupTabs[i].onClick.AddListener(() =>
                {
                    editingGroup = slot;
                    RefreshGroupManager();
                    EventSystem.current?.SetSelectedGameObject(null);
                });
            }
            groupMembers = new Text[command.FormationCapacity];
            for (int i = 0; i < groupMembers.Length; i++)
            {
                groupMembers[i] = CreateLabel("Control group member " + (i + 1), groupManager, 8 + i % 2 * 252, 75 + i / 2 * 23, 244);
                groupMembers[i].resizeTextForBestFit = true;
                groupMembers[i].resizeTextMinSize = 10;
                groupMembers[i].resizeTextMaxSize = 14;
            }
            groupAssign = CreateHudButton(groupManager, "Assign control group", 174, out groupAssignLabel, 8, 197);
            groupAssign.onClick.AddListener(() => EditRosterGroup(clear: false));
            groupClear = CreateHudButton(groupManager, "Clear control group", 174, out groupClearLabel, 211, 155);
            groupClear.onClick.AddListener(() => EditRosterGroup(clear: true));
            var close = CreateHudButton(groupManager, "Close control groups", 174, out groupCloseLabel, 372, 140);
            close.onClick.AddListener(() =>
            {
                groupManager.gameObject.SetActive(false);
                EventSystem.current?.SetSelectedGameObject(null);
            });
            groupManager.gameObject.SetActive(false);
        }

        private static void FitGroupLabel(Text label, float width)
        {
            PositionTop(label.rectTransform, 1, 3, width - 2, 22);
            label.alignment = TextAnchor.MiddleCenter;
            label.resizeTextForBestFit = true;
            label.resizeTextMinSize = 9;
            label.resizeTextMaxSize = 14;
        }

        internal bool PointerOverGroupManager(Vector2 pointer) =>
            groupManager != null && groupManager.gameObject.activeInHierarchy &&
            RectTransformUtility.RectangleContainsScreenPoint(groupManager, pointer);

        private void EditRosterGroup(bool clear)
        {
            if (!command.AcceptsWorldInput || (!clear && selection.Selected.Count == 0)) return;
            if (clear) selection.ClearGroup(editingGroup);
            else selection.SetGroup(editingGroup);
            RefreshRosterStrip();
            EventSystem.current?.SetSelectedGameObject(null);
        }

        private void RefreshGroupManager()
        {
            if (!groupManager.gameObject.activeSelf) return;
            var active = command.ActiveSkillUnit;
            int entry = 0;
            for (int i = 0; i < command.SquadMembers.Count; i++)
            {
                var unit = command.SquadMembers[i];
                if (!selection.GroupContains(editingGroup, unit)) continue;
                var label = groupMembers[entry++];
                label.gameObject.SetActive(true);
                var actor = unit.GetComponent<Combatant>();
                string state = unit.HasExtracted ? "RosterExtracted" : actor?.Alive != true ? "RosterDead" :
                    !unit.isActiveAndEnabled ? "GroupInactive" : unit == active ? "GroupActiveMember" :
                    unit.IsSelected ? "GroupSelectedMember" : null;
                string role = UiText.Role(unit.DeploymentMember?.RoleId, unit.DeploymentMember?.RoleLabel ?? "");
                label.text = UiText.Get("GroupMemberLine", i + 1, unit.name, role) +
                    (state == null ? "" : " · " + UiText.Get(state));
            }
            for (int i = entry; i < groupMembers.Length; i++) groupMembers[i].gameObject.SetActive(false);
            for (int i = 0; i < groupTabs.Length; i++) groupTabs[i].interactable = i != editingGroup;
            groupHeader.text = UiText.Get("GroupComposition", (editingGroup + 1) % 10, selection.GroupCount(editingGroup), entry);
            groupAssignLabel.text = UiText.Get("GroupAssign");
            groupClearLabel.text = UiText.Get("GroupClear");
            groupCloseLabel.text = UiText.Get("SaveBack");
            groupAssign.interactable = selection.Selected.Count > 0;
            groupClear.interactable = entry > 0;
        }

        internal void RefreshRosterStrip()
        {
            if (rosterPanel == null) return;
            var units = command.SquadMembers;
            bool visible = command.AcceptsWorldInput && units.Count > 0;
            rosterPanel.gameObject.SetActive(visible);
            if (!visible)
            {
                HideRosterNameTooltip();
                return;
            }

            bool showRoster = command.Display.Shows(HudDisplay.Roster);
            rosterToggleText.text = UiText.Get(showRoster ? "RosterHide" : "RosterShow");
            rosterAllText.text = UiText.Get("RosterAll");
            openGroupsLabel.text = UiText.Get("GroupManager");
            rosterCards.gameObject.SetActive(showRoster);
            bool showPendingRescue = showRoster && command.ActiveEncounter is { TemporaryRescueMember: null,
                PendingRescueMemberId: not null };
            pendingRescueMember.gameObject.SetActive(showPendingRescue);
            if (showPendingRescue && (string.IsNullOrEmpty(pendingRescueMember.text) || pendingRescueKorean != UiText.IsKorean))
            {
                pendingRescueKorean = UiText.IsKorean;
                pendingRescueMember.text = UiText.Get("ObjectiveRescueMemberPending", SurvivalObjectiveRules.RescueAidLevel,
                    SurvivalObjectiveRules.RescueAidHealth, SurvivalObjectiveRules.RescueAidEnergy,
                    SurvivalObjectiveRules.RescueAidCooldown, SurvivalObjectiveRules.RescueAidRange);
            }
            bool showExtraRow = showRoster && units.Count > command.FormationCapacity;
            rosterPanel.sizeDelta = new Vector2(520, showExtraRow ? 120 : showPendingRescue ? 100 : showRoster ? 78 : 33);
            rosterCards.sizeDelta = new Vector2(516, showExtraRow ? 82 : 40);
            for (int index = 0; index < rosterGroupLabels.Length; index++)
            {
                int count = selection.GroupCount(index);
                if (count == displayedGroupCounts[index]) continue;
                displayedGroupCounts[index] = count;
                rosterGroupLabels[index].text = count > 0 ? $"{(index + 1) % 10}:{count}" : $"{(index + 1) % 10}";
            }
            RefreshGroupManager();
            if (!showRoster)
            {
                HideRosterNameTooltip();
                return;
            }
            bool korean = UiText.IsKorean;
            for (int index = 0; index < rosterButtons.Length; index++)
            {
                var button = rosterButtons[index];
                button.gameObject.SetActive(index < units.Count);
                if (index >= units.Count) continue;
                var unit = units[index];
                var actor = unit.GetComponent<Combatant>();
                button.interactable = unit.isActiveAndEnabled && actor != null && actor.Alive;
                button.image.color = unit.IsSelected
                    ? command.Display.Shows(HudDisplay.Contrast) ? new Color(.16f, .49f, .78f) : new Color(.25f, .54f, .48f)
                    : new Color(.18f, .32f, .34f);
                RefreshRosterCardText(index, unit, actor, korean);
                float health = actor?.Maximum > 0 ? Mathf.Clamp01((float)(actor.CurrentHealth / actor.Maximum)) : 0;
                rosterHealth[index].anchorMax = new Vector2(health, 1);
            }
            if (hoveredRosterCard >= 0) RefreshRosterNameTooltip();
        }

        private void HideRosterNameTooltip()
        {
            hoveredRosterCard = -1;
            rosterNameTooltip.gameObject.SetActive(false);
        }

        private void RefreshRosterNameTooltip()
        {
            int index = hoveredRosterCard;
            if (index < 0 || index >= command.SquadMembers.Count || !rosterButtons[index].gameObject.activeInHierarchy)
            {
                HideRosterNameTooltip();
                return;
            }

            var info = displayedNames[index];
            string fullName = RosterName(index, info.IsLeader, info.Name);
            bool shortened = rosterNames[index].text != fullName;
            rosterNameTooltip.gameObject.SetActive(shortened);
            if (!shortened || rosterFullName.text == fullName) return;
            rosterFullName.text = fullName;
            float width = Mathf.Max(100, Mathf.Ceil(rosterFullName.preferredWidth) + 12);
            rosterNameTooltip.sizeDelta = new Vector2(width, 26);
            PositionTop(rosterFullName.rectTransform, 6, 2, width - 12, 22);
            rosterNameTooltip.anchoredPosition = new Vector2(
                Mathf.Min(300, ((RectTransform)rosterButtons[index].transform).anchoredPosition.x), 4);
        }

        private static string RosterName(int index, bool leader, string name) =>
            $"{index + 1} {(leader ? "★ " : "")}{name}";

        private static string FitRosterName(Text label, string prefix, string name)
        {
            var generator = label.cachedTextGeneratorForLayout;
            var settings = label.GetGenerationSettings(Vector2.zero);
            float available = label.rectTransform.rect.width * label.pixelsPerUnit;
            bool Fits(string text) => generator.GetPreferredWidth(text, settings) <= available;
            if (Fits(prefix + name)) return prefix + name;

            var boundaries = StringInfo.ParseCombiningCharacters(name);
            for (int count = boundaries.Length - 1; count >= 0; count--)
            {
                string candidate = prefix + name.Substring(0, boundaries[count]) + "…";
                if (Fits(candidate)) return candidate;
            }
            return prefix.TrimEnd();
        }

        private void RefreshRosterCardText(int index, SquadUnit unit, Combatant actor, bool korean)
        {
            var label = rosterNames[index];
            var name = (Name: UiText.MemberDisplayName(unit), unit.IsLeader, label.font);
            if (displayedNames[index] != name)
            {
                displayedNames[index] = name;
                label.text = FitRosterName(label, RosterName(index, name.IsLeader, ""), name.Name);
            }

            string key = unit.HasExtracted ? "RosterExtracted" : actor?.Alive != true ? "RosterDead"
                : actor.ActionBlocked ? "RosterCritical" : actor.IsInfected ? "RosterInfected" : null;
            var member = unit.DeploymentMember;
            var state = (Key: key, RoleId: member?.RoleId, RoleLabel: member?.RoleLabel ?? "", Korean: korean);
            if (displayedStates[index] == state) return;
            displayedStates[index] = state;
            rosterStates[index].text = key == null ? UiText.Role(state.RoleId, state.RoleLabel) : UiText.Format(key, korean);
        }
    }
}
