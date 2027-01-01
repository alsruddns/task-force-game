using System;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace TaskForce.Rts
{
    internal sealed class GrowthPlanPanel
    {
        private readonly GameObject backdrop;
        private readonly Text title, notice, holds, autoLabel, closeLabel, loadLabel, saveLabel;
        private readonly Button loadTemplate, applyEdits;
        private readonly Button[][] choices = { new Button[GrowthPlan.Levels], new Button[GrowthPlan.Levels] };
        private readonly Text[] levels = new Text[GrowthPlan.Levels];
        private GrowthPlan plan;
        private AutoGrowth match;
        private string member, role, skillRole, feedback;
        private Action changed;
        private Func<bool> canEdit;

        internal bool IsOpen => backdrop.activeSelf;
        internal AutoGrowth Match => match;

        internal GrowthPlanPanel(Transform parent)
        {
            var shade = New<Image>(parent, "Growth Plan");
            backdrop = shade.gameObject;
            shade.color = new Color(.025f, .045f, .055f, .84f);
            shade.rectTransform.anchorMin = Vector2.zero;
            shade.rectTransform.anchorMax = Vector2.one;
            shade.rectTransform.offsetMin = shade.rectTransform.offsetMax = Vector2.zero;

            var card = New<Image>(shade.transform, "Growth Plan Card");
            var rect = card.rectTransform;
            rect.anchorMin = rect.anchorMax = new Vector2(.5f, .5f);
            rect.sizeDelta = new Vector2(580, 478);
            card.color = new Color(.065f, .10f, .12f);

            title = Label(rect, "Growth Plan Title", 16, 8, 400);
            title.fontSize = 19;
            title.resizeTextForBestFit = true;
            title.resizeTextMinSize = 12;
            title.resizeTextMaxSize = 19;
            closeLabel = Caption(Control(rect, "Growth Plan Close", 464, 8, 100, Close));
            autoLabel = Caption(Control(rect, "Growth Plan Auto", 16, 42, 145, Toggle));
            loadTemplate = Control(rect, "Growth Plan Load Template", 177, 42, 183, LoadTemplate);
            loadLabel = Caption(loadTemplate);
            saveLabel = Caption(Control(rect, "Growth Plan Save Template", 373, 42, 191, SaveTemplate));
            applyEdits = Control(rect, "Growth Plan Apply", 177, 42, 183, ApplyEdits);
            notice = Label(rect, "Growth Plan Notice", 16, 73, 548);

            for (int i = 0; i < GrowthPlan.Levels; i++)
            {
                int step = i;
                int x = i < 10 ? 16 : 296;
                int y = 104 + i % 10 * 31;
                levels[i] = Label(rect, "Growth Plan Level", x, y, 47);
                choices[0][i] = Control(rect, $"Growth Plan AP {i + 1}", x + 48, y, 105, () => Cycle(false, step));
                choices[1][i] = Control(rect, $"Growth Plan SP {i + 1}", x + 158, y, 105, () => Cycle(true, step));
            }
            holds = Label(rect, "Growth Plan Holds", 16, 420, 548);
            holds.rectTransform.sizeDelta = new Vector2(548, 49);
            Close();
        }

        internal void Open(GrowthPlan source, string name, string roleId, AutoGrowth active = null,
            Action onChanged = null, Func<bool> editable = null, string skillRoleId = null)
        {
            plan = active == null ? source : source.Copy();
            member = name;
            role = roleId;
            skillRole = skillRoleId;
            match = active;
            changed = onChanged;
            canEdit = editable;
            feedback = null;
            backdrop.SetActive(true);
            backdrop.transform.SetAsLastSibling();
            Refresh();
        }

        internal void Close()
        {
            backdrop.SetActive(false);
            EventSystem.current?.SetSelectedGameObject(null);
        }

        internal void Refresh(string memberName = null)
        {
            if (!IsOpen) return;
            if (memberName != null) member = memberName;
            title.text = UiText.Get("PlanTitle", member);
            closeLabel.text = UiText.Get("PlanClose");
            autoLabel.text = UiText.Get(plan.Enabled ? "PlanOn" : "PlanOff");
            loadLabel.text = UiText.Get("PlanTemplateLoad");
            saveLabel.text = UiText.Get("PlanTemplateSave");
            bool templatesAvailable = role != null && !UnitCommand.QaRolePreviewRequested;
            loadLabel.transform.parent.gameObject.SetActive(templatesAvailable);
            saveLabel.transform.parent.gameObject.SetActive(templatesAvailable);
            loadTemplate.interactable = templatesAvailable && SquadGrowthPreset.LoadTemplate(role) != null;
            applyEdits.gameObject.SetActive(match != null);
            Caption(applyEdits).text = UiText.Get("PlanApply");
            notice.text = UiText.Get(feedback ?? (match == null ? "PlanHint" : "PlanLiveHint"));
            for (int i = 0; i < GrowthPlan.Levels; i++)
            {
                levels[i].text = "Lv " + (i + 1);
                RefreshChoice(false, i);
                RefreshChoice(true, i);
            }
            holds.text = match == null ? UiText.Get("PlanPendingSkills") + "\n" + UiText.Get("PlanUltimateGates") :
                $"{DescribeHold("AP", match.AttributeHold)}\n{DescribeHold("SP", match.SkillHold)}";
            foreach (var label in backdrop.GetComponentsInChildren<Text>(true)) label.font = UiText.DisplayFont;
        }

        private void RefreshChoice(bool skill, int step)
        {
            bool spent = match?.Spent(skill, step) == true;
            int value = (spent ? match.Plan : plan).Choice(skill, step);
            string label = value == GrowthPlan.Skip ? "—" :
                skill ? SkillLabel((GrowthSkill)(value - 1)) : UiText.Get("Plan" + (GrowthAttribute)(value - 1));
            var button = choices[skill ? 1 : 0][step];
            Caption(button).text = $"{(skill ? "SP" : "AP")} {label}{(spent ? " ✓" : "")}";
            button.interactable = !spent && Editable();
        }

        private string SkillLabel(GrowthSkill skill)
        {
            if (skill == GrowthSkill.Training) return UiText.Get("PlanTraining");
            return skillRole != null && !ClassSkills.CanInvestSlot(skillRole, skill)
                ? PrototypeHud.GrowthSkillSlotLabel(skill.ToString(), ClassSkills.Resolve(skillRole, skill))
                : skill.ToString();
        }

        private static string DescribeHold(string pool, (int Level, InvestmentResult Reason)? hold) =>
            hold.HasValue ? UiText.Get("PlanHold", pool, hold.Value.Level, UiText.Get("Plan" + hold.Value.Reason)) : "";

        private bool Editable() => IsOpen && (canEdit?.Invoke() ?? true);

        private void Cycle(bool skill, int step)
        {
            if (!Editable() || match?.Spent(skill, step) == true) return;
            int count = skill ? GrowthInvestment.SkillCount : GrowthInvestment.AttributeCount;
            plan.SetChoice(skill, step, (plan.Choice(skill, step) + 1) % (count + 1));
            Refresh();
        }

        private void Toggle()
        {
            if (!Editable()) return;
            plan.Enabled = !plan.Enabled;
            if (match != null) ApplyEdits();
            else Refresh();
        }

        private void ApplyEdits()
        {
            if (!Editable() || match == null) return;
            match.ApplyPreset(plan);
            changed?.Invoke();
            Refresh();
        }

        private static void CopyTrack(GrowthPlan source, GrowthPlan target, bool skill)
        {
            for (int i = 0; i < GrowthPlan.Levels; i++) target.SetChoice(skill, i, source.Choice(skill, i));
        }

        private void LoadTemplate()
        {
            if (!Editable() || role == null) return;
            var template = SquadGrowthPreset.LoadTemplate(role);
            if (template == null) return;
            CopyTrack(template, plan, false);
            CopyTrack(template, plan, true);
            feedback = "PlanTemplateLoaded";
            Refresh();
        }

        private void SaveTemplate()
        {
            if (!Editable() || role == null) return;
            feedback = SquadGrowthPreset.SaveTemplate(role, plan) ? "PlanTemplateSaved" : "PlanSavedDataUnavailable";
            Refresh();
        }

        private static Button Control(Transform parent, string name, int x, int y, int width, Action action)
        {
            var image = New<Image>(parent, name);
            Position(image.rectTransform, x, y, width);
            image.color = new Color(.18f, .32f, .34f);
            var button = image.gameObject.AddComponent<Button>();
            button.targetGraphic = image;
            var label = Label(image.transform, "Label", 3, 0, width - 6);
            label.alignment = TextAnchor.MiddleCenter;
            label.resizeTextForBestFit = true;
            label.resizeTextMinSize = 10;
            label.resizeTextMaxSize = 14;
            button.onClick.AddListener(() =>
            {
                EventSystem.current?.SetSelectedGameObject(null);
                action();
            });
            return button;
        }

        private static Text Caption(Button button) => button.GetComponentInChildren<Text>();
        private static Text Label(Transform parent, string name, int x, int y, int width)
        {
            var label = New<Text>(parent, name);
            Position(label.rectTransform, x, y, width);
            label.font = UiText.DisplayFont;
            label.fontSize = 14;
            label.color = new Color(.91f, .96f, .96f);
            label.alignment = TextAnchor.MiddleLeft;
            label.raycastTarget = false;
            return label;
        }

        private static T New<T>(Transform parent, string name) where T : Graphic
        {
            var child = new GameObject(name, typeof(RectTransform));
            child.transform.SetParent(parent, false);
            return child.AddComponent<T>();
        }

        private static void Position(RectTransform rect, int x, int y, int width)
        {
            rect.pivot = rect.anchorMin = rect.anchorMax = new Vector2(0, 1);
            rect.anchoredPosition = new Vector2(x, -y);
            rect.sizeDelta = new Vector2(width, 27);
        }
    }
}
