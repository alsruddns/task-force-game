using UnityEngine;
using UnityEngine.UI;

namespace TaskForce.Rts
{
    public sealed partial class PrototypeHud
    {
        internal static string TankSupportStatus(InstalledStructure value, double now)
        {
            var owner = value.Owner.DeploymentMember;
            string status = UiText.Get("InstallationTankSupportOwnerVitals",
                SurvivalSettlementText.MemberName(owner.RoleId, owner.RoleLabel, owner.Name),
                value.Health, value.MaximumHealth, value.Energy, value.MaximumEnergy);
            double remaining = value.TrainingTankRepairRemaining(now);
            return remaining > 0 ? status + "\n" + UiText.Get("InstallationTankSupportRepair", remaining) : status;
        }
        private RectTransform installationPanel;
        private (SquadUnit Source, InstallationWorkResult Result, double Until)? lastInstallationWork;
        private (string Key, int Tenths)? shownInstallationWork;

        private (bool Recovering, double Remaining)? ReadSupportInstallation(SquadUnit source) =>
            source == null ? null : command.ActiveEncounter?.SupportInstallationProgress(
                source.GetComponent<Combatant>(), Time.timeAsDouble);

        private void OnInstallationWorkFinished(SquadUnit source, InstallationWorkResult result)
        {
            if (source != command.ActiveSkillUnit) return;
            lastInstallationWork = (source, result, Time.unscaledTimeAsDouble + MissionSubtitles.CaptionSeconds);
            RefreshStatusText(force: false);
        }

        private bool TryShowInstallationWork(bool force)
        {
            var source = command.ActiveSkillUnit;
            if (lastInstallationWork is { } old &&
                (source != old.Source || Time.unscaledTimeAsDouble >= old.Until))
                lastInstallationWork = null;

            string key;
            int tenths = 0;
            if (ReadSupportInstallation(source) is { } work)
            {
                key = work.Recovering ? "InstallationRecoveryRemaining" : "InstallationPlacementRemaining";
                tenths = Mathf.CeilToInt((float)(work.Remaining * 10));
            }
            else if (lastInstallationWork is { } result)
                key = result.Result switch
                {
                    InstallationWorkResult.Placed => "InstallationWorkPlaced",
                    InstallationWorkResult.Recovered => "InstallationWorkRecovered",
                    _ => "InstallationWorkInterrupted"
                };
            else return false;

            var stamp = (key, tenths);
            if (force || shownInstallationWork != stamp)
                statusText.text = UiText.Get(key, tenths / 10d);
            shownInstallationWork = stamp;
            return true;
        }
        private Text installationStatus, installationToggleLabel, installationRecoverLabel, installationCancelLabel;
        private Text tankSpecializationStatus;
        private Button installationToggle, installationRecover, installationCancel, planInstallationRecovery;
        private Text planInstallationRecoveryLabel;
        private Button stationResource;
        private Text stationResourceLabel;
        private RectTransform storagePanel;
        private Text storageTitle, storageFeedback, storageCloseLabel;
        private InstalledStructure openStorage;
        private SquadUnit storageMember;
        private bool storageTransferFailed;
        private (int Occupied, int Capacity, bool Korean)? storageOccupancy;
        private readonly Button[] storageButtons = new Button[UnitInventory.StorageSlots + UnitInventory.GeneralSlots];
        private readonly Text[] storageLabels = new Text[UnitInventory.StorageSlots + UnitInventory.GeneralSlots];
        private readonly (ItemDefinition Definition, int Count, bool Korean, System.Guid? ItemId, int Cooldown, int? StackLimit)[] storageRows =
            new (ItemDefinition, int, bool, System.Guid?, int, int?)[UnitInventory.StorageSlots + UnitInventory.GeneralSlots];

