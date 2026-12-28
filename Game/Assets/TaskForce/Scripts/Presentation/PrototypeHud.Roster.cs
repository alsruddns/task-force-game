using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace TaskForce.Rts
{
    public sealed partial class PrototypeHud
    {
        private RectTransform rosterPanel, rosterCards;
        private Text rosterToggleText, rosterAllText;
        private Button[] rosterButtons;
        private Text[] rosterNames, rosterStates, rosterGroupLabels;
        private RectTransform[] rosterHealth;
        private int[] displayedGroupCounts;
        private (string Name, bool IsLeader)[] displayedNames;
        private (string Key, string RoleId, string RoleLabel, bool Korean)?[] displayedStates;

        private void CreateRosterStrip()
        {
            if (!command.HasMapSettlement) return;
            rosterPanel = CreatePanel("Squad Roster HUD", squadPanel, new Vector2(.5f, 1),
                new Vector2(0, 4), new Vector2(520, 78));
            rosterPanel.pivot = new Vector2(.5f, 0);
            var toggle = CreateHudButton(rosterPanel, "Toggle squad roster", 2, out rosterToggleText, 2, 94);
            toggle.onClick.AddListener(() =>
            {
                command.Display.Toggle(HudDisplay.Roster);
                RefreshRosterStrip();
                EventSystem.current?.SetSelectedGameObject(null);
            });
            var all = CreateHudButton(rosterPanel, "Select squad", 2, out rosterAllText, 98, 70);
            all.onClick.AddListener(() =>
            {
                if (command.AcceptsWorldInput) selection.SelectSquad();
                EventSystem.current?.SetSelectedGameObject(null);
            });

            rosterGroupLabels = new Text[10];
            displayedGroupCounts = new int[rosterGroupLabels.Length];
            for (int index = 0; index < rosterGroupLabels.Length; index++)
            {
                int slot = index;
                var group = CreateHudButton(rosterPanel, $"Select group {(index + 1) % 10}", 2,
                    out rosterGroupLabels[index], 170 + index * 35, 33);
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
            int capacity = command.FormationCapacity;
            rosterButtons = new Button[capacity];
            rosterNames = new Text[capacity];
            rosterStates = new Text[capacity];
            rosterHealth = new RectTransform[capacity];
            displayedNames = new (string, bool)[capacity];
            displayedStates = new (string, string, string, bool)?[capacity];
            float width = 516f / capacity;
            for (int index = 0; index < capacity; index++)
            {
                int slot = index;
                var button = rosterButtons[index] = CreateHudButton(rosterCards, "Select member " + (index + 1), 0,
                    out rosterNames[index], index * width, width - 2);
                button.GetComponent<RectTransform>().sizeDelta = new Vector2(width - 2, 40);
                var name = rosterNames[index];
                PositionTop(name.rectTransform, 3, 1, width - 8, 17);
                name.fontSize = 11;
                name.resizeTextForBestFit = true;
                name.resizeTextMinSize = 9;
                name.resizeTextMaxSize = 11;
                name.horizontalOverflow = HorizontalWrapMode.Wrap;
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
            }
            rosterPanel.gameObject.SetActive(false);
        }

        internal void RefreshRosterStrip()
        {
            if (rosterPanel == null) return;
            var units = command.SquadMembers;
            bool visible = command.AcceptsWorldInput && units.Count > 0;
            rosterPanel.gameObject.SetActive(visible);
            if (!visible) return;

            bool showRoster = command.Display.Shows(HudDisplay.Roster);
            rosterToggleText.text = UiText.Get(showRoster ? "RosterHide" : "RosterShow");
            rosterAllText.text = UiText.Get("RosterAll");
            rosterCards.gameObject.SetActive(showRoster);
            rosterPanel.sizeDelta = new Vector2(520, showRoster ? 78 : 33);
            for (int index = 0; index < rosterGroupLabels.Length; index++)
            {
                int count = selection.GroupCount(index);
                if (count == displayedGroupCounts[index]) continue;
                displayedGroupCounts[index] = count;
                rosterGroupLabels[index].text = count > 0 ? $"{(index + 1) % 10}:{count}" : $"{(index + 1) % 10}";
            }
            if (!showRoster) return;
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
        }

        private void RefreshRosterCardText(int index, SquadUnit unit, Combatant actor, bool korean)
        {
            var name = (Name: unit.name, unit.IsLeader);
            if (displayedNames[index] != name)
            {
                displayedNames[index] = name;
                rosterNames[index].text = name.IsLeader ? "★ " + name.Name : name.Name;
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
