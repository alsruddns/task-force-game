using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.AI;

namespace TaskForce.Rts
{
    public sealed partial class UnitCommand
    {
        private DevelopmentRosterPanel developmentPanel;
        private DevelopmentRoster trainingRoster;
        private readonly List<SquadUnit> trainingUnits = new();
        private readonly Dictionary<SquadUnit, (Vector3 Position, int Floor, float WalkSpeed, StaminaPolicy Stamina, float StaminaBonus,
            SquadMemberCheckpoint Movement)> trainingOriginals = new();
        private float previousTrainingTimeScale;
        private SquadGroupCheckpoint[] preTrainingGroups;
        internal bool DevelopmentMode => DevelopmentQaRequested || developmentPanel != null;
        internal bool DevelopmentTrainingActive => trainingRoster != null;
        internal bool DevelopmentTrainingPaused => DevelopmentTrainingActive && Time.timeScale <= 0;
        internal DevelopmentEnvironment TrainingEnvironment => trainingRoster?.Environment;
        internal StaminaPolicy DevelopmentStaminaPolicy => settings.MovementSettings.Stamina;
        internal ItemDefinition DevelopmentStartingArmor => InventoryCatalog.StartingArmor(settings.combat.coreStartingArmor);

        internal bool PlaceDevelopmentSilenceMarker()
        {
            if (DevelopmentTrainingPaused || DevelopmentSkillMember is not { Health: > 0 } ||
                TrainingEnvironment is not { HasSilenceMarker: false } environment) return false;
            Vector3 point = selection.Selected[0].transform.position;
            if (!DevelopmentPointInMap(point)) return false;
            environment.SetSilenceMarker(point);
            return true;
        }

        internal bool RemoveDevelopmentSilenceMarker()
        {
            if (DevelopmentTrainingPaused || TrainingEnvironment is not { HasSilenceMarker: true } environment) return false;
            environment.SetSilenceMarker(null);
            return true;
        }
        internal float DevelopmentExplorationRange => TrainingEnvironment?.ExplorationRange(
            selection.Selected.Count > 0 ? selection.Selected[0].SightFloor : 1,
            DevelopmentSkillMember?.NightSightBonus ?? 0, DevelopmentSkillMember?.DevelopmentLeaderAura.Sight ?? 0,
            DevelopmentSkillMember?.Design?.Resources?.daySight) ?? 0;

        internal void SetDevelopmentTrainingPaused(bool paused)
        {
            if (!DevelopmentTrainingActive) return;
            if (paused)
            {
                ClearDevelopmentPointAim();
                developmentPanel?.CloseSkillInvestment();
            }
            Time.timeScale = paused || TrainingExpedition?.Rescue.Result != null ? 0f : 1f;
        }
        private bool HasDevelopmentMap => DevelopmentMode && IsMapPreview;
        internal DevelopmentRosterMember DevelopmentSkillMember => selection.Selected.Count > 0
            ? trainingRoster?.StateFor(selection.Selected[0].DeploymentMember) : null;

        internal void CycleDevelopmentActiveMember()
        {
            if (DevelopmentMapOrdersAvailable) selection.CycleSelectedFirst();
        }

        internal bool ReadDevelopmentSkillInput(bool investment, bool cancel, GrowthSkill? slot) =>
            developmentPanel?.HandleSkillInput(investment, cancel, slot) == true;
        internal IReadOnlyList<SquadUnit> DevelopmentTrainingUnits => trainingUnits;
        internal IReadOnlyList<SquadUnit> DevelopmentSelectedUnits => selection.Selected;

        internal bool CanCameraFocusUnit(SquadUnit unit) => unit != null && unit.isActiveAndEnabled && !unit.HasExtracted &&
            (DevelopmentMode ? trainingRoster?.StateFor(unit.DeploymentMember) is { Health: > 0, PracticeInactive: false }
                : unit.TryGetComponent<Combatant>(out var member) && member.Alive);