        private void CreateInstallationPanel(Transform canvas)
        {
            if (!command.IsMapPreview) return;
            // Leave the left column to evacuation and weather. The minimap caption sits above its panel.
            const float gap = 8;
            float bottom = MinimapBottomMargin + MinimapMaximumSize + MinimapCaptionRise + gap;
            installationPanel = CreatePanel("Installation panel", canvas, new Vector2(1, 0),
                new Vector2(-MinimapRightMargin, bottom), new Vector2(300, 132));
            installationStatus = CreateLabel("Installation status", installationPanel, 8, 6, 280);
            PositionTop(installationStatus.rectTransform, 8, 6, 280, 56);
            tankSpecializationStatus = CreateLabel("Tank specialization status", installationPanel, 8, 131, 284);
            PositionTop(tankSpecializationStatus.rectTransform, 8, 131, 284, 92);
            tankSpecializationStatus.gameObject.SetActive(false);
            installationToggle = CreateHudButton(installationPanel, "Operate installation", 62, out installationToggleLabel, 8, 140);
            installationRecover = CreateHudButton(installationPanel, "Recover installation", 62, out installationRecoverLabel, 152, 140);
            installationCancel = CreateHudButton(installationPanel, "Cancel installation action", 95, out installationCancelLabel, 8, 284);
            stationResource = CreateHudButton(installationPanel, "Station resource cycle", 95, out stationResourceLabel, 152, 140);
            stationResource.gameObject.SetActive(false);
            stationResource.onClick.AddListener(() =>
            {
                var actor = command.ActiveSkillUnit?.GetComponent<Combatant>();
                if (command.AcceptsWorldInput && Time.timeScale > 0)
                    command.ActiveEncounter.ToggleStationResource(actor, input.SelectedInstallation);
            });
            installationToggle.onClick.AddListener(() =>
            {
                var value = input.SelectedInstallation;
                var unit = command.ActiveSkillUnit;
                var encounter = command.ActiveEncounter;
                if (unit == null || !command.AcceptsWorldInput || Time.timeScale <= 0) return;
                if (value == null)
                {
                    if (encounter.TryUsePlacementMarker(unit, input.SelectedPlacementMarker))
                    {
                        input.SelectInstallation(null);
                        RefreshInstallationPanel();
                    }
                    return;
                }
                var actor = unit.GetComponent<Combatant>();
                if (value.Kind == InstallationKind.Light)
                {
                    value.ToggleLight();
                    RefreshInstallationPanel();
                }
                else if (value.Kind == InstallationKind.Generator)
                {
                    encounter.BeginCharging(actor, value);
                    RefreshInstallationPanel();
                }
                else if (value.Kind is InstallationKind.OccupiedStation or InstallationKind.TrainingTankSupport)
                {
                    encounter.ToggleStationSeat(actor, value);
                    RefreshInstallationPanel();
                }
                else if (value.Storage != null && encounter.CanInteractWithInstallation(actor, value))
                {
                    openStorage = value;
                    storageMember = unit;
                    storageTransferFailed = false;
                    System.Array.Clear(storageRows, 0, storageRows.Length);
                    RefreshStoragePanel();
                }
            });
            installationRecover.onClick.AddListener(() =>
            {
                var unit = command.ActiveSkillUnit;
                if (unit != null && command.AcceptsWorldInput && Time.timeScale > 0)
                    command.ActiveEncounter.BeginRecovery(unit.GetComponent<Combatant>(), input.SelectedInstallation, Time.timeAsDouble);
            });
            installationCancel.onClick.AddListener(() =>
            {
                var unit = command.ActiveSkillUnit;
                if (unit == null || !command.AcceptsWorldInput) return;
                var encounter = command.ActiveEncounter;
                if (!encounter.CancelInstallationOrder(unit.GetComponent<Combatant>()) &&
                    input.SelectedInstallation is { } facility)
                    unit.SkillOrders.CancelFacilityRepair(facility);
                RefreshInstallationPanel();
            });
            planInstallationRecovery = CreateHudButton(installationPanel, "Plan installation recovery", 128,
                out planInstallationRecoveryLabel, 8, 284);
            planInstallationRecovery.onClick.AddListener(() =>
            {
                var target = input.SelectedInstallation;
                if (target != null && command.AcceptsWorldInput)
                    command.ActiveEncounter?.SetRecoveryPlanned(target, !target.RecoveryPlanned);
                RefreshInstallationPanel();
            });
            installationPanel.gameObject.SetActive(false);
            CreateStoragePanel(canvas);
            CreateAlliedSuppliesPanel(canvas);
        }

