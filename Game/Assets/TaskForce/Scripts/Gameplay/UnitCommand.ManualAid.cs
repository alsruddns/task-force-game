using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace TaskForce.Rts
{
    [Serializable]
    internal sealed class ManualAidCheckpoint
    {
        public string source, target, item;
        public int slot;
        public bool preparing;
        public double remaining;

        internal bool IsEmptySerializationPlaceholder => string.IsNullOrEmpty(source) && string.IsNullOrEmpty(target) &&
            string.IsNullOrEmpty(item) && slot == 0 && !preparing && remaining == 0;

        internal bool Valid => !string.IsNullOrEmpty(source) && !string.IsNullOrEmpty(target) &&
            Guid.TryParseExact(item, "N", out var id) && id != Guid.Empty && (uint)slot < UnitInventory.GeneralSlots &&
            CheckpointNumber.Time(remaining) && remaining <= .5 && (preparing || remaining == 0);

        internal bool MatchesSquad(SquadCheckpoint squad)
        {
            var giver = squad.members.FirstOrDefault(member => member.unitId == source);
            var recipient = squad.AllMembers.FirstOrDefault(member => member.unitId == target);
            if (giver is not { life: SquadLife.Active } || recipient is not { life: SquadLife.Active }) return false;
            var reserved = giver.inventory.slots[slot].items.FirstOrDefault();
            return reserved?.id == item && UnitCommand.IsManualAidItemId(reserved.definition);
        }
    }

    public sealed partial class UnitCommand
    {
        internal const float ManualAidRange = 1;
        private sealed class ManualAidOrder
        {
            internal SquadUnit Source, Target;
            internal ItemInstance Item;
            internal int Slot;
            internal double? ReadyAt;
            internal Vector3 Anchor, Destination;
            internal double ApproachProgressAt;
            internal float ApproachRemaining = float.PositiveInfinity;
        }

        private ManualAidOrder manualAid;

        internal static bool IsManualAidItemId(string id) => id is "treatment" or "infection-cure";

        internal static bool UsesManualAidTarget(ItemDefinition item) => IsManualAidItemId(item?.Id);

        internal SupplyActionResult SelectManualInventorySlot(int slot)
        {
            bool training = DevelopmentTrainingActive;
            if (!training && (!IsMapPreview || !AcceptsWorldInput)) return SupplyActionResult.ActionBlocked;
            var source = training ? (selection.Selected.Count > 0 ? selection.Selected[0] : null) :
                TryGetSingleLivingMember(out var unit, out _) ? unit : null;
            var item = source?.Inventory?.At(slot);
            if (!UsesManualAidTarget(item?.Definition))
                return training ? UseDevelopmentItem(slot) : UseInventorySlot(slot);

            if (!CanAimManualAid(source, slot, item)) return SupplyActionResult.ActionBlocked;

            ItemAimRequested?.Invoke(source, slot, item);
            return SupplyActionResult.AimItem;
        }

        internal bool CanAimManualAid(SquadUnit source, int slot, ItemInstance item) =>
            (uint)slot < UnitInventory.GeneralSlots && UsesManualAidTarget(item?.Definition) &&
            CanProvideManualAid(source) && source.Inventory.At(slot) == item &&
            (!source.Inventory.IsUsing || source.Inventory.AutomaticRecoveryPending != RecoveryItem.None);

        private bool CanProvideManualAid(SquadUnit unit, bool restoring = false) =>
            unit != null && !unit.HasExtracted && unit.isActiveAndEnabled &&
            (DevelopmentTrainingActive ? (restoring || !DevelopmentTrainingPaused) && CanHandleDevelopmentInventory(unit) :
                ActiveEncounter is { MatchEnded: false } && SquadMembers.Contains(unit) &&
                unit.GetComponent<Combatant>() is { Alive: true, CanUseSkill: true, ActionBlocked: false });

        private bool CanReceiveManualAid(SquadUnit unit, ItemDefinition definition)
        {
            if (unit == null || unit.HasExtracted || !unit.isActiveAndEnabled) return false;
            if (DevelopmentTrainingActive)
                return trainingRoster.StateFor(unit.DeploymentMember) is { Health: > 0, PracticeInactive: false } state &&
                    state.CanApplyDevelopmentItem(definition);
            return SquadMembers.Contains(unit) && unit.GetComponent<Combatant>() is { Alive: true } actor &&
                definition.CanUse(actor) == SupplyActionResult.Treating;
        }

        private bool SameManualAidFloor(SquadUnit source, SquadUnit target) =>
            DevelopmentTrainingActive ? SameDevelopmentInventoryFloor(source.transform.position, target.transform.position) :
                ActiveEncounter?.SameSupportFloor(source.transform.position, target.transform.position) == true;

        private static bool IsManualAidInRange(SquadUnit source, SquadUnit target) =>
            source == target || ((source.transform.position - target.transform.position).sqrMagnitude <=
                ManualAidRange * ManualAidRange && source.Navigation.CanReachDirectly(target.transform.position));

        private double ManualAidClock => DevelopmentTrainingActive ? trainingRoster.Clock : Time.timeAsDouble;

        internal SupplyActionResult ConfirmManualAid(SquadUnit source, int slot, ItemInstance item, SquadUnit target)
        {
            if (selection.Selected.Count == 0 || selection.Selected[0] != source ||
                !CanProvideManualAid(source) || (uint)slot >= UnitInventory.GeneralSlots ||
                source.Inventory.At(slot) != item || !UsesManualAidTarget(item?.Definition) ||
                !CanReceiveManualAid(target, item.Definition) || !SameManualAidFloor(source, target) ||
                (source.Inventory.IsUsing && source.Inventory.AutomaticRecoveryPending == RecoveryItem.None))
                return SupplyActionResult.ItemUnavailable;

            if (!BeginManualAid(source, slot, item, target, null)) return SupplyActionResult.ItemUnavailable;
            if (DevelopmentTrainingActive || !manualAid.ReadyAt.HasValue || Time.timeScale <= 0)
                return SupplyActionResult.Treating;
            AdvanceManualAid();
            if (source.Inventory.At(slot) == item) return SupplyActionResult.ItemUnavailable;
            return item.Definition.Kind == ItemKind.InfectionCure ? SupplyActionResult.InfectionCured : SupplyActionResult.Healed;
        }

        private bool BeginManualAid(SquadUnit source, int slot, ItemInstance item, SquadUnit target, ManualAidCheckpoint saved)
        {
            bool inRange = IsManualAidInRange(source, target);
            if (!inRange && (saved?.preparing == true || !TryQueuedMove(source.Navigation, target.transform.position,
                    ManualAidRange, requireContact: true, movementFloors: DevelopmentTrainingActive
                        ? DevelopmentSupplyFloors : ActiveEncounter.PlacementFloors)))
                return false;

            if (DevelopmentTrainingActive) OnDevelopmentMovementAccepted(source);
            else if (inRange) source.GetComponent<Combatant>().SetOrder(Order.Stop);
            else source.SkillOrders?.Cancel();

            if (inRange) source.Navigation.Stop();
            if (!source.Inventory.ReserveManualAid(slot, item)) return false;
            manualAid = new ManualAidOrder
            {
                Source = source, Target = target, Slot = slot, Item = item,
                ReadyAt = inRange ? ManualAidClock + (saved?.preparing == true ? saved.remaining : ManualAidPreparation(item)) : null,
                Anchor = target.transform.position, Destination = source.Navigation.Destination, ApproachProgressAt = ManualAidClock
            };
            return true;
        }

        private double ManualAidPreparation(ItemInstance item) =>
            DevelopmentTrainingActive ? item.Definition.UseTime : 0;

        internal bool HasReservedManualAid(SquadUnit target, bool infectionCare)
        {
            if (manualAid is not { } order || order.Target != target ||
                order.Item.Definition.Id != (infectionCare ? "infection-cure" : "treatment")) return false;

            return CanProvideManualAid(order.Source) && order.Source.Inventory.HasManualAidReservation(order.Item) &&
                CanReceiveManualAid(target, order.Item.Definition) && SameManualAidFloor(order.Source, target);
        }

        internal bool CancelManualAid()
        {
            if (manualAid is not { } order) return false;
            manualAid = null;
            var navigation = order.Source.Navigation;
            var inventory = order.Source.Inventory;
            if (inventory?.HasManualAidReservation(order.Item) == true)
            {
                if (!order.ReadyAt.HasValue && navigation.HasDestination && navigation.Destination == order.Destination)
                    navigation.Stop();
                inventory.CancelUse();
            }
            return true;
        }

        internal void AdvanceManualAid()
        {
            if (Time.timeScale <= 0 || manualAid is not { } order) return;
            var (source, target) = (order.Source, order.Target);
            if (!CanProvideManualAid(source) || !source.Inventory.HasManualAidReservation(order.Item) ||
                !CanReceiveManualAid(target, order.Item.Definition) || !SameManualAidFloor(source, target))
            {
                CancelManualAid();
                return;
            }

            bool inRange = IsManualAidInRange(source, target);
            if (!order.ReadyAt.HasValue)
            {
                if (inRange)
                {
                    source.Navigation.Stop();
                    order.ReadyAt = ManualAidClock + ManualAidPreparation(order.Item);
                }
                else
                {
                    Vector3 targetPoint = target.transform.position;
                    bool pathFinished = source.Navigation.PathFinished(out bool arrived);
                    // A small target step can leave the old contact point out of range.
                    bool needsNewApproach = (targetPoint - order.Anchor).sqrMagnitude > .25f ||
                        (arrived && targetPoint != order.Anchor);
                    if (needsNewApproach)
                    {
                        if (!TryQueuedMove(source.Navigation, targetPoint, ManualAidRange, requireContact: true,
                            movementFloors: DevelopmentTrainingActive ? DevelopmentSupplyFloors : ActiveEncounter.PlacementFloors) ||
                            !source.Inventory.ReserveManualAid(order.Slot, order.Item))
                        {
                            CancelManualAid();
                            return;
                        }
                        order.Anchor = targetPoint;
                        order.Destination = source.Navigation.Destination;
                        order.ApproachProgressAt = ManualAidClock;
                        order.ApproachRemaining = float.PositiveInfinity;
                    }
                    else if (pathFinished || !HasManualAidApproachProgress(order))
                        CancelManualAid();
                    return;
                }
            }

            if (!inRange)
            {
                CancelManualAid();
                return;
            }
            if (ManualAidClock < order.ReadyAt.Value) return;
            manualAid = null;
            source.Inventory.CommitManualAid(order.Slot, order.Item, definition =>
            {
                if (DevelopmentTrainingActive)
                    return trainingRoster.StateFor(target.DeploymentMember).ApplyDevelopmentItem(definition);

                var provider = source.GetComponent<Combatant>();
                var applied = definition.Use(target.GetComponent<Combatant>(), provider);
                if (applied is not (SupplyActionResult.Healed or SupplyActionResult.InfectionCured)) return false;
                provider.RecordUse(definition.Id, skill: false);
                return true;
            });
        }

        private bool HasManualAidApproachProgress(ManualAidOrder order)
        {
            var agent = order.Source.Navigation.Agent;
            float remaining = agent.remainingDistance;
            if (agent.pathPending || remaining < order.ApproachRemaining - .02f)
            {
                order.ApproachRemaining = remaining;
                order.ApproachProgressAt = ManualAidClock;
            }
            return ManualAidClock - order.ApproachProgressAt < UnitSkillOrders.ApproachStallSeconds;
        }

        private string ManualAidMemberKey(SquadUnit unit) =>
            DevelopmentTrainingActive ? DevelopmentRoster.DevelopmentMemberKey(unit.DeploymentMember.Id) : unit.UnitId;

        internal ManualAidCheckpoint CaptureManualAid() => manualAid is { } order &&
            order.Source.Inventory.HasManualAidReservation(order.Item) && CanProvideManualAid(order.Source, restoring: true) &&
            CanReceiveManualAid(order.Target, order.Item.Definition) && SameManualAidFloor(order.Source, order.Target) ? new ManualAidCheckpoint
            {
                source = ManualAidMemberKey(order.Source), target = ManualAidMemberKey(order.Target),
                item = order.Item.InstanceId.ToString("N"), slot = order.Slot, preparing = order.ReadyAt.HasValue,
                remaining = order.ReadyAt.HasValue ? Math.Min(order.Item.Definition.UseTime,
                    CheckpointNumber.Remaining(order.ReadyAt.Value, ManualAidClock)) : 0
            } : null;

        private void RestoreManualAid(ManualAidCheckpoint saved)
        {
            if (saved?.Valid != true) return;
            var units = DevelopmentTrainingActive ? (IReadOnlyList<SquadUnit>)trainingUnits : SquadMembers;
            var source = units.FirstOrDefault(unit => ManualAidMemberKey(unit) == saved.source);
            var target = units.FirstOrDefault(unit => ManualAidMemberKey(unit) == saved.target);
            var item = source?.Inventory?.At(saved.slot);
            if (item?.InstanceId.ToString("N") != saved.item || !UsesManualAidTarget(item.Definition) ||
                !CanProvideManualAid(source, restoring: true) || !CanReceiveManualAid(target, item.Definition) || !SameManualAidFloor(source, target))
                return;
            BeginManualAid(source, saved.slot, item, target, saved);
        }
    }
}
