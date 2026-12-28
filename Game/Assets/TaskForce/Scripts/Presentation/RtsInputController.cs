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
        private InputAction zoomIn;
        private InputAction zoomOut;
        private InputAction pointer;
        private InputAction select;
        private InputAction moveOrder;
        private InputAction shift;
        private InputAction toggleProne;
        private InputAction toggleSprint;
        private EventSystem raycastEventSystem;
        private PointerEventData uiPointer;
        private bool targeting;
        private bool placingTestFlare;
        private bool placingMarker;
        private SquadUnit itemSource;
        private int itemSlot;
        private ItemInstance aimedItem;
        internal bool PlacingMarker => placingMarker;
        internal event System.Action<MapPlacementResult> MarkerPlacementResult;

        internal void ToggleMarkerPlacement()
        {
            if (!command.AcceptsWorldInput || command.FloorRules == null) return;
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
        private bool selecting;
        private bool toggleSelection;
        private Vector2 start;

        private void Awake()
        {
            activeActions = Instantiate(inputActions);
            InputActionMap map = activeActions.FindActionMap("RTS", true);
            pan = map.FindAction("Pan", true);
            tilt = map.FindAction("Tilt", true);
            zoomIn = map.FindAction("ZoomIn", true);
            zoomOut = map.FindAction("ZoomOut", true);
            pointer = map.FindAction("Pointer", true);
            select = map.FindAction("Select", true);
            moveOrder = map.FindAction("MoveOrder", true);
            shift = map.FindAction("Shift", true);
            toggleProne = map.FindAction("ToggleProne", true);
            toggleSprint = map.FindAction("ToggleSprint", true);
        }

        private void OnEnable()
        {
            activeActions.Enable();
            if (command != null) command.ItemAimRequested += BeginItemAim;
        }

        private void BeginItemAim(SquadUnit source, int slot, ItemInstance item)
        {
            CancelGesture();
            itemSource = source;
            itemSlot = slot;
            aimedItem = item;
        }

        private void OnDisable()
        {
            if (command != null) command.ItemAimRequested -= BeginItemAim;
            if (activeActions != null)
                activeActions.Disable();
            CancelGesture();
        }

        private void OnDestroy() => Destroy(activeActions);

        private void OnApplicationFocus(bool focused)
        {
            if (!focused)
                CancelGesture();
        }

        internal event System.Action<SupplyActionResult> InventorySlotUsed;

        private void Update()
        {
            if (!command.AcceptsWorldInput) return;
            Vector2 position = pointer.ReadValue<Vector2>();
            var focus = EventSystem.current?.currentSelectedGameObject?.GetComponentInParent<Selectable>();
            if (focus is not InputField)
                cameraController.Pan(pan.ReadValue<Vector2>(), Time.unscaledDeltaTime);

            bool overUi = IsOverUi(position);
            if (!overUi && focus == null)
            {
                cameraController.Tilt(tilt.ReadValue<float>());
                int zoomDirection = (zoomIn.WasPressedThisFrame() ? 1 : 0) - (zoomOut.WasPressedThisFrame() ? 1 : 0);
                if (zoomDirection != 0) cameraController.Zoom(zoomDirection);
                if (toggleProne.WasPressedThisFrame()) command.ToggleProneSelected();
                else if (toggleSprint.WasPressedThisFrame()) command.ToggleSprintSelected();
            }

            var keys = Keyboard.current;
            if (keys?.escapeKey.wasPressedThisFrame == true && focus is not InputField &&
                (aimedItem != null || aimedSkill != null || (command.CancelSelectedTreatment() | command.CancelSelectedSkills())))
            {
                CancelGesture();
                return;
            }
            ReadSkillKeys(keys, overUi, focus);
            if (keys != null && command.IsMapPreview && !overUi && focus == null)
            {
                for (int slot = 0; slot < UnitInventory.SlotCount; slot++)
                {
                    if (!keys[(Key)((int)Key.F1 + slot)].wasPressedThisFrame) continue;
                    InventorySlotUsed?.Invoke(command.UseInventorySlot(slot));
                    break;
                }
            }
            if (keys != null && !overUi)
            {
                if (keys.sKey.wasPressedThisFrame || keys.hKey.wasPressedThisFrame)
                {
                    CancelGesture();
                    command.Issue(keys.sKey.wasPressedThisFrame ? Order.Stop : Order.Hold);
                }
                else if (keys.aKey.wasPressedThisFrame && selection.Selected.Count > 0)
                {
                    CancelGesture();
                    targeting = true;
                }
            }
            if (moveOrder.WasPressedThisFrame())
            {
                if (aimedItem != null || aimedSkill != null)
                {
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
                    var result = TryPickGround(position, out var itemPoint)
                        ? command.PlaceInventoryFlare(itemSource, itemSlot, aimedItem, itemPoint)
                        : SupplyActionResult.ItemUnavailable;
                    InventorySlotUsed?.Invoke(result);
                    CancelGesture();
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
                if (!IsOverUi(position) && Physics.Raycast(cameraController.ViewCamera.ScreenPointToRay(position), out var hit))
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
                start = position;
                toggleSelection = shift.IsPressed();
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

            if (moveOrder.WasPressedThisFrame() && !IsOverUi(position))
                IssueWorldMove(position);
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

        internal void IssueWorldMove(Vector2 position)
        {
            var corpse = command.IsMapPreview ? command.ActiveEncounter.PickCorpse(cameraController.ViewCamera, position) : null;
            if (corpse != null)
            {
                SkillInputResult = command.RecoverCorpse(corpse, shift.IsPressed());
                return;
            }
            if (command.IsMapPreview)
            {
                var crate = command.ActiveEncounter.PickSupply(cameraController.ViewCamera, position);
                if (crate != null)
                {
                    command.PickupSupply(crate, shift.IsPressed());
                    return;
                }
            }
            if (TryPickGround(position, out var point))
            {
                if (command.IsMapPreview && shift.IsPressed()) command.QueueSelectedMove(point);
                else command.MoveSelected(point);
            }
            else
                command.RejectInvalidDestination();
        }

        private bool TryPickGround(Vector2 position, out Vector3 point)
        {
            Ray ray = cameraController.ViewCamera.ScreenPointToRay(position);
            bool hitGround = TryPick(ray, movementRayMask, out var hit) &&
                (groundMask.value & (1 << hit.collider.gameObject.layer)) != 0;
            point = hit.point;
            return hitGround;
        }

        private bool TryPick(Ray ray, int mask, out RaycastHit hit) =>
            command.FloorRules != null
                ? command.FloorRules.Pick(ray, cameraController.ViewCamera.farClipPlane, mask, out hit)
                : Physics.Raycast(ray, out hit, cameraController.ViewCamera.farClipPlane, mask, QueryTriggerInteraction.Ignore);

        private bool IsOverUi(Vector2 position)
        {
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

        private void CancelGesture()
        {
            CancelTestFlarePlacement();
            placingMarker = false;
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