        private void RefreshInstallationPanel()
        {
            if (installationPanel == null) return;
            var value = input.SelectedInstallation;
            bool selected = value != null && value.Active;
            var unit = command.ActiveSkillUnit;
            var actor = unit != null ? unit.GetComponent<Combatant>() : null;
            var encounter = command.ActiveEncounter;
            RefreshAlliedSuppliesPanel(encounter);
            if (!selected && encounter?.IsUsablePlacementMarker(input.SelectedPlacementMarker) == true)
            {
                installationPanel.gameObject.SetActive(command.AcceptsWorldInput);
                installationPanel.sizeDelta = new Vector2(300, 100);
                installationStatus.rectTransform.SetSizeWithCurrentAnchors(RectTransform.Axis.Vertical, 56);
                installationStatus.text = UiText.Get("SkillDemolitionPlacementE");
                installationToggle.gameObject.SetActive(true);
                installationToggleLabel.text = UiText.Get("UsePlacementMarker");
                installationToggle.interactable = encounter.CanUsePlacementMarker(unit, input.SelectedPlacementMarker);
                installationRecover.gameObject.SetActive(false);
                installationCancel.gameObject.SetActive(false);
                stationResource.gameObject.SetActive(false);
                planInstallationRecovery.gameObject.SetActive(false);
                tankSpecializationStatus.gameObject.SetActive(false);
                RefreshStoragePanel();
                return;
            }
            installationCancel.gameObject.SetActive(true);
            bool canPlan = selected && encounter?.CanPlanRecovery(value) == true;
            planInstallationRecovery.gameObject.SetActive(canPlan);
            bool tankSeat = selected && value.Kind == InstallationKind.TrainingTankSupport;
            bool recoverySite = selected && value.Kind is InstallationKind.RestSite or InstallationKind.FieldInfirmary;
            float recoveryOffset = recoverySite ? 24 : 0;
            installationPanel.sizeDelta = new Vector2(300, (tankSeat ? 228 : canPlan ? 164 : 132) + recoveryOffset);
            tankSpecializationStatus.gameObject.SetActive(tankSeat);
            if (canPlan)
                planInstallationRecoveryLabel.text = UiText.Get(value.RecoveryPlanned ? "InstallationPlanChecked" : "InstallationPlanUnchecked");
            string action = encounter?.InstallationActionLabel(actor);
            installationPanel.gameObject.SetActive(command.AcceptsWorldInput && (selected || action != null));
            if (!installationPanel.gameObject.activeSelf) { RefreshStoragePanel(); return; }
            installationCancelLabel.text = UiText.Get("InstallationCancel");
            installationCancel.interactable = action != null ||
                (selected && unit?.SkillOrders?.HasReservedFacilityRepair(value) == true);
            RefreshStoragePanel();
            installationRecover.gameObject.SetActive(selected && value.Kind != InstallationKind.Campfire);
            bool station = selected && value.Kind == InstallationKind.OccupiedStation;
            bool hasSeat = station || tankSeat;
            bool resourceControl = station && encounter.StationResourceQaEnabled;
            bool campfire = selected && value.Kind == InstallationKind.Campfire;
            float statusHeight = campfire ? 85 : 56 + recoveryOffset;
            if (installationStatus.rectTransform.rect.height != statusHeight || stationResource.gameObject.activeSelf != resourceControl)
            {
                installationStatus.rectTransform.SetSizeWithCurrentAnchors(RectTransform.Axis.Vertical, statusHeight);
                stationResource.gameObject.SetActive(resourceControl);
                PositionTop((RectTransform)installationRecover.transform, 152, 62 + recoveryOffset, 140, 28);
                PositionTop((RectTransform)installationCancel.transform, 8, 95 + recoveryOffset, resourceControl ? 140 : 284, 28);
                PositionTop((RectTransform)planInstallationRecovery.transform, 8, 128 + recoveryOffset, 284, 28);
            }
            installationToggle.gameObject.SetActive(selected &&
                (hasSeat || value.Kind is InstallationKind.Light or InstallationKind.Generator or InstallationKind.SupplyStorage));
            if (!selected)
            {
                installationStatus.text = UiText.Get(action);
                return;
            }

            if (campfire)
            {
                double now = Time.timeAsDouble;
                bool warming = encounter.CampfireWarming(value, now);
                string state = UiText.Get(warming ? "CampfireWarming" : "CampfireWaiting");
                if (warming)
                {
                    var (radius, rate) = value.RecoveryArea;
                    state += "\n" + UiText.Get("FieldInfirmaryGuide", radius, rate);
                }
                installationStatus.text = UiText.Get("CampfireHud", System.Math.Ceiling(System.Math.Max(0, value.ExpiresAt - now)),
                    state, Mathf.CeilToInt((float)value.Health), value.MaximumHealth);
                return;
            }

            var owner = value.Owner?.DeploymentMember;
            int displayedEnergy = Mathf.CeilToInt((float)value.Energy);
            if (value.Kind == InstallationKind.Light && value.Energy < value.MaximumEnergy &&
                displayedEnergy == value.MaximumEnergy)
                displayedEnergy--;
            string facilityName = UiText.Get("Installation" + value.Kind);
            string ownerRole = UiText.Role(owner?.RoleId, owner?.RoleLabel ?? "");
            int displayedHealth = Mathf.CeilToInt((float)value.Health);
            if (recoverySite)
            {
                var (radius, rate) = value.RecoveryArea;
                string ownerName = value.Owner != null ? UiText.MemberDisplayName(value.Owner) : "—";
                installationStatus.text = UiText.Get("InstallationRecoveryHud", facilityName, ownerName, displayedHealth,
                    value.MaximumHealth) + "\n" +
                    UiText.Get(value.Kind == InstallationKind.RestSite ? "RestSiteGuide" : "FieldInfirmaryGuide", radius, rate);
            }
            else if (value.Kind == InstallationKind.SurveyFacility)
            {
                string ownerName = value.Owner != null ? UiText.MemberDisplayName(value.Owner) : "?";
                installationStatus.text = UiText.Get("InstallationSurveyFacilityStatus", facilityName, ownerName,
                    displayedHealth, value.MaximumHealth,
                    System.Math.Ceiling(System.Math.Max(0, value.ExpiresAt - Time.timeAsDouble)));
            }
            else if (value.Storage is { } storage)
            {
                int occupied = 0;
                for (int slot = 0; slot < storage.Capacity; slot++)
                    if (storage.Quantity(slot) > 0) occupied++;
                installationStatus.text = UiText.Get("InstallationStorageStatus", facilityName, ownerRole,
                    displayedHealth, value.MaximumHealth, occupied, storage.Capacity);
            }
            else
                installationStatus.text = UiText.Get("InstallationStatus", facilityName, ownerRole,
                    displayedHealth, value.MaximumHealth, displayedEnergy, value.MaximumEnergy);
            if (value.Kind == InstallationKind.Light)
            {
                string state = value.LightOn ? "InstallationLightRunning" :
                    value.Energy < value.MaximumEnergy ? "InstallationLightRecharging" : "InstallationLightIdle";
                installationStatus.text += " · " + UiText.Get(state);
            }
            if (station)
                installationStatus.text += "\n" + UiText.Get(value.Occupant == null ? "StationVacant" : "StationOccupied");
            if (value.Kind == InstallationKind.ReconRadar)
                installationStatus.text += "\n" + UiText.Get("InstallationRadarDetail",
                    value.RevealRadius, System.Math.Max(0, value.ExpiresAt - Time.timeAsDouble));
            if (tankSeat)
            {
                var occupant = value.Occupant?.InstallationOwner?.DeploymentMember;
                installationStatus.text = TankSupportStatus(value, Time.timeAsDouble) + "\n" +
                    (occupant == null ? UiText.Get("StationVacant") : UiText.Get("TankSeatOccupant",
                        SurvivalSettlementText.MemberName(occupant.RoleId, occupant.RoleLabel, occupant.Name)) +
                        " | " + UiText.Get("TankSeatWalkSpeed", value.TankWalkingSpeed));
                tankSpecializationStatus.text = TankSpecializationDetails(value.TankSpecializationRank);
            }
            if (InstalledStructure.IsEngineerFacility(value.Kind))
                installationStatus.text += "\n" + UiText.Get("EngineerFacilityPlaceholder");
            if (action != null) installationStatus.text += "\n" + UiText.Get(action);
            else if (value.DamageReduction > 0)
                installationStatus.text += "\n" + UiText.Get("InstallationDamageReduction", value.DamageReduction);
            else if (value.MaximumHealth > value.BaseMaximumHealth)
                installationStatus.text += "\n" + UiText.Get("LeaderAuraStatus", UiText.Get("Engineer"));
            bool available = encounter.CanInteractWithInstallation(actor, value);
            bool seated = hasSeat && actor != null && value.Occupant == actor;
            installationToggle.interactable = value.Kind switch
            {
                InstallationKind.Light => actor != null && value.CanToggleLight,
                InstallationKind.Generator => encounter.CanBeginCharging(actor, value),
                InstallationKind.OccupiedStation or InstallationKind.TrainingTankSupport =>
                    seated || encounter.CanBoardStation(actor, value),
                _ => available
            };
            if (station)
            {
                stationResource.interactable = seated && (value.StationRunning || value.Energy > 0);
                stationResourceLabel.text = UiText.Get(value.StationRunning ? "StationPauseCycle" : "StationStartCycle");
            }
            installationToggleLabel.text = UiText.Get(value.Kind switch
            {
                InstallationKind.Generator => "InstallationCharge",
                InstallationKind.SupplyStorage => "StorageOpen",
                InstallationKind.OccupiedStation or InstallationKind.TrainingTankSupport => seated ? "StationExit" : "StationBoard",
                _ => value.LightOn ? "InstallationLightOff" : "InstallationLightOn"
            });
            bool recoveryFits = available && value.HasSupportRecoverySpace(actor.InstallationOwner.Inventory);
            installationRecover.interactable = recoveryFits && value.Recoverable;
            installationRecoverLabel.text = UiText.Get("InstallationRecover");
            if (value.Storage != null && !value.Storage.StorageEmpty)
                installationStatus.text += "\n" + UiText.Get("StorageMustBeEmpty");
            else if (value.Item != null && !value.Timed && !value.Recoverable && (!station || value.Occupant == null))
                installationStatus.text += "\n" + UiText.Get("InstallationMinimumRecovery",
                    value.RetrievalPolicy.minimumHealthFraction * 100);
            else if (available && value.Recoverable && !recoveryFits)
                installationStatus.text += "\n" + UiText.Get("InventoryFull");
        }

