
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace TaskForce.Rts
{
    public sealed partial class PrototypeHud
    {
        private sealed class GrowthRow
        {
            internal Text Description, ActionLabel, DamageBadge;
            internal Button Action;
            internal SquadUnit Unit;
            internal int Rank;
        }

        private RectTransform growthPanel, growthSkillTooltipPanel;
        private Text growthSkillTooltip;
        private GrowthSkill? growthSkillHovered, growthSkillFocused;
        private double growthSkillTooltipCooldownFactor;
        private GrowthPlanPanel growthPlanPanel;
        private Text growthPlanLabel;
        private Text growthToggleLabel, growthPoints, growthNote, growthSelectionHint;
        private bool growthOpen, growthSkills, attributeInvestmentOnly;
        private Button attributeInvestmentButton;
        private int growthInvestmentSelectionChangedOn = -1;
        private readonly GrowthRow[] attributeRows = new GrowthRow[GrowthInvestment.AttributeCount];
        private readonly GrowthRow[] skillRows = new GrowthRow[GrowthInvestment.SkillCount];

        private void CreateGrowthPanel(Transform canvas)
        {
            if (!command.IsMapPreview) return;
            var toggle = CreateHudButton(detailsPanel, "Growth Panel Button", 18, out growthToggleLabel, 354, 134);
            toggle.onClick.AddListener(() =>
            {
                growthOpen = !growthOpen;
                if (growthOpen) growthSkills = false;
                RefreshGrowth();
                EventSystem.current?.SetSelectedGameObject(null);
            });

            growthSelectionHint = CreateLabel("Growth Selection Hint", squadPanel, 12, 70, 496);
            growthPanel = CreatePanel("Unit Growth", canvas, new Vector2(.5f, 0),
                new Vector2(0, command.HasMapSettlement ? 312 : 196), new Vector2(520, 340));
            growthPanel.pivot = new Vector2(.5f, 0);
            growthPoints = CreateLabel("Growth Points", growthPanel, 12, 8, 345);
            growthPoints.resizeTextForBestFit = true;
            growthPoints.resizeTextMinSize = 10;
            growthPoints.resizeTextMaxSize = growthPoints.fontSize;
            var ap = growthApTab = CreateHudButton(growthPanel, "Growth AP Tab", 5, out var apLabel, 368, 65);
            var sp = growthSpTab = CreateHudButton(growthPanel, "Growth SP Tab", 5, out var spLabel, 441, 65);
            apLabel.text = "AP";
            spLabel.text = "SP";
            ap.onClick.AddListener(() => SelectGrowthTab(false));
            sp.onClick.AddListener(() => SelectGrowthTab(true));
            growthNote = CreateLabel("Growth Note", growthPanel, 12, 36, 365);
            growthSkillTooltipPanel = CreatePanel("Investment Skill Tooltip Panel", growthPanel, new Vector2(.5f, 1),
                new Vector2(0, 4), new Vector2(520, 95));
            growthSkillTooltipPanel.pivot = new Vector2(.5f, 0);
            growthSkillTooltipPanel.GetComponent<Image>().raycastTarget = false;
            growthSkillTooltip = CreateLabel("Investment Skill Tooltip", growthSkillTooltipPanel, 10, 5, 500);
            growthSkillTooltip.raycastTarget = false;
            growthSkillTooltip.fontSize = 13;
            growthSkillTooltipPanel.gameObject.SetActive(false);
            growthPlanPanel = new GrowthPlanPanel(canvas);
            var planButton = growthPlanButton = CreateHudButton(growthPanel, "Open Growth Plan", 35, out growthPlanLabel, 386, 122);
            planButton.onClick.AddListener(() =>
            {
                var unit = inspectedUnit;
                if (!command.TryGetInvestmentTarget(unit, out _) || unit.AutoGrowth == null) return;
                growthPlanPanel.Open(unit.AutoGrowth.Plan, UiText.MemberDisplayName(unit), null, unit.AutoGrowth, RefreshGrowth,
                    () => command.TryGetInvestmentTarget(unit, out _), skillRoleId: unit.DeploymentMember?.RoleId);
            });

            for (int i = 0; i < attributeRows.Length; i++)
            {
                var attribute = (GrowthAttribute)i;
                var row = attributeRows[i] = CreateGrowthRow(attribute.ToString(), i);
                row.Action.onClick.AddListener(() =>
                {
                    if (!AttributeRowsOpen || LiveGrowthPlanOpen || growthInvestmentSelectionChangedOn == Time.frameCount)
                        return;
                    if (command.InvestAttribute(row.Unit, attribute, row.Rank) == InvestmentResult.Applied &&
                        attributeInvestmentOnly && row.Unit.Progression.AttributePoints == 0)
                        CloseGrowthInvestment();
                    else RefreshGrowth();
                    EventSystem.current?.SetSelectedGameObject(null);
                });
            }
            for (int i = 0; i < skillRows.Length; i++)
            {
                var skill = (GrowthSkill)i;
                var row = skillRows[i] = CreateGrowthRow(skill.ToString(), i);
                if (skill == GrowthSkill.Training)
                {
                    row.Description.resizeTextMinSize = 10;
                    row.Description.resizeTextMaxSize = row.Description.fontSize;
                }
                row.Action.onClick.AddListener(() => InvestFromSkillPanel(skill));
                row.Description.raycastTarget = true;
                var hit = (RectTransform)row.Description.transform;
                PositionTop(hit, 12, 66 + i * 33, 402, 29);
                row.DamageBadge = CreateDamageBadge(hit);
                row.DamageBadge.rectTransform.anchoredPosition = new Vector2(16, -4);
                row.DamageBadge.raycastTarget = true;
                AddSkillTooltipEvents(row.Description.gameObject, skill, investment: true);
                AddSkillTooltipEvents(row.DamageBadge.gameObject, skill, investment: true);
                AddSkillTooltipEvents(row.Action.gameObject, skill, investment: true);
            }
            growthPanel.gameObject.SetActive(false);
        }

        private Button growthApTab, growthSpTab, growthPlanButton;

        private GrowthRow CreateGrowthRow(string key, int index)
        {
            int top = 66 + 33 * index;
            var row = new GrowthRow { Description = CreateLabel("Growth " + key, growthPanel, 12, top + 3, 402) };
            row.Action = CreateHudButton(growthPanel, "Invest " + key, top, out row.ActionLabel, 426, 82);
            return row;
        }

        internal bool LiveGrowthPlanOpen => growthPlanPanel?.IsOpen == true;
        internal bool SkillInvestmentOpen => growthSkills && growthPanel != null && growthPanel.gameObject.activeSelf;
        internal bool AttributeInvestmentOpen => attributeInvestmentOnly && AttributeRowsOpen;
        private bool AttributeRowsOpen => !growthSkills && growthPanel != null && growthPanel.gameObject.activeSelf;

        internal bool ToggleAttributeInvestment()
        {
            if (growthPanel == null || LiveGrowthPlanOpen || !command.TryGetInvestmentTarget(inspectedUnit, out _))
                return false;
            if (AttributeInvestmentOpen) return CloseGrowthInvestment();
            if (command.AuxiliarySkills) command.ToggleAuxiliarySkills();
            detailsOpen = false;
            growthOpen = attributeInvestmentOnly = true;
            growthSkills = false;
            RefreshDetails();
            EventSystem.current?.SetSelectedGameObject(null);
            return true;
        }

        internal bool CloseSkillInvestment() => SkillInvestmentOpen && CloseGrowthInvestment();

        internal bool CloseGrowthInvestment()
        {
            if (growthPanel == null || !growthPanel.gameObject.activeSelf) return false;
            growthOpen = attributeInvestmentOnly = false;
            growthSkillHovered = growthSkillFocused = null;
            command.GetComponent<FormationPanel>()?.SuppressWorldInputForFrame();
            command.GetComponent<RtsInputController>()?.ClearRangePreview();
            RefreshDetails();
            EventSystem.current?.SetSelectedGameObject(null);
            return true;
        }

        internal void InvestFromSkillPanel(GrowthSkill skill)
        {
            if (!SkillInvestmentOpen || LiveGrowthPlanOpen || growthInvestmentSelectionChangedOn == Time.frameCount) return;
            var row = skillRows[(int)skill];
            var unit = row.Unit;
            if (command.InvestSkill(unit, skill, row.Rank) == InvestmentResult.Applied &&
                unit.Progression.SkillPoints == 0)
                CloseSkillInvestment();
            else
                RefreshGrowth();
            EventSystem.current?.SetSelectedGameObject(null);
        }

        internal bool ToggleSkillInvestment()
        {
            if (growthPanel == null || LiveGrowthPlanOpen || !command.TryGetInvestmentTarget(inspectedUnit, out _))
                return false;
            if (CloseSkillInvestment()) return true;
            if (command.AuxiliarySkills) command.ToggleAuxiliarySkills();
            detailsOpen = attributeInvestmentOnly = false;
            growthOpen = true;
            growthSkills = true;
            RefreshDetails();
            EventSystem.current?.SetSelectedGameObject(null);
            return true;
        }

        internal bool CloseLiveGrowthPlan()
        {
            if (growthPlanPanel?.IsOpen != true) return false;
            growthPlanPanel.Close();
            return true;
        }

        private void SelectGrowthTab(bool skills)
        {
            if (!detailsOpen && !skills) return;
            growthSkills = skills;
            RefreshGrowth();
            EventSystem.current?.SetSelectedGameObject(null);
        }

        private void RefreshGrowth()
        {
            if (growthPanel == null) return;
            var progress = inspectedUnit != null ? inspectedUnit.Progression : null;
            bool active = progress != null && !inspectedUnit.HasExtracted && command.AcceptsWorldInput &&
                inspectedUnit.TryGetComponent<Combatant>(out var actor) && actor.Alive;
            if (!active) growthOpen = attributeInvestmentOnly = false;
            if (attributeInvestmentButton != null)
                attributeInvestmentButton.gameObject.SetActive(active && selection.Selected.Count == 1);
            if (growthPlanPanel.IsOpen && (!active || !detailsOpen || !growthOpen ||
                growthPlanPanel.Match != inspectedUnit.AutoGrowth)) growthPlanPanel.Close();
            growthPlanPanel.Refresh(inspectedUnit == null ? null : UiText.MemberDisplayName(inspectedUnit));
            growthPlanLabel.text = UiText.Get("PlanOpen");
            growthSelectionHint.text = selection.Selected.Count > 1 ? UiText.Get("GrowthSelection") : "";
            growthToggleLabel.text = UiText.Get(growthOpen ? "HideGrowth" : "AttributeInvestment");
            growthPanel.gameObject.SetActive(active && growthOpen && (detailsOpen || growthSkills || attributeInvestmentOnly));
            if (!growthPanel.gameObject.activeSelf)
            {
                growthSkillHovered = growthSkillFocused = null;
                return;
            }
            growthApTab.gameObject.SetActive(detailsOpen);
            growthSpTab.gameObject.SetActive(detailsOpen);
            growthPlanButton.gameObject.SetActive(detailsOpen);
            if (growthSkills) command.GetComponent<RtsInputController>()?.ClearRangePreview();

            growthPanel.sizeDelta = new Vector2(520, growthSkills ? 238 : 340);
            growthPoints.text = UiText.Get("GrowthPoints", UiText.MemberDisplayName(inspectedUnit), progress.Level,
                progress.AttributePoints, progress.SkillPoints);
            growthNote.text = UiText.Get(growthSkills ? "PlanPendingSkills" : "GrowthDataNote");
            Combatant subject = inspectedUnit.GetComponent<Combatant>();
            for (int i = 0; i < attributeRows.Length; i++)
            {
                var attribute = (GrowthAttribute)i;
                int rank = progress.AttributeRank(attribute);
                string values = AttributeValues(subject, attribute, rank);
                string name = attribute is GrowthAttribute.Accuracy or GrowthAttribute.CriticalChance or GrowthAttribute.CriticalDamage
                    ? UiText.Get("Plan" + attribute) : UiText.Get("Growth" + attribute);
                SetRow(attributeRows[i], !growthSkills, rank, name, values, progress.CheckAttribute(attribute, rank));
            }
            for (int i = 0; i < skillRows.Length; i++)
            {
                var skill = (GrowthSkill)i;
                int rank = progress.SkillRank(skill);
                string values = rank == GrowthInvestment.Limit ? UiText.Get("GrowthMax") : skill == GrowthSkill.R
                    ? UiText.Get("GrowthSkillLevel", rank + 1, progress.RequiredLevel(skill, rank))
                    : UiText.Get("GrowthNextRank", rank + 1);
                string name = skill == GrowthSkill.Training ? UiText.Get("GrowthTraining") : skill.ToString();
                if (skill == GrowthSkill.Training) values = TrainingValue(subject.ClassRole, rank, values);
                if (subject.ClassRole == ClassSkills.Medic && skill is GrowthSkill.Q or GrowthSkill.R)
                {
                    var treatment = skill == GrowthSkill.Q ? ClassSkills.FirstAid : ClassSkills.Resurrection;
                    name = $"{skill} {UiText.Get(treatment.LabelKey)}";
                    if (rank < GrowthInvestment.Limit && treatment.TryGetRank(rank + 1, out var next))
                    {
                        values = skill == GrowthSkill.Q
                            ? UiText.Get("GrowthMedicAidNext", System.Math.Round(next.Healing * ClassSkills.HealingMultiplier(
                                subject.ClassRole, progress.SkillRank(GrowthSkill.Training))))
                            : UiText.Get("GrowthMedicReviveNext", progress.RequiredLevel(skill, rank),
                                next.RevivalPercent, next.Preparation);
                    }
                }

                var definition = ClassSkills.Resolve(subject.ClassRole, skill);
                if (skill != GrowthSkill.Training)
                {
                    if (definition == ClassSkills.EnergyRecoveryTraining)
                    {
                        name = $"{skill} {UiText.Get(definition.LabelKey)}";
                        string current = UiText.Get("GrowthEnergyRecoveryBonus",
                            MatchCoreRules.RolePassiveStats(subject.ClassRole, rank, 0).EnergyRecovery);
                        values = rank == GrowthInvestment.Limit ? current : UiText.Get("GrowthChange", current,
                            UiText.Get("GrowthEnergyRecoveryBonus",
                                MatchCoreRules.RolePassiveStats(subject.ClassRole, rank + 1, 0).EnergyRecovery));
                    }
                    else if (definition == ClassSkills.InfiltrationMovement)
                    {
                        name = $"{skill} {UiText.Get(definition.LabelKey)}";
                        string current = UiText.Get("SkillInfiltrationMovementBonus",
                            MatchCoreRules.RolePassiveStats(subject.ClassRole, rank, 0).Move);
                        values = rank == GrowthInvestment.Limit ? current : UiText.Get("GrowthChange", current,
                            UiText.Get("SkillInfiltrationMovementBonus",
                                MatchCoreRules.RolePassiveStats(subject.ClassRole, rank + 1, 0).Move));
                    }
                    else if (definition == ClassSkills.StaticSupportDurationTraining)
                    {
                        name = $"{skill} {UiText.Get(definition.LabelKey)}";
                        var rules = ClassSkills.StaticSupportRules;
                        string current = UiText.Get("SkillStaticSupportDurationTooltip", rules.DurationAtSkillRank(rank) - rules.duration);
                        values = rank == GrowthInvestment.Limit ? current : UiText.Get("GrowthChange", current,
                            UiText.Get("SkillStaticSupportDurationTooltip", rules.DurationAtSkillRank(rank + 1) - rules.duration));
                    }
                    else if (definition == ClassSkills.SurveyEnergyTraining)
                    {
                        name = $"{skill} {UiText.Get(definition.LabelKey)}";
                        var rules = ClassSkills.SurveyFacilityRules;
                        string current = UiText.Get("SkillSurveyEnergyTrainingTooltip", rules.DiscountAtSkillRank(rank));
                        values = rank == GrowthInvestment.Limit ? current : UiText.Get("GrowthChange", current,
                            UiText.Get("SkillSurveyEnergyTrainingTooltip", rules.DiscountAtSkillRank(rank + 1)));
                    }
                    else if (definition != null && definition.PassiveEffectCategory != GameEffectCategory.Unclassified)
                    {
                        name = $"{skill} {UiText.Get(definition.LabelKey)}";
                        double bonus = (definition.PassiveEffectMultiplier(definition.PassiveEffectCategory, rank) - 1) * 100;
                        values = UiText.Get(definition.Implemented ? "GrowthEffectActive" : "GrowthEffectPreview", bonus);
                        if (rank < GrowthInvestment.Limit)
                        {
                            double nextBonus = (definition.PassiveEffectMultiplier(definition.PassiveEffectCategory, rank + 1) - 1) * 100;
                            values += " · " + UiText.Get("GrowthEffectPreviewNext", nextBonus);
                        }
                    }
                    else
                        name = GrowthSkillSlotLabel(name, definition);
                }

                var row = skillRows[i];
                row.Description.resizeTextForBestFit = skill == GrowthSkill.Training &&
                    (subject.ClassRole == ClassSkills.Riot && rank >= ClassSkills.RiotGuardTrainingRank ||
                     subject.ClassRole == ClassSkills.Javelin && ClassSkills.HasEliteTraining(subject.ClassRole, rank) ||
                     subject.ClassRole == DevelopmentRoleCatalog.LogisticsRoleId && rank >= SupplyShareRules.VeteranRank);
                RefreshDamageBadge(row.DamageBadge, definition?.DamageClassification.Type);
                row.Description.rectTransform.SetSizeWithCurrentAnchors(RectTransform.Axis.Horizontal,
                    row.DamageBadge.gameObject.activeSelf ? 385 : 402);
                var availability = command.CheckSkillInvestment(inspectedUnit, skill, rank);
                SetRow(row, growthSkills, rank, name, values, availability,
                    SkillInvestmentAction(availability, progress.RequiredLevel(skill, rank)));
            }
            RefreshGrowthSkillTooltip(subject);
        }

        private void RefreshGrowthSkillTooltip(Combatant subject)
        {
            var slot = growthSkillHovered ?? growthSkillFocused ?? tooltipHovered ?? tooltipFocused;
            bool show = SkillInvestmentOpen && !LiveGrowthPlanOpen && subject != null && slot.HasValue;
            growthSkillTooltipPanel.gameObject.SetActive(show);
            if (!show) return;
            double now = Time.timeAsDouble;
            growthSkillTooltipCooldownFactor = subject.SkillCooldownFactorAt(now);
            var progress = subject.InstallationOwner.Progression;
            var skill = slot.Value;
            int current = progress.SkillRank(skill);
            int trainingRank = progress.SkillRank(GrowthSkill.Training);
            var definition = ClassSkills.Resolve(subject.ClassRole, skill);
            string label = skill == GrowthSkill.Training ? UiText.Get("GrowthTraining")
                : definition == null ? skill.ToString() : UiText.Get(definition.LabelKey);
            var lines = new System.Text.StringBuilder(label);
            if (definition == ClassSkills.RadioSurvey) lines.AppendLine().Append(UiText.Get("SkillRadioSurveyEffect"));
            if (skill != GrowthSkill.Training && definition?.Implemented != true)
                lines.Append(" — ").Append(UiText.Get("SkillTooltipUnlinked"));
            var availability = command.CheckSkillInvestment(inspectedUnit, skill, current);
            for (int rank = 1; rank <= GrowthInvestment.Limit; rank++)
            {
                string prefix = rank == current ? UiText.Get("SkillTooltipCurrent", rank)
                    : rank == current + 1 ? UiText.Get("SkillTooltipNext", rank)
                    : UiText.Get("SkillTooltipRank", rank);
                string summary = skill == GrowthSkill.Training ? FormatTrainingTooltip(subject, rank)
                    : definition != null && definition.TryGetRank(rank, out var data, trainingRank)
                        ? FormatSkillRank(subject, definition, data, rank, now)
                        : UiText.Get("SkillTooltipUnlinked");
                if (rank == current + 1 && availability != InvestmentResult.Applied)
                    summary += " · " + SkillInvestmentAction(availability, progress.RequiredLevel(skill, current));
                lines.AppendLine().Append(prefix).Append(" — ").Append(summary);
            }
            growthSkillTooltip.text = UiText.AppendDamageTooltip(lines.ToString(),
                UiText.DamageTooltip(definition?.DamageClassification.Type));
            float height = Mathf.Max(85, growthSkillTooltip.preferredHeight);
            growthSkillTooltip.rectTransform.sizeDelta = new Vector2(500, height);
            growthSkillTooltipPanel.sizeDelta = new Vector2(520, height + 10);
        }

        private static string FormatTrainingTooltip(Combatant subject, int rank)
        {
            if (rank == 0) return UiText.Get("SkillTooltipUnlearned");
            if (subject.ClassRole == MatchCoreRules.BioEnhancedOperativeId)
            {
                var stabilization = MatchCoreRules.RolePassiveStats(subject.ClassRole, 0, ClassSkills.BioStabilizationTrainingRank);
                return rank switch
                {
                    1 => UiText.Get("SkillTooltipBioTraining"),
                    2 => UiText.Get("GrowthBioStabilization", stabilization.EnergyCapacity, stabilization.EnergyRecovery),
                    3 => UiText.Get("GrowthBioRegeneration", ClassSkills.BioRecoveryTrainingBonusPercent),
                    _ => UiText.Get("GrowthMutationMastery", SkillCatalog.MutationFrenzyTrainingCooldownReduction)
                };
            }

            if (rank == 1 && SkillCatalog.Resolve(subject.ClassRole, GrowthSkill.Q, auxiliary: true) == SkillCatalog.SelfAid &&
                SkillCatalog.SelfAid.TryGetRank(rank, out var aid))
                return FormatSkillRank(subject, SkillCatalog.SelfAid, aid, rank, Time.timeAsDouble);

            if (subject.ClassRole == DevelopmentRoleCatalog.LogisticsRoleId && rank == ClassSkills.LogisticsCooldownTrainingRank)
                return LogisticsCooldownTrainingValue();

            if (subject.ClassRole == ClassSkills.Riot && rank == ClassSkills.RiotGuardTrainingRank)
                return RiotGuardTrainingValue();

            if (subject.ClassRole == ClassSkills.Engineer && rank == ClassSkills.InstallationRepair.RequiredRank)
                return FormatInstallationRepair(subject);

            if (subject.ClassRole == ClassSkills.Radio && rank == ClassSkills.EnergyTrainingRank)
                return UiText.Get("GrowthEnergyRecoveryBonus", ClassSkills.RecoveryBonus(subject.ClassRole, rank));

            if (subject.ClassRole == ClassSkills.Sniper && rank == ClassSkills.SniperGhillieRank)
                return UiText.Get("GrowthSniperGhillie", ClassSkills.SniperGhillieRecoverySeconds);

            if (subject.ClassRole == ClassSkills.Sniper && rank == ClassSkills.SniperMasteryRank &&
                ClassSkills.SniperFocusedStatus.TryGetRank(1, out var focus))
                return UiText.Get("GrowthSniperMasteryCharges", focus.Charges + ClassSkills.SniperMasteryAdditionalCharges,
                    ClassSkills.SniperMasteryRecharge(focus.Cooldown));

            if (subject.ClassRole == ClassSkills.Javelin && rank == ClassSkills.HeavyEquipmentTrainingRank)
                return HeavyEquipmentTrainingValue();

            var stealth = SkillCatalog.Resolve(subject.ClassRole, GrowthSkill.W, auxiliary: true);
            if (stealth == ClassSkills.ReconStealth && rank == stealth.RequiredRank)
                return $"{UiText.Get(stealth.LabelKey)} · {UiText.Get("SkillRadarRate", ClassSkills.ReconStealthEnergyPerSecond)}";

            var binoculars = SkillCatalog.Resolve(subject.ClassRole, GrowthSkill.E, auxiliary: true);
            if (binoculars?.Id == ClassSkills.TrainingBinoculars.Id && rank == binoculars.RequiredRank &&
                binoculars.TryGetRank(rank, out var sight))
            {
                double now = Time.timeAsDouble;
                var orders = subject.InstallationOwner.SkillOrders;
                return FormatBinocularsTooltip(binoculars, sight, orders.EnergyCost(binoculars, sight, now),
                    orders.CooldownFor(binoculars, sight, now));
            }

            return TrainingValue(subject.ClassRole, rank, UiText.Get("SkillTooltipNoRankDetails"));
        }

        internal static string GrowthSkillSlotLabel(string name, SkillDefinition definition) =>
            definition == null ? UiText.Get("GrowthSkillEmptySlot", name) :
            !definition.Implemented ? UiText.Get("GrowthSkillDisabledSlot", name) : name;

        private static string SkillInvestmentAction(InvestmentResult availability, int requiredLevel) =>
            availability switch
            {
                InvestmentResult.MaximumRank => UiText.Get("GrowthMax"),
                InvestmentResult.LevelLocked => UiText.Get("GrowthSkillLevelGate", requiredLevel),
                InvestmentResult.PrerequisiteUnavailable => UiText.Get("PlanPrerequisiteUnavailable"),
                InvestmentResult.InvalidTarget => UiText.Get("SkillUnsupported"),
                InvestmentResult.InsufficientPoints => UiText.Get("GrowthNoSkillPoints"),
                _ => UiText.Get("GrowthInvest")
            };

        private void SetRow(GrowthRow row, bool visible, int rank, string name, string values,
            InvestmentResult availability, string actionLabel = null)
        {
            row.Description.gameObject.SetActive(visible);
            row.Action.gameObject.SetActive(visible);
            if (!visible) return;
            row.Unit = inspectedUnit;
            row.Rank = rank;
            row.Description.text = UiText.Get("GrowthTrack", name, rank, values);
            row.ActionLabel.text = actionLabel ?? UiText.Get("GrowthInvest");
            row.Action.interactable = availability == InvestmentResult.Applied;
        }

        private static string TrainingValue(string role, int rank, string fallback)
        {
            if (role == ClassSkills.Engineer && rank >= 2)
            {
                string detail = rank == 2
                    ? UiText.Get("GrowthEngineerConstruction", ClassSkills.EngineerInstallationHealthMultiplier - 1)
                    : UiText.Get("GrowthEngineerDefense", ClassSkills.DefensivePositionRadius, ClassSkills.DefensivePositionReduction);
                return UiText.Get(rank >= 4 ? "GrowthTrainingPassiveActive" : "GrowthTrainingPassiveNext", detail);
            }
            if (role == DevelopmentDemolition.RoleId && rank >= 1)
            {
                var rules = SkillCatalog.DemolitionTraining;
                return rank switch
                {
                    1 => UiText.Get("GrowthDemolitionB2", rules.baseRechargeSeconds, rules.trainedRechargeSeconds),
                    2 => UiText.Get("GrowthDemolitionB3", rules.installationHealthLossBonus),
                    _ => UiText.Get(rank >= 4 ? "GrowthTrainingPassiveActive" : "GrowthTrainingPassiveNext",
                        UiText.Get("GrowthDemolitionB4", rules.energyCapacityBonus, rules.energyRecoveryBonus))
                };
            }
            if (rank >= 1 && ClassSkills.HasMapAreaTraining(role))
            {
                var rules = SkillCatalog.AreaRoleTraining;
                bool mortar = role == ClassSkills.MortarRole;
                string equipment = mortar ? UiText.Get("MortarEquipmentTrainingStatus", rules.mortarWaitSeconds) :
                    UiText.Get("GrenadierEquipmentTrainingStatus", rules.grenadierRadiusBonus);
                string detail = UiText.Get(rank >= ClassSkills.AreaEquipmentTrainingRank
                    ? "GrowthTrainingPassiveActive" : "GrowthTrainingPassiveNext", equipment);
                int eliteRankForRole = ClassSkills.EliteTrainingRank(role);
                if (rank >= ClassSkills.AreaEquipmentTrainingRank)
                    detail += " \u00b7 " + UiText.Get(rank >= eliteRankForRole ? "GrowthEliteActive" : "GrowthEliteNext",
                        ClassSkills.EliteStaminaBonus, ClassSkills.EliteMoveBonus);
                if (rank >= eliteRankForRole)
                {
                    string mastery = mortar ? UiText.Get("MortarSupportMastery", rules.mortarExplosiveBonus * 100) :
                        UiText.Get("GrenadierSmokeMastery", rules.grenadierSmokeSeconds);
                    detail += " \u00b7 " + UiText.Get(rank >= ClassSkills.AreaSupportMasteryRank
                        ? "GrowthTrainingPassiveActive" : "GrowthTrainingPassiveNext", mastery);
                }
                return detail;
            }

            if (rank >= 1 && DevelopmentRoleCatalog.Find(role) is { ElitePrerequisitePending: true } design)
                return UiText.Get("GrowthElitePrerequisite", design.TrainingBonus.stamina, design.TrainingBonus.move);

            if (rank >= 1)
            {
                string bonus = role switch
                {
                    DevelopmentRoleCatalog.SupplyScanRoleId => UiText.Get("GrowthTrainingSupplyScan",
                        ClassSkills.SupplyScanRules.b2DurationBonus),
                    DevelopmentRoleCatalog.ElectronicWarfareRoleId => UiText.Get("GrowthEnergyRecoveryBonus",
                        MatchCoreRules.ElectronicWarfareEnergyRecovery(2)),
                    MatchCoreRules.EnergySpecialistId => UiText.Get("GrowthTrainingEnergyShield",
                        MatchCoreRules.EnergyShieldTrainingBonus(role, 2)),
                    _ => null
                };
                if (role == DevelopmentRoleCatalog.SupplyScanRoleId && rank >= 2)
                {
                    var rules = ClassSkills.StaticSupportRules;
                    bonus += " · " + UiText.Get(rank >= 3 ? "GrowthTrainingPassiveActive" : "GrowthTrainingPassiveNext",
                        UiText.Get("GrowthStaticSupportB3", rules.b3Radius, rules.b3EnergyRecovery));
                    if (rank >= 3)
                        bonus += " · " + UiText.Get(rank >= 4 ? "GrowthTrainingPassiveActive" : "GrowthTrainingPassiveNext",
                            UiText.Get("GrowthStaticSupportB4", rules.b4CooldownReduction));
                }
                if (role == DevelopmentRoleCatalog.ElectronicWarfareRoleId && rank >= 2)
                    bonus += " · " + UiText.Get("GrowthSurveyFacilityB3", ClassSkills.SurveyFacilityRules.b3CooldownReduction,
                        UiText.Get(rank >= 3 ? "GrowthSurveyFacilityActive" : "GrowthSurveyFacilityNext"));
                if (role == DevelopmentRoleCatalog.ElectronicWarfareRoleId && rank >= 3)
                    bonus += " · " + UiText.Get(rank >= 4 ? "GrowthTrainingPassiveActive" : "GrowthTrainingPassiveNext",
                        UiText.Get("GrowthCreatureDisruptionB4", ClassSkills.CreatureDisruptionRules.b4RadiusBonus));
                if (role == MatchCoreRules.EnergySpecialistId && rank >= 2)
                    bonus += " · " + UiText.Get(rank >= ClassSkills.OverchargeTrainingRank
                        ? "GrowthTrainingPassiveActive" : "GrowthTrainingPassiveNext",
                        UiText.Get("GrowthTrainingOvercharge", SkillCatalog.OverchargeTrainingCooldownReduction));
                if (role == MatchCoreRules.EnergySpecialistId && rank >= ClassSkills.OverchargeTrainingRank)
                    bonus += " \u00b7 " + UiText.Get(rank >= ClassSkills.ResonanceMasteryRank
                        ? "GrowthTrainingPassiveActive" : "GrowthTrainingPassiveNext",
                        UiText.Get("GrowthResonanceMastery", SkillCatalog.Resonance.trainedFraction * 100));
                if (bonus != null)
                    return UiText.Get(rank >= 2 ? "GrowthTrainingPassiveActive" : "GrowthTrainingPassiveNext", bonus);
            }

            if (role == MatchCoreRules.PyroSpecialistId && rank >= 1)
            {
                string adaptation = UiText.Get("PyroTrainingSpeedStatus", SkillCatalog.PyroTrainingActionSpeedPoints);
                string detail = UiText.Get(rank >= ClassSkills.PyroAdaptationRank
                    ? "GrowthTrainingPassiveActive" : "GrowthTrainingPassiveNext", adaptation);
                if (rank >= ClassSkills.PyroAdaptationRank)
                    detail += " \u00b7 " + UiText.Get(rank >= ClassSkills.PyroEliteRank ? "GrowthEliteActive" : "GrowthEliteNext",
                        ClassSkills.EliteStaminaBonus, ClassSkills.EliteMoveBonus);
                if (rank >= ClassSkills.PyroEliteRank)
                    detail += " \u00b7 " + UiText.Get(rank >= ClassSkills.PyroHeatControlRank
                        ? "GrowthTrainingPassiveActive" : "GrowthTrainingPassiveNext",
                        UiText.Get("PyroTrainingHeatControl", SkillCatalog.PyroTrainingBurnSeconds));
                return detail;
            }

            if (role == MatchCoreRules.BioEnhancedOperativeId && rank >= 1)
            {
                var stabilization = MatchCoreRules.RolePassiveStats(role, 0, ClassSkills.BioStabilizationTrainingRank);
                string energy = UiText.Get("GrowthBioStabilization", stabilization.EnergyCapacity, stabilization.EnergyRecovery);
                string detail = UiText.Get(rank >= ClassSkills.BioStabilizationTrainingRank
                    ? "GrowthTrainingPassiveActive" : "GrowthTrainingPassiveNext", energy);
                if (rank >= ClassSkills.BioStabilizationTrainingRank)
                {
                    string recovery = UiText.Get("GrowthBioRegeneration", ClassSkills.BioRecoveryTrainingBonusPercent);
                    detail += " · " + UiText.Get(rank >= ClassSkills.BioRecoveryTrainingRank
                        ? "GrowthTrainingPassiveActive" : "GrowthTrainingPassiveNext", recovery);
                }
                if (rank >= ClassSkills.BioRecoveryTrainingRank)
                    detail += " \u00b7 " + UiText.Get(rank >= ClassSkills.MutationMasteryRank
                        ? "GrowthTrainingPassiveActive" : "GrowthTrainingPassiveNext",
                        UiText.Get("GrowthMutationMastery", SkillCatalog.MutationFrenzyTrainingCooldownReduction));
                return detail;
            }

            if (role == MatchCoreRules.InfiltrationSpecialistId && rank >= 1)
            {
                if (rank < ClassSkills.ReconStealthTrainingRank)
                    return UiText.Get("GrowthTrainingPassiveNext", UiText.Get("SkillReconStealth"));
                var fallProtection = UiText.Get("GrowthVerticalMobility", GeneralJumpFallRules.InfiltrationReductionPercent);
                string detail = UiText.Get(rank >= GeneralJumpFallRules.InfiltrationTrainingRank
                    ? "GrowthTrainingPassiveActive" : "GrowthTrainingPassiveNext", fallProtection);
                if (rank >= GeneralJumpFallRules.InfiltrationTrainingRank)
                {
                    string wire = UiText.Get("GrowthWireMastery", SkillCatalog.InfiltrationWireRangeBonus);
                    detail += " · " + UiText.Get(rank >= ClassSkills.WireMasteryRank
                        ? "GrowthTrainingPassiveActive" : "GrowthTrainingPassiveNext", wire);
                }
                return detail;
            }

            if (role == DevelopmentRoleCatalog.LogisticsRoleId && rank >= 1)
            {
                var rules = SkillCatalog.SupplySharing;
                if (rank < SupplyShareRules.RequiredRank)
                    return UiText.Get("GrowthTrainingPassiveNext", UiText.Get("SkillLogisticsShare"));
                if (rank < SupplyShareRules.VeteranRank)
                    return UiText.Get("GrowthEliteNext", rules.veteranStamina, rules.veteranMove);
                return UiText.Get("GrowthEliteActive", rules.veteranStamina, rules.veteranMove) + " \u00b7 " +
                    UiText.Get(rank >= ClassSkills.LogisticsCooldownTrainingRank
                        ? "GrowthTrainingPassiveActive" : "GrowthTrainingPassiveNext", LogisticsCooldownTrainingValue());
            }

            int eliteRank = ClassSkills.EliteTrainingRank(role);
            if (role == ClassSkills.Riot && rank >= 1)
            {
                if (rank < ClassSkills.RiotGuardTrainingRank)
                    return UiText.Get("GrowthTrainingPassiveNext", RiotGuardTrainingValue());
                return UiText.Get("GrowthTrainingPassiveActive", RiotGuardTrainingValue()) + " \u00b7 " +
                    UiText.Get(rank >= eliteRank ? "GrowthEliteActive" : "GrowthEliteNext",
                        ClassSkills.EliteStaminaBonus, ClassSkills.EliteMoveBonus);
            }

            if (eliteRank > 0 && rank >= eliteRank - 1)
            {
                string elite = UiText.Get(ClassSkills.HasEliteTraining(role, rank) ? "GrowthEliteActive" : "GrowthEliteNext",
                    ClassSkills.EliteStaminaBonus, ClassSkills.EliteMoveBonus);
                if (role == ClassSkills.Javelin && rank >= eliteRank)
                    return elite + " \u00b7 " + UiText.Get(rank >= ClassSkills.HeavyEquipmentTrainingRank
                        ? "GrowthTrainingPassiveActive" : "GrowthTrainingPassiveNext", HeavyEquipmentTrainingValue());
                if (role != DevelopmentRoleCatalog.MarksmanRoleId || rank < eliteRank) return elite;
                var mastery = SkillCatalog.MarksmanTraining;
                return elite + " \u00b7 " + UiText.Get(rank >= ClassSkills.MarksmanMasteryRank
                    ? "GrowthTrainingPassiveActive" : "GrowthTrainingPassiveNext",
                    UiText.Get("GrowthMarksmanMastery", mastery.Range, mastery.Critical * 100));
            }

            string label = role switch
            {
                ClassSkills.Medic => "GrowthMedicalKnowledge",
                ClassSkills.Radio => "GrowthRadioProficiency",
                _ => null
            };
            return label != null && rank >= ClassSkills.EnergyTrainingRank - 1
                ? UiText.Get(rank >= ClassSkills.EnergyTrainingRank ? "GrowthTrainingPassiveActive" : "GrowthTrainingPassiveNext",
                    UiText.Get(label))
                : fallback;
        }

        private static string LogisticsCooldownTrainingValue() =>
            UiText.Get("GrowthLogisticsCooldownTraining", (1 - ClassSkills.LogisticsTrainedCooldownFactor) * 100);

        private static string RiotGuardTrainingValue() =>
            UiText.Get("GrowthRiotGuardTraining", ClassSkills.GuardShieldBonus);

        private static string HeavyEquipmentTrainingValue() =>
            UiText.Get("GrowthHeavyEquipmentTraining", ClassSkills.HeavyEquipmentEnergyReductionPercent);

        private void RefreshGrowthAttributeValue(GrowthAttribute attribute)
        {
            if (growthPanel == null || !growthPanel.gameObject.activeSelf || growthSkills ||
                inspectedUnit?.Progression == null || healthSubject == null || !healthSubject.Alive) return;
            int rank = inspectedUnit.Progression.AttributeRank(attribute);
            attributeRows[(int)attribute].Description.text = UiText.Get("GrowthTrack",
                UiText.Get("Growth" + attribute), rank, AttributeValues(healthSubject, attribute, rank));
        }

        private string AttributeValues(Combatant actor, GrowthAttribute attribute, int rank)
        {
            var growth = inspectedUnit.Progression.AttributeGrowth;
            string current = AttributeValue(actor, attribute, rank, 0, growth);
            string values = rank == GrowthInvestment.Limit ? current :
                UiText.Get("GrowthChange", current, AttributeValue(actor, attribute, rank + 1, 1, growth));
            if (attribute != GrowthAttribute.Mobility) return values;
            var navigation = inspectedUnit.Navigation;
            return UiText.Get("GrowthMobilityStamina", values, navigation.CheckpointStamina, navigation.StaminaCapacity);
        }

        private static string AttributeValue(Combatant actor, GrowthAttribute attribute, int rank, int increase, MatchAttributeGrowth growth)
        {
            switch (attribute)
            {
                case GrowthAttribute.Health:
                case GrowthAttribute.Energy:
                    int maximum = attribute == GrowthAttribute.Health ? actor.Maximum : actor.MaximumEnergy;
                    bool recoveryBlocked = attribute == GrowthAttribute.Health
                        ? actor.NaturalHealthRecoveryBlocked : actor.NaturalEnergyRecoveryBlocked;
                    double recoveryIncrease = recoveryBlocked ? 0 : increase * growth.RecoveryPerRank(attribute);
                    return UiText.Get("GrowthVital",
                        System.Math.Min(int.MaxValue, (long)maximum + increase * growth.CapacityPerRank(attribute)),
                        actor.RecoveryRate(attribute) + recoveryIncrease);
                case GrowthAttribute.Mobility:
                    return UiText.Get("GrowthMobilityValue",
                        actor.WalkSpeedAfterMobilityInvestment(increase * growth.movementStatPerRank));
                case GrowthAttribute.Defense:
                    return UiText.Get("GrowthDefenseValue", actor.Defense + increase * GrowthInvestment.DefensePerRank,
                        rank * GrowthInvestment.StatusReductionPerRank * 100);
                case GrowthAttribute.Accuracy:
                    return UiText.Get("GrowthPercent", GrowthInvestment.AccuracyAt(rank));
                case GrowthAttribute.CriticalChance:
                    return UiText.Get("GrowthPercent", GrowthInvestment.CriticalChanceAt(rank));
                case GrowthAttribute.CriticalDamage:
                    return UiText.Get("GrowthScalar", GrowthInvestment.CriticalDamageAt(rank));
                case GrowthAttribute.Mastery:
                    return UiText.Get("GrowthCooldown", GrowthInvestment.CooldownReductionAt(rank));
                default:
                    return "";
            }
        }
    }
}
