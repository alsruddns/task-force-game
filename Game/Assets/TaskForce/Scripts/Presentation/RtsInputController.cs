using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace TaskForce.Rts
{
    public sealed partial class RtsInputController : MonoBehaviour
    {
        [SerializeField] private RtsPrototypeSettings settings;
        [SerializeField] private InputActionAsset inputActions;
        [SerializeField] private RtsCameraController cameraController;
        internal RtsCameraController CameraController => cameraController;
        [SerializeField] private UnitSelection selection;
        [SerializeField] private UnitCommand command;
        [SerializeField] private SelectionBox selectionBox;
        [SerializeField] private LayerMask selectionRayMask;
        [SerializeField] private LayerMask movementRayMask;
        [SerializeField] private LayerMask groundMask;

        private readonly List<RaycastResult> uiHits = new();
        private InputActionAsset activeActions;
        private InputAction pan;
        private InputAction tilt;
        private InputAction pointer;
        private InputAction select;
        private InputAction moveOrder;
        private InputAction shift;
        private EventSystem raycastEventSystem;
        private PointerEventData uiPointer;
        private bool targeting;
        internal bool PreparingJump { get; private set; }
        private MapFloorRules GeneralJumpFloors => command.FloorRules ?? command.ActiveEncounter?.PlacementFloors;
        internal bool CanAimGeneralJump => selection.Selected.Count == 1 && GeneralJumpFloors != null &&
            MapFloorRules.CanPrepareGeneralJump(selection.Selected[0], out _);
        internal bool HasLinkedGeneralJumpLandings => GeneralJumpFloors?.HasGeneralJumpLinks == true;
        internal event System.Action JumpPreparationChanged;
        internal event System.Action<SkillResult> RescueOrderIssued;
        private bool placingTestFlare;
        private bool placingMarker;
        private SquadUnit itemSource;
        private int itemSlot;
        private ItemInstance aimedItem;
        private float placementYaw;
        private bool inventoryShown = true;
        private bool menuWasOpen;
        private (int Slot, Key Key, double Time)? previousGroupTap;
        internal bool InventoryShown => inventoryShown || (!command.HasMapSettlement &&
            command.Display.Shortcuts[ShortcutAction.Inventory] == Key.None);
        internal void CloseDetailedInventoryByDefault() => inventoryShown = false;
        internal void OpenDetailedInventory() => inventoryShown = true;
        internal void ToggleInventory()
        {
            inventoryShown = !inventoryShown;
            UnityEngine.EventSystems.EventSystem.current?.SetSelectedGameObject(null);
        }
        internal bool QueueModifierHeld => command.Display.Shortcuts.IsDefault(ShortcutAction.QueueModifier)
            ? shift?.IsPressed() == true : Held(Keyboard.current, ShortcutAction.QueueModifier);

        internal InstalledStructure SelectedInstallation { get; private set; }
        internal string SelectedPlacementMarker { get; private set; }

        internal void SelectInstallation(InstalledStructure value)
        {
            SelectedInstallation = value;
            SelectedPlacementMarker = null;
        }

        internal bool SelectPlacementMarker(Vector3 point)
        {
            SelectedPlacementMarker = null;
            var encounter = command.ActiveEncounter;
            var actor = command.ActiveSkillUnit?.GetComponent<Combatant>();
            if (encounter?.TrySelectDemolitionMarker(actor, point, out var target) != true ||
                !encounter.IsUsablePlacementMarker(target.PlacementMarkerId)) return false;
            SelectedInstallation = null;
            SelectedPlacementMarker = target.PlacementMarkerId;
            return true;
        }
        private bool AimingInstallation => aimedSkill?.Target == SkillTargetKind.Placement ||
            aimedItem?.Definition.Installation.HasValue == true;

        private InstalledStructure PickInstallation(Vector2 screen, bool includeStaticRepair = false)
        {
            var ray = cameraController.ViewCamera.ScreenPointToRay(screen);
            var encounter = command.ActiveEncounter;
            if (encounter?.PlacementFloors == null) return null;
            bool found = encounter.PlacementFloors.Pick(ray, float.PositiveInfinity, Physics.DefaultRaycastLayers, out var hit);
            if (includeStaticRepair &&
                encounter.PickStaticSupportForRepair(ray, found ? hit.distance : float.PositiveInfinity) is { } marker)
                return marker;
            return found ? hit.collider.GetComponentInParent<InstalledStructure>() : null;
        }

        private void OnGUI()
        {
            if (Event.current.type != EventType.Repaint) return;
            if (command.DevelopmentMode)
            {
                DrawDevelopmentRangePreview();
                return;
            }
            DrawSkillRangePreview();
            DrawSupportItemRangePreview();
            var rules = command.ActiveEncounter?.PlacementFloors;
            if (rules == null || !command.Display.Shows(HudDisplay.Placement) || !AimingInstallation || pointer == null ||
                !TryPickGround(pointer.ReadValue<Vector2>(), out var point)) return;
            var unit = skillSource ?? itemSource;
            if (unit == null) return;
            var actor = unit.GetComponent<Combatant>();
            var encounter = command.ActiveEncounter;
            var facility = aimedSkill == ClassSkills.EngineerAirInstallation ? InstallationKind.EngineerAirFacility :
                aimedSkill == ClassSkills.EngineerGroundInstallation ? InstallationKind.EngineerGroundFacility : (InstallationKind?)null;
            bool valid = aimedSkill == ClassSkills.EngineerBarricade ? actor.CanPlaceSkillBarricade(point, placementYaw) :
                aimedSkill == ClassSkills.ReconRadar ? encounter.CanPlaceReconRadar(actor, point) :
                aimedSkill?.Id == ClassSkills.SurveyFacilityId ? actor.CanPlaceSurveyFacility(point) :
                facility.HasValue ? aimedSkill.TryRank(unit.Progression, out var rank) &&
                    actor.CanPlaceEngineerFacility(facility.Value, point, rank) :
                    encounter.CanTargetInstallation(actor, point, aimedItem?.Definition.Installation, placementYaw, Time.timeAsDouble);
            float width = rules.PlacementWidth;
            bool barricade = aimedSkill == ClassSkills.EngineerBarricade ||
                aimedItem?.Definition.Installation == InstallationKind.Barricade;
            var dimensions = barricade ? new Vector2(.45f, .2f) : new Vector2(.325f, .325f);
            var rotation = Quaternion.Euler(0, placementYaw, 0);
            var camera = cameraController.ViewCamera;
            var previousColor = GUI.color;
            var previousMatrix = GUI.matrix;
            GUI.color = valid ? new Color(.2f, 1, .45f, .68f) : new Color(1, .2f, .2f, .68f);
            for (int i = 0; i < 4; i++)
            {
                Vector2 a = Corner(i);
                Vector2 b = Corner((i + 1) % 4);
                var delta = b - a;
                GUIUtility.RotateAroundPivot(Mathf.Atan2(delta.y, delta.x) * Mathf.Rad2Deg, a);
                GUI.DrawTexture(new Rect(a.x, a.y, delta.magnitude, 3), Texture2D.whiteTexture);
                GUI.matrix = previousMatrix;
            }
            var label = camera.WorldToScreenPoint(point + Vector3.up * 2);
            UiText.DrawMarker(new Rect(label.x, Screen.height - label.y, 180, 24), "InstallationRotate");
            GUI.color = previousColor;

            Vector2 Corner(int i)
            {
                float x = i is 0 or 3 ? -dimensions.x : dimensions.x;
                float z = i < 2 ? -dimensions.y : dimensions.y;
                var p = camera.WorldToScreenPoint(point + rotation * (width * new Vector3(x, .03f, z)));
                return new Vector2(p.x, Screen.height - p.y);
            }
        }
        internal bool PlacingMarker => placingMarker;
        internal event System.Action<MapPlacementResult> MarkerPlacementResult;

        internal void ToggleMarkerPlacement()
        {
            if (!command.AcceptsWorldInput || command.FloorRules?.HasPlacementMarker != true) return;
            bool begin = !placingMarker;
            CancelGesture();
            if (!begin) return;
            EventSystem.current?.SetSelectedGameObject(null);
            placingMarker = true;
        }

        internal event System.Action<bool> TestFlarePlacementChanged;

        internal void ToggleTestFlarePlacement()
        {
            if (!command.AcceptsWorldInput) return;
            bool begin = !placingTestFlare;
            CancelGesture();
            if (!begin) return;

            EventSystem.current?.SetSelectedGameObject(null);
            placingTestFlare = true;
            TestFlarePlacementChanged?.Invoke(true);
        }
        private PrototypeHud cameraHud;
        private bool selecting;
        private bool toggleSelection;
        private Vector2 start;

        private void Awake()
        {
            cameraController.BindDisplay(command);
            if (Application.platform == RuntimePlatform.WindowsPlayer && command.HasMapSettlement)
                Application.runInBackground = true;
            activeActions = Instantiate(inputActions);
            InputActionMap map = activeActions.FindActionMap("RTS", true);
            pan = map.FindAction("Pan", true);
            tilt = map.FindAction("Tilt", true);
            pointer = map.FindAction("Pointer", true);
            select = map.FindAction("Select", true);
            moveOrder = map.FindAction("MoveOrder", true);
            shift = map.FindAction("Shift", true);
        }

        private void Start() => cameraHud = FindFirstObjectByType<PrototypeHud>();

        private void OnEnable()
        {
            activeActions.Enable();
            selection.SelectionChanged += CancelJumpPreparation;
            selection.SelectionChanged += ClearGroupTap;
            selection.SelectionChanged += ClearRangePreview;
            selection.SelectionChanged += CancelSelectionBoundAim;
            if (command != null)
            {
                command.ItemAimRequested += BeginItemAim;
                selection.SelectionChanged += command.CancelResearchOutsideActiveSelection;
            }
        }

        private void CancelSelectionBoundAim()
        {
            command.CancelManualAid();
            if (UnitCommand.UsesManualAidTarget(aimedItem?.Definition) ||
                (aimedSkill == ClassSkills.InfiltrationFloorMove && skillSource != command.ActiveSkillUnit))
                CancelGesture();
        }

        private void BeginItemAim(SquadUnit source, int slot, ItemInstance item)
        {
            CancelGesture();
            itemSource = source;
            itemSlot = slot;
            aimedItem = item;
            rangePreviewSource = source;
        }

        private void OnDisable()
        {
            SetCursorConfinement(false);
            if (command != null) command.ItemAimRequested -= BeginItemAim;
            if (selection != null)
            {
                selection.SelectionChanged -= CancelJumpPreparation;
                selection.SelectionChanged -= ClearGroupTap;
                selection.SelectionChanged -= ClearRangePreview;
                selection.SelectionChanged -= CancelSelectionBoundAim;
                if (command != null) selection.SelectionChanged -= command.CancelResearchOutsideActiveSelection;
            }
            ClearGroupTap();
            if (activeActions != null)
                activeActions.Disable();
            CancelGesture();
        }

        private void OnDestroy() => Destroy(activeActions);

        private void OnApplicationFocus(bool focused)
        {
            if (!focused)
            {
                SetCursorConfinement(false);
                cameraHud?.CancelInventoryPointerInteraction();
                ClearGroupTap();
                CancelGesture();
            }
        }

        private bool ownsCursorConfinement;

        private void SetCursorConfinement(bool confine)
        {
            if (confine)
            {
                if (Cursor.lockState != CursorLockMode.Confined) Cursor.lockState = CursorLockMode.Confined;
                ownsCursorConfinement = true;
            }
            else if (ownsCursorConfinement)
            {
                if (Cursor.lockState == CursorLockMode.Confined) Cursor.lockState = CursorLockMode.None;
                ownsCursorConfinement = false;
            }
        }

        internal event System.Action<SupplyActionResult> InventorySlotUsed;

        internal bool ReadDevelopmentUiPointer(Vector2 position, bool selectPressed, bool movePressed)
        {
            if (!command.DevelopmentPointerOverPanel(position)) return false;
            if (!AimingManualAid || movePressed) CancelGesture();
            command.ReadDevelopmentMapClick(position, selectPressed, movePressed, cameraController, queued: QueueModifierHeld);
            return true;
        }

        private void ReadDevelopmentTrainingInput(Keyboard keys)
        {
            if (command.DevelopmentTrainingActive && Application.isFocused && Pressed(keys, ShortcutAction.Pause))
            {
                ClearGroupTap();
                command.SetDevelopmentTrainingPaused(!command.DevelopmentTrainingPaused);
                CancelGesture();
                return;
            }
            if (!command.DevelopmentTrainingActive || Time.timeScale <= 0 || !Application.isFocused)
            {
                ClearGroupTap();
                if (selecting) CancelGesture();
                return;
            }
            if (Pressed(keys, ShortcutAction.Cancel) && command.CancelDevelopmentInventoryDrop()) return;
            if (command.DevelopmentExperienceFocused) keys = null;
            if (ReadDevelopmentSkillKeys(keys))
            {
                CancelGesture();
                return;
            }
            Vector2 position = pointer.ReadValue<Vector2>();
            bool overUi = command.DevelopmentPointerOverPanel(position);
            if (ReadCameraSelectionKeys(keys, !overUi && command.DevelopmentMapOrdersAvailable, Application.isFocused)) return;
            if (ReadGroupShortcuts(keys, Application.isFocused, overUi, null, Time.unscaledTimeAsDouble)) return;
            if (!overUi && command.DevelopmentMapOrdersAvailable && Pressed(keys, ShortcutAction.CycleUnit))
            {
                CancelGesture();
                command.CycleDevelopmentActiveMember();
                return;
            }
            if (ReadDevelopmentUiPointer(position, select.WasPressedThisFrame(), moveOrder.WasPressedThisFrame()))
                return;
            if (keys != null && !overUi)
            {
                for (int slot = 0; slot < UnitInventory.GeneralSlots; slot++)
                {
                    if (!Pressed(keys, ShortcutBindings.InventorySlot(slot))) continue;
                    InventorySlotUsed?.Invoke(command.SelectManualInventorySlot(slot));
                    return;
                }
            }
            if (UnitCommand.UsesManualAidTarget(aimedItem?.Definition))
            {
                if (moveOrder.WasPressedThisFrame()) CancelGesture();
                else if (select.WasPressedThisFrame()) ConfirmManualAidTarget(PickUnit(position));
                return;
            }
            if (Pressed(keys, ShortcutAction.Jump))
            {
                if (!command.CancelDevelopmentJump()) command.BeginDevelopmentJump();
                CancelGesture();
                return;
            }
            if (command.DevelopmentJumpAiming)
            {
                if (moveOrder.WasPressedThisFrame()) command.CancelDevelopmentJump();
                else if (select.WasPressedThisFrame())
                {
                    if (TryPickGround(position, out var landing)) command.ConfirmDevelopmentJump(landing);
                    else command.CancelDevelopmentJump();
                }
                return;
            }
            if (command.DevelopmentBioMarkerAiming)
            {
                if (moveOrder.WasPressedThisFrame()) command.CancelDevelopmentBioMarker();
                else if (select.WasPressedThisFrame() && TryPickGround(position, out var markerPoint))
                    command.ConfirmDevelopmentBioMarker(markerPoint);
                return;
            }
            if (command.DevelopmentInstallationAiming)
            {
                if (moveOrder.WasPressedThisFrame()) command.CancelDevelopmentInstallation();
                else if (select.WasPressedThisFrame() && TryPickGround(position, out var installationPoint))
                {
                    var right = cameraController.ViewCamera.transform.right;
                    float yaw = Mathf.Atan2(-right.z, right.x) * Mathf.Rad2Deg;
                    command.ConfirmDevelopmentInstallation(installationPoint, yaw);
                }
                return;
            }
            if (command.DevelopmentSupportAiming)
            {
                if (moveOrder.WasPressedThisFrame()) command.CancelDevelopmentSupport();
                else if (select.WasPressedThisFrame())
                {
                    if (command.DevelopmentMedicSupportAiming)
                    {
                        if (PickUnit(position)?.DeploymentMember is { } target)
                            command.ConfirmDevelopmentMedicSupport(target.Id);
                    }
                    else if (!command.DevelopmentRevivalAiming && TryPickGround(position, out var supportPoint))
                        command.ConfirmDevelopmentSupport(supportPoint);
                }
                return;
            }
            if (command.DevelopmentSupplyAiming)
            {
                if (moveOrder.WasPressedThisFrame()) command.CancelDevelopmentSupply();
                else if (select.WasPressedThisFrame() && TryPickGround(position, out var supplyPoint))
                {
                    var right = cameraController.ViewCamera.transform.right;
                    float yaw = Mathf.Atan2(-right.z, right.x) * Mathf.Rad2Deg;
                    command.ConfirmDevelopmentSupply(supplyPoint, yaw: yaw);
                }
                return;
            }
            if (Pressed(keys, ShortcutAction.Pickup))
            {
                command.TakeDevelopmentSupply();
                return;
            }
            ReadCameraZoom(keys);
            if (Pressed(keys, ShortcutAction.Sprint)) command.ToggleDevelopmentSprint();
            ReadCameraMotion(keys, position, null, false);
            if (select.WasPressedThisFrame())
            {
                selecting = true;
                start = position;
                toggleSelection = QueueModifierHeld;
            }
            if (selecting && select.IsPressed() && IsDrag(position)) selectionBox.Show(start, position);
            if (selecting && select.WasReleasedThisFrame())
            {
                if (IsDrag(position))
                    selection.SelectRectangle(cameraController.ViewCamera, SelectionGeometry.ScreenRect(start, position), toggleSelection);
                else
                    selection.SelectSingle(PickUnit(position), toggleSelection);
                CancelGesture();
            }
            if (moveOrder.WasPressedThisFrame()) IssueDevelopmentWorldMove(position, QueueModifierHeld);
        }

        internal void IssueDevelopmentWorldMove(Vector2 position, bool queued)
        {
            if (!command.DevelopmentMapOrdersAvailable) return;
            if (!queued && command.PickDevelopmentSupply(cameraController.ViewCamera, position) is { } supply)
            {
                command.RequestDevelopmentSupplyPickup(supply);
                return;
            }
            if (TryPickGround(position, out var point))
            {
                command.ClearDevelopmentPointAim();
                if (queued) command.QueueSelectedMove(point);
                else command.MoveSelected(point);
            }
            else command.RejectInvalidDestination();
        }

        private void Update()
        {
            if (Application.platform == RuntimePlatform.WindowsPlayer && !Application.isBatchMode)
            {
                bool focused = Application.isFocused;
                SetCursorConfinement(focused && command.HasMapSettlement && command.AcceptsWorldInput);
                if (!focused) return;
            }
            var keys = Keyboard.current;
            if (command.DevelopmentMode)
            {
                ReadDevelopmentTrainingInput(keys);
                return;
            }
            var menu = command.GetComponent<FormationPanel>();
            if (ReadControlShortcuts(menu, keys, Application.isFocused))
            {
                ClearGroupTap();
                return;
            }
            if (menu?.BlocksWorldInput == true || !command.AcceptsWorldInput || command.SandboxMember != null)
                ClearGroupTap();
            if (menu?.SaveMenuOpen == true)
            {
                if (!menuWasOpen) CancelGesture();
                menuWasOpen = true;
                return;
            }
            menuWasOpen = false;
            if (cameraHud?.BlocksWorldInventoryDragInput == true) return;
            if (cameraHud?.MapNotesOpen == true || menu?.BlocksWorldInput == true)
            {
                CancelGesture();
                return;
            }
            if (command.SandboxMember != null)
            {
                ReadSandboxInput(keys);
                return;
            }
            if (!command.AcceptsWorldInput || Time.timeScale <= 0)
            {
                CancelJumpPreparation();
                return;
            }
            Vector2 position = pointer.ReadValue<Vector2>();
            var focus = EventSystem.current?.currentSelectedGameObject?.GetComponentInParent<Selectable>();
            bool overUi = IsOverUi(position);
            if (ReadCameraSelectionKeys(keys, command.HasMapSettlement && !overUi && focus == null &&
                cameraHud?.SkillInvestmentOpen != true && cameraHud?.LiveGrowthPlanOpen != true, Application.isFocused)) return;
            // A HUD button can keep focus when the pointer returns to the map during a support preview.
            bool supportPlacement = aimedItem?.Definition.Installation is { } kind &&
                (InstalledStructure.SupportsRecoveryPlanning(kind) || kind == InstallationKind.Campfire);
            bool supportItemFocus = focus is Button && (AimingManualAid || supportPlacement);
            if (!overUi && (focus == null || supportItemFocus)) ReadCameraZoom(keys);
            if (!overUi && focus == null)
            {
                if (Pressed(keys, ShortcutAction.Prone)) command.ToggleProneSelected();
                else if (Pressed(keys, ShortcutAction.Sprint)) command.ToggleSprintSelected();
            }

            ReadCameraMotion(keys, position, focus, overUi);
            if (command.IsMapPreview && !overUi && focus == null)
            {
                if (Pressed(keys, ShortcutAction.Inventory)) ToggleInventory();
                if (Pressed(keys, ShortcutAction.Pickup)) InventorySlotUsed?.Invoke(command.TakeNearbySupply());
            }
            if (command.IsMapPreview && !overUi && focus == null && Pressed(keys, ShortcutAction.Jump) &&
                selection.Selected.Count > 0)
            {
                bool begin = !PreparingJump;
                CancelGesture();
                if (begin) SetJumpPreparation(true);
                return;
            }

            ReadSkillKeys(keys, overUi, focus);
            bool worldOrderPressed = command.Display.Shortcuts.IsDefault(ShortcutAction.WorldCommand)
                ? moveOrder.WasPressedThisFrame()
                : focus == null && Pressed(keys, ShortcutAction.WorldCommand);
            if (overUi && (cameraHud?.PointerOverMinimap(position) == true ||
                cameraHud?.PointerOverQuickDisplay(position) == true) &&
                (select.WasPressedThisFrame() || moveOrder.WasPressedThisFrame() || worldOrderPressed))
                return;
            ReadGroupShortcuts(keys, Application.isFocused, overUi, focus, Time.unscaledTimeAsDouble);
            if (menu?.BlocksWorldInput == true)
            {
                CancelGesture();
                return;
            }
            if (keys != null && command.IsMapPreview && !overUi && focus == null)
            {
                for (int slot = 0; slot < UnitInventory.SlotCount; slot++)
                {
                    if (!Pressed(keys, ShortcutBindings.InventorySlot(slot))) continue;
                    InventorySlotUsed?.Invoke(command.SelectManualInventorySlot(slot));
                    break;
                }
            }
            if (keys != null && !overUi)
            {
                if (Pressed(keys, ShortcutAction.Stop) || Pressed(keys, ShortcutAction.Hold))
                {
                    CancelGesture();
                    command.Issue(Pressed(keys, ShortcutAction.Stop) ? Order.Stop : Order.Hold);
                }
                else if (Pressed(keys, ShortcutAction.TargetCommand) && selection.Selected.Count > 0)
                    BeginSelectionMode();
            }
            if (AimingCompanionWork)
            {
                if (worldOrderPressed || moveOrder.WasPressedThisFrame())
                {
                    if (!overUi && companionWork == CompanionWork.Pickup) ConfirmCompanionWork(position);
                    else CancelCompanionTarget();
                }
                else if (select.WasPressedThisFrame() && !overUi) ConfirmCompanionWork(position);
                return;
            }
            if (PreparingJump)
            {
                if (worldOrderPressed || moveOrder.WasPressedThisFrame()) CancelGesture();
                else if (select.WasPressedThisFrame() && !overUi)
                {
                    if (CanAimGeneralJump) ConfirmGeneralJump(position);
                    else CancelGesture();
                }
                return;
            }
            if (worldOrderPressed)
            {
                if (aimedItem != null || aimedSkill != null)
                {
                    CancelEngineerCompanionChoice();
                    CancelGesture();
                    return;
                }
                targeting = false;
                placingMarker = false;
                CancelTestFlarePlacement();
            }

            if (aimedSkill != null && select.WasPressedThisFrame())
            {
                if (!overUi) ConfirmAimedSkill(position);
                return;
            }
            if (aimedItem != null && select.WasPressedThisFrame())
            {
                if (!overUi)
                {
                    if (UnitCommand.UsesManualAidTarget(aimedItem.Definition)) ConfirmManualAidTarget(PickUnit(position));
                    else ConfirmInventoryPoint(TryPickGround(position, out var itemPoint) ? itemPoint : null);
                }
                return;
            }

            if (placingMarker && select.WasPressedThisFrame())
            {
                if (!overUi)
                {
                    var result = TryPickGround(position, out var placement)
                        ? command.FloorRules.RequestPlacement(placement) : MapPlacementResult.UnsupportedFloor;
                    MarkerPlacementResult?.Invoke(result);
                    CancelGesture();
                }
                return;
            }
            if (placingTestFlare && select.WasPressedThisFrame())
            {
                if (!overUi && TryPickGround(position, out var point))
                {
                    command.GetComponent<Encounter>().AddTestFlare(point);
                    CancelTestFlarePlacement();
                }
                return;
            }
            if (targeting && select.WasPressedThisFrame())
            {
                targeting = false;
                if (overUi || SelectGroundSupplyEffectTarget(position)) return;
                if (Physics.Raycast(cameraController.ViewCamera.ScreenPointToRay(position), out var hit))
                {
                    var target = hit.collider.GetComponentInParent<Combatant>();
                    if (target != null && target.Enemy && target.Alive) command.Issue(Order.Attack, target);
                }
                return;
            }

            if (select.WasPressedThisFrame())
            {
                CancelGesture();
                selecting = !IsOverUi(position);
                if (selecting)
                {
                    SelectInstallation(PickInstallation(position));
                    if (SelectedInstallation != null || (TryPickGround(position, out var markerPoint) && SelectPlacementMarker(markerPoint)))
                    {
                        selecting = false;
                        return;
                    }
                }
                start = position;
                toggleSelection = QueueModifierHeld;
            }

            if (selecting && select.IsPressed() && IsDrag(position))
                selectionBox.Show(start, position);

            if (selecting && select.WasReleasedThisFrame())
            {
                if (!IsOverUi(position))
                {
                    if (IsDrag(position))
                        selection.SelectRectangle(cameraController.ViewCamera, SelectionGeometry.ScreenRect(start, position), toggleSelection);
                    else
                        selection.SelectSingle(PickUnit(position), toggleSelection);
                }

                CancelGesture();
            }

            if (worldOrderPressed && !IsOverUi(position))
                IssueWorldMove(position);
        }

        internal bool AimingManualAid => UnitCommand.UsesManualAidTarget(aimedItem?.Definition);

        private bool CancelManualAidAim()
        {
            if (!UnitCommand.UsesManualAidTarget(aimedItem?.Definition)) return false;
            CancelGesture();
            return true;
        }

        internal void ConfirmManualAidTarget(SquadUnit recipient)
        {
            var result = command.ConfirmManualAid(itemSource, itemSlot, aimedItem, recipient);
            InventorySlotUsed?.Invoke(result);
            CancelGesture();
        }

        internal void ConfirmInventoryPoint(Vector3? point)
        {
            if (aimedItem == null) return;
            var result = point.HasValue
                ? command.PlaceInventoryFlare(itemSource, itemSlot, aimedItem, point.Value, placementYaw)
                : SupplyActionResult.ItemUnavailable;
            InventorySlotUsed?.Invoke(result);
            CancelGesture();
        }

        private void ReadSandboxInput(Keyboard keys)
        {
            if (!command.AcceptsSandboxInput) return;
            Vector2 position = pointer.ReadValue<Vector2>();
            bool overUi = IsOverUi(position);
            var focus = EventSystem.current?.currentSelectedGameObject?.GetComponentInParent<Selectable>();
            ReadCameraMotion(keys, position, focus, overUi);
            if (!overUi && focus is not InputField)
            {
                ReadCameraZoom(keys);
                bool move = command.Display.Shortcuts.IsDefault(ShortcutAction.WorldCommand)
                    ? moveOrder.WasPressedThisFrame() : Pressed(keys, ShortcutAction.WorldCommand);
                if (command.SandboxMonsterPreviewAiming)
                {
                    if (move) command.CancelSandboxMonsterPreview();
                    else if (select.WasPressedThisFrame()) ConfirmSandboxMonsterPreview(position);
                }
                else if (command.SandboxInstallationAiming)
                {
                    if (move) command.CancelSandboxInstallationWork();
                    else if (select.WasPressedThisFrame()) ConfirmSandboxInstallation(position);
                }
                else if (move) IssueWorldMove(position);
            }
        }

        internal void ConfirmSandboxMonsterPreview(Vector2 pointer) =>
            command.ConfirmSandboxMonsterPreview(TryPickGround(pointer, out var point) ? point : null);

        internal void ConfirmSandboxInstallation(Vector2 pointer) =>
            command.ConfirmSandboxInstallation(TryPickGround(pointer, out var point) ? point : null);

        private void ClearGroupTap() => previousGroupTap = null;

        internal bool ReadGroupShortcuts(Keyboard keys, bool focused, bool overUi, Selectable focus, double now)
        {
            bool canUseGroups = command.DevelopmentTrainingActive ? command.DevelopmentMapOrdersAvailable :
                command.AcceptsWorldInput && command.GetComponent<FormationPanel>()?.BlocksWorldInput != true;
            if (!focused || overUi || focus != null || keys == null || !command.HasMapSettlement || !canUseGroups)
            {
                ClearGroupTap();
                return false;
            }

            bool assigning = command.Display.Shortcuts.IsDefault(ShortcutAction.GroupAssignModifier)
                ? keys.ctrlKey.isPressed : Held(keys, ShortcutAction.GroupAssignModifier);
            if (assigning) ClearGroupTap();
            for (int slot = 0; slot < ShortcutBindings.GroupCount; slot++)
            {
                Key key = command.Display.Shortcuts[ShortcutBindings.Group(slot)];
                if (key == Key.None || !keys[key].wasPressedThisFrame) continue;
                if (assigning) selection.SetGroup(slot);
                else SelectGroupByKey(slot, key, now);
                return true;
            }

            // A digit that was unbound or reassigned also breaks a sequence.
            for (Key digit = Key.Digit1; digit <= Key.Digit0; digit++)
                if (keys[digit].wasPressedThisFrame) { ClearGroupTap(); break; }
            return false;
        }

        private void SelectGroupByKey(int slot, Key key, double now)
        {
            if (previousGroupTap is { } tap && tap.Slot == slot && tap.Key == key &&
                now >= tap.Time && now - tap.Time <= InputSystem.settings.multiTapDelayTime &&
                selection.Selected.Count > 0 && selection.GroupCount(slot) == selection.Selected.Count)
            {
                Vector3 center = Vector3.zero;
                bool sameGroup = true;
                foreach (var unit in selection.Selected)
                {
                    sameGroup &= selection.GroupContains(slot, unit);
                    center += unit.transform.position;
                }
                if (sameGroup)
                {
                    ClearGroupTap();
                    cameraController.FocusMapPoint(center / selection.Selected.Count);
                    return;
                }
            }

            CancelGesture();
            selection.SelectGroup(slot);
            previousGroupTap = selection.Selected.Count > 0 ? (slot, key, now) : null;
        }

        internal bool ReadControlShortcuts(FormationPanel menu, Keyboard keys, bool focused)
        {
            if (!focused || keys == null) return false;
            if (menu?.SaveMenuOpen == true && menu.ReadShortcutCapture(keys)) return true;
            var textField = EventSystem.current?.currentSelectedGameObject?.GetComponentInParent<InputField>();
            if (cameraHud?.MapNotesOpen == true)
                return Pressed(keys, ShortcutAction.Cancel) && textField?.isFocused != true && HandleEscape();
            if (textField != null &&
                !(Pressed(keys, ShortcutAction.Cancel) && cameraHud?.IsInventoryQuantityField(textField) == true))
                return false;

            if (Pressed(keys, ShortcutAction.Cancel))
            {
                HandleEscape();
                return true;
            }

            if (!Pressed(keys, ShortcutAction.Pause))
            {
                if (menu?.BlocksWorldInput == true || command.SandboxMember != null || !command.AcceptsWorldInput) return false;
                if (Pressed(keys, ShortcutAction.SkillInvestment) && cameraHud?.ToggleSkillInvestment() == true) return true;
                if (Pressed(keys, ShortcutAction.AttributeInvestment) && cameraHud?.ToggleAttributeInvestment() == true) return true;
                if (cameraHud?.AttributeInvestmentOpen == true && Pressed(keys, ShortcutAction.SkillTraining))
                {
                    cameraHud.CloseGrowthInvestment();
                    ToggleSkillPanel();
                    return true;
                }
                return ReadSkillInvestmentKeys(keys);
            }
            if (menu?.SaveMenuOpen == true) menu.ResumeByShortcut();
            else if (menu?.BlocksWorldInput != true && command.SandboxMember == null && command.AcceptsWorldInput &&
                cameraHud?.LiveGrowthPlanOpen != true)
                menu?.TogglePause();
            return true;
        }

        internal void OnWorldPauseOpened()
        {
            menuWasOpen = true;
            CancelGesture();
            cameraHud?.CloseGrowthInvestment();
            cameraHud?.CancelInventoryDrag();
        }

        internal bool TryReadInventoryDropPoint(Vector2 position, out SquadUnit recipient, out Vector3 ground)
        {
            recipient = null;
            ground = default;
            if (!command.AcceptsWorldInput || !cameraController.ViewCamera.pixelRect.Contains(position) ||
                IsOverUi(position)) return false;
            recipient = PickUnit(position);
            return recipient != null || TryPickGround(position, out ground);
        }

        internal bool ReadDevelopmentSkillKeys(Keyboard keys) => keys != null &&
            (Pressed(keys, ShortcutAction.Cancel) ? CancelDevelopmentTrainingGesture() :
                command.ReadDevelopmentSkillInput(Pressed(keys, ShortcutAction.SkillInvestment), false, PressedSkillSlot(keys)));

        internal bool CancelDevelopmentTrainingGesture() =>
            command.CancelDevelopmentInventoryDrop() || CancelManualAidAim() || command.CancelManualAid() || command.ReadDevelopmentSkillInput(false, true, null) || command.CancelDevelopmentJump() || command.CancelDevelopmentRemoval() || command.CancelDevelopmentInstallation() ||
            command.CancelDevelopmentBioMarker() || command.CancelDevelopmentSupport() || command.CancelSelectedDevelopmentRevival() ||
            command.CancelDevelopmentSupply() || command.CancelDevelopmentRangeInspection() ||
            command.CancelDevelopmentItem() || command.CancelSelectedDevelopmentResearch() ||
            command.CancelSelectedDevelopmentPickup() ||
            command.CancelDevelopmentBoarding(stop: true) ||
            command.CancelSelectedQueuedMoves() || command.CancelSelectedAutomaticPickup();

        private GrowthSkill? PressedSkillSlot(Keyboard keys) =>
            Pressed(keys, ShortcutAction.SkillQ) ? GrowthSkill.Q :
            Pressed(keys, ShortcutAction.SkillW) ? GrowthSkill.W :
            Pressed(keys, ShortcutAction.SkillE) ? GrowthSkill.E :
            Pressed(keys, ShortcutAction.SkillR) ? GrowthSkill.R :
            Pressed(keys, ShortcutAction.SkillTraining) ? GrowthSkill.Training : null;

        private bool ReadSkillInvestmentKeys(Keyboard keys)
        {
            if (cameraHud?.SkillInvestmentOpen != true) return false;
            GrowthSkill? skill = PressedSkillSlot(keys);
            if (!skill.HasValue) return false;
            cameraHud.InvestFromSkillPanel(skill.Value);
            return true;
        }

        internal bool HandleEscape()
        {
            var menu = command.GetComponent<FormationPanel>();
            if (menu?.SaveMenuOpen == true) return menu.HandleSaveMenuEscape();
            if (menu?.BlocksWorldInput == true) return false;
            if (cameraHud?.CloseMapNotes() == true) return true;
            if (command.SandboxMember != null)
            {
                if (!command.AcceptsSandboxInput) return false;
                if (command.CancelSandboxMonsterPreview() || command.CancelSandboxInstallationWork()) return true;
                if (command.SandboxMember.Inventory?.IsUsing != true) return false;
                command.CancelSandboxRecovery();
                return true;
            }
            if (!command.AcceptsWorldInput || Time.timeScale <= 0f) return false;
            if (cameraHud?.CloseLiveGrowthPlan() == true)
            {
                menu?.SuppressWorldInputForFrame();
                return true;
            }
            if (cameraHud?.CloseInventoryInteraction() == true) return true;
            if (cameraHud?.CloseGrowthInvestment() == true) return true;
            if (AimingCompanionWork)
            {
                CancelCompanionTarget();
                return true;
            }
            if (SelectedRepairCompanion != null || SelectedCargoCompanion != null)
            {
                CloseCompanionWorkPanel();
                return true;
            }
            if (ChoosingSniperMode)
            {
                CancelSniperModeChoice();
                return true;
            }
            if (ChoosingEngineerCompanion)
            {
                CancelEngineerCompanionChoice();
                return true;
            }
            if (PreparingJump || aimedItem != null || aimedSkill != null || placingMarker || placingTestFlare ||
                selecting || targeting)
            {
                if (PreviewingRifleFocus || DetailsPreviewSkill != null) SkillInputResult = SkillResult.Cancelled;
                CancelGesture();
                return true;
            }
            if (command.AuxiliarySkills)
            {
                ToggleSkillPanel();
                return true;
            }
            return command.CancelSelectedTreatment() || command.CancelSelectedActiveInteractions() ||
                command.CancelSelectedQueuedMoves() || command.CancelSelectedSkills() || command.CancelSelectedAutomaticPickup();
        }

        private bool Pressed(Keyboard keyboard, ShortcutAction action)
        {
            Key key = command.Display.Shortcuts[action];
            return keyboard != null && key != Key.None && keyboard[key].wasPressedThisFrame;
        }

        private bool Held(Keyboard keyboard, ShortcutAction action)
        {
            Key key = command.Display.Shortcuts[action];
            return keyboard != null && key != Key.None && keyboard[key].isPressed;
        }

        private SquadUnit CameraSelectionMember =>
            !command.DevelopmentMode && command.ActiveSkillUnit is { } active ? active :
                selection.Selected.Count > 0 ? selection.Selected[0] : null;

        internal bool ReadCameraSelectionKeys(Keyboard keyboard, bool available, bool focused)
        {
            if (!available || !focused) return false;
            if (Pressed(keyboard, ShortcutAction.CameraFollow))
                cameraController.ToggleFollow(CameraSelectionMember);
            else if (Pressed(keyboard, ShortcutAction.CameraReset))
                cameraController.ResetViewAngleAndZoom();
            else if (Pressed(keyboard, ShortcutAction.CycleAndFocus))
            {
                CancelGesture();
                CycleAndFocusSquadMember();
            }
            else return false;
            return true;
        }

        internal void CycleAndFocusSquadMember()
        {
            var roster = command.DevelopmentMode ? command.DevelopmentTrainingUnits : command.SquadMembers;
            var active = CameraSelectionMember;
            int start = -1;
            for (int i = 0; active != null && i < roster.Count; i++)
                if (roster[i] == active) { start = i; break; }
            for (int offset = 1; offset <= roster.Count; offset++)
            {
                var next = roster[(start + offset) % roster.Count];
                if (!command.CanCameraFocusUnit(next)) continue;
                selection.SelectSingle(next, false);
                cameraController.FocusSelectedUnit(next);
                return;
            }
        }

        private void ReadCameraMotion(Keyboard keyboard, Vector2 position, Selectable focus, bool overUi)
        {
            if (focus is InputField || cameraHud?.LiveGrowthPlanOpen == true) return;

            var keyboardPan = ReadPan(keyboard);
            float deltaTime = Time.unscaledDeltaTime;
            if (Application.isFocused)
            {
                int pitch = (Held(keyboard, ShortcutAction.TiltUp) ? 1 : 0) -
                    (Held(keyboard, ShortcutAction.TiltDown) ? 1 : 0);
                if (pitch == 0)
                    pitch = (HeldPitch(keyboard, ShortcutAction.PitchIncrease, Key.Equals, Key.NumpadPlus) ? 1 : 0) -
                        (HeldPitch(keyboard, ShortcutAction.PitchDecrease, Key.Minus, Key.NumpadMinus) ? 1 : 0);
                int yaw = (Held(keyboard, ShortcutAction.YawRight) ? 1 : 0) -
                    (Held(keyboard, ShortcutAction.YawLeft) ? 1 : 0);
                cameraController.RotateWithKeys(pitch, yaw, deltaTime);

                var mouse = Mouse.current;
                if (keyboardPan == Vector2.zero && command.IsMapPreview && !overUi && Time.timeScale > 0f &&
                    mouse != null && !mouse.leftButton.isPressed && !mouse.rightButton.isPressed &&
                    !mouse.middleButton.isPressed)
                    keyboardPan = ReadEdgePan(position, cameraController.ViewCamera.pixelRect);
            }
            cameraController.Pan(keyboardPan, deltaTime);
        }

        internal static Vector2 ReadEdgePan(Vector2 position, Rect viewport)
        {
            if (!viewport.Contains(position)) return Vector2.zero;
            float edge = Mathf.Clamp(Mathf.Min(viewport.width, viewport.height) * .02f, 12f, 28f);
            float x = position.x < viewport.xMin + edge ? -1f : position.x >= viewport.xMax - edge ? 1f : 0f;
            float y = position.y < viewport.yMin + edge ? -1f : position.y >= viewport.yMax - edge ? 1f : 0f;
            return Vector2.ClampMagnitude(new Vector2(x, y), 1f);
        }

        private Vector2 ReadPan(Keyboard keyboard)
        {
            var shortcuts = command.Display.Shortcuts;
            if (shortcuts.IsDefault(ShortcutAction.PanUp) && shortcuts.IsDefault(ShortcutAction.PanDown) &&
                shortcuts.IsDefault(ShortcutAction.PanLeft) && shortcuts.IsDefault(ShortcutAction.PanRight))
                return pan.ReadValue<Vector2>();

            return new Vector2((Held(keyboard, ShortcutAction.PanRight) ? 1 : 0) - (Held(keyboard, ShortcutAction.PanLeft) ? 1 : 0),
                (Held(keyboard, ShortcutAction.PanUp) ? 1 : 0) - (Held(keyboard, ShortcutAction.PanDown) ? 1 : 0));
        }

        private bool HeldPitch(Keyboard keyboard, ShortcutAction action, Key primary, Key numpad) =>
            Held(keyboard, action) || (keyboard != null && command.Display.Shortcuts[action] == primary &&
                !command.Display.Shortcuts.UsesKey(numpad) && keyboard[numpad].isPressed);

        internal void ReadCameraZoom(Keyboard keys)
        {
            int wheel = System.Math.Sign(tilt.ReadValue<float>());
            int zoom = wheel + (Pressed(keys, ShortcutAction.ZoomIn) ? 1 : 0) -
                (Pressed(keys, ShortcutAction.ZoomOut) ? 1 : 0);
            if (zoom != 0) cameraController.Zoom(System.Math.Sign(zoom));
        }

        private bool IsDrag(Vector2 current)
        {
            return SelectionGeometry.IsDrag(start, current, settings.SelectionSettings.dragThresholdPixels);
        }

        private SquadUnit PickUnit(Vector2 position)
        {
            Ray ray = cameraController.ViewCamera.ScreenPointToRay(position);
            if (TryPick(ray, selectionRayMask, out var hit))
                return hit.collider.GetComponentInParent<SquadUnit>();

            return null;
        }

        private void IssueRescueOrder()
        {
            SkillInputResult = command.BoardSelectedRescue(QueueModifierHeld);
            RescueOrderIssued?.Invoke(SkillInputResult);
        }

        internal void IssueWorldMove(Vector2 position)
        {
            if (cameraHud?.MapNotesOpen == true || command.GetComponent<FormationPanel>()?.BlocksWorldInput == true) return;
            if (command.SandboxMember != null)
            {
                if (command.AcceptsSandboxInput)
                {
                    if (command.TryPickSandboxSupply(cameraController.ViewCamera, position)) return;
                    if (TryPickGround(position, out var previewPoint))
                    {
                        if (command.MoveSelected(previewPoint).MovedCount > 0)
                        {
                            command.CancelSandboxRecovery();
                            command.CancelSandboxInstallationWork();
                        }
                    }
                    else command.RejectInvalidDestination();
                }
                return;
            }
            if (!command.AcceptsWorldInput || Time.timeScale <= 0) return;
            var evacuation = command.ActiveEncounter?.Evacuation;
            if (evacuation?.CanBoard == true && evacuation.VisibleSite is Vector3 site &&
                RescueMarker.Contains(cameraController.ViewCamera, site, position))
            {
                IssueRescueOrder();
                return;
            }
            var corpse = command.IsMapPreview ? command.ActiveEncounter.PickCorpse(cameraController.ViewCamera, position) : null;
            if (corpse != null)
            {
                SkillInputResult = command.RecoverCorpse(corpse, QueueModifierHeld);
                return;
            }
            if (command.IsMapPreview)
            {
                var objective = command.ActiveEncounter.PickObjective(cameraController.ViewCamera, position);
                if (objective != null)
                {
                    SkillInputResult = command.ApproachObjective(objective, QueueModifierHeld);
                    return;
                }
                var crate = command.ActiveEncounter.PickSupply(cameraController.ViewCamera, position);
                if (crate != null)
                {
                    if (!TryPickupCargo(crate)) command.PickupSupply(crate, QueueModifierHeld);
                    return;
                }
            }
            if (command.IsMapPreview && !QueueModifierHeld &&
                TryPick(cameraController.ViewCamera.ScreenPointToRay(position), movementRayMask, out var passageHit))
            {
                var status = command.TogglePassageDoor(passageHit.collider.GetComponentInParent<EnvironmentPart>());
                if (status != null)
                {
                    cameraHud?.ShowPassageStatus(status);
                    return;
                }
            }

            if (TryPickGround(position, out var point))
            {
                if (evacuation?.CanBoard == true && evacuation.VisibleSite is Vector3 boat &&
                    ExtractionProgress.IsInside(point, boat, evacuation.BoardingRadius))
                    IssueRescueOrder();
                else if (command.IsMapPreview && QueueModifierHeld) command.QueueSelectedMove(point);
                else command.MoveSelected(point);
            }
            else
                command.RejectInvalidDestination();
        }

        internal bool TryTerrainInspectionPoint(out Vector2 screen, out Vector3 point)
        {
            screen = default;
            point = default;
            if (Mouse.current == null || !command.AcceptsWorldInput || HasWorldPointerGesture) return false;
            screen = Mouse.current.position.ReadValue();
            return !IsOverUi(screen) && TryPickGround(screen, out point);
        }

        private bool TryPickGround(Vector2 position, out Vector3 point) =>
            TryPickGround(cameraController.ViewCamera.ScreenPointToRay(position), out point);

        private bool TryPickGround(Ray ray, out Vector3 point)
        {
            bool hitGround = TryPick(ray, movementRayMask, out var hit) &&
                (groundMask.value & (1 << hit.collider.gameObject.layer)) != 0;
            point = hit.point;
            return hitGround;
        }

        private bool TryPick(Ray ray, int mask, out RaycastHit hit) =>
            (command.SandboxMember != null ? command.SandboxPlacementFloors : command.FloorRules) is MapFloorRules floors
                ? floors.Pick(ray, cameraController.ViewCamera.farClipPlane, mask, out hit)
                : Physics.Raycast(ray, out hit, cameraController.ViewCamera.farClipPlane, mask, QueryTriggerInteraction.Ignore);

        internal bool TryIssueMinimapMove(Vector2 world, bool append)
        {
            var map = command.MinimapLayout;
            if (map == null || !command.AcceptsWorldInput || selection.Selected.Count == 0 || HasWorldPointerGesture)
                return false;
            if (!map.Bounds.Contains(world) || !TryPickMinimapGround(map, world, out var point) ||
                !map.Bounds.Contains(MapRoute.Flat(point)))
            {
                command.RejectInvalidDestination();
                return false;
            }
            return (append ? command.QueueSelectedMove(point) : command.MoveSelected(point)).MovedCount > 0;
        }

        private bool TryPickMinimapGround(Map01Layout map, Vector2 world, out Vector3 point)
        {
            if (command.FloorRules is not { } floors) return MapRoute.TryGround(world, out point);
            float aboveVisibleFloor = map.floorHeight * (floors.DisplayedFloor + 1);
            return TryPickGround(new Ray(new Vector3(world.x, aboveVisibleFloor, world.y), Vector3.down), out point);
        }

        private bool HasWorldPointerGesture => selecting || targeting || PreparingJump ||
            aimedSkill != null || aimedItem != null || placingMarker || placingTestFlare || AimingCompanionWork;

        internal bool AllowsSupplyPreview(Vector2 position) => cameraHud?.MapNotesOpen != true && !HasWorldPointerGesture && !IsOverUi(position);

        private bool IsOverUi(Vector2 position)
        {
            if (cameraHud?.PointerOverMinimap(position) == true || cameraHud?.PointerOverGroupManager(position) == true ||
                cameraHud?.PointerOverQuickDisplay(position) == true)
                return true;
            EventSystem eventSystem = EventSystem.current;
            if (eventSystem == null)
                return false;

            if (uiPointer == null || raycastEventSystem != eventSystem)
            {
                raycastEventSystem = eventSystem;
                uiPointer = new PointerEventData(eventSystem);
            }

            uiPointer.Reset();
            uiPointer.position = position;
            eventSystem.RaycastAll(uiPointer, uiHits);
            foreach (RaycastResult hit in uiHits)
            {
                if (hit.module is GraphicRaycaster)
                    return true;
            }
            return false;
        }

        private void CancelTestFlarePlacement()
        {
            if (!placingTestFlare) return;
            placingTestFlare = false;
            TestFlarePlacementChanged?.Invoke(false);
        }

        private void ConfirmGeneralJump(Vector2 position)
        {
            var unit = selection.Selected[0];
            double now = Time.timeAsDouble;
            bool coolingDown = !unit.Navigation.GeneralJumpReady(now);
            bool landed = !coolingDown && TryPickGround(position, out var landing) &&
                GeneralJumpFloors.TryGeneralJump(unit, landing, now);
            CancelGesture();
            cameraHud?.ShowGeneralJumpResult(landed, coolingDown);
        }

        private void SetJumpPreparation(bool value)
        {
            if (PreparingJump == value) return;
            PreparingJump = value;
            JumpPreparationChanged?.Invoke();
        }

        private void CancelJumpPreparation() => SetJumpPreparation(false);

        private void CancelGesture()
        {
            ClearRangePreview();
            CancelJumpPreparation();
            CancelCompanionTarget();
            CancelTestFlarePlacement();
            placingMarker = false;
            placementYaw = 0;
            aimedItem = null;
            itemSource = null;
            aimedSkill = null;
            skillSource = null;
            targeting = false;
            selecting = false;
            if (selectionBox != null)
                selectionBox.Hide();
        }
    }
}