        private static string TankSpecializationDetails(int rank)
        {
            var rules = ClassSkills.TankSupportRules;
            string State(int unlockedAt, string activeKey) =>
                UiText.Get(rank < unlockedAt ? "EncyclopediaLocked" : activeKey);
            string Name(int index, string englishKey) =>
                UiText.IsKorean ? rules.specializations[index] : UiText.Get(englishKey);

            return UiText.Get("TankSpecializationMove", Name(0, "TankSpecializationMobility"), rules.specializationWalkBonus,
                    State(1, "TankSpecializationApplied")) + "\n" +
                UiText.Get("TankSpecializationPercent", 2, Name(1, "TankSpecializationPower"), rules.specializationPowerPercent,
                    State(2, "TankSpecializationMetadata")) + "\n" +
                UiText.Get("TankSpecializationPercent", 3, Name(2, "TankSpecializationSpeed"), rules.specializationSpeedPercent,
                    State(3, "TankSpecializationMetadata")) + "\n" +
                UiText.Get("TankSpecializationFinal", Name(3, "TankSpecializationUltimate"),
                    State(4, "TankSpecializationUnlinked"));
        }

        private const int SupplyRowsPerPage = 5;
        private RectTransform alliedSuppliesPanel;
        private Button openAlliedSupplies, supplyPrevious, supplyNext;
        private Text alliedSuppliesLabel, suppliesFilterLabel, suppliesPageLabel, suppliesEmptyLabel, suppliesCloseLabel;
        private bool plannedSuppliesOnly;
        private int alliedSuppliesPage;
        private readonly Button[] alliedSupplyRows = new Button[SupplyRowsPerPage];
        private readonly Text[] alliedSupplyLabels = new Text[SupplyRowsPerPage];
        private readonly (InstalledStructure Value, bool Planned, bool Korean, string OwnerName)[] alliedSupplyEntries =
            new (InstalledStructure, bool, bool, string)[SupplyRowsPerPage];