        internal List<UnitProgression> DevelopmentExperienceRecipients()
        {
            var recipients = new List<UnitProgression>(trainingUnits.Count);
            if (DevelopmentTrainingPaused || DevelopmentSkillMember is not { Health: > 0, PracticeInactive: false } ||
                selection.Selected[0].HasExtracted || !selection.Selected[0].isActiveAndEnabled) return recipients;
            var center = selection.Selected[0].transform.position;
            foreach (var unit in trainingUnits)
            {
                var state = trainingRoster.StateFor(unit.DeploymentMember);
                if (unit.isActiveAndEnabled && trainingRoster.ExperienceSharing.IsEligible(
                    state is { Health: > 0, PracticeInactive: false }, unit.transform.position, center, unit.HasExtracted))
                    recipients.Add(state.Progression);
            }
            return recipients;
        }
        internal bool DevelopmentExperienceFocused => developmentPanel is
            { TrainingExperienceFocused: true } or { TrainingCheckpointFieldFocused: true } or { TrainingDropFieldFocused: true };

        internal bool CancelDevelopmentInventoryDrop() => developmentPanel?.CancelTrainingDrop() == true;
        internal bool DevelopmentPointerOverPanel(Vector2 position) =>
            developmentPanel?.ContainsPointer(position) == true || developmentPanel?.IsOverDevelopmentMap(position) == true;

        internal void ReadDevelopmentMapClick(Vector2 position, bool select, bool move, RtsCameraController camera, bool queued)
        {
            if (developmentPanel?.IsOverDevelopmentMap(position) == true)
                developmentPanel.ReadDevelopmentMapClick(position, select, move, camera, queued);
        }

        internal DevelopmentRosterPanel OpenDevelopmentRoster(bool expandedRoster = false)
        {
            if (developmentPanel != null) return developmentPanel;
            InitializeSceneLighting();
            var hud = FindFirstObjectByType<PrototypeHud>();
            if (hud != null) hud.GameplayCanvas.gameObject.SetActive(false);
            previousTrainingTimeScale = Time.timeScale;
            Time.timeScale = 0;
            developmentPanel = gameObject.AddComponent<DevelopmentRosterPanel>();
            developmentPanel.Open(settings.formation, DevelopmentStaminaPolicy.capacity, this,
                expandedRoster || ExpandedDevelopmentQaRequested);
            return developmentPanel;
        }

        internal bool BeginDevelopmentTraining(DevelopmentRoster roster, bool? permanentNight = null, bool expedition = false)
        {
            if (!DevelopmentMode || roster == null || !roster.Started || !HasDevelopmentMap ||
                ActiveEncounter != null || SandboxMember != null || trainingRoster != null ||
                roster.ExpandedRoster != (developmentPanel?.ExpandedRoster ?? ExpandedDevelopmentQaRequested) ||
                roster.Formation.ValidateRoster() != FormationIssue.None) return false;

            roster.Environment ??= new DevelopmentEnvironment(mapPreview, new System.Random().Next(), permanentNight ?? false);
            roster.ExperienceSharing ??= new ExperienceSharing(MatchExperienceSharingPolicy.Read(mapPreview));
            roster.InitializeExplorationObjectives(mapPreview);
            if (!roster.FacilityRetrieval.Valid) roster.FacilityRetrieval = FacilityRetrievalPolicy.Read(mapPreview);
            if (expedition && roster.Expedition == null)
            {
                roster.Expedition = DevelopmentExpedition.Start(mapPreview, roster.Environment);
                if (roster.Expedition == null) return false;
            }

            foreach (var unit in selection.Units)
            {
                var movement = unit.Navigation;
                trainingOriginals.Add(unit, (unit.transform.position, unit.SightFloor, movement.WalkSpeed,
                    movement.StaminaPolicy, movement.StaminaCapacity - movement.StaminaPolicy.capacity, new SquadMemberCheckpoint
                    {
                        stamina = movement.CheckpointStamina, sprint = movement.SprintRequested,
                        generalJumpRemaining = movement.GeneralJumpRemaining(Time.timeAsDouble)
                    }));
            }
            if (!EnsureDeploymentSlots(roster.Formation.Members.Count))
            {
                trainingOriginals.Clear();
                return false;
            }

            var sceneUnits = selection.Units.ToArray();
            if (sceneUnits.Take(roster.Formation.Members.Count).Any(unit => !unit.Navigation.IsReady ||
                unit.GetComponent<Combatant>() != null))
            {
                RemoveTrainingClones(sceneUnits);
                trainingOriginals.Clear();
                return false;
            }

            selection.Clear();
            preTrainingGroups = selection.CaptureGroups();
            selection.ClearGroups();
            trainingRoster = roster;
            developmentEnvironmentParts = new DevelopmentEnvironmentPartSession(gameObject.scene);
            DevelopmentBoardingStatus = null;
            if (permanentNight.HasValue)
            {
                var world = roster.Environment.World;
                var state = world.Snapshot;
                state.permanentNight = permanentNight.Value;
                world.TryRestore(state);
            }
            InitializeDevelopmentSupply();
            roster.InstallationContactFloor = SameDevelopmentInventoryFloor;
            PopulateDevelopmentFixedSupplies(roster);
            Time.timeScale = 1;
            var startingArmor = DevelopmentStartingArmor;
            for (int index = 0; index < sceneUnits.Length; index++)
            {
                var unit = sceneUnits[index];
                if (index >= roster.Formation.Members.Count)
                {
                    selection.Unregister(unit);
                    unit.gameObject.SetActive(false);
                    continue;
                }

                var state = roster.StateFor(roster.Formation.Members[index]);
                state.IssueDevelopmentStartingEquipment(startingArmor);
                unit.DeploymentMember = state.Member;
                unit.Progression = state.Progression;
                unit.Inventory = state.Inventory;
                unit.Navigation.Stop();
                unit.Navigation.SetTrainingEnvironment(roster.Environment);
                unit.Navigation.SetStaminaPolicy(roster.Stamina);
                state.BindNavigation(unit.Navigation);
                state.TrainingSupportUnit = unit;
                state.BindRadioCooldown(() => DevelopmentRadioReductionAt(unit.transform.position));
                state.BindDevelopmentLeaderAura(() => ReadDevelopmentLeaderAura(unit));
                unit.Navigation.RestoreMovementState(new SquadMemberCheckpoint { stamina = state.StaminaCapacity }, 0);
                trainingUnits.Add(unit);
            }

            roster.PrepareInitialDeployment(trainingUnits, ResolveDevelopmentItem, settings.supplies.pickupDistance);
            BindDevelopmentLeader();
            RefreshDevelopmentNavigationStats();
            selection.SelectionChanged += SyncDevelopmentSelection;
            SelectDevelopmentMember(roster.Selected?.Member ?? roster.Formation.Leader);
            InitializeDevelopmentMap();
            ApplySceneLighting();
            return true;
        }

