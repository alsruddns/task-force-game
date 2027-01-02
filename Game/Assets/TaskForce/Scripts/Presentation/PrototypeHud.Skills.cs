using System;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace TaskForce.Rts
{
    public sealed partial class PrototypeHud
    {
        private RectTransform skillPanel, companionPicker;
        private Text companionHeader, companionCooldown, repairChoice, cargoChoice, cancelCompanionChoice;
        private RectTransform sniperModePicker;
        private Text sniperModeHeader;
        private readonly Text[] sniperModeChoices = new Text[4];
        private Text skillMode, skillStatus, skillCue, magazineStatus, clearMalfunctionLabel;
        private Button clearMalfunction;
        private Text traitStatus, combatStats, supportStatStatus, trainingTooltip;
        private RectTransform trainingTooltipPanel;
        private GrowthSkill? tooltipHovered, tooltipFocused;
        private int? hoveredAuraBadge;
        private readonly Text[] skillSlots = new Text[4];
        private readonly Text[] skillDamageBadges = new Text[4];
        private readonly Text[] receivedAuraBadges = new Text[ReceivedAuraIcons.Badges.Length];
        private double nextSkillRefresh;
        private SquadUnit previousSkillStatusUnit;

        private void CreateSkillPanel(Transform canvas)
        {
            if (!command.IsMapPreview) return;
            skillPanel = CreatePanel("Skills Panel", canvas, new Vector2(.5f, 1), new Vector2(0, -13), new Vector2(448, 142));
            var toggle = CreateHudButton(skillPanel, "Toggle Skills", 6, out skillMode, 8, 110);
            AddSkillTooltipEvents(toggle.gameObject, GrowthSkill.Training);
            toggle.onClick.AddListener(() =>
            {
                if (SkillInvestmentOpen) InvestFromSkillPanel(GrowthSkill.Training);
                else input.ToggleSkillPanel();
            });
            skillStatus = CreateLabel("Skill Status", skillPanel, 125, 8, 315);
            PositionTop(skillStatus.rectTransform, 125, 8, 315, 32);
            for (int i = 0; i < receivedAuraBadges.Length; i++)
            {
                var icon = ReceivedAuraIcons.Badges[i];
                var badge = CreateLabel(icon.LabelKey, skillPanel, 12, 137, 44);
                badge.text = icon.Badge;
                badge.fontSize = 10;
                badge.resizeTextForBestFit = true;
                badge.resizeTextMinSize = 7;
                badge.resizeTextMaxSize = 10;
                badge.fontStyle = FontStyle.Bold;
                badge.alignment = TextAnchor.MiddleCenter;
                badge.raycastTarget = true;
                badge.gameObject.SetActive(false);
                receivedAuraBadges[i] = badge;
                AddAuraBadgeEvents(badge, i);
            }
            CreateCompanionWorkPanel();
            for (int i = 0; i < skillSlots.Length; i++)
            {
                var slot = (GrowthSkill)i;
                var button = CreateHudButton(skillPanel, "Skill " + slot, 41, out skillSlots[i], 8 + 109 * i, 104);
                PositionTop((RectTransform)button.transform, 8 + 109 * i, 41, 104, 41);
                PositionTop(skillSlots[i].rectTransform, 5, 3, 94, 36);
                skillSlots[i].fontSize = 12;
                skillSlots[i].horizontalOverflow = HorizontalWrapMode.Wrap;
                skillDamageBadges[i] = CreateDamageBadge((RectTransform)button.transform);
                AddSkillTooltipEvents(button.gameObject, slot);
                button.onClick.AddListener(() =>
                {
                    if (SkillInvestmentOpen) { InvestFromSkillPanel(slot); return; }
                    input.PressSkill(slot, input.QueueModifierHeld);
                });
            }
            magazineStatus = CreateLabel("Magazine Status", skillPanel, 12, 88, 295);
            magazineStatus.fontSize = 12;
            combatStats = CreateLabel("Combat Stats", skillPanel, 12, 115, 420);
            combatStats.fontSize = 12;
            supportStatStatus = CreateLabel("Support stat status", skillPanel, 12, 133, 420);
            supportStatStatus.fontSize = 12;
            supportStatStatus.gameObject.SetActive(false);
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
            companionPicker = CreatePanel("Support Companion Picker", skillPanel, new Vector2(.5f, 0),
                new Vector2(0, -10), new Vector2(448, 86));
            companionPicker.pivot = new Vector2(.5f, 1);
            companionHeader = CreateLabel("Support Companion Counts", companionPicker, 10, 5, 428);
            companionHeader.fontSize = 13;
            companionCooldown = CreateLabel("Support Companion Cooldown", companionPicker, 10, 25, 428);
            companionCooldown.fontSize = 13;
            var repair = CreateHudButton(companionPicker, "Create Repair Companion", 49, out repairChoice, 8, 155);
            repair.onClick.AddListener(() => input.ChooseEngineerCompanion(EngineerCompanionRole.Repair));
            var cargo = CreateHudButton(companionPicker, "Create Cargo Companion", 49, out cargoChoice, 170, 155);
            cargo.onClick.AddListener(() => input.ChooseEngineerCompanion(EngineerCompanionRole.Cargo));
            var cancel = CreateHudButton(companionPicker, "Cancel Companion Choice", 49, out cancelCompanionChoice, 332, 108);
            cancel.onClick.AddListener(input.CancelEngineerCompanionChoice);
            companionPicker.gameObject.SetActive(false);
            sniperModePicker = CreatePanel("Sniper Mode Picker", skillPanel, new Vector2(.5f, 0),
                new Vector2(0, -10), new Vector2(448, 70));
            sniperModePicker.pivot = new Vector2(.5f, 1);
            sniperModeHeader = CreateLabel("Sniper Mode Header", sniperModePicker, 10, 5, 428);
            sniperModeHeader.fontSize = 13;
            for (int i = 0; i < sniperModeChoices.Length; i++)
            {
                var mode = (SniperSpecialMode)i;
                var choice = CreateHudButton(sniperModePicker, "Sniper Mode " + mode,
                    32, out sniperModeChoices[i], 8 + 109 * i, 104);
                sniperModeChoices[i].fontSize = 12;
                choice.onClick.AddListener(() => input.ChooseSniperMode(mode));
            }
            sniperModePicker.gameObject.SetActive(false);
            skillCue = CreateLabel("Skill visual cue", (RectTransform)canvas, 0, 0, 30);
            skillCue.text = "•";
            skillCue.fontSize = 22;
            skillCue.color = new Color(.65f, 1f, .8f);
            skillCue.raycastTarget = false;
            skillCue.gameObject.SetActive(false);
        }

        private void AddSkillTooltipEvents(GameObject button, GrowthSkill slot, bool investment = false)
        {
            var trigger = button.AddComponent<EventTrigger>();
            Bind(EventTriggerType.PointerEnter, () => SetSlot(ref tooltipHovered, ref growthSkillHovered, enter: true));
            Bind(EventTriggerType.PointerExit, () => SetSlot(ref tooltipHovered, ref growthSkillHovered, enter: false));
            Bind(EventTriggerType.Select, () => SetSlot(ref tooltipFocused, ref growthSkillFocused, enter: true));
            Bind(EventTriggerType.Deselect, () => SetSlot(ref tooltipFocused, ref growthSkillFocused, enter: false));

            void SetSlot(ref GrowthSkill? hud, ref GrowthSkill? growth, bool enter)
            {
                ref GrowthSkill? state = ref (investment ? ref growth : ref hud);
                if (enter) state = slot;
                else if (state == slot) state = null;
                nextSkillRefresh = 0;
                if (SkillInvestmentOpen && inspectedUnit != null)
                    RefreshGrowthSkillTooltip(inspectedUnit.GetComponent<Combatant>());
            }

            void Bind(EventTriggerType type, Action callback)
            {
                var entry = new EventTrigger.Entry { eventID = type };
                entry.callback.AddListener(_ => callback());
                trigger.triggers.Add(entry);
            }
        }

        private void AddAuraBadgeEvents(Text badge, int index)
        {
            var trigger = badge.gameObject.AddComponent<EventTrigger>();
            var enter = new EventTrigger.Entry { eventID = EventTriggerType.PointerEnter };
            var exit = new EventTrigger.Entry { eventID = EventTriggerType.PointerExit };
            enter.callback.AddListener(_ =>
            {
                hoveredAuraBadge = index;
                nextSkillRefresh = 0;
            });
            exit.callback.AddListener(_ =>
            {
                if (hoveredAuraBadge != index) return;
                hoveredAuraBadge = null;
                nextSkillRefresh = 0;
            });
            trigger.triggers.Add(enter);
            trigger.triggers.Add(exit);
        }

        private string ReadHoveredAuraDetails(Combatant actor, double now) =>
            hoveredAuraBadge is int index && receivedAuraBadges[index].isActiveAndEnabled
                ? ReceivedAuraIcons.DescribeMatch(ReceivedAuraIcons.Badges[index], actor, command.ActiveEncounter, now)
                : null;

        private void RefreshCombatStats(Combatant actor, double now)
        {
            var profile = actor.AttackProfile;
            combatStats.text = UiText.Get(actor.AtNight ? "CombatStatsNight" : "CombatStatsDay",
                Math.Clamp(profile.Accuracy, 0, 1), Math.Clamp(profile.CriticalChance, 0, 1), profile.CriticalMultiplier);
            var focus = actor.MarksmanFocusAt(now);
            var mastery = actor.MarksmanMastery;
            var receivedCritical = actor.ReceivedMarksmanAuraAt(now);
            string marksman = focus.Present || mastery.Range > 0 || mastery.Critical > 0 || receivedCritical > 0
                ? UiText.Get("MarksmanStatusStats", focus.range + mastery.Range,
                    focus.fraction * 100, mastery.Critical * 100, receivedCritical * 100) : null;
            var acceleration = actor.GrenadierAccelerationAt(now);
            string accelerationStatus = acceleration.Present
                ? UiText.Get("GrenadierAccelerationStatus", acceleration.fraction * 100, Math.Ceiling(acceleration.remaining)) : null;
            string supportStats = marksman == null ? accelerationStatus :
                accelerationStatus == null ? marksman : marksman + " | " + accelerationStatus;
            var recovery = actor.MortarRecoveryAt(now);
            if (recovery.Present)
            {
                string status = UiText.Get("MortarRecoveryStatus", recovery.fraction * 100, Math.Ceiling(recovery.remaining));
                supportStats = supportStats == null ? status : supportStats + " | " + status;
            }
            int pyroSpeed = actor.PyroTrainingActionSpeedPoints;
            if (pyroSpeed > 0)
            {
                string status = UiText.Get("PyroTrainingSpeedStatus", pyroSpeed);
                supportStats = supportStats == null ? status : supportStats + " | " + status;
            }
            if (actor.MortarTrainingWaitSeconds > 0 || actor.GrenadierTrainingRadiusBonus > 0)
            {
                string status = actor.ClassRole == ClassSkills.MortarRole
                    ? UiText.Get("MortarEquipmentTrainingStatus", actor.MortarTrainingWaitSeconds)
                    : UiText.Get("GrenadierEquipmentTrainingStatus", actor.GrenadierTrainingRadiusBonus);
                supportStats = supportStats == null ? status : supportStats + " | " + status;
            }
            if (actor.LeaderCriticalChanceStatBonus > 0)
            {
                string status = UiText.Get("LeaderCriticalStatStatus", actor.LeaderCriticalChanceStatBonus * 100);
                supportStats = supportStats == null ? status : supportStats + " | " + status;
            }
            if (actor.LeaderMagazineCapacityStatBonus > 0)
            {
                string status = UiText.Get("LeaderMagazineStatStatus", actor.VirtualMagazineCapacityStat,
                    actor.LeaderMagazineCapacityStatBonus);
                supportStats = supportStats == null ? status : supportStats + " | " + status;
            }
            var cartridgeCapacity = actor.CartridgeCapacityStat;
            if (cartridgeCapacity.Bonus > 0)
            {
                string status = UiText.Get("CartridgeCapacityStatStatus", cartridgeCapacity.Capacity, cartridgeCapacity.Bonus);
                supportStats = supportStats == null ? status : supportStats + " | " + status;
            }
            bool showSupportStats = supportStats != null;
            if (supportStatStatus.gameObject.activeSelf != showSupportStats)
            {
                supportStatStatus.gameObject.SetActive(showSupportStats);
                if (detailsOpen) RefreshDetails();
            }
            if (showSupportStats) supportStatStatus.text = supportStats;
            string auraDetails = ReadHoveredAuraDetails(actor, now);
            var slot = auraDetails != null ? null : input.DetailsPreviewSkill?.Investment ?? tooltipHovered ?? tooltipFocused;
            var definition = slot.HasValue ? command.ActiveDefinition(slot.Value) : null;
            string details = auraDetails;
            string statusOverride = null;
            bool expandedDetails = false;
            var progress = actor.InstallationOwner.Progression;
            if (slot == GrowthSkill.Training && !command.AuxiliarySkills && !SkillInvestmentOpen)
                details = FormatTrainingTooltip(actor, progress.SkillRank(GrowthSkill.Training));
            else if (slot.HasValue && definition?.Implemented != true &&
                (definition == null || input.DetailsPreviewSkill != definition))
                details = definition == null ? UiText.Get("SkillTooltipUnlinked")
                    : $"{UiText.Get(definition.LabelKey)} — {UiText.Get("SkillTooltipUnlinked")}";
            else if (definition?.IsMarksmanship == true && definition.TryRank(progress, out _))
            {
                var bonus = actor.MarksmanshipBonuses;
                details = UiText.Get("TrainingTooltip", UiText.Get(definition.LabelKey),
                    actor.MarksmanshipRank, bonus.Accuracy * 100, bonus.Critical * 100, bonus.CriticalDamage * 100);
            }
            else if (definition != null && definition.TryRank(actor.InstallationOwner.Progression, out var rank))
            {
                string label = UiText.Get(definition.LabelKey);
                var orders = actor.InstallationOwner.SkillOrders;
                double cooldown = orders.CooldownFor(definition, rank, now);
                int SupportEnergy() => orders.EnergyCost(definition, rank, now);
                if (definition == SkillCatalog.SelfAid)
                {
                    expandedDetails = true;
                    var state = actor.InstallationOwner.SkillOrders.Read(definition, now);
                    var healing = actor.SelfAidHealingOverride;
                    details = UiText.Get(healing.HasValue ? "FieldMedicSelfAidTooltip" : "SelfAidTooltip",
                        label, actor.SelfAidHealing(rank.Healing), state.Energy, cooldown) + "\n" +
                        SelfAidStatus(actor, state.Status, state.Seconds);
                    if (state.Status == SkillResult.Blocked && state.Seconds > 0)
                        details += " · " + UiText.Get("SelfAidCooldown", Math.Ceiling(state.Seconds));
                }
                else if (definition == ClassSkills.PlasmaProtection)
                {
                    details = UiText.Get("SkillPlasmaShieldTooltip", label, rank.ShieldCapacity, rank.Duration, SupportEnergy(), cooldown);
                    var plasma = actor.ActivePlasmaProtectionAt(now);
                    if (plasma.Shield > 0)
                    {
                        expandedDetails = true;
                        details = UiText.Get("SkillPlasmaShieldActive", plasma.Shield, Math.Ceiling(plasma.Remaining)) + "\n" +
                            UiText.Get("SkillNextUse", details);
                    }
                }
                else if (definition == ClassSkills.InfiltrationMovement)
                    details = label + " · " + UiText.Get("SkillInfiltrationMovementBonus", rank.MovementBonus);
                else if (definition.Id == ClassSkills.MarksmanFocusId)
                    details = UiText.Get("SkillMarksmanFocusTooltip", rank.Range, rank.ActionSpeedBonus * 100,
                        rank.Duration, SupportEnergy(), cooldown);
                else if (definition.Id == ClassSkills.MarksmanAuraId)
                    details = UiText.Get("SkillMarksmanAuraTooltip", rank.AreaRadius, rank.CriticalChanceBonus * 100,
                        rank.Duration, SupportEnergy(), cooldown);
                else if (definition.Id == ClassSkills.MutationFrenzyId)
                    details = UiText.Get("SkillMutationFrenzyTooltip", rank.AreaRadius, rank.AreaEventCount,
                        rank.AreaHealthLoss, SupportEnergy(), cooldown);
                else if (definition.Id == ClassSkills.PyroBurnTrainingId)
                    details = UiText.Get("SkillPyroBurnTrainingTooltip",
                        rank.AreaHealthLoss * (1 + actor.TypedSkillHpBonus(Encounter.PyroFireStatus)), rank.Duration,
                        SkillCatalog.PyroBurnMaximumStacks);
                else if (definition.Id == ClassSkills.PyroReleaseId)
                {
                    var state = orders.Read(definition, now);
                    details = UiText.Get("SkillPyroReleaseTooltip", rank.Range, rank.AreaAngle,
                        rank.AreaHealthLoss * (1 + actor.TypedSkillHpBonus(Encounter.PyroFireStatus)),
                        rank.Energy, state.Charges, rank.Charges, cooldown);
                    if (state.Seconds > 0)
                        details += " · " + UiText.Get("SkillBarricadeNextCharge", Math.Ceiling(state.Seconds));
                }
                else if (definition.Id == ClassSkills.OverchargeId)
                    details = UiText.Get("SkillOverchargeTooltip", rank.Range, rank.AreaWidth, rank.AreaHealthLoss,
                        SupportEnergy(), cooldown);
                else if (definition.Id == ClassSkills.MortarRadiusId)
                    details = UiText.Get("SkillMortarRadiusTooltip", rank.AreaRadiusBonus * 100);
                else if (definition.Id == ClassSkills.MortarRecoveryId)
                    details = UiText.Get("SkillMortarRecoveryTooltip", rank.CooldownProgressBonus * 100,
                        rank.Duration, SupportEnergy(), cooldown);
                else if (definition.Id == ClassSkills.MortarPulseId)
                    details = UiText.Get("SkillMortarPulseTooltip", rank.Range, rank.AreaRadius,
                        rank.AreaHealthLoss * (1 + actor.TypedSkillHpBonus(ClassSkills.MortarAreaStatus)), SupportEnergy(), cooldown);
                else if (definition.Id == ClassSkills.MortarFieldId)
                    details = UiText.Get("SkillMortarFieldTooltip", rank.Range, rank.AreaRadius,
                        rank.AreaHealthLoss * (1 + actor.TypedSkillHpBonus(ClassSkills.MortarAreaStatus)),
                        rank.Tick, rank.Duration, SupportEnergy(), cooldown);
                else if (definition.Id == ClassSkills.GrenadierSequenceId)
                    details = UiText.Get("SkillGrenadierSequenceTooltip", rank.Range, rank.AreaEventCount, rank.AreaRadius,
                        rank.AreaSpacing, rank.Tick, rank.AreaHealthLoss, SupportEnergy(), cooldown);
                else if (definition.Id == ClassSkills.GrenadierSlowAreaId)
                    details = UiText.Get("SkillGrenadierSlowAreaTooltip", rank.Range, rank.AreaRadius,
                        rank.SlowFraction * 100, rank.Duration, SupportEnergy(), cooldown);
                else if (definition.Id == ClassSkills.GrenadierAccelerationId)
                {
                    details = UiText.Get("SkillGrenadierAccelerationTooltip", rank.ActionSpeedBonus * 100,
                        rank.Duration, SupportEnergy(), cooldown);
                    var active = actor.GrenadierAccelerationAt(now);
                    if (active.Present)
                    {
                        expandedDetails = true;
                        details = UiText.Get("GrenadierAccelerationStatus", active.fraction * 100, Math.Ceiling(active.remaining)) +
                            "\n" + UiText.Get("SkillNextUse", details);
                    }
                }
                else if (definition.Id == ClassSkills.PlasmaStormId)
                    details = UiText.Get("SkillPlasmaStormTooltip", rank.Range, rank.AreaRadius,
                        rank.AreaHealthLoss, rank.Tick, rank.Duration, SupportEnergy(), cooldown);
                else if (definition.Id == ClassSkills.InfiltrationFieldId)
                    details = UiText.Get("SkillInfiltrationFieldTooltip", rank.Range, rank.AreaRadius,
                        rank.DirectHealthLoss, rank.AreaHealthLoss, rank.Tick, rank.Duration, SupportEnergy(), cooldown);
                else if (definition.Id == ClassSkills.InfiltrationPhaseId)
                    details = UiText.Get("SkillInfiltrationPhaseTooltip", rank.Range, rank.AreaRadius,
                        rank.AreaHealthLoss, rank.Duration, SupportEnergy(), cooldown);
                else if (definition == ClassSkills.InfiltrationFloorMove)
                    details = UiText.Get("SkillFloorMoveTooltip", label, rank.Range, SupportEnergy(), cooldown);
                else if (definition == ClassSkills.LogisticsSupplyShare)
                {
                    var rules = SkillCatalog.SupplySharing;
                    details = UiText.Get("SkillLogisticsShareDetails", label, UiText.SkillToggleState(actor.SupplyShareEnabled),
                        rules.interval, rules.radius, rules.donorMinimum, rules.recipientMaximum);
                }
                else if (definition.Id == ClassSkills.ResonanceId)
                    details = UiText.Get("SkillResonanceTooltip", UiText.SkillToggleState(actor.ResonanceEnabled), rank.AreaEventCount,
                        SkillCatalog.Resonance.radius, actor.ResonanceFraction * 100, SkillCatalog.Resonance.upkeep);
                else if (definition == ClassSkills.BioProtection)
                {
                    var protection = actor.BioProtectionActive ? actor.ActiveBioProtection : rank.BioProtection;
                    details = UiText.Get("SkillBioProtectionTooltip", label, UiText.SkillToggleState(actor.BioProtectionActive),
                        protection.reduction * 100, protection.upkeep, (1 - protection.moveMultiplier) * 100);
                }
                else if (definition == ClassSkills.RescueAid)
                    details = UiText.Get("SkillRescueAidTooltip", rank.Healing, SupportEnergy(), cooldown, rank.Range);
                else if (definition == ClassSkills.BioAdaptation)
                    details = UiText.Get("SkillBioAdaptationTooltip", label, actor.BioAdaptationRecovery);
                else if (definition == ClassSkills.BioRegeneration)
                {
                    var (rate, remaining) = actor.ActiveBioRegenerationAt(now);
                    details = FormatBioRegeneration(actor, rank, now);
                    if (remaining > 0)
                    {
                        expandedDetails = true;
                        details = UiText.Get("SkillBioRegenerationActive", rate, remaining) + "\n" +
                            UiText.Get("SkillNextUse", details);
                    }
                }
                else if (definition.Id == ClassSkills.PyroMovementId)
                    details = FormatRoutineSupportTooltip(actor, definition, rank, now) + "\n" +
                        FormatPyroStimulantReference(progress.SkillRank(definition.Investment));
                else if (definition.Id == ClassSkills.TrainingBinoculars.Id)
                    details = FormatBinocularsTooltip(definition, rank, SupportEnergy(), cooldown);
                else if (definition == ClassSkills.ReconRadar)
                {
                    expandedDetails = true;
                    var (active, nextExpiry) = command.ActiveEncounter.ReconRadarStatus(actor.InstallationOwner, now);
                    if (active >= Encounter.ReconRadarLimit) statusOverride = UiText.Get("SkillReconRadarCapacity");
                    details = UiText.Get("SkillReconRadarTooltip", label, rank.InstallationHealth, actor.FacilityWorkReach,
                        rank.AreaRadius, rank.Duration, SupportEnergy(), cooldown) + "\n" +
                        UiText.Get("SkillTooltipPreparation", rank.Preparation) + " · " +
                        UiText.Get("SkillReconRadarActive", active, Encounter.ReconRadarLimit);
                    if (active > 0)
                        details += " · " + UiText.Get("SkillReconRadarNextExpiry", Math.Ceiling(nextExpiry));
                }
                else if (definition.Id == ClassSkills.SurveyFacilityId)
                {
                    details = FormatSkillRank(actor, definition, rank, progress.SkillRank(definition.Investment), now);
                    double remaining = command.ActiveEncounter.OwnedSurveyFacilityRemaining(actor.InstallationOwner, now);
                    if (remaining > 0)
                    {
                        expandedDetails = true;
                        details += "\n" + UiText.Get("SkillSurveyOwnedRemaining", Math.Ceiling(remaining));
                        if (orders.Read(definition, now).Status == SkillResult.None)
                            statusOverride = UiText.Get("SkillReconRadarCapacity");
                    }
                }
                else if (definition == ClassSkills.ItemRadar)
                    details = UiText.Get("SkillItemRadarTooltip", label, actor.ItemRadarRadius,
                        UiText.Get(actor.ItemRadarActive ? "SkillRadarOn" : "SkillRadarOff"),
                        UiText.Get("SkillRadarRate", actor.ItemRadarEnergyRate));
                else if (definition == ClassSkills.EngineerBarricade)
                {
                    expandedDetails = true;
                    var state = actor.InstallationOwner.SkillOrders.Read(definition, now);
                    int active = command.ActiveEncounter.SkillBarricadesOwned(actor.InstallationOwner);
                    details = UiText.Get("SkillBarricadeTooltip", label, rank.InstallationHealth, rank.Preparation,
                        actor.FacilityWorkReach) + "\n" +
                        UiText.Get("SkillBarricadeCharges", state.Energy, state.Charges, state.Maximum);
                    if (state.Seconds > 0)
                        details += " · " + UiText.Get("SkillBarricadeNextCharge", Math.Ceiling(state.Seconds));
                    details += "\n" + UiText.Get("SkillBarricadeActive", active, Encounter.BarricadeLimit);
                    if (active >= Encounter.BarricadeLimit)
                        details += " · " + UiText.Get("SkillBarricadeAtLimit");
                }
                else if (definition == ClassSkills.RadioSurvey)
                    details = UiText.Get("SkillRadioSurveyTooltip", label, rank.AreaRadius, rank.Duration,
                        SupportEnergy(), cooldown, UiText.Get("SkillRadioSurveyEffect"));
                else if (definition.Id == ClassSkills.StaticSupportId)
                    details = UiText.Get("SkillStaticSupportTooltip", ClassSkills.StaticSupportRules.DurationAtSkillRank(
                        actor.InstallationOwner.Progression.SkillRank(GrowthSkill.Q)),
                        actor.InstallationOwner.SkillOrders.EnergyCost(definition, rank, now), cooldown) +
                        "\n" + UiText.Get("SkillStaticSupportVisionRadius", rank.AreaRadius);
                else if (definition == ClassSkills.StaticSupportDurationTraining)
                    details = UiText.Get("SkillStaticSupportDurationTooltip", ClassSkills.StaticSupportRules.DurationAtSkillRank(
                        actor.InstallationOwner.Progression.SkillRank(GrowthSkill.Q)) - ClassSkills.StaticSupportRules.duration);
                else if (definition.Id == ClassSkills.TankSupportSummonId)
                    details = UiText.Get("SkillTankSupportSummonTooltip", ClassSkills.TankSupportRules.health,
                        ClassSkills.TankSupportRules.mana, actor.InstallationOwner.SkillOrders.EnergyCost(definition, rank, now), cooldown);
                else if (definition.Id == ClassSkills.TankSupportRepairId)
                {
                    details = UiText.Get("SkillTankSupportRepairTooltip", ClassSkills.TankSupportRules.repair[
                        actor.InstallationOwner.Progression.SkillRank(GrowthSkill.E) - 1], rank.Duration, SupportEnergy(), cooldown);
                    if (!actor.HasTankSupport && orders.Read(definition, now).Status == SkillResult.None)
                        statusOverride = UiText.Get("SkillTankSupportRepairMissing");
                }
                else if (definition == ClassSkills.TankSupportProtection)
                    details = UiText.Get("SkillTankSupportProtectionTooltip", 100 * ClassSkills.TankSupportRules.ProtectionAtSkillRank(
                        actor.InstallationOwner.Progression.SkillRank(GrowthSkill.Q)));
                else if (definition == ClassSkills.DemolitionAreaTraining)
                    details = UiText.Get("SkillDemolitionAreaBonus",
                        rank.PassiveEffectBonus * 100);
                else if (definition == ClassSkills.TankSpecialization)
                    details = UiText.Get("TankSpecializationTooltip", actor.InstallationOwner.Progression.SkillRank(GrowthSkill.R));
                else if (definition == ClassSkills.StaticSupportSpecialization)
                    details = UiText.Get("StaticSupportSpecializationTooltip", actor.InstallationOwner.Progression.SkillRank(GrowthSkill.R));
                else if (definition.Id == ClassSkills.CreatureDisruptionId)
                    details = UiText.Get("SkillCreatureDisruptionTooltip", actor.CreatureDisruptionRadius(rank),
                        rank.Duration, rank.CreatureActionSpeedBonus * 100,
                        actor.InstallationOwner.SkillOrders.EnergyCost(definition, rank, now), cooldown);
                else if (definition.Id == ClassSkills.SupplyScanId)
                    details = UiText.Get("SkillSupplyScanTooltip", rank.AreaRadius, ClassSkills.SupplyScanRules.DurationAtTrainingRank(
                        actor.InstallationOwner.Progression.SkillRank(GrowthSkill.Training)), SupportEnergy(), cooldown);
                else if (definition == ClassSkills.EnergyRecoveryTraining)
                    details = UiText.Get("GrowthEnergyRecoveryBonus", MatchCoreRules.RolePassiveStats(actor.ClassRole,
                        actor.InstallationOwner.Progression.SkillRank(GrowthSkill.Q), 0).EnergyRecovery);
                else if (definition.Id == ClassSkills.RadioNetworkId)
                {
                    details = UiText.Get("SkillRadioNetworkTooltip", label, actor.FacilityWorkReach, rank.AreaRadius,
                        rank.Duration, rank.CooldownReduction * 100, SupportEnergy(), cooldown) + "\n" +
                        UiText.Get("SkillTooltipFacility", rank.InstallationHealth) + " · " +
                        UiText.Get("SkillTooltipPreparation", rank.Preparation);
                    double remaining = command.ActiveEncounter.OwnedRadioNetworkRemaining(actor.InstallationOwner, now);
                    if (remaining > 0)
                    {
                        expandedDetails = true;
                        details += "\n" + UiText.Get("SkillOwnedRadioNetworkRemaining", Math.Ceiling(remaining));
                    }
                }
                else if (definition == ClassSkills.ReconLeap)
                    details = UiText.Get("SkillReconLeapTooltip", label, rank.Range, SupportEnergy(), cooldown);
                else if (definition == ClassSkills.SniperModeSelector)
                    details = UiText.Get("SniperModeTooltip", rank.SlowFraction * 100, rank.Duration,
                        ClassSkills.SniperModeEventMP);
                else if (rank.InstallationPreview is { } preview)
                {
                    expandedDetails = true;
                    string lifetime = preview.PersistsUntilRemoved ? UiText.Get("SkillInstallationUntilRemoved") : string.Empty;
                    var kind = definition == ClassSkills.EngineerAirInstallation
                        ? InstallationKind.EngineerAirFacility : InstallationKind.EngineerGroundFacility;
                    int count = command.ActiveEncounter.EngineerFacilitiesOwned(actor.InstallationOwner, kind);
                    details = UiText.Get("SkillEngineerFacilityPlacement", label, count, preview.SimultaneousLimit,
                        rank.InstallationHealth, preview.ResourceCeiling, actor.FacilityWorkReach, rank.Preparation, SupportEnergy(),
                        cooldown, lifetime, ClassSkills.EngineerFacilityIdleRecovery);
                }
                else if (definition == ClassSkills.CreatureLink)
                {
                    expandedDetails = true;
                    details = UiText.Get("SkillCreatureLinkTooltip", label,
                        Encounter.SkillHealthAmount(rank.AreaHealthLoss, actor.CreatureLinkAreaHpBonus(), gradeBonus: 0),
                        rank.AreaRadius, rank.Energy, rank.Cooldown);
                }
                else if (definition == ClassSkills.MarkerRecovery)
                {
                    expandedDetails = true;
                    details = UiText.Get("SkillMarkerRecoveryTooltip", label, ClassSkills.MarkerRecoveryReach);
                }
                else if (ClassSkills.IsDemolitionPlacement(definition.Id))
                {
                    expandedDetails = true;
                    details = UiText.Get("SkillDemolitionPlacementTooltip", label, rank.Energy,
                        actor.EffectiveCharges(definition, rank.Charges), cooldown,
                        Encounter.SkillHealthAmount(actor.PlacementMarkerBaseHp(rank), actor.CreatureLinkAreaHpBonus(), 0),
                        rank.AreaRadius);
                }
                else if (definition == ClassSkills.RadioAreaSequence)
                {
                    expandedDetails = true;
                    details = UiText.Get("SkillRadioAreaSequenceTooltip", label, rank.AreaRadius, rank.AreaHealthLoss,
                        rank.AreaEventCount, rank.Energy, rank.Cooldown, rank.AreaSpacing, rank.Tick);
                }
                else if (definition == ClassSkills.RifleFocus)
                {
                    expandedDetails = true;
                    details = UiText.Get("SkillRifleFocusTooltip", label, actor.AttackRange, rank.Energy, rank.Cooldown,
                        rank.VirtualInventoryUnits, actor.InstallationOwner.Inventory.ReserveCount);
                }
                else if (definition == ClassSkills.SniperFocusedStatus)
                {
                    expandedDetails = true;
                    details = UiText.Get("SkillSniperFocusedStatusTooltip", label, rank.DirectHealthLoss, rank.Energy,
                        actor.EffectiveCharges(definition, rank.Charges), cooldown, definition.UseLock, actor.AttackRange);
                }
                else if (definition.Id == ClassSkills.SniperVulnerabilityId)
                    details = UiText.Get("SkillSniperVulnerabilityTooltip", label, rank.HealthVulnerability * 100,
                        rank.Duration, rank.Energy, rank.Cooldown, rank.Range);
                else if (definition == ClassSkills.MarksmanRearEffect)
                {
                    expandedDetails = true;
                    details = UiText.Get("SkillMarksmanRearEffectTooltip", label, rank.SecondaryHealthFraction * 100,
                        rank.AreaWidth, rank.Range, ClassSkills.MarksmanRearEffectEnergyPerSecond);
                }
                else if (definition == ClassSkills.MachineIncendiary)
                {
                    expandedDetails = true;
                    details = UiText.Get("SkillMachineSecondaryHealthTooltip", label, rank.AreaRadius,
                        rank.SecondaryHealthFraction * 100, ClassSkills.MachineSecondaryHealthEnergyPerSecond);
                }
                else if (definition == ClassSkills.JavelinAirAreaStatus)
                {
                    expandedDetails = true;
                    details = UiText.Get("SkillJavelinAirAreaTooltip", label, rank.AreaRadius,
                        actor.AreaHealthStatusAmount(rank, GameEffectCategory.Burst), SupportEnergy(), rank.Cooldown, rank.Range);
                }
                else if (definition == ClassSkills.RifleAreaStatus)
                {
                    expandedDetails = true;
                    details = UiText.Get("SkillAreaHealthTooltip", label, rank.AreaRadius, rank.AreaHealthLoss,
                        SupportEnergy(), Math.Round(cooldown, 2));
                }
                else if (definition == ClassSkills.RiotAreaStatus ||
                    definition == ClassSkills.JavelinAreaRocket || definition == ClassSkills.JavelinHeavyAreaStatus)
                {
                    expandedDetails = true;
                    bool javelin = definition == ClassSkills.JavelinAreaRocket || definition == ClassSkills.JavelinHeavyAreaStatus;
                    double amount = javelin ? actor.AreaHealthStatusAmount(rank, GameEffectCategory.Burst) : rank.AreaHealthLoss;
                    details = UiText.Get(rank.Range > 0 ? "SkillLimitedAreaHealthTooltip" : "SkillAreaHealthTooltip",
                        label, rank.AreaRadius, amount, javelin ? SupportEnergy() : rank.Energy, rank.Cooldown, rank.Range);
                }
                else if (definition == ClassSkills.MachineTimedArea)
                {
                    expandedDetails = true;
                    details = UiText.Get("SkillMachineTimedAreaTooltip", label, rank.AreaRadius, rank.Duration,
                        rank.AreaHealthLoss, rank.Energy, rank.Cooldown);
                }
                else if (definition.Id == ClassSkills.RiotStunAreaId)
                    details = UiText.Get("SkillRiotStunAreaTooltip", label, rank.AreaRadius, rank.Duration,
                        rank.Energy, rank.Cooldown, rank.Range);
                else if (definition.Id == ClassSkills.RiotBreakthroughId)
                    details = UiText.Get("SkillRiotBreakthroughTooltip", label, rank.Range, rank.Energy, rank.Cooldown,
                        ClassSkills.RiotBreakthroughWidth, rank.ContactHealthLoss, ClassSkills.RiotBreakthroughStun,
                        ClassSkills.RiotBreakthroughPush);
                else if (definition.Id == ClassSkills.FirstAidId)
                    details = UiText.Get("SkillMedicAidTooltip", label,
                        actor.SkillTreatmentHealing(rank.Healing), SupportEnergy(), cooldown);
                else if (definition.Id == ClassSkills.InfectionTreatmentId)
                    details = UiText.Get("SkillMedicRecoveryTooltip", label, actor.MedicRecoveryTuning(rank).rate, rank.Duration,
                        SupportEnergy(), cooldown);
                else if (definition.Id == ClassSkills.ResurrectionId)
                    details = UiText.Get("SkillMedicReviveTooltip", label, rank.RevivalPercent, rank.Preparation,
                        SupportEnergy(), cooldown);
                else if (definition.Id is ClassSkills.RifleStimulantId or ClassSkills.MedicStimulantId || ClassSkills.IsSupplyDelivery(definition.Id))
                {
                    expandedDetails = ClassSkills.IsSupplyDelivery(definition.Id);
                    details = FormatRoutineSupportTooltip(actor, definition, rank, now);
                }

                if (details != null && rank.Range > 0 && (definition.Id is ClassSkills.FirstAidId or
                    ClassSkills.InfectionTreatmentId or ClassSkills.ResurrectionId))
                {
                    details += "\n" + UiText.Get("RangePreviewSkill", rank.Range);
                    expandedDetails = true;
                }

                details ??= FormatSkillRank(actor, definition, rank, progress.SkillRank(definition.Investment), now);
                if (!definition.Implemented)
                    details = UiText.Get("SkillTooltipUnlinked") + "\n" + details;
                else
                {
                    if (!definition.Passive && definition != SkillCatalog.SelfAid)
                    {
                        var runtime = orders.Read(definition, now);
                        SkillResult status = SkillDisplayStatus(actor, definition, runtime.Status);
                        details += "\n" + (statusOverride ?? FormatSkillStatus(status, runtime.Seconds));
                    }
                    int currentRank = definition == ClassSkills.RescueAid ? SurvivalObjectiveRules.RescueAidLevel
                        : progress.SkillRank(definition.Investment);
                    details = UiText.Get("SkillTooltipCurrent", currentRank) + "\n" + details;
                }
            }
            else if (definition != null)
                details = UiText.Get(definition.LabelKey) + " — " + UiText.Get("SkillTooltipUnlearned");
            string damageTooltip = UiText.DamageTooltip(definition?.DamageClassification.Type);
            if (details != null && ClassSkills.UsesGiantSlayer(definition?.Id) && actor.GiantSlayerTuning().fraction > 0)
            {
                details += "\n" + ApprovedCommonTraits.Find(CommonTrait.GiantSlayer).Details(UiText.IsKorean);
            }
            details = UiText.AppendDamageTooltip(details, damageTooltip);
            trainingTooltipPanel.gameObject.SetActive(details != null && !SkillInvestmentOpen &&
                !input.ChoosingEngineerCompanion && !input.ChoosingSniperMode && !companionWorkPanel.gameObject.activeSelf);
            if (details == null) return;
            trainingTooltip.text = details;
            float height = Mathf.Max(expandedDetails ? 61 : 45, trainingTooltip.preferredHeight);
            trainingTooltipPanel.sizeDelta = new Vector2(448, height + 10);
            trainingTooltip.rectTransform.sizeDelta = new Vector2(426, height);
        }

        private static SkillResult SkillDisplayStatus(Combatant actor, SkillDefinition definition, SkillResult status) =>
            status == SkillResult.None && definition.Id == ClassSkills.BioRegenerationId && actor.CurrentHealth >= actor.Maximum
                ? SkillResult.NoBenefit : status;

        private static string FormatSkillStatus(SkillResult status, double seconds)
        {
            string label = UiText.Get("Skill" + status);
            return seconds > 0 ? UiText.Get("SkillTooltipTimer", label, Math.Ceiling(seconds)) : label;
        }

        internal static string FormatLogisticsExpertise(int level)
        {
            var (reserve, stack) = SupplyTrainingRules.Bonuses(level);
            return UiText.Get("SkillLogisticsExpertiseTooltip", reserve, stack);
        }

        private static string FormatSkillRank(Combatant actor, SkillDefinition definition, SkillRankData rank, int level, double now)
        {
            if (definition == ClassSkills.SurveyEnergyTraining)
                return UiText.Get("SkillSurveyEnergyTrainingTooltip", ClassSkills.SurveyFacilityRules.DiscountAtSkillRank(level));
            if (definition.Id is ClassSkills.SurveyFacilityId or ClassSkills.ManaPracticeId)
            {
                var orders = actor.InstallationOwner.SkillOrders;
                int energy = orders.EnergyCost(definition, rank, now);
                double cooldown = orders.CooldownFor(definition, rank, now);
                return definition.Id == ClassSkills.SurveyFacilityId
                    ? UiText.Get("SkillSurveyFacilityTooltip", rank.InstallationHealth, actor.FacilityWorkReach,
                        rank.Preparation, rank.Duration, energy, cooldown) + "\n" +
                        UiText.Get("SkillSurveyConcealmentRadius", rank.AreaRadius)
                    : UiText.Get("SkillManaPracticeTooltip", rank.ManaReduction, rank.AreaRadius, energy, cooldown);
            }
            if (definition == ClassSkills.LogisticsLoadTraining) return FormatLogisticsExpertise(level);
            if (definition == ClassSkills.InstallationRepair) return FormatInstallationRepair(actor);
            if (definition == ClassSkills.BioAdaptation)
                return UiText.Get("SkillBioAdaptationTooltip", UiText.Get(definition.LabelKey),
                    MatchCoreRules.RolePassiveStats(actor.ClassRole, level, 0).HealthRecovery);
            if (definition == ClassSkills.BioRegeneration) return FormatBioRegeneration(actor, rank, now);
            if (definition == ClassSkills.BioProtection) return FormatBioProtection(rank.BioProtection);
            if (definition == ClassSkills.ItemRadar)
                return UiText.Get("SkillTooltipRadius", rank.AreaRadius) + " · " +
                    UiText.Get("SkillRadarRate", actor.ItemRadarEnergyRate);
            var details = new System.Collections.Generic.List<string>();
            if (!definition.Passive)
            {
                var orders = actor.InstallationOwner.SkillOrders;
                Add("SkillTooltipMp", orders.EnergyCost(definition, rank, now), showZero: true);
                Add("SkillTooltipCd", orders.CooldownFor(definition, rank, now));
                int charges = actor.EffectiveCharges(definition, rank.Charges);
                if (charges > 1) Add("SkillTooltipCharges", charges);
            }
            else details.Add(UiText.Get("SkillPassive"));
            Add("SkillTooltipDuration", definition.Id == ClassSkills.SupplyScanId
                ? ClassSkills.SupplyScanRules.DurationAtTrainingRank(actor.InstallationOwner.Progression.SkillRank(GrowthSkill.Training))
                : rank.Duration);
            Add("SkillTooltipPreparation", rank.Preparation);
            Add("SkillTooltipDelay", rank.Delay);
            if (UnitCommand.IsFacilityApproach(definition)) Add("SkillTooltipWorkReach", actor.FacilityWorkReach);
            else Add("SkillTooltipRange", rank.Range);
            Add("SkillTooltipRadius", rank.AreaRadius);
            if (definition == ClassSkills.ReconRadar) Add("SkillTooltipFacilityLimit", Encounter.ReconRadarLimit);
            if (definition.Id == ClassSkills.RadioNetworkId) Add("SkillTooltipCooldownReduction", rank.CooldownReduction * 100);
            Add("SkillTooltipHeal", definition == SkillCatalog.SelfAid
                ? actor.SelfAidHealing(rank.Healing)
                : actor.SkillTreatmentHealing(rank.Healing));
            Add("SkillTooltipRecovery", definition.Id == ClassSkills.InfectionTreatmentId
                ? actor.MedicRecoveryTuning(rank).rate : rank.HealthRecovery);
            Add("SkillTooltipRevival", rank.RevivalPercent);
            Add("SkillTooltipShield", rank.ShieldCapacity);
            Add("SkillTooltipFacility", rank.InstallationHealth);
            Add("SkillTooltipMove", rank.MovementBonus);
            Add("SkillTooltipSlow", rank.SlowFraction * 100d);
            Add("SkillTooltipAccuracy", rank.AccuracyBonus * 100d);
            Add("SkillTooltipCritical", rank.CriticalChanceBonus * 100d);
            Add("SkillTooltipCriticalAmount", rank.CriticalDamageBonus * 100d);
            Add("SkillTooltipPower", rank.PassiveEffectBonus * 100d);
            if (definition.Passive || definition == ClassSkills.Firepower)
                Add("SkillBasicAttackBonus", rank.AttackBonus * 100d);
            Add("SkillTooltipEvents", rank.AreaEventCount);
            Add("SkillTooltipGameHp", Math.Max(rank.DirectHealthLoss, Math.Max(rank.AreaHealthLoss, rank.ContactHealthLoss)));
            Add("SkillTooltipGameMp", rank.ManaReduction);
            if (definition.Id == ClassSkills.PyroMovementId) details.Add(FormatPyroStimulantReference(level));
            return string.Join(" · ", details);

            void Add(string key, double value, bool showZero = false)
            {
                if (value != 0 || showZero) details.Add(UiText.Get(key, value));
            }
        }

        private static string FormatBioRegeneration(Combatant actor, SkillRankData rank, double now)
        {
            var definition = ClassSkills.BioRegeneration;
            var orders = actor.InstallationOwner.SkillOrders;
            return UiText.Get("SkillBioRegenerationTooltip", UiText.Get(definition.LabelKey),
                actor.BioRegenerationTotal(rank), rank.Duration, orders.EnergyCost(definition, rank, now),
                orders.CooldownFor(definition, rank, now));
        }

        private static string FormatBioProtection(BioProtectionTuning protection) =>
            UiText.Get("SkillBioProtectionEffects", protection.reduction * 100, protection.upkeep,
                (1 - protection.moveMultiplier) * 100);

        private static string FormatInstallationRepair(Combatant subject) =>
            UiText.Get("SkillInstallationRepairRates", Encounter.InstallationRepairHealthPerSecond,
                Encounter.InstallationRepairEnergyPerSecond, subject.FacilityWorkReach);

        private static string FormatPyroStimulantReference(int rank) =>
            UiText.Get("SkillPyroStimulantIntervalReference", ClassSkills.StimulantIntervalReference(rank));

        private static string FormatBinocularsTooltip(SkillDefinition definition, SkillRankData rank, int energy, double cooldown) =>
            UiText.Get("SkillBinocularsTooltip", UiText.Get(definition.LabelKey), rank.Range, rank.AreaRadius,
                rank.Duration, energy, cooldown);

        internal static string FormatRoutineSupportTooltip(Combatant actor, SkillDefinition definition,
            SkillRankData rank, double now)
        {
            string label = UiText.Get(definition.LabelKey);
            var orders = actor.InstallationOwner.SkillOrders;
            int energy = orders.EnergyCost(definition, rank, now);
            double cooldown = orders.CooldownFor(definition, rank, now);
            if (ClassSkills.IsSupplyDelivery(definition.Id))
            {
                string detail;
                if (definition.Id == ClassSkills.LogisticsGearSupplyId)
                {
                    var weights = SkillCatalog.LogisticsGearWeights;
                    double total = (double)weights.catalog + weights.armor + weights.parts;
                    detail = UiText.Get("SkillLogisticsGearTooltip", label, rank.Range, rank.Preparation, energy, cooldown,
                        weights.catalog / total, weights.armor / total, weights.parts / total);
                }
                else
                    detail = ClassSkills.IsLogisticsConsumable(definition.Id)
                        ? UiText.Get("SkillLogisticsSupplyTooltip", label, LogisticsSupplyBundle.Count(definition.Investment),
                            rank.Range, rank.Preparation, energy, cooldown)
                        : UiText.Get("SkillRadioSupplyTooltip", label, rank.Preparation, energy, cooldown);
                if (orders.TrySupplyPreview(now, out _, out double remaining, definition))
                    detail += "\n" + UiText.Get("SkillRadioSupplyCountdown", remaining);
                return detail;
            }

            string movement = UiText.Get("SkillMovementBuffTooltip", label, rank.MovementBonus,
                rank.Duration, energy, cooldown);
            return definition.Id == ClassSkills.MedicStimulantId
                ? movement + " · " + UiText.Get("SkillMovementBuffContact", rank.Range) : movement;
        }

        private void RefreshTraitStatus(TraitRun run, bool critical, double now)
        {
            string display = "";
            if (run != null)
                for (int slot = 0; slot < CommonTraits.Slots; slot++)
                {
                    var trait = run.At(slot);
                    if (trait == CommonTrait.None) continue;
                    string name = ApprovedCommonTraits.Find(trait)?.Title(UiText.IsKorean) ??
                        UiText.Get(CommonTraits.Find(trait).LabelKey);
                    string state = UiText.TraitRuntimeCaption(run, trait, name, now, critical);
                    display = display.Length == 0 ? state : display + " · " + state;
                }
            traitStatus.text = display;
            traitStatus.gameObject.SetActive(display.Length > 0);
            if (matchInventoryDock == null) skillPanel.sizeDelta = new Vector2(448, display.Length > 0 ? 168 : 142);
        }

        private static string SelfAidStatus(Combatant actor, SkillResult status, double seconds)
        {
            if (status == SkillResult.Cooldown) return UiText.Get("SelfAidCooldown", Math.Ceiling(seconds));
            if (status == SkillResult.None && !actor.NeedsSkillTreatment(actor.SelfAidTreatment))
                return UiText.Get("SelfAidNotNeeded");
            return UiText.Get("Skill" + status);
        }

        private void RefreshReceivedAuraIcons(ReceivedAura state)
        {
            float left = matchInventoryDock == null ? 12 : 226;
            for (int i = 0; i < receivedAuraBadges.Length; i++)
            {
                var badge = receivedAuraBadges[i];
                bool visible = (state & ReceivedAuraIcons.Badges[i].Effect) != 0;
                badge.gameObject.SetActive(visible);
                if (!visible)
                {
                    if (hoveredAuraBadge == i) hoveredAuraBadge = null;
                    continue;
                }
                PositionTop(badge.rectTransform, left, matchInventoryDock == null ? 137 : 80,
                    matchInventoryDock == null ? 44 : 21, 14);
                left += matchInventoryDock == null ? 44 : 21;
            }
            if (matchInventoryDock != null) return;
            if (state == ReceivedAura.None)
            {
                PositionTop(traitStatus.rectTransform, 12, 139, 422, 20);
                return;
            }
            PositionTop(traitStatus.rectTransform, 12, 154, 422, 20);
            skillPanel.sizeDelta += new Vector2(0, 15);
        }

        internal static string ManaPracticeStatus(Encounter encounter, SquadUnit unit)
        {
            if (!encounter.IsolatedRoleRoster || unit.DeploymentMember?.RoleId != DevelopmentRoleCatalog.ElectronicWarfareRoleId)
                return null;
            var (count, current, maximum) = encounter.ManaPracticeStatus(unit.transform.position,
                ClassSkills.SurveyFacilityRules.manaExercise.radius);
            return count > 0 ? UiText.Get("SkillManaPracticeStatus", count, current, maximum) : null;
        }

        internal static string OwnedSupportStatus(Encounter encounter, SquadUnit unit, double now)
        {
            if (encounter.TankSupportFor(unit) is { } tank) return TankSupportStatus(tank, now);
            double remaining = encounter.StaticSupportRemaining(unit, now);
            return remaining > 0 ? UiText.Get("SkillStaticSupportRemaining", Math.Ceiling(remaining)) : null;
        }

        private void RefreshSkills()
        {
            if (skillPanel == null) return;
            var unit = command.ActiveSkillUnit;
            double now = Time.timeAsDouble;
            Vector3? cue = unit != null ? command.ActiveEncounter?.VisibleCreatureLinkPoint(unit) : null;
            cue ??= unit?.SkillOrders?.VisualPoint(now);
            Camera view = Camera.main;
            skillCue.gameObject.SetActive(cue.HasValue && view != null);
            if (cue.HasValue && view != null)
            {
                var screen = view.WorldToScreenPoint(cue.Value + Vector3.up);
                bool visible = screen.z > 0;
                if (visible) skillCue.rectTransform.position = new Vector2(screen.x, screen.y);
                else skillCue.gameObject.SetActive(false);
            }

            bool visibleNow = unit != null && command.AcceptsWorldInput;
            if (skillPanel.gameObject.activeSelf != visibleNow) skillPanel.gameObject.SetActive(visibleNow);
            if (!visibleNow)
            {
                if (previousSkillStatusUnit != null) RefreshReceivedAuraIcons(ReceivedAura.None);
                previousSkillStatusUnit = null;
                return;
            }
            if (unit == previousSkillStatusUnit && Time.unscaledTimeAsDouble < nextSkillRefresh) return;
            previousSkillStatusUnit = unit;
            nextSkillRefresh = Time.unscaledTimeAsDouble + .1;
            RefreshCompanionWorkPanel();
            skillMode.text = UiText.Get(command.AuxiliarySkills ? "SkillAux" : "SkillMain",
                command.Display.Shortcuts.KeyLabel(ShortcutAction.SkillTraining));
            var orders = unit.SkillOrders;
            var actor = unit.GetComponent<Combatant>();
            if (unit == inspectedUnit && growthSkillTooltipPanel?.gameObject.activeInHierarchy == true &&
                actor.SkillCooldownFactorAt(now) != growthSkillTooltipCooldownFactor)
                RefreshGrowthSkillTooltip(actor);
            sniperModePicker.gameObject.SetActive(input.ChoosingSniperMode);
            if (input.ChoosingSniperMode)
            {
                sniperModeHeader.text = UiText.Get("SniperModeHeader", ClassSkills.SniperModeEventMP);
                for (int i = 0; i < sniperModeChoices.Length; i++)
                    sniperModeChoices[i].text = UiText.Get(ClassSkills.SniperModeLabel((SniperSpecialMode)i));
            }
            companionPicker.gameObject.SetActive(input.ChoosingEngineerCompanion);
            if (input.ChoosingEngineerCompanion)
            {
                var population = command.ActiveEncounter.SupportCompanionPopulation(unit);
                var skill = ClassSkills.EngineerCompanion;
                var recharge = orders.Read(skill, now);
                companionHeader.text = UiText.Get("SkillCompanionCounts", population.Repair + population.Cargo,
                    population.Limit, recharge.Charges, recharge.Maximum, recharge.Energy);
                companionCooldown.text = skill.TryRank(unit.Progression, out var rank)
                    ? UiText.Get("SkillTooltipCd", orders.CooldownFor(skill, rank, now)) : string.Empty;
                repairChoice.text = UiText.Get("SkillCompanionRepair", population.Repair, Encounter.SupportCompanionRoleLimit);
                cargoChoice.text = UiText.Get("SkillCompanionCargo", population.Cargo, Encounter.SupportCompanionRoleLimit);
                cancelCompanionChoice.text = UiText.Get("SkillCompanionCancel");
            }
            string magazine = UiText.Get("MagazineCounts", actor.LoadedRounds, actor.GameMagazineCapacity, actor.SpareMagazines);
            var action = actor.CurrentMagazineAction;
            if (action != MagazineAction.None)
                magazine += " · " + UiText.Get(action == MagazineAction.Reload ? "MagazineReloading" : "MagazineRepairing",
                    actor.MagazineActionSeconds(now));
            else if (actor.HasGameMalfunction) magazine += " · " + UiText.Get("MagazineRecoveryCountdown", actor.GameMalfunctionSeconds(now));
            if (matchInventoryDock == null) magazineStatus.text = magazine;
            else
            {
                magazineStatus.text = UiText.Get("HudDockAmmo", actor.LoadedRounds, actor.SpareMagazines);
                dockMagazineDetail.text = magazine;
            }
            RefreshTraitStatus(actor.RunTraits, actor.ActionBlocked, now);
            RefreshReceivedAuraIcons(ReceivedAuraIcons.ReadMatch(actor, unit.Navigation, command.ActiveEncounter, now));
            RefreshCombatStats(actor, now);
            clearMalfunction.gameObject.SetActive(actor.HasGameMalfunction);
            clearMalfunction.interactable = actor.CanRequestMagazineAction(MagazineAction.Repair);
            clearMalfunctionLabel.text = UiText.Get("MagazineClear");

            var result = input.CompanionChoiceResultFor(unit) ??
                (orders.Result == SkillResult.None ? input.SkillInputResult : orders.Result);
            if (!actor.ActiveSkillSuppressed && result == SkillResult.Silenced) result = SkillResult.None;
            string status = UiText.Get("Skill" + result);
            if (actor.IsProne)
            {
                double ghillieRemaining = actor.GhillieRecoveryRemaining(now);
                if (ghillieRemaining > 0)
                    status += " \u00b7 " + UiText.Get("SkillGhillieRecovery", Math.Ceiling(ghillieRemaining));
                else if (actor.GhillieSuitActive(now))
                    status += " \u00b7 " + UiText.Get("SkillGhillieActive");
            }
            var terrain = command.ActiveEncounter.TerrainContaminationAt(unit.transform.position);
            if (terrain.Value > 0)
                status += " · " + UiText.Get("TerrainContaminationStatus", terrain.Value,
                    UiText.Get("TerrainContaminationTier" + terrain.Tier), terrain.HealthLossPerSecond, terrain.MovementSlow * 100);
            if (actor.ActiveSkillSuppressed && result != SkillResult.Silenced)
                status += " · " + UiText.Get("SkillSilenced");
            double surveyRemaining = actor.ClassRole == ClassSkills.Radio ?
                command.ActiveEncounter.RadioSurveyRemaining(unit, now) : 0;
            if (surveyRemaining > 0)
                status += " · " + UiText.Get("SkillRadioSurveyRemaining", Math.Ceiling(surveyRemaining));
            double scanRemaining = command.ActiveEncounter.SupplyScanRemaining(unit, now);
            if (scanRemaining > 0)
                status += " · " + UiText.Get("SkillRadioSurveyRemaining", Math.Ceiling(scanRemaining));
            string practiceStatus = ManaPracticeStatus(command.ActiveEncounter, unit);
            if (practiceStatus != null)
                status += " · " + practiceStatus;
            string supportStatus = OwnedSupportStatus(command.ActiveEncounter, unit, now);
            if (supportStatus != null)
                status += " · " + supportStatus;
            if (orders.LastFailure != SkillResult.None && orders.LastFailure != result &&
                orders.LastFailure != SkillResult.Silenced)
                status += " · " + UiText.Get("SkillLastFailure", UiText.Get("Skill" + orders.LastFailure));
            var network = actor.RadioNetworkEffectAt(now);
            var leaderAura = actor.ActiveLeaderAura;
            if (leaderAura.Role != null)
                status += " · " + UiText.Get("LeaderAuraStatus", UiText.Role(leaderAura.Role, leaderAura.Role));
            else if (unit.IsLeader && (command.ActiveEncounter.IsolatedRoleRoster
                ? LeaderAura.ForDevelopmentRole(actor.ClassRole) : LeaderAura.ForRole(actor.ClassRole)).Role != null)
                status += " · " + UiText.Get("LeaderAuraProvides");
            if (actor.ReloadReduction > 0)
                status += " · " + UiText.Get("SkillVeteran", Math.Round(actor.ReloadReduction * 100));
            double actionLock = actor.GameActionLockRemaining(now);
            if (actionLock > 0) status += " · " + UiText.Get("SkillGameActionLock", actionLock);
            if (actor.ImmuneToGameInfection) status += " · " + UiText.Get("SkillGameInfectionImmunity");
            var medicRecovery = actor.MedicRecoveryAt(now);
            if (medicRecovery.Rate > 0)
                status += " · " + UiText.Get(actor.NaturalHealthRecoveryBlocked ? "SkillMedicRecoveryPaused" : "SkillMedicRecoveryActive",
                    medicRecovery.Rate, Math.Ceiling(medicRecovery.Remaining));
            var stimulantMovement = actor.StimulantMovementAt(now);
            if (stimulantMovement.Remaining > 0 && stimulantMovement.Bonus > 0)
                status += " · " + UiText.Get("SkillStimulantMovementActive", stimulantMovement.Bonus,
                    Math.Ceiling(stimulantMovement.Remaining));
            if (network.Remaining > 0)
                status += " · " + UiText.Get("SkillNetworkRemaining", network.Reduction * 100, Math.Ceiling(network.Remaining));
            double firepowerSeconds = actor.FirepowerSeconds(now);
            if (firepowerSeconds > 0) status += " · " + UiText.Get("SkillFirepowerRemaining", Math.Ceiling(firepowerSeconds));
            skillStatus.text = input.AimingSkill ? UiText.Get(input.ChoosingEngineerCompanion ? "SkillCompanionSelect" :
                input.ChoosingSniperMode ? "SniperModeSelect" : input.PreviewingRifleFocus ? "SkillRifleFocusSelect" :
                input.DetailsPreviewSkill != null ? "SkillDetailsPreviewView" :
                input.AimingSupport ? "SkillAimSupport" : "SkillAim") :
                UiText.Get("SkillStatus", UiText.Role(unit.DeploymentMember?.RoleId, unit.DeploymentMember?.RoleLabel ?? unit.name),
                    orders.Pending, status);
            for (int i = 0; i < skillSlots.Length; i++)
            {
                var key = (GrowthSkill)i;
                if (key == GrowthSkill.R && command.AuxiliarySkills)
                {
                    RefreshDamageBadge(skillDamageBadges[i], null);
                    if (matchInventoryDock == null) skillSlots[i].rectTransform.sizeDelta = new Vector2(94, 36);
                    skillSlots[i].text = UiText.Get("MagazineReload");
                    continue;
                }
                var definition = command.ActiveDefinition(key);
                RefreshDamageBadge(skillDamageBadges[i], definition?.DamageClassification.Type);
                if (matchInventoryDock == null)
                    skillSlots[i].rectTransform.sizeDelta = new Vector2(skillDamageBadges[i].gameObject.activeSelf ? 81 : 94, 36);
                else
                {
                    bool badge = skillDamageBadges[i].gameObject.activeSelf;
                    PositionTop(skillSlots[i].rectTransform, 4, badge ? 13 : 3, 54, badge ? 42 : 52);
                }
                var entry = orders.Read(definition, now);
                if (definition == null)
                {
                    skillSlots[i].text = $"{key} · {UiText.Get("SkillUnsupported")}";
                    continue;
                }
                string label = UiText.Get(definition.LabelKey);
                if (!definition.Implemented || entry.Status == SkillResult.Locked || definition.Passive)
                {
                    string state = UiText.Get(!definition.Implemented ? "SkillUnsupported" :
                        entry.Status == SkillResult.Locked ? "SkillLocked" : "SkillPassive");
                    skillSlots[i].text = $"{key} {label}\n{state}";
                }
                else if (entry.Status == SkillResult.Silenced)
                    skillSlots[i].text = $"{key} {label}\n{UiText.Get("SkillSilenced")}";
                else if (definition == ClassSkills.CreatureLink && actor.HasActiveCreatureLink)
                    skillSlots[i].text = $"{key} {label}\n{UiText.Get("SkillCreatureLinkReady")}";
                else if (definition == SkillCatalog.SelfAid)
                    skillSlots[i].text = $"{key} {label}\n{SelfAidStatus(actor, entry.Status, entry.Seconds)}";
                else if (SkillDisplayStatus(actor, definition, entry.Status) == SkillResult.NoBenefit)
                    skillSlots[i].text = $"{key} {label}\n{UiText.Get("SkillNoBenefit")}";
                else if (definition == ClassSkills.LogisticsSupplyShare)
                    skillSlots[i].text = $"{key} {label}\n{UiText.SkillToggleState(actor.SupplyShareEnabled)}";
                else if (definition == ClassSkills.SniperModeSelector)
                    skillSlots[i].text = $"{key} {label}\n{UiText.Get(ClassSkills.SniperModeLabel(actor.SniperMode))}";
                else if (definition == ClassSkills.ReconStealth)
                {
                    string state = !actor.StealthEnabled ? "SkillReconStealthOff" :
                        !actor.IsConcealed(now) ? "SkillReconStealthRecovering" :
                        actor.ClassRole == ClassSkills.Scout && actor.IsStealthDetected(now) ? "SkillReconStealthDetected" : "SkillReconStealthOn";
                    skillSlots[i].text = $"{key} {label}\n{UiText.Get(state)} · {UiText.Get("SkillRadarRate", ClassSkills.ReconStealthEnergyPerSecond)}";
                }
                else if (definition == ClassSkills.MarksmanRearEffect)
                {
                    string state = UiText.SkillToggleState(actor.MarksmanRearEffectActive);
                    skillSlots[i].text = $"{key} {label}\n{state} \u00b7 {UiText.Get("SkillRadarRate", ClassSkills.MarksmanRearEffectEnergyPerSecond)}";
                }
                else if (definition == ClassSkills.MachineIncendiary)
                {
                    string state = UiText.Get(actor.MachineSecondaryHealthActive ? "SkillRadarOn" : "SkillRadarOff");
                    skillSlots[i].text = $"{key} {label}\n{state} · {UiText.Get("SkillRadarRate", ClassSkills.MachineSecondaryHealthEnergyPerSecond)}";
                }
                else if (definition.Id == ClassSkills.ResonanceId)
                {
                    string state = entry.Status == SkillResult.Energy ? "SkillEnergy" :
                        actor.ResonanceEnabled ? "SkillRadarOn" : "SkillRadarOff";
                    skillSlots[i].text = $"{key} {label}\n{UiText.Get(state)} \u00b7 {UiText.Get("SkillRadarRate", SkillCatalog.Resonance.upkeep)}";
                }
                else if (definition == ClassSkills.BioProtection)
                {
                    var protection = actor.BioProtectionActive ? actor.ActiveBioProtection :
                        definition.TryRank(unit.Progression, out var bioRank) ? bioRank.BioProtection : default;
                    string state = UiText.SkillToggleState(actor.BioProtectionActive);
                    skillSlots[i].text = $"{key} {label}\n{state} · {UiText.Get("SkillRadarRate", protection.upkeep)}";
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