        private void CreateAlliedSuppliesPanel(Transform canvas)
        {
            openAlliedSupplies = CreateHudButton(inventoryPanel, "Open allied supplies", 3, out alliedSuppliesLabel, 228, 114);
            openAlliedSupplies.onClick.AddListener(() =>
            {
                if (!command.AcceptsWorldInput) return;
                automaticPickupPanel?.gameObject.SetActive(false);
                alliedSuppliesPage = 0;
                plannedSuppliesOnly = false;
                alliedSuppliesPanel.gameObject.SetActive(true);
                RefreshAlliedSuppliesPanel(command.ActiveEncounter);
            });

            alliedSuppliesPanel = CreatePanel("Allied supplies panel", canvas, new Vector2(.5f, .5f),
                Vector2.zero, new Vector2(360, 264));
            var filter = CreateHudButton(alliedSuppliesPanel, "Filter planned recovery", 8, out suppliesFilterLabel, 8, 222);
            filter.onClick.AddListener(() =>
            {
                plannedSuppliesOnly = !plannedSuppliesOnly;
                alliedSuppliesPage = 0;
                RefreshAlliedSuppliesPanel(command.ActiveEncounter);
            });
            var close = CreateHudButton(alliedSuppliesPanel, "Close allied supplies", 8, out suppliesCloseLabel, 240, 112);
            close.onClick.AddListener(() => alliedSuppliesPanel.gameObject.SetActive(false));
            suppliesEmptyLabel = CreateLabel("Allied supplies empty", alliedSuppliesPanel, 12, 48, 336);
            for (int i = 0; i < alliedSupplyRows.Length; i++)
            {
                int slot = i;
                var row = alliedSupplyRows[i] = CreateHudButton(alliedSuppliesPanel, $"Allied supply {i + 1}",
                    42 + i * 35, out alliedSupplyLabels[i], 8, 344);
                alliedSupplyLabels[i].resizeTextForBestFit = true;
                alliedSupplyLabels[i].resizeTextMinSize = 11;
                row.onClick.AddListener(() =>
                {
                    var value = alliedSupplyEntries[slot].Value;
                    if (command.AcceptsWorldInput && command.ActiveEncounter.CanPlanRecovery(value))
                    {
                        input.SelectInstallation(value);
                        cameraController.FocusMapPoint(value.transform.position);
                        alliedSuppliesPanel.gameObject.SetActive(false);
                        RefreshInstallationPanel();
                    }
                });
            }

            supplyPrevious = CreateHudButton(alliedSuppliesPanel, "Allied supplies previous", 226, out var previousLabel, 8, 75);
            supplyNext = CreateHudButton(alliedSuppliesPanel, "Allied supplies next", 226, out var nextLabel, 277, 75);
            suppliesPageLabel = CreateLabel("Allied supplies page", alliedSuppliesPanel, 104, 230, 152);
            previousLabel.text = "‹";
            nextLabel.text = "›";
            supplyPrevious.onClick.AddListener(() => ChangeAlliedSuppliesPage(-1));
            supplyNext.onClick.AddListener(() => ChangeAlliedSuppliesPage(1));
            alliedSuppliesPanel.gameObject.SetActive(false);
        }