        internal void SelectDevelopmentMember(SquadFormation.Member member, bool focusCamera = true)
        {
            var unit = trainingUnits.Find(candidate => candidate.DeploymentMember == member);
            if (unit == null || !unit.isActiveAndEnabled || unit.HasExtracted) return;
            selection.SelectSingle(unit, false);
            if (focusCamera)
                FindFirstObjectByType<RtsCameraController>()?.FocusMapPoint(unit.transform.position);
        }

        internal void SelectDevelopmentSquad()
        {
            if (DevelopmentTrainingActive && !DevelopmentTrainingPaused) selection.SelectSquad();
        }

        internal bool IsDevelopmentMemberSelected(SquadFormation.Member member) =>
            selection.Selected.Any(unit => unit.DeploymentMember == member);

        internal void AdvanceDevelopmentQueuedMoves()
        {
            if (!DevelopmentTrainingActive || DevelopmentTrainingPaused) return;
            foreach (var unit in trainingUnits)
            {
                if (!unit.isActiveAndEnabled || unit.HasExtracted ||
                    trainingRoster.StateFor(unit.DeploymentMember) is not { Health: > 0, PracticeInactive: false } member ||
                    member.QueuedMoves.Count == 0 || member.Inventory.IsUsing) continue;
                var navigation = unit.Navigation;
                if (!navigation.IsReady || navigation.ActionBlocked || !navigation.PathFinished(out _)) continue;

                var status = TryStartDevelopmentWaypoint(navigation, member.QueuedMoves.Dequeue());
                if (status == MoveCommandStatus.Success) OnDevelopmentMovementAccepted(unit, keepQueuedMoves: true);
                else developmentPanel?.ReportDevelopmentQueuedMoveFailure(member.Member.Name, status);
            }
        }

