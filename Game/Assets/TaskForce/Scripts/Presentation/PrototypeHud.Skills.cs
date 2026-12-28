using System;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace TaskForce.Rts
{
    public sealed partial class PrototypeHud
    {
        private RectTransform skillPanel;
        private Text skillMode, skillStatus, skillCue, magazineStatus, clearMalfunctionLabel;
        private Button clearMalfunction;
        private Text traitStatus, combatStats, trainingTooltip;
        private RectTransform trainingTooltipPanel;
        private bool trainingHovered, trainingFocused;
        private readonly Text[] skillSlots = new Text[4];
        private double nextSkillRefresh;

        private void CreateSkillPanel(Transform canvas)
        {
            if (!command.IsMapPreview) return;
            skillPanel = CreatePanel("Skills Panel", canvas, new Vector2(.5f, 1), new Vector2(0, -13), new Vector2(448, 142));
            var toggle = CreateHudButton(skillPanel, "Toggle Skills", 6, out skillMode, 8, 110);
            toggle.onClick.AddListener(input.ToggleSkillPanel);
            skillStatus = CreateLabel("Skill Status", skillPanel, 125, 8, 315);
            PositionTop(skillStatus.rectTransform, 125, 8, 315, 32);
            for (int i = 0; i < skillSlots.Length; i++)
            {
                var slot = (GrowthSkill)i;
                var button = CreateHudButton(skillPanel, "Skill " + slot, 41, out skillSlots[i], 8 + 109 * i, 104);
                PositionTop((RectTransform)button.transform, 8 + 109 * i, 41, 104, 41);
                PositionTop(skillSlots[i].rectTransform, 5, 3, 94, 36);
                skillSlots[i].fontSize = 12;
                skillSlots[i].horizontalOverflow = HorizontalWrapMode.Wrap;
                if (slot == GrowthSkill.Q) AddTrainingTooltipEvents(button.gameObject);
                button.onClick.AddListener(() =>
                {
                    var keys = Keyboard.current;
                    input.PressSkill(slot, keys != null && (keys.leftShiftKey.isPressed || keys.rightShiftKey.isPressed));
                });
            }
            magazineStatus = CreateLabel("Magazine Status", skillPanel, 12, 88, 295);
            magazineStatus.fontSize = 12;
            combatStats = CreateLabel("Combat Stats", skillPanel, 12, 115, 420);
            combatStats.fontSize = 12;
            traitStatus = CreateLabel("Trait Status", skillPanel, 12, 139, 422);
            traitStatus.fontSize = 12;
            traitStatus.gameObject.SetActive(false);
            clearMalfunction = CreateHudButton(skillPanel, "Clear Malfunction", 85, out clearMalfunctionLabel, 303, 137);
            clearMalfunction.onClick.AddListener(() => input.RequestMagazineAction(MagazineAction.Repair));
            clearMalfunction.gameObject.SetActive(false);
            trainingTooltipPanel = CreatePanel("Training Tooltip Panel", skillPanel, Vector2.zero,
                new Vector2(0, -6), new Vector2(448, 55));
            trainingTooltipPanel.pivot = new Vector2(0, 1);
            trainingTooltipPanel.GetComponent<Image>().raycastTarget = false;
            trainingTooltip = CreateLabel("Training Tooltip", trainingTooltipPanel, 10, 5, 426);
            PositionTop(trainingTooltip.rectTransform, 10, 5, 426, 45);
            trainingTooltip.fontSize = 13;
            trainingTooltip.raycastTarget = false;
            trainingTooltipPanel.gameObject.SetActive(false);
            skillCue = CreateLabel("Skill visual cue", (RectTransform)canvas, 0, 0, 30);
            skillCue.text = "•";
            skillCue.fontSize = 22;
            skillCue.color = new Color(.65f, 1f, .8f);
            skillCue.raycastTarget = false;
            skillCue.gameObject.SetActive(false);
        }

        private void AddTrainingTooltipEvents(GameObject button)
        {
            var trigger = button.AddComponent<EventTrigger>();
            Bind(EventTriggerType.PointerEnter, () => trainingHovered = true);
            Bind(EventTriggerType.PointerExit, () => trainingHovered = false);
            Bind(EventTriggerType.Select, () => trainingFocused = true);
            Bind(EventTriggerType.Deselect, () => trainingFocused = false);

            void Bind(EventTriggerType type, Action callback)
            {
                var entry = new EventTrigger.Entry { eventID = type };
                entry.callback.AddListener(_ => callback());
                trigger.triggers.Add(entry);
            }
        }

        private void RefreshCombatStats(Combatant actor)
        {
            var profile = actor.AttackProfile;
            combatStats.text = UiText.Get(actor.AtNight ? "CombatStatsNight" : "CombatStatsDay",
                Math.Clamp(profile.Accuracy, 0, 1), Math.Clamp(profile.CriticalChance, 0, 1), profile.CriticalMultiplier);
            var definition = command.AuxiliarySkills ? null : command.ActiveDefinition(GrowthSkill.Q);
            bool show = definition?.IsMarksmanship == true && (trainingHovered || trainingFocused);
            trainingTooltipPanel.gameObject.SetActive(show);
            if (!show) return;
            var bonus = actor.MarksmanshipBonuses;
            trainingTooltip.text = UiText.Get("TrainingTooltip", UiText.Get(definition.LabelKey),
                actor.MarksmanshipRank, bonus.Accuracy * 100, bonus.Critical * 100, bonus.CriticalDamage * 100);
        }

        private void RefreshTraitStatus(TraitRun run, double now)
        {
            string display = "";
            if (run != null)
                foreach (var definition in CommonTraits.Definitions)
                {
                    var trait = definition.Trait;
                    if (!run.Equipped(trait)) continue;
                    string name = UiText.Get(definition.LabelKey);
                    double seconds = run.Seconds(trait, now);
                    string state = trait == CommonTrait.LastStand && run.LastStandUsed ? UiText.Get("TraitUsed", name) :
                        seconds > 0 ? UiText.Get("TraitCooldown", name, Math.Ceiling(seconds)) : name;
                    display = display.Length == 0 ? state : display + " · " + state;
                }
            traitStatus.text = display;
            traitStatus.gameObject.SetActive(display.Length > 0);
            skillPanel.sizeDelta = new Vector2(448, display.Length > 0 ? 168 : 142);
        }

        private void RefreshSkills()
        {
            if (skillPanel == null) return;
            var unit = command.ActiveSkillUnit;
            double now = Time.timeAsDouble;
            Vector3? cue = unit?.SkillOrders?.VisualPoint(now);
            Camera view = Camera.main;
            skillCue.gameObject.SetActive(cue.HasValue && view != null);
            if (cue.HasValue && view != null)
            {
                var screen = view.WorldToScreenPoint(cue.Value + Vector3.up);
                bool visible = screen.z > 0;
                if (visible) skillCue.rectTransform.position = new Vector2(screen.x, screen.y);
                else skillCue.gameObject.SetActive(false);
            }

            if (Time.unscaledTimeAsDouble < nextSkillRefresh) return;
            nextSkillRefresh = Time.unscaledTimeAsDouble + .1;
            skillPanel.gameObject.SetActive(unit != null && command.AcceptsWorldInput);
            if (unit == null) return;
            skillMode.text = UiText.Get(command.AuxiliarySkills ? "SkillAux" : "SkillMain");
            var orders = unit.SkillOrders;
            var actor = unit.GetComponent<Combatant>();
            string magazine = UiText.Get("MagazineCounts", actor.LoadedRounds, actor.GameMagazineCapacity, actor.SpareMagazines);
            var action = actor.CurrentMagazineAction;
            if (action != MagazineAction.None)
                magazine += " · " + UiText.Get(action == MagazineAction.Reload ? "MagazineReloading" : "MagazineRepairing",
                    actor.MagazineActionSeconds(now));
            else if (actor.HasGameMalfunction) magazine += " · " + UiText.Get("MagazineMalfunction");
            magazineStatus.text = magazine;
            RefreshTraitStatus(actor.RunTraits, now);
            RefreshCombatStats(actor);
            clearMalfunction.gameObject.SetActive(actor.HasGameMalfunction);
            clearMalfunction.interactable = actor.CanRequestMagazineAction(MagazineAction.Repair);
            clearMalfunctionLabel.text = UiText.Get("MagazineClear");

            var result = orders.Result == SkillResult.None ? input.SkillInputResult : orders.Result;
            string status = UiText.Get("Skill" + result);
            if (orders.LastFailure != SkillResult.None && orders.LastFailure != result)
                status += " · " + UiText.Get("SkillLastFailure", UiText.Get("Skill" + orders.LastFailure));
            double networkSeconds = actor.RadioNetworkSeconds(now);
            var leaderAura = actor.ActiveLeaderAura;
            if (leaderAura.Role != null)
                status += " · " + UiText.Get("LeaderAuraStatus", UiText.Role(leaderAura.Role, leaderAura.Role));
            else if (unit.IsLeader && LeaderAura.ForRole(actor.ClassRole).Role != null)
                status += " · " + UiText.Get("LeaderAuraProvides");
            if (networkSeconds > 0) status += " · " + UiText.Get("SkillNetworkRemaining", Math.Ceiling(networkSeconds));
            double firepowerSeconds = actor.FirepowerSeconds(now);
            if (firepowerSeconds > 0) status += " · " + UiText.Get("SkillFirepowerRemaining", Math.Ceiling(firepowerSeconds));
            skillStatus.text = input.AimingSkill ? UiText.Get(input.AimingSupport ? "SkillAimSupport" : "SkillAim") :
                UiText.Get("SkillStatus", UiText.Role(unit.DeploymentMember?.RoleId, unit.DeploymentMember?.RoleLabel ?? unit.name),
                    orders.Pending, status);
            for (int i = 0; i < skillSlots.Length; i++)
            {
                var key = (GrowthSkill)i;
                if (key == GrowthSkill.R && command.AuxiliarySkills)
                {
                    skillSlots[i].text = UiText.Get("MagazineReload");
                    continue;
                }
                var definition = command.ActiveDefinition(key);
                var entry = orders.Read(definition, now);
                if (definition == null)
                {
                    skillSlots[i].text = $"{key} · {UiText.Get("SkillUnsupported")}";
                    continue;
                }
                string label = UiText.Get(definition.LabelKey);
                if (entry.Status == SkillResult.Locked || definition.Passive)
                {
                    string state = UiText.Get(entry.Status == SkillResult.Locked ? "SkillLocked" : "SkillPassive");
                    if (definition == ClassSkills.AmmoManagement && entry.Status != SkillResult.Locked)
                        state = UiText.Get("SkillReloadReduction", Math.Round(actor.ReloadReduction * 100));
                    skillSlots[i].text = $"{key} {label}\n{state}";
                }
                else if (definition == ClassSkills.ReconStealth)
                {
                    string state = !actor.StealthEnabled ? "SkillReconStealthOff" :
                        !actor.IsConcealed(now) ? "SkillReconStealthRecovering" :
                        actor.IsStealthDetected(now) ? "SkillReconStealthDetected" : "SkillReconStealthOn";
                    skillSlots[i].text = $"{key} {label}\n{UiText.Get(state)} · {UiText.Get("SkillRadarRate", ClassSkills.ReconStealthEnergyPerSecond)}";
                }
                else if (definition == ClassSkills.ItemRadar)
                {
                    string state = UiText.Get(actor.ItemRadarActive ? "SkillRadarOn" : "SkillRadarOff");
                    skillSlots[i].text = $"{key} {label}\n{state} · {UiText.Get("SkillRadarRate", actor.ItemRadarEnergyRate)}";
                }
                else
                    skillSlots[i].text = UiText.Get("SkillSlot", key, label, entry.Energy, entry.Charges, entry.Maximum, Math.Ceiling(entry.Seconds));
            }
        }
    }
}