        private void ChangeAlliedSuppliesPage(int offset)
        {
            alliedSuppliesPage += offset;
            RefreshAlliedSuppliesPanel(command.ActiveEncounter);
        }

        private void RefreshAlliedSuppliesPanel(Encounter encounter)
        {
            bool available = command.AcceptsWorldInput && encounter?.IsProductionSurvival == true;
            openAlliedSupplies.gameObject.SetActive(available);
            alliedSuppliesLabel.text = UiText.Get("AlliedSupplies");
            if (!available) alliedSuppliesPanel.gameObject.SetActive(false);
            if (!alliedSuppliesPanel.gameObject.activeSelf) return;

            var installations = encounter.Installations;
            int count = 0;
            foreach (var value in installations)
                if (encounter.CanPlanRecovery(value) && (!plannedSuppliesOnly || value.RecoveryPlanned)) count++;

            int lastPage = Mathf.Max(0, (count - 1) / SupplyRowsPerPage);
            alliedSuppliesPage = Mathf.Clamp(alliedSuppliesPage, 0, lastPage);
            supplyPrevious.interactable = alliedSuppliesPage > 0;
            supplyNext.interactable = alliedSuppliesPage < lastPage;
            suppliesPageLabel.text = UiText.Get("AlliedSuppliesPage", alliedSuppliesPage + 1, lastPage + 1);
            suppliesCloseLabel.text = UiText.Get("SaveBack");
            suppliesFilterLabel.text = UiText.Get(plannedSuppliesOnly ? "InstallationFilterChecked" : "InstallationFilterUnchecked");
            suppliesEmptyLabel.gameObject.SetActive(count == 0);
            if (count == 0) suppliesEmptyLabel.text = UiText.Get(plannedSuppliesOnly ? "AlliedSuppliesNoPlans" : "AlliedSuppliesEmpty");

            int skip = alliedSuppliesPage * SupplyRowsPerPage;
            int visible = 0;
            foreach (var value in installations)
            {
                if (!encounter.CanPlanRecovery(value) || (plannedSuppliesOnly && !value.RecoveryPlanned)) continue;
                if (skip-- > 0) continue;
                var entry = (value, value.RecoveryPlanned, UiText.IsKorean, value.Owner.name);
                alliedSupplyRows[visible].gameObject.SetActive(true);
                if (alliedSupplyEntries[visible] != entry)
                {
                    alliedSupplyEntries[visible] = entry;
                    var point = value.transform.position;
                    alliedSupplyLabels[visible].text = UiText.Get("AlliedSupplyRow", value.RecoveryPlanned ? "✓ " : "",
                        UiText.Get("Installation" + value.Kind), UiText.MemberDisplayName(value.Owner), point.x, point.z);
                }
                if (++visible == SupplyRowsPerPage) break;
            }
            for (int i = visible; i < SupplyRowsPerPage; i++) alliedSupplyRows[i].gameObject.SetActive(false);
        }