        private MoveCommandStatus TryStartDevelopmentWaypoint(UnitNavigation navigation, Vector3 requested)
        {
            if (!DevelopmentPointInMap(requested)) return MoveCommandStatus.InvalidDestination;
            if (!navigation.TrySpawnPosition(requested, settings.MovementSettings.sampleRadius, out var destination) ||
                DevelopmentSupplyFloors?.AllowsMoveSnap(requested, destination) == false)
                return MoveCommandStatus.NoWalkableFloor;
            if (!DevelopmentPointInMap(destination)) return MoveCommandStatus.InvalidDestination;

            var path = new NavMeshPath();
            return navigation.TryPlan(destination, path) &&
                navigation.TryApply(destination, path, fromQueue: true, ordinaryTravel: true)
                ? MoveCommandStatus.Success : MoveCommandStatus.NoCompletePath;
        }

        private bool CancelSelectedDevelopmentQueuedMoves()
        {
            bool cancelled = false;
            foreach (var unit in selection.Selected)
            {
                var queue = trainingRoster.StateFor(unit.DeploymentMember).QueuedMoves;
                if (queue.Count == 0) continue;
                queue.Clear();
                unit.Navigation.Stop();
                cancelled = true;
            }
            return cancelled;
        }

        internal void ToggleDevelopmentSprint()
        {
            if (!DevelopmentTrainingActive || DevelopmentTrainingPaused) return;
            foreach (var unit in selection.Selected)
                if (trainingRoster.StateFor(unit.DeploymentMember) is { DevelopmentFallInjuryRemaining: 0, DevelopmentActionLocked: false })
                    unit.Navigation.ToggleSprint();
        }

        private void SyncDevelopmentSelection()
        {
            ClearDevelopmentPointAim();
            if (selection.Selected.Count > 0)
                trainingRoster?.Select(selection.Selected[0].DeploymentMember);
            developmentPanel?.OnTrainingSelectionChanged();
        }

        internal void EndDevelopmentTraining()
        {
            if (trainingRoster == null) return;
            CancelManualAid();
            StopDevelopmentScoutMarkers();
            StopDevelopmentInstallations();
            StopDevelopmentSupply();
            developmentEnvironmentParts.ReturnToBaseline();
            developmentEnvironmentParts = null;
            selection.SelectionChanged -= SyncDevelopmentSelection;
            selection.Clear();
            foreach (var unit in trainingUnits)
            {
                unit.Navigation.Stop();
                unit.Navigation.CancelSprint();
                unit.Navigation.ResetGeneralJumpCooldown();
                unit.Navigation.SetTrainingEnvironment(null);
                var state = trainingRoster.StateFor(unit.DeploymentMember);
                state?.BindRadioCooldown(null);
                state?.BindDevelopmentLeaderAura(null);
                state?.BindNavigation(null);
                if (state != null) state.TrainingSupportUnit = null;
                unit.DeploymentMember = null;
                unit.IsLeader = false;
                unit.HasExtracted = false;
                unit.Progression = null;
                unit.Inventory = null;
            }
            RemoveTrainingClones(trainingUnits);
            foreach (var original in trainingOriginals)
            {
                var unit = original.Key;
                unit.gameObject.SetActive(true);
                selection.Register(unit);
                var baseline = original.Value;
                var movement = unit.Navigation;
                if (movement.IsReady) movement.Agent.Warp(baseline.Position);
                unit.SetSightFloor(baseline.Floor);
                movement.SetWalkSpeed(baseline.WalkSpeed);
                movement.SetStaminaPolicy(baseline.Stamina);
                movement.SetStaminaBonus(baseline.StaminaBonus);
                movement.RestoreMovementState(baseline.Movement, Time.timeAsDouble);
            }
            selection.RestoreGroups(preTrainingGroups, id => selection.Units.First(unit => unit.UnitId == id));
            preTrainingGroups = null;
            trainingOriginals.Clear();
            trainingUnits.Clear();
            developmentLeaderUnit = null;
            developmentLeaderAuraDefinition = default;
            developmentMapRegions.Clear();
            trainingRoster = null;
            ApplySceneLighting();
            Time.timeScale = 0;
        }

        private void RemoveTrainingClones(IEnumerable<SquadUnit> units)
        {
            foreach (var unit in units)
            {
                if (trainingOriginals.ContainsKey(unit)) continue;
                selection.Unregister(unit);
                unit.gameObject.SetActive(false);
                Destroy(unit.gameObject);
            }
        }

        internal void CloseDevelopmentRoster()
        {
            EndDevelopmentTraining();
            Time.timeScale = previousTrainingTimeScale;
            developmentPanel = null;
        }
    }
}
