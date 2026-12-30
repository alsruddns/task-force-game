using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;

namespace TaskForce.Rts
{
    public sealed partial class RtsInputController
    {
        private enum CompanionWork { None, Repair, Pickup, Transfer }
        private readonly List<string> companionIds = new();
        private string companionId;
        private CompanionWork companionWork;
        private int companionSlot;
        internal int CompanionSelectionOrdinal => companionIds.IndexOf(companionId) + 1;
        internal string CompanionNotice { get; private set; }
        internal bool AimingCompanionWork => companionWork != CompanionWork.None;
        internal bool HasSupportCompanions => command.ActiveEncounter is Encounter encounter &&
            encounter.RepairCompanions.Count + encounter.CargoCompanions.Count > 0;

        internal RepairCompanion SelectedRepairCompanion =>
            companionId != null && command.ActiveEncounter is Encounter encounter &&
            encounter.RepairCompanions.TryGetValue(companionId, out var unit) ? unit : null;

        internal CargoCompanion SelectedCargoCompanion =>
            companionId != null && command.ActiveEncounter is Encounter encounter &&
            encounter.CargoCompanions.TryGetValue(companionId, out var unit) ? unit : null;

        internal void ToggleCompanionWorkPanel()
        {
            if (SelectedRepairCompanion != null || SelectedCargoCompanion != null) CloseCompanionWorkPanel();
            else StepCompanionSelection(1);
        }

        internal void StepCompanionSelection(int step)
        {
            if (!command.AcceptsWorldInput || Time.timeScale <= 0 || !HasSupportCompanions) return;
            CancelGesture();
            var encounter = command.ActiveEncounter;
            companionIds.Clear();
            companionIds.AddRange(encounter.RepairCompanions.Keys);
            companionIds.AddRange(encounter.CargoCompanions.Keys);
            companionIds.Sort(StringComparer.Ordinal);
            int current = companionIds.IndexOf(companionId);
            companionId = companionIds[current < 0 ? 0 : (current + step + companionIds.Count) % companionIds.Count];
            CompanionNotice = null;
            EventSystem.current?.SetSelectedGameObject(null);
        }

        internal void CloseCompanionWorkPanel()
        {
            CancelCompanionTarget();
            companionId = null;
            CompanionNotice = null;
        }

        internal void AimCompanionRepair()
        {
            if (SelectedRepairCompanion != null) BeginCompanionWork(CompanionWork.Repair, "CompanionPickInstallation");
        }

        internal void StopCompanionRepair()
        {
            if (!command.AcceptsWorldInput || Time.timeScale <= 0 || SelectedRepairCompanion is not RepairCompanion unit) return;
            CancelGesture();
            unit.StopRepair();
            CompanionNotice = "CompanionRepairStopped";
            EventSystem.current?.SetSelectedGameObject(null);
        }

        internal void AimCargoPickup()
        {
            if (SelectedCargoCompanion != null) BeginCompanionWork(CompanionWork.Pickup, "CompanionPickBundle");
        }

        internal void AimCargoTransfer(int slot)
        {
            if (SelectedCargoCompanion?.Inventory.At(slot) == null) return;
            BeginCompanionWork(CompanionWork.Transfer, "CompanionPickAlly");
            companionSlot = slot;
        }

        private void BeginCompanionWork(CompanionWork work, string prompt)
        {
            if (!command.AcceptsWorldInput || Time.timeScale <= 0) return;
            CancelGesture();
            companionWork = work;
            CompanionNotice = prompt;
            EventSystem.current?.SetSelectedGameObject(null);
        }

        private void CancelCompanionTarget()
        {
            if (!AimingCompanionWork) return;
            companionWork = CompanionWork.None;
            CompanionNotice = "CompanionWorkCancelled";
        }

        internal void ConfirmCompanionWork(Vector2 position)
        {
            if (!AimingCompanionWork || !command.AcceptsWorldInput || Time.timeScale <= 0 || IsOverUi(position)) return;
            var encounter = command.ActiveEncounter;
            var work = companionWork;
            companionWork = CompanionWork.None;
            if (encounter == null || encounter.MatchEnded) return;

            if (work == CompanionWork.Repair)
            {
                CompanionNotice = encounter.BeginCompanionRepair(SelectedRepairCompanion, PickInstallation(position))
                    ? null : "CompanionRepairUnavailable";
                return;
            }

            SupplyActionResult result;
            if (work == CompanionWork.Pickup)
            {
                var crate = encounter.PickSupply(cameraController.ViewCamera, position);
                result = crate != null && encounter.SupplyVisibility(crate) == SupplyMarkerVisibility.Normal
                    ? encounter.CompleteCargoPickup(SelectedCargoCompanion, crate, crate.Revision)
                    : SupplyActionResult.NoCrateInRange;
            }
            else
                result = encounter.TransferCargo(SelectedCargoCompanion, PickUnit(position), companionSlot, 1);
            CompanionNotice = result switch
            {
                SupplyActionResult.Collected => "SupplyCollected",
                SupplyActionResult.InventoryFull => "InventoryFull",
                SupplyActionResult.EmptyCrate => "EmptyNearby",
                SupplyActionResult.NoCrateInRange => "NoCrate",
                SupplyActionResult.ItemsTransferred => "InventoryMoved",
                SupplyActionResult.TransferTooFar => "InventoryTransferTooFar",
                SupplyActionResult.TransferDifferentFloor => "InventoryTransferDifferentFloor",
                SupplyActionResult.TransferPathBlocked => "InventoryTransferPathBlocked",
                _ => "InventoryTransferUnavailable"
            };
        }
    }
}