        private void CreateStoragePanel(Transform canvas)
        {
            storagePanel = CreatePanel("Supply storage panel", canvas, new Vector2(.5f, .5f),
                Vector2.zero, new Vector2(416, 350));
            storageTitle = CreateLabel("Supply storage title", storagePanel, 10, 7, 277);
            var close = CreateHudButton(storagePanel, "Close supply storage", 5, out storageCloseLabel, 302, 104);
            close.onClick.AddListener(() => { openStorage = null; RefreshStoragePanel(); });
            storageFeedback = CreateLabel("Supply storage feedback", storagePanel, 10, 316, 396);
            for (int index = 0; index < storageButtons.Length; index++)
            {
                int rowIndex = index;
                bool deposit = index >= UnitInventory.StorageSlots;
                int slot = deposit ? index - UnitInventory.StorageSlots : index;
                var name = deposit ? "Supply storage deposit " : "Supply storage withdraw ";
                var button = storageButtons[index] = CreateHudButton(storagePanel, name + slot, 40 + slot * 33,
                    out storageLabels[index], deposit ? 10 : 211, 195);
                storageLabels[index].resizeTextForBestFit = true;
                storageLabels[index].resizeTextMinSize = 11;
                button.onClick.AddListener(() =>
                {
                    var member = command.ActiveSkillUnit;
                    if (openStorage == null || member != storageMember || !command.AcceptsWorldInput || Time.timeScale <= 0)
                        return;
                    if (pendingMove != null)
                    {
                        RefreshStoragePanel();
                        return;
                    }
                    var source = deposit ? member.Inventory : openStorage.Storage;
                    storageTransferFailed = input.SelectedInstallation != openStorage ||
                        !source.MatchesSlotItem(slot, storageRows[rowIndex].ItemId) ||
                        !command.ActiveEncounter.TransferInstallationStorage(
                            member.GetComponent<Combatant>(), openStorage, deposit, slot);
                    RefreshStoragePanel();
                });
            }
            storagePanel.gameObject.SetActive(false);
        }

