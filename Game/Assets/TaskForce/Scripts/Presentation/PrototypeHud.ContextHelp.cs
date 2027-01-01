using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace TaskForce.Rts
{
    public sealed partial class PrototypeHud
    {
        private const float HelpPanelHeight = 83;
        private const double SupplyHelpSeconds = 12;
        private readonly ContextHelp contextHelp = new();
        private Text helpText, helpLinkText, helpDismissText;
        private Button helpLink, helpDismiss;
        private double fullHelpUntil, discoveryHelpUntil;
        private Encounter helpEncounter;
        private SquadUnit helpSupplyUnit;
        private (HelpTopic Topic, bool Korean, bool Infected, ShortcutBindings Bindings, int Revision)? helpCaption;

        private void CreateContextHelp()
        {
            helpText = CreateLabel("Context Help Text", weatherRadioPanel, 10, 4, 316);
            PositionTop(helpText.rectTransform, 10, 4, 316, 44);
            helpText.alignment = TextAnchor.UpperLeft;
            helpText.horizontalOverflow = HorizontalWrapMode.Wrap;
            helpText.supportRichText = false;
            helpText.raycastTarget = false;
            helpLink = CreateHudButton(weatherRadioPanel, "Context Help Encyclopedia", 50, out helpLinkText, 10, 176);
            helpLink.onClick.AddListener(OpenHelpEncyclopedia);
            helpDismiss = CreateHudButton(weatherRadioPanel, "Dismiss Context Help", 50, out helpDismissText, 194, 132);
            helpDismiss.onClick.AddListener(() =>
            {
                contextHelp.Dismiss();
                command.GetComponent<FormationPanel>()?.SuppressWorldInputForFrame();
                UnityEngine.EventSystems.EventSystem.current?.SetSelectedGameObject(null);
                HideContextHelpControls();
            });
            HideContextHelpControls();
        }

        private void HideContextHelpControls()
        {
            helpText.gameObject.SetActive(false);
            helpLink.gameObject.SetActive(false);
            helpDismiss.gameObject.SetActive(false);
        }

        private void RecordHelpSupplyResult(SupplyActionResult result)
        {
            TrackHelpEncounter(command.ActiveEncounter);
            if (result == SupplyActionResult.InventoryFull)
            {
                helpSupplyUnit = inspectedUnit;
                fullHelpUntil = Time.unscaledTimeAsDouble + SupplyHelpSeconds;
            }
            if (result == SupplyActionResult.Collected)
            {
                fullHelpUntil = 0;
                discoveryHelpUntil = Time.unscaledTimeAsDouble + SupplyHelpSeconds;
            }
        }

        private void TrackHelpEncounter(Encounter encounter)
        {
            if (helpEncounter == encounter) return;
            fullHelpUntil = discoveryHelpUntil = 0;
            helpSupplyUnit = null;
            helpEncounter = encounter;
            contextHelp.Dismiss();
        }

        private bool RefreshContextHelp(Encounter encounter, bool higherPriority)
        {
            TrackHelpEncounter(encounter);
            bool selected = selection.Selected.Count > 0 && inspectedUnit != null && healthSubject != null && healthSubject.CurrentHealth > 0;
            bool blocked = higherPriority || encounter?.Evacuation == null || encounter.MatchEnded ||
                !command.HasMapSettlement || Time.timeScale <= 0 ||
                command.GetComponent<FormationPanel>()?.BlocksWorldInput == true ||
                (selected && healthSubject.ActionBlocked);
            double now = Time.unscaledTimeAsDouble;
            var available = HelpTopic.None;
            bool infected = selected && healthSubject.IsInfected;
            if (!blocked)
            {
                if (encounter.Evacuation.CanBoard) available |= HelpTopic.Rescue;
                if (now < discoveryHelpUntil) available |= HelpTopic.Discovery;
                if (selected)
                {
                    available |= HelpTopic.Selection;
                    if (now < fullHelpUntil && helpSupplyUnit == inspectedUnit) available |= HelpTopic.InventoryFull;
                    if (inventorySubject?.Overload > 0) available |= HelpTopic.Overload;
                    if (encounter.IsProductionSurvival && !command.QaRolePreview &&
                        encounter.Evacuation.Phase == EvacuationPhase.Hidden &&
                        inspectedUnit.Progression?.SkillPoints > 0 &&
                        command.TryGetInvestmentTarget(inspectedUnit, out _) && !(detailsOpen && growthOpen && growthSkills))
                        available |= HelpTopic.Unspent;
                    if (infected || healthSubject.CanTreat(InjuryTreatment.FirstAidItem)) available |= HelpTopic.Injury;
                }
            }

            var topic = contextHelp.Update(command.Display, available, blocked, now);
            bool visible = topic != HelpTopic.None;
            bool related = topic is HelpTopic.Selection or HelpTopic.Discovery or HelpTopic.Injury or HelpTopic.Overload;
            helpText.gameObject.SetActive(visible);
            helpDismiss.gameObject.SetActive(visible);
            helpLink.gameObject.SetActive(related);
            if (!visible) return false;
            var keys = command.Display.Shortcuts;
            var caption = (topic, UiText.IsKorean, infected, keys, keys.Revision);
            if (caption == helpCaption) return true;
            helpCaption = caption;
            helpText.font = helpLinkText.font = helpDismissText.font = UiText.DisplayFont;
            helpText.text = topic switch
            {
                HelpTopic.Selection => UiText.Get("HelpSelection", keys.KeyLabel(ShortcutAction.WorldCommand), keys.KeyLabel(ShortcutAction.QueueModifier)),
                HelpTopic.Rescue => UiText.Get("HelpRescue", keys.KeyLabel(ShortcutAction.WorldCommand)),
                HelpTopic.Unspent => keys[ShortcutAction.SkillInvestment] == Key.None
                    ? UiText.Get("HelpUnspentMenu")
                    : UiText.Get("HelpUnspent", keys.KeyLabel(ShortcutAction.SkillInvestment)),
                HelpTopic.Injury => UiText.Get(infected ? "HelpInfection" : "HelpInjury"),
                _ => UiText.Get("Help" + topic)
            };
            helpLinkText.text = UiText.Get("EncyclopediaTitle");
            helpDismissText.text = UiText.Get("HelpDismiss");
            return true;
        }

        private void OpenHelpEncyclopedia()
        {
            var supplies = command.EncyclopediaEquipment.Supplies;
            string itemId = contextHelp.Current switch
            {
                HelpTopic.Overload => ItemDefinition.Magazine.Id,
                HelpTopic.Injury => ItemDefinition.ForSupply(healthSubject?.IsInfected == true
                    ? supplies?.infectionCure : supplies?.treatment)?.Id,
                _ => null
            };
            if (command.GetComponent<FormationPanel>()?.OpenContextEncyclopedia(itemId) != true) return;
            contextHelp.Dismiss();
            HideContextHelpControls();
        }
    }
}