        private void RefreshStoragePanel()
        {
            bool available = openStorage != null && input.SelectedInstallation == openStorage && storageMember != null &&
                storageMember == command.ActiveSkillUnit && command.AcceptsWorldInput && Time.timeScale > 0 &&
                command.ActiveEncounter.CanInteractWithInstallation(storageMember.GetComponent<Combatant>(), openStorage);
            storagePanel.gameObject.SetActive(available);
            if (!available)
            {
                openStorage = null;
                return;
            }

            var container = openStorage.Storage;
            var bag = storageMember.Inventory;
            bool blockedTransfer = false;
            bool choosingQuantity = pendingMove != null;
            double now = Time.timeAsDouble;
            int occupied = 0;
            storageCloseLabel.text = UiText.Get("SaveBack");
            for (int index = 0; index < storageButtons.Length; index++)
            {
                bool deposit = index >= UnitInventory.StorageSlots;
                int slot = deposit ? index - UnitInventory.StorageSlots : index;
                var inventory = deposit ? bag : container;
                var target = deposit ? container : bag;
                var item = inventory.At(slot);
                var definition = item?.Definition;
                int cooldown = definition?.Reusable == true
                    ? (int)System.Math.Ceiling(CheckpointNumber.Remaining(item.ReuseReadyAt, now)) : 0;
                int? stackLimit = definition != null && (AutomaticRecoveryItems.Classify(definition) != RecoveryItem.None ||
                    definition.Kind == ItemKind.InfectionCure || definition.Effect is ItemEffect.HealthUp or ItemEffect.Mobility)
                    ? inventory.GeneralStackLimit(definition) : null;
                var row = (definition, inventory.Quantity(slot), UiText.IsKorean, item?.InstanceId, cooldown, stackLimit);
                if (!deposit && definition != null) occupied++;
                bool canMove = inventory.CanTransferStorageItem(target, slot);
                storageButtons[index].interactable = !choosingQuantity && canMove;
                blockedTransfer |= definition != null && !bag.IsUsing && !canMove;
                if (storageRows[index] == row && storageLabels[index].text.Length > 0) continue;
                storageRows[index] = row;
                string text = definition == null ? UiText.Get("InventoryEmpty") : UiText.ItemName(definition);
                if (cooldown > 0) text = UiText.Get("InventorySupportCooldown", text, cooldown);
                if (stackLimit is int limit)
                {
                    string stack = UiText.Get("InventoryCappedStack", text, row.Item2, limit);
                    storageLabels[index].text = UiText.Get(deposit ? "StorageDepositStack" : "StorageWithdrawStack", slot + 1, stack);
                }
                else
                    storageLabels[index].text = UiText.Get(deposit ? "StorageDepositSlot" : "StorageWithdrawSlot",
                        slot + 1, text, row.Item2);
            }

            var occupancy = (occupied, container.Capacity, UiText.IsKorean);
            if (storageOccupancy != occupancy)
            {
                storageOccupancy = occupancy;
                storageTitle.text = UiText.Get("StoragePanelTitle", occupied, container.Capacity);
            }
            storageFeedback.text = UiText.Get(choosingQuantity ? "InventoryFinishQuantity" :
                storageTransferFailed ? "StorageTransferUnavailable" :
                blockedTransfer ? "StorageTransferDoesNotFit" : "StorageTransferHelp");
        }
    }
}
